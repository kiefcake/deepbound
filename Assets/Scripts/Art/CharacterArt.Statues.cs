using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static readonly Vector3 GargoyleHump = new Vector3(0.24f, 0.2f, 0.17f);
        private static readonly Color GargoyleStone = new Color(0.5f, 0.5f, 0.54f), GargoyleDark = new Color(0.3f, 0.3f, 0.33f), GargoyleMoss = new Color(0.28f, 0.34f, 0.2f);

        private static void BatWing(Transform wing, float s, float span, string key, string mat, Color bone, Color skin)
        {
            var elbow = new Vector3(s * 0.27f, 0.2f, -0.03f) * span;
            var wrist = new Vector3(s * 0.55f, 0.36f, -0.06f) * span;
            var tips = new[] { new Vector3(s * 1.02f, 0.2f, -0.1f) * span, new Vector3(s * 0.92f, -0.22f, -0.09f) * span, new Vector3(s * 0.64f, -0.5f, -0.07f) * span, new Vector3(s * 0.3f, -0.56f, -0.04f) * span };
            var body = new Vector3(s * 0.05f, -0.4f, -0.02f) * span;
            BeastKit.Put(wing, "Spar", BeastKit.Sweep(key + "Arm" + s, BeastKit.Curve(7, Vector3.zero, elbow + new Vector3(0f, 0.04f, 0f), wrist), BeastKit.Taper(7, 0.045f * span, 0.024f * span), BeastKit.Taper(7, 0.04f * span, 0.022f * span), 7), mat, bone, Vector3.zero);
            BeastKit.Put(wing, "Spar", BeastKit.Egg(new Vector3(0.036f, 0.03f, 0.03f) * span, 7, 5), mat, bone, wrist);
            BeastKit.Put(wing, "Spar", BeastKit.Egg(new Vector3(0.034f, 0.028f, 0.03f) * span, 7, 5), mat, bone, elbow);
            BeastKit.Put(wing, "Thumb", BeastKit.Claw(0.11f * span, 0.017f * span, 70f, 0.7f, 5, 5), mat, bone * 0.8f, wrist, new Vector3(0f, 0f, -s * 25f));
            for (int k = 0; k < tips.Length; k++)
            {
                var mid = Vector3.Lerp(wrist, tips[k], 0.5f) + new Vector3(0f, 0.05f - k * 0.015f, -0.02f) * span;
                BeastKit.Put(wing, "Finger", BeastKit.Sweep(key + "Finger" + k + s, BeastKit.Curve(7, wrist, mid, tips[k]), BeastKit.Taper(7, 0.022f * span, 0.007f * span), BeastKit.Taper(7, 0.02f * span, 0.006f * span), 5), mat, bone, Vector3.zero);
                BeastKit.Put(wing, "FingerKnuckle", BeastKit.Egg(new Vector3(0.016f, 0.014f, 0.014f) * span, 6, 4), mat, bone, Vector3.Lerp(wrist, tips[k], 0.48f) + new Vector3(0f, 0.045f - k * 0.014f, -0.02f) * span);
            }
            Vector3 Inner(float u) => u < 0.2f ? Vector3.Lerp(Vector3.zero, elbow, u / 0.2f) : u < 0.4f ? Vector3.Lerp(elbow, wrist, (u - 0.2f) / 0.2f) : wrist;
            Vector3 Outer(float u)
            {
                var pts = new[] { body, tips[3], tips[2], tips[1], tips[0] };
                float f = Mathf.Clamp(u, 0f, 0.9999f) * 4f;
                int i = Mathf.FloorToInt(f);
                float frac = f - i;
                return Vector3.Lerp(Vector3.Lerp(pts[i], pts[i + 1], frac), wrist, 0.2f * Mathf.Sin(frac * Mathf.PI));
            }
            BeastKit.Put(wing, "Membrane", BeastKit.Patch(key + "Membrane" + s, 28, 6, (u, v) =>
            {
                var p = Vector3.Lerp(Inner(u), Outer(u), v);
                p.z -= 0.045f * span * Mathf.Sin(v * Mathf.PI) * Mathf.Sin(u * Mathf.PI);
                return p;
            }, 0.008f * span, new Vector3(0f, 0f, 0.4f)), mat, skin, Vector3.zero);
        }

        private static HumanoidRig BuildGargoyle(Transform root)
        {
            var visual = MeshKit.Pivot(root, "GargoyleVisual", Vector3.zero);
            var rig = visual.gameObject.AddComponent<HumanoidRig>();
            rig.GlowColor = new Color(1f, 0.3f, 0.12f);
            var stone = GargoyleStone;
            var dark = GargoyleDark;

            rig.Hips = MeshKit.Pivot(visual, "Hips", new Vector3(0f, 0.75f, 0f));
            BeastKit.Put(rig.Hips, "Pelvis", BeastKit.Blob("gargPelvis", new Vector3(0.22f, 0.13f, 0.16f), 12, 8, p => { p.z -= 0.03f * p.y / 0.13f; return p; }), Mat.Bone, stone, Vector3.zero);
            BeastKit.Put(rig.Hips, "Loin", BeastKit.Drape("gargLoin", new[] { new Vector2(0.2f, 0.02f), new Vector2(0.21f, -0.12f), new Vector2(0.2f, -0.26f) }, 0f, 80f, 3, 0.012f, 0.05f, 5, 0.75f, 0.012f, 8, 4), Mat.Bone, dark, new Vector3(0f, 0f, 0.02f));
            var tail = BeastKit.Curve(12, new Vector3(0f, 0.02f, -0.14f), new Vector3(0f, -0.2f, -0.4f), new Vector3(0.16f, -0.62f, -0.5f), new Vector3(0.34f, -0.72f, -0.2f));
            BeastKit.Put(rig.Hips, "Tail", BeastKit.Sweep("gargTail", tail, BeastKit.Taper(12, 0.07f, 0.014f, 0.8f), BeastKit.Taper(12, 0.062f, 0.012f, 0.8f), 7), Mat.Bone, stone, Vector3.zero);
            for (int k = 2; k < 10; k += 2)
                BeastKit.Put(rig.Hips, "TailRidge", BeastKit.Horn(0.06f - k * 0.004f, 0.018f, -25f, 0f, 0, 4, 3), Mat.Bone, dark, tail[k] + Vector3.up * 0.04f, new Vector3(-35f, 0f, 0f));

            rig.LegL = MeshKit.Pivot(rig.Hips, "LegL", new Vector3(-0.16f, 0f, 0f));
            rig.LegR = MeshKit.Pivot(rig.Hips, "LegR", new Vector3(0.16f, 0f, 0f));
            foreach (var leg in new[] { rig.LegL, rig.LegR })
            {
                float s = leg == rig.LegL ? -1f : 1f;
                var knee = new Vector3(s * 0.03f, -0.28f, 0.17f);
                var hock = new Vector3(s * 0.02f, -0.56f, -0.07f);
                var ball = new Vector3(0f, -0.7f, 0.06f);
                BeastKit.Put(leg, "Thigh", Muscle("gargThigh", new Vector3(0f, 0.02f, 0f), knee, new[] { 0.1f, 0.115f, 0.1f, 0.075f, 0.06f }, 0.9f, 0.3f), Mat.Bone, stone, Vector3.zero);
                BeastKit.Put(leg, "Knee", BeastKit.Egg(new Vector3(0.06f, 0.06f, 0.055f), 8, 6), Mat.Bone, stone, knee + new Vector3(0f, 0f, 0.015f));
                BeastKit.Put(leg, "Shin", Muscle("gargShin", knee, hock, new[] { 0.058f, 0.068f, 0.052f, 0.04f }, 0.9f, -0.4f), Mat.Bone, stone, Vector3.zero);
                BeastKit.Put(leg, "Hock", BeastKit.Egg(new Vector3(0.04f, 0.045f, 0.045f), 7, 5), Mat.Bone, stone, hock);
                BeastKit.Put(leg, "HockSpur", BeastKit.Horn(0.07f, 0.02f, 30f, 0f, 0, 5, 4), Mat.Bone, dark, hock + new Vector3(0f, 0f, -0.03f), new Vector3(-120f, 0f, 0f));
                BeastKit.Put(leg, "Instep", Muscle("gargInstep", hock, ball, new[] { 0.04f, 0.036f, 0.034f }, 0.8f, 0f), Mat.Bone, stone, Vector3.zero);
                BeastKit.Put(leg, "Foot", BeastKit.Blob("gargFoot", new Vector3(0.065f, 0.035f, 0.07f), 9, 6, p => { p.y = Mathf.Max(p.y, -0.022f); return p; }), Mat.Bone, stone, ball + new Vector3(0f, -0.015f, 0.03f));
                for (int t = 0; t < 3; t++)
                {
                    float a = (t - 1) * 24f;
                    var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                    var toe = ball + new Vector3(0f, -0.02f, 0.04f) + dir * 0.07f;
                    BeastKit.Put(leg, "Toe", BeastKit.Rod(ball + new Vector3(0f, -0.02f, 0.03f), toe, 0.022f, 0.017f, 6), Mat.Bone, stone, Vector3.zero);
                    BeastKit.Put(leg, "Claw", BeastKit.Claw(0.065f, 0.014f, 70f, 0.7f, 5, 5), Mat.Bone, dark, toe, new Vector3(90f, a, 0f));
                }
            }

            rig.Torso = MeshKit.Pivot(rig.Hips, "Torso", new Vector3(0f, 0.1f, 0f));
            BeastKit.Put(rig.Torso, "Belly", BeastKit.Blob("gargBelly", new Vector3(0.2f, 0.16f, 0.16f), 12, 8), Mat.Bone, stone, new Vector3(0f, 0.08f, 0.04f));
            BeastKit.Put(rig.Torso, "Chest", BeastKit.Blob("gargChest", new Vector3(0.3f, 0.24f, 0.21f), 16, 10, p =>
            {
                float y = p.y / 0.24f;
                p.x *= 0.82f + 0.22f * y;
                if (p.z > 0f) p.z *= 1f - 0.18f * Mathf.Exp(-p.x * p.x / 0.002f);
                return p;
            }), Mat.Bone, stone, new Vector3(0f, 0.34f, 0.05f), new Vector3(20f, 0f, 0f));
            foreach (float s in BothSides)
            {
                BeastKit.Put(rig.Torso, "Pec", BeastKit.Egg(new Vector3(0.12f, 0.08f, 0.06f), 9, 6), Mat.Bone, stone, new Vector3(s * 0.11f, 0.38f, 0.2f), new Vector3(15f, s * 18f, s * -10f));
                for (int k = 0; k < 3; k++)
                    BeastKit.Put(rig.Torso, "RibRidge", BeastKit.Sweep("gargRib" + k + s, BeastKit.Curve(6, new Vector3(s * 0.1f, 0.24f - k * 0.06f, 0.2f - k * 0.01f), new Vector3(s * 0.22f, 0.22f - k * 0.06f, 0.14f), new Vector3(s * 0.27f, 0.17f - k * 0.06f, 0.0f)), BeastKit.Fill(6, 0.016f), BeastKit.Fill(6, 0.011f), 5), Mat.Bone, stone * 0.94f, Vector3.zero);
                BeastKit.Put(rig.Torso, "Trapezius", Muscle("gargTrap" + s, new Vector3(s * 0.05f, 0.58f, -0.02f), new Vector3(s * 0.3f, 0.48f, 0.04f), new[] { 0.06f, 0.08f, 0.07f, 0.05f }, 0.75f, 0.2f), Mat.Bone, stone, Vector3.zero);
            }
            BeastKit.Put(rig.Torso, "Hump", BeastKit.Blob("gargHump", GargoyleHump, 12, 8, p => { p.x *= 1f - 0.2f * Mathf.Clamp01(p.y / GargoyleHump.y); return p; }), Mat.Bone, stone, new Vector3(0f, 0.5f, -0.1f));
            for (int k = 0; k < 7; k++)
            {
                float t = k / 6f;
                var at = new Vector3(0f, 0.68f - t * 0.6f, -0.24f + t * 0.06f - 0.06f * Mathf.Sin(t * Mathf.PI));
                BeastKit.Put(rig.Torso, "SpineRidge", BeastKit.Horn(0.11f - t * 0.05f, 0.03f - t * 0.01f, -40f, 0f, 2, 5, 5), Mat.Bone, dark, at, new Vector3(-50f - t * 25f, 0f, 0f));
            }
            for (int k = 0; k < 5; k++)
            {
                var c = new Vector3(Hash01(k * 7) * 0.4f - 0.2f, 0.2f + Hash01(k * 13) * 0.4f, 0f);
                var pts = new Vector3[4];
                for (int i = 0; i < 4; i++) pts[i] = new Vector3(c.x + (i - 1.5f) * 0.03f + (Hash01(k * 31 + i) - 0.5f) * 0.03f, c.y - i * 0.04f, 0f);
                for (int i = 0; i < 4; i++) pts[i].z = 0.25f - 1.6f * pts[i].x * pts[i].x + 0.04f * (pts[i].y - 0.34f);
                BeastKit.Put(rig.Torso, "Crack", BeastKit.Sweep("gargCrack" + k, pts, BeastKit.Fill(4, 0.004f), BeastKit.Fill(4, 0.003f), 4), Mat.Dark, Color.black, Vector3.zero);
            }
            var humpAt = new Vector3(0f, 0.5f, -0.1f);
            Vector3 OnHump(float lat, float lon, float lift)
            {
                var q = BeastKit.ShellPoint(GargoyleHump + Vector3.one * lift, lat, lon);
                q.x *= 1f - 0.2f * Mathf.Clamp01(q.y / GargoyleHump.y);
                return humpAt + q;
            }
            BeastKit.Put(rig.Torso, "Moss", BeastKit.Patch("gargMoss", 8, 6, (u, v) => OnHump(Mathf.Lerp(6f, 44f, v), Mathf.Lerp(196f, 246f, u) + 7f * Mathf.Sin(v * 5f), 0.004f + 0.007f * Mathf.Abs(Mathf.Sin(u * 9f) * Mathf.Sin(v * 7f))), 0.01f, humpAt), Mat.Cloth, GargoyleMoss, Vector3.zero);

            foreach (float s in BothSides)
            {
                var wing = MeshKit.Pivot(rig.Torso, s < 0 ? "WingL" : "WingR", new Vector3(s * 0.18f, 0.55f, -0.18f));
                BatWing(wing, s, 1.05f, "garg", Mat.Bone, stone, dark * 1.2f);
                wing.localRotation = Quaternion.Euler(0f, s * 20f, s * -25f);
            }

            rig.Head = MeshKit.Pivot(rig.Torso, "Head", new Vector3(0f, 0.62f, 0.22f));
            BeastKit.Put(rig.Head, "Skull", BeastKit.Blob("gargSkull", new Vector3(0.13f, 0.12f, 0.14f), 14, 10, p =>
            {
                if (p.y < 0f) p.x *= 1f - 0.25f * (-p.y / 0.12f);
                if (p.z > 0.04f && p.y > 0.02f) p.y += 0.03f * (p.z - 0.04f) / 0.1f;
                return p;
            }), Mat.Bone, stone, new Vector3(0f, 0.09f, -0.01f));
            BeastKit.Put(rig.Head, "Snout", BeastKit.Blob("gargSnout", new Vector3(0.085f, 0.065f, 0.12f), 12, 8, p => { p.x *= 1f - 0.3f * Mathf.Clamp01(p.z / 0.12f); return p; }), Mat.Bone, stone, new Vector3(0f, 0.04f, 0.15f), new Vector3(8f, 0f, 0f));
            BeastKit.Put(rig.Head, "Jaw", BeastKit.Blob("gargJaw", new Vector3(0.08f, 0.035f, 0.11f), 10, 6, p => { p.x *= 1f - 0.35f * Mathf.Clamp01(p.z / 0.11f); return p; }), Mat.Bone, stone * 0.92f, new Vector3(0f, -0.03f, 0.13f), new Vector3(14f, 0f, 0f));
            BeastKit.Put(rig.Head, "Maw", BeastKit.Egg(new Vector3(0.07f, 0.02f, 0.08f), 9, 5), Mat.Dark, new Color(0.06f, 0.02f, 0.02f), new Vector3(0f, 0.005f, 0.16f), new Vector3(10f, 0f, 0f));
            foreach (float s in BothSides)
            {
                BeastKit.Put(rig.Head, "Brow", BeastKit.Sweep("gargBrow" + s, BeastKit.Curve(6, new Vector3(s * 0.015f, 0.14f, 0.16f), new Vector3(s * 0.07f, 0.17f, 0.15f), new Vector3(s * 0.13f, 0.17f, 0.07f)), BeastKit.Taper(6, 0.03f, 0.016f), BeastKit.Taper(6, 0.022f, 0.012f), 6), Mat.Bone, stone, Vector3.zero);
                BeastKit.Put(rig.Head, "Socket", BeastKit.Egg(new Vector3(0.03f, 0.02f, 0.015f), 8, 5), Mat.Dark, Color.black, new Vector3(s * 0.062f, 0.12f, 0.145f), new Vector3(0f, s * 25f, s * -15f));
                BeastKit.Put(rig.Head, "Nostril", BeastKit.Egg(new Vector3(0.012f, 0.008f, 0.01f), 6, 4), Mat.Dark, Color.black, new Vector3(s * 0.03f, 0.08f, 0.265f));
                BeastKit.Put(rig.Head, "Horn", BeastKit.Horn(0.34f, 0.042f, 150f, s * 25f, 7, 8, 14), Mat.Bone, dark, new Vector3(s * 0.09f, 0.18f, -0.02f), new Vector3(-10f, s * 35f, s * -55f));
                BeastKit.Put(rig.Head, "Ear", BeastKit.Extrude("gargEar", new[] { new Vector2(0f, 0f), new Vector2(0.05f, 0.015f), new Vector2(0.14f, 0.09f), new Vector2(0.04f, 0.05f), new Vector2(0f, 0.04f) }, 0.014f, 0.004f), Mat.Bone, stone * 0.95f, new Vector3(s * 0.12f, 0.1f, -0.02f), new Vector3(0f, s < 0 ? 200f : -20f, 25f));
                BeastKit.Put(rig.Head, "Cheek", BeastKit.Egg(new Vector3(0.04f, 0.03f, 0.04f), 7, 5), Mat.Bone, stone, new Vector3(s * 0.08f, 0.05f, 0.1f));
                for (int k = 0; k < 2; k++)
                {
                    BeastKit.Put(rig.Head, "Fang", BeastKit.Claw(0.06f - k * 0.015f, 0.011f, -15f, 0.8f, 5, 4), Mat.Bone, new Color(0.75f, 0.74f, 0.7f), new Vector3(s * (0.05f - k * 0.02f), 0.02f, 0.23f - k * 0.025f), new Vector3(180f, 0f, 0f));
                    BeastKit.Put(rig.Head, "LowFang", BeastKit.Claw(0.045f - k * 0.01f, 0.01f, 15f, 0.8f, 5, 4), Mat.Bone, new Color(0.75f, 0.74f, 0.7f), new Vector3(s * (0.055f - k * 0.025f), -0.015f, 0.2f - k * 0.03f));
                }
            }
            var eyeL = BeastKit.Lit(rig.Head, "EyeL", BeastKit.Egg(new Vector3(0.022f, 0.014f, 0.01f), 8, 5), rig.GlowColor, new Vector3(-0.062f, 0.12f, 0.152f), new Vector3(0f, -25f, 15f));
            var eyeR = BeastKit.Lit(rig.Head, "EyeR", BeastKit.Egg(new Vector3(0.022f, 0.014f, 0.01f), 8, 5), rig.GlowColor, new Vector3(0.062f, 0.12f, 0.152f), new Vector3(0f, 25f, -15f));

            foreach (float s in BothSides)
            {
                var arm = MeshKit.Pivot(rig.Torso, s < 0 ? "ArmL" : "ArmR", new Vector3(s * 0.32f, 0.45f, 0.08f));
                BeastKit.Put(arm, "Shoulder", BeastKit.Egg(new Vector3(0.1f, 0.09f, 0.1f), 10, 7), Mat.Bone, stone, new Vector3(s * 0.01f, 0.01f, 0f));
                BeastKit.Put(arm, "Upper", Muscle("gargUpper", new Vector3(0f, -0.02f, 0f), new Vector3(0f, -0.38f, 0.01f), new[] { 0.085f, 0.09f, 0.075f, 0.06f }, 0.9f, 0.4f), Mat.Bone, stone, Vector3.zero);
                BeastKit.Put(arm, "Elbow", BeastKit.Egg(new Vector3(0.05f, 0.05f, 0.05f), 7, 5), Mat.Bone, stone, new Vector3(0f, -0.4f, -0.01f));
                BeastKit.Put(arm, "ElbowSpur", BeastKit.Horn(0.09f, 0.022f, 20f, 0f, 0, 5, 4), Mat.Bone, dark, new Vector3(0f, -0.4f, -0.04f), new Vector3(-150f, 0f, 0f));
                BeastKit.Put(arm, "Fore", Muscle("gargFore", new Vector3(0f, -0.41f, 0.01f), new Vector3(0f, -0.74f, 0.05f), new[] { 0.06f, 0.072f, 0.058f, 0.045f }, 0.85f, 0.3f), Mat.Bone, stone, Vector3.zero);
                BeastKit.Put(arm, "Hand", BeastKit.Blob("gargHand", new Vector3(0.055f, 0.05f, 0.045f), 9, 6), Mat.Bone, stone, new Vector3(0f, -0.78f, 0.06f));
                for (int f = 0; f < 3; f++)
                {
                    var root2 = new Vector3((f - 1) * 0.035f, -0.81f, 0.07f + (1 - Mathf.Abs(f - 1)) * 0.01f);
                    var tip = root2 + new Vector3((f - 1) * 0.015f, -0.07f, 0.035f);
                    BeastKit.Put(arm, "Finger", BeastKit.Sweep("gargFinger" + f, BeastKit.Curve(5, root2, root2 + new Vector3(0f, -0.04f, 0.03f), tip), BeastKit.Taper(5, 0.019f, 0.014f), BeastKit.Taper(5, 0.019f, 0.014f), 5), Mat.Bone, stone, Vector3.zero);
                    BeastKit.Put(arm, "Claw" + f, BeastKit.Claw(0.1f, 0.016f, 60f, 0.65f, 5, 5), Mat.Bone, dark, tip, new Vector3(160f, 0f, (f - 1) * 10f));
                }
                BeastKit.Put(arm, "Thumb", BeastKit.Claw(0.08f, 0.016f, 50f, 0.7f, 5, 4), Mat.Bone, dark, new Vector3(-s * 0.04f, -0.78f, 0.1f), new Vector3(150f, 0f, s * 30f));
                if (s < 0) rig.ArmL = arm; else rig.ArmR = arm;
            }
            rig.GlowRenderers = new[] { eyeL, eyeR };
            rig.StrideLength = 1.3f;
            return rig;
        }

        private static float Hash01(int i) => BeastKit.Hash(i * 977 + 13);

        private static HumanoidRig BuildMourner(Transform root)
        {
            var marble = new Color(0.92f, 0.94f, 1f);
            var shade = marble * 0.82f;
            shade.a = 1f;
            var visual = MeshKit.Pivot(root, "MournerVisual", Vector3.zero);
            visual.localScale = Vector3.one * 1.12f;
            var rig = visual.gameObject.AddComponent<HumanoidRig>();
            rig.GlowColor = new Color(0.55f, 0.75f, 1f);

            rig.Hips = MeshKit.Pivot(visual, "Hips", new Vector3(0f, 0.95f, 0f));
            BeastKit.Put(rig.Hips, "Robe", BeastKit.Drape("mournerRobe", new[] { new Vector2(0.17f, 0.14f), new Vector2(0.2f, -0.05f), new Vector2(0.27f, -0.45f), new Vector2(0.36f, -0.8f), new Vector2(0.44f, -0.95f) }, 0f, 360f, 11, 0.04f, 0f, 3, 0.88f, 0.012f, 40, 9), Mat.Marble, marble, Vector3.zero);
            BeastKit.Put(rig.Hips, "Girdle", BeastKit.Sweep("mournerGirdle", BeastKit.Ellipse(new Vector3(0f, 0.1f, 0f), new Vector3(0.18f, 0f, 0f), new Vector3(0f, 0f, 0.155f), 18), BeastKit.Fill(18, 0.014f), BeastKit.Fill(18, 0.01f), 5, Vector3.up, false, true), Mat.Marble, shade, Vector3.zero);
            BeastKit.Put(rig.Hips, "GirdleTail", BeastKit.Sweep("mournerGirdleTail", BeastKit.Curve(7, new Vector3(0.05f, 0.09f, 0.155f), new Vector3(0.07f, -0.15f, 0.2f), new Vector3(0.04f, -0.45f, 0.24f)), BeastKit.Taper(7, 0.018f, 0.012f), BeastKit.Taper(7, 0.008f, 0.006f), 5), Mat.Marble, shade, Vector3.zero);
            rig.LegL = MeshKit.Pivot(rig.Hips, "LegL", new Vector3(-0.1f, 0f, 0f));
            rig.LegR = MeshKit.Pivot(rig.Hips, "LegR", new Vector3(0.1f, 0f, 0f));
            foreach (var leg in new[] { rig.LegL, rig.LegR })
            {
                BeastKit.Put(leg, "Foot", BeastKit.Blob("mournerFoot", new Vector3(0.045f, 0.03f, 0.085f), 9, 6, p => { p.y = Mathf.Max(p.y, -0.02f); p.x *= 1f - 0.25f * Mathf.Clamp01(-p.z / 0.085f); return p; }), Mat.Marble, marble, new Vector3(0f, -0.925f, 0.2f));
                for (int t = 0; t < 4; t++)
                    BeastKit.Put(leg, "Toe", BeastKit.Egg(new Vector3(0.011f, 0.01f, 0.014f), 6, 4), Mat.Marble, marble, new Vector3((t - 1.5f) * 0.02f, -0.93f, 0.28f - Mathf.Abs(t - 1.2f) * 0.008f));
            }

            rig.Torso = MeshKit.Pivot(rig.Hips, "Torso", new Vector3(0f, 0.12f, 0f));
            BeastKit.Put(rig.Torso, "Chest", BeastKit.Blob("mournerChest", new Vector3(0.18f, 0.27f, 0.12f), 14, 10, p =>
            {
                float y = p.y / 0.27f;
                p.x *= 0.8f + 0.2f * Mathf.Clamp01(y + 0.4f);
                if (y < -0.5f) p.x *= 0.85f;
                return p;
            }), Mat.Marble, marble, new Vector3(0f, 0.3f, 0f));
            BeastKit.Put(rig.Torso, "Bodice", BeastKit.Drape("mournerBodice", new[] { new Vector2(0.11f, 0.58f), new Vector2(0.19f, 0.46f), new Vector2(0.2f, 0.24f), new Vector2(0.18f, 0.04f) }, 0f, 360f, 14, 0.012f, 0f, 9, 0.68f, 0.008f, 32, 6), Mat.Marble, marble, Vector3.zero);
            BeastKit.Put(rig.Torso, "Shawl", BeastKit.Drape("mournerShawl", new[] { new Vector2(0.12f, 0.64f), new Vector2(0.21f, 0.56f), new Vector2(0.26f, 0.42f), new Vector2(0.27f, 0.22f) }, 180f, 240f, 9, 0.022f, 0.05f, 4, 0.78f, 0.01f, 28, 6), Mat.Marble, shade, Vector3.zero);

            foreach (float s in BothSides)
            {
                var wing = MeshKit.Pivot(rig.Torso, s < 0 ? "WingL" : "WingR", new Vector3(s * 0.12f, 0.48f, -0.14f));
                var arc = BeastKit.Curve(10, Vector3.zero, new Vector3(s * 0.2f, 0.28f, -0.04f), new Vector3(s * 0.38f, 0.24f, -0.08f), new Vector3(s * 0.42f, -0.1f, -0.12f));
                BeastKit.Put(wing, "WingBone", BeastKit.Sweep("mournerWingBone" + s, arc, BeastKit.Taper(10, 0.05f, 0.03f), BeastKit.Taper(10, 0.035f, 0.022f), 6), Mat.Marble, marble, Vector3.zero);
                for (int row = 0; row < 3; row++)
                {
                    int count = 7 - row;
                    for (int i = 0; i < count; i++)
                    {
                        float t = (i + 0.5f) / count;
                        var at = BeastKit.Sample(new[] { new Vector2(arc[2].x, arc[2].y), new Vector2(arc[5].x, arc[5].y), new Vector2(arc[9].x, arc[9].y) }, t);
                        float len = (0.32f + 0.5f * t) * (1f - row * 0.32f);
                        var feather = BeastKit.Extrude("mournerFeather" + row, new[] { new Vector2(0f, 0f), new Vector2(0.03f, -0.1f), new Vector2(0.034f, -0.55f), new Vector2(0.015f, -0.9f), new Vector2(0f, -1f), new Vector2(-0.02f, -0.85f), new Vector2(-0.03f, -0.5f), new Vector2(-0.025f, -0.1f) }, 0.012f, 0.004f);
                        BeastKit.Put(wing, "Feather" + i, feather, Mat.Marble, row == 0 ? marble : Color.Lerp(marble, shade, row * 0.5f), new Vector3(at.x, at.y + 0.01f, -0.06f - row * 0.025f - t * 0.03f), new Vector3(-6f - row * 3f, s * (8f + row * 4f), s * (6f + t * 28f - row * 6f)), new Vector3(1.4f - row * 0.2f, len, 1f));
                    }
                }
                wing.localRotation = Quaternion.Euler(0f, s * 25f, 0f);
            }

            rig.Head = MeshKit.Pivot(rig.Torso, "Head", new Vector3(0f, 0.66f, 0.02f));
            BeastKit.Put(rig.Head, "Neck", BeastKit.Rod(new Vector3(0f, -0.08f, -0.01f), new Vector3(0f, 0.04f, 0f), 0.05f, 0.045f, 8, false), Mat.Marble, marble, Vector3.zero);
            BeastKit.Put(rig.Head, "Face", BeastKit.Blob("mournerFace", new Vector3(0.105f, 0.135f, 0.12f), 14, 10, p =>
            {
                if (p.y < 0f) p.x *= 1f - 0.3f * (-p.y / 0.135f);
                if (p.z > 0.06f && Mathf.Abs(p.y - 0.02f) < 0.03f) p.z -= 0.012f * (1f - Mathf.Abs(p.y - 0.02f) / 0.03f) * Mathf.Clamp01(Mathf.Abs(p.x) / 0.03f);
                return p;
            }), Mat.Marble, marble, new Vector3(0f, 0.1f, 0f), new Vector3(18f, 0f, 0f));
            BeastKit.Put(rig.Head, "Nose", BeastKit.Blob("mournerNose", new Vector3(0.016f, 0.035f, 0.02f), 7, 5, p => { p.z += 0.4f * Mathf.Max(0f, -p.y) * 0.4f; return p; }), Mat.Marble, marble, new Vector3(0f, 0.09f, 0.12f), new Vector3(18f, 0f, 0f));
            BeastKit.Put(rig.Head, "Lips", BeastKit.Egg(new Vector3(0.026f, 0.009f, 0.012f), 7, 4), Mat.Marble, shade, new Vector3(0f, 0.035f, 0.105f), new Vector3(18f, 0f, 0f));
            foreach (float s in BothSides)
                BeastKit.Put(rig.Head, "Lid", BeastKit.Shell("mournerLid", new Vector3(0.024f, 0.014f, 0.014f), -10f, 70f, -90f, 90f, 0.003f, 8, 3), Mat.Marble, marble, new Vector3(s * 0.04f, 0.115f, 0.1f), new Vector3(40f, s * 18f, 0f));
            BeastKit.Put(rig.Head, "Veil", BeastKit.Drape("mournerVeil", new[] { new Vector2(0.02f, 0.27f), new Vector2(0.11f, 0.24f), new Vector2(0.145f, 0.14f), new Vector2(0.15f, 0.0f), new Vector2(0.17f, -0.14f), new Vector2(0.22f, -0.3f) }, 180f, 250f, 9, 0.016f, 0.03f, 8, 1f, 0.008f, 26, 8), Mat.Marble, shade, new Vector3(0f, 0f, -0.015f));
            var leaf = BeastKit.Extrude("mournerLeaf", new[] { new Vector2(0f, 0f), new Vector2(0.012f, 0.012f), new Vector2(0.01f, 0.03f), new Vector2(0f, 0.042f), new Vector2(-0.01f, 0.03f), new Vector2(-0.012f, 0.012f) }, 0.004f, 0.0015f);
            BeastKit.Put(rig.Head, "Wreath", BeastKit.Sweep("mournerWreath", BeastKit.Ellipse(Vector3.zero, new Vector3(0.13f, 0f, 0f), new Vector3(0f, 0f, 0.135f), 18), BeastKit.Fill(18, 0.008f), BeastKit.Fill(18, 0.008f), 5, Vector3.up, false, true), Mat.Marble, shade, new Vector3(0f, 0.2f, -0.01f), new Vector3(-12f, 0f, 0f));
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Sin(a) * 0.135f, 0.2f + Mathf.Cos(a) * 0.028f, Mathf.Cos(a) * 0.14f - 0.01f);
                BeastKit.Put(rig.Head, "Wreath", leaf, Mat.Marble, marble, at, new Vector3(-12f - 60f * Mathf.Cos(a), i * 22.5f, (i % 2 == 0 ? 35f : -35f)));
            }
            var tearL = BeastKit.Lit(rig.Head, "TearL", BeastKit.Sweep("mournerTear-1", BeastKit.Curve(5, new Vector3(-0.045f, 0.1f, 0.112f), new Vector3(-0.05f, 0.06f, 0.118f), new Vector3(-0.044f, 0.01f, 0.105f)), BeastKit.Taper(5, 0.005f, 0.003f), BeastKit.Taper(5, 0.004f, 0.0025f), 4), rig.GlowColor, Vector3.zero);
            var tearR = BeastKit.Lit(rig.Head, "TearR", BeastKit.Sweep("mournerTear1", BeastKit.Curve(5, new Vector3(0.045f, 0.1f, 0.112f), new Vector3(0.05f, 0.06f, 0.118f), new Vector3(0.044f, 0.01f, 0.105f)), BeastKit.Taper(5, 0.005f, 0.003f), BeastKit.Taper(5, 0.004f, 0.0025f), 4), rig.GlowColor, Vector3.zero);

            foreach (float s in BothSides)
            {
                var arm = MeshKit.Pivot(rig.Torso, s < 0 ? "ArmL" : "ArmR", new Vector3(s * 0.22f, 0.5f, 0f));
                BeastKit.Put(arm, "Sleeve", BeastKit.Drape("mournerSleeve", new[] { new Vector2(0.06f, 0.02f), new Vector2(0.065f, -0.2f), new Vector2(0.085f, -0.42f), new Vector2(0.11f, -0.56f) }, 0f, 360f, 6, 0.012f, 0.025f, 2, 1f, 0.008f, 16, 6), Mat.Marble, marble, Vector3.zero);
                BeastKit.Put(arm, "Wrist", BeastKit.Rod(new Vector3(0f, -0.48f, 0f), new Vector3(0f, -0.6f, 0.01f), 0.026f, 0.022f, 7), Mat.Marble, marble, Vector3.zero);
                BeastKit.Put(arm, "Hand", BeastKit.Blob("mournerHand", new Vector3(0.022f, 0.04f, 0.035f), 8, 6), Mat.Marble, marble, new Vector3(0f, -0.63f, 0.015f));
                for (int f = 0; f < 4; f++)
                {
                    var k = new Vector3(s * 0.004f, -0.665f, 0.035f - f * 0.017f);
                    BeastKit.Put(arm, "Finger", BeastKit.Sweep("mournerFinger" + f, BeastKit.Curve(4, k, k + new Vector3(0f, -0.03f, 0.008f), k + new Vector3(-s * 0.006f, -0.055f, 0.02f)), BeastKit.Taper(4, 0.009f, 0.006f), BeastKit.Taper(4, 0.009f, 0.006f), 5), Mat.Marble, marble, Vector3.zero);
                }
                if (s < 0) rig.ArmL = arm; else rig.ArmR = arm;
            }
            SetGem(rig.Torso, new Vector3(-0.06f, 0.4f, 0.148f), new Vector3(-0.25f, 0.1f, 1f), 0.05f, new Color(0.55f, 0.8f, 1f), shade);
            rig.GlowRenderers = new[] { tearL, tearR };
            rig.StrideLength = 1.1f;
            return rig;
        }

        private static HumanoidRig BuildMimic(Transform root)
        {
            var visual = MeshKit.Pivot(root, "MimicVisual", Vector3.zero);
            var rig = visual.gameObject.AddComponent<HumanoidRig>();
            rig.GlowColor = new Color(1f, 0.55f, 0.2f);
            rig.Hips = MeshKit.Pivot(visual, "Hips", new Vector3(0f, 0.55f, 0f));
            rig.Torso = MeshKit.Pivot(rig.Hips, "Torso", Vector3.zero);
            var flesh = new Color(0.55f, 0.2f, 0.22f);
            var chitin = new Color(0.3f, 0.22f, 0.2f);
            var tooth = new Color(0.86f, 0.82f, 0.68f);

            rig.LegL = MeshKit.Pivot(rig.Hips, "LegL", new Vector3(-0.4f, 0f, 0f));
            rig.LegR = MeshKit.Pivot(rig.Hips, "LegR", new Vector3(0.4f, 0f, 0f));
            foreach (var leg in new[] { rig.LegL, rig.LegR })
            {
                float s = leg == rig.LegL ? -1f : 1f;
                foreach (float z in new[] { -0.25f, 0.25f })
                {
                    string k = "mimic" + s + z;
                    var hip = new Vector3(0f, 0.12f, z);
                    var knee = new Vector3(s * 0.3f, 0.26f, z * 1.5f);
                    var ankle = new Vector3(s * 0.4f, -0.22f, z * 1.8f);
                    var foot = new Vector3(s * 0.42f, -0.53f, z * 1.9f);
                    BeastKit.Put(leg, "Thigh", BeastKit.Blob("mimicCoxa", new Vector3(0.075f, 0.07f, 0.075f), 9, 6), Mat.Leather, flesh, hip + new Vector3(s * 0.03f, 0f, 0f));
                    var femur = BeastKit.Curve(8, hip, Vector3.Lerp(hip, knee, 0.5f) + Vector3.up * 0.06f, knee);
                    BeastKit.Put(leg, "Thigh", BeastKit.Sweep(k + "Femur", femur, BeastKit.Taper(8, 0.085f, 0.06f), BeastKit.Taper(8, 0.095f, 0.068f), 8), Mat.Bone, chitin, Vector3.zero);
                    for (int p = 1; p < 7; p += 2)
                        BeastKit.Put(leg, "Plate", BeastKit.Shell("mimicPlate", new Vector3(0.07f, 0.04f, 0.07f), 10f, 90f, -180f, 180f, 0.006f, 10, 3), Mat.Bone, chitin * 1.15f, femur[p] + Vector3.up * 0.035f, Quaternion.FromToRotation(Vector3.right, (femur[p + 1] - femur[p - 1]).normalized * s).eulerAngles);
                    BeastKit.Put(leg, "Knee", BeastKit.Egg(new Vector3(0.074f, 0.07f, 0.07f), 9, 6), Mat.Bone, chitin * 0.85f, knee);
                    BeastKit.Put(leg, "KneeSpike", BeastKit.Horn(0.11f, 0.02f, -30f, 0f, 2, 5, 5), Mat.Bone, tooth * 0.6f, knee + Vector3.up * 0.03f, new Vector3(0f, 0f, -s * 20f));
                    var tibia = BeastKit.Curve(8, knee, Vector3.Lerp(knee, ankle, 0.5f) + new Vector3(s * 0.04f, 0f, 0f), ankle);
                    BeastKit.Put(leg, "Shin", BeastKit.Sweep(k + "Tibia", tibia, BeastKit.Taper(8, 0.064f, 0.04f), BeastKit.Taper(8, 0.07f, 0.044f), 8), Mat.Bone, chitin, Vector3.zero);
                    for (int b = 2; b < 7; b += 2)
                        BeastKit.Put(leg, "ShinBand", BeastKit.Sweep(k + "Band" + b, BeastKit.Ellipse(tibia[b], Vector3.forward * 0.064f, Vector3.Cross(Vector3.forward, (tibia[b + 1] - tibia[b - 1]).normalized).normalized * 0.068f, 12), BeastKit.Fill(12, 0.008f), BeastKit.Fill(12, 0.008f), 4, null, false, true), Mat.Bone, chitin * 0.75f, Vector3.zero);
                    BeastKit.Put(leg, "Heel", BeastKit.Egg(new Vector3(0.036f, 0.034f, 0.036f), 7, 5), Mat.Bone, chitin * 0.85f, ankle);
                    BeastKit.Put(leg, "Claw", BeastKit.Claw(0.3f, 0.034f, -30f, 0.75f, 6, 7), Mat.Bone, tooth * 0.65f, ankle, new Vector3(180f, 0f, s * 8f));
                    BeastKit.Put(leg, "Claw", BeastKit.Claw(0.08f, 0.016f, 40f, 0.7f, 5, 4), Mat.Bone, tooth * 0.6f, Vector3.Lerp(ankle, foot, 0.5f), new Vector3(150f, 0f, s * 40f));
                }
                BeastKit.Put(leg, "Root", BeastKit.Blob("mimicRoot" + s, new Vector3(0.12f, 0.06f, 0.36f), 10, 6), Mat.Leather, flesh * 0.85f, new Vector3(s * 0.02f, 0.13f, 0f));
            }

            var wood = PropKit.Oak;
            var iron = PropKit.DarkIron;
            var body = new Vector3(1.1f, 0.48f, 0.7f);
            var mid = new Vector3(0f, 0.36f, 0f);
            PropKit.Block(rig.Torso, "Plinth", new Vector3(1.16f, 0.06f, 0.76f), Mat.Wood, PropKit.DarkOak, new Vector3(0f, 0.08f, 0f), default, 0.014f);
            PropKit.Block(rig.Torso, "PlinthStep", new Vector3(1.13f, 0.025f, 0.73f), Mat.Wood, PropKit.DarkOak * 1.1f, new Vector3(0f, 0.122f, 0f), default, 0.008f);
            PropKit.PlankWalls(rig.Torso, mid, body, 3, wood, 3);
            PropKit.CornerGuards(rig.Torso, mid, body + new Vector3(0.012f, 0f, 0.012f), 0.075f, iron, 2);
            foreach (float x in new[] { -0.33f, 0.33f })
                foreach (float z in new[] { -1f, 1f })
                    PropKit.Strap(rig.Torso, "Band", new Vector3(x, 0.125f, z * 0.358f), new Vector3(x, 0.598f, z * 0.358f), new Vector3(0f, 0f, z), 0.07f, 0.012f, iron, 3);
            foreach (float x in new[] { -1f, 1f })
            {
                PropKit.Strap(rig.Torso, "SideBand", new Vector3(x * 0.558f, 0.47f, -0.27f), new Vector3(x * 0.558f, 0.47f, 0.27f), new Vector3(x, 0f, 0f), 0.06f, 0.01f, iron, 3);
                PropKit.RingPull(rig.Torso, "Handle", new Vector3(x * 0.566f, 0.5f, 0f), new Vector3(x, 0f, 0f), 0.075f, iron);
            }
            PropKit.LockPlate(rig.Torso, "Lock", new Vector3(0f, 0.47f, 0.362f), Vector3.forward, Vector3.up, 0.15f, PropKit.Brass);
            BeastKit.Put(rig.Torso, "Maw", BeastKit.Blob("mimicGullet", new Vector3(0.5f, 0.16f, 0.3f), 12, 6, p => { p.y = Mathf.Min(p.y, 0.05f); return p; }), Mat.Dark, new Color(0.08f, 0.01f, 0.02f), new Vector3(0f, 0.55f, 0f));
            BeastKit.Put(rig.Torso, "Gums", BeastKit.Sweep("mimicGums", BeastKit.Ellipse(new Vector3(0f, 0.585f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(0f, 0f, 0.31f), 20), BeastKit.Fill(20, 0.03f), BeastKit.Fill(20, 0.018f), 6, Vector3.up, false, true), Mat.Leather, flesh, Vector3.zero);
            for (int i = 0; i < 9; i++)
            {
                float x = -0.44f + i * 0.11f;
                float h = 0.08f + 0.04f * Hash01(i * 5);
                BeastKit.Put(rig.Torso, "LowerTooth" + i, BeastKit.Claw(h, 0.022f, 18f, 0.6f, 5, 4), Mat.Bone, tooth, new Vector3(x, 0.59f, 0.3f), new Vector3(0f, 0f, (Hash01(i * 3) - 0.5f) * 20f));
                if (i % 2 == 0)
                    BeastKit.Put(rig.Torso, "LowerTooth" + i, BeastKit.Claw(h * 0.8f, 0.018f, -18f, 0.6f, 5, 4), Mat.Bone, tooth * 0.95f, new Vector3(x + 0.05f, 0.59f, -0.3f));
            }
            foreach (float x in new[] { -1f, 1f })
                for (int i = 0; i < 4; i++)
                    BeastKit.Put(rig.Torso, "SideTooth", BeastKit.Claw(0.07f, 0.018f, 0f, 0.6f, 5, 4), Mat.Bone, tooth, new Vector3(x * 0.5f, 0.59f, -0.21f + i * 0.14f));
            var tongue = BeastKit.Curve(12, new Vector3(0f, 0.52f, -0.15f), new Vector3(0f, 0.7f, 0.15f), new Vector3(0.03f, 0.66f, 0.42f), new Vector3(0.06f, 0.42f, 0.5f), new Vector3(0.02f, 0.22f, 0.56f));
            BeastKit.Put(rig.Torso, "Tongue", BeastKit.Sweep("mimicTongue", tongue, BeastKit.Taper(12, 0.08f, 0.025f, 0.8f), BeastKit.Taper(12, 0.03f, 0.012f), 8, Vector3.up), Mat.Leather, flesh * 1.15f, Vector3.zero);
            WeakPoint.Add(rig.Torso, new Vector3(0f, 0.6f, 0.02f), 0.13f, new Color(0.9f, 0.25f, 0.3f)).GetComponent<MeshFilter>().sharedMesh = BeastKit.Blob("mimicThroatEye", new Vector3(0.05f, 0.042f, 0.036f), 12, 8, p => { if (p.z > 0.02f) p.y *= 1f - 0.3f * (p.z - 0.02f) / 0.016f; return p; });
            foreach (float y in new[] { 0.04f, -0.04f })
                BeastKit.Put(rig.Torso, "ThroatLid", BeastKit.Shell("mimicThroatLid", new Vector3(0.056f, 0.048f, 0.042f), 20f, 90f, -180f, 180f, 0.006f, 14, 4), Mat.Leather, new Color(0.3f, 0.08f, 0.08f), new Vector3(0f, 0.6f, 0.02f), new Vector3(y > 0f ? -18f : 198f, 0f, 0f));

            rig.Head = MeshKit.Pivot(rig.Torso, "Lid", new Vector3(0f, 0.6f, -0.36f));
            var lid = MeshKit.Pivot(rig.Head, "LidGape", Vector3.zero, new Vector3(-16f, 0f, 0f));
            PropKit.ArchLid(lid, 1.12f, 0.72f, 0.05f, 0.185f, wood, iron, new[] { -0.33f, 0.33f }, 5, 11);
            PropKit.Put(lid, "Hasp", PropKit.Bevel(new Vector3(0.065f, 0.13f, 0.012f), 0.004f), Mat.Gold, PropKit.Brass, new Vector3(0f, -0.035f, 0.734f));
            BeastKit.Put(lid, "Palate", BeastKit.Blob("mimicPalate", new Vector3(0.5f, 0.1f, 0.32f), 12, 6, p => { p.y = Mathf.Max(p.y, -0.02f); return p; }), Mat.Leather, flesh * 0.7f, new Vector3(0f, 0.04f, 0.36f));
            for (int i = 0; i < 9; i++)
            {
                float x = -0.44f + i * 0.11f;
                BeastKit.Put(lid, "UpperTooth" + i, BeastKit.Claw(0.1f + 0.05f * Hash01(i * 11), 0.024f, -18f, 0.6f, 5, 4), Mat.Bone, tooth, new Vector3(x + 0.055f, 0.005f, 0.68f), new Vector3(180f, 0f, (Hash01(i * 7) - 0.5f) * 20f));
            }
            foreach (float x in new[] { -1f, 1f })
                for (int i = 0; i < 4; i++)
                    BeastKit.Put(lid, "UpperTooth", BeastKit.Claw(0.08f, 0.02f, 0f, 0.6f, 5, 4), Mat.Bone, tooth, new Vector3(x * 0.52f, 0.005f, 0.14f + i * 0.14f), new Vector3(180f, 0f, 0f));
            var glows = new System.Collections.Generic.List<Renderer>();
            var eyeMesh = BeastKit.Egg(new Vector3(0.045f, 0.035f, 0.035f), 9, 6);
            var smallEye = BeastKit.Egg(new Vector3(0.022f, 0.018f, 0.018f), 7, 5);
            glows.Add(BeastKit.Lit(lid, "EyeL", eyeMesh, rig.GlowColor, new Vector3(-0.2f, -0.02f, 0.32f)));
            glows.Add(BeastKit.Lit(lid, "EyeR", eyeMesh, rig.GlowColor, new Vector3(0.2f, -0.02f, 0.32f)));
            foreach (var at in new[] { new Vector3(-0.34f, -0.01f, 0.2f), new Vector3(0.32f, -0.01f, 0.48f), new Vector3(0.02f, -0.015f, 0.18f) })
                glows.Add(BeastKit.Lit(lid, "Eye", smallEye, rig.GlowColor, at));
            foreach (float x in new[] { -0.2f, 0.2f })
                BeastKit.Put(lid, "EyeLid", BeastKit.Shell("mimicLid", new Vector3(0.055f, 0.045f, 0.045f), -90f, 10f, -180f, 180f, 0.006f, 12, 4), Mat.Leather, flesh * 0.6f, new Vector3(x, -0.015f, 0.32f));
            rig.ArmL = MeshKit.Pivot(rig.Torso, "ArmL", new Vector3(-0.5f, 0.3f, 0f));
            rig.ArmR = MeshKit.Pivot(rig.Torso, "ArmR", new Vector3(0.5f, 0.3f, 0f));
            foreach (var arm in new[] { rig.ArmL, rig.ArmR })
            {
                float s = arm == rig.ArmL ? -1f : 1f;
                var shoulder = new Vector3(0f, -0.05f, 0.3f);
                var elbow = new Vector3(s * 0.12f, 0.02f, 0.52f);
                var wrist = new Vector3(s * 0.05f, 0.04f, 0.72f);
                BeastKit.Put(arm, "Pincer", BeastKit.Blob("mimicPincerRoot", new Vector3(0.06f, 0.055f, 0.06f), 8, 6), Mat.Leather, flesh, shoulder);
                BeastKit.Put(arm, "Pincer", BeastKit.Sweep("mimicArm" + s, BeastKit.Curve(7, shoulder, Vector3.Lerp(shoulder, elbow, 0.5f) + Vector3.up * 0.04f, elbow), BeastKit.Taper(7, 0.045f, 0.038f), BeastKit.Taper(7, 0.05f, 0.042f), 7), Mat.Bone, chitin, Vector3.zero);
                BeastKit.Put(arm, "Pincer", BeastKit.Egg(new Vector3(0.045f, 0.045f, 0.045f), 8, 6), Mat.Bone, chitin * 0.85f, elbow);
                BeastKit.Put(arm, "Pincer", BeastKit.Blob("mimicPalm", new Vector3(0.055f, 0.045f, 0.09f), 10, 7, p => { p.z += 0.02f * Mathf.Clamp01(p.z / 0.09f); return p; }), Mat.Bone, chitin, wrist);
                BeastKit.Put(arm, "PincerFinger", BeastKit.Claw(0.16f, 0.03f, 35f, 0.7f, 6, 6), Mat.Bone, tooth * 0.65f, wrist + new Vector3(0f, 0.02f, 0.07f), new Vector3(80f, 0f, 0f));
                BeastKit.Put(arm, "PincerFinger", BeastKit.Claw(0.13f, 0.024f, 40f, 0.7f, 6, 6), Mat.Bone, tooth * 0.6f, wrist + new Vector3(0f, -0.02f, 0.07f), new Vector3(100f, 0f, 180f));
            }
            rig.GlowRenderers = glows.ToArray();
            rig.StrideLength = 0.7f;
            return rig;
        }

        private static Mesh Branch(string key, Vector3 a, Vector3 b, Vector3 bend, float r0, float r1, int seed)
        {
            var mid = Vector3.Lerp(a, b, 0.5f) + bend;
            var pts = BeastKit.Curve(8, a, mid + new Vector3(Hash01(seed) - 0.5f, 0f, Hash01(seed + 1) - 0.5f) * 0.03f, b);
            var r = BeastKit.Taper(8, r0, r1, 0.9f);
            for (int i = 0; i < r.Length; i++) r[i] *= 1f + 0.12f * Mathf.Sin(i * 2.3f + seed);
            return BeastKit.Sweep("branch" + key, pts, r, BeastKit.Scale(r, 0.88f), 6);
        }

        private static HumanoidRig BuildEntling(Transform root)
        {
            var bark = new Color(0.5f, 0.37f, 0.25f);
            var moss = new Color(0.32f, 0.48f, 0.18f);
            var sapGlow = new Color(1f, 0.6f, 0.15f);
            var visual = MeshKit.Pivot(root, "EntlingVisual", Vector3.zero);
            var rig = visual.gameObject.AddComponent<HumanoidRig>();
            rig.GlowColor = new Color(1f, 0.7f, 0.2f);

            rig.Hips = MeshKit.Pivot(visual, "Hips", new Vector3(0f, 0.55f, 0f));
            rig.LegL = MeshKit.Pivot(rig.Hips, "LegL", new Vector3(-0.13f, 0f, 0f));
            rig.LegR = MeshKit.Pivot(rig.Hips, "LegR", new Vector3(0.13f, 0f, 0f));
            foreach (var leg in new[] { rig.LegL, rig.LegR })
            {
                float s = leg == rig.LegL ? -1f : 1f;
                BeastKit.Put(leg, "Root", Branch("entLeg" + s, new Vector3(0f, 0.04f, 0f), new Vector3(s * 0.03f, -0.48f, 0.02f), new Vector3(s * 0.03f, 0f, 0.04f), 0.08f, 0.05f, 3), Mat.Wood, bark, Vector3.zero);
                BeastKit.Put(leg, "Strand", Branch("entStrand" + s, new Vector3(s * 0.03f, -0.02f, -0.03f), new Vector3(s * 0.06f, -0.46f, -0.04f), new Vector3(s * 0.04f, 0f, -0.02f), 0.035f, 0.022f, 7), Mat.Wood, bark * 0.85f, Vector3.zero);
                for (int t = -1; t <= 1; t++)
                {
                    var dir = Quaternion.Euler(0f, t * 32f, 0f) * new Vector3(0f, 0f, 1f);
                    BeastKit.Put(leg, "Toe", Branch("entToe" + s + t, new Vector3(s * 0.03f, -0.46f, 0.02f), new Vector3(s * 0.03f, -0.545f, 0.02f) + dir * 0.2f, new Vector3(0f, 0.03f, 0f), 0.034f, 0.008f, 11 + t), Mat.Wood, bark * 0.9f, Vector3.zero);
                }
                BeastKit.Put(leg, "Toe", Branch("entHeel" + s, new Vector3(s * 0.03f, -0.46f, 0f), new Vector3(s * 0.04f, -0.545f, -0.15f), new Vector3(0f, 0.02f, 0f), 0.03f, 0.008f, 17), Mat.Wood, bark * 0.85f, Vector3.zero);
            }

            rig.Torso = MeshKit.Pivot(rig.Hips, "Torso", new Vector3(0f, 0.02f, 0f));
            BeastKit.Put(rig.Torso, "Trunk", BeastKit.Blob("entTrunk", new Vector3(0.24f, 0.36f, 0.2f), 16, 10, p =>
            {
                float y = p.y / 0.36f;
                float a = Mathf.Atan2(p.x, p.z);
                float flute = 1f + 0.08f * Mathf.Sin(a * 7f + y * 2f) + 0.04f * Mathf.Sin(a * 13f - y * 5f);
                float taper = Mathf.Lerp(1.05f, 0.55f, Mathf.Clamp01((y + 0.2f) / 1.2f));
                p.x *= flute * taper;
                p.z *= flute * taper;
                return p;
            }), Mat.Wood, bark, new Vector3(0f, 0.32f, 0.02f), new Vector3(12f, 0f, 0f));
            for (int i = 0; i < 6; i++)
            {
                float a = (i * 60f + 15f) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                BeastKit.Put(rig.Torso, "Ridge" + i, Branch("entRidge" + i, dir * 0.2f + Vector3.up * 0.06f, dir * 0.13f + new Vector3(0f, 0.6f, 0.12f), dir * 0.04f, 0.022f, 0.01f, i * 5), Mat.Wood, bark * 0.7f, Vector3.zero);
            }
            BeastKit.Put(rig.Torso, "Hollow", BeastKit.Egg(new Vector3(0.06f, 0.08f, 0.03f), 9, 6), Mat.Dark, new Color(0.08f, 0.04f, 0.02f), new Vector3(0f, 0.3f, 0.215f), new Vector3(12f, 0f, 0f));
            BeastKit.Put(rig.Torso, "HollowLip", BeastKit.Sweep("entHollowLip", BeastKit.Ellipse(Vector3.zero, new Vector3(0.065f, 0f, 0f), new Vector3(0f, 0.085f, 0f), 14), BeastKit.Fill(14, 0.016f), BeastKit.Fill(14, 0.012f), 5, Vector3.forward, false, true), Mat.Wood, bark * 0.8f, new Vector3(0f, 0.3f, 0.218f), new Vector3(12f, 0f, 0f));
            BeastKit.Put(rig.Torso, "Moss", BeastKit.Blob("entMoss", new Vector3(0.17f, 0.06f, 0.13f), 10, 5, p => { p.y += 0.014f * Mathf.Sin(p.x * 70f) * Mathf.Cos(p.z * 60f); return p; }), Mat.Cloth, moss, new Vector3(-0.1f, 0.54f, 0.06f), new Vector3(-10f, 0f, 20f));
            BeastKit.Put(rig.Torso, "Moss", BeastKit.Blob("entMossLow", new Vector3(0.1f, 0.04f, 0.09f), 8, 4), Mat.Cloth, moss * 0.85f, new Vector3(0.14f, 0.12f, 0.12f), new Vector3(10f, 0f, -35f));
            for (int i = 0; i < 4; i++)
            {
                float x = (Hash01(i * 19) - 0.5f) * 0.3f, y = 0.15f + Hash01(i * 23) * 0.35f;
                BeastKit.Put(rig.Torso, "Fungus", BeastKit.Shell("entFungus", new Vector3(0.04f, 0.015f, 0.03f), 0f, 90f, -90f, 90f, 0.004f, 8, 3), Mat.Cloth, new Color(0.75f, 0.62f, 0.4f), new Vector3(x, y, 0.2f - 2f * x * x), new Vector3(0f, Mathf.Atan2(x, 0.2f) * Mathf.Rad2Deg, 0f));
            }
            WeakPoint.Add(rig.Torso, new Vector3(0f, 0.3f, 0.222f), 0.06f, sapGlow).GetComponent<MeshFilter>().sharedMesh = BeastKit.Blob("entSapBead", new Vector3(0.018f, 0.026f, 0.012f), 8, 6, p => { p.x *= 1f - 0.35f * Mathf.Clamp01(p.y / 0.026f); return p; });
            var sapPaths = new[] { (new Vector3(-0.08f, 0.46f, 0.21f), new Vector3(-0.1f, 0.24f, 0.22f)), (new Vector3(0.09f, 0.26f, 0.22f), new Vector3(0.12f, 0.06f, 0.2f)), (new Vector3(-0.13f, 0.16f, 0.2f), new Vector3(-0.15f, -0.02f, 0.17f)) };
            for (int i = 0; i < sapPaths.Length; i++)
            {
                var (a, b) = sapPaths[i];
                BeastKit.Lit(rig.Torso, "Sap", BeastKit.Sweep("entSap" + i, BeastKit.Curve(5, a, Vector3.Lerp(a, b, 0.5f) + new Vector3(0.015f, 0f, 0.012f), b), BeastKit.Taper(5, 0.009f, 0.004f), BeastKit.Taper(5, 0.006f, 0.003f), 4), sapGlow * 0.9f, Vector3.zero);
                BeastKit.Lit(rig.Torso, "Sap", BeastKit.Egg(new Vector3(0.009f, 0.013f, 0.008f), 6, 4), sapGlow * 0.9f, b + Vector3.down * 0.01f);
            }

            rig.Head = MeshKit.Pivot(rig.Torso, "Head", new Vector3(0f, 0.68f, 0.08f));
            BeastKit.Put(rig.Head, "Knot", BeastKit.Blob("entKnot", new Vector3(0.16f, 0.15f, 0.15f), 14, 10, p =>
            {
                float a = Mathf.Atan2(p.x, p.z);
                float k = 1f + 0.06f * Mathf.Sin(a * 5f + p.y * 30f);
                p.x *= k; p.z *= k;
                if (p.z > 0.05f && p.y < 0f) p.z += 0.03f * (-p.y / 0.15f);
                return p;
            }), Mat.Wood, bark, new Vector3(0f, 0.08f, 0f));
            foreach (float s in BothSides)
            {
                BeastKit.Put(rig.Head, "Brow", Branch("entBrow" + s, new Vector3(s * 0.01f, 0.15f, 0.15f), new Vector3(s * 0.15f, 0.17f, 0.06f), new Vector3(0f, 0.025f, 0.02f), 0.03f, 0.014f, 29), Mat.Wood, bark * 0.75f, Vector3.zero);
                BeastKit.Put(rig.Head, "Socket", BeastKit.Egg(new Vector3(0.036f, 0.028f, 0.02f), 8, 5), Mat.Dark, new Color(0.06f, 0.03f, 0.02f), new Vector3(s * 0.065f, 0.1f, 0.135f));
                BeastKit.Put(rig.Head, "Cheek", BeastKit.Egg(new Vector3(0.04f, 0.03f, 0.035f), 7, 5), Mat.Wood, bark * 0.9f, new Vector3(s * 0.09f, 0.04f, 0.11f));
            }
            BeastKit.Put(rig.Head, "Nose", Branch("entNose", new Vector3(0f, 0.11f, 0.15f), new Vector3(0f, 0.03f, 0.25f), new Vector3(0f, 0.01f, 0.02f), 0.025f, 0.008f, 31), Mat.Wood, bark * 0.9f, Vector3.zero);
            BeastKit.Put(rig.Head, "Mouth", BeastKit.Blob("entMouth", new Vector3(0.07f, 0.022f, 0.03f), 10, 6, p => { p.y -= 0.012f * (1f - p.x * p.x / 0.0049f); return p; }), Mat.Dark, new Color(0.05f, 0.02f, 0.01f), new Vector3(0f, 0f, 0.15f));
            var eyeL = BeastKit.Lit(rig.Head, "EyeL", BeastKit.Egg(new Vector3(0.024f, 0.02f, 0.012f), 8, 5), rig.GlowColor, new Vector3(-0.065f, 0.098f, 0.148f));
            var eyeR = BeastKit.Lit(rig.Head, "EyeR", BeastKit.Egg(new Vector3(0.024f, 0.02f, 0.012f), 8, 5), rig.GlowColor, new Vector3(0.065f, 0.098f, 0.148f));
            var leaf = BeastKit.Extrude("entLeaf", new[] { new Vector2(0f, 0f), new Vector2(0.03f, 0.03f), new Vector2(0.034f, 0.07f), new Vector2(0f, 0.12f), new Vector2(-0.034f, 0.07f), new Vector2(-0.03f, 0.03f) }, 0.004f, 0.0015f);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 51f * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                float len = 0.3f + (i % 3) * 0.08f;
                var basePt = new Vector3(0f, 0.2f, 0f) + dir * 0.07f;
                var tip = basePt + dir * len * 0.45f + Vector3.up * len * 0.85f;
                BeastKit.Put(rig.Head, "Twig" + i, Branch("entTwig" + i, basePt, tip, dir * 0.05f, 0.022f, 0.004f, i * 3), Mat.Wood, bark * 0.8f, Vector3.zero);
                var fork = Vector3.Lerp(basePt, tip, 0.6f);
                BeastKit.Put(rig.Head, "Twig" + i, Branch("entFork" + i, fork, fork + Quaternion.Euler(0f, 70f, 0f) * dir * 0.1f + Vector3.up * 0.08f, Vector3.up * 0.02f, 0.01f, 0.003f, i * 3 + 1), Mat.Wood, bark * 0.75f, Vector3.zero);
                if (i % 2 == 0)
                    for (int k = 0; k < 3; k++)
                        BeastKit.Put(rig.Head, "Leaf" + i, leaf, Mat.Cloth, i == 4 && k == 1 ? new Color(0.45f, 0.35f, 0.1f) : moss * (0.85f + 0.1f * k), Vector3.Lerp(basePt, tip, 0.7f + k * 0.15f), new Vector3(30f + k * 25f, i * 51f + k * 70f, 20f - k * 30f));
            }

            foreach (float s in BothSides)
            {
                var arm = MeshKit.Pivot(rig.Torso, s < 0 ? "ArmL" : "ArmR", new Vector3(s * 0.24f, 0.5f, 0.02f));
                BeastKit.Put(arm, "Upper", Branch("entUpper" + s, new Vector3(0f, 0.02f, 0f), new Vector3(s * 0.03f, -0.4f, 0.02f), new Vector3(s * 0.04f, 0f, -0.02f), 0.06f, 0.04f, 41), Mat.Wood, bark, Vector3.zero);
                BeastKit.Put(arm, "Elbow", BeastKit.Blob("entElbow", new Vector3(0.05f, 0.05f, 0.05f), 8, 6, p => { p *= 1f + 0.12f * Mathf.Sin(p.x * 90f); return p; }), Mat.Wood, bark * 0.9f, new Vector3(s * 0.03f, -0.4f, 0.02f));
                BeastKit.Put(arm, "Lower", Branch("entLower" + s, new Vector3(s * 0.03f, -0.4f, 0.02f), new Vector3(s * 0.04f, -0.78f, 0.07f), new Vector3(s * 0.02f, 0f, 0.03f), 0.042f, 0.028f, 43), Mat.Wood, bark * 0.9f, Vector3.zero);
                for (int c = -1; c <= 1; c++)
                    BeastKit.Put(arm, "Claw", Branch("entClaw" + s + c, new Vector3(s * 0.04f, -0.77f, 0.07f), new Vector3(s * 0.04f + c * 0.06f, -0.98f, 0.14f), new Vector3(0f, 0f, 0.04f), 0.02f, 0.004f, 47 + c), Mat.Wood, bark * 0.8f, Vector3.zero);
                if (s < 0) rig.ArmL = arm; else rig.ArmR = arm;
            }
            rig.GlowRenderers = new[] { eyeL, eyeR };
            rig.StrideLength = 0.9f;
            return rig;
        }
    }
}
