using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.Enemies
{
    public class WraithBrain : EnemyBrain
    {
        public const float EtherealTaken = 0.5f, SlipAfterKeening = 2.5f, WailChill = 2.5f;
        [SerializeField] private float preferredRange = 9f;
        [SerializeField] private float wailCooldown = 6.5f, wailWindup = 1.3f, wailRadius = 3f;
        [SerializeField] private float slipCooldown = 7f;

        private float nextWail, nextSlip, wailAt = -1f;
        private Vector3 wailSpot;

        public bool Pinned => IsStunned || health.Chilled.Value || health.Marked.Value || ClericKit.InConsecration(transform.position);

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            nextWail = Time.time + 3f;

            if (IsServer) health.IncomingModifiers.Add((dmg, from) => Pinned ? dmg : dmg * EtherealTaken);
        }

        protected override void Update()
        {
            if (HeldByStun()) return;

            if (Rig != null) Rig.transform.localPosition = new Vector3(0f, 0.25f + Mathf.Sin(Time.time * 2.1f + NetworkObjectId) * 0.12f, 0f);

            if (IsServer && !IsDead && wailAt > 0f)
            {
                agent.isStopped = true;
                if (Time.time >= wailAt) ResolveWail();
                return;
            }
            base.Update();
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            agent.stoppingDistance = preferredRange;

            if (distanceToTarget < 3.5f && Time.time >= nextSlip)
            {
                nextSlip = Time.time + slipCooldown;
                var away = transform.position - target.transform.position;
                away.y = 0f;
                var to = transform.position + Quaternion.Euler(0f, Random.Range(-50f, 50f), 0f) * away.normalized * 7f;
                if (NavMesh.SamplePosition(to, out var hit, 3f, NavMesh.AllAreas))
                {
                    var from = transform.position;
                    agent.Warp(hit.position);
                    SlipFxRpc(from, hit.position);
                    return true;
                }
            }

            if (TryPattern(BulletPattern.Hollow, distanceToTarget))
            {
                nextSlip = Mathf.Max(nextSlip, busyUntil + SlipAfterKeening);
                return true;
            }

            if (Time.time >= nextWail && distanceToTarget < 16f && CombatQuery.ClearLine(transform.position + Vector3.up * 1.5f, target))
            {
                ServerWail(target.transform.position);
                return true;
            }
            return false;
        }

        public void ServerWail(Vector3 at)
        {
            nextWail = Time.time + wailCooldown;
            wailAt = Time.time + wailWindup;
            wailSpot = at;
            busyUntil = wailAt + 0.5f;
            PlayActionRpc(RigAction.Cast, wailWindup);
            WailWarnRpc(wailSpot, wailRadius, wailWindup);
            TellSpecial(wailWindup);
        }

        public override void ServerStun(float seconds)
        {
            if (wailAt > 0f) { wailAt = -1f; CancelWailRpc(); }
            base.ServerStun(seconds);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CancelWailRpc() => Telegraph.Cancel(this);

        private void ResolveWail()
        {
            wailAt = -1f;
            foreach (var victim in CombatQuery.Circle(wailSpot, wailRadius, Team.Players))
            {
                if (victim.ServerDamage(damage * 1.7f, wailSpot + Vector3.up, NetworkObjectId) > 0f && victim.TryGetComponent<PlayerDebuffs>(out var deb)) deb.ServerFrostbite(WailChill);
            }
            WailFxRpc(wailSpot, wailRadius);
        }

        protected override void Strike()
        {
            if (target == null) return;
            var origin = transform.position + Vector3.up * 1.7f + transform.forward * 0.4f;
            var dir = AimDir(origin, 14f);
            Arrows.ServerFire(origin, dir, damage, Team.Players, NetworkObjectId, 14f);
            BoltRpc(origin, dir);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BoltRpc(Vector3 origin, Vector3 direction)
        {
            Arrows.SpawnVisual(origin, direction, ProjectileKind.ShadowBolt, 14f);
            Sfx.Play(Sound.Whisper, origin, 0.6f, 1.3f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void WailWarnRpc(Vector3 at, float radius, float seconds)
        {
            Telegraph.Show(at, radius, seconds, this, new Color(0.45f, 0.7f, 1f, 0.4f));
            Sfx.Play(Sound.Whisper, transform.position + Vector3.up * 1.8f, 1f, 0.55f);
            Sfx.Play(Sound.Shade, transform.position + Vector3.up * 1.8f, 1f, 0.75f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void WailFxRpc(Vector3 at, float radius)
        {
            var ghost = new Color(0.55f, 0.75f, 1f);
            Sfx.Play(Sound.Whisper, at + Vector3.up, 1f, 0.4f);
            Vfx.Ring(at, radius * 1.2f, ghost, 0.45f);
            Vfx.Embers(at + Vector3.up * 0.3f, 14, ghost, 4f, 0.05f, 0.7f);
            var local = NetworkPlayer.Local;
            if (local != null && Vector3.Distance(local.transform.position, at) < radius + 1f) local.AddShake(0.3f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SlipFxRpc(Vector3 from, Vector3 to)
        {
            var ghost = new Color(0.55f, 0.75f, 1f);
            Sfx.Play(Sound.Whisper, from + Vector3.up, 0.8f, 1.8f);
            Vfx.Embers(from + Vector3.up, 12, ghost, 2.5f, 0.05f, 0.6f);
            Vfx.Embers(to + Vector3.up, 12, ghost, 2.5f, 0.05f, 0.6f);
        }
    }
}
