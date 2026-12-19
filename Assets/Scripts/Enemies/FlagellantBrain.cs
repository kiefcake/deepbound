using Deepbound.Art;
using Deepbound.Combat;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public class FlagellantBrain : EnemyBrain
    {
        public const int MaxRage = 5;
        public const float RagePerStack = 0.08f, LashWindup = 0.85f, LashGap = 0.5f, LashDash = 2.4f, LashDashSeconds = 0.16f, LashReach = 3.2f, LashArc = 110f, LashDamage = 0.8f, LashRange = 9f;
        private const int Lashes = 3;

        public readonly NetworkVariable<byte> Stacks = new NetworkVariable<byte>();

        private Transform[] welts;
        private int lashesLeft;
        private float lashAt = -1f, dashUntil;
        private Vector3 lashDir;
        private Color baseGlow;

        public bool Lashing => lashesLeft > 0;
        public int Frenzies { get; private set; }

        protected override float RageScale => 1f + RagePerStack * Stacks.Value;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            welts = new Transform[CharacterArt.RageWeltGroups];
            if (Rig != null)
            {
                baseGlow = Rig.GlowColor;
                for (int i = 0; i < welts.Length; i++) welts[i] = Rig.Torso.Find(CharacterArt.RageWeltsName + i);
            }
            Stacks.OnValueChanged += (_, now) => ShowRage(now);
            ShowRage(Stacks.Value);
            if (IsServer) health.DamagedServer += OnHit;
        }

        private void OnHit(float lost, ulong by)
        {
            if (lost > 0f && Stacks.Value < MaxRage) SetRage(Stacks.Value + 1);
        }

        private void SetRage(int stacks)
        {
            Stacks.Value = (byte)stacks;
            PacePhase = 1f / (1f + RagePerStack * stacks);
        }

        private void ShowRage(int stacks)
        {
            if (welts == null) return;
            for (int i = 0; i < welts.Length; i++)
                if (welts[i] != null) welts[i].gameObject.SetActive(i < stacks);
            if (Rig == null) return;
            Rig.Agitation = stacks / (float)MaxRage;
            Rig.GlowColor = Color.Lerp(baseGlow, new Color(1f, 0.1f, 0.05f), stacks / (float)MaxRage);
            Rig.RefreshGlow();
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            if (Stacks.Value < MaxRage || target == null || distanceToTarget > LashRange) return false;
            BeginFrenzy();
            return true;
        }

        public void ServerDebugStacks(int stacks) { if (IsServer) SetRage(Mathf.Clamp(stacks, 0, MaxRage)); }

        private void BeginFrenzy()
        {
            Frenzies++;
            lashesLeft = Lashes;
            lashAt = Time.time + LashWindup;
            busyUntil = lashAt + Lashes * LashGap + 0.8f;
            agent.isStopped = true;
            Aim();
            PlayActionRpc(RigAction.WindHeavy, LashWindup);
            TellSpecial(LashWindup);
            LashWarnRpc(transform.position, lashDir, LashWindup);
        }

        private void Aim()
        {
            if (target != null)
            {
                var to = target.transform.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f) lashDir = to.normalized;
            }
            if (lashDir.sqrMagnitude < 0.01f) lashDir = transform.forward;
            transform.rotation = Quaternion.LookRotation(lashDir);
        }

        protected override void Update()
        {
            if (HeldByStun()) return;
            if (IsServer && !IsDead && Lashing) TickLash();
            base.Update();
        }

        private void TickLash()
        {
            if (Time.time < dashUntil) ServerDrift(lashDir * (LashDash / LashDashSeconds) * Time.deltaTime);
            if (lashAt < 0f || Time.time < lashAt) return;
            Aim();
            dashUntil = Time.time + LashDashSeconds;
            lashesLeft--;
            PlayActionRpc(RigAction.Lash, 0.35f);
            var origin = transform.position + Vector3.up * 1.2f;
            foreach (var victim in CombatQuery.Arc(origin, lashDir, LashReach + LashDash * 0.5f, LashArc, Team.Players))
                victim.ServerDamage(damage * LashDamage, transform.position, NetworkObjectId);
            LashRpc(transform.position + lashDir * 1.4f);
            if (lashesLeft > 0)
            {
                lashAt = Time.time + LashGap;
                LashWarnRpc(transform.position + lashDir * LashDash, lashDir, LashGap * 0.8f);
                return;
            }
            lashAt = -1f;
            SetRage(0);
            busyUntil = Time.time + 0.8f;
            recoverPoseAt = Time.time + 0.35f;
        }

        public override void ServerStun(float seconds)
        {
            if (Lashing) CancelRpc();
            lashesLeft = 0;
            lashAt = -1f;
            dashUntil = 0f;
            if (Stacks.Value > 0) SetRage(0);
            base.ServerStun(seconds);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void LashWarnRpc(Vector3 from, Vector3 dir, float seconds)
        {
            Telegraph.ShowCone(from, dir, LashArc, LashReach + LashDash * 0.5f, seconds, this);
            Sfx.Play(Sound.WarCry, transform.position + Vector3.up * 1.5f, 0.6f, 1.5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CancelRpc() => Telegraph.Cancel(this);

        [Rpc(SendTo.ClientsAndHost)]
        private void LashRpc(Vector3 at)
        {
            Sfx.Play(Sound.Swing, at + Vector3.up, 0.9f, 1.4f);
            Vfx.Ring(at + Vector3.up * 0.1f, 2.2f, new Color(1f, 0.2f, 0.1f), 0.3f);
            Vfx.Embers(at + Vector3.up, 8, new Color(1f, 0.2f, 0.1f), 4f, 0.04f, 0.4f);
        }
    }
}
