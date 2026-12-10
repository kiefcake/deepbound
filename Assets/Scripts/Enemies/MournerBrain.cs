using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public class MournerBrain : EnemyBrain
    {
        public const float WatchAngle = 60f, WatchRange = 45f;

        public readonly NetworkVariable<bool> Seen = new NetworkVariable<bool>(true);

        private float nextScrape;

        public const float StatueMinWindup = 0.45f;

        protected override void BeginAttack()
        {
            windup = Mathf.Max(windup, StatueMinWindup);
            base.BeginAttack();
            if (WindingUp) GrindRpc();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GrindRpc()
        {
            Sfx.Play(Sound.Rattle, transform.position + Vector3.up, 1f, 0.35f);
            Sfx.Play(Sound.Whisper, transform.position + Vector3.up * 1.6f, 1f, 0.6f);
        }
        private Vector3 lastPos;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            Seen.OnValueChanged += (_, now) => ApplyPose(now);
            lastPos = transform.position;
            ApplyPose(Seen.Value);
        }

        public static bool Watched(Health self)
        {
            foreach (var p in PlayerLife.All)
                if (Watches(p, self)) return true;
            return false;
        }

        public static bool Watches(PlayerLife p, Health self)
        {
            if (p == null || !p.Health.IsAlive && !p.Downed.Value || p.Soul.Value) return false;
            var eye = p.transform.position + Vector3.up * 1.6f;
            var to = self.Center - eye;
            if (to.magnitude > WatchRange) return false;
            var flatTo = new Vector3(to.x, 0f, to.z);
            var flatFwd = new Vector3(p.transform.forward.x, 0f, p.transform.forward.z);
            if (flatTo.sqrMagnitude < 0.01f) return false;
            float angle = Vector3.Angle(flatFwd, flatTo);
            bool mirrored = angle >= 180f - Deepbound.Loot.Curios.MirrorWatchAngle && p.TryGetComponent<Flasks>(out var shard) && shard.MirrorRaised;
            return (angle <= WatchAngle || mirrored) && CombatQuery.ClearLine(eye, self);
        }

        protected override void Update()
        {
            if (HeldByStun()) return;
            if (Rig != null && IsDead && !Rig.enabled) Rig.enabled = true;

            if (!IsDead && !Seen.Value)
            {
                float moved = (transform.position - lastPos).magnitude;
                if (moved > 0.02f && Time.time >= nextScrape)
                {
                    nextScrape = Time.time + 0.55f;
                    Sfx.Play(Sound.Rattle, transform.position + Vector3.up, 0.75f, 0.42f);
                }
            }
            lastPos = transform.position;

            if (!IsServer || IsDead) { if (!IsServer) base.Update(); return; }

            bool seen = Watched(health);
            if (Seen.Value != seen) Seen.Value = seen;
            if (seen)
            {
                if (agent.enabled && agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                    agent.velocity = Vector3.zero;
                }
                if (WindingUp) CancelWindup();
                return;
            }
            base.Update();
        }

        private void ApplyPose(bool seen)
        {
            if (Rig == null || IsDead) return;
            Rig.enabled = !seen;
            if (!seen || Rig.ArmL == null || Rig.ArmR == null) return;

            var local = NetworkPlayer.Local;
            bool close = local != null && Vector3.Distance(local.transform.position, transform.position) < 5f;
            if (close)
            {
                Rig.ArmL.localRotation = Quaternion.Euler(-95f, 8f, 0f);
                Rig.ArmR.localRotation = Quaternion.Euler(-85f, -8f, 0f);
                if (Rig.Head != null) Rig.Head.localRotation = Quaternion.Euler(-10f, 0f, 0f);
            }
            else
            {
                Rig.ArmL.localRotation = Quaternion.Euler(-150f, -30f, 20f);
                Rig.ArmR.localRotation = Quaternion.Euler(-150f, 30f, -20f);
                if (Rig.Head != null) Rig.Head.localRotation = Quaternion.Euler(28f, 0f, 0f);
            }
            if (Rig.Torso != null) Rig.Torso.localRotation = Quaternion.Euler(close ? 12f : 8f, 0f, 0f);
        }
    }
}
