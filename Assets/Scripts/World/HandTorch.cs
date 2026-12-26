using Deepbound.Art;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class HandTorch : Carryable
    {
        public const float LightRange = 11f, Brightness = 3f;

        private Light flame;
        private bool torchDeed;
        private Transform flameRoot;

        public override string ItemName => "the hand torch";
        public override float CarrySpeed => 1f;
        protected override bool DeliversAtWaystone => false;
        protected override Vector3 HoldOffset => new Vector3(0.45f, 0.4f, 0.75f);
        protected override CarryKind Carry => CarryKind.Hand;
        protected override Vector3 GripAt => new Vector3(0f, 0.3f, 0f);
        public override Color MarkerColor => new Color(1f, 0.7f, 0.35f);

        // Carried, the light sits back toward the bearer: out at the flame it burns a wall they stand at white.
        private static readonly Vector3 LightCarried = new Vector3(-0.25f, 0.4f, -0.4f), LightStanding = new Vector3(0f, 0.15f, 0f);

        private const float WallNear = 1f, DimmestAtWall = 0.12f;
        private float nextWallLook, wallDim = 1f, dim = 1f;

        // Rays start on the bearer's axis, inside their own body collider, so they never hit the bearer.
        private float WallDim()
        {
            var light = flame.transform.position;
            var from = new Vector3(transform.position.x, light.y, transform.position.z) - transform.rotation * new Vector3(HoldOffset.x, 0f, HoldOffset.z);
            float nearest = WallNear;
            for (int i = 0; i < 8; i++)
                if (Physics.Raycast(from, transform.rotation * Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward, out var hit, 2f, ~0, QueryTriggerInteraction.Ignore))
                    nearest = Mathf.Min(nearest, Vector3.Distance(light, hit.point));
            float gap = nearest / WallNear;
            return Mathf.Max(DimmestAtWall, gap * gap);
        }

        public bool Lit => flame != null && flame.enabled && flame.intensity > 0.1f;

        public override string Prompt(PlayerProgress who)
        {
            if (who == null) return null;
            if (Carrier.Value == who.NetworkObjectId) return "Set down the torch  (to fight in its light)";
            if (Carried || IsCarrying(who.NetworkObjectId)) return null;
            return "Take up the torch  (whoever carries it cannot fight)";
        }

        protected override void ServerDelivered(NetworkObject carrier, DungeonLayout layout) { }

        public const float SetDownReach = 0.8f;

        protected override Vector3 SetDownPoint(PlayerProgress who)
        {
            var feet = who.transform.position;
            var flat = who.transform.forward;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.01f) return feet;
            flat.Normalize();
            var chest = feet + Vector3.up * 1f;
            if (Physics.SphereCast(chest, 0.15f, flat, out _, SetDownReach + 0.2f, ~0, QueryTriggerInteraction.Ignore)) return feet;
            var spot = chest + flat * SetDownReach;
            return Physics.Raycast(spot, Vector3.down, out var floor, 2.5f, ~0, QueryTriggerInteraction.Ignore) ? floor.point : feet;
        }

        protected override void VisualTick(bool carried)
        {
            if (visual != null) visual.localRotation = carried ? Quaternion.Euler(-12f, 0f, 8f) : Quaternion.identity;
            if (carried && !torchDeed && Player.NetworkPlayer.Local != null && Carrier.Value == Player.NetworkPlayer.Local.NetworkObjectId)
            {
                torchDeed = true;
                Progression.Deeds.Earn(Progression.Deeds.Deed.Torchbearer, "Carried the light");
            }
            if (flame == null) return;
            flame.transform.localPosition = carried && !InArms ? LightCarried : LightStanding;
            if (carried && Time.time >= nextWallLook) { nextWallLook = Time.time + 0.1f; wallDim = WallDim(); }
            else if (!carried) wallDim = 1f;
            dim = Mathf.MoveTowards(dim, wallDim, Time.deltaTime * 2.5f);
            flame.intensity = dim * (Brightness + Mathf.Sin(Time.time * 11f) * 0.2f + Mathf.Sin(Time.time * 4.3f) * 0.15f);
        }

        protected override void BuildVisual()
        {
            visual = new GameObject("Torch").transform;
            visual.SetParent(transform, false);

            MeshKit.Part(visual, "Haft", MeshKit.Cylinder(0.035f, 0.03f, 0.75f, 6), Mat.Wood, Vector3.zero);
            MeshKit.Part(visual, "Wrap", MeshKit.Cylinder(0.055f, 0.06f, 0.14f, 7), Mat.Cloth, new Vector3(0f, 0.68f, 0f));
            foreach (float a in new[] { 0f, 120f, 240f })
                MeshKit.Part(visual, "Leg", MeshKit.Box(new Vector3(0.025f, 0.4f, 0.025f)), Mat.Steel, Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.15f, 0.12f), new Vector3(-20f, a, 0f));
            flameRoot = MeshKit.Pivot(visual, "FlameRoot", new Vector3(0f, 0.86f, 0f));
            var core = MeshKit.Part(flameRoot, "Flame", MeshKit.Lathe("handFlame", new[] { new Vector2(0f, -0.04f), new Vector2(0.08f, 0.04f), new Vector2(0.05f, 0.18f), new Vector2(0f, 0.3f) }, 8), Mat.Glow, Vector3.zero);
            ArtLibrary.SetGlow(core.GetComponent<Renderer>(), new Color(1f, 0.5f, 0.16f) * 1.3f);
            core.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            flame = new GameObject("TorchLight").AddComponent<Light>();
            flame.transform.SetParent(flameRoot, false);
            flame.transform.localPosition = LightStanding;
            flame.type = LightType.Point;
            flame.color = new Color(1f, 0.68f, 0.38f);
            flame.range = LightRange;
            flame.intensity = Brightness;

            flame.shadows = LightShadows.Soft;
        }
    }
}
