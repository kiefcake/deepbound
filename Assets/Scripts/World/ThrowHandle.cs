using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class ThrowHandle : Carryable
    {
        public const float ThrowSpeed = 11f, ThrowLift = 4.5f, ThrowGravity = 18f, ThrowSeconds = 2.5f, ImpactDamage = 14f, ImpactStun = 1f, HitRadius = 0.8f;

        private Breakable breakable;
        private Collider body;
        public readonly NetworkVariable<bool> Flying = new NetworkVariable<bool>();
        private float flightStarted, flightEnds;
        private Vector3 flightVelocity;
        private Team aimedAt = Team.Enemies;
        private ulong thrower = ulong.MaxValue;
        public string LastLanding { get; private set; } = "";

        public static bool Throwable(Breakable.Kind k) => k == Breakable.Kind.PowderBarrel || k == Breakable.Kind.OilJar || k == Breakable.Kind.Urn || k == Breakable.Kind.Crate || k == Breakable.Kind.Cask;

        private Breakable.Kind Kind => breakable != null ? breakable.Type.Value : Breakable.Kind.Urn;

        public override string ItemName => Kind switch
        {
            Breakable.Kind.PowderBarrel => "the powder barrel",
            Breakable.Kind.OilJar => "the oil jar",
            Breakable.Kind.Crate => "the crate",
            Breakable.Kind.Cask => "the cask",
            _ => "the urn",
        };

        public override float CarrySpeed => Kind == Breakable.Kind.PowderBarrel || Kind == Breakable.Kind.Crate ? 0.85f : 0.95f;
        protected override float DropFraction => 0.2f;
        public override float DeliverRange => -1f;
        protected override Vector3 HoldOffset => Kind == Breakable.Kind.Urn || Kind == Breakable.Kind.OilJar ? new Vector3(0.48f, 0.12f, 0.72f) : new Vector3(0.48f, 0.25f, 0.8f);
        protected override CarryKind Carry => CarryKind.Arms;
        protected override Vector3 GripAt => new Vector3(0f, 0.75f, 0.5f);
        public override Color MarkerColor => new Color(1f, 0.55f, 0.2f);
        protected override bool DeliversAtWaystone => false;
        public override string CarryingLine => "Carrying " + ItemName + ": attack to throw it, F to set it down";

        public bool Ready => breakable != null && Throwable(Kind) && !breakable.Lit && !Carried && !Flying.Value;

        private bool Usable => breakable != null && Throwable(Kind) && !breakable.Lit;

        private void Awake()
        {
            breakable = GetComponent<Breakable>();
            body = GetComponent<Collider>();
        }

        public override string Prompt(PlayerProgress who)
        {
            if (who == null) return null;
            if (Carrier.Value == who.NetworkObjectId) return "Set down " + ItemName;
            if (!Usable || Flying.Value || DungeonDirector.InLobby) return null;
            if (Carried || IsCarrying(who.NetworkObjectId)) return null;
            return "Lift " + ItemName;
        }

        protected override void BuildVisual() { }

        protected override void ServerDelivered(NetworkObject carrier, DungeonLayout layout) { }

        protected override void Update()
        {
            if (breakable == null || !Throwable(Kind)) return;
            if (body != null) body.enabled = !Carried && !Flying.Value;
            if (Flying.Value) { if (IsServer) Fly(); transform.position = Rest.Value; return; }
            if (!Carried) { transform.position = Rest.Value; return; }
            base.Update();
            if (NetworkPlayer.Local == null || Carrier.Value != NetworkPlayer.Local.NetworkObjectId) return;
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
            if (!IsServer || carrier == null || !Usable) return;
            forward = forward.normalized;
            DropWhy = "thrown";
            Carrier.Value = ulong.MaxValue;
            Launch(carrier.transform.position + Vector3.up * 1.4f + forward * 0.6f, forward * ThrowSpeed + Vector3.up * ThrowLift, Team.Enemies, carrier.NetworkObjectId);
        }

        public void ServerLob(Vector3 to, float seconds, ulong by)
        {
            if (!IsServer || !Ready) return;
            var from = transform.position + Vector3.up * 1.6f;
            var velocity = (to - from) / seconds + Vector3.up * (0.5f * ThrowGravity * seconds);
            Launch(from, velocity, Team.Players, by);
        }

        private void Launch(Vector3 from, Vector3 velocity, Team targets, ulong by)
        {
            Rest.Value = from;
            flightVelocity = velocity;
            flightStarted = Time.time;
            flightEnds = Time.time + ThrowSeconds;
            aimedAt = targets;
            thrower = by;
            Flying.Value = true;
            ThrowFxRpc(from);
        }

        private Health StruckBody(Vector3 at)
        {
            foreach (var h in CombatQuery.Circle(at, HitRadius, aimedAt))
                if (h != null && h.IsAlive && h.Team != Team.Props && h.NetworkObjectId != thrower) return h;
            return null;
        }

        private void Fly()
        {
            float dt = Time.deltaTime;
            var from = Rest.Value;
            flightVelocity += Vector3.down * ThrowGravity * dt;
            var step = flightVelocity * dt;
            var struck = StruckBody(from);
            bool wall = false;
            RaycastHit hit = default;
            if (Time.time - flightStarted > 0.12f && Physics.Raycast(from, step.normalized, out hit, step.magnitude + 0.3f, ~0, QueryTriggerInteraction.Ignore) && hit.collider != body)
            {
                wall = true;
                var hitBody = hit.collider.GetComponentInParent<Health>();
                if (struck == null && hitBody != null && hitBody.IsAlive && CombatQuery.Matches(hitBody, aimedAt) && hitBody.Team != Team.Props && hitBody.NetworkObjectId != thrower) struck = hitBody;
            }
            if (struck == null && !wall && Time.time <= flightEnds)
            {
                Rest.Value = from + step;
                return;
            }
            LastLanding = struck != null ? "struck " + struck.name : wall ? "wall " + hit.collider.name + " at " + from.ToString("F1") : "timed out at " + from.ToString("F1");
            var land = struck != null ? from : Physics.Raycast(from, Vector3.down, out var ground, 6f, ~0, QueryTriggerInteraction.Ignore) ? ground.point : from;
            Flying.Value = false;
            Rest.Value = land;
            transform.position = land;
            Land(struck);
        }

        private void Land(Health struck)
        {
            if (struck != null && Kind != Breakable.Kind.PowderBarrel)
            {
                float scale = Loot.RelicProcs.ThrownScale(Loot.RelicProcs.Owner(thrower));
                struck.Tag("Thrown " + ItemName.Replace("the ", "")).ServerDamage(ImpactDamage * scale, transform.position, thrower);
                if (struck.TryGetComponent<ICrowdControl>(out var cc)) cc.ServerStun(ImpactStun * (scale > 1f ? 2f : 1f));
                if (scale > 1f) Loot.RelicProcs.NoteThrown(thrower, transform.position);
            }
            if (Kind == Breakable.Kind.PowderBarrel) breakable.ServerIgnite();
            else breakable.Health.ServerDamage(1e6f, transform.position, thrower);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ThrowFxRpc(Vector3 at) => Sfx.Play(Sound.Swing, at, 0.8f, 0.7f);
    }
}
