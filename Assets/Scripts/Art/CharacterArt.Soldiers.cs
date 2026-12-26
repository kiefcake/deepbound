using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static readonly Color Rust = new Color(0.6f, 0.47f, 0.37f), OldSteel = new Color(0.55f, 0.5f, 0.46f), DarkIron = new Color(0.3f, 0.29f, 0.3f),
            GripLeather = new Color(0.3f, 0.2f, 0.13f), WornWood = new Color(0.42f, 0.31f, 0.21f), Hemp = new Color(0.58f, 0.5f, 0.36f);

        private static Mesh WrappedGrip(string key, float y0, float y1, float r, int turns)
        {
            int n = turns * 2 + 1;
            var pts = new Vector3[n];
            var rad = new float[n];
            for (int i = 0; i < n; i++)
            {
                pts[i] = new Vector3(0f, Mathf.Lerp(y0, y1, i / (n - 1f)), 0f);
                rad[i] = r * (i % 2 == 0 ? 0.9f : 1.08f);
            }
            return BeastKit.Sweep("grip" + key, pts, rad, rad, 7);
        }

        private static Mesh Haft(string key, float y0, float y1, float r0, float r1, float bow)
        {
            var pts = new Vector3[7];
            var rad = new float[7];
            for (int i = 0; i < 7; i++)
            {
                float t = i / 6f;
                pts[i] = new Vector3(Mathf.Sin(t * Mathf.PI) * bow, Mathf.Lerp(y0, y1, t), 0f);
                rad[i] = Mathf.Lerp(r0, r1, t) * (i == 0 ? 1.12f : 1f);
            }
            return BeastKit.Sweep("haft" + key, pts, rad, rad, 7);
        }

        private static void Bands(Transform p, string name, float[] ys, float r, float thick, string mat, Color tint)
        {
            var m = ItemKit.Torus(r, thick, 14, 5);
            foreach (float y in ys) Tinted(p, name, m, mat, tint, new Vector3(0f, y, 0f));
        }

        private static void BuildSkeletonSword(Transform grip, Color steel)
        {
            Tinted(grip, "Pommel", BeastKit.Egg(new Vector3(0.02f, 0.017f, 0.02f), 8, 5), Mat.Steel, OldSteel, new Vector3(0f, -0.125f, 0f));
            Tinted(grip, "Handle", WrappedGrip("sword", -0.11f, 0.02f, 0.0145f, 5), Mat.Leather, GripLeather, Vector3.zero);
            var guard = new Vector3[7];
            for (int i = 0; i < 7; i++)
            {
                float x = Mathf.Lerp(-0.088f, 0.088f, i / 6f);
                guard[i] = new Vector3(x, 0.03f + 0.014f * (x / 0.088f) * (x / 0.088f), 0f);
            }
            Tinted(grip, "Guard", BeastKit.Sweep("swordGuard", guard, new[] { 0.007f, 0.0075f, 0.009f, 0.011f, 0.009f, 0.0075f, 0.007f }, new[] { 0.007f, 0.0075f, 0.009f, 0.011f, 0.009f, 0.0075f, 0.007f }, 6), Mat.Steel, OldSteel, Vector3.zero);
            foreach (float s in BothSides) Tinted(grip, "Guard", BeastKit.Ball(0.0105f, 7, 5), Mat.Steel, OldSteel, new Vector3(s * 0.09f, 0.044f, 0f));
            Tinted(grip, "Blade", BeastKit.Blade("skelSword", new[] { 0.035f, 0.075f, 0.52f, 0.63f, 0.7f }, new[] { 0.025f, 0.027f, 0.021f, 0.011f, 0.0006f }, new[] { 0.0062f, 0.0056f, 0.0046f, 0.003f, 0.0005f }), Mat.Steel, steel, Vector3.zero);
            foreach (float z in new[] { 0.0049f, -0.0049f })
                Tinted(grip, "BladeFuller", BeastKit.Block(new Vector3(0.0075f, 0.4f, 0.0012f), 0.0004f), Mat.Dark, new Color(0.16f, 0.13f, 0.12f), new Vector3(0f, 0.29f, z));
            Tinted(grip, "BladeNick", BeastKit.Egg(new Vector3(0.006f, 0.01f, 0.008f), 5, 3), Mat.Dark, new Color(0.12f, 0.1f, 0.09f), new Vector3(0.022f, 0.38f, 0f));
        }

        private static void BuildSkeletonAxe(Transform grip, Color steel)
        {
            Tinted(grip, "Haft", Haft("axe", -0.26f, 0.64f, 0.0175f, 0.0145f, 0.008f), Mat.Wood, WornWood, Vector3.zero);
            Bands(grip, "HaftWrap", new[] { -0.2f, -0.14f, -0.08f }, 0.018f, 0.0045f, Mat.Leather, GripLeather);
            var outline = new[]
            {
                new Vector2(-0.02f, 0.605f), new Vector2(0.035f, 0.608f), new Vector2(0.09f, 0.635f), new Vector2(0.148f, 0.668f), new Vector2(0.166f, 0.615f),
                new Vector2(0.172f, 0.55f), new Vector2(0.162f, 0.48f), new Vector2(0.132f, 0.43f), new Vector2(0.1f, 0.455f), new Vector2(0.062f, 0.5f), new Vector2(0.034f, 0.532f), new Vector2(-0.02f, 0.538f),
            };
            Tinted(grip, "AxeHead", BeastKit.Extrude("skelAxe", outline, 0.014f, 0.004f), Mat.Steel, steel, Vector3.zero);
            var edge = BeastKit.Curve(8, new Vector3(0.149f, 0.668f, 0f), new Vector3(0.19f, 0.56f, 0f), new Vector3(0.133f, 0.43f, 0f));
            Tinted(grip, "AxeEdge", BeastKit.Sweep("skelAxeEdge", edge, BeastKit.Fill(8, 0.0028f), BeastKit.Fill(8, 0.0028f), 4), Mat.Steel, OldSteel * 1.35f, Vector3.zero);
            Tinted(grip, "AxeBack", BeastKit.Block(new Vector3(0.046f, 0.06f, 0.034f), 0.006f), Mat.Steel, steel * 0.9f, new Vector3(-0.034f, 0.572f, 0f));
            Tinted(grip, "AxeCollar", ItemKit.Tube(0.024f, 0.022f, 0.075f, 8), Mat.Steel, steel * 0.85f, new Vector3(0f, 0.535f, 0f));
            BeastKit.Studs(grip, "AxeRivet", new[] { new Vector3(0.05f, 0.57f, 0.0075f), new Vector3(0.05f, 0.57f, -0.0075f) }, 0.006f, Mat.Steel, OldSteel);
        }

        private static void BuildSkeletonMace(Transform grip)
        {
            Tinted(grip, "Haft", Haft("mace", -0.12f, 0.48f, 0.018f, 0.016f, 0f), Mat.Wood, WornWood, Vector3.zero);
            Tinted(grip, "HaftWrap", WrappedGrip("mace", -0.11f, 0.04f, 0.019f, 5), Mat.Leather, GripLeather, Vector3.zero);
            Tinted(grip, "MaceHead", BeastKit.Egg(new Vector3(0.036f, 0.052f, 0.036f), 10, 7), Mat.Steel, OldSteel, new Vector3(0f, 0.53f, 0f));
            var flange = BeastKit.Extrude("maceFlange", new[] { new Vector2(0f, -0.052f), new Vector2(0.03f, -0.04f), new Vector2(0.062f, -0.004f), new Vector2(0.05f, 0.04f), new Vector2(0.018f, 0.066f), new Vector2(0f, 0.062f) }, 0.009f, 0.0022f);
            for (int f = 0; f < 6; f++) Tinted(grip, "Flange", flange, Mat.Steel, OldSteel * 0.95f, new Vector3(0f, 0.53f, 0f), new Vector3(0f, f * 60f, 0f));
            Bands(grip, "MaceCollar", new[] { 0.465f, 0.593f }, 0.026f, 0.0065f, Mat.Steel, DarkIron);
            Tinted(grip, "MaceSpike", ItemKit.Thorn(0.014f, 0.05f), Mat.Steel, OldSteel, new Vector3(0f, 0.6f, 0f));
        }

        private static void BuildSkeletonSpear(Transform grip, float low, float high, Color steel)
        {
            Tinted(grip, "Shaft", Haft("spear" + low + high, low, high, 0.0165f, 0.0145f, 0.006f), Mat.Wood, WornWood, Vector3.zero);
            Tinted(grip, "Shaft", ItemKit.Thorn(0.016f, 0.07f), Mat.Steel, DarkIron, new Vector3(0f, low, 0f), new Vector3(180f, 0f, 0f));
            Bands(grip, "Binding", new[] { high - 0.08f, high - 0.06f, high - 0.04f }, 0.0165f, 0.0042f, Mat.Cloth, Hemp);
            Tinted(grip, "Spearhead", ItemKit.Tube(0.019f, 0.013f, 0.085f, 8), Mat.Steel, steel * 0.85f, new Vector3(0f, high - 0.02f, 0f));
            Tinted(grip, "Spearhead", BeastKit.Blade("leafSpear", new[] { 0f, 0.035f, 0.1f, 0.19f, 0.25f }, new[] { 0.01f, 0.03f, 0.027f, 0.011f, 0.0006f }, new[] { 0.006f, 0.0058f, 0.0048f, 0.003f, 0.0005f }, 0.3f),
                Mat.Steel, steel, new Vector3(0f, high + 0.06f, 0f));
        }

        private static GameObject HelmShell(Transform head, string name, Mesh shell, Vector3 at, Color tint) => Tinted(head, name, shell, Mat.Steel, tint, at);

        private static void BrokenHelm(Transform head, Color tint)
        {
            var radii = new Vector3(0.116f, 0.124f, 0.14f);
            var at = new Vector3(0f, 0.163f, -0.012f);
            var helm = HelmShell(head, "BrokenHelm", BeastKit.Shell("brokenHelm", radii, 0f, 88f, -150f, 150f, 0.006f, 20, 6), at, tint).transform;
            var rim = BeastKit.Latitude(radii, 0f, -150f, 150f, 17, 0.002f);
            Tinted(helm, "HelmRim", BeastKit.Sweep("brokenRim", rim, BeastKit.Fill(17, 0.006f), BeastKit.Fill(17, 0.0045f), 5, Vector3.up), Mat.Steel, tint * 0.85f, Vector3.zero);
            BeastKit.Studs(helm, "HelmRivet", BeastKit.Every(BeastKit.Latitude(radii, 6f, -140f, 140f, 13, 0.004f), 2), 0.0048f, Mat.Steel, OldSteel);
            var ridge = BeastKit.Meridian(radii, 0f, 4f, 88f, 8, 0.003f);
            Tinted(helm, "HelmRidge", BeastKit.Sweep("brokenRidge", ridge, BeastKit.Fill(8, 0.007f), BeastKit.Fill(8, 0.005f), 5, Vector3.right), Mat.Steel, tint * 1.08f, Vector3.zero);
            Tinted(helm, "HelmNasal", BeastKit.Extrude("helmNasal", new[] { new Vector2(-0.011f, 0.01f), new Vector2(0.011f, 0.01f), new Vector2(0.008f, -0.055f), new Vector2(0f, -0.064f), new Vector2(-0.008f, -0.055f) }, 0.006f, 0.0016f),
                Mat.Steel, tint, new Vector3(0f, 0f, 0.137f), new Vector3(-6f, 0f, 0f));
            Tinted(helm, "HelmDent", BeastKit.Egg(new Vector3(0.02f, 0.012f, 0.004f), 6, 4), Mat.Dark, new Color(0.15f, 0.12f, 0.1f), BeastKit.ShellPoint(radii + Vector3.one * 0.001f, 42f, 55f), new Vector3(-30f, 55f, 0f));
        }

        private static void KettleHelm(Transform head, Color tint, float tilt)
        {
            var radii = new Vector3(0.12f, 0.124f, 0.138f);
            var helm = HelmShell(head, "KettleHelm", BeastKit.Shell("kettleCrown", radii, 0f, 90f, 0f, 360f, 0.006f, 20, 6), new Vector3(0f, 0.165f, -0.01f), tint).transform;
            helm.localRotation = Quaternion.Euler(0f, 0f, tilt);
            Tinted(helm, "KettleBrim", BeastKit.Patch("kettleBrim", 24, 2, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, r = Mathf.Lerp(0.118f, 0.215f, v);
                return new Vector3(Mathf.Sin(a) * r, -0.004f - 0.04f * v * v, Mathf.Cos(a) * r * Mathf.Lerp(1.1f, 1.02f, v));
            }, 0.005f, new Vector3(0f, 0.3f, 0f), true), Mat.Steel, tint * 0.92f, Vector3.zero);
            Tinted(helm, "KettleRoll", BeastKit.Sweep("kettleRoll", BeastKit.Ellipse(new Vector3(0f, -0.044f, 0f), new Vector3(0.217f, 0f, 0f), new Vector3(0f, 0f, 0.222f), 24), BeastKit.Fill(24, 0.006f), BeastKit.Fill(24, 0.006f), 5, Vector3.up, false, true),
                Mat.Steel, tint * 0.8f, Vector3.zero);
            Tinted(helm, "KettleBand", BeastKit.Sweep("kettleBand", BeastKit.Latitude(radii, 7f, 0f, 345f, 24, 0.002f), BeastKit.Fill(24, 0.0035f), BeastKit.Fill(24, 0.009f), 5, Vector3.up, false, true), Mat.Steel, tint * 0.75f, Vector3.zero);
            BeastKit.Studs(helm, "KettleRivet", BeastKit.Latitude(radii, 7f, 0f, 330f, 12, 0.006f), 0.0048f, Mat.Steel, OldSteel);
            var comb = new List<Vector3>(BeastKit.Meridian(radii, 0f, 8f, 90f, 6, 0.002f));
            comb.AddRange(BeastKit.Meridian(radii, 180f, 84f, 8f, 6, 0.002f));
            Tinted(helm, "KettleComb", BeastKit.Sweep("kettleComb", comb, BeastKit.Fill(12, 0.0045f), BeastKit.Fill(12, 0.011f), 5, Vector3.right), Mat.Steel, tint * 1.05f, Vector3.zero);
        }

        private static void BuildPauldron(Transform arm, float side, Color tint, float size, string name = "Pauldron", string mat = Mat.Steel)
        {
            var p = MeshKit.Pivot(arm, name, new Vector3(0.018f * side, 0.024f, 0f), new Vector3(0f, 0f, -16f * side));
            p.localScale = Vector3.one * size;
            float lon0 = 90f * side - 110f, lon1 = 90f * side + 110f;
            var radii = new Vector3(0.1f, 0.085f, 0.105f);
            Tinted(p, name == "Pauldron" ? "PauldronPlate" : name, BeastKit.Shell("pauldron" + side, radii, 12f, 90f, lon0, lon1, 0.006f, 14, 5), mat, tint, Vector3.zero);
            Tinted(p, "PauldronRoll", BeastKit.Sweep("pauldronRoll" + side, BeastKit.Latitude(radii, 12f, lon0, lon1, 11, 0.001f), BeastKit.Fill(11, 0.0065f), BeastKit.Fill(11, 0.0065f), 5, Vector3.up), mat, tint * 0.85f, Vector3.zero);
            for (int l = 0; l < 2; l++)
            {
                var lr = new Vector3(0.106f + l * 0.006f, 0.075f, 0.11f + l * 0.004f);
                var at = new Vector3(0f, -0.028f - l * 0.03f, 0f);
                Tinted(p, "PauldronLame", BeastKit.Shell("pauldronLame" + l + side, lr, -8f, 16f, lon0 + 20f, lon1 - 20f, 0.005f, 12, 2), mat, tint * (0.95f - l * 0.06f), at);
                BeastKit.Studs(p, "PauldronRivet", new[] { at + BeastKit.ShellPoint(lr + Vector3.one * 0.003f, 4f, lon0 + 26f), at + BeastKit.ShellPoint(lr + Vector3.one * 0.003f, 4f, lon1 - 26f) }, 0.0052f, Mat.Steel, OldSteel);
            }
            BeastKit.Studs(p, "PauldronRivet", BeastKit.Every(BeastKit.Latitude(radii, 30f, lon0 + 15f, lon1 - 15f, 7, 0.004f), 2), 0.0055f, Mat.Steel, OldSteel);
        }

        private static GameObject Tabard(Transform torso, string name, float front, float top, float bottom, float half, Color tint, int seed)
        {
            return Tinted(torso, name, BeastKit.Patch("tabard" + name + seed + BeastKit.K(top, bottom, half), 6, 10, (u, v) =>
            {
                float x = Mathf.Lerp(-half, half, u) * (1f + 0.18f * v);
                float y = Mathf.Lerp(top, bottom, v) - 0.07f * BeastKit.Tatter(u, 6, seed) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.75f, 1f, v));
                float z = front * (Mathf.Lerp(0.155f, 0.178f, Mathf.Clamp01(v * 3f)) + 0.008f * Mathf.Sin(u * Mathf.PI * 4f + seed) * v - 0.06f * (x / half) * (x / half) * (1f - v) * 0.4f);
                return new Vector3(x, y, z);
            }, 0.006f, Vector3.zero), Mat.Cloth, tint, Vector3.zero);
        }

        private static void DressWarrior(HumanoidRig rig, Transform grip, System.Random vr)
        {
            int weapon = vr.Next(4);
            switch (weapon)
            {
                case 0: BuildSkeletonSword(grip, Rust); break;
                case 1: BuildSkeletonAxe(grip, Rust); break;
                case 2: BuildSkeletonMace(grip); break;
                default: BuildSkeletonSpear(grip, -0.55f, 0.95f, Rust); break;
            }

            int helmet = vr.Next(3);
            if (helmet == 0) BrokenHelm(rig.Head, Rust * 0.95f);
            else if (helmet == 1) KettleHelm(rig.Head, OldSteel, (float)vr.NextDouble() * 10f - 5f);

            if (vr.NextDouble() < 0.4)
            {
                var arm = vr.NextDouble() < 0.5 ? rig.ArmL : rig.ArmR;
                BuildPauldron(arm, arm == rig.ArmL ? -1f : 1f, Rust, 0.95f);
            }

            if (vr.NextDouble() < 0.45)
            {
                var cols = new[] { new Color(0.32f, 0.1f, 0.08f), new Color(0.24f, 0.2f, 0.12f), new Color(0.14f, 0.18f, 0.14f), new Color(0.16f, 0.14f, 0.22f) };
                var col = cols[vr.Next(cols.Length)];
                int seed = vr.Next(97);
                var front = Tabard(rig.Torso, "Tabard", 1f, 0.5f, -0.16f, 0.12f, col, seed);
                Tinted(front.transform, "TabardMark", BeastKit.Extrude("tabardMark", new[] { new Vector2(-0.045f, 0.03f), new Vector2(0.045f, 0.03f), new Vector2(0.045f, -0.01f), new Vector2(0f, -0.06f), new Vector2(-0.045f, -0.01f) }, 0.003f, 0.0008f),
                    Mat.Cloth, Color.Lerp(col, new Color(0.85f, 0.78f, 0.6f), 0.55f), new Vector3(0f, 0.32f, 0.182f), new Vector3(-4f, 0f, 0f));
                Tabard(rig.Torso, "TabardBack", -1f, 0.5f, -0.06f, 0.11f, col * 0.85f, seed + 3);
                Tinted(front.transform, "TabardBelt", BeastKit.Sweep("tabardBelt", BeastKit.Ellipse(new Vector3(0f, 0.08f, 0.02f), new Vector3(0.165f, 0f, 0f), new Vector3(0f, 0f, 0.15f), 16), BeastKit.Fill(16, 0.0045f), BeastKit.Fill(16, 0.014f), 5, Vector3.up, false, true),
                    Mat.Leather, GripLeather, Vector3.zero);
                Tinted(front.transform, "TabardBuckle", ItemKit.Torus(0.017f, 0.0035f, 12, 4), Mat.Steel, OldSteel, new Vector3(0f, 0.08f, 0.172f), new Vector3(90f, 0f, 0f));
            }

            if (weapon != 3 && vr.NextDouble() < 0.3) RoundShield(rig.ArmL);
        }

        private static void RoundShield(Transform arm)
        {
            var mount = MeshKit.Pivot(arm, "RoundShield", new Vector3(-0.07f, -0.42f, 0.08f), new Vector3(0f, -90f, 0f));
            Tinted(mount, "Board", ItemKit.Tube(0.25f, 0.25f, 0.034f, 12), Mat.Wood, WornWood, new Vector3(0f, 0f, -0.017f), new Vector3(90f, 0f, 0f));
            for (int i = -2; i <= 2; i++)
            {
                float x = i * 0.085f, h = Mathf.Sqrt(Mathf.Max(0.0001f, 0.25f * 0.25f - x * x)) * 2f - 0.01f;
                Tinted(mount, "BoardSeam", BeastKit.Block(new Vector3(0.004f, h, 0.002f), 0.0006f), Mat.Dark, new Color(0.12f, 0.08f, 0.06f), new Vector3(x + 0.042f, 0f, 0.018f));
            }
            Tinted(mount, "Rim", ItemKit.Torus(0.252f, 0.013f, 28, 6), Mat.Steel, Rust, new Vector3(0f, 0f, 0.004f), new Vector3(90f, 0f, 0f));
            BeastKit.Studs(mount, "RimNail", BeastKit.Ellipse(new Vector3(0f, 0f, 0.019f), new Vector3(0.232f, 0f, 0f), new Vector3(0f, 0.232f, 0f), 14), 0.0055f, Mat.Steel, OldSteel);
            Tinted(mount, "Boss", BeastKit.Shell("shieldBoss", new Vector3(0.068f, 0.05f, 0.068f), 0f, 90f, 0f, 360f, 0.005f, 14, 4), Mat.Steel, OldSteel, new Vector3(0f, 0f, 0.017f), new Vector3(90f, 0f, 0f));
            Tinted(mount, "BossFlange", ItemKit.Torus(0.074f, 0.008f, 18, 5), Mat.Steel, Rust * 0.9f, new Vector3(0f, 0f, 0.019f), new Vector3(90f, 0f, 0f));
            BeastKit.Studs(mount, "BossRivet", BeastKit.Ellipse(new Vector3(0f, 0f, 0.025f), new Vector3(0.076f, 0f, 0f), new Vector3(0f, 0.076f, 0f), 6), 0.0058f, Mat.Steel, OldSteel);
            Tinted(mount, "ShieldStrap", BeastKit.Block(new Vector3(0.05f, 0.3f, 0.012f), 0.003f), Mat.Leather, GripLeather, new Vector3(0f, 0f, -0.04f));
        }

        private static void DressShieldbearer(HumanoidRig rig, Transform grip, Renderer eyeL, Renderer eyeR)
        {
            rig.GlowRenderers = new[] { eyeL, eyeR };
            var shield = MeshKit.Pivot(rig.ArmL, "TowerShield", new Vector3(-0.06f, -0.45f, 0.16f));
            const float R = 0.62f, W = 0.56f, H = 1.06f;
            Vector3 Face(float u, float v, float lift)
            {
                float th = (u - 0.5f) * W / R;
                float topArch = 0.05f * Mathf.Cos((u - 0.5f) * Mathf.PI);
                float y = Mathf.Lerp(-H * 0.5f, H * 0.5f + topArch, v);
                return new Vector3(Mathf.Sin(th) * (R + lift), y, (Mathf.Cos(th) - 1f) * (R + lift) + lift);
            }
            Tinted(shield, "Face", BeastKit.Patch("towerFace", 12, 10, (u, v) => Face(u, v, 0f), 0.03f, new Vector3(0f, 0f, -1f)), Mat.Wood, WornWood, Vector3.zero);
            for (int k = 1; k < 6; k++)
            {
                float u = k / 6f;
                var seam = new[] { Face(u, 0.01f, 0.002f), Face(u, 0.5f, 0.002f), Face(u, 0.99f, 0.002f) };
                Tinted(shield, "FaceSeam", BeastKit.Sweep("towerSeam" + k, seam, BeastKit.Fill(3, 0.0022f), BeastKit.Fill(3, 0.0012f), 4, Vector3.forward), Mat.Dark, new Color(0.11f, 0.08f, 0.06f), Vector3.zero);
            }
            var rim = new List<Vector3>();
            for (int i = 0; i < 8; i++) rim.Add(Face(i / 8f, 0f, 0.006f));
            for (int i = 0; i < 8; i++) rim.Add(Face(1f, i / 8f, 0.006f));
            for (int i = 0; i < 8; i++) rim.Add(Face(1f - i / 8f, 1f, 0.006f));
            for (int i = 0; i < 8; i++) rim.Add(Face(0f, 1f - i / 8f, 0.006f));
            Tinted(shield, "RimTop", BeastKit.Sweep("towerRim", rim, BeastKit.Fill(32, 0.013f), BeastKit.Fill(32, 0.016f), 5, null, false, true), Mat.Steel, DarkIron, Vector3.zero);
            foreach (float v in new[] { 0.2f, 0.5f, 0.8f })
            {
                var band = new Vector3[9];
                for (int i = 0; i < 9; i++) band[i] = Face(0.02f + 0.96f * i / 8f, v, 0.004f);
                Tinted(shield, "RimSide", BeastKit.Sweep("towerBand" + v, band, BeastKit.Fill(9, 0.016f), BeastKit.Fill(9, 0.0035f), 4, Vector3.forward), Mat.Steel, DarkIron * 1.1f, Vector3.zero);
                BeastKit.Studs(shield, "RimBottom", BeastKit.Every(band, 2), 0.0062f, Mat.Steel, OldSteel);
            }
            Tinted(shield, "Boss", BeastKit.Shell("towerBoss", new Vector3(0.085f, 0.045f, 0.085f), 0f, 90f, 0f, 360f, 0.006f, 14, 4), Mat.Steel, OldSteel, Face(0.5f, 0.5f, 0.004f), new Vector3(90f, 0f, 0f));
            Tinted(shield, "Boss", ItemKit.Thorn(0.02f, 0.07f), Mat.Steel, OldSteel * 1.1f, Face(0.5f, 0.5f, 0.045f), new Vector3(90f, 0f, 0f));
            foreach (float s in BothSides)
            {
                var a = Face(0.5f - s * 0.28f, 0.62f, 0.012f);
                var b = Face(0.5f + s * 0.28f, 0.9f, 0.012f);
                var shaft = BeastKit.Sweep("sigilBone" + s, new[] { a, Vector3.Lerp(a, b, 0.5f) + Vector3.forward * 0.006f, b }, new[] { 0.011f, 0.008f, 0.011f }, new[] { 0.011f, 0.008f, 0.011f }, 6);
                Tinted(shield, "SigilV", shaft, Mat.Bone, BoneShade, Vector3.zero);
                foreach (var end in new[] { a, b })
                    foreach (float k in BothSides)
                        Tinted(shield, "SigilH", BeastKit.Ball(0.0105f, 6, 4), Mat.Bone, BoneShade, end + new Vector3(k * 0.011f, 0.008f * s * k, 0f));
            }
            Tinted(shield, "ShieldStrap", BeastKit.Block(new Vector3(0.06f, 0.4f, 0.014f), 0.003f), Mat.Leather, GripLeather, new Vector3(0f, 0.02f, -0.04f));

            rig.SetGuardShield(shield, new Vector3(-0.08f, 0.12f, 0.58f), new Vector3(-3f, 8f, 0f));
            BuildSkeletonSpear(grip, -0.5f, 1.0f, OldSteel);
            ShieldbearerHelm(rig.Head);
            Gambeson(rig, new Color(0.44f, 0.37f, 0.26f));
            MailSkirt(rig.Hips, DarkIron * 1.25f);
            BuildPauldron(rig.ArmL, -1f, OldSteel, 1.3f);
            foreach (var arm in new[] { rig.ArmL, rig.ArmR })
                Strip(arm, "Joint", "Scapula", "ScapulaSpine");
            rig.Rest = new HumanoidRig.Stance
            {
                Torso = new Vector3(6f, -6f, 0f),
                Head = new Vector3(-4f, 6f, 0f),
                ArmL = new Vector3(-18f, 8f, -4f),
                ArmR = new Vector3(-8f, 0f, 7f),
                LegL = new Vector3(-7f, 0f, -6f),
                LegR = new Vector3(7f, 0f, 6f),
            };
            rig.OffhandItem = null;
            rig.StrideLength = 1.1f;
        }

        private static readonly float[] GambesonY = { 0f, 0.12f, 0.25f, 0.38f, 0.48f, 0.56f, 0.625f };
        private static readonly float[] GambesonX = { 0.15f, 0.156f, 0.176f, 0.19f, 0.182f, 0.152f, 0.085f };
        private static readonly float[] GambesonZ = { 0.116f, 0.119f, 0.129f, 0.136f, 0.13f, 0.113f, 0.076f };

        private static Vector3 OnGambeson(float u, float v, float lift)
        {
            float f = Mathf.Clamp01(v) * (GambesonY.Length - 1);
            int i = Mathf.Min(Mathf.FloorToInt(f), GambesonY.Length - 2);
            float k = Mathf.SmoothStep(0f, 1f, f - i);
            float a = u * Mathf.PI * 2f;
            float channel = 1f + 0.035f * Mathf.Sqrt(Mathf.Abs(Mathf.Sin(a * 9f)));
            float row = 1f - 0.022f * Mathf.Exp(-Mathf.Pow(Mathf.Repeat(v * 7f, 1f) - 0.5f, 2f) / 0.004f);
            float rx = Mathf.Lerp(GambesonX[i], GambesonX[i + 1], k) * channel * row + lift;
            float rz = Mathf.Lerp(GambesonZ[i], GambesonZ[i + 1], k) * channel * row + lift;
            return new Vector3(Mathf.Sin(a) * rx, Mathf.Lerp(GambesonY[i], GambesonY[i + 1], k), 0.012f + Mathf.Cos(a) * rz);
        }

        private static void Gambeson(HumanoidRig rig, Color cloth)
        {
            var t = rig.Torso;
            Tinted(t, "Gambeson", BeastKit.Patch("gambeson", 36, 14, (u, v) => OnGambeson(u, v, 0f), 0.01f, new Vector3(0f, 0.3f, 0.012f), true), Mat.Cloth, cloth, Vector3.zero);
            var lace = new Vector3[9];
            for (int i = 0; i < lace.Length; i++) lace[i] = OnGambeson(0f, Mathf.Lerp(0.08f, 0.9f, i / 8f), 0.006f);
            Tinted(t, "GambesonLace", BeastKit.Sweep("gambesonLace", lace, BeastKit.Fill(9, 0.007f), BeastKit.Fill(9, 0.004f), 4, Vector3.forward), Mat.Leather, GripLeather, Vector3.zero);
            for (int i = 1; i < 8; i++)
                foreach (float s in BothSides)
                    Tinted(t, "GambesonLace", BeastKit.Rod(OnGambeson(-0.012f * s, i / 8.6f, 0.004f), OnGambeson(0.012f * s, (i + 0.5f) / 8.6f, 0.004f), 0.0022f, 0.0022f, 3, false), Mat.Leather, Hemp, Vector3.zero);
            Tinted(t, "GambesonCollar", BeastKit.Sweep("gambesonCollar", BeastKit.Ellipse(new Vector3(0f, 0.625f, 0.012f), new Vector3(0.088f, 0f, 0f), new Vector3(0f, 0f, 0.079f), 16), BeastKit.Fill(16, 0.016f), BeastKit.Fill(16, 0.014f), 5, Vector3.up, false, true), Mat.Cloth, cloth * 0.85f, Vector3.zero);
            Tinted(t, "GambesonHem", BeastKit.Sweep("gambesonHem", BeastKit.Ellipse(new Vector3(0f, 0.004f, 0.012f), new Vector3(0.156f, 0f, 0f), new Vector3(0f, 0f, 0.122f), 20), BeastKit.Fill(20, 0.012f), BeastKit.Fill(20, 0.012f), 5, Vector3.up, false, true), Mat.Cloth, cloth * 0.85f, Vector3.zero);
            Tinted(t, "Belt", BeastKit.Sweep("gambesonBelt", BeastKit.Ellipse(new Vector3(0f, 0.06f, 0.012f), new Vector3(0.166f, 0f, 0f), new Vector3(0f, 0f, 0.131f), 20), BeastKit.Fill(20, 0.006f), BeastKit.Fill(20, 0.022f), 4, Vector3.up, false, true), Mat.Leather, GripLeather, Vector3.zero);
            Tinted(t, "Belt", ItemKit.Torus(0.02f, 0.005f, 12, 4), Mat.Steel, OldSteel, new Vector3(0.02f, 0.06f, 0.146f), new Vector3(90f, 0f, 0f), new Vector3(1.2f, 1f, 1f));
            foreach (var (arm, s) in new[] { (rig.ArmL, -1f), (rig.ArmR, 1f) })
            {
                var sleeve = new[] { new Vector3(s * 0.006f, 0.03f, 0f), new Vector3(s * 0.004f, -0.06f, -0.004f), new Vector3(0f, -0.15f, -0.004f), new Vector3(0f, -0.24f, 0f) };
                Tinted(arm, "Sleeve", BeastKit.Sweep("gambesonSleeve" + s, sleeve, new[] { 0.068f, 0.064f, 0.058f, 0.05f }, new[] { 0.064f, 0.06f, 0.054f, 0.047f }, 10), Mat.Cloth, cloth, Vector3.zero);
                foreach (float y in new[] { -0.07f, -0.15f })
                    Tinted(arm, "Sleeve", BeastKit.Sweep("gambesonSleeveRow" + BeastKit.K(y), BeastKit.Ellipse(new Vector3(0f, y, -0.004f), new Vector3(y < -0.1f ? 0.057f : 0.063f, 0f, 0f), new Vector3(0f, 0f, y < -0.1f ? 0.053f : 0.059f), 12), BeastKit.Fill(12, 0.004f), BeastKit.Fill(12, 0.004f), 4, Vector3.up, false, true), Mat.Cloth, cloth * 0.85f, Vector3.zero);
                Tinted(arm, "Sleeve", BeastKit.Sweep("gambesonCuff", BeastKit.Ellipse(new Vector3(0f, -0.24f, 0f), new Vector3(0.051f, 0f, 0f), new Vector3(0f, 0f, 0.048f), 12), BeastKit.Fill(12, 0.01f), BeastKit.Fill(12, 0.01f), 5, Vector3.up, false, true), Mat.Cloth, cloth * 0.85f, Vector3.zero);
            }
        }

        private static void MailSkirt(Transform hips, Color iron)
        {
            Tinted(hips, "Mail", BeastKit.Patch("mailSkirt", 32, 8, (u, v) =>
            {
                float a = u * Mathf.PI * 2f;
                float r = Mathf.Lerp(0.165f, 0.215f, v) + 0.004f * Mathf.Sin(a * 22f + v * 9f);
                float y = Mathf.Lerp(0.1f, -0.27f, v) - 0.035f * BeastKit.Tatter(u, 32, 5) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 1f, v));
                return new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r * 0.82f);
            }, 0.008f, new Vector3(0f, -0.1f, 0f), true), Mat.Steel, iron, Vector3.zero);
            for (int k = 0; k < 3; k++)
            {
                float v = 0.25f + k * 0.25f, r = Mathf.Lerp(0.165f, 0.215f, v) + 0.003f;
                Tinted(hips, "MailRow", BeastKit.Sweep("mailRow" + k, BeastKit.Ellipse(new Vector3(0f, Mathf.Lerp(0.1f, -0.27f, v), 0f), new Vector3(r, 0f, 0f), new Vector3(0f, 0f, r * 0.82f), 24), BeastKit.Fill(24, 0.003f), BeastKit.Fill(24, 0.005f), 4, Vector3.up, false, true), Mat.Steel, iron * 0.7f, Vector3.zero);
            }
        }

        private static void ShieldbearerHelm(Transform head)
        {
            var radii = new Vector3(0.13f, 0.142f, 0.142f);
            var helm = HelmShell(head, "Helm", BeastKit.Shell("barbute", radii, -48f, 90f, 24f, 336f, 0.007f, 22, 8), new Vector3(0f, 0.145f, -0.01f), OldSteel).transform;
            var brow = BeastKit.Latitude(radii, 4f, -40f, 40f, 7, 0.003f);
            Tinted(helm, "HelmBrow", BeastKit.Sweep("barbuteBrow", brow, BeastKit.Fill(7, 0.012f), BeastKit.Fill(7, 0.006f), 5, Vector3.up), Mat.Steel, OldSteel * 0.95f, Vector3.zero);
            var edgeL = BeastKit.Meridian(radii, 24f, -48f, 60f, 8, 0.002f);
            var edgeR = BeastKit.Meridian(radii, 336f, -48f, 60f, 8, 0.002f);
            Tinted(helm, "HelmEdge", BeastKit.Sweep("barbuteEdgeL", edgeL, BeastKit.Fill(8, 0.005f), BeastKit.Fill(8, 0.005f), 4), Mat.Steel, OldSteel * 0.85f, Vector3.zero);
            Tinted(helm, "HelmEdge", BeastKit.Sweep("barbuteEdgeR", edgeR, BeastKit.Fill(8, 0.005f), BeastKit.Fill(8, 0.005f), 4), Mat.Steel, OldSteel * 0.85f, Vector3.zero);
            Tinted(helm, "HelmRim", BeastKit.Sweep("barbuteRim", BeastKit.Latitude(radii, -48f, 24f, 336f, 18, 0.002f), BeastKit.Fill(18, 0.006f), BeastKit.Fill(18, 0.006f), 5), Mat.Steel, OldSteel * 0.8f, Vector3.zero);
            var comb = new List<Vector3>(BeastKit.Meridian(radii, 0f, 30f, 90f, 5, 0.003f));
            comb.AddRange(BeastKit.Meridian(radii, 180f, 85f, -20f, 7, 0.003f));
            Tinted(helm, "HelmComb", BeastKit.Sweep("barbuteComb", comb, BeastKit.Fill(12, 0.0045f), BeastKit.Fill(12, 0.01f), 5, Vector3.right), Mat.Steel, OldSteel * 1.06f, Vector3.zero);
            BeastKit.Studs(helm, "HelmRivet", BeastKit.Every(BeastKit.Latitude(radii, -30f, 40f, 320f, 13, 0.006f), 2), 0.005f, Mat.Steel, Rust);
            var ridge = new List<Vector3>(BeastKit.Meridian(radii, 0f, 46f, 90f, 4, 0.012f));
            ridge.AddRange(BeastKit.Meridian(radii, 180f, 86f, 10f, 8, 0.012f));
            int n = ridge.Count;
            Tinted(helm, "HelmCrest", BeastKit.Patch("barbuteCrest", n - 1, 4, (u, v) =>
            {
                float f = u * (n - 1);
                int i = Mathf.Min(Mathf.FloorToInt(f), n - 2);
                var at = Vector3.Lerp(ridge[i], ridge[i + 1], f - i);
                float tall = 0.075f * Mathf.Sin(Mathf.Lerp(0.25f, 1f, u) * Mathf.PI * 0.85f) * (1f - 0.18f * BeastKit.Tatter(u, 12, 3) * v);
                return at + at.normalized * tall * v + Vector3.back * 0.03f * v * v * u;
            }, 0.012f, Vector3.zero), Mat.Cloth, new Color(0.46f, 0.1f, 0.08f), Vector3.zero);
            Tinted(helm, "HelmCrest", BeastKit.Sweep("barbuteCrestSocket", ridge.ToArray(), BeastKit.Fill(n, 0.009f), BeastKit.Fill(n, 0.007f), 5, Vector3.right), Mat.Steel, OldSteel * 0.9f, Vector3.zero);
        }

        private static void DressArcher(HumanoidRig rig, Renderer eyeL, Renderer eyeR)
        {
            rig.GlowRenderers = new[] { eyeL, eyeR };
            var bowGrip = MeshKit.Pivot(rig.ArmL, "BowGrip", new Vector3(-0.03f, -0.6f, 0.05f), new Vector3(14f, 0f, 8f));
            const int n = 17;
            var limb = new Vector3[n];
            var wide = new float[n];
            var thin = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = Mathf.Lerp(-1f, 1f, i / (n - 1f)), at = Mathf.Abs(t);
                float tip = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.74f, 1f, at));
                limb[i] = new Vector3(0f, 0.47f * t, -0.13f * t * t + 0.06f * tip);
                wide[i] = Mathf.Lerp(0.027f, 0.011f, Mathf.Pow(at, 1.2f));
                thin[i] = Mathf.Lerp(0.014f, 0.0065f, at);
            }
            var yew = new Color(0.68f, 0.5f, 0.3f);
            Tinted(bowGrip, "Limb0", BeastKit.Sweep("bowLimbsLong", limb, thin, wide, 6, Vector3.right), Mat.Wood, yew, Vector3.zero);
            Tinted(bowGrip, "Limb0", BeastKit.Sweep("bowBelly", System.Array.ConvertAll(limb, q => q + new Vector3(0f, 0f, 0.006f)), System.Array.ConvertAll(thin, r => r * 0.45f), System.Array.ConvertAll(wide, r => r * 0.8f), 5, Vector3.right), Mat.Wood, yew * 1.18f, Vector3.zero);
            Tinted(bowGrip, "Grip", WrappedGrip("bowLong", -0.065f, 0.065f, 0.024f, 5), Mat.Leather, GripLeather, Vector3.zero);
            Tinted(bowGrip, "Grip", BeastKit.Egg(new Vector3(0.012f, 0.016f, 0.009f), 6, 4), Mat.Bone, BoneShade, new Vector3(0f, 0.074f, 0.018f));
            foreach (float s in BothSides)
            {
                var end = limb[s < 0 ? 0 : n - 1];
                Tinted(bowGrip, "Nock", BeastKit.Horn(0.045f, 0.011f, 20f, 0f, 0, 5, 3), Mat.Bone, BoneShade, end, new Vector3(s < 0 ? 180f : 0f, 0f, 0f));
                Tinted(bowGrip, "Nock", ItemKit.Torus(0.013f, 0.003f, 8, 4), Mat.Leather, Hemp, end - new Vector3(0f, s * 0.02f, 0f));
            }
            Tinted(bowGrip, "String", BeastKit.Rod(limb[0] + new Vector3(0f, 0.012f, -0.006f), limb[n - 1] + new Vector3(0f, -0.012f, -0.006f), 0.0026f, 0.0026f, 4, false), Mat.Leather, Hemp, Vector3.zero);
            rig.OffhandItem = bowGrip;
            rig.Rest = new HumanoidRig.Stance
            {
                Torso = new Vector3(4f, 8f, 0f),
                Head = new Vector3(-2f, -8f, 0f),
                ArmL = new Vector3(-24f, 0f, -21f),
                ArmR = new Vector3(-4f, 0f, 5f),
                LegR = new Vector3(-4f, 0f, 3f),
                LegL = new Vector3(4f, 0f, -3f),
            };

            var quiver = Tinted(rig.Torso, "Quiver", ItemKit.Tube(0.056f, 0.066f, 0.5f, 8), Mat.Leather, new Color(0.3f, 0.21f, 0.14f), new Vector3(0.1f, 0.36f, -0.2f), new Vector3(-15f, 0f, 20f)).transform;
            Bands(quiver, "QuiverBand", new[] { 0.06f, 0.44f }, 0.064f, 0.006f, Mat.Leather, GripLeather);
            Tinted(quiver, "QuiverLip", ItemKit.Torus(0.066f, 0.008f, 18, 5), Mat.Leather, GripLeather * 0.9f, new Vector3(0f, 0.5f, 0f));
            var strap = new[] { new Vector3(0.12f, 0.72f, -0.18f), new Vector3(0.18f, 0.6f, -0.02f), new Vector3(0.1f, 0.47f, 0.12f), new Vector3(-0.04f, 0.33f, 0.135f), new Vector3(-0.14f, 0.16f, 0.1f), new Vector3(-0.13f, 0.06f, -0.05f), new Vector3(0.05f, 0.03f, -0.15f) };
            for (int i = 0; i < strap.Length; i++) strap[i] = quiver.InverseTransformPoint(rig.Torso.TransformPoint(strap[i]));
            Tinted(quiver, "QuiverStrap", BeastKit.Sweep("quiverStrap", strap, BeastKit.Fill(strap.Length, 0.004f), BeastKit.Fill(strap.Length, 0.014f), 4, null), Mat.Leather, GripLeather, Vector3.zero);
            var vane = BeastKit.Extrude("fletchVane", new[] { new Vector2(0f, 0f), new Vector2(0.016f, 0.012f), new Vector2(0.014f, 0.07f), new Vector2(0f, 0.085f) }, 0.0015f, 0f);
            for (int i = 0; i < 6; i++)
            {
                var tip = quiver.TransformPoint(new Vector3((i % 3 - 1) * 0.026f, 0.42f + (i / 3) * 0.03f, (i % 2 - 0.5f) * 0.026f));
                tip = rig.Torso.InverseTransformPoint(tip);
                var e = new Vector3(-15f, 0f, 20f + (i - 2.5f) * 3f);
                Tinted(rig.Torso, "Shaft" + i, BeastKit.Rod(Vector3.zero, new Vector3(0f, 0.22f, 0f), 0.0042f, 0.0042f, 4, false), Mat.Wood, new Color(0.5f, 0.38f, 0.24f), tip, e);
                var fl = MeshKit.Pivot(rig.Torso, "Fletch" + i, tip, e);
                var fcol = i % 2 == 0 ? new Color(0.85f, 0.82f, 0.74f) : new Color(0.55f, 0.18f, 0.14f);
                for (int k = 0; k < 3; k++) Tinted(fl, "Vane", vane, Mat.Cloth, fcol, new Vector3(0f, 0.13f, 0f), new Vector3(0f, k * 120f, 0f));
                Tinted(fl, "Nock", BeastKit.Egg(new Vector3(0.006f, 0.008f, 0.006f), 5, 3), Mat.Bone, BoneShade, new Vector3(0f, 0.222f, 0f));
            }
            Tinted(rig.ArmL, "Bracer", ItemKit.Tube(0.034f, 0.03f, 0.15f, 8), Mat.Leather, new Color(0.32f, 0.22f, 0.14f), new Vector3(0f, -0.56f, 0f));
            Bands(rig.ArmL, "BracerLace", new[] { -0.53f, -0.49f, -0.45f }, 0.033f, 0.0028f, Mat.Leather, Hemp);

            var vr = new System.Random(SkeletonVariant);
            var hoodCols = new[] { new Color(0.22f, 0.2f, 0.16f), new Color(0.18f, 0.22f, 0.17f), new Color(0.26f, 0.17f, 0.14f), new Color(0.16f, 0.16f, 0.2f) };
            var hoodCol = hoodCols[vr.Next(hoodCols.Length)];
            DeepHood(rig.Head, "Hood", hoodCol, new Vector3(0.158f, 0.16f, 0.17f), new Vector3(0f, 0.152f, -0.02f), 40f, vr.Next(50));
            GothicKit.Cloak(rig.Torso, hoodCol * 0.85f, 0.62f, 0.1f, null, tattered: true, lean: true);
            ShoulderCape(rig.Torso, "Mantle", hoodCol * 1.1f, 0.34f, 10, vr.Next(50));
            if (vr.NextDouble() < 0.5)
                Tinted(rig.Torso, "Scarf", BeastKit.Sweep("scarf", BeastKit.Ellipse(new Vector3(0f, 0.6f, 0.005f), new Vector3(0.095f, 0f, 0f), new Vector3(0f, 0.012f, 0.088f), 14), BeastKit.Fill(14, 0.02f), BeastKit.Fill(14, 0.016f), 6, null, false, true),
                    Mat.Cloth, hoodCols[vr.Next(hoodCols.Length)] * 1.3f, Vector3.zero);
            rig.StrideLength = 1.2f;
        }

        private static GameObject DeepHood(Transform head, string name, Color tint, Vector3 radii, Vector3 at, float opening, int seed, float peak = 0.05f)
        {
            return Tinted(head, name, BeastKit.Patch("hood" + BeastKit.K(radii.x, radii.y, radii.z, opening, seed, peak), 20, 9, (u, v) =>
            {
                float lon = Mathf.Lerp(opening, 360f - opening, u), lat = Mathf.Lerp(-42f, 88f, v);
                var p = BeastKit.ShellPoint(radii, lat, lon);
                float fold = 0.006f * Mathf.Sin(lon * Mathf.Deg2Rad * 7f + seed) * Mathf.Clamp01(1f - v * 1.4f);
                p += new Vector3(p.x, 0f, p.z).normalized * fold;
                float tipT = Mathf.Clamp01((lat - 40f) / 48f) * Mathf.Clamp01(-Mathf.Cos(lon * Mathf.Deg2Rad));
                p += new Vector3(0f, peak * 0.4f * tipT * tipT, -peak * tipT * tipT);
                float edge = Mathf.Min(u, 1f - u);
                p.z += 0.02f * Mathf.Clamp01(1f - edge * 6f) * Mathf.Clamp01(v * 1.6f);
                return p;
            }, 0.007f, Vector3.zero), Mat.Cloth, tint, at);
        }

        private static void BuildBrute(HumanoidRig rig, Transform grip, Renderer eyeL, Renderer eyeR)
        {
            var old = new Color(0.62f, 0.55f, 0.45f);
            foreach (var r in rig.GetComponentsInChildren<Renderer>())
                if (ArtLibrary.Is(r.sharedMaterial, Mat.Bone)) ArtLibrary.Tint(r, old);
            for (int i = 0; i < 2; i++)
            {
                var arm = i == 0 ? rig.ArmL : rig.ArmR;
                float side = i == 0 ? -1f : 1f;
                float lon0 = 90f * side - 115f, lon1 = 90f * side + 115f;
                var radii = new Vector3(0.13f, 0.1f, 0.13f);
                var pad = Tinted(arm, "Pad", BeastKit.Shell("brutePad" + side, radii, 5f, 90f, lon0, lon1, 0.012f, 14, 5), Mat.Steel, DarkIron, new Vector3(0.015f * side, 0.03f, 0f)).transform;
                pad.localRotation = Quaternion.Euler(0f, 0f, -14f * side);
                Tinted(pad, "PadRoll", BeastKit.Sweep("brutePadRoll" + side, BeastKit.Latitude(radii, 5f, lon0, lon1, 12, 0.002f), BeastKit.Fill(12, 0.009f), BeastKit.Fill(12, 0.009f), 5, Vector3.up), Mat.Steel, DarkIron * 0.8f, Vector3.zero);
                BeastKit.Studs(pad, "PadRivet", BeastKit.Every(BeastKit.Latitude(radii, 18f, lon0 + 12f, lon1 - 12f, 11, 0.006f), 2), 0.0075f, Mat.Steel, OldSteel);
                for (int k = 0; k < 3; k++)
                {
                    var at = BeastKit.ShellPoint(radii, 58f - k * 4f, 90f * side + (k - 1) * 38f);
                    var horn = Tinted(arm, "Spike" + k, BeastKit.Horn(0.13f - Mathf.Abs(k - 1) * 0.03f, 0.022f, 18f, 0f, 3), Mat.Bone, new Color(0.7f, 0.64f, 0.52f), pad.localPosition + pad.localRotation * at);
                    horn.transform.localRotation = pad.localRotation * Quaternion.FromToRotation(Vector3.up, (at.normalized + Vector3.up * 0.6f).normalized);
                }
                Tinted(arm, "PadStrap", BeastKit.Sweep("brutePadStrap" + side, BeastKit.Ellipse(new Vector3(0f, -0.1f, 0f), new Vector3(0.048f, 0f, 0f), new Vector3(0f, 0f, 0.048f), 12), BeastKit.Fill(12, 0.004f), BeastKit.Fill(12, 0.014f), 4, Vector3.up, false, true),
                    Mat.Leather, GripLeather, Vector3.zero);
            }
            Tinted(rig.Torso, "Belt", BeastKit.Sweep("bruteBelt", BeastKit.Ellipse(new Vector3(0f, 0.06f, 0.0f), new Vector3(0.175f, 0f, 0f), new Vector3(0f, 0f, 0.13f), 18), BeastKit.Fill(18, 0.008f), BeastKit.Fill(18, 0.03f), 5, Vector3.up, false, true),
                Mat.Leather, new Color(0.24f, 0.16f, 0.1f), Vector3.zero);
            Tinted(rig.Torso, "Belt", BeastKit.Block(new Vector3(0.075f, 0.065f, 0.014f), 0.004f), Mat.Steel, DarkIron, new Vector3(0f, 0.06f, 0.14f));
            Tinted(rig.Torso, "Belt", ItemKit.Torus(0.024f, 0.005f, 14, 4), Mat.Steel, OldSteel, new Vector3(0f, 0.06f, 0.148f), new Vector3(90f, 0f, 0f));
            ItemKit.Chain(rig.Torso, "BeltChain", new Vector3(0.13f, 0.04f, 0.1f), new Vector3(0.16f, -0.12f, 0.06f), 0.02f, DarkIron);
            Tinted(rig.Torso, "Loincloth", BeastKit.Patch("bruteLoin", 4, 6, (u, v) =>
            {
                float x = Mathf.Lerp(-0.085f, 0.085f, u) * (1f + 0.2f * v);
                return new Vector3(x, Mathf.Lerp(0.05f, -0.3f, v) - 0.05f * BeastKit.Tatter(u, 4, 5) * Mathf.InverseLerp(0.7f, 1f, v), 0.15f + 0.02f * v + 0.006f * Mathf.Sin(u * 9f) * v);
            }, 0.006f, Vector3.zero), Mat.Cloth, new Color(0.3f, 0.22f, 0.15f), Vector3.zero);

            Tinted(grip, "Haft", Haft("maul", -0.62f, 0.75f, 0.034f, 0.031f, 0.012f), Mat.Wood, WornWood * 0.9f, Vector3.zero);
            var head = MeshKit.Pivot(grip, "MaulHead", new Vector3(0f, 0.85f, 0f), new Vector3(0f, 12f, 4f));
            Tinted(head, "Head", BeastKit.Block(new Vector3(0.3f, 0.24f, 0.24f), 0.035f), Mat.Rubble, new Color(0.45f, 0.41f, 0.37f), Vector3.zero);
            Tinted(head, "Band", BeastKit.Block(new Vector3(0.05f, 0.255f, 0.255f), 0.008f), Mat.Steel, DarkIron, Vector3.zero);
            foreach (float x in new[] { -0.16f, 0.16f })
            {
                Tinted(head, "EndBand", BeastKit.Block(new Vector3(0.035f, 0.265f, 0.265f), 0.01f), Mat.Steel, DarkIron, new Vector3(x, 0f, 0f));
                BeastKit.Studs(head, "EndRivet", new[] { new Vector3(x, 0.1f, 0.134f), new Vector3(x, -0.1f, 0.134f), new Vector3(x, 0.1f, -0.134f), new Vector3(x, -0.1f, -0.134f) }, 0.008f, Mat.Steel, OldSteel);
            }
            var spike = BeastKit.Horn(0.11f, 0.028f, 0f, 0f, 0, 6, 4);
            foreach (var (pos, rot) in new[] { (new Vector3(-0.08f, 0.12f, 0f), Vector3.zero), (new Vector3(0.08f, 0.12f, 0f), Vector3.zero),
                (new Vector3(0f, 0f, 0.12f), new Vector3(90f, 0f, 0f)), (new Vector3(0f, 0f, -0.12f), new Vector3(-90f, 0f, 0f)),
                (new Vector3(-0.08f, -0.12f, 0f), new Vector3(180f, 0f, 0f)), (new Vector3(0.08f, -0.12f, 0f), new Vector3(180f, 0f, 0f)) })
                Tinted(head, "Spike", spike, Mat.Steel, OldSteel, pos, rot);
            for (int w = 0; w < 4; w++) Tinted(grip, "HaftWrap" + w, ItemKit.Torus(0.036f, 0.007f, 14, 5), Mat.Leather, GripLeather, new Vector3(0f, -0.25f + w * 0.07f, 0f));
            rig.GlowRenderers = new[] { eyeL, eyeR };
            rig.StrideLength = 1.9f;
        }

        private static void BuildLich(HumanoidRig rig, Transform grip, Renderer eyeL, Renderer eyeR, Color robeColor, Color orbColor, bool coralCrown)
        {
            int seed = Mathf.Abs(Mathf.RoundToInt(robeColor.r * 97f + robeColor.g * 31f + robeColor.b * 13f));
            RobeSkirt(rig.Hips, "Robe", robeColor, 0.39f, 0.2f, seed);
            Tinted(rig.Hips, "RobeCord", BeastKit.Sweep("lichCord", BeastKit.Ellipse(new Vector3(0f, 0.07f, 0f), new Vector3(0.215f, 0f, 0f), new Vector3(0f, 0f, 0.2f), 16), BeastKit.Fill(16, 0.009f), BeastKit.Fill(16, 0.009f), 5, null, false, true),
                Mat.Cloth, Color.Lerp(robeColor, new Color(0.75f, 0.65f, 0.45f), 0.6f), Vector3.zero);
            foreach (float s in BothSides)
                Tinted(rig.Hips, "RobeCord", BeastKit.Sweep("lichCordEnd" + s, new[] { new Vector3(s * 0.06f, 0.06f, 0.2f), new Vector3(s * 0.075f, -0.12f, 0.215f), new Vector3(s * 0.07f, -0.3f, 0.23f) }, new[] { 0.008f, 0.007f, 0.006f }, new[] { 0.008f, 0.007f, 0.006f }, 5),
                    Mat.Cloth, Color.Lerp(robeColor, new Color(0.75f, 0.65f, 0.45f), 0.6f), Vector3.zero);
            ShoulderCape(rig.Torso, "Mantle", robeColor * 0.8f, 0.33f, 8, seed + 1);
            DeepHood(rig.Head, "Hood", robeColor * 0.7f, new Vector3(0.17f, 0.172f, 0.18f), new Vector3(0f, 0.15f, -0.025f), 38f, seed, 0.06f);

            var glow = new List<Renderer> { eyeL, eyeR };
            for (int i = 0; i < (coralCrown ? 5 : 0); i++)
            {
                float a = -60f + i * 30f;
                var c = Tinted(rig.Head, "Coral" + i, BeastKit.Horn(0.13f, 0.016f, 30f, (i - 2) * 12f, 0, 5, 6), Mat.Bone, new Color(0.95f, 0.45f, 0.45f),
                    new Vector3(0f, 0.27f, 0.02f) + Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 0.1f), new Vector3(20f, a, 0f));
                Tinted(c.transform, "CoralBranch", BeastKit.Horn(0.06f, 0.009f, -30f, 0f, 0, 4, 4), Mat.Bone, new Color(0.95f, 0.5f, 0.48f), new Vector3(0f, 0.06f, 0f), new Vector3(0f, 0f, i % 2 == 0 ? 40f : -40f));
            }

            RobeSleeves(rig, robeColor * 0.9f, seed + 2);
            StripRobedBones(rig);
            Amulet(rig.Torso, new Vector3(0f, 0.44f, 0.228f), new Vector3(0f, 0.25f, 1f), 0.08f, orbColor, new Color(0.78f, 0.62f, 0.32f), 0.6f, 0.06f, 0.1f);

            var staff = new Vector3[9];
            var sr = new float[9];
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                staff[i] = new Vector3(0.012f * Mathf.Sin(t * 9f), Mathf.Lerp(-1.35f, 0.8f, t), 0.01f * Mathf.Cos(t * 7f));
                sr[i] = (i == 0 ? 0.034f : 0.026f) + (i % 3 == 1 ? 0.007f : 0f) + (i == 8 ? 0.012f : 0f);
            }
            Tinted(grip, "Staff", BeastKit.Sweep("lichStaff2", staff, sr, sr, 7), Mat.Wood, new Color(0.34f, 0.25f, 0.18f), Vector3.zero);
            Tinted(grip, "Knop", BeastKit.Egg(new Vector3(0.05f, 0.032f, 0.05f), 9, 6), Mat.Bone, BoneShade, new Vector3(0f, 0.83f, 0f));
            Bands(grip, "StaffBand", new[] { 0.7f, 0.76f }, 0.03f, 0.006f, Mat.Gold, new Color(0.62f, 0.5f, 0.3f));

            var orb = MeshKit.Part(grip, "Orb", ItemKit.Gem(0.05f, 0.19f, 8), Mat.Glow, new Vector3(0f, 0.97f, 0f));
            glow.Add(orb.GetComponent<Renderer>());
            var talon = BeastKit.Claw(0.15f, 0.011f, -95f, 0.7f, 5, 6);
            for (int i = 0; i < 4; i++)
            {
                var finger = MeshKit.Pivot(grip, "Claw" + i, new Vector3(0f, 0.85f, 0f), new Vector3(0f, i * 90f + 45f, 0f));
                Tinted(finger, "Talon", talon, Mat.Bone, BoneShade, new Vector3(0f, 0f, 0.035f), new Vector3(-12f, 0f, 0f));
                Tinted(finger, "Knuckle", BeastKit.Ball(0.012f, 6, 4), Mat.Bone, BoneShade, new Vector3(0f, 0.005f, 0.035f));
            }
            var light = new GameObject("OrbLight").AddComponent<Light>();
            light.transform.SetParent(orb.transform, false);
            light.type = LightType.Point;
            light.color = orbColor;
            light.range = coralCrown ? 9f : 5f;
            light.intensity = coralCrown ? 5f : 2.5f;

            rig.GlowRenderers = glow.ToArray();
            rig.StrideLength = 1.6f;
        }
    }
}
