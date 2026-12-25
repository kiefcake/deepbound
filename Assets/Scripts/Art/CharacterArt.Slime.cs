using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static readonly Color SlimeJelly = new Color(0.36f, 0.78f, 0.26f, 0.55f);
        private static readonly Color SlimeCore = new Color(0.55f, 1f, 0.35f);
        private static readonly Color SlimeBone = new Color(0.62f, 0.66f, 0.46f);

        private static Vector3 SlimeSag(Vector3 p, float floor, int seed)
        {
            float a = Mathf.Atan2(p.x, p.z);
            float lump = 1f + 0.05f * Mathf.Sin(a * 5f + seed) + 0.035f * Mathf.Sin(a * 9f - p.y * 6f + seed * 2f);
            float low = Mathf.Clamp01(-p.y / Mathf.Abs(floor));
            float spread = lump * (1f + 0.32f * low * low);
            p.x *= spread;
            p.z *= spread;
            p.y = Mathf.Max(p.y + 0.04f * Mathf.Sin(a * 3f + seed), floor + 0.02f * Mathf.Sin(a * 7f));
            return p;
        }

        private static HumanoidRig BuildSlime(Transform root)
        {
            var visual = MeshKit.Pivot(root, "SlimeVisual", Vector3.zero);
            var rig = visual.gameObject.AddComponent<HumanoidRig>();
            rig.GlowColor = SlimeCore;
            rig.Hips = MeshKit.Pivot(visual, "Hips", new Vector3(0f, 0.56f, 0f));
            rig.Torso = MeshKit.Pivot(rig.Hips, "Torso", new Vector3(0f, -0.56f, 0f));
            rig.LegL = MeshKit.Pivot(rig.Hips, "LegL", new Vector3(-0.3f, -0.5f, 0f));
            rig.LegR = MeshKit.Pivot(rig.Hips, "LegR", new Vector3(0.3f, -0.5f, 0f));

            void Jelly(Transform parent, string name, Mesh mesh, Vector3 at, Color tint)
            {
                var r = BeastKit.Put(parent, name, mesh, Mat.Water, tint, at).GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            Jelly(rig.Torso, "Jelly", BeastKit.Blob("slimeBody", new Vector3(0.66f, 0.56f, 0.62f), 26, 16, p => SlimeSag(p, -0.52f, 3)), new Vector3(0f, 0.53f, 0f), SlimeJelly);
            Jelly(rig.Torso, "Jelly", BeastKit.Blob("slimePuddle", new Vector3(0.84f, 0.05f, 0.8f), 24, 4, p =>
            {
                float a = Mathf.Atan2(p.x, p.z);
                float lobe = 1f + 0.09f * Mathf.Sin(a * 6f + 1f) + 0.05f * Mathf.Sin(a * 11f);
                p.x *= lobe; p.z *= lobe; p.y = Mathf.Max(p.y, -0.01f);
                return p;
            }), new Vector3(0f, 0.012f, 0f), SlimeJelly * new Color(0.9f, 0.9f, 0.9f, 0.85f));
            for (int i = 0; i < 7; i++)
            {
                float a = i * 51f + 20f;
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                float r = 0.04f + 0.025f * Hash01(i + 40);
                Jelly(rig.Torso, "Drip", BeastKit.Blob("slimeDrip" + i, new Vector3(r, r * 1.4f, r), 8, 6, p => { p.x *= 1f - 0.4f * Mathf.Clamp01(p.y / (r * 1.4f)); p.z *= 1f - 0.4f * Mathf.Clamp01(p.y / (r * 1.4f)); return p; }), dir * (0.74f + 0.12f * Hash01(i)) + Vector3.up * r, SlimeJelly);
            }


            rig.Head = MeshKit.Pivot(rig.Torso, "Skull", new Vector3(0.1f, 0.56f, 0.48f));
            var skull = MeshKit.Pivot(rig.Head, "SkullTilt", new Vector3(0f, -0.13f, 0f), new Vector3(-18f, 28f, 14f));
            BuildSkull(skull);

            foreach (var (at, euler, len, thick, seed) in new[]
            {
                (new Vector3(-0.3f, 0.32f, -0.08f), new Vector3(20f, 40f, 70f), 0.44f, 0.028f, 1),
                (new Vector3(0.26f, 0.22f, -0.2f), new Vector3(-35f, 10f, 30f), 0.36f, 0.024f, 2),
                (new Vector3(-0.05f, 0.66f, -0.26f), new Vector3(60f, -20f, 15f), 0.3f, 0.022f, 3),
            })
            {
                var bone = MeshKit.Pivot(rig.Torso, "Bone", at, euler);
                var shaft = BeastKit.Curve(6, Vector3.zero, new Vector3(0.012f, len * 0.5f, 0f), new Vector3(0f, len, 0f));
                BeastKit.Put(bone, "Bone", BeastKit.Sweep("slimeShaft" + seed, shaft, BeastKit.Taper(6, thick, thick * 0.8f), BeastKit.Taper(6, thick * 0.9f, thick * 0.75f), 6), Mat.Bone, SlimeBone, Vector3.zero);
                foreach (float e in new[] { 0f, 1f })
                    foreach (float s in BothSides)
                        BeastKit.Put(bone, "Knob", BeastKit.Egg(new Vector3(thick * 1.25f, thick * 1.1f, thick * 1.2f), 7, 5), Mat.Bone, SlimeBone * 0.95f, new Vector3(s * thick * 0.8f, e * len + (e > 0f ? 0.01f : -0.01f), 0f));
            }

            foreach (float s in BothSides)
                for (int k = 0; k < 3; k++)
                {
                    var spine = new Vector3(s * 0.02f, 0.3f - k * 0.06f, -0.26f);
                    var rib = BeastKit.Curve(7, spine, spine + new Vector3(s * (0.15f - k * 0.015f), 0.02f, 0.06f), spine + new Vector3(s * (0.17f - k * 0.02f), -0.05f, 0.22f - k * 0.02f), spine + new Vector3(s * (0.06f - k * 0.01f), -0.09f, 0.3f - k * 0.03f));
                    BeastKit.Put(rig.Torso, "Rib", BeastKit.Sweep("slimeRib" + s + k, rib, BeastKit.Taper(7, 0.011f, 0.006f), BeastKit.Taper(7, 0.016f, 0.009f), 5), Mat.Bone, SlimeBone * (1f - k * 0.07f), new Vector3(-0.1f, 0.06f, 0.08f));
                }
            for (int k = 0; k < 4; k++)
                BeastKit.Put(rig.Torso, "Vertebra", BeastKit.Egg(new Vector3(0.022f, 0.018f, 0.02f), 6, 4), Mat.Bone, SlimeBone, new Vector3(-0.1f, 0.38f - k * 0.055f, -0.18f));

            var hilt = MeshKit.Pivot(rig.Torso, "SwallowedHilt", new Vector3(0.25f, 1.2f, -0.1f), new Vector3(200f, 0f, 15f));
            BeastKit.Put(hilt, "Hilt", BeastKit.Rod(Vector3.zero, new Vector3(0f, 0.12f, 0f), 0.014f, 0.013f, 6), Mat.Leather, new Color(0.3f, 0.22f, 0.15f), Vector3.zero);
            BeastKit.Put(hilt, "Hilt", BeastKit.Rod(new Vector3(-0.08f, 0.13f, 0f), new Vector3(0.08f, 0.13f, 0f), 0.011f, 0.011f, 6), Mat.Steel, new Color(0.45f, 0.36f, 0.26f), Vector3.zero);
            BeastKit.Put(hilt, "Hilt", BeastKit.Egg(new Vector3(0.022f, 0.022f, 0.022f), 7, 5), Mat.Steel, new Color(0.45f, 0.36f, 0.26f), new Vector3(0f, -0.01f, 0f));
            BeastKit.Put(hilt, "Hilt", BeastKit.Blade("slimeStub", new[] { 0.14f, 0.3f, 0.42f }, new[] { 0.026f, 0.024f, 0.012f }, new[] { 0.005f, 0.004f, 0.003f }), Mat.Steel, new Color(0.42f, 0.38f, 0.32f), Vector3.zero);
            for (int i = 0; i < 6; i++)
            {
                var at = new Vector3(-0.3f + i * 0.11f, 0.06f + 0.03f * Hash01(i + 9), 0.15f * Mathf.Sin(i * 1.9f));
                BeastKit.Put(rig.Torso, "Coin", BeastKit.Blob("slimeCoin", new Vector3(0.026f, 0.004f, 0.026f), 10, 3), Mat.Gold, new Color(0.85f, 0.66f, 0.28f), at, new Vector3(20f * Mathf.Sin(i * 2.3f), i * 40f, 25f * Mathf.Cos(i * 1.7f)));
            }
            for (int i = 0; i < 9; i++)
            {
                var dir = Quaternion.Euler(-40f + 70f * Hash01(i + 60), i * 41f, 0f) * Vector3.forward;
                Jelly(rig.Torso, "Bubble", BeastKit.Ball(0.012f + 0.02f * Hash01(i + 70), 8, 6), dir * (0.25f + 0.25f * Hash01(i + 80)) + Vector3.up * 0.5f, new Color(0.7f, 1f, 0.6f, 0.5f));
            }

            var nucleus = new Vector3(-0.12f, 0.36f, 0.05f);
            var weak = WeakPoint.Add(rig.Torso, nucleus, 0.16f, SlimeCore);
            weak.GetComponent<MeshFilter>().sharedMesh = BeastKit.Blob("slimeNucleus", new Vector3(0.07f, 0.065f, 0.07f), 14, 10, p =>
            {
                float a = Mathf.Atan2(p.x, p.z);
                return p * (1f + 0.12f * Mathf.Sin(a * 4f + p.y * 30f));
            });
            var core = MeshKit.Part(rig.Torso, "Core", ItemKit.Torus(0.11f, 0.008f, 28, 5), Mat.Glow, nucleus, new Vector3(64f, 20f, 12f));
            var coreRenderer = core.GetComponent<Renderer>();
            ArtLibrary.SetGlow(coreRenderer, SlimeCore * 0.7f);
            coreRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < 5; i++)
            {
                var dir = Quaternion.Euler(-30f + 60f * Hash01(i + 90), i * 72f, 0f) * Vector3.forward;
                var tip = nucleus + dir * (0.14f + 0.05f * Hash01(i + 95));
                BeastKit.Lit(rig.Torso, "Vein", BeastKit.Sweep("slimeVein" + i, BeastKit.Curve(5, nucleus + dir * 0.05f, nucleus + dir * 0.1f + Vector3.up * 0.03f, tip), BeastKit.Taper(5, 0.007f, 0.002f), BeastKit.Taper(5, 0.007f, 0.002f), 4), SlimeCore * 0.5f, Vector3.zero);
            }

            rig.ArmL = MeshKit.Pivot(rig.Torso, "ArmL", new Vector3(-0.58f, 0.45f, 0f));
            rig.ArmR = MeshKit.Pivot(rig.Torso, "ArmR", new Vector3(0.58f, 0.45f, 0f));
            foreach (var arm in new[] { rig.ArmL, rig.ArmR })
            {
                float s = arm == rig.ArmL ? -1f : 1f;
                var pod = BeastKit.Curve(9, new Vector3(-s * 0.1f, 0.04f, 0f), new Vector3(s * 0.08f, -0.12f, 0.06f), new Vector3(s * 0.02f, -0.4f, 0.1f), new Vector3(-s * 0.02f, -0.56f, 0.14f));
                Jelly(arm, "Pseudopod", BeastKit.Sweep("slimePod" + s, pod, new[] { 0.17f, 0.16f, 0.14f, 0.12f, 0.1f, 0.085f, 0.075f, 0.06f, 0.035f }, new[] { 0.15f, 0.14f, 0.12f, 0.105f, 0.09f, 0.078f, 0.068f, 0.055f, 0.032f }, 12), Vector3.zero, SlimeJelly);
                Jelly(arm, "Pseudopod", BeastKit.Blob("slimePodTip", new Vector3(0.05f, 0.07f, 0.05f), 10, 7), pod[8] + new Vector3(0f, -0.02f, 0f), SlimeJelly);
                for (int k = 0; k < 2; k++)
                    BeastKit.Put(arm, "Pseudopod", BeastKit.Egg(new Vector3(0.016f, 0.03f, 0.016f), 6, 4), Mat.Bone, SlimeBone, pod[4 + k * 2] + new Vector3(s * 0.02f, 0f, 0.01f), new Vector3(0f, 0f, s * 30f));
            }

            rig.GlowRenderers = new[] { coreRenderer };
            rig.StrideLength = 0.5f;
            rig.Soft = true;
            return rig;
        }
    }
}
