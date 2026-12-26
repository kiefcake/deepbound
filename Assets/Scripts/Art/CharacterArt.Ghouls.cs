using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static readonly Color GhoulSkin = new Color(0.46f, 0.52f, 0.42f);
        private static readonly Color GhoulEye = new Color(0.85f, 1f, 0.45f);
        private static readonly Color HoarderSkin = new Color(0.66f, 0.56f, 0.42f);
        private static readonly Color HoarderGold = new Color(1f, 0.82f, 0.3f);

        private static void BuildGhoul(HumanoidRig rig)
        {
            FleshBody(rig, new FleshLook { Skin = GhoulSkin, Girth = 0.78f, Limb = 0.88f, Reach = 1.3f, Claws = true, Elbow = 34f, Knee = 26f, Thrust = 0.075f });
            var hide = GhoulSkin * 0.72f;
            var tooth = new Color(0.72f, 0.68f, 0.5f);
            var gum = new Color(0.3f, 0.08f, 0.08f);
            var ridge = GhoulSkin * 1.15f;
            var pit = new Color(0.05f, 0.04f, 0.03f);
            var t = rig.Torso;

            for (int k = 0; k < 5; k++)
                foreach (float side in BothSides)
                {
                    float y = 0.47f - k * 0.055f, w = 0.13f - k * 0.008f;
                    var rib = BeastKit.Curve(6, new Vector3(side * 0.02f, y + 0.01f, 0.118f), new Vector3(side * w * 0.6f, y, 0.115f), new Vector3(side * w, y - 0.03f, 0.06f), new Vector3(side * (w + 0.01f), y - 0.06f, -0.02f));
                    Tinted(t, "Rib", BeastKit.Sweep("ghoulRib" + k + side, rib, BeastKit.Fill(6, 0.009f), BeastKit.Fill(6, 0.006f), 5, Vector3.up), Mat.Bone, ridge, Vector3.zero);
                }
            Tinted(t, "Hump", BeastKit.Blob("ghoulHump", new Vector3(0.2f, 0.15f, 0.14f), 12, 9, p =>
            {
                p.y += 0.04f * Mathf.Exp(-Mathf.Pow(p.x / 0.08f, 2f)) * Mathf.Clamp01(p.y / 0.15f + 0.4f);
                return p;
            }), Mat.Bone, hide, new Vector3(0f, 0.54f, -0.1f));
            const int vertebrae = 11;
            var spine = new Vector3[vertebrae];
            for (int k = 0; k < vertebrae; k++)
            {
                float y = 0.66f - k * 0.062f;
                spine[k] = new Vector3(0f, y, -GhoulBack(y));
            }
            Tinted(t, "Spine", BeastKit.Sweep("ghoulSpine", spine, BeastKit.Taper(vertebrae, 0.03f, 0.022f), BeastKit.Taper(vertebrae, 0.022f, 0.016f), 6), Mat.Bone, hide, Vector3.zero);
            for (int k = 0; k < vertebrae; k++)
            {
                float r = 0.03f - k * 0.0016f;
                var tangent = spine[Mathf.Min(k + 1, vertebrae - 1)] - spine[Mathf.Max(k - 1, 0)];
                var outward = Vector3.Cross(Vector3.right, tangent).normalized;
                var knob = Tinted(t, "SpineKnob", BeastKit.Horn(r * (k < 5 ? 2.2f : 1.6f), r, 26f, 0f, 0, 5, 3), Mat.Bone, ridge, spine[k] + outward * 0.006f,
                    Quaternion.LookRotation(-tangent.normalized, outward).eulerAngles);
                knob.transform.localScale = new Vector3(1f, 1f, 0.6f);
            }
            foreach (float side in BothSides)
                Tinted(t, "Blade", BeastKit.Blob("ghoulBlade", new Vector3(0.06f, 0.085f, 0.022f), 9, 6, q =>
                {
                    q.x *= 1f - 0.45f * Mathf.Clamp01(-q.y / 0.085f);
                    return q;
                }), Mat.Bone, GhoulSkin, new Vector3(side * 0.085f, 0.5f, -GhoulBack(0.5f) + 0.02f), new Vector3(-14f, side * -24f, side * 10f));
            Tinted(t, "Gut", BeastKit.Blob("ghoulGut", new Vector3(0.105f, 0.075f, 0.085f), 10, 7, p =>
            {
                if (p.y < 0f) p.z *= 1.15f;
                return p;
            }), Mat.Bone, hide, new Vector3(0f, 0.09f, 0.055f));

            var head = rig.Head;
            Tinted(head, "Skull", BeastKit.Blob("ghoulSkull", new Vector3(0.105f, 0.118f, 0.15f), 14, 10, p =>
            {
                if (p.z < 0f) p.y *= 1f + 0.18f * (-p.z / 0.15f);
                if (p.z > 0.05f) p.x *= 1f - 0.25f * (p.z - 0.05f) / 0.1f;
                float temple = Mathf.Exp(-Mathf.Pow((p.y - 0.03f) / 0.04f, 2f)) * Mathf.Exp(-Mathf.Pow((p.z - 0.03f) / 0.05f, 2f));
                p.x *= 1f - 0.18f * temple;
                return p;
            }), Mat.Bone, GhoulSkin, new Vector3(0f, 0.15f, -0.035f));
            Tinted(head, "Snout", BeastKit.Blob("ghoulSnout", new Vector3(0.068f, 0.05f, 0.085f), 12, 8, p =>
            {
                if (p.z > 0f) p.y *= 1f - 0.35f * p.z / 0.085f;
                if (p.y < 0f) p.y *= 0.6f;
                return p;
            }), Mat.Bone, GhoulSkin, new Vector3(0f, 0.085f, 0.1f), new Vector3(10f, 0f, 0f));
            foreach (float side in BothSides)
            {
                Tinted(head, "Nostril", BeastKit.Egg(new Vector3(0.009f, 0.006f, 0.008f), 6, 4), Mat.Dark, pit, new Vector3(side * 0.016f, 0.1f, 0.18f), new Vector3(-20f, side * 20f, 0f));
                Tinted(head, "Cheek", BeastKit.Egg(new Vector3(0.03f, 0.022f, 0.04f), 8, 5), Mat.Bone, hide, new Vector3(side * 0.062f, 0.1f, 0.075f), new Vector3(0f, side * 20f, 0f));
                var brow = BeastKit.Curve(5, new Vector3(side * 0.012f, 0.205f, 0.12f), new Vector3(side * 0.05f, 0.198f, 0.118f), new Vector3(side * 0.085f, 0.21f, 0.07f));
                Tinted(head, "Brow", BeastKit.Sweep("ghoulBrow" + side, brow, BeastKit.Taper(5, 0.018f, 0.01f), BeastKit.Taper(5, 0.012f, 0.007f), 6, Vector3.up), Mat.Bone, hide, Vector3.zero);
                Tinted(head, "Socket", BeastKit.Egg(new Vector3(0.022f, 0.016f, 0.01f), 8, 5), Mat.Dark, pit, new Vector3(side * 0.04f, 0.168f, 0.118f), new Vector3(0f, side * 18f, 0f));
            }
            for (int i = 0; i < 7; i++)
            {
                float x = -0.045f + i * 0.015f;
                float len = (i == 1 || i == 5) ? 0.05f : 0.032f;
                Tinted(head, "Fang", BeastKit.Claw(len, 0.0055f, 12f, 0.8f, 5, 3), Mat.Bone, tooth, new Vector3(x, 0.052f, 0.165f - Mathf.Abs(x) * 0.6f), new Vector3(180f, x * 300f, 0f));
            }
            Tinted(head, "Maw", BeastKit.Egg(new Vector3(0.052f, 0.02f, 0.05f), 10, 6), Mat.Dark, gum, new Vector3(0f, 0.045f, 0.12f));

            var hinge = head.Find("JawHinge");
            var jawRoot = hinge != null ? hinge : head;
            var jawAt = hinge != null ? -hinge.localPosition : Vector3.zero;
            Tinted(jawRoot, "Jaw", BeastKit.Blob("ghoulJaw", new Vector3(0.062f, 0.024f, 0.09f), 12, 7, p =>
            {
                if (p.z > 0f) p.x *= 1f - 0.35f * p.z / 0.09f;
                if (p.y > 0f) p.y *= 0.5f;
                return p;
            }), Mat.Bone, hide, jawAt + new Vector3(0f, 0.022f, 0.098f), new Vector3(14f, 0f, 0f));
            for (int i = 0; i < 6; i++)
            {
                float x = -0.038f + i * 0.0152f;
                Tinted(jawRoot, "LowFang", BeastKit.Claw((i == 0 || i == 5) ? 0.042f : 0.026f, 0.005f, -10f, 0.8f, 5, 3), Mat.Bone, tooth, jawAt + new Vector3(x, 0.03f, 0.165f - Mathf.Abs(x) * 0.7f), new Vector3(-8f, 0f, 0f));
            }
            var eyeL = Lit(head, "EyeL", BeastKit.Egg(new Vector3(0.013f, 0.009f, 0.008f), 6, 4), GhoulEye * 0.9f, new Vector3(-0.04f, 0.168f, 0.124f));
            var eyeR = Lit(head, "EyeR", BeastKit.Egg(new Vector3(0.013f, 0.009f, 0.008f), 6, 4), GhoulEye * 0.9f, new Vector3(0.04f, 0.168f, 0.124f));
            foreach (float side in BothSides)
            {
                var ear = BeastKit.Extrude("ghoulEar", new[] { new Vector2(0f, 0f), new Vector2(0.03f, 0.01f), new Vector2(0.05f, 0.05f), new Vector2(0.035f, 0.085f), new Vector2(0.06f, 0.13f), new Vector2(0.02f, 0.07f), new Vector2(-0.005f, 0.03f) }, 0.006f, 0.002f);
                Tinted(head, "Ear", ear, Mat.Bone, hide, new Vector3(side * 0.095f, 0.16f, -0.02f), new Vector3(-35f, side * 70f, side * -60f));
            }
            for (int k = 0; k < 9; k++)
            {
                float a = (-100f + k * 25f) * Mathf.Deg2Rad;
                var root = new Vector3(Mathf.Sin(a) * 0.085f, 0.2f - (k % 3) * 0.02f, -Mathf.Cos(a) * 0.1f - 0.05f);
                float len = 0.2f + (k % 3) * 0.07f;
                var strand = BeastKit.Curve(5, root, root + new Vector3(Mathf.Sin(a) * 0.04f, -len * 0.4f, -0.05f), root + new Vector3(Mathf.Sin(a) * 0.06f + 0.01f * (k % 2), -len, -0.03f));
                Tinted(head, "Hair", BeastKit.Sweep("ghoulHair" + k, strand, BeastKit.Taper(5, 0.009f, 0.002f), BeastKit.Taper(5, 0.005f, 0.0015f), 4), Mat.Cloth, new Color(0.09f, 0.09f, 0.08f), Vector3.zero);
            }

            Tinted(rig.Hips, "Rags", BeastKit.Drape("ghoulLoin", new[] { new Vector2(0.15f, 0.07f), new Vector2(0.17f, -0.03f), new Vector2(0.195f, -0.13f), new Vector2(0.215f, -0.22f) }, 0f, 360f, 7, 0.02f, 0.13f, 11, 0.85f, 0.006f, 28, 5),
                Mat.Cloth, new Color(0.25f, 0.22f, 0.18f), Vector3.zero);
            Tinted(rig.Hips, "RagBelt", BeastKit.Sweep("ghoulRagBelt", BeastKit.Ellipse(new Vector3(0f, 0.05f, 0f), new Vector3(0.158f, 0f, 0f), new Vector3(0f, 0f, 0.136f), 14), BeastKit.Fill(14, 0.012f), BeastKit.Fill(14, 0.012f), 5, null, false, true),
                Mat.Cloth, new Color(0.2f, 0.17f, 0.13f), Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + 35f;
                var dir = Quaternion.Euler(0f, a, 0f);
                Tinted(rig.Hips, "RagStrip", BeastKit.Patch("ghoulLoinStrip" + i, 2, 5, (u, v) => dir * new Vector3((u - 0.5f) * 0.05f * (1f - v * 0.5f), -0.19f - v * (0.18f + (i % 2) * 0.1f), 0.205f + 0.02f * v + 0.008f * Mathf.Sin(v * 7f + i)), 0.005f, Vector3.zero),
                    Mat.Cloth, new Color(0.25f, 0.22f, 0.18f), Vector3.zero);
            }

            rig.GlowRenderers = new[] { eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>() };
            rig.Rest = new HumanoidRig.Stance
            {
                Torso = new Vector3(30f, 7f, -4f),
                Head = new Vector3(-36f, -10f, 7f),
                ArmR = new Vector3(-36f, -8f, 12f),
                ArmL = new Vector3(-26f, 10f, -15f),
                LegR = new Vector3(-9f, 0f, 3f),
                LegL = new Vector3(7f, 0f, -4f),
                Hips = new Vector3(0.018f, 0f, -0.03f),
            };
            rig.StrideLength = 1.0f;
        }

        private static float GhoulBack(float y)
        {
            float chest = 0.0975f * 0.92f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((y - 0.33f) / 0.27f, 2f))) + 0.02f;
            float hump = 0.1f + 0.14f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((y - 0.54f) / 0.15f, 2f)));
            float waist = y < 0.2f ? 0.083f : 0f;
            return Mathf.Max(chest, hump, waist) + 0.004f;
        }

        private static void BuildHoarder(HumanoidRig rig)
        {
            FleshBody(rig, new FleshLook { Skin = HoarderSkin, Girth = 1.35f, Belly = 1.3f, Limb = 1.05f });
            var jowl = HoarderSkin * 0.88f;
            var cloth = new Color(0.32f, 0.12f, 0.1f);
            var leather = new Color(0.3f, 0.2f, 0.12f);
            var fur = new Color(0.36f, 0.3f, 0.24f);
            var t = rig.Torso;

            Tinted(rig.Hips, "Breeches", BeastKit.Drape("hoarderBreeches", new[] { new Vector2(0.25f, 0.12f), new Vector2(0.27f, 0f), new Vector2(0.26f, -0.16f), new Vector2(0.22f, -0.3f) }, 0f, 360f, 10, 0.016f, 0f, 4, 0.9f, 0.008f, 30, 5), Mat.Cloth, cloth * 0.8f, Vector3.zero);
            Tinted(rig.Hips, "Belt", BeastKit.Sweep("hoarderBelt", BeastKit.Ellipse(new Vector3(0f, 0.08f, 0.01f), new Vector3(0.275f, 0f, 0f), new Vector3(0f, 0f, 0.255f), 24), BeastKit.Fill(24, 0.008f), BeastKit.Fill(24, 0.03f), 4, Vector3.up, false, true), Mat.Leather, leather, Vector3.zero);
            Tinted(rig.Hips, "Buckle", ItemKit.Torus(0.032f, 0.007f, 16, 4), Mat.Gold, HoarderGold, new Vector3(0f, 0.08f, 0.27f), new Vector3(90f, 0f, 0f), new Vector3(1.2f, 1f, 1f));
            Tinted(rig.Hips, "Buckle", BeastKit.Rod(new Vector3(0f, 0.11f, 0.274f), new Vector3(0f, 0.05f, 0.274f), 0.004f, 0.004f, 4), Mat.Gold, HoarderGold, Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                float a = -70f + i * 46f;
                var at = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 0.29f) + Vector3.up * 0.02f;
                var purse = MeshKit.Pivot(rig.Hips, "Purse", at, new Vector3(0f, a, 4f * (i - 1.5f)));
                Tinted(purse, "Purse", BeastKit.Blob("hoarderPurse", new Vector3(0.06f, 0.075f, 0.045f), 10, 7, q => { q.x *= 1f + 0.25f * Mathf.Clamp01(-q.y / 0.075f); q.z *= 1f + 0.2f * Mathf.Clamp01(-q.y / 0.075f); return q; }), Mat.Leather, new Color(0.38f, 0.26f, 0.14f) * (0.9f + 0.05f * i), new Vector3(0f, -0.06f, 0f));
                Tinted(purse, "Purse", BeastKit.Sweep("hoarderPurseTie", BeastKit.Ellipse(new Vector3(0f, 0.005f, 0f), new Vector3(0.028f, 0f, 0f), new Vector3(0f, 0f, 0.022f), 10), BeastKit.Fill(10, 0.006f), BeastKit.Fill(10, 0.006f), 4, null, false, true), Mat.Leather, leather * 0.8f, Vector3.zero);
                Tinted(purse, "Purse", BeastKit.Blob("hoarderPurseNeck", new Vector3(0.03f, 0.02f, 0.025f), 8, 5), Mat.Leather, new Color(0.38f, 0.26f, 0.14f), new Vector3(0f, 0.02f, 0f));
                if (i % 2 == 0) Tinted(purse, "Coin", BeastKit.Blob("hoarderCoin", new Vector3(0.02f, 0.003f, 0.02f), 10, 3), Mat.Gold, HoarderGold, new Vector3(0.012f, 0.035f, 0.005f), new Vector3(70f, 0f, 20f));
            }

            Tinted(t, "Vest", BeastKit.Drape("hoarderVest", new[] { new Vector2(0.17f, 0.6f), new Vector2(0.27f, 0.52f), new Vector2(0.31f, 0.36f), new Vector2(0.325f, 0.2f), new Vector2(0.31f, 0.04f) }, 180f, 296f, 9, 0.014f, 0f, 2, 0.92f, 0.01f, 34, 6), Mat.Cloth, cloth, Vector3.zero);
            foreach (float side in BothSides)
            {
                var edge = new Vector3[6];
                for (int k = 0; k < edge.Length; k++)
                {
                    float y = 0.58f - k * 0.105f;
                    float r = Mathf.Lerp(0.18f, 0.32f, Mathf.Clamp01((0.6f - y) / 0.25f));
                    edge[k] = new Vector3(side * r * Mathf.Sin(32f * Mathf.Deg2Rad), y, r * 0.92f * Mathf.Cos(32f * Mathf.Deg2Rad) + 0.008f);
                }
                Tinted(t, "VestFur", BeastKit.Sweep("hoarderFur" + side, edge, BeastKit.Fill(6, 0.026f), BeastKit.Fill(6, 0.02f), 6), Mat.Cloth, fur, Vector3.zero);
                for (int k = 1; k < 5; k++)
                    Tinted(t, "VestButton", BeastKit.Egg(new Vector3(0.011f, 0.011f, 0.006f), 6, 4), Mat.Gold, HoarderGold, edge[k] + new Vector3(-side * 0.03f, 0f, 0.016f));
            }
            Tinted(t, "VestFur", BeastKit.Sweep("hoarderCollar", BeastKit.Ellipse(new Vector3(0f, 0.6f, -0.01f), new Vector3(0.19f, 0f, 0f), new Vector3(0f, -0.02f, 0.16f), 18, 120f, 420f), BeastKit.Fill(18, 0.04f), BeastKit.Fill(18, 0.032f), 6), Mat.Cloth, fur, Vector3.zero);
            for (int i = 0; i < 3; i++)
            {
                var chain = new Vector3[11];
                for (int k = 0; k < chain.Length; k++)
                {
                    float a = Mathf.Lerp(-1f, 1f, k / (chain.Length - 1f));
                    float sag = 1f - a * a;
                    chain[k] = new Vector3(a * (0.15f + i * 0.02f), 0.59f - sag * (0.14f + i * 0.06f), 0.13f + sag * (0.11f + i * 0.04f));
                }
                Tinted(t, "Chain", BeastKit.Sweep("hoarderChain" + i, chain, BeastKit.Fill(11, 0.009f - i * 0.001f), BeastKit.Fill(11, 0.009f - i * 0.001f), 5), Mat.Gold, HoarderGold * (1f - i * 0.08f), Vector3.zero);
                for (int k = 1; k < chain.Length - 1; k += 2)
                    Tinted(t, "Chain", BeastKit.Egg(new Vector3(0.013f, 0.01f, 0.008f), 6, 4), Mat.Gold, HoarderGold, chain[k]);
                if (i == 2) Tinted(t, "Medallion", BeastKit.Blob("hoarderMedal", new Vector3(0.045f, 0.045f, 0.01f), 14, 5), Mat.Gold, HoarderGold * 1.1f, chain[5] + new Vector3(0f, -0.04f, 0.012f), new Vector3(-20f, 0f, 0f));
            }

            var sack = MeshKit.Pivot(t, "SackRoot", new Vector3(0.05f, 0.55f, -0.36f), new Vector3(10f, 0f, 15f));
            Tinted(sack, "Sack", BeastKit.Blob("hoarderSack", new Vector3(0.42f, 0.48f, 0.38f), 22, 14, q =>
            {
                float a = Mathf.Atan2(q.x, q.z);
                float top = Mathf.Clamp01(q.y / 0.48f);
                float fold = 0.035f * Mathf.Sin(a * 9f) * top + 0.05f * Mathf.Sin(a * 3f + q.y * 5f);
                float lump = 0.04f * Mathf.Sin(q.x * 18f) * Mathf.Sin(q.y * 14f + 1f);
                var flat = new Vector3(q.x, 0f, q.z);
                q += flat.normalized * (fold + lump) * (1f - top * 0.2f);
                q.x *= 1f - 0.62f * top * top;
                q.z *= 1f - 0.62f * top * top;
                q.y = Mathf.Max(q.y, -0.44f + 0.04f * Mathf.Sin(a * 2f));
                return q;
            }), Mat.Cloth, new Color(0.45f, 0.32f, 0.16f), Vector3.zero);
            for (int i = 0; i < 3; i++)
            {
                float lon = 150f + i * 35f;
                var at = BeastKit.ShellPoint(new Vector3(0.43f, 0.46f, 0.39f), -10f + i * 18f, lon);
                var patch = MeshKit.Pivot(sack, "Patch", at, Quaternion.LookRotation(at.normalized).eulerAngles + new Vector3(0f, 0f, i * 25f));
                Tinted(patch, "Patch", BeastKit.Extrude("hoarderPatch" + i, new[] { new Vector2(-0.06f, -0.05f), new Vector2(0.065f, -0.055f), new Vector2(0.06f, 0.05f), new Vector2(-0.055f, 0.055f) }, 0.008f, 0.002f), Mat.Cloth, new Color(0.36f, 0.26f, 0.14f) * (0.9f + i * 0.08f), Vector3.zero);
                for (int k = 0; k < 6; k++)
                {
                    float u = k / 6f * Mathf.PI * 2f;
                    Tinted(patch, "Stitch", BeastKit.Rod(new Vector3(Mathf.Cos(u) * 0.07f, Mathf.Sin(u) * 0.06f, 0.004f), new Vector3(Mathf.Cos(u) * 0.05f, Mathf.Sin(u) * 0.045f, 0.006f), 0.003f, 0.003f, 3), Mat.Cloth, new Color(0.75f, 0.68f, 0.5f), Vector3.zero);
                }
            }
            Tinted(sack, "SackTie", BeastKit.Blob("hoarderNeck", new Vector3(0.1f, 0.08f, 0.09f), 12, 7, q => { float a = Mathf.Atan2(q.x, q.z); q.x *= 1f + 0.18f * Mathf.Sin(a * 7f); q.z *= 1f + 0.18f * Mathf.Sin(a * 7f); return q; }), Mat.Cloth, new Color(0.42f, 0.3f, 0.15f), new Vector3(0.02f, 0.5f, 0.02f));
            Tinted(sack, "SackTie", BeastKit.Sweep("hoarderRope", BeastKit.Ellipse(new Vector3(0.02f, 0.46f, 0.02f), new Vector3(0.085f, 0f, 0f), new Vector3(0f, 0f, 0.078f), 14), BeastKit.Fill(14, 0.012f), BeastKit.Fill(14, 0.012f), 5, null, false, true), Mat.Leather, leather, Vector3.zero);
            Tinted(sack, "SackTie", BeastKit.Sweep("hoarderRopeEnd", BeastKit.Curve(6, new Vector3(0.1f, 0.46f, 0.04f), new Vector3(0.16f, 0.4f, 0.08f), new Vector3(0.15f, 0.3f, 0.1f)), BeastKit.Fill(6, 0.011f), BeastKit.Fill(6, 0.011f), 5), Mat.Leather, leather, Vector3.zero);
            for (int i = 0; i < 9; i++)
                MeshKit.Part(sack, "Coin" + i, BeastKit.Blob("hoarderCoinBig", new Vector3(0.045f, 0.006f, 0.045f), 12, 3), Mat.Gold, new Vector3(-0.14f + (i % 5) * 0.065f, 0.56f + (i % 2) * 0.03f, 0.03f - (i / 5) * 0.06f), new Vector3(70f - i * 9f, i * 30f, 0f));
            var cup = MeshKit.Pivot(sack, "Goblet", new Vector3(-0.08f, 0.6f, -0.02f), new Vector3(-10f, 0f, 24f));
            Tinted(cup, "Goblet", MeshKit.Lathe("hoarderGoblet", new[] { new Vector2(0.04f, 0f), new Vector2(0.012f, 0.02f), new Vector2(0.009f, 0.08f), new Vector2(0.045f, 0.12f), new Vector2(0.05f, 0.18f), new Vector2(0.046f, 0.18f), new Vector2(0.04f, 0.13f) }, 12), Mat.Gold, HoarderGold * 1.05f, Vector3.zero);
            Lit(cup, "GobletGem", BeastKit.Egg(new Vector3(0.011f, 0.013f, 0.006f), 6, 4), new Color(1f, 0.2f, 0.25f) * 0.5f, new Vector3(0f, 0.14f, 0.046f));
            var candle = MeshKit.Pivot(sack, "Candlestick", new Vector3(0.12f, 0.56f, 0.06f), new Vector3(15f, 0f, -30f));
            Tinted(candle, "Candlestick", MeshKit.Lathe("hoarderCandlestick", new[] { new Vector2(0.05f, 0f), new Vector2(0.015f, 0.03f), new Vector2(0.012f, 0.24f), new Vector2(0.03f, 0.27f), new Vector2(0.025f, 0.29f) }, 10), Mat.Gold, HoarderGold * 0.85f, Vector3.zero);
            var weak = WeakPoint.Add(t, new Vector3(0.05f, 0.62f, -0.5f), 0.12f, HoarderGold);
            weak.GetComponent<MeshFilter>().sharedMesh = ItemKit.Gem(0.028f, 0.036f, 8);
            weak.transform.localRotation = Quaternion.Euler(-40f, 0f, 0f);
            foreach (float side in BothSides)
            {
                var strap = BeastKit.Curve(7, new Vector3(side * 0.12f, 0.6f, 0.12f), new Vector3(side * 0.2f, 0.66f, -0.02f), new Vector3(side * 0.12f, 0.6f, -0.2f));
                Tinted(t, "Strap", BeastKit.Sweep("hoarderStrap" + side, strap, BeastKit.Fill(7, 0.03f), BeastKit.Fill(7, 0.007f), 4, Vector3.up), Mat.Leather, leather, Vector3.zero);
                var front = BeastKit.Curve(6, strap[0], new Vector3(side * 0.16f, 0.42f, 0.24f), new Vector3(side * 0.2f, 0.1f, 0.26f));
                Tinted(t, "Strap", BeastKit.Sweep("hoarderStrapF" + side, front, BeastKit.Fill(6, 0.026f), BeastKit.Fill(6, 0.006f), 4), Mat.Leather, leather * 0.9f, Vector3.zero);
            }

            var head = rig.Head;
            Tinted(head, "Pate", BeastKit.Blob("hoarderPate", new Vector3(0.14f, 0.13f, 0.145f), 16, 11, q =>
            {
                if (q.z > 0.05f && q.y > 0f) q.y -= 0.012f * Mathf.Abs(Mathf.Sin(q.y * 70f));
                return q;
            }), Mat.Bone, HoarderSkin, new Vector3(0f, 0.14f, 0f));
            Tinted(head, "Jowls", BeastKit.Blob("hoarderJowls", new Vector3(0.17f, 0.1f, 0.13f), 16, 10, q =>
            {
                if (q.y < 0f) { q.x *= 1f + 0.15f * (-q.y / 0.1f); q.z += 0.02f * (-q.y / 0.1f); }
                q.z -= 0.03f * Mathf.Clamp01(-q.z / 0.13f);
                return q;
            }), Mat.Bone, jowl, new Vector3(0f, 0.04f, 0.035f));
            Tinted(head, "Jowls", BeastKit.Blob("hoarderChin", new Vector3(0.12f, 0.055f, 0.1f), 12, 7), Mat.Bone, jowl * 0.95f, new Vector3(0f, -0.04f, 0.06f));
            Tinted(head, "Nose", BeastKit.Blob("hoarderNose", new Vector3(0.032f, 0.04f, 0.035f), 10, 7, q => { if (q.y < 0f) { q.x *= 1.35f; q.z *= 1.2f; } return q; }), Mat.Bone, HoarderSkin * 1.08f, new Vector3(0f, 0.115f, 0.15f), new Vector3(-12f, 0f, 0f));
            foreach (float side in BothSides)
            {
                Tinted(head, "Brow", BeastKit.Sweep("hoarderBrow" + side, BeastKit.Curve(5, new Vector3(side * 0.015f, 0.175f, 0.14f), new Vector3(side * 0.05f, 0.19f, 0.135f), new Vector3(side * 0.09f, 0.172f, 0.11f)), BeastKit.Taper(5, 0.016f, 0.01f), BeastKit.Taper(5, 0.013f, 0.008f), 5, Vector3.up), Mat.Bone, HoarderSkin * 0.92f, Vector3.zero);
                Tinted(head, "Cheek", BeastKit.Egg(new Vector3(0.045f, 0.035f, 0.035f), 9, 6), Mat.Bone, HoarderSkin * 1.04f, new Vector3(side * 0.075f, 0.09f, 0.115f));
                Tinted(head, "EyeLid", BeastKit.Shell("hoarderLid", new Vector3(0.022f, 0.016f, 0.02f), -10f, 90f, -180f, 180f, 0.004f, 10, 4), Mat.Bone, HoarderSkin * 0.86f, new Vector3(side * 0.045f, 0.152f, 0.128f), new Vector3(10f, 0f, 0f));
                var ear = MeshKit.Pivot(head, "Ear", new Vector3(side * 0.15f, 0.12f, -0.01f), new Vector3(0f, side * 20f, 0f));
                Tinted(ear, "Ear", BeastKit.Blob("hoarderEar", new Vector3(0.016f, 0.05f, 0.035f), 9, 6, q => { q.x -= 0.01f * Mathf.Clamp01(1f - Mathf.Abs(q.z) / 0.035f); return q; }), Mat.Bone, jowl, Vector3.zero);
                Tinted(ear, "Earring", ItemKit.Torus(0.016f, 0.003f, 12, 4), Mat.Gold, HoarderGold, new Vector3(0f, -0.06f, 0.01f), new Vector3(0f, 0f, 90f));
            }
            var lips = BeastKit.Curve(7, new Vector3(-0.06f, 0.06f, 0.14f), new Vector3(0f, 0.045f, 0.172f), new Vector3(0.06f, 0.06f, 0.14f));
            Tinted(head, "Mouth", BeastKit.Sweep("hoarderGrin", lips, BeastKit.Fill(7, 0.008f), BeastKit.Fill(7, 0.012f), 5), Mat.Dark, new Color(0.1f, 0.04f, 0.03f), Vector3.zero);
            Tinted(head, "Lip", BeastKit.Sweep("hoarderLip", BeastKit.Curve(7, lips[0] + new Vector3(-0.006f, 0.006f, 0f), lips[3] + new Vector3(0f, 0.016f, 0.004f), lips[6] + new Vector3(0.006f, 0.006f, 0f)), BeastKit.Taper(7, 0.008f, 0.008f), BeastKit.Taper(7, 0.009f, 0.009f), 5), Mat.Bone, HoarderSkin * 0.8f, Vector3.zero);
            for (int k = 1; k < 6; k++)
                Tinted(head, k == 2 || k == 4 ? "GoldTooth" : "Tooth", BeastKit.Egg(new Vector3(0.0075f, 0.009f, 0.004f), 5, 3), Mat.Gold, k == 2 || k == 4 ? HoarderGold : new Color(0.7f, 0.65f, 0.5f), lips[k] + new Vector3(0f, 0.008f, 0.003f));
            var eyeL = Lit(head, "EyeL", BeastKit.Egg(new Vector3(0.012f, 0.007f, 0.008f), 6, 4), HoarderGold * 0.8f, new Vector3(-0.045f, 0.152f, 0.135f));
            var eyeR = Lit(head, "EyeR", BeastKit.Egg(new Vector3(0.012f, 0.007f, 0.008f), 6, 4), HoarderGold * 0.8f, new Vector3(0.045f, 0.152f, 0.135f));
            var cap = MeshKit.Pivot(head, "CapRoot", new Vector3(0f, 0.22f, -0.01f), new Vector3(-14f, 0f, 10f));
            Tinted(cap, "Cap", BeastKit.Blob("hoarderCap", new Vector3(0.16f, 0.1f, 0.16f), 16, 8, q => { q.y = Mathf.Max(q.y, -0.01f); float a = Mathf.Atan2(q.x, q.z); q += new Vector3(q.x, 0f, q.z) * 0.08f * Mathf.Sin(a * 6f) * Mathf.Clamp01(q.y / 0.1f); return q; }), Mat.Cloth, cloth, Vector3.zero);
            Tinted(cap, "Circlet", BeastKit.Sweep("hoarderCircletBand", BeastKit.Ellipse(Vector3.zero, new Vector3(0.158f, 0f, 0f), new Vector3(0f, 0f, 0.158f), 22), BeastKit.Fill(22, 0.006f), BeastKit.Fill(22, 0.02f), 4, Vector3.up, false, true), Mat.Gold, HoarderGold, Vector3.zero);
            for (int k = 0; k < 5; k++)
            {
                float a = (-40f + k * 20f) * Mathf.Deg2Rad;
                Tinted(cap, "Circlet", BeastKit.Horn(0.04f + 0.015f * (k % 2), 0.01f, 0f, 0f, 0, 4, 3), Mat.Gold, HoarderGold, new Vector3(Mathf.Sin(a) * 0.158f, 0.01f, Mathf.Cos(a) * 0.158f), new Vector3(Mathf.Cos(a) * 8f, 0f, -Mathf.Sin(a) * 8f));
            }
            Lit(cap, "CircletGem", BeastKit.Egg(new Vector3(0.012f, 0.014f, 0.006f), 6, 4), new Color(0.3f, 0.6f, 1f) * 0.5f, new Vector3(0f, 0.0f, 0.165f));
            Tinted(cap, "Plume", BeastKit.Sweep("hoarderPlume", BeastKit.Curve(7, new Vector3(0.1f, 0.05f, -0.06f), new Vector3(0.18f, 0.2f, -0.1f), new Vector3(0.24f, 0.24f, -0.22f)), BeastKit.Taper(7, 0.025f, 0.004f), BeastKit.Taper(7, 0.006f, 0.002f), 4, Vector3.up), Mat.Cloth, new Color(0.62f, 0.12f, 0.1f), Vector3.zero);
            foreach (var arm in new[] { rig.ArmL, rig.ArmR })
                for (int i = 0; i < 2; i++)
                    Tinted(arm, "Ring", ItemKit.Torus(0.012f, 0.004f, 10, 4), Mat.Gold, HoarderGold, new Vector3(-0.018f + i * 0.028f, -0.71f, 0.012f), new Vector3(0f, 0f, 90f));
            var pouch = MeshKit.Pivot(rig.ArmR, "Pouch", new Vector3(0f, -0.79f, 0.05f), Vector3.zero);
            Tinted(pouch, "Pouch", BeastKit.Blob("hoarderPouch", new Vector3(0.09f, 0.11f, 0.08f), 12, 8, q => { q.x *= 1f + 0.2f * Mathf.Clamp01(-q.y / 0.11f); return q; }), Mat.Leather, new Color(0.38f, 0.26f, 0.14f), Vector3.zero);
            Tinted(pouch, "Pouch", BeastKit.Blob("hoarderPouchNeck", new Vector3(0.04f, 0.035f, 0.035f), 8, 5), Mat.Leather, new Color(0.36f, 0.24f, 0.13f), new Vector3(0f, 0.11f, 0f));
            Tinted(pouch, "Coin", BeastKit.Blob("hoarderCoin", new Vector3(0.02f, 0.003f, 0.02f), 10, 3), Mat.Gold, HoarderGold, new Vector3(0.03f, 0.15f, 0.01f), new Vector3(60f, 0f, 30f));

            rig.GlowRenderers = new[] { eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>() };
            rig.Rest = new HumanoidRig.Stance
            {
                Torso = new Vector3(18f, -5f, 3f),
                Head = new Vector3(-14f, 6f, -3f),
                ArmR = new Vector3(-22f, 0f, 8f),
                ArmL = new Vector3(-10f, 0f, -12f),
                LegR = new Vector3(-4f, 0f, 4f),
                LegL = new Vector3(4f, 0f, -4f),
            };
            rig.StrideLength = 1.3f;
        }
    }
}
