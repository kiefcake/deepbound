using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public static class PlateKit
    {
        public struct Look
        {
            public Color Plate, Trim, Glow;

            public bool ClosedHelm;
            public bool Horns;

            public bool NoHelm;
        }

        private static readonly Color Strap = new Color(0.25f, 0.17f, 0.11f);
        private static readonly Vector3 ChestRadii = new Vector3(0.255f, 0.31f, 0.2f);
        private const float ChestY = 0.31f;

        private static float ChestTaper(float yy) => 1f + 0.06f * Mathf.Min(yy, 0f);

        private static float ChestWidth(float yy) => yy >= 0f ? 0.86f + 0.14f * Mathf.Clamp01(yy + 0.3f) : 0.902f * ChestTaper(yy);

        private static float ChestDepth(float x, float yy) => 1.05f + 0.12f * Mathf.Exp(-x * x / 0.004f) * Mathf.Clamp01(1f - Mathf.Abs(yy - 0.1f));

        private static Vector3 OnChest(float x, float y, float lift = 0.004f)
        {
            float yy = (y - ChestY) / ChestRadii.y;
            float ring = yy >= 0f ? Mathf.Sqrt(Mathf.Max(0f, 1f - yy * yy)) : 1f;
            float px = x / (ChestRadii.x * ChestWidth(yy) * ring);
            float z = ChestRadii.z * ring * ChestTaper(yy) * Mathf.Sqrt(Mathf.Max(0f, 1f - px * px)) * ChestDepth(x, yy);
            return new Vector3(x, y, z + lift);
        }

        private static Mesh Roll(string key, Vector3 centre, float rx, float rz, float r, int n = 24) =>
            BeastKit.Sweep("plateRoll" + key, BeastKit.Ellipse(centre, new Vector3(rx, 0f, 0f), new Vector3(0f, 0f, rz), n), BeastKit.Fill(n, r), BeastKit.Fill(n, r), 5, Vector3.up, false, true);

        public static List<Renderer> Armour(HumanoidRig rig, Look look)
        {
            var glow = new List<Renderer>();
            if (rig == null || rig.Torso == null || rig.Head == null) return glow;
            var plate = look.Plate;
            var trim = look.Trim;
            var edge = plate * 1.18f;
            edge.a = 1f;
            void Glow(Renderer r) => glow.Add(r);

            Chest(rig.Torso, plate, trim, edge, look.Glow, Glow);
            if (rig.Hips != null) Waist(rig.Hips, plate, trim, edge);
            foreach (var arm in new[] { rig.ArmL, rig.ArmR })
                if (arm != null) Arm(arm, arm == rig.ArmL ? -1f : 1f, plate, trim, edge);
            foreach (var leg in new[] { rig.LegL, rig.LegR })
                if (leg != null) Leg(leg, plate, trim, edge);
            if (!look.NoHelm)
            {
                if (look.ClosedHelm) GreatHelm(rig.Head, plate, trim, edge, look.Glow, Glow);
                else WarHelm(rig.Head, plate, trim, edge, look.Glow, Glow);
            }
            if (look.Horns) Horns(rig.Head, plate, trim);
            return glow;
        }

        private static void Chest(Transform t, Color plate, Color trim, Color edge, Color fire, System.Action<Renderer> glow)
        {
            BeastKit.Put(t, "Cuirass", BeastKit.Blob("plateCuirassHq", ChestRadii, 18, 14, p =>
            {
                float yy = p.y / ChestRadii.y;
                if (yy < 0f)
                {
                    float m = new Vector2(p.x / ChestRadii.x, p.z / ChestRadii.z).magnitude;
                    if (m > 1e-4f) { p.x /= m; p.z /= m; }
                    p.z *= ChestTaper(yy);
                }
                p.x *= ChestWidth(yy);
                p.z *= p.z > 0f ? ChestDepth(p.x, yy) : 0.95f;
                return p;
            }), Mat.Steel, plate, new Vector3(0f, ChestY, 0f));
            var keel = BeastKit.Curve(9, OnChest(0f, 0.12f, 0.002f), OnChest(0f, 0.31f, 0.004f), OnChest(0f, 0.5f, 0.002f));
            BeastKit.Put(t, "CuirassRidge", BeastKit.Sweep("plateKeel", keel, BeastKit.Fill(9, 0.011f), BeastKit.Fill(9, 0.008f), 5), Mat.Gold, trim, Vector3.zero);

            var plackart = new[] { new Vector2(0.236f, 0.2f), new Vector2(0.232f, 0.12f), new Vector2(0.236f, 0.03f) };
            BeastKit.Put(t, "Plackart", BeastKit.Drape("platePlackart", plackart, 0f, 210f, 0, 0f, 0f, 0, 0.9f, 0.006f, 22, 3), Mat.Steel, plate * 0.92f, Vector3.zero);
            var lip = new Vector3[11];
            for (int i = 0; i < lip.Length; i++)
            {
                float th = (-105f + i * 21f) * Mathf.Deg2Rad;
                float dip = 0.03f * Mathf.Cos(th);
                lip[i] = new Vector3(Mathf.Sin(th) * 0.24f, 0.2f + dip, Mathf.Cos(th) * 0.24f * 0.9f);
            }
            BeastKit.Put(t, "CuirassRim", BeastKit.Sweep("platePlackartLip", lip, BeastKit.Fill(11, 0.008f), BeastKit.Fill(11, 0.008f), 5), Mat.Steel, edge, Vector3.zero);
            BeastKit.Studs(t, "CuirassRivet", BeastKit.Every(lip, 2, 1), 0.008f, Mat.Gold, trim);

            BeastKit.Put(t, "CuirassRim", Roll("Waist", new Vector3(0f, 0.025f, 0.008f), 0.222f, 0.178f, 0.011f), Mat.Steel, edge, Vector3.zero);
            BeastKit.Studs(t, "CuirassRivet", BeastKit.Ellipse(new Vector3(0f, 0.05f, 0.008f), new Vector3(0f, 0f, 0.183f), new Vector3(0.224f, 0f, 0f), 11, -80f, 80f), 0.0075f, Mat.Gold, trim);

            BeastKit.Put(t, "Gorget", BeastKit.Drape("plateGorgetLow", new[] { new Vector2(0.13f, 0.63f), new Vector2(0.152f, 0.6f), new Vector2(0.172f, 0.565f) }, 0f, 360f, 0, 0f, 0f, 0, 0.86f, 0.007f, 22, 3), Mat.Steel, plate * 1.05f, Vector3.zero);
            BeastKit.Put(t, "Gorget", BeastKit.Drape("plateGorgetHigh", new[] { new Vector2(0.1f, 0.668f), new Vector2(0.116f, 0.642f), new Vector2(0.14f, 0.618f) }, 0f, 360f, 0, 0f, 0f, 0, 0.88f, 0.006f, 20, 3), Mat.Steel, plate * 1.1f, Vector3.zero);
            BeastKit.Put(t, "Gorget", Roll("GorgetLip", new Vector3(0f, 0.667f, 0f), 0.101f, 0.089f, 0.007f, 18), Mat.Gold, trim, Vector3.zero);

            foreach (float s in new[] { -1f, 1f })
            {
                var band = BeastKit.Curve(7, new Vector3(s * 0.19f, 0.4f, -0.13f), new Vector3(s * 0.246f, 0.39f, 0f), new Vector3(s * 0.19f, 0.38f, 0.14f));
                BeastKit.Put(t, "Strap", BeastKit.Sweep("plateSideStrap" + s, band, BeastKit.Fill(7, 0.02f), BeastKit.Fill(7, 0.004f), 4, Vector3.right), Mat.Leather, Strap, Vector3.zero);
                BeastKit.Put(t, "StrapBuckle", BeastKit.Extrude("plateStrapBuckle", new[] { new Vector2(-0.016f, -0.022f), new Vector2(0.016f, -0.022f), new Vector2(0.016f, 0.022f), new Vector2(-0.016f, 0.022f) }, 0.005f, 0.0015f), Mat.Gold, trim, band[3] + new Vector3(s * 0.005f, 0f, 0f), new Vector3(0f, s * 90f, 0f));
            }

            var crack = new[] { OnChest(-0.12f, 0.49f), OnChest(-0.09f, 0.44f), OnChest(-0.1f, 0.4f), OnChest(-0.06f, 0.35f), OnChest(-0.07f, 0.31f), OnChest(-0.035f, 0.27f) };
            var wound = BeastKit.Lit(t, "Wound", BeastKit.Sweep("plateWound", crack, BeastKit.Taper(6, 0.012f, 0.003f), BeastKit.Fill(6, 0.004f), 4), fire * 1.6f, Vector3.zero);
            glow(wound);
            var fork = new[] { OnChest(-0.06f, 0.35f), OnChest(-0.03f, 0.37f), OnChest(-0.005f, 0.355f), OnChest(0.02f, 0.37f) };
            glow(BeastKit.Lit(t, "WoundB", BeastKit.Sweep("plateWoundFork", fork, BeastKit.Taper(4, 0.008f, 0.002f), BeastKit.Fill(4, 0.003f), 4), fire * 1.3f, Vector3.zero));
        }

        private static void Waist(Transform hips, Color plate, Color trim, Color edge)
        {
            var belt = BeastKit.Ellipse(new Vector3(0f, -0.04f, 0f), new Vector3(0.228f, 0f, 0f), new Vector3(0f, 0f, 0.198f), 26);
            BeastKit.Put(hips, "WarBelt", BeastKit.Sweep("plateWarBelt", belt, BeastKit.Fill(26, 0.01f), BeastKit.Fill(26, 0.034f), 4, Vector3.up, false, true), Mat.Leather, Strap, Vector3.zero);
            BeastKit.Put(hips, "BeltBuckle", BeastKit.Extrude("plateBeltBuckle", new[] { new Vector2(-0.04f, -0.032f), new Vector2(0.04f, -0.032f), new Vector2(0.046f, 0f), new Vector2(0.04f, 0.032f), new Vector2(-0.04f, 0.032f), new Vector2(-0.046f, 0f) }, 0.012f, 0.003f), Mat.Gold, trim, new Vector3(0f, -0.04f, 0.208f));
            for (int k = 0; k < 2; k++)
            {
                float y0 = -0.06f - k * 0.055f;
                BeastKit.Put(hips, "Fauld", BeastKit.Drape("plateFauld" + k, new[] { new Vector2(0.236f + k * 0.012f, y0), new Vector2(0.25f + k * 0.012f, y0 - 0.065f) }, 0f, 360f, 0, 0f, 0f, 0, 0.86f, 0.006f, 26, 1), Mat.Steel, plate * (1f - k * 0.05f), Vector3.zero);
                BeastKit.Put(hips, "FauldRim", Roll("Fauld" + k, new Vector3(0f, y0 - 0.065f, 0f), 0.252f + k * 0.012f, (0.252f + k * 0.012f) * 0.86f, 0.006f, 26), Mat.Steel, edge, Vector3.zero);
            }
            var tasset = BeastKit.Patch("plateTasset", 5, 6, (u, v) =>
            {
                float x = (u - 0.5f) * 0.14f * (1f + 0.15f * v);
                return new Vector3(x, -0.17f - v * 0.2f, 0.232f + 0.05f * v - 1.4f * x * x);
            }, 0.007f, new Vector3(0f, -0.27f, 0f));
            var tassetHem = BeastKit.Curve(7, new Vector3(-0.081f, -0.37f, 0.273f), new Vector3(0f, -0.375f, 0.284f), new Vector3(0.081f, -0.37f, 0.273f));
            var hem = BeastKit.Sweep("plateTassetHem", tassetHem, BeastKit.Fill(7, 0.007f), BeastKit.Fill(7, 0.007f), 5);
            var rivet = BeastKit.Ball(0.0075f, 6, 4);
            foreach (float a in new[] { -58f, -20f, 20f, 58f })
            {
                var e = new Vector3(-6f, a, 0f);
                var turn = Quaternion.Euler(e);
                float sin = Mathf.Sin(a * Mathf.Deg2Rad), cos = Mathf.Cos(a * Mathf.Deg2Rad);
                var push = turn * new Vector3(0f, 0f, 0.262f * Mathf.Sqrt(sin * sin + 0.74f * cos * cos) + 0.012f - 0.232f);
                BeastKit.Put(hips, "Tasset", tasset, Mat.Steel, plate, push, e);
                BeastKit.Put(hips, "TassetRim", hem, Mat.Steel, edge, push, e);
                foreach (float x in new[] { -0.045f, 0.045f })
                    BeastKit.Put(hips, "TassetRivet", rivet, Mat.Gold, trim, push + turn * new Vector3(x, -0.19f, 0.24f - 1.4f * x * x));
            }
        }

        private static void Arm(Transform arm, float s, Color plate, Color trim, Color edge)
        {
            var dome = MeshKit.Pivot(arm, "Pauldron", new Vector3(0.03f * s, 0.02f, 0f), new Vector3(0f, 0f, -18f * s));
            var domeRadii = new Vector3(0.2f, 0.15f, 0.21f);
            BeastKit.Put(dome, "Pauldron", BeastKit.Shell("platePauldronDome", domeRadii, 0f, 90f, 0f, 360f, 0.008f, 22, 7), Mat.Steel, plate, Vector3.zero);
            BeastKit.Put(dome, "PauldronRim", Roll("Pauldron", Vector3.zero, domeRadii.x + 0.002f, domeRadii.z + 0.002f, 0.011f), Mat.Gold, trim, Vector3.zero);
            BeastKit.Studs(dome, "PauldronRivet", BeastKit.Latitude(domeRadii, 22f, 90f * s - 70f, 90f * s + 70f, 5, 0.003f), 0.0085f, Mat.Gold, trim);
            float lon0 = 90f * s - 125f, lon1 = 90f * s + 125f;
            for (int k = 0; k < 2; k++)
            {
                var radii = domeRadii + new Vector3(0.006f, 0f, 0.006f) * (k + 1);
                var at = new Vector3(0.012f * s * (k + 1), -0.062f * (k + 1), 0f);
                BeastKit.Put(dome, "PauldronLame", BeastKit.Shell("platePauldronLame" + k + s, radii, -24f, 2f, lon0, lon1, 0.007f, 18, 2), Mat.Steel, plate * (0.96f - k * 0.04f), at);
                BeastKit.Put(dome, "PauldronLameRim", BeastKit.Sweep("platePauldronLameRim" + k + s, BeastKit.Latitude(radii, -24f, lon0, lon1, 16, 0.002f), BeastKit.Fill(16, 0.006f), BeastKit.Fill(16, 0.006f), 5, Vector3.up), Mat.Steel, edge, at);
            }
            var spike = BeastKit.Horn(0.2f, 0.03f, 26f, 0f, 3, 6, 6);
            for (int k = 0; k < 3; k++)
                BeastKit.Put(dome, "PauldronSpike", spike, Mat.Steel, plate * 1.05f, BeastKit.ShellPoint(domeRadii, 46f, 90f * s + (k - 1) * 34f), new Vector3((k - 1) * -18f, 0f, -48f * s));

            var upper = BeastKit.Curve(6, new Vector3(0f, -0.12f, 0f), new Vector3(0f, -0.21f, 0.004f), new Vector3(0f, -0.3f, 0f));
            BeastKit.Put(arm, "Rerebrace", BeastKit.Sweep("plateRerebrace", upper, new[] { 0.084f, 0.082f, 0.08f, 0.077f, 0.074f, 0.072f }, new[] { 0.08f, 0.078f, 0.076f, 0.073f, 0.07f, 0.068f }, 12), Mat.Steel, plate, Vector3.zero);
            BeastKit.Put(arm, "RerebraceRim", Roll("Rerebrace", new Vector3(0f, -0.12f, 0f), 0.086f, 0.082f, 0.006f, 16), Mat.Steel, edge, Vector3.zero);
            BeastKit.Put(arm, "Couter", BeastKit.Shell("plateCouter", new Vector3(0.068f, 0.068f, 0.06f), -20f, 90f, 0f, 360f, 0.007f, 14, 5), Mat.Steel, plate * 1.04f, new Vector3(0f, -0.33f, -0.02f), new Vector3(-90f, 0f, 0f));
            BeastKit.Put(arm, "CouterFan", BeastKit.Extrude("plateCouterFan", new[] { new Vector2(0f, -0.05f), new Vector2(0.045f, -0.02f), new Vector2(0.05f, 0.02f), new Vector2(0.02f, 0.05f), new Vector2(0f, 0.03f), new Vector2(-0.02f, 0.05f), new Vector2(-0.05f, 0.02f), new Vector2(-0.045f, -0.02f) }, 0.006f, 0.002f), Mat.Steel, plate * 1.08f, new Vector3(0.07f * s, -0.33f, -0.005f), new Vector3(0f, 90f * s, 0f));
            BeastKit.Put(arm, "CouterRivet", BeastKit.Ball(0.009f, 6, 4), Mat.Gold, trim, new Vector3(0.075f * s, -0.33f, -0.005f));

            var fore = BeastKit.Curve(6, new Vector3(0f, -0.38f, 0f), new Vector3(0f, -0.49f, 0.006f), new Vector3(0f, -0.6f, 0f));
            BeastKit.Put(arm, "Vambrace", BeastKit.Sweep("plateVambrace", fore, new[] { 0.066f, 0.072f, 0.074f, 0.07f, 0.064f, 0.06f }, new[] { 0.062f, 0.068f, 0.07f, 0.066f, 0.06f, 0.056f }, 12), Mat.Steel, plate, Vector3.zero);
            BeastKit.Put(arm, "VambraceRidge", BeastKit.Sweep("plateVambraceRidge", BeastKit.Curve(6, new Vector3(0f, -0.39f, 0.064f), new Vector3(0f, -0.49f, 0.078f), new Vector3(0f, -0.59f, 0.058f)), BeastKit.Fill(6, 0.006f), BeastKit.Fill(6, 0.005f), 4), Mat.Steel, edge, Vector3.zero);
            BeastKit.Put(arm, "VambraceCuff", BeastKit.Drape("plateVambraceCuff", new[] { new Vector2(0.064f, -0.58f), new Vector2(0.082f, -0.62f) }, 0f, 360f, 0, 0f, 0f, 0, 0.92f, 0.005f, 16, 1), Mat.Steel, plate * 1.05f, Vector3.zero);
            BeastKit.Put(arm, "VambraceCuff", Roll("Cuff", new Vector3(0f, -0.62f, 0f), 0.083f, 0.076f, 0.006f, 16), Mat.Gold, trim, Vector3.zero);
            BeastKit.Put(arm, "Gauntlet", BeastKit.Blob("plateGauntlet", new Vector3(0.05f, 0.052f, 0.045f), 12, 8, p =>
            {
                if (p.y < 0f) p.z *= 1f + 0.25f * -p.y / 0.052f;
                return p;
            }), Mat.Steel, plate * 0.95f, new Vector3(0f, -0.665f, 0.008f));
            for (int k = 0; k < 4; k++)
                BeastKit.Put(arm, "Gauntlet", BeastKit.Egg(new Vector3(0.012f, 0.009f, 0.011f), 6, 4), Mat.Steel, edge, new Vector3((k - 1.5f) * 0.022f, -0.7f, 0.045f));
        }

        private static void Leg(Transform leg, Color plate, Color trim, Color edge)
        {
            var thigh = BeastKit.Curve(6, new Vector3(0f, -0.1f, 0.012f), new Vector3(0f, -0.25f, 0.016f), new Vector3(0f, -0.4f, 0.01f));
            BeastKit.Put(leg, "Cuisse", BeastKit.Sweep("plateCuisse", thigh, new[] { 0.1f, 0.098f, 0.094f, 0.088f, 0.082f, 0.078f }, new[] { 0.092f, 0.09f, 0.086f, 0.08f, 0.075f, 0.072f }, 12), Mat.Steel, plate, Vector3.zero);
            BeastKit.Put(leg, "CuisseRim", Roll("Cuisse", new Vector3(0f, -0.1f, 0.012f), 0.102f, 0.094f, 0.007f, 16), Mat.Steel, edge, Vector3.zero);
            BeastKit.Put(leg, "Poleyn", BeastKit.Shell("platePoleyn", new Vector3(0.068f, 0.072f, 0.06f), -20f, 90f, 0f, 360f, 0.007f, 14, 5), Mat.Steel, plate * 1.05f, new Vector3(0f, -0.44f, 0.04f), new Vector3(90f, 0f, 0f));
            foreach (float s in new[] { -1f, 1f })
                BeastKit.Put(leg, "PoleynFan", BeastKit.Extrude("platePoleynFan", new[] { new Vector2(0f, -0.045f), new Vector2(0.04f, -0.015f), new Vector2(0.046f, 0.02f), new Vector2(0.015f, 0.045f), new Vector2(0f, 0.025f) }, 0.006f, 0.002f), Mat.Gold, trim, new Vector3(s * 0.064f, -0.44f, 0.04f), new Vector3(0f, s * 70f, s < 0f ? 180f : 0f));
            var shin = BeastKit.Curve(7, new Vector3(0f, -0.5f, 0.008f), new Vector3(0f, -0.62f, 0.004f), new Vector3(0f, -0.82f, 0.012f));
            BeastKit.Put(leg, "Greave", BeastKit.Sweep("plateGreave", shin, new[] { 0.076f, 0.084f, 0.086f, 0.08f, 0.072f, 0.066f, 0.064f }, new[] { 0.074f, 0.086f, 0.088f, 0.08f, 0.07f, 0.064f, 0.062f }, 12), Mat.Steel, plate, Vector3.zero);
            BeastKit.Put(leg, "GreaveRidge", BeastKit.Sweep("plateGreaveRidge", BeastKit.Curve(7, new Vector3(0f, -0.51f, 0.082f), new Vector3(0f, -0.62f, 0.092f), new Vector3(0f, -0.8f, 0.074f)), BeastKit.Fill(7, 0.006f), BeastKit.Fill(7, 0.006f), 4), Mat.Steel, edge, Vector3.zero);
            BeastKit.Put(leg, "Sabaton", BeastKit.Blob("plateSabaton", new Vector3(0.062f, 0.042f, 0.125f), 12, 8, p =>
            {
                if (p.y < 0f) p.y *= 0.35f;
                if (p.z > 0f) p.y *= 1f - 0.4f * p.z / 0.125f;
                return p;
            }), Mat.Steel, plate * 0.95f, new Vector3(0f, -0.86f, 0.055f));
            for (int k = 0; k < 3; k++)
                BeastKit.Put(leg, "SabatonLame", BeastKit.Sweep("plateSabatonLame" + k, BeastKit.Curve(7, new Vector3(-0.06f, -0.858f, 0.03f + k * 0.04f), new Vector3(0f, -0.82f + k * 0.008f, 0.03f + k * 0.04f), new Vector3(0.06f, -0.858f, 0.03f + k * 0.04f)), BeastKit.Fill(7, 0.0055f), BeastKit.Fill(7, 0.0055f), 4), Mat.Steel, edge, Vector3.zero);
        }

        private static void GreatHelm(Transform h, Color plate, Color trim, Color edge, Color fire, System.Action<Renderer> glow)
        {
            BeastKit.Put(h, "GreatHelm", BeastKit.Blob("plateGreatHelmHq", new Vector3(0.165f, 0.175f, 0.175f), 18, 12, p =>
            {
                float yy = p.y / 0.175f;
                if (yy < 0f)
                {
                    float m = new Vector2(p.x / 0.165f, p.z / 0.175f).magnitude;
                    if (m > 1e-4f) { p.x /= m; p.z /= m; }
                    p.x *= 1f - 0.06f * yy;
                    p.z *= 1f - 0.05f * yy;
                }
                if (yy < 0.55f && p.z > 0f) p.z = Mathf.Lerp(p.z, Mathf.Min(p.z, 0.16f), 0.75f);
                return p;
            }), Mat.Steel, plate, new Vector3(0f, 0.13f, 0f));
            BeastKit.Put(h, "GreatHelm", Roll("HelmHem", new Vector3(0f, -0.04f, -0.009f), 0.177f, 0.176f, 0.01f, 22), Mat.Steel, edge, Vector3.zero);
            foreach (float s in new[] { -1f, 1f })
            {
                BeastKit.Put(h, "VisorSlit", BeastKit.Block(new Vector3(0.075f, 0.018f, 0.03f), 0.004f), Mat.Dark, new Color(0.05f, 0.05f, 0.06f), new Vector3(s * 0.048f, 0.15f, 0.158f), new Vector3(0f, s * 18f, 0f));
                glow(BeastKit.Lit(h, "SlitEye", BeastKit.Egg(new Vector3(0.022f, 0.006f, 0.004f), 7, 3), fire * 1.8f, new Vector3(s * 0.048f, 0.15f, 0.168f), new Vector3(0f, s * 18f, 0f)));
            }
            var breath = BeastKit.Block(new Vector3(0.008f, 0.03f, 0.03f), 0.002f);
            for (int i = 0; i < 3; i++)
                foreach (float s in new[] { -1f, 1f })
                    BeastKit.Put(h, "Breath", breath, Mat.Dark, new Color(0.05f, 0.05f, 0.06f), new Vector3(s * (0.03f + i * 0.022f), 0.06f, 0.158f - i * 0.008f), new Vector3(0f, s * 14f * (i + 1), 0f));
            var cross = BeastKit.Curve(7, new Vector3(0f, 0.28f, 0.1f), new Vector3(0f, 0.2f, 0.18f), new Vector3(0f, 0.0f, 0.171f));
            BeastKit.Put(h, "HelmCross", BeastKit.Sweep("plateHelmCross", cross, BeastKit.Fill(7, 0.012f), BeastKit.Fill(7, 0.006f), 4, Vector3.forward), Mat.Gold, trim, Vector3.zero);
            BeastKit.Put(h, "HelmCross", BeastKit.Sweep("plateHelmBrow", BeastKit.Ellipse(new Vector3(0f, 0.185f, 0f), new Vector3(0f, 0f, 0.17f), new Vector3(0.16f, 0f, 0f), 9, -65f, 65f), BeastKit.Fill(9, 0.006f), BeastKit.Fill(9, 0.012f), 4, Vector3.up), Mat.Gold, trim, Vector3.zero);
            BeastKit.Studs(h, "HelmRivet", BeastKit.Ellipse(new Vector3(0f, -0.005f, -0.009f), new Vector3(0f, 0f, 0.177f), new Vector3(0.178f, 0f, 0f), 9, -70f, 70f), 0.007f, Mat.Gold, trim);
        }

        private static void WarHelm(Transform h, Color plate, Color trim, Color edge, Color fire, System.Action<Renderer> glow)
        {
            var radii = new Vector3(0.165f, 0.19f, 0.172f);
            var at = new Vector3(0f, 0.1f, 0f);
            BeastKit.Put(h, "WarHelm", BeastKit.Shell("plateWarHelmCrown", radii, 38f, 90f, 0f, 360f, 0.008f, 22, 4), Mat.Steel, plate, at);
            BeastKit.Put(h, "WarHelm", BeastKit.Shell("plateWarHelmSkirt", radii, -32f, 40f, 34f, 326f, 0.008f, 20, 6), Mat.Steel, plate, at);
            BeastKit.Put(h, "WarHelm", BeastKit.Sweep("plateWarHelmHem", BeastKit.Latitude(radii, -32f, 34f, 326f, 22, 0.002f), BeastKit.Fill(22, 0.009f), BeastKit.Fill(22, 0.009f), 5, Vector3.up), Mat.Steel, edge, at);
            foreach (float s in new[] { -1f, 1f })
            {
                BeastKit.Put(h, "WarHelm", BeastKit.Sweep("plateWarHelmFace" + s, BeastKit.Meridian(radii, s * 34f, -32f, 40f, 9, 0.002f), BeastKit.Fill(9, 0.008f), BeastKit.Fill(9, 0.008f), 5), Mat.Steel, edge, at);
                BeastKit.Put(h, "Cheek", BeastKit.Shell("plateCheek" + s, radii + Vector3.one * 0.006f, -48f, 4f, s * 26f, s * 66f, 0.007f, 6, 5), Mat.Steel, plate * 1.04f, at);
                BeastKit.Studs(h, "HelmRivet", System.Array.ConvertAll(BeastKit.Meridian(radii, s * 46f, -24f, 0f, 2, 0.008f), q => q + at), 0.0075f, Mat.Gold, trim);
                glow(BeastKit.Lit(h, "BurnEye", BeastKit.Egg(new Vector3(0.018f, 0.012f, 0.008f), 7, 4), fire * 1.8f, new Vector3(s * 0.045f, 0.128f, 0.112f)));
            }
            BeastKit.Put(h, "Brow", BeastKit.Sweep("plateWarHelmBrow", BeastKit.Latitude(radii, 40f, -36f, 36f, 9, 0.004f), BeastKit.Fill(9, 0.013f), BeastKit.Fill(9, 0.009f), 5, Vector3.up), Mat.Gold, trim, at);
            BeastKit.Put(h, "Brow", BeastKit.Sweep("plateWarHelmComb", BeastKit.Meridian(radii, 180f, -10f, 120f, 12, 0.003f), BeastKit.Fill(12, 0.008f), BeastKit.Fill(12, 0.018f), 4, Vector3.right), Mat.Steel, edge, at);
        }

        private static void Horns(Transform h, Color plate, Color trim)
        {
            var horn = BeastKit.Horn(0.42f, 0.045f, 95f, 0f, 5, 8, 14);
            foreach (float s in new[] { -1f, 1f })
            {
                var root = MeshKit.Pivot(h, "Horn", new Vector3(s * 0.14f, 0.2f, -0.01f), new Vector3(-10f, s * 90f, -62f * s));
                BeastKit.Put(root, "HornA", horn, Mat.Steel, plate * 1.1f, Vector3.zero);
                BeastKit.Put(root, "HornTip", Roll("HornBand", new Vector3(0f, 0.03f, 0f), 0.046f, 0.046f, 0.007f, 14), Mat.Gold, trim, Vector3.zero);
            }
        }
    }
}
