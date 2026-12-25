using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Loot;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.Enemies
{
    public class StalkerBrain : EnemyBrain
    {
        public const float RetreatShare = 0.35f, EngageSeconds = 20f, ContactRange = 14f, SeizeReach = 2.8f, RetargetEvery = 1f;
        public const float GrabWindup = 0.6f, GrabSlack = 0.5f, GrabArc = 70f, GrabRise = 1.6f, GrabLaneWidth = 1.6f, WhiffRecovery = 1.1f, GrabRetry = 2.5f;
        public const float DragSeconds = 6f, DragPace = 0.7f, DragGap = 1.3f, DragPull = 5.2f, DragBiteShare = 0.3f, DragBreakGap = 6f, DragArrive = 1.5f;
        public const float MaulWindup = 0.7f, MaulShare = 1.4f, MaulTellRadius = 1.6f;
        public const float RetreatPace = 1.5f, RetreatLimit = 9f, ArriveRange = 1.4f, VanishSeconds = 0.9f, BreachSeconds = 1.6f;
        public const float DragReachFar = 18f, DragReachMid = 12f, DragReachNear = 8f;

        private const float GrabStart = 0.4f, PullEvery = 0.1f, BiteEvery = 1f, RepathEvery = 0.3f, PoiseStagger = 0.6f;
        private static readonly float[] DragReaches = { DragReachFar, DragReachMid, DragReachNear };

        protected override LootTable Loot => LootTable.Elite;
        protected override bool TakesTurns => false;
        protected override float SpeedScale => Retreating ? RetreatPace : seizing != null ? DragPace : 1f;

        private float engageStart = -1f, taken, retargetAt, breachAt = -1f, vanishAt = -1f, retreatBy, dragStart, nextPull, nextBite;
        private float grabAt = -1f, nextLunge, maulAt = -1f;
        private Vector3 retreatGoal, dragGoal, grabDir;
        private Health prey, grabbing;

        public bool Retreating { get; private set; }
        public int Engagements { get; private set; }
        public int Withdrawals { get; private set; }
        public int Lunges { get; private set; }
        public int Whiffs { get; private set; }
        public int Mauls { get; private set; }
        public float LastMaul { get; private set; }
        public bool WindingGrab => grabAt >= 0f;
        public float GrabReach => Mathf.Max(SeizeReach, attackRange);
        public bool Mauling => maulAt >= 0f;
        public Health Prey => prey;
        public float TakenThisEngagement => taken;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            gameObject.AddComponent<StalkerPresence>().Init(this);
            if (!IsServer) return;
            ServerMakeHunter();
            health.DamagedServer += OnHurt;
            breachAt = Time.time + (Entrance.Value != 0 ? EntranceTell : 0f);
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer) health.DamagedServer -= OnHurt;
            Telegraph.Cancel(this);
            base.OnNetworkDespawn();
        }

        public void ServerLeave()
        {
            if (IsServer && !IsDead && !Retreating) BeginRetreat();
        }

        private static float Isolation(PlayerLife who)
        {
            float nearest = 60f;
            foreach (var other in PlayerLife.All)
                if (other != null && other != who && other.Targetable) nearest = Mathf.Min(nearest, Vector3.Distance(other.transform.position, who.transform.position));
            return nearest;
        }

        protected override Health PickTarget()
        {
            if (Retreating) return null;
            if (prey != null && PlayerLife.CanTarget(prey) && (Time.time < retargetAt || seizing != null || WindingGrab)) return prey;
            retargetAt = Time.time + RetargetEvery;
            PlayerLife best = null;
            float bestScore = float.MinValue;
            foreach (var p in PlayerLife.All)
            {
                if (p == null || !p.Targetable) continue;
                float score = (IsIsolated(p) ? 100f : 0f) + Isolation(p) * 0.5f - FlatDistance(p.transform.position) * 0.1f;
                if (score > bestScore) { bestScore = score; best = p; }
            }
            prey = best != null ? best.Health : null;
            return prey;
        }

        protected override void Update()
        {
            if (HeldByStun()) return;
            if (IsServer && !IsDead && agent.enabled)
            {
                if (breachAt >= 0f && Time.time >= breachAt) Breach();
                if (vanishAt >= 0f)
                {
                    agent.isStopped = true;
                    if (Time.time >= vanishAt) Vanish();
                    return;
                }
                if (Retreating)
                {
                    TickRetreat();
                    return;
                }
                TickEngagement();
                if (WindingGrab)
                {
                    agent.isStopped = true;
                    if (Time.time >= grabAt) ResolveGrab();
                    return;
                }
                if (seizing != null && TickDrag()) return;
            }
            base.Update();
        }

        private void Breach()
        {
            breachAt = -1f;
            busyUntil = Time.time + BreachSeconds;
            PlayActionRpc(RigAction.Breach, BreachSeconds);
            BreachRpc(transform.position);
        }

        private void TickEngagement()
        {
            if (engageStart < 0f)
            {
                if (target == null || FlatDistance(target.transform.position) > ContactRange) return;
                Engage();
                return;
            }
            if (Time.time - engageStart >= EngageSeconds) BeginRetreat();
        }

        private void Engage()
        {
            engageStart = Time.time;
            taken = 0f;
            Engagements++;
        }

        private void OnHurt(float lost, ulong by)
        {
            if (Retreating || IsDead) return;
            if (engageStart < 0f) Engage();
            taken += lost;
            if (taken >= health.Max.Value * RetreatShare)
            {
                BeginRetreat();
                return;
            }
            if (WindingGrab && lost >= health.Max.Value * Difficulty.PoiseBreakFraction) InterruptWindup(PoiseStagger);
        }

        private void BeginRetreat()
        {
            Retreating = true;
            Withdrawals++;
            ClearTells();
            EndSeize();
            target = null;
            attacking = false;
            retreatBy = Time.time + RetreatLimit;
            retreatGoal = NavMesh.FindClosestEdge(transform.position, out var edge, NavMesh.AllAreas) ? edge.position : transform.position;
            RetreatRpc(transform.position);
        }

        private void TickRetreat()
        {
            if (!agent.isOnNavMesh) return;
            ApplyKnockback();
            agent.isStopped = false;
            agent.speed = TravelSpeed;
            if (Time.time >= repathAt) { repathAt = Time.time + RepathEvery; agent.SetDestination(retreatGoal); }
            if (FlatDistance(retreatGoal) > ArriveRange && Time.time < retreatBy) return;
            agent.isStopped = true;
            vanishAt = Time.time + VanishSeconds;
            PlayActionRpc(RigAction.Withdraw, VanishSeconds);
            VanishRpc(transform.position);
        }

        private void Vanish()
        {
            vanishAt = -1f;
            World.DungeonDirector.Instance?.ServerStalkerLeft(health.Fraction);
            if (NetworkObject != null && NetworkObject.IsSpawned) NetworkObject.Despawn();
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            if (Retreating || !CanGrab || Time.time < nextLunge || distanceToTarget > GrabReach || target == null) return false;
            if (!target.TryGetComponent<PlayerDebuffs>(out var deb) || deb.Seized) return false;
            grabDir = target.transform.position - transform.position;
            grabDir.y = 0f;
            grabDir = grabDir.sqrMagnitude > 0.01f ? grabDir.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(grabDir);
            grabbing = target;
            grabAt = Time.time + GrabWindup;
            nextLunge = Time.time + GrabRetry;
            Lunges++;
            agent.isStopped = true;
            PlayActionRpc(RigAction.Windup, GrabWindup);
            TellSpecial(GrabWindup);
            GrabTellRpc(transform.position, grabDir, GrabReach + GrabSlack, GrabWindup);
            return true;
        }

        protected override Vector3 ChaseDestination(float distanceToTarget) =>
            !Retreating && CanGrab && Time.time >= nextLunge ? target.transform.position : base.ChaseDestination(distanceToTarget);

        private bool InGrasp(Health victim)
        {
            if (victim == null || !PlayerLife.CanTarget(victim) || !victim.TryGetComponent<PlayerLife>(out var life) || life.Evading) return false;
            var d = victim.transform.position - transform.position;
            if (Mathf.Abs(d.y) > GrabRise) return false;
            d.y = 0f;
            return d.magnitude <= GrabReach + GrabSlack && (d.sqrMagnitude < 0.01f || Vector3.Angle(grabDir, d) <= GrabArc);
        }

        private void ResolveGrab()
        {
            grabAt = -1f;
            var victim = grabbing;
            grabbing = null;
            if (InGrasp(victim) && BeginSeize(victim, PlayerDebuffs.SeizeDrag))
            {
                if (engageStart < 0f) Engage();
                dragStart = Time.time;
                nextPull = nextBite = Time.time + GrabStart;
                maulAt = -1f;
                dragGoal = DragDestination(seizing.GetComponent<PlayerLife>());
                PlayActionRpc(RigAction.Grab, 0.45f);
                GrabRpc();
                return;
            }
            Whiffs++;
            busyUntil = Time.time + WhiffRecovery;
            PlayActionRpc(RigAction.Recover, WhiffRecovery);
            WhiffRpc(transform.position + grabDir * GrabReach);
        }

        private void ClearTells()
        {
            if (!WindingGrab && !Mauling) return;
            grabAt = -1f;
            maulAt = -1f;
            grabbing = null;
            CancelTellRpc();
        }

        protected override void InterruptWindup(float stagger)
        {
            ClearTells();
            base.InterruptWindup(stagger);
        }

        public override void ServerStun(float seconds)
        {
            ClearTells();
            base.ServerStun(seconds);
        }

        private static float Darkness(Vector3 at)
        {
            float nearest = 20f;
            foreach (var torch in World.Torch.All)
                if (torch != null) nearest = Mathf.Min(nearest, Vector3.Distance(torch.transform.position, at));
            return nearest;
        }

        private static float AwayFromParty(Vector3 at, PlayerLife victim)
        {
            float nearest = 30f;
            foreach (var other in PlayerLife.All)
                if (other != null && other != victim && other.Targetable) nearest = Mathf.Min(nearest, Vector3.Distance(other.transform.position, at));
            return nearest;
        }

        private Vector3 DragDestination(PlayerLife victim)
        {
            var best = transform.position - transform.forward * 4f;
            float bestScore = float.MinValue;
            foreach (float reach in DragReaches)
                for (int i = 0; i < 12; i++)
                {
                    var probe = transform.position + Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * reach;
                    if (!NavMesh.SamplePosition(probe, out var hit, 2f, NavMesh.AllAreas) || NavMesh.Raycast(transform.position, hit.position, out _, NavMesh.AllAreas)) continue;
                    float score = Darkness(hit.position) + AwayFromParty(hit.position, victim);
                    if (score > bestScore) { bestScore = score; best = hit.position; }
                }
            return best;
        }

        private bool TickDrag()
        {
            if (!SeizeHolds())
            {
                ClearTells();
                return false;
            }
            if (Mauling)
            {
                agent.isStopped = true;
                if (Time.time >= maulAt) Maul();
                return true;
            }
            ApplyKnockback();
            var to = transform.position - seizing.transform.position;
            to.y = 0f;
            float gap = to.magnitude;
            if (gap > DragBreakGap)
            {
                EndSeize();
                return false;
            }
            if (Time.time - dragStart > DragSeconds || FlatDistance(dragGoal) < DragArrive)
            {
                BeginMaul();
                return true;
            }
            agent.isStopped = false;
            agent.speed = TravelSpeed;
            if (Time.time >= repathAt) { repathAt = Time.time + RepathEvery; agent.SetDestination(dragGoal); }
            if (Time.time >= nextPull)
            {
                nextPull = Time.time + PullEvery;
                if (gap > DragGap && seizing.TryGetComponent<KnockbackReceiver>(out var kb)) kb.KnockbackRpc(to / gap * DragPull);
            }
            if (Time.time >= nextBite)
            {
                nextBite = Time.time + BiteEvery;
                if (seizing.TryGetComponent<Health>(out var bitten)) bitten.ServerDamage(damage * DragBiteShare, transform.position, NetworkObjectId);
                PlayActionRpc(RigAction.Swing, 0.3f);
            }
            return true;
        }

        private void BeginMaul()
        {
            maulAt = Time.time + MaulWindup;
            agent.isStopped = true;
            PlayActionRpc(RigAction.CrushWind, MaulWindup);
            TellSpecial(MaulWindup);
            MaulTellRpc(seizing.transform.position, MaulWindup);
        }

        private void Maul()
        {
            maulAt = -1f;
            var victim = seizing != null ? seizing.GetComponent<Health>() : null;
            EndSeize();
            Mauls++;
            LastMaul = victim != null && victim.IsAlive ? victim.ServerDamage(damage * MaulShare, transform.position, NetworkObjectId) : 0f;
            PlayActionRpc(RigAction.CrushSlam, 0.5f);
            MaulRpc(victim != null ? victim.transform.position : transform.position);
        }

        public void ServerDebugBeginMaul()
        {
            if (IsServer && seizing != null && !Mauling) BeginMaul();
        }

        protected override void OnDied(Health h)
        {
            if (!IsDead && IsServer)
            {
                ClearTells();
                var dd = World.DungeonDirector.Instance;
                if (dd != null && !NoLoot)
                {
                    dd.ServerOfferRelics(transform.position + Vector3.up * 0.3f, transform.position);
                    dd.ServerDropLoot(transform.position + Vector3.up * 0.6f - transform.forward * 0.8f, LootKind.Gold, 60 + 20 * depthForLoot, transform.position);
                }
                dd?.ServerStalkerFell();
                FellRpc();
            }
            base.OnDied(h);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BreachRpc(Vector3 at)
        {
            Sfx.Play(Sound.Slam, at + Vector3.up, 0.8f, 0.5f);
            Sfx.Play(Sound.BoneBreak, at + Vector3.up, 0.8f, 0.5f);
            Vfx.Smoke(at, 5, 1.2f, 1.6f);
            Vfx.Embers(at + Vector3.up, 14, new Color(0.45f, 0.4f, 0.34f), 3f, 0.06f, 0.8f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GrabTellRpc(Vector3 from, Vector3 dir, float length, float seconds)
        {
            Telegraph.ShowLine(from, dir, length, GrabLaneWidth, seconds, this);
            Sfx.Play(Sound.Growl, from + Vector3.up * 1.6f, 0.9f, 0.35f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GrabRpc()
        {
            Telegraph.Cancel(this);
            Sfx.Play(Sound.Growl, transform.position + Vector3.up * 1.6f, 1f, 0.45f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void WhiffRpc(Vector3 at)
        {
            Telegraph.Cancel(this);
            Sfx.Play(Sound.Swing, at + Vector3.up, 0.9f, 0.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MaulTellRpc(Vector3 at, float seconds)
        {
            Telegraph.Show(at, MaulTellRadius, seconds, this);
            Sfx.Play(Sound.Roar, transform.position + Vector3.up * 1.8f, 0.9f, 0.5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MaulRpc(Vector3 at)
        {
            Telegraph.Cancel(this);
            Sfx.Play(Sound.Slam, at, 1f, 0.55f);
            Vfx.Smoke(at, 3, 0.8f, 1.2f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CancelTellRpc() => Telegraph.Cancel(this);

        [Rpc(SendTo.ClientsAndHost)]
        private void RetreatRpc(Vector3 at) => Sfx.Play(Sound.Whisper, at + Vector3.up * 1.6f, 0.9f, 0.4f);

        [Rpc(SendTo.ClientsAndHost)]
        private void VanishRpc(Vector3 at)
        {
            Sfx.Play(Sound.Slam, at + Vector3.up, 0.7f, 0.6f);
            Vfx.Smoke(at, 4, 1f, 1.4f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void FellRpc() => Progression.Deeds.Earn(Progression.Deeds.Deed.Stalker, "Ended the Stalker");
    }
}
