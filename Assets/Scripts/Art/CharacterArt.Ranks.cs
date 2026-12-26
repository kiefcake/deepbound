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

        private static Mesh KelpStrand(string key, Vector3 root, float len, float width, float sway, int seed)
        {
            return BeastKit.Patch("kelp" + key, 2, 10, (u, v) =>
            {
                float w = width * (1f - 0.55f * v) * (0.8f + 0.25f * Mathf.Sin(v * 9f + seed));
                return root + new Vector3((u - 0.5f) * w + sway * Mathf.Sin(v * 4.2f + seed) * v, -len * v, -0.03f * v + 0.015f * Mathf.Sin(v * 6f + seed * 0.7f));
            }, 0.004f, root + new Vector3(0f, -len * 0.5f, 0.2f));
        }

        private static Mesh Barnacle(float r) => BeastKit.Sweep("barnacle" + BeastKit.K(r), new[] { Vector3.zero, new Vector3(0f, r * 0.55f, 0f), new Vector3(0f, r * 0.95f, 0f), new Vector3(0f, r * 1.05f, 0f) },
            new[] { r, r * 0.8f, r * 0.5f, r * 0.3f }, new[] { r, r * 0.8f, r * 0.5f, r * 0.3f }, 7, null, false);

        private static void BuildSirenHusk(HumanoidRig rig)
        {
            FleshBody(rig, new FleshLook { Skin = SirenTide, Girth = 1.25f, Belly = 1f, Limb = 1.15f, Claws = true });
            var bloat = SirenTide * 0.78f;
            var barnacle = new Color(0.72f, 0.7f, 0.62f);
            var fang = new Color(0.86f, 0.88f, 0.8f);

            Tinted(rig.Hips, "Gown", BeastKit.Drape("sirenGown", new[] { new Vector2(0.22f, 0.08f), new Vector2(0.26f, -0.14f), new Vector2(0.32f, -0.5f), new Vector2(0.4f, -0.8f), new Vector2(0.45f, -0.94f) },
                180f, 250f, 7, 0.03f, 0.14f, 5, 0.95f, 0.007f, 30, 8), Mat.Cloth, new Color(0.14f, 0.26f, 0.24f), Vector3.zero);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f + 20f;
                var dir = Quaternion.Euler(0f, a, 0f);
                Tinted(rig.Hips, "Rag", KelpStrand("sirenRag" + i, dir * new Vector3(0f, -0.62f, 0.38f), 0.3f + (i % 3) * 0.1f, 0.1f, 0.03f, i), Mat.Cloth, new Color(0.1f, 0.2f, 0.18f), Vector3.zero, new Vector3(0f, a, 0f));
            }

            for (int i = 0; i < 14; i++)
            {
                var at = new Vector3((i % 2 == 0 ? -1f : 1f) * (0.12f + (i % 3) * 0.05f), 0.28f + (i * 0.037f % 0.32f), (i % 4 < 2 ? -0.13f : 0.13f));
                Tinted(rig.Torso, "Barnacle", Barnacle(0.026f + (i % 3) * 0.007f), Mat.Bone, barnacle * (0.85f + 0.05f * (i % 3)), at, new Vector3(at.z > 0f ? 80f : -80f, 0f, at.x * 160f));
            }
            foreach (float side in BothSides)
                for (int k = 0; k < 4; k++)
                    Tinted(rig.Torso, "ShoulderBarnacle", Barnacle(0.034f - k * 0.004f), Mat.Bone, barnacle, new Vector3(side * (0.2f + k * 0.03f), 0.63f, -0.04f + k * 0.03f), new Vector3(0f, 0f, side * -20f));

            var head = rig.Head;
            Tinted(head, "Dome", BeastKit.Blob("sirenDome", new Vector3(0.2f, 0.15f, 0.18f), 14, 10, p =>
            {
                p.y += 0.03f * Mathf.Sin(p.x * 30f) * Mathf.Clamp01(p.y / 0.15f);
                if (p.y < 0f) p.y *= 0.7f;
                return p;
            }), Mat.Bone, bloat, new Vector3(0f, 0.13f, -0.02f));
            Tinted(head, "UpperLip", BeastKit.Blob("sirenLip", new Vector3(0.15f, 0.03f, 0.1f), 12, 6, p => { if (p.z > 0f) p.y -= 0.02f * (p.z / 0.1f); return p; }), Mat.Bone, bloat * 0.9f, new Vector3(0f, 0.045f, 0.1f));
            Tinted(head, "Underbite", BeastKit.Shell("sirenJaw", new Vector3(0.18f, 0.1f, 0.2f), -90f, 0f, -95f, 95f, 0.02f, 14, 5), Mat.Bone, SirenTide * 0.95f, new Vector3(0f, 0.02f, 0.02f));
            Tinted(head, "Gullet", BeastKit.Egg(new Vector3(0.13f, 0.045f, 0.1f), 10, 6), Mat.Dark, new Color(0.04f, 0.06f, 0.06f), new Vector3(0f, 0f, 0.08f));
            for (int i = 0; i < 9; i++)
            {
                float x = -0.13f + i * 0.0325f;
                float big = 1.2f - Mathf.Abs(x) * 2f;
                Tinted(head, "LowFang", BeastKit.Claw(0.085f * big, 0.011f * big, -18f, 0.8f, 5, 4), Mat.Bone, fang, new Vector3(x, -0.03f, 0.1f + 0.1f * Mathf.Cos(x * 9f)), new Vector3(-10f, 0f, x * 40f));
                if (i % 2 == 0)
                    Tinted(head, "TopFang", BeastKit.Claw(0.07f, 0.009f, 15f, 0.8f, 5, 4), Mat.Bone, fang, new Vector3(x, 0.035f, 0.17f + 0.02f * Mathf.Cos(x * 9f)), new Vector3(170f, 0f, -x * 30f));
            }
            var eyeL = Lit(head, "DeadEyeL", BeastKit.Egg(new Vector3(0.024f, 0.02f, 0.018f), 7, 5), new Color(0.75f, 0.85f, 0.8f) * 0.35f, new Vector3(-0.155f, 0.16f, 0.09f));
            var eyeR = Lit(head, "DeadEyeR", BeastKit.Egg(new Vector3(0.024f, 0.02f, 0.018f), 7, 5), new Color(0.75f, 0.85f, 0.8f) * 0.35f, new Vector3(0.155f, 0.16f, 0.09f));
            foreach (float side in BothSides)
                Tinted(head, "Lid", BeastKit.Shell("sirenLid", new Vector3(0.03f, 0.026f, 0.024f), 10f, 90f, -120f, 120f, 0.004f, 8, 3), Mat.Bone, bloat * 0.85f, new Vector3(side * 0.155f, 0.162f, 0.088f), new Vector3(0f, side * 30f, 0f));

            var stalk = BeastKit.Curve(10, new Vector3(0f, 0.27f, -0.02f), new Vector3(0f, 0.46f, 0.08f), new Vector3(0f, 0.42f, 0.34f), new Vector3(0f, 0.27f, 0.44f));
            Tinted(head, "Stalk", BeastKit.Sweep("sirenStalk", stalk, BeastKit.Taper(10, 0.022f, 0.01f), BeastKit.Taper(10, 0.022f, 0.01f), 7), Mat.Bone, bloat, Vector3.zero);
            for (int k = 1; k < 9; k += 2)
                Tinted(head, "Stalk", BeastKit.Egg(new Vector3(0.016f, 0.01f, 0.016f), 6, 4), Mat.Bone, bloat * 0.85f, stalk[k]);
            var bulb = Lit(head, "LureBulb", BeastKit.Egg(new Vector3(0.055f, 0.065f, 0.055f), 10, 7), SirenLure, new Vector3(0f, 0.22f, 0.46f));
            Tinted(head, "LureCap", BeastKit.Shell("lureCap", new Vector3(0.06f, 0.05f, 0.06f), 30f, 90f, 0f, 360f, 0.004f, 10, 3), Mat.Bone, bloat * 0.9f, new Vector3(0f, 0.235f, 0.46f));
            WeakPoint.Add(head, new Vector3(0f, 0.22f, 0.46f), 0.09f, SirenLure);

            var hair = new Color(0.07f, 0.12f, 0.1f);
            for (int i = 0; i < 13; i++)
            {
                float a = (-110f + i * 18f) * Mathf.Deg2Rad;
                float len = 0.7f + (i % 4) * 0.15f;
                Tinted(head, "Kelp", KelpStrand("sirenHair" + i, new Vector3(Mathf.Sin(a) * 0.18f, 0.16f, -Mathf.Cos(a) * 0.15f - 0.04f), len, 0.04f, 0.04f, i), Mat.Cloth, hair * (0.9f + 0.06f * (i % 3)), Vector3.zero);
            }
            foreach (var arm in new[] { rig.ArmL, rig.ArmR })
                for (int k = 0; k < 2; k++)
                    Tinted(arm, "Kelp", KelpStrand("sirenArmKelp" + k, new Vector3((k - 0.5f) * 0.06f, -0.2f, 0.05f), 0.46f, 0.05f, 0.03f, k + 3), Mat.Cloth, new Color(0.18f, 0.32f, 0.2f), Vector3.zero, new Vector3(0f, k * 40f, 0f));

            rig.Rest = new HumanoidRig.Stance
            {
                Torso = new Vector3(12f, 0f, 5f),
                Head = new Vector3(-6f, 6f, -3f),
                ArmR = new Vector3(-9f, 0f, 6f),
                ArmL = new Vector3(-9f, 0f, -8f),
                LegR = new Vector3(-4f, 0f, 0f),
                LegL = new Vector3(4f, 0f, 0f),
            };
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
            var rope = new Color(0.46f, 0.36f, 0.22f);
            var linen = new Color(0.62f, 0.58f, 0.5f);

            Tinted(rig.Hips, "Skirt", BeastKit.Drape("flagSkirt", new[] { new Vector2(0.18f, 0.1f), new Vector2(0.2f, -0.05f), new Vector2(0.26f, -0.32f), new Vector2(0.34f, -0.6f) },
                0f, 360f, 8, 0.026f, 0.12f, 17, 0.9f, 0.007f, 32, 7), Mat.Cloth, ash, Vector3.zero);
            var cord = BeastKit.Ellipse(new Vector3(0f, 0.06f, 0f), new Vector3(0.198f, 0f, 0f), new Vector3(0f, 0f, 0.182f), 18);
            for (int i = 0; i < cord.Length; i++) cord[i].y += 0.006f * Mathf.Sin(i * 2.1f);
            Tinted(rig.Hips, "Rope", BeastKit.Sweep("flagRope", cord, BeastKit.Fill(18, 0.014f), BeastKit.Fill(18, 0.014f), 6, null, false, true), Mat.Leather, rope, Vector3.zero);
            Tinted(rig.Hips, "RopeEnd", BeastKit.Sweep("flagRopeEnd", BeastKit.Curve(7, new Vector3(0.11f, 0.06f, 0.16f), new Vector3(0.13f, -0.1f, 0.2f), new Vector3(0.11f, -0.36f, 0.21f)), BeastKit.Fill(7, 0.012f), BeastKit.Fill(7, 0.012f), 6),
                Mat.Leather, rope, Vector3.zero);
            Tinted(rig.Hips, "RopeEnd", BeastKit.Egg(new Vector3(0.022f, 0.026f, 0.022f), 7, 5), Mat.Leather, rope * 0.9f, new Vector3(0.11f, 0.06f, 0.168f));
            Tinted(rig.Hips, "RopeEnd", BeastKit.Egg(new Vector3(0.019f, 0.024f, 0.019f), 7, 5), Mat.Leather, rope * 0.9f, new Vector3(0.11f, -0.37f, 0.21f));

            for (int i = 0; i < 9; i++)
            {
                float y = 0.2f + i * 0.045f, w = 0.13f - Mathf.Abs(i - 4) * 0.008f, tilt = (i % 2 == 0 ? 1f : -1f) * (0.04f + i * 0.004f);
                var scar = new Vector3[5];
                for (int k = 0; k < 5; k++)
                {
                    float x = Mathf.Lerp(-w, w, k / 4f);
                    scar[k] = new Vector3(x, y + x * tilt * 4f, -0.128f - 0.012f * (1f - (x / w) * (x / w)));
                }
                Tinted(rig.Torso, "Scar", BeastKit.Sweep("flagScar" + i, scar, BeastKit.Fill(5, 0.006f), BeastKit.Fill(5, 0.004f), 4, Vector3.back), Mat.Bone, scab, Vector3.zero);
            }
            foreach (float face in BothSides)
            {
                var band = BeastKit.Curve(8, new Vector3(-0.17f, 0.6f, face * 0.06f), new Vector3(-0.1f, 0.52f, face * 0.14f), new Vector3(0.06f, 0.3f, face * 0.15f), new Vector3(0.18f, 0.06f, face * 0.12f));
                Tinted(rig.Torso, face > 0f ? "Sash" : "SashBack", BeastKit.Sweep("flagSash" + face, band, BeastKit.Fill(8, 0.034f), BeastKit.Fill(8, 0.008f), 5, Vector3.forward * face), Mat.Cloth, ash * 0.8f, Vector3.zero);
            }

            var head = rig.Head;
            Tinted(head, "Scalp", BeastKit.Egg(new Vector3(0.12f, 0.135f, 0.135f), 12, 9), Mat.Bone, skin * 0.9f, new Vector3(0f, 0.12f, -0.02f));
            var maskR = new Vector3(0.142f, 0.16f, 0.15f);
            Tinted(head, "Mask", BeastKit.Shell("penitentMask", maskR, -38f, 72f, -100f, 100f, 0.008f, 18, 8), Mat.Steel, iron, new Vector3(0f, 0.11f, -0.01f));
            Tinted(head, "SlitV", BeastKit.Block(new Vector3(0.018f, 0.15f, 0.02f), 0.004f), Mat.Dark, new Color(0.03f, 0.03f, 0.03f), new Vector3(0f, 0.13f, 0.142f), new Vector3(-6f, 0f, 0f));
            Tinted(head, "SlitH", BeastKit.Sweep("flagSlitH", BeastKit.Latitude(maskR, 18f, -32f, 32f, 7, 0.002f), BeastKit.Fill(7, 0.008f), BeastKit.Fill(7, 0.008f), 4), Mat.Dark, new Color(0.03f, 0.03f, 0.03f), new Vector3(0f, 0.11f, -0.01f));
            var eyeL = Lit(head, "EyeL", BeastKit.Egg(new Vector3(0.011f, 0.007f, 0.006f), 6, 4), WeltRed * 0.8f, new Vector3(-0.035f, 0.16f, 0.13f));
            var eyeR = Lit(head, "EyeR", BeastKit.Egg(new Vector3(0.011f, 0.007f, 0.006f), 6, 4), WeltRed * 0.8f, new Vector3(0.035f, 0.16f, 0.13f));
            BeastKit.Studs(head, "Rivet", BeastKit.Latitude(maskR, -28f, -80f, 80f, 7, 0.006f), 0.0085f, Mat.Steel, iron * 1.3f);
            Tinted(head, "Band", BeastKit.Sweep("flagBand", BeastKit.Latitude(maskR, 52f, 0f, 345f, 24, 0.004f), BeastKit.Fill(24, 0.01f), BeastKit.Fill(24, 0.016f), 5, Vector3.up, false, true), Mat.Steel, iron * 0.85f, new Vector3(0f, 0.11f, -0.01f));
            for (int i = 0; i < 9; i++)
            {
                float a = i * 40f;
                var at = new Vector3(0f, 0.11f, -0.01f) + BeastKit.ShellPoint(maskR + Vector3.one * 0.01f, 52f, a);
                Tinted(head, "Thorn", BeastKit.Horn(0.08f, 0.011f, 12f, 0f, 0, 5, 4), Mat.Steel, new Color(0.35f, 0.3f, 0.3f), at, new Vector3(-50f, a, 0f));
            }
            Tinted(head, "Cowl", BeastKit.Drape("flagCowl", new[] { new Vector2(0.15f, 0.2f), new Vector2(0.19f, 0.08f), new Vector2(0.21f, -0.06f), new Vector2(0.24f, -0.14f) }, 180f, 220f, 6, 0.014f, 0.05f, 3, 1f, 0.006f, 22, 5),
                Mat.Cloth, ash * 0.8f, new Vector3(0f, 0f, -0.02f));

            foreach (var (arm, y0) in new[] { (rig.ArmR, -0.38f), (rig.ArmL, -0.4f) })
                for (int i = 0; i < 3; i++)
                {
                    var wrap = BeastKit.Ellipse(new Vector3(0f, y0 - i * 0.08f, 0f), new Vector3(0.047f, 0f, 0f), new Vector3(0f, 0.012f, 0.04f), 12);
                    Tinted(arm, "Binding", BeastKit.Sweep("flagWrap" + i + y0, wrap, BeastKit.Fill(12, 0.012f), BeastKit.Fill(12, 0.012f), 5, null, false, true), Mat.Cloth, linen, Vector3.zero);
                }

            Tinted(grip, "Handle", WrappedGrip("flail", -0.24f, 0.06f, 0.022f, 6), Mat.Wood, new Color(0.36f, 0.26f, 0.18f), Vector3.zero);
            Tinted(grip, "Pommel", BeastKit.Egg(new Vector3(0.03f, 0.026f, 0.03f), 8, 5), Mat.Steel, iron * 1.2f, new Vector3(0f, -0.25f, 0f));
            Tinted(grip, "Pommel", ItemKit.Torus(0.026f, 0.007f, 12, 5), Mat.Steel, iron * 1.2f, new Vector3(0f, 0.065f, 0f));
            for (int c = 0; c < 4; c++)
            {
                float x = (c - 1.5f) * 0.035f, lift = Mathf.Abs(c - 1.5f) * 0.03f;
                var lash = BeastKit.Curve(8, new Vector3(x * 0.3f, 0.07f, 0f), new Vector3(x * 0.8f, 0.2f, 0.12f), new Vector3(x * 1.4f, 0.16f + lift, 0.4f), new Vector3(x * 1.8f, 0.22f + lift, 0.62f));
                Tinted(grip, "Lash", BeastKit.Sweep("flagLash" + c, lash, BeastKit.Taper(8, 0.008f, 0.005f), BeastKit.Taper(8, 0.008f, 0.005f), 5), Mat.Leather, new Color(0.24f, 0.16f, 0.1f), Vector3.zero);
                for (int k = 2; k < 8; k += 2) Tinted(grip, "Lash", BeastKit.Egg(new Vector3(0.009f, 0.009f, 0.012f), 5, 3), Mat.Leather, new Color(0.2f, 0.13f, 0.08f), lash[k]);
                Tinted(grip, "Stud", BeastKit.Horn(0.04f, 0.018f, 0f, 0f, 0, 6, 3), Mat.Steel, iron * 1.2f, lash[7], new Vector3(80f, 0f, 0f));
            }

            var glow = new List<Renderer> { eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>() };
            for (int g = 0; g < RageWeltGroups; g++)
            {
                var welts = MeshKit.Pivot(rig.Torso, RageWeltsName + g, Vector3.zero);
                for (int k = 0; k < 3; k++)
                {
                    float side = (g + k) % 2 == 0 ? 1f : -1f;
                    float y = 0.2f + ((g * 3 + k) * 0.07f % 0.38f);
                    float z = (g + k) % 3 == 0 ? 1f : -1f;
                    float x0 = side * (0.03f + 0.04f * k);
                    var pts = new Vector3[5];
                    for (int q = 0; q < 5; q++)
                    {
                        float t = (q - 2) / 2f;
                        float x = x0 + t * 0.045f * side;
                        pts[q] = new Vector3(x, y + t * 0.1f, z * (0.142f - 1.1f * x * x));
                    }
                    var welt = BeastKit.Lit(welts, "Welt", BeastKit.Sweep("flagWelt" + g + k, pts, BeastKit.Fill(5, 0.006f), BeastKit.Fill(5, 0.004f), 4), WeltRed * 1.1f, Vector3.zero);
                    glow.Add(welt);
                }
            }
            rig.GlowRenderers = glow.ToArray();
            rig.Rest = new HumanoidRig.Stance
            {
                Torso = new Vector3(14f, 0f, 0f),
                Head = new Vector3(-8f, 0f, 0f),
                ArmR = new Vector3(-10f, 0f, 4f),
                ArmL = new Vector3(-10f, 0f, -4f),
            };
            rig.StrideLength = 1.15f;
        }
    }
}
