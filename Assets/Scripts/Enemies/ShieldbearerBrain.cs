using Deepbound.Art;
using Deepbound.Combat;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public class ShieldbearerBrain : EnemyBrain
    {
        [SerializeField] private float frontalTaken = 0.15f, frontArc = 70f;
        private float lastClang;

        public readonly NetworkVariable<double> GuardDownUntil = new NetworkVariable<double>();

        public bool GuardDown => NetworkManager != null && NetworkManager.IsListening && NetworkManager.ServerTime.Time < GuardDownUntil.Value;

        public bool ShieldUp => (Status.Value & 1) == 0 && !GuardDown && !IsDead;

        public void ServerBreakGuard(float seconds)
        {
            if (IsDead) return;
            bool wasUp = !GuardDown;
            GuardDownUntil.Value = System.Math.Max(GuardDownUntil.Value, NetworkManager.ServerTime.Time + seconds);
            if (wasUp) GuardBrokenRpc();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GuardBrokenRpc()
        {
            var at = transform.position + transform.forward * 0.5f + Vector3.up * 1.2f;
            Sfx.Play(Sound.Block, at, 1f, 0.6f);
            Sfx.Play(Sound.Bash, at, 0.8f, 0.7f);
            Vfx.Embers(at, 12, new Color(1f, 0.85f, 0.55f), 4f, 0.05f, 0.5f);
            UI.GameHud.ShowCombo(at + Vector3.up * 0.9f, "SHIELD BROKEN", new Color(1f, 0.85f, 0.55f));
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (IsServer) health.IncomingModifiers.Add(Shield);
        }

        private float Shield(float damage, Vector3 from)
        {
            if (IsStunned || GuardDown) return damage;
            var to = from - transform.position;
            to.y = 0f;

            if (to.magnitude < 0.8f) return damage;
            if (Vector3.Angle(transform.forward, to) > frontArc) return damage;
            if (Time.time - lastClang > 0.25f)
            {
                lastClang = Time.time;
                ClangRpc();
            }
            return damage * frontalTaken;
        }

        protected override void Update()
        {
            if (HeldByStun()) return;
            if (Rig != null) Rig.Blocking = ShieldUp;
            base.Update();
        }

        protected override void Strike()
        {
            if (target == null) return;
            PlayActionRpc(RigAction.Bash, 0.35f);
            float arc = CrushLanding ? MoveArc : 90f, reach = CrushLanding ? MoveReach : attackRange + 0.4f;
            foreach (var victim in CombatQuery.Arc(transform.position + Vector3.up, transform.forward, reach, arc, Team.Players))
            {
                victim.ServerDamage(StrikeDamage, transform.position, NetworkObjectId);
                var push = victim.transform.position - transform.position;
                push.y = 0f;
                if (victim.TryGetComponent<Player.KnockbackReceiver>(out var k)) k.KnockbackRpc(push.normalized * (CrushLanding ? CrushKnock : 8f) + Vector3.up * 2f);
            }
            if (CrushLanding) LandCrush(transform.position + transform.forward * 1.2f);
            ShoveFxRpc();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ClangRpc()
        {
            var at = transform.position + transform.forward * 0.6f + Vector3.up * 1.2f;
            Sfx.Play(Sound.Block, at, 0.8f, 0.85f);
            Vfx.Embers(at, 4, new Color(1f, 0.85f, 0.55f), 3f, 0.04f, 0.3f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ShoveFxRpc() => Sfx.Play(Sound.Bash, transform.position + transform.forward + Vector3.up, 0.9f, 0.8f);
    }
}
