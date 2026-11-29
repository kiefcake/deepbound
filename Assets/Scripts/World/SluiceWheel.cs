using Deepbound.Art;
using Deepbound.Progression;
using UnityEngine;

namespace Deepbound.World
{
    public class SluiceWheel : Interactable
    {
        public const float SpinSpeed = 140f;
        private static readonly Color Iron = new Color(0.42f, 0.42f, 0.45f);
        private static readonly Color Timber = new Color(0.5f, 0.36f, 0.22f);
        private static readonly Color Lamp = new Color(1f, 0.7f, 0.35f);
        public const float WheelRadius = 0.85f;

        private Transform wheel, gate;
        private WaterFlow spill;
        private float lastK;

        public override float Range => 2.6f;

        public override string Prompt(PlayerProgress who)
        {
            if (!DungeonDirector.FloodedNow) return null;
            if (DungeonDirector.DrainK > 0f)
            {
                float open = DungeonDirector.SluiceOpenFor;
                return open > 0f ? "The sluice is open - the water returns in " + Mathf.CeilToInt(open) + " s" : "The water is returning";
            }
            float wait = DungeonDirector.SluiceReadyIn;
            if (wait > 0f) return "The sluice gears are still settling (" + Mathf.CeilToInt(wait) + " s)";
            return "Turn the sluice wheel  (drains the floor's water for " + Mathf.RoundToInt(DungeonDirector.DrainHold) + " s)";
        }

        protected override void ServerUse(PlayerProgress who) => DungeonDirector.Instance?.ServerOpenSluice();

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            Build();
        }

        private void Build()
        {
            var d = transform;
            foreach (float s in new[] { -0.75f, 0.75f })
                Tint(MeshKit.Part(d, "SluicePost", MeshKit.Box(new Vector3(0.18f, 2.4f, 0.18f)), Mat.Wood, new Vector3(s, 1.2f, -0.35f)), Timber);
            Tint(MeshKit.Part(d, "SluiceLintel", MeshKit.Box(new Vector3(1.75f, 0.2f, 0.22f)), Mat.Wood, new Vector3(0f, 2.35f, -0.35f)), Timber);
            gate = MeshKit.Pivot(d, "SluiceGate", new Vector3(0f, 0f, -0.42f));
            Tint(MeshKit.Part(gate, "GatePlate", MeshKit.Box(new Vector3(1.3f, 1.1f, 0.08f)), Mat.Steel, new Vector3(0f, 0.55f, 0f)), Iron);
            for (int i = 0; i < 4; i++)
                Tint(MeshKit.Part(gate, "GateRib", MeshKit.Box(new Vector3(1.32f, 0.06f, 0.1f)), Mat.Steel, new Vector3(0f, 0.15f + i * 0.28f, 0.02f)), Iron * 0.8f);
            var outlet = MeshKit.Part(d, "SluiceSpill", MeshKit.Box(new Vector3(1.1f, 1f, 0.02f)), Mat.Water, new Vector3(0f, 0.5f, -0.3f));
            ArtLibrary.Tint(outlet.GetComponent<Renderer>(), new Color(0.3f, 0.45f, 0.45f, 0.75f));
            spill = outlet.AddComponent<WaterFlow>();
            spill.Falling = true;
            outlet.SetActive(false);

            Tint(MeshKit.Part(d, "WheelAxle", MeshKit.Cylinder(0.07f, 0.07f, 0.5f, 8), Mat.Steel, new Vector3(0f, 1.5f, -0.3f), new Vector3(90f, 0f, 0f)), Iron);
            wheel = MeshKit.Pivot(d, "SluiceWheel", new Vector3(0f, 1.55f, 0.22f));
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f;
                var rim = Quaternion.Euler(0f, 0f, a) * Vector3.up * WheelRadius;
                Tint(MeshKit.Part(wheel, "WheelRim", MeshKit.Box(new Vector3(WheelRadius * 0.56f, 0.1f, 0.1f)), Mat.Wood, rim, new Vector3(0f, 0f, a)), Timber);
            }
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f;
                Tint(MeshKit.Part(wheel, "WheelSpoke", MeshKit.Box(new Vector3(0.06f, WheelRadius * 2f, 0.06f)), Mat.Wood, Vector3.zero, new Vector3(0f, 0f, a)), Timber * 1.15f);
                var grip = Quaternion.Euler(0f, 0f, a) * Vector3.up * (WheelRadius + 0.12f);
                Tint(MeshKit.Part(wheel, "WheelGrip", MeshKit.Cylinder(0.035f, 0.03f, 0.16f, 6), Mat.Wood, grip, new Vector3(0f, 0f, a)), Timber * 1.3f);
            }
            Tint(MeshKit.Part(wheel, "WheelHub", MeshKit.Cylinder(0.12f, 0.12f, 0.12f, 10), Mat.Steel, new Vector3(0f, 0f, -0.06f), new Vector3(90f, 0f, 0f)), Iron);
            var lantern = MeshKit.Part(d, "SluiceLantern", MeshKit.Box(new Vector3(0.16f, 0.24f, 0.16f)), Mat.Glow, new Vector3(-0.75f, 2.65f, -0.3f));
            ArtLibrary.SetGlow(lantern.GetComponent<Renderer>(), Lamp * 1.1f);
            Tint(MeshKit.Part(d, "SluiceLanternCap", MeshKit.Box(new Vector3(0.22f, 0.05f, 0.22f)), Mat.Steel, new Vector3(-0.75f, 2.8f, -0.3f)), Iron);
            for (int i = 0; i < 7; i++)
                Tint(MeshKit.Part(d, "SluiceChain", MeshKit.Box(new Vector3(0.05f, 0.14f, 0.03f)), Mat.Steel, new Vector3(0.62f, 2.2f - i * 0.15f, -0.4f), new Vector3(0f, i % 2 == 0 ? 0f : 90f, 0f)), Iron);
        }

        private static void Tint(GameObject part, Color c) => ArtLibrary.Tint(part.GetComponent<Renderer>(), c);

        private void Update()
        {
            if (wheel == null) return;
            float k = DungeonDirector.DrainK;
            float delta = k - lastK;
            lastK = k;
            if (Mathf.Abs(delta) > 0.00001f) wheel.Rotate(0f, 0f, SpinSpeed * Time.deltaTime * Mathf.Sign(delta), Space.Self);
            gate.localPosition = new Vector3(0f, k * 1.05f, -0.42f);
            spill.gameObject.SetActive(k > 0.02f && k < 0.98f);
        }
    }
}
