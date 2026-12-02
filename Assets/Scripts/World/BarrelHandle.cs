using Deepbound.Art;
using Deepbound.Player;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class BarrelHandle : Carryable
    {
        public const float ThrowSpeed = 11f, ThrowLift = 4.5f, ThrowGravity = 18f, ThrowSeconds = 2.5f;

        private Breakable breakable;
        private Collider body;
        public readonly NetworkVariable<bool> Flying = new NetworkVariable<bool>();
        private float flightStarted;
        private Vector3 flightVelocity;
        private float flightEnds;

        public override string ItemName => "the powder barrel";
        public override float CarrySpeed => 0.85f;
        protected override float DropFraction => 0.2f;
        public override float DeliverRange => -1f;
        protected override Vector3 HoldOffset => new Vector3(0f, 0.75f, 0.65f);
        public override Color MarkerColor => new Color(1f, 0.55f, 0.2f);
        protected override bool DeliversAtWaystone => false;
        public override string CarryingLine => "Carrying a powder barrel: attack to throw it, F to set it down";

        private bool IsBarrel => breakable != null && breakable.Type.Value == Breakable.Kind.PowderBarrel && !breakable.Lit;

        private void Awake()
        {
            breakable = GetComponent<Breakable>();
            body = GetComponent<Collider>();
        }

        public override string Prompt(PlayerProgress who)
        {
            if (who == null) return null;
            if (Carrier.Value == who.NetworkObjectId) return "Set down the powder barrel";
            if (!IsBarrel || Flying.Value) return null;
            if (Carried || IsCarrying(who.NetworkObjectId)) return null;
            return "Lift the powder barrel";
        }

        protected override void BuildVisual() { }

        protected override void ServerDelivered(NetworkObject carrier, DungeonLayout layout) { }

        protected override void Update()
        {
            if (breakable == null || breakable.Type.Value != Breakable.Kind.PowderBarrel) return;
            if (body != null) body.enabled = !Carried && !Flying.Value;
            if (Flying.Value) { if (IsServer) Fly(); transform.position = Rest.Value; return; }
            base.Update();
            if (!Carried || NetworkPlayer.Local == null || Carrier.Value != NetworkPlayer.Local.NetworkObjectId) return;
            if (UI.Binds.PrimaryDown && ViewCamera.Current != null) ThrowRpc(ViewCamera.Current.transform.forward);
        }

        [Rpc(SendTo.Server)]
        private void ThrowRpc(Vector3 forward, RpcParams rpc = default)
        {
            var carrier = CarrierObject();
            if (carrier == null || carrier.OwnerClientId != rpc.Receive.SenderClientId) return;
            ServerThrow(forward);
        }

        public void ServerThrow(Vector3 forward)
        {
            var carrier = CarrierObject();
            if (!IsServer || carrier == null || !IsBarrel) return;
            forward = forward.normalized;
            Carrier.Value = ulong.MaxValue;
            Rest.Value = carrier.transform.position + Vector3.up * 1.4f + forward * 0.6f;
            flightVelocity = forward * ThrowSpeed + Vector3.up * ThrowLift;
            flightStarted = Time.time;
            flightEnds = Time.time + ThrowSeconds;
            Flying.Value = true;
            ThrowFxRpc(Rest.Value);
        }

        private void Fly()
        {
            float dt = Time.deltaTime;
            var from = Rest.Value;
            flightVelocity += Vector3.down * ThrowGravity * dt;
            var step = flightVelocity * dt;
            bool hitEnemy = Combat.CombatQuery.Circle(from, 0.7f, Combat.Team.Enemies).Exists(h => h != null && h.GetComponent<Breakable>() == null);
            bool struck = Time.time - flightStarted > 0.12f && Physics.Raycast(from, step.normalized, out var hit, step.magnitude + 0.3f, ~0, QueryTriggerInteraction.Ignore) && hit.collider != body;
            if (hitEnemy || struck || Time.time > flightEnds)
            {
                var land = hitEnemy ? from : Physics.Raycast(from, Vector3.down, out var ground, 6f, ~0, QueryTriggerInteraction.Ignore) ? ground.point : from;
                Flying.Value = false;
                Rest.Value = land;
                transform.position = land;
                breakable.ServerIgnite();
                return;
            }
            Rest.Value = from + step;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ThrowFxRpc(Vector3 at)
        {
            Sfx.Play(Sound.Swing, at, 0.8f, 0.7f);
        }
    }
}
