using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public class ChainWardenBrain : EnemyBrain
    {
        public const float HookReach = 14f, HookMin = 4f, HookEvery = 9f, FirstHook = 3f, HookWindup = 0.9f, ReelSeconds = 1.2f, ReelStop = 2f, ReelGrace = 0.6f, ReelTick = 0.1f, MaxPull = 24f;
        public const float SlamRadius = 3.4f, SlamRise = 2f, HookRise = 3f, StaggerFraction = 0.08f, SnapStagger = 1.4f, SnapRecoil = 0.7f, SlamRecovery = 0.9f, ReelBusy = 0.9f;

        private Transform hand;
        private WeakPoint[] links;
        private float nextHook, hookAt = -1f, reelEnd = -1f, nextReelTick;
        private bool pulling;
        private PlayerLife victim;
        private bool reeling;

        public bool ChainOut => victim != null;
        public bool Reeling => reeling;
        public PlayerLife Victim => victim;
        public int Hooks { get; private set; }
        public int Snaps { get; private set; }
        public int Misses { get; private set; }
        public int Slams { get; private set; }
        public float LastSlam { get; private set; }
        public bool LastSlamLanded { get; private set; }
        public float LastSlamGap { get; private set; }
        public float PeakPull { get; private set; }

        public float SlamHit => World.DungeonDirector.TestMode && !CrushInTests ? damage * 1.8f : Difficulty.ChainSlam(scaledPlayersBase, depthForLoot);

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (Rig != null)
            {
                if (Rig.ArmR != null) hand = Rig.ArmR.Find("Grip/HookHand");
                links = Rig.Torso != null ? Rig.Torso.GetComponentsInChildren<WeakPoint>(true) : null;
            }
            if (!IsServer) return;
            nextHook = Time.time + FirstHook;
            health.DamagedServer += OnHit;
        }

        public Vector3 LinkAt(int i) => links != null && i >= 0 && i < links.Length ? links[i].transform.position : transform.position;

        private Vector3 Hand => hand != null ? hand.position : transform.position + Vector3.up * 1.3f;

        private PlayerLife PickVictim()
        {
            PlayerLife best = null;
            float bestSq = HookMin * HookMin;
            foreach (var p in PlayerLife.All)
            {
                if (p == null || !p.Targetable || (p.TryGetComponent<PlayerDebuffs>(out var deb) && deb.Seized)) continue;
                var d = p.transform.position - transform.position;
                if (Mathf.Abs(d.y) > HookRise) continue;
                d.y = 0f;
                float sq = d.sqrMagnitude;
                if (sq <= bestSq || sq > HookReach * HookReach || !CombatQuery.ClearLine(Hand, p.Health)) continue;
                bestSq = sq;
                best = p;
            }
            return best;
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            if (ChainOut || Time.time < nextHook) return false;
            var pick = PickVictim();
            if (pick == null) return false;
            BeginHook(pick);
            return true;
        }

        private void BeginHook(PlayerLife pick)
        {
            Hooks++;
            victim = pick;
            reeling = false;
            nextHook = Time.time + HookEvery;
            hookAt = Time.time + HookWindup;
            busyUntil = hookAt + ReelSeconds + ReelBusy;
            agent.isStopped = true;
            var to = pick.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(to);
            if (links != null)
                foreach (var link in links)
                    if (link != null) link.gameObject.SetActive(true);
            PlayActionRpc(RigAction.Hook, HookWindup);
            TellSpecial(HookWindup + ReelSeconds);
            HookRpc(pick.NetworkObjectId, HookWindup);
        }

        public void ServerDebugHook(PlayerLife pick)
        {
            if (IsServer && !ChainOut && pick != null) BeginHook(pick);
        }

        protected override void Update()
        {
            if (HeldByStun()) return;
            if (IsServer && !IsDead && ChainOut) TickChain();
            if (ChainOut) PlaceLinks();
            base.Update();
        }

        private void TickChain()
        {
            if (victim == null || !victim.Targetable)
            {
                Snap(false);
                return;
            }
            if (!reeling)
            {
                if (Time.time < hookAt) return;
                if (victim.Evading || !CombatQuery.ClearLine(Hand, victim.Health))
                {
                    Misses++;
                    Snap(false);
                    return;
                }
                reeling = true;
                PeakPull = 0f;
                reelEnd = Time.time + ReelSeconds;
                nextReelTick = Time.time;
                PlayActionRpc(RigAction.Haul, ReelSeconds);
                ReelRpc(transform.position, ReelSeconds);
            }
            var flat = victim.transform.position - transform.position;
            flat.y = 0f;
            if (Time.time >= reelEnd && (flat.magnitude <= ReelStop + 0.6f || Time.time >= reelEnd + ReelGrace))
            {
                Slam();
                return;
            }
            if (Time.time < nextReelTick) return;
            nextReelTick = Time.time + ReelTick;
            var pull = transform.position - victim.transform.position;
            pull.y = 0f;
            float gap = pull.magnitude;
            if (!victim.TryGetComponent<KnockbackReceiver>(out var kb)) return;
            float speed = gap <= ReelStop ? 0f : Mathf.Min(MaxPull, (gap - ReelStop) / Mathf.Max(0.1f, reelEnd - Time.time) + 2f);
            kb.PullRpc(gap > 0.01f ? pull / gap * speed : Vector3.zero);
            PeakPull = Mathf.Max(PeakPull, speed);
            pulling = true;
        }

        private void Slam()
        {
            var at = transform.position;
            bool landed = false;
            LastSlam = 0f;
            LastSlamGap = -1f;
            if (victim != null)
            {
                var d = victim.transform.position - at;
                float rise = Mathf.Abs(d.y);
                d.y = 0f;
                LastSlamGap = d.magnitude;
                if (rise <= SlamRise && d.magnitude <= SlamRadius)
                {
                    landed = true;
                    LastSlam = victim.Health.ServerDamage(SlamHit, at, NetworkObjectId);
                }
            }
            LastSlamLanded = landed;
            Slams++;
            EndChain();
            busyUntil = Time.time + SlamRecovery;
            PlayActionRpc(RigAction.CrushSlam, 0.5f);
            SlamRpc(at, landed);
        }

        private void EndChain()
        {
            if (pulling && victim != null && victim.TryGetComponent<KnockbackReceiver>(out var kb)) kb.PullRpc(Vector3.zero);
            pulling = false;
            victim = null;
            reeling = false;
            hookAt = -1f;
            reelEnd = -1f;
            HideLinks();
            ReleaseRpc();
        }

        private void Snap(bool recoil)
        {
            if (!ChainOut) return;
            Snaps++;
            var mid = victim != null ? (Hand + victim.transform.position) * 0.5f : Hand;
            EndChain();
            SnapRpc(mid);
            if (!recoil) return;
            busyUntil = Time.time + SnapRecoil;
            agent.isStopped = true;
            PlayActionRpc(RigAction.Stagger, SnapRecoil);
        }

        private void OnHit(float lost, ulong by)
        {
            if (!ChainOut || IsDead) return;
            if (links != null)
                foreach (var link in links)
                    if (link != null && HitZones.StruckWeak(link)) { Snap(true); return; }
            if (lost >= health.Max.Value * StaggerFraction) ServerStun(SnapStagger);
        }

        public override void ServerStun(float seconds)
        {
            Snap(false);
            base.ServerStun(seconds);
        }

        protected override void OnDied(Health h)
        {
            if (!IsDead) Snap(false);
            base.OnDied(h);
        }

        public override void OnNetworkDespawn()
        {
            HookChain.Detach(transform);
            Telegraph.Cancel(this);
            base.OnNetworkDespawn();
        }

        private void PlaceLinks()
        {
            if (!IsServer || links == null || victim == null) return;
            var start = Hand;
            var end = victim.transform.position + Vector3.up;
            float reach = reeling ? 1f : Mathf.Clamp01(1f - (hookAt - Time.time) / HookWindup);
            for (int i = 0; i < links.Length; i++)
            {
                if (links[i] == null) continue;
                links[i].transform.position = Vector3.Lerp(start, Vector3.Lerp(start, end, reach), (i + 0.5f) / links.Length);
            }
        }

        private void HideLinks()
        {
            if (links == null) return;
            foreach (var link in links)
                if (link != null) link.gameObject.SetActive(false);
        }

        private Transform VictimTransform(ulong id) =>
            NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var obj) ? obj.transform : null;

        [Rpc(SendTo.ClientsAndHost)]
        private void HookRpc(ulong victimId, float throwSeconds)
        {
            var to = VictimTransform(victimId);
            if (to != null) HookChain.Attach(transform, to, throwSeconds);
            Sfx.Play(Sound.Chain, transform.position + Vector3.up * 1.3f, 0.9f, 0.7f);
            Telegraph.ShowLine(transform.position + Vector3.up * 0.05f, to != null ? (to.position - transform.position).normalized : transform.forward, HookReach, 1f, throwSeconds, this);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ReelRpc(Vector3 at, float seconds)
        {
            Telegraph.Cancel(this);
            Telegraph.Show(at + Vector3.up * 0.05f, SlamRadius, seconds, this);
            Sfx.Play(Sound.Chain, at + Vector3.up * 1.3f, 1f, 0.5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ReleaseRpc()
        {
            HookChain.Detach(transform);
            Telegraph.Cancel(this);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SnapRpc(Vector3 at)
        {
            HookChain.Detach(transform);
            Telegraph.Cancel(this);
            Sfx.Play(Sound.Shatter, at, 1f, 1.4f);
            Sfx.Play(Sound.Chain, at, 0.9f, 1.3f);
            Vfx.Embers(at, 20, new Color(1f, 0.55f, 0.2f), 5f, 0.05f, 0.7f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SlamRpc(Vector3 at, bool landed)
        {
            Sfx.Play(Sound.Slam, at, 1f, 0.5f);
            Vfx.Ring(at + Vector3.up * 0.05f, SlamRadius, new Color(1f, 0.3f, 0.1f), 0.5f);
            Vfx.Smoke(at, 4, 1f, 1.4f);
            var local = NetworkPlayer.Local;
            if (landed && local != null && Vector3.Distance(local.transform.position, at) < SlamRadius + 1f) local.AddShake(0.5f);
        }
    }
}
