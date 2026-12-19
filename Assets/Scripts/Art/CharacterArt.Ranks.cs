using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        public const int RageWeltGroups = 5;
        public const string RageWeltsName = "RageWelts";

        private static readonly Color SirenTide = new Color(0.52f, 0.66f, 0.6f);
        private static readonly Color SirenLure = new Color(0.55f, 1f, 0.9f);
        private static readonly Color BannerGold = new Color(1f, 0.78f, 0.25f);
        private static readonly Color WeltRed = new Color(1f, 0.16f, 0.08f);
        private static readonly Color VoidViolet = new Color(0.72f, 0.3f, 1f);

        private static void BuildSirenHusk(HumanoidRig rig, Renderer eyeL, Renderer eyeR)
        {
            foreach (var r in rig.GetComponentsInChildren<Renderer>())
                if (ArtLibrary.Is(r.sharedMaterial, Mat.Bone)) ArtLibrary.Tint(r, SirenTide);

            var gown = MeshKit.Part(rig.Hips, "Gown", MeshKit.Lathe("sirenGown", new[]
            {
                new Vector2(0.46f, -0.92f), new Vector2(0.36f, -0.55f), new Vector2(0.24f, -0.1f), new Vector2(0.19f, 0.1f),
            }, 10, true, 300f), Mat.Cloth, Vector3.zero, new Vector3(0f, 30f, 0f));
            ArtLibrary.Tint(gown.GetComponent<Renderer>(), new Color(0.14f, 0.26f, 0.24f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f + 20f;
                var rag = MeshKit.Part(rig.Hips, "Rag", MeshKit.Box(new Vector3(0.1f, 0.36f + (i % 3) * 0.1f, 0.012f)), Mat.Cloth,
                    Quaternion.Euler(0f, a, 0f) * new Vector3(0f, -0.95f, 0.4f), new Vector3(8f, a, 0f));
                ArtLibrary.Tint(rag.GetComponent<Renderer>(), new Color(0.1f, 0.2f, 0.18f));
            }

            var hair = new Color(0.07f, 0.12f, 0.1f);
            for (int i = 0; i < 11; i++)
            {
                float x = -0.14f + i * 0.028f;
                float len = 0.8f + (i % 4) * 0.14f;
                var strand = MeshKit.Part(rig.Head, "Hair", MeshKit.Box(new Vector3(0.03f, len, 0.012f)), Mat.Cloth,
                    new Vector3(x, 0.02f - len * 0.5f, -0.13f - Mathf.Abs(x) * 0.25f), new Vector3(6f, 0f, x * 25f));
                ArtLibrary.Tint(strand.GetComponent<Renderer>(), hair * (0.9f + 0.06f * (i % 3)));
            }
            foreach (float side in new[] { -1f, 1f })
            {
                var lock_ = MeshKit.Part(rig.Head, "Lock", MeshKit.Box(new Vector3(0.035f, 0.55f, 0.012f)), Mat.Cloth, new Vector3(side * 0.12f, -0.2f, 0.06f), new Vector3(-4f, 0f, side * 5f));
                ArtLibrary.Tint(lock_.GetComponent<Renderer>(), hair);
            }

            var jaw = MeshKit.Part(rig.Head, "LanternJaw", MeshKit.Box(new Vector3(0.15f, 0.26f, 0.13f)), Mat.Bone, new Vector3(0f, -0.2f, 0.07f), new Vector3(-12f, 0f, 0f));
            ArtLibrary.Tint(jaw.GetComponent<Renderer>(), SirenTide * 0.9f);
            for (int i = 0; i < 5; i++)
            {
                var fang = MeshKit.Part(rig.Head, "Fang", MeshKit.Lathe("sirenFang", new[] { new Vector2(0.01f, 0f), new Vector2(0f, 0.07f) }, 4), Mat.Bone,
                    new Vector3(-0.05f + i * 0.025f, -0.1f, 0.13f), new Vector3(180f, 0f, 0f));
                ArtLibrary.Tint(fang.GetComponent<Renderer>(), new Color(0.82f, 0.86f, 0.78f));
            }
            for (int i = 0; i < 4; i++)
            {
                float t = i / 3f;
                MeshKit.Part(rig.Head, "Stalk", MeshKit.Cylinder(0.011f, 0.009f, 0.1f, 5), Mat.Bone,
                    new Vector3(0f, 0.2f + 0.08f * Mathf.Sin(t * 2.2f), 0.06f + t * 0.3f), new Vector3(70f - t * 90f, 0f, 0f));
            }
            var bulb = MeshKit.Part(rig.Head, "LureBulb", MeshKit.Ball(0.055f, 8, 6), Mat.Glow, new Vector3(0f, 0.2f, 0.44f));
            ArtLibrary.SetGlow(bulb.GetComponent<Renderer>(), SirenLure * 1.4f);
            WeakPoint.Add(rig.Head, new Vector3(0f, 0.2f, 0.44f), 0.09f, SirenLure);

            foreach (var arm in new[] { rig.ArmL, rig.ArmR })
                for (int k = 0; k < 2; k++)
                {
                    var kelp = MeshKit.Part(arm, "Kelp", MeshKit.Box(new Vector3(0.05f, 0.46f, 0.01f)), Mat.Cloth, new Vector3((k - 0.5f) * 0.05f, -0.42f, 0.04f), new Vector3(0f, k * 40f, k * 8f));
                    ArtLibrary.Tint(kelp.GetComponent<Renderer>(), new Color(0.18f, 0.32f, 0.2f));
                }
            rig.Torso.localRotation = Quaternion.Euler(10f, 0f, 0f) * rig.Torso.localRotation;
            rig.GlowRenderers = new[] { eyeL, eyeR, bulb.GetComponent<Renderer>() };
            rig.StrideLength = 1.1f;
        }

        private static void BuildStandardBearer(HumanoidRig rig, Transform grip, Renderer eyeL, Renderer eyeR)
        {
            var glow = PlateKit.Armour(rig, new PlateKit.Look { Plate = new Color(0.3f, 0.31f, 0.37f), Trim = BannerGold * 0.85f, Glow = BannerGold, ClosedHelm = true });
            glow.Add(eyeL);
            glow.Add(eyeR);
            rig.GlowRenderers = glow.ToArray();

            var staff = MeshKit.Pivot(grip, "BannerStaff", Vector3.zero, new Vector3(-80f, 0f, 0f));
            MeshKit.Part(staff, "Pole", MeshKit.Cylinder(0.032f, 0.028f, 3.1f, 6), Mat.Wood, new Vector3(0f, -0.6f, 0f));
            MeshKit.Part(staff, "Spike", MeshKit.Lathe("bannerSpike", new[] { new Vector2(0.05f, 0f), new Vector2(0.035f, 0.14f), new Vector2(0f, 0.34f) }, 4), Mat.Steel, new Vector3(0f, 2.5f, 0f));
            MeshKit.Part(staff, "Boss", MeshKit.Ball(0.055f, 6, 4), Mat.Gold, new Vector3(0f, 2.48f, 0f));
            MeshKit.Part(staff, "Crossbar", MeshKit.Box(new Vector3(0.82f, 0.05f, 0.05f)), Mat.Gold, new Vector3(0f, 2.3f, 0f));
            foreach (float side in new[] { -1f, 1f })
                MeshKit.Part(staff, "BarKnob", MeshKit.Ball(0.04f, 6, 4), Mat.Gold, new Vector3(side * 0.42f, 2.3f, 0f));
            var cloth = new Color(0.52f, 0.08f, 0.1f);
            ArtLibrary.Tint(MeshKit.Part(staff, "Cloth", MeshKit.Box(new Vector3(0.72f, 1.2f, 0.02f)), Mat.Cloth, new Vector3(0f, 1.68f, 0f)).GetComponent<Renderer>(), cloth);
            foreach (float side in new[] { -1f, 1f })
                ArtLibrary.Tint(MeshKit.Part(staff, "Tail", MeshKit.Box(new Vector3(0.3f, 0.42f, 0.02f)), Mat.Cloth, new Vector3(side * 0.2f, 0.88f, 0f), new Vector3(0f, 0f, side * 8f)).GetComponent<Renderer>(), cloth * 0.85f);
            MeshKit.Part(staff, "Emblem", MeshKit.Box(new Vector3(0.24f, 0.34f, 0.03f)), Mat.Gold, new Vector3(0f, 1.72f, 0f));
            MeshKit.Part(staff, "EmblemBar", MeshKit.Box(new Vector3(0.4f, 0.05f, 0.03f)), Mat.Gold, new Vector3(0f, 1.62f, 0f));
            rig.StrideLength = 1.05f;
        }

        private static void BuildFlagellant(HumanoidRig rig, Transform grip, Renderer eyeL, Renderer eyeR)
        {
            var ash = new Color(0.3f, 0.26f, 0.22f);
            var robe = MeshKit.Part(rig.Hips, "Robe", MeshKit.Lathe("flagRobe", new[]
            {
                new Vector2(0.4f, -0.92f), new Vector2(0.31f, -0.5f), new Vector2(0.23f, -0.05f), new Vector2(0.2f, 0.1f),
            }, 9, true, 320f), Mat.Cloth, Vector3.zero, new Vector3(0f, 20f, 0f));
            ArtLibrary.Tint(robe.GetComponent<Renderer>(), ash);
            ArtLibrary.Tint(MeshKit.Part(rig.Hips, "Rope", MeshKit.Cylinder(0.215f, 0.215f, 0.045f, 9), Mat.Leather, new Vector3(0f, 0.02f, 0f)).GetComponent<Renderer>(), new Color(0.46f, 0.36f, 0.22f));
            var hood = MeshKit.Part(rig.Head, "Hood", MeshKit.Lathe("flagHood", new[]
            {
                new Vector2(0.17f, -0.05f), new Vector2(0.19f, 0.1f), new Vector2(0.12f, 0.26f), new Vector2(0.05f, 0.4f), new Vector2(0f, 0.46f),
            }, 9, true, 280f), Mat.Cloth, new Vector3(0f, 0.03f, -0.01f), new Vector3(0f, 40f, 0f));
            ArtLibrary.Tint(hood.GetComponent<Renderer>(), ash * 0.8f);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 51.4f;
                var thorn = MeshKit.Part(rig.Head, "Thorn", MeshKit.Lathe("flagThorn", new[] { new Vector2(0.012f, 0f), new Vector2(0f, 0.07f) }, 4), Mat.Steel,
                    new Vector3(0f, 0.17f, 0f) + Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 0.15f), new Vector3(-35f, a, 0f));
                ArtLibrary.Tint(thorn.GetComponent<Renderer>(), new Color(0.35f, 0.3f, 0.3f));
            }
            for (int i = 0; i < 2; i++)
            {
                var bind = MeshKit.Part(rig.ArmR, "Binding", MeshKit.Cylinder(0.05f, 0.05f, 0.04f, 6), Mat.Cloth, new Vector3(0f, -0.2f - i * 0.18f, 0f));
                ArtLibrary.Tint(bind.GetComponent<Renderer>(), new Color(0.62f, 0.58f, 0.5f));
            }

            MeshKit.Part(grip, "Handle", MeshKit.Cylinder(0.025f, 0.022f, 0.3f, 6), Mat.Wood, new Vector3(0f, -0.1f, 0f));
            MeshKit.Part(grip, "Pommel", MeshKit.Ball(0.035f, 6, 4), Mat.Steel, new Vector3(0f, -0.11f, 0f));
            for (int c = 0; c < 4; c++)
            {
                float x = (c - 1.5f) * 0.035f;
                float lift = Mathf.Abs(c - 1.5f) * 6f;
                MeshKit.Part(grip, "Lash", MeshKit.Box(new Vector3(0.012f, 0.012f, 0.62f)), Mat.Leather, new Vector3(x, 0.22f, 0.3f), new Vector3(lift, x * 60f, 0f));
                MeshKit.Part(grip, "Stud", MeshKit.Ball(0.026f, 5, 4), Mat.Steel, new Vector3(x * 1.8f, 0.22f + lift * 0.004f, 0.62f));
            }

            var glow = new List<Renderer> { eyeL, eyeR };
            for (int g = 0; g < RageWeltGroups; g++)
            {
                var welts = MeshKit.Pivot(rig.Torso, RageWeltsName + g, Vector3.zero);
                for (int k = 0; k < 3; k++)
                {
                    float side = (g + k) % 2 == 0 ? 1f : -1f;
                    float y = 0.18f + ((g * 3 + k) * 0.07f % 0.4f);
                    float z = (g + k) % 3 == 0 ? 0.13f : -0.12f;
                    var welt = MeshKit.Part(welts, "Welt", MeshKit.Box(new Vector3(0.012f, 0.22f, 0.01f)), Mat.Glow, new Vector3(side * (0.03f + 0.04f * k), y, z), new Vector3(0f, 0f, side * (24f + 10f * k)));
                    ArtLibrary.SetGlow(welt.GetComponent<Renderer>(), WeltRed * 1.1f);
                    glow.Add(welt.GetComponent<Renderer>());
                }
            }
            rig.GlowRenderers = glow.ToArray();
            rig.Torso.localRotation = Quaternion.Euler(14f, 0f, 0f) * rig.Torso.localRotation;
            rig.StrideLength = 1.15f;
        }

        private static HumanoidRig BuildAbyssalSplitter(Transform root)
        {
            var visual = MeshKit.Pivot(root, "SplitterVisual", Vector3.zero);
            var rig = visual.gameObject.AddComponent<HumanoidRig>();
            rig.GlowColor = VoidViolet;
            rig.Hips = MeshKit.Pivot(visual, "Hips", new Vector3(0f, 0.78f, 0f));
            rig.Torso = MeshKit.Pivot(rig.Hips, "Torso", new Vector3(0f, -0.78f, 0f));
            rig.LegL = MeshKit.Pivot(rig.Hips, "LegL", new Vector3(-0.3f, -0.6f, 0f));
            rig.LegR = MeshKit.Pivot(rig.Hips, "LegR", new Vector3(0.3f, -0.6f, 0f));

            var flesh = new Color(0.1f, 0.06f, 0.17f);
            foreach (float side in new[] { -1f, 1f })
            {
                var lobe = MeshKit.Part(rig.Torso, "Lobe", MeshKit.Lathe("splitterLobe", new[]
                {
                    new Vector2(0f, 0f), new Vector2(0.4f, 0.04f), new Vector2(0.58f, 0.3f), new Vector2(0.6f, 0.62f),
                    new Vector2(0.46f, 0.98f), new Vector2(0.22f, 1.18f), new Vector2(0f, 1.22f),
                }, 12, false), Mat.Voidstone, new Vector3(side * 0.34f, 0f, 0f), new Vector3(0f, 0f, side * -5f), new Vector3(1f, 1f, 0.96f));
                ArtLibrary.Tint(lobe.GetComponent<Renderer>(), flesh * (side > 0f ? 1f : 1.2f));
            }
            var seam = MeshKit.Part(rig.Torso, "Seam", MeshKit.Box(new Vector3(0.035f, 1.05f, 0.04f)), Mat.Glow, new Vector3(0f, 0.7f, 0.5f));
            ArtLibrary.SetGlow(seam.GetComponent<Renderer>(), VoidViolet * 0.4f);
            var seamBack = MeshKit.Part(rig.Torso, "SeamBack", MeshKit.Box(new Vector3(0.035f, 1.05f, 0.04f)), Mat.Glow, new Vector3(0f, 0.7f, -0.5f));
            ArtLibrary.SetGlow(seamBack.GetComponent<Renderer>(), VoidViolet * 0.4f);
            WeakPoint.Add(rig.Torso, new Vector3(0f, 0.7f, 0.52f), 0.12f, VoidViolet * 0.45f);

            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f + 15f;
                var crack = MeshKit.Part(rig.Torso, "Crack", MeshKit.Box(new Vector3(0.02f, 0.3f + (i % 2) * 0.16f, 0.015f)), Mat.Glow,
                    Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.45f + (i % 3) * 0.14f, 0.6f), new Vector3(0f, a, (i % 2 == 0 ? 1f : -1f) * 22f));
                ArtLibrary.SetGlow(crack.GetComponent<Renderer>(), VoidViolet * 0.3f);
            }
            for (int i = 0; i < 5; i++)
            {
                float a = -70f + i * 35f;
                var spike = MeshKit.Part(rig.Torso, "Spike", MeshKit.Lathe("splitterSpike", new[] { new Vector2(0.06f, 0f), new Vector2(0.035f, 0.22f), new Vector2(0f, 0.5f + (i % 2) * 0.16f) }, 5), Mat.Obsidian,
                    Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 1f, -0.36f), new Vector3(-48f, a, 0f));
                ArtLibrary.Tint(spike.GetComponent<Renderer>(), flesh * 1.6f);
            }

            rig.Head = MeshKit.Pivot(rig.Torso, "Head", new Vector3(0f, 0.92f, 0.42f));
            var eyes = new List<Renderer>();
            for (int i = 0; i < 5; i++)
            {
                float s = i % 2 == 0 ? 1f : -1f;
                var eye = MeshKit.Part(rig.Head, "Eye", MeshKit.Ball(0.04f + (i == 0 ? 0.03f : 0f), 6, 4), Mat.Glow, new Vector3(s * (0.05f + i * 0.045f), 0.04f - i * 0.05f, 0.04f - i * 0.01f));
                ArtLibrary.SetGlow(eye.GetComponent<Renderer>(), VoidViolet * 0.9f);
                eyes.Add(eye.GetComponent<Renderer>());
            }

            rig.ArmL = MeshKit.Pivot(rig.Torso, "ArmL", new Vector3(-0.72f, 0.7f, 0f));
            rig.ArmR = MeshKit.Pivot(rig.Torso, "ArmR", new Vector3(0.72f, 0.7f, 0f));
            foreach (var limb in new[] { rig.ArmL, rig.ArmR, rig.LegL, rig.LegR })
            {
                bool leg = limb == rig.LegL || limb == rig.LegR;
                var tendril = MeshKit.Part(limb, "Tendril", MeshKit.Lathe("splitterTendril", new[]
                {
                    new Vector2(0f, 0f), new Vector2(0.14f, -0.04f), new Vector2(0.1f, -0.34f), new Vector2(0.05f, -0.58f), new Vector2(0f, leg ? -0.66f : -0.74f),
                }, 7, false), Mat.Voidstone, Vector3.zero);
                ArtLibrary.Tint(tendril.GetComponent<Renderer>(), flesh * 1.3f);
            }

            rig.GlowRenderers = eyes.ToArray();
            rig.StrideLength = 0.6f;
            rig.Soft = true;
            return rig;
        }
    }
}
