using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public class WitheringHagBrain : EnemyBrain
    {
        [SerializeField] private float preferredRange = 10f, eyeCooldown = 10f, eyeWindup = 1.3f;
        public const float EyeLength = 16f, EyeWidth = 1.7f, CurseSeconds = 9f, EyeMinRange = 4f;
        public const float SnareInner = 1.7f, SnareOuter = 4f, SnareAhead = 2.3f, SnareWindup = 1.1f, SnareCooldown = 9f, SnareRange = 7f, SnareRoot = 1.3f, SnareShare = 0.7f;
        private static readonly Color Thorn = new Color(0.3f, 0.42f, 0.14f);
        public static readonly Color EyeColor = new Color(0.62f, 0.85f, 0.25f);
        private float nextEye, eyeAt = -1f, nextSnare, snareAt = -1f;
        private Vector3 snareSpot;
        private Vector3 eyeFrom, eyeDir;

        public int Gazes { get; private set; }
        public int Cursed { get; private set; }
        public int Snares { get; private set; }
        public int Snared { get; private set; }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            nextEye = Time.time + 3f;
            nextSnare = Time.time + 1.5f;
        }

        protected override void Strike()
        {
            if (target == null) return;
            var origin = transform.position + Vector3.up * 1.5f + transform.forward * 0.4f;
            var dir = AimDir(origin, 14f);
            Arrows.ServerFire(origin, dir, damage, Team.Players, NetworkObjectId, 14f);
            BoltRpc(origin, dir);
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            agent.stoppingDistance = preferredRange;
            if (target == null) return false;
            if (distanceToTarget < SnareRange && Time.time >= nextSnare && CombatQuery.ClearLine(transform.position + Vector3.up * 1.5f, target))
            {
                ServerSnare(SnareCentre(target.transform.position));
                return true;
            }
            if (Time.time < nextEye || distanceToTarget < EyeMinRange || distanceToTarget > EyeLength - 1f) return false;
            if (target.TryGetComponent<PlayerDebuffs>(out var held) && held.Rooted) return false;
            if (!CombatQuery.ClearLine(transform.position + Vector3.up * 1.5f, target)) return false;
            BeginGaze(target.transform.position, eyeWindup);
            return true;
        }

        // Set a little in front of the target, so the safe middle is in view instead of under their feet.
        public Vector3 SnareCentre(Vector3 victim) => victim + Vector3.ClampMagnitude(Vector3.Scale(transform.position - victim, new Vector3(1f, 0f, 1f)), SnareAhead);

        public void ServerSnare(Vector3 around)
        {
            nextSnare = Time.time + SnareCooldown;
            nextEye = Mathf.Max(nextEye, Time.time + SnareWindup + SnareRoot + 1f);
            snareSpot = around;
            snareAt = Time.time + SnareWindup;
            busyUntil = snareAt + 0.6f;
            PlayActionRpc(RigAction.Summon, SnareWindup);
            TellSpecial(SnareWindup);
            SnareWarnRpc(around);
        }

        private void SpringSnare()
        {
            snareAt = -1f;
            Snares++;
            foreach (var victim in CombatQuery.Circle(snareSpot, SnareOuter, Team.Players))
            {
                var off = victim.transform.position - snareSpot;
                off.y = 0f;
                if (off.magnitude < SnareInner) continue;
                if (victim.Tag("Briar").ServerDamage(damage * SnareShare, snareSpot + Vector3.up, NetworkObjectId) > 0f &&
                    victim.TryGetComponent<PlayerDebuffs>(out var deb) && DisableGap.Root(deb, SnareRoot)) Snared++;
            }
            SnareRpc(snareSpot);
        }

        private void BeginGaze(Vector3 at, float windup)
        {
            nextEye = Time.time + eyeCooldown;
            eyeFrom = transform.position;
            eyeDir = at - eyeFrom; eyeDir.y = 0f;
            if (eyeDir.sqrMagnitude < 0.01f) eyeDir = transform.forward;
            eyeDir.Normalize();
            transform.rotation = Quaternion.LookRotation(eyeDir);
            eyeAt = Time.time + windup;
            busyUntil = eyeAt + 0.4f;
            PlayActionRpc(RigAction.Cast, windup);
            GazeWarnRpc(eyeFrom, eyeDir, windup);
        }

        public void ServerDebugGaze(Vector3 at, float windup) => BeginGaze(at, windup);

        private bool InLane(Health h)
        {
            var d = h.transform.position - eyeFrom; d.y = 0f;
            float along = Vector3.Dot(d, eyeDir);
            if (along < 0f || along > EyeLength) return false;
            float side = (d - eyeDir * along).magnitude;
            return side <= EyeWidth * 0.5f + h.BodyRadius;
        }

        protected override void Update()
        {
            if (HeldByStun()) return;
            if (IsServer && !IsDead && snareAt > 0f && Time.time >= snareAt) SpringSnare();
            if (IsServer && !IsDead && eyeAt > 0f && Time.time >= eyeAt)
            {
                eyeAt = -1f;
                Gazes++;
                foreach (var p in PlayerLife.All)
                {
                    if (p == null || !p.Targetable || !InLane(p.Health)) continue;
                    p.Health.Tag("Evil eye").ServerDamage(damage * 0.5f, eyeFrom + Vector3.up, NetworkObjectId);
                    if (p.TryGetComponent<PlayerDebuffs>(out var deb) && deb.ServerAccurse(CurseSeconds, NetworkObjectId)) Cursed++;
                }
                GazeRpc(eyeFrom, eyeDir);
            }
            base.Update();
        }

        public override void ServerStun(float seconds)
        {
            if (eyeAt > 0f || snareAt > 0f) CancelRpc();
            eyeAt = snareAt = -1f;
            base.ServerStun(seconds);
        }

        protected override void OnDied(Health h)
        {
            if (eyeAt > 0f || snareAt > 0f) CancelRpc();
            eyeAt = snareAt = -1f;
            base.OnDied(h);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BoltRpc(Vector3 origin, Vector3 dir)
        {
            Arrows.SpawnVisual(origin, dir, ProjectileKind.ShadowBolt, 14f);
            Sfx.Play(Sound.Whisper, origin, 0.5f, 1.5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GazeWarnRpc(Vector3 from, Vector3 dir, float seconds)
        {
            Telegraph.ShowLine(from, dir, EyeLength, EyeWidth, seconds, this, new Color(EyeColor.r, EyeColor.g, EyeColor.b, 0.26f));
            Sfx.Play(Sound.Whisper, transform.position + Vector3.up * 1.5f, 0.8f, 0.7f);
            Vfx.Embers(transform.position + Vector3.up * 1.7f + transform.forward * 0.2f, 6, EyeColor, 1.5f, 0.04f, 0.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SnareWarnRpc(Vector3 at)
        {
            Telegraph.ShowRing(at, SnareInner, SnareOuter, SnareWindup, this);
            Telegraph.ShowSafe(at, SnareInner, SnareWindup, Rig);
            Sfx.Play(Sound.Creak, at, 0.9f, 0.7f);
            Vfx.Embers(transform.position + Vector3.up * 1.7f, 8, EyeColor, 2f, 0.05f, 0.7f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SnareRpc(Vector3 at)
        {
            var floor = Vfx.Floor(at);
            Vfx.IceSpikes(floor, SnareInner * 1.9f, 16, Thorn);
            Vfx.IceSpikes(floor, SnareOuter * 1.05f, 34, Thorn);
            Sfx.Play(Sound.BoneBreak, at, 0.9f, 0.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CancelRpc()
        {
            Telegraph.Cancel(this);
            if (Rig != null) Telegraph.Cancel(Rig);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GazeRpc(Vector3 from, Vector3 dir)
        {
            for (float z = 1f; z < EyeLength; z += 1.4f)
                Vfx.Embers(Vfx.Floor(from + dir * z) + Vector3.up * Random.Range(0.4f, 1.6f), 1, EyeColor, 1.2f, 0.05f, 0.7f);
            Sfx.Play(Sound.Shade, from + Vector3.up * 1.5f, 0.8f, 0.6f);
        }
    }
}
