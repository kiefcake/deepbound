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

        private static void BuildSirenHusk(HumanoidRig rig)
        {
            FleshBody(rig, new FleshLook { Skin = SirenTide, Girth = 1.25f, Belly = 1f, Limb = 1.15f, Claws = true });
            var bloat = SirenTide * 0.78f;
            var barnacle = new Color(0.72f, 0.7f, 0.62f);

            Tinted(rig.Hips, "Gown", MeshKit.Lathe("sirenGown", new[]
            {
                new Vector2(0.44f, -0.92f), new Vector2(0.34f, -0.55f), new Vector2(0.25f, -0.14f), new Vector2(0.21f, 0.06f),
            }, 10, true, 230f), Mat.Cloth, new Color(0.14f, 0.26f, 0.24f), Vector3.zero, new Vector3(0f, 65f, 0f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f + 20f;
                Tinted(rig.Hips, "Rag", MeshKit.Box(new Vector3(0.1f, 0.36f + (i % 3) * 0.1f, 0.012f)), Mat.Cloth, new Color(0.1f, 0.2f, 0.18f),
                    Quaternion.Euler(0f, a, 0f) * new Vector3(0f, -0.95f, 0.4f), new Vector3(8f, a, 0f));
            }

            for (int i = 0; i < 14; i++)
            {
                var at = new Vector3((i % 2 == 0 ? -1f : 1f) * (0.12f + (i % 3) * 0.05f), 0.28f + (i * 0.037f % 0.32f), (i % 4 < 2 ? -0.11f : 0.1f));
                Tinted(rig.Torso, "Barnacle", MeshKit.Lathe("barnacle", new[] { new Vector2(0.03f, 0f), new Vector2(0.024f, 0.025f), new Vector2(0.012f, 0.035f) }, 6), Mat.Bone, barnacle * (0.85f + 0.05f * (i % 3)),
                    at, new Vector3(at.z > 0f ? 80f : -80f, 0f, at.x * 160f), Vector3.one * (0.8f + 0.25f * (i % 3)));
            }
            foreach (float side in new[] { -1f, 1f })
                for (int k = 0; k < 4; k++)
                    Tinted(rig.Torso, "ShoulderBarnacle", MeshKit.Lathe("barnacle", new[] { new Vector2(0.03f, 0f), new Vector2(0.024f, 0.025f), new Vector2(0.012f, 0.035f) }, 6), Mat.Bone, barnacle,
                        new Vector3(side * (0.2f + k * 0.03f), 0.63f, -0.04f + k * 0.03f), new Vector3(0f, 0f, side * -20f), Vector3.one * (1.2f - k * 0.15f));

            var head = rig.Head;
            Tinted(head, "Dome", MeshKit.Ball(0.17f, 12, 9), Mat.Bone, bloat, new Vector3(0f, 0.12f, -0.02f), Vector3.zero, new Vector3(1.15f, 0.85f, 1.05f));
            Tinted(head, "UpperLip", MeshKit.Box(new Vector3(0.3f, 0.05f, 0.2f)), Mat.Bone, bloat * 0.9f, new Vector3(0f, 0.04f, 0.1f), new Vector3(-6f, 0f, 0f));
            Tinted(head, "Underbite", MeshKit.Lathe("sirenJaw", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.17f, 0.03f), new Vector2(0.19f, 0.12f), new Vector2(0.15f, 0.22f), new Vector2(0f, 0.26f),
            }, 10, true, 180f), Mat.Bone, SirenTide * 0.95f, new Vector3(0f, -0.06f, -0.04f), new Vector3(-100f, 90f, 0f), new Vector3(1f, 1f, 0.45f));
            Tinted(head, "Gullet", MeshKit.Box(new Vector3(0.24f, 0.08f, 0.16f)), Mat.Dark, new Color(0.04f, 0.06f, 0.06f), new Vector3(0f, -0.01f, 0.1f));
            for (int i = 0; i < 9; i++)
            {
                float x = -0.13f + i * 0.0325f;
                Tinted(head, "LowFang", MeshKit.Lathe("sirenFang", new[] { new Vector2(0.011f, 0f), new Vector2(0.005f, 0.05f), new Vector2(0f, 0.1f) }, 4), Mat.Bone, new Color(0.86f, 0.88f, 0.8f),
                    new Vector3(x, -0.04f, 0.15f + 0.03f * Mathf.Cos(x * 9f)), new Vector3(-12f, 0f, x * 40f), Vector3.one * (1.2f - Mathf.Abs(x) * 2f));
                if (i % 2 == 0)
                    Tinted(head, "TopFang", MeshKit.Lathe("sirenFang", new[] { new Vector2(0.011f, 0f), new Vector2(0.005f, 0.05f), new Vector2(0f, 0.1f) }, 4), Mat.Bone, new Color(0.86f, 0.88f, 0.8f),
                        new Vector3(x, 0.03f, 0.18f), new Vector3(170f, 0f, -x * 30f), Vector3.one * 0.8f);
            }
            var eyeL = Lit(head, "DeadEyeL", MeshKit.Ball(0.022f, 6, 4), new Color(0.75f, 0.85f, 0.8f) * 0.35f, new Vector3(-0.15f, 0.16f, 0.09f));
            var eyeR = Lit(head, "DeadEyeR", MeshKit.Ball(0.022f, 6, 4), new Color(0.75f, 0.85f, 0.8f) * 0.35f, new Vector3(0.15f, 0.16f, 0.09f));

            for (int i = 0; i < 6; i++)
            {
                float t = i / 5f;
                Tinted(head, "Stalk", MeshKit.Cylinder(0.014f, 0.011f, 0.11f, 5), Mat.Bone, bloat,
                    new Vector3(0f, 0.27f + 0.12f * Mathf.Sin(t * 2.4f), -0.02f + t * 0.42f), new Vector3(70f - t * 110f, 0f, 0f));
            }
            var bulb = Lit(head, "LureBulb", MeshKit.Ball(0.06f, 8, 6), SirenLure, new Vector3(0f, 0.25f, 0.46f));
            WeakPoint.Add(head, new Vector3(0f, 0.25f, 0.46f), 0.09f, SirenLure);

            var hair = new Color(0.07f, 0.12f, 0.1f);
            for (int i = 0; i < 13; i++)
            {
                float a = (-110f + i * 18f) * Mathf.Deg2Rad;
                float len = 0.7f + (i % 4) * 0.15f;
                Tinted(head, "Kelp", MeshKit.Box(new Vector3(0.035f, len, 0.012f)), Mat.Cloth, hair * (0.9f + 0.06f * (i % 3)),
                    new Vector3(Mathf.Sin(a) * 0.18f, 0.12f - len * 0.5f, -Mathf.Cos(a) * 0.15f - 0.04f), new Vector3(6f, 0f, Mathf.Sin(a) * 6f));
            }
            foreach (var arm in new[] { rig.ArmL, rig.ArmR })
                for (int k = 0; k < 2; k++)
                    Tinted(arm, "Kelp", MeshKit.Box(new Vector3(0.05f, 0.46f, 0.01f)), Mat.Cloth, new Color(0.18f, 0.32f, 0.2f), new Vector3((k - 0.5f) * 0.06f, -0.42f, 0.05f), new Vector3(0f, k * 40f, k * 8f));

            rig.Torso.localRotation = Quaternion.Euler(12f, 0f, 0f) * rig.Torso.localRotation;
            rig.GlowRenderers = new[] { eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>(), bulb.GetComponent<Renderer>() };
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

        private static void BuildFlagellant(HumanoidRig rig, Transform grip)
        {
            var skin = new Color(0.66f, 0.5f, 0.42f);
            FleshBody(rig, new FleshLook { Skin = skin, Girth = 1.05f, Limb = 1.1f });
            var ash = new Color(0.3f, 0.26f, 0.22f);
            var iron = new Color(0.34f, 0.32f, 0.3f);
            var scab = new Color(0.36f, 0.12f, 0.1f);

            Tinted(rig.Hips, "Skirt", MeshKit.Lathe("flagSkirt", new[]
            {
                new Vector2(0.36f, -0.62f), new Vector2(0.28f, -0.3f), new Vector2(0.2f, 0.02f), new Vector2(0.18f, 0.1f),
            }, 9), Mat.Cloth, ash, Vector3.zero, new Vector3(0f, 20f, 0f));
            Tinted(rig.Hips, "Rope", MeshKit.Cylinder(0.2f, 0.2f, 0.045f, 9), Mat.Leather, new Color(0.46f, 0.36f, 0.22f), new Vector3(0f, 0.06f, 0f));
            Tinted(rig.Hips, "RopeEnd", MeshKit.Box(new Vector3(0.025f, 0.42f, 0.025f)), Mat.Leather, new Color(0.46f, 0.36f, 0.22f), new Vector3(0.12f, -0.15f, 0.16f), new Vector3(0f, 0f, 6f));

            for (int i = 0; i < 9; i++)
            {
                float y = 0.2f + i * 0.045f;
                Tinted(rig.Torso, "Scar", MeshKit.Box(new Vector3(0.26f - Mathf.Abs(i - 4) * 0.015f, 0.012f, 0.012f)), Mat.Bone, scab,
                    new Vector3(0f, y, -0.145f), new Vector3(0f, 0f, (i % 2 == 0 ? 1f : -1f) * (18f + i * 3f)));
            }
            Tinted(rig.Torso, "Sash", MeshKit.Box(new Vector3(0.07f, 0.66f, 0.03f)), Mat.Cloth, ash * 0.8f, new Vector3(0.02f, 0.33f, 0.13f), new Vector3(0f, 0f, -38f));
            Tinted(rig.Torso, "SashBack", MeshKit.Box(new Vector3(0.07f, 0.66f, 0.03f)), Mat.Cloth, ash * 0.8f, new Vector3(0.02f, 0.33f, -0.13f), new Vector3(0f, 0f, 38f));

            var head = rig.Head;
            Tinted(head, "Scalp", MeshKit.Ball(0.13f, 10, 8), Mat.Bone, skin * 0.9f, new Vector3(0f, 0.12f, -0.02f), Vector3.zero, new Vector3(0.95f, 1.05f, 1.05f));
            Tinted(head, "Mask", MeshKit.Lathe("penitentMask", new[]
            {
                new Vector2(0.14f, -0.02f), new Vector2(0.145f, 0.12f), new Vector2(0.13f, 0.24f), new Vector2(0.06f, 0.29f), new Vector2(0f, 0.3f),
            }, 12, true, 200f), Mat.Steel, iron, new Vector3(0f, 0f, -0.01f), new Vector3(0f, 80f, 0f), new Vector3(1f, 1f, 1.05f));
            Tinted(head, "SlitV", MeshKit.Box(new Vector3(0.022f, 0.16f, 0.03f)), Mat.Dark, new Color(0.03f, 0.03f, 0.03f), new Vector3(0f, 0.13f, 0.14f));
            Tinted(head, "SlitH", MeshKit.Box(new Vector3(0.14f, 0.022f, 0.03f)), Mat.Dark, new Color(0.03f, 0.03f, 0.03f), new Vector3(0f, 0.16f, 0.138f));
            var eyeL = Lit(head, "EyeL", MeshKit.Ball(0.01f, 5, 4), WeltRed * 0.8f, new Vector3(-0.035f, 0.16f, 0.13f));
            var eyeR = Lit(head, "EyeR", MeshKit.Ball(0.01f, 5, 4), WeltRed * 0.8f, new Vector3(0.035f, 0.16f, 0.13f));
            for (int i = 0; i < 6; i++)
            {
                float a = (-60f + i * 24f) * Mathf.Deg2Rad;
                Tinted(head, "Rivet", MeshKit.Ball(0.012f, 5, 4), Mat.Steel, iron * 1.3f, new Vector3(Mathf.Sin(a) * 0.145f, 0.02f, Mathf.Cos(a) * 0.15f));
            }
            Tinted(head, "Band", MeshKit.Cylinder(0.15f, 0.15f, 0.03f, 12), Mat.Steel, iron * 0.85f, new Vector3(0f, 0.2f, -0.01f), Vector3.zero, new Vector3(1f, 1f, 1.05f));
            for (int i = 0; i < 9; i++)
            {
                float a = i * 40f;
                Tinted(head, "Thorn", MeshKit.Lathe("flagThorn", new[] { new Vector2(0.012f, 0f), new Vector2(0f, 0.08f) }, 4), Mat.Steel, new Color(0.35f, 0.3f, 0.3f),
                    new Vector3(0f, 0.21f, -0.01f) + Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 0.15f), new Vector3(-55f, a, 0f));
            }
            Tinted(head, "Cowl", MeshKit.Lathe("flagCowl", new[]
            {
                new Vector2(0.2f, -0.1f), new Vector2(0.19f, 0.06f), new Vector2(0.15f, 0.16f),
            }, 9, true, 200f), Mat.Cloth, ash * 0.8f, new Vector3(0f, -0.04f, -0.02f), new Vector3(0f, -100f, 0f));

            for (int i = 0; i < 3; i++)
                Tinted(rig.ArmR, "Binding", MeshKit.Cylinder(0.05f, 0.05f, 0.04f, 6), Mat.Cloth, new Color(0.62f, 0.58f, 0.5f), new Vector3(0f, -0.38f - i * 0.08f, 0f));
            for (int i = 0; i < 3; i++)
                Tinted(rig.ArmL, "Binding", MeshKit.Cylinder(0.05f, 0.05f, 0.04f, 6), Mat.Cloth, new Color(0.62f, 0.58f, 0.5f), new Vector3(0f, -0.4f - i * 0.08f, 0f));

            MeshKit.Part(grip, "Handle", MeshKit.Cylinder(0.025f, 0.022f, 0.3f, 6), Mat.Wood, new Vector3(0f, -0.1f, 0f));
            MeshKit.Part(grip, "Pommel", MeshKit.Ball(0.035f, 6, 4), Mat.Steel, new Vector3(0f, -0.11f, 0f));
            for (int c = 0; c < 4; c++)
            {
                float x = (c - 1.5f) * 0.035f;
                float lift = Mathf.Abs(c - 1.5f) * 6f;
                MeshKit.Part(grip, "Lash", MeshKit.Box(new Vector3(0.012f, 0.012f, 0.62f)), Mat.Leather, new Vector3(x, 0.22f, 0.3f), new Vector3(lift, x * 60f, 0f));
                MeshKit.Part(grip, "Stud", MeshKit.Ball(0.026f, 5, 4), Mat.Steel, new Vector3(x * 1.8f, 0.22f + lift * 0.004f, 0.62f));
            }

            var glow = new List<Renderer> { eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>() };
            for (int g = 0; g < RageWeltGroups; g++)
            {
                var welts = MeshKit.Pivot(rig.Torso, RageWeltsName + g, Vector3.zero);
                for (int k = 0; k < 3; k++)
                {
                    float side = (g + k) % 2 == 0 ? 1f : -1f;
                    float y = 0.2f + ((g * 3 + k) * 0.07f % 0.38f);
                    float z = (g + k) % 3 == 0 ? 0.135f : -0.14f;
                    var welt = MeshKit.Part(welts, "Welt", MeshKit.Box(new Vector3(0.014f, 0.22f, 0.012f)), Mat.Glow, new Vector3(side * (0.03f + 0.04f * k), y, z), new Vector3(0f, 0f, side * (24f + 10f * k)));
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
