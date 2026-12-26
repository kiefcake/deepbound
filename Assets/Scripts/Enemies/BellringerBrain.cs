using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public class BellringerBrain : EnemyBrain
    {
        [SerializeField] private float tollCooldown = 11f, tollWindup = 1.2f;
        public const float TollSpeed = 8.5f, TollReach = 13f, TollSilence = 3f;
        private float nextToll, tollAt = -1f;
        private readonly List<ExpandingRing> rings = new List<ExpandingRing>();

        public int Tolls { get; private set; }
        public int Silenced { get; private set; }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            nextToll = Time.time + 4f;
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            if (Time.time < nextToll || distanceToTarget > 10f || target == null) return false;
            BeginToll(tollWindup);
            return true;
        }

        private void BeginToll(float windup)
        {
            nextToll = Time.time + tollCooldown;
            tollAt = Time.time + windup;
            busyUntil = tollAt + 0.5f;
            agent.isStopped = true;
            PlayActionRpc(RigAction.Slam, windup + 0.2f);
            TollWarnRpc(transform.position, windup);
        }

        public void ServerDebugToll(float windup) => BeginToll(windup);

        protected override void Update()
        {
            if (IsServer && !IsDead) TickRings();
            if (HeldByStun()) return;
            if (IsServer && !IsDead && tollAt > 0f && Time.time >= tollAt)
            {
                tollAt = -1f;
                Tolls++;
                rings.Add(new ExpandingRing(transform.position, TollSpeed, TollReach, Time.time));
                TollRpc(transform.position);
            }
            base.Update();
        }

        private void TickRings()
        {
            for (int i = rings.Count - 1; i >= 0; i--)
            {
                var w = rings[i];
                w.Advance();
                if (w.Spent) rings.RemoveAt(i);
                foreach (var p in PlayerLife.All)
                {
                    if (!w.Strikes(p, out var outward)) continue;
                    p.Health.Tag("Toll").ServerDamage(damage * 0.4f, w.Origin + Vector3.up, NetworkObjectId);
                    if (p.TryGetComponent<PlayerDebuffs>(out var deb) && DisableGap.Silence(deb, TollSilence)) Silenced++;
                    if (p.TryGetComponent<KnockbackReceiver>(out var kb)) kb.KnockbackRpc(outward * 4f + Vector3.up * 1.5f);
                }
            }
        }

        public override void ServerStun(float seconds)
        {
            if (tollAt > 0f) { tollAt = -1f; CancelRpc(); }
            base.ServerStun(seconds);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void TollWarnRpc(Vector3 at, float seconds)
        {
            Telegraph.Show(at, 2.4f, seconds, this, new Color(PlayerDebuffs.SilenceColor.r, PlayerDebuffs.SilenceColor.g, PlayerDebuffs.SilenceColor.b, 0.26f));
            Sfx.Play(Sound.Chain, at + Vector3.up * 2f, 0.6f, 0.7f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CancelRpc() => Telegraph.Cancel(this);

        [Rpc(SendTo.ClientsAndHost)]
        private void TollRpc(Vector3 origin)
        {
            ShockwaveRing.Spawn(origin, TollSpeed, TollReach, PlayerDebuffs.SilenceColor);
            Sfx.Play(Sound.Toll, origin + Vector3.up * 2f, 1f, 0.75f);
            var local = NetworkPlayer.Local;
            if (local != null && Vector3.Distance(local.transform.position, origin) < 12f) local.AddShake(0.2f);
        }
    }
}
