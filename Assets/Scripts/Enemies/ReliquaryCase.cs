using System;
using Deepbound.Art;
using Deepbound.Combat;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    [RequireComponent(typeof(Health))]
    public class ReliquaryCase : NetworkBehaviour
    {
        public enum Slot : byte { Mercy, Hymn, Ward }

        public readonly NetworkVariable<byte> SlotId = new NetworkVariable<byte>();

        public static readonly Color[] SlotColors =
        {
            new Color(0.55f, 1f, 0.55f), new Color(1f, 0.92f, 0.55f), new Color(0.5f, 0.75f, 1f),
        };

        public const float BodyRadius = 0.4f, BodyHeight = 1f;

        private Health health;
        private Transform look;
        private Renderer relic;
        private float joltAt = -10f;

        public Health Health => health;
        public Slot Kind => (Slot)SlotId.Value;
        public Action<ReliquaryCase> Broken;

        private void Awake() => health = GetComponent<Health>();

        public void ServerInit(float maxHealth) => health.ServerSetMax(maxHealth, refill: true);

        public override void OnNetworkSpawn()
        {
            if (TryGetComponent<CapsuleCollider>(out var cap))
            {
                cap.radius = BodyRadius; cap.height = BodyHeight; cap.center = new Vector3(0f, BodyHeight * 0.5f, 0f);
                health.InvalidateBody();
            }
            BuildLook();
            health.Hurt += _ => joltAt = Time.time;
            if (IsServer) health.Died += _ => ServerBreak();
        }

        private void ServerBreak()
        {
            BreakRpc(transform.position + Vector3.up * BodyHeight * 0.5f, SlotId.Value);
            Broken?.Invoke(this);
            if (IsSpawned) NetworkObject.Despawn();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BreakRpc(Vector3 at, byte slot)
        {
            var c = SlotColors[Mathf.Min(slot, SlotColors.Length - 1)];
            Sfx.Play(Sound.Shatter, at, 1f, 1.1f);
            Vfx.Flash(at, c, 4f, 7f, 0.4f);
            Vfx.Embers(at, 22, c, 5f, 0.06f, 0.9f);
            UI.GameHud.ShowCombo(at + Vector3.up * 0.8f, "CASE BROKEN", c);
        }

        private void BuildLook()
        {
            if (Application.isBatchMode) return;
            var c = SlotColors[Mathf.Min(SlotId.Value, SlotColors.Length - 1)];
            look = MeshKit.Pivot(transform, "CaseLook", Vector3.zero);
            MeshKit.Part(look, "Base", MeshKit.Box(new Vector3(0.62f, 0.08f, 0.42f)), Mat.Gold, new Vector3(0f, 0.04f, 0f));
            MeshKit.Part(look, "Cap", MeshKit.Box(new Vector3(0.66f, 0.07f, 0.46f)), Mat.Gold, new Vector3(0f, 0.96f, 0f));
            MeshKit.Part(look, "Finial", MeshKit.Lathe("caseFinial", new[] { new Vector2(0.05f, 0f), new Vector2(0.02f, 0.1f), new Vector2(0f, 0.18f) }, 6), Mat.Gold, new Vector3(0f, 0.99f, 0f));
            foreach (float sx in new[] { -0.29f, 0.29f })
                foreach (float sz in new[] { -0.19f, 0.19f })
                    MeshKit.Part(look, "Post", MeshKit.Box(new Vector3(0.05f, 0.88f, 0.05f)), Mat.Gold, new Vector3(sx, 0.5f, sz));
            var glass = MeshKit.Part(look, "Glass", MeshKit.Box(new Vector3(0.54f, 0.84f, 0.34f)), Mat.Telegraph, new Vector3(0f, 0.5f, 0f));
            glass.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ArtLibrary.Tint(glass.GetComponent<Renderer>(), new Color(c.r, c.g, c.b, 0.18f));
            relic = RelicFor(Kind, c);
        }

        private Renderer RelicFor(Slot slot, Color c)
        {
            GameObject mark;
            switch (slot)
            {
                case Slot.Mercy:
                    mark = MeshKit.Part(look, "Cross", MeshKit.Box(new Vector3(0.07f, 0.4f, 0.07f)), Mat.Glow, new Vector3(0f, 0.5f, 0f));
                    MeshKit.Part(look, "CrossBar", MeshKit.Box(new Vector3(0.26f, 0.07f, 0.07f)), Mat.Glow, new Vector3(0f, 0.58f, 0f));
                    break;
                case Slot.Hymn:
                    mark = MeshKit.Part(look, "Bell", MeshKit.Lathe("caseBell", new[] { new Vector2(0.17f, 0f), new Vector2(0.13f, 0.12f), new Vector2(0.07f, 0.26f), new Vector2(0.02f, 0.32f) }, 8), Mat.Glow, new Vector3(0f, 0.28f, 0f));
                    break;
                default:
                    mark = MeshKit.Part(look, "Aegis", MeshKit.Box(new Vector3(0.3f, 0.4f, 0.06f)), Mat.Glow, new Vector3(0f, 0.5f, 0f), new Vector3(0f, 0f, 45f));
                    break;
            }
            var r = mark.GetComponent<Renderer>();
            ArtLibrary.SetGlow(r, c * 1.4f);
            return r;
        }

        private void Update()
        {
            if (relic == null) return;
            float jolt = Mathf.Exp(-(Time.time - joltAt) * 6f) * Mathf.Sin((Time.time - joltAt) * 40f) * 9f;
            float phase = Time.time + SlotId.Value * 1.7f;
            look.localPosition = new Vector3(0f, 0.04f * Mathf.Sin(phase * 1.6f), 0f);
            look.localRotation = Quaternion.Euler(2.5f * Mathf.Sin(phase * 1.3f) + jolt, 0f, 3f * Mathf.Sin(phase * 0.9f) - jolt);
            var c = SlotColors[Mathf.Min(SlotId.Value, SlotColors.Length - 1)];
            ArtLibrary.SetGlow(relic, c * (1.1f + 0.5f * Mathf.Sin(Time.time * 3f + SlotId.Value)));
        }
    }
}
