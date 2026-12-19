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
        public const float DragSeconds = 6f, DragPace = 0.7f, DragGap = 1.3f, DragPull = 5.2f, DragBiteShare = 0.3f, MaulShare = 1.4f, DragBreakGap = 6f;
        public const float RetreatPace = 1.5f, RetreatLimit = 9f, ArriveRange = 1.4f, VanishSeconds = 0.9f, BreachSeconds = 1.6f;
        public const float DragReachFar = 18f, DragReachMid = 12f, DragReachNear = 8f;

        protected override LootTable Loot => LootTable.Elite;
        protected override bool TakesTurns => false;

        private float engageStart = -1f, taken, retargetAt, breachAt = -1f, vanishAt = -1f, retreatBy, dragStart, nextPull, nextBite;
        private Vector3 retreatGoal, dragGoal;
        private Health prey;

        public bool Retreating { get; private set; }
        public int Engagements { get; private set; }
        public int Withdrawals { get; private set; }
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
            if (prey != null && PlayerLife.CanTarget(prey) && (Time.time < retargetAt || seizing != null)) return prey;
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
                engageStart = Time.time;
                taken = 0f;
                Engagements++;
                return;
            }
            if (Time.time - engageStart >= EngageSeconds) BeginRetreat();
        }

        private void OnHurt(float lost, ulong by)
        {
            if (Retreating || IsDead) return;
            taken += lost;
            if (engageStart < 0f) { engageStart = Time.time; Engagements++; }
            if (taken >= health.Max.Value * RetreatShare) BeginRetreat();
        }

        private void BeginRetreat()
        {
            Retreating = true;
            Withdrawals++;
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
            agent.isStopped = false;
            agent.speed = moveSpeed * RetreatPace;
            if (Time.time >= repathAt) { repathAt = Time.time + 0.3f; agent.SetDestination(retreatGoal); }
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
            if (Retreating || !CanGrab || distanceToTarget > SeizeReach || target == null) return false;
            if (!BeginSeize(target, PlayerDebuffs.SeizeDrag)) return false;
            if (engageStart < 0f) { engageStart = Time.time; taken = 0f; Engagements++; }
            dragStart = Time.time;
            nextPull = nextBite = Time.time + 0.4f;
            dragGoal = DragDestination(seizing.GetComponent<PlayerLife>());
            PlayActionRpc(RigAction.Grab, 0.45f);
            GrabRpc();
            return true;
        }

        public bool ServerDebugSeize(Health victim)
        {
            if (!IsServer || IsDead) return false;
            ResetGrabCooldown();
            target = victim;
            prey = victim;
            return ChooseSpecialAttack(0f);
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
            foreach (float reach in new[] { DragReachFar, DragReachMid, DragReachNear })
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
            if (!SeizeHolds()) return false;
            var to = transform.position - seizing.transform.position;
            to.y = 0f;
            float gap = to.magnitude;
            if (gap > DragBreakGap) { EndSeize(); return false; }
            if (Time.time - dragStart > DragSeconds || FlatDistance(dragGoal) < 1.5f)
            {
                Maul();
                return false;
            }
            agent.isStopped = false;
            agent.speed = moveSpeed * DragPace;
            if (Time.time >= repathAt) { repathAt = Time.time + 0.3f; agent.SetDestination(dragGoal); }
            if (Time.time >= nextPull)
            {
                nextPull = Time.time + 0.1f;
                if (gap > DragGap && seizing.TryGetComponent<KnockbackReceiver>(out var kb)) kb.KnockbackRpc(to / gap * DragPull);
            }
            if (Time.time >= nextBite)
            {
                nextBite = Time.time + 1f;
                if (seizing.TryGetComponent<Health>(out var bitten)) bitten.ServerDamage(damage * DragBiteShare, transform.position, NetworkObjectId);
                PlayActionRpc(RigAction.Swing, 0.3f);
            }
            return true;
        }

        private void Maul()
        {
            var victim = seizing != null ? seizing.GetComponent<Health>() : null;
            EndSeize();
            if (victim != null && victim.IsAlive) victim.ServerDamage(damage * MaulShare, transform.position, NetworkObjectId);
            PlayActionRpc(RigAction.CrushSlam, 0.5f);
        }

        protected override void OnDied(Health h)
        {
            if (!IsDead && IsServer)
            {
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
        private void GrabRpc() => Sfx.Play(Sound.Growl, transform.position + Vector3.up * 1.6f, 1f, 0.45f);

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
