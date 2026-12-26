using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        private static readonly Color VoidFlesh = new Color(0.3f, 0.2f, 0.34f), VoidShellHue = new Color(0.2f, 0.14f, 0.3f), EyeWhite = new Color(0.86f, 0.84f, 0.78f),
            MeatHue = new Color(0.5f, 0.12f, 0.1f), FatHue = new Color(0.86f, 0.78f, 0.62f), Sulphur = new Color(0.86f, 0.78f, 0.2f), SootHue = new Color(0.06f, 0.05f, 0.05f);

        private static Mesh WallShard => MeshKit.Lathe("wallShard", new[] { new Vector2(0f, 0f), new Vector2(0.06f, 0.06f), new Vector2(0.045f, 0.3f), new Vector2(0f, 0.42f) }, 5);

        private static void WallEye(Spot s, Vector3 at, float size, Vector3 look)
        {
            s.Put(MeshKit.Ball(size * 1.25f, 10, 6), Tinted(Mat.Leather, VoidFlesh), at - new Vector3(0f, 0f, size * 0.5f), Vector3.zero, new Vector3(1.15f, 0.8f, 0.7f));
            s.Put(MeshKit.Ball(size, 10, 8), Tinted(Mat.Bone, EyeWhite), at, Vector3.zero, Vector3.one);
            GlowAt(s, MeshKit.Ball(size * 0.45f, 8, 6), Hue.Void * 0.9f, at + look.normalized * size * 0.72f, Vector3.zero, new Vector3(1f, 1f, 0.5f));
            s.Put(MeshKit.Ball(size * 0.2f, 6, 4), Mat.Dark, at + look.normalized * size * 0.93f, Vector3.zero, new Vector3(0.5f, 1.4f, 0.4f));
            s.Box(Tinted(Mat.Leather, VoidFlesh), at.x, at.y + size * 0.75f, at.z + size * 0.2f, size * 2.2f, size * 0.35f, size * 0.9f, -25f, 0f, 0f);
        }

        private static void WallEyes(Spot s)
        {
            string flesh = Tinted(Mat.Leather, VoidFlesh);
            for (int k = 0; k < 9; k++)
                s.Put(MeshKit.Ball(s.R(0.18f, 0.32f), 8, 6), flesh, new Vector3(s.R(-0.7f, 0.7f), s.R(1.1f, 2.4f), 0.02f), Vector3.zero, new Vector3(1.2f, 1f, 0.35f));
            var eyes = new[] { (0f, 1.8f, 0.17f), (-0.45f, 2.15f, 0.1f), (0.4f, 2.2f, 0.12f), (-0.5f, 1.4f, 0.08f), (0.5f, 1.45f, 0.09f), (-0.15f, 2.45f, 0.07f), (0.2f, 1.2f, 0.06f), (0.75f, 1.85f, 0.06f), (-0.78f, 1.85f, 0.05f) };
            foreach (var (x, y, r) in eyes)
                WallEye(s, new Vector3(x, y, 0.1f + r * 0.4f), r, new Vector3(-x * 0.4f + s.R(-0.2f, 0.2f), -0.3f, 1f));
            for (int k = 0; k < 10; k++)
            {
                float a = s.R(0f, Mathf.PI * 2f);
                var from = new Vector3(Mathf.Cos(a) * 0.6f, 1.8f + Mathf.Sin(a) * 0.6f, 0.05f);
                s.Rod(flesh, from, from + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * s.R(0.3f, 0.6f), 0.015f, 4);
            }
        }

        private static void WallCrystalVein(Spot s)
        {
            string crack = Mat.Dark, rock = Tinted(Mat.Voidstone, new Color(0.26f, 0.22f, 0.3f));
            var a = new Vector3(-0.9f, 0.3f, 0.02f);
            for (int k = 0; k < 9; k++)
            {
                var b = a + new Vector3(0.22f, s.R(0.12f, 0.42f), 0f);
                var d = b - a;
                s.Put(MeshKit.Box(new Vector3(0.06f, d.magnitude + 0.04f, 0.02f)), crack, (a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, d), Vector3.one);
                int n = 1 + s.Rng.Next(3);
                for (int i = 0; i < n; i++)
                {
                    var at = Vector3.Lerp(a, b, s.R(0.1f, 0.9f));
                    bool lit = s.Rng.NextDouble() < 0.4;
                    var euler = new Vector3(s.R(40f, 85f), 0f, s.R(-60f, 60f));
                    var scale = Vector3.one * s.R(0.6f, 1.4f);
                    if (lit) GlowAt(s, WallShard, Hue.Void * 0.75f, at, euler, scale);
                    else s.Put(WallShard, Tinted(Mat.Obsidian, VoidShellHue), at, euler, scale);
                }
                a = b;
            }
            for (int k = 0; k < 7; k++)
            {
                var at = new Vector3(s.R(-0.95f, -0.55f), 0f, s.R(0.1f, 0.4f));
                var euler = new Vector3(s.R(-25f, 25f), s.R(0f, 360f), s.R(-25f, 25f));
                if (k % 3 == 0) GlowAt(s, WallShard, Hue.Void * 0.75f, at, euler, Vector3.one * s.R(1.2f, 2f));
                else s.Put(WallShard, Tinted(Mat.Obsidian, VoidShellHue), at, euler, Vector3.one * s.R(1.2f, 2.2f));
            }
            s.Put(MeshKit.Ball(0.3f, 8, 6), rock, new Vector3(-0.75f, 0.05f, 0.15f), Vector3.zero, new Vector3(1.3f, 0.6f, 0.9f));
        }

        private static readonly Vector2[] VoidCrackPath = { new Vector2(0.05f, 0.35f), new Vector2(-0.12f, 0.9f), new Vector2(0.14f, 1.45f), new Vector2(-0.08f, 2f), new Vector2(0.1f, 2.55f), new Vector2(0f, 2.95f) };
        private static readonly float[] VoidCrackWidth = { 0.05f, 0.24f, 0.34f, 0.28f, 0.17f, 0.04f };

        private static Vector2 VoidCrackAt(float u, out float width)
        {
            float f = Mathf.Clamp01(u) * (VoidCrackPath.Length - 1);
            int i = Mathf.Min(VoidCrackPath.Length - 2, Mathf.FloorToInt(f));
            float t = f - i;
            width = Mathf.Lerp(VoidCrackWidth[i], VoidCrackWidth[i + 1], t);
            return Vector2.Lerp(VoidCrackPath[i], VoidCrackPath[i + 1], t);
        }

        private static Mesh VoidCrackFace => PropKit.Surface("voidCrackFace", (u, v) =>
        {
            var c = VoidCrackAt(u, out float width);
            float jag = 1f + 0.2f * Mathf.Sin(u * 37f) + 0.1f * Mathf.Sin(u * 91f + 1.3f);
            float lipZ = 0.1f + 0.035f * Mathf.Sin(u * 53f) + width * 0.12f, core = width * 0.1f, lip = width * jag + 0.03f, outer = lip + 0.16f + 0.05f * Mathf.Sin(u * 29f);
            float x, z;
            if (v < 0.2f) { float t = v / 0.2f; x = Mathf.Lerp(outer, lip, t); z = lipZ * Mathf.Sin(t * Mathf.PI * 0.5f); }
            else if (v < 0.5f) { float t = (v - 0.2f) / 0.3f; x = Mathf.Lerp(lip, core, t); z = Mathf.Lerp(0.012f, lipZ, Mathf.Pow(1f - t, 1.6f)); }
            else if (v < 0.8f) { float t = (v - 0.5f) / 0.3f; x = -Mathf.Lerp(core, lip, t); z = Mathf.Lerp(0.012f, lipZ, Mathf.Pow(t, 1.6f)); }
            else { float t = (v - 0.8f) / 0.2f; x = -Mathf.Lerp(lip, outer, t); z = lipZ * Mathf.Cos(t * Mathf.PI * 0.5f); }
            return new Vector3(c.x + x, c.y, z + 0.004f);
        }, 26, 16, false);

        private static void WallVoidCrack(Spot s)
        {
            string flesh = Tinted(Mat.Leather, new Color(0.24f, 0.18f, 0.32f)), rock = Tinted(Mat.Voidstone, new Color(0.24f, 0.21f, 0.29f)), rubble = Tinted(Mat.Voidstone, new Color(0.2f, 0.17f, 0.24f));
            s.Put(VoidCrackFace, rock, Vector3.zero, Vector3.zero, Vector3.one);
            for (int k = 0; k < VoidCrackPath.Length - 1; k++)
            {
                Vector3 a = VoidCrackPath[k], b = VoidCrackPath[k + 1];
                var d = b - a;
                var rot = Quaternion.FromToRotation(Vector3.up, d);
                var mid = (a + b) * 0.5f;
                float width = (VoidCrackWidth[k] + VoidCrackWidth[k + 1]) * 0.5f;
                s.Put(MeshKit.Box(new Vector3(width * 0.5f, d.magnitude + 0.04f, 0.01f)), Mat.Dark, mid + new Vector3(0f, 0f, 0.008f), rot, Vector3.one);
                GlowAt(s, MeshKit.Box(new Vector3(0.022f + width * 0.08f, d.magnitude + 0.03f, 0.01f)), Hue.Void * 0.8f, mid + new Vector3(0f, 0f, 0.017f), rot.eulerAngles, Vector3.one);
            }
            for (int k = 0; k < 14; k++)
            {
                float u = (k + s.R(0.1f, 0.9f)) / 14f;
                var c = VoidCrackAt(u, out float width);
                float side = k % 2 == 0 ? 1f : -1f, size = s.R(0.07f, 0.15f) + width * 0.25f;
                s.Box(rock, c.x + side * (width + 0.08f + s.R(0f, 0.06f)), c.y, 0.09f + s.R(0f, 0.04f), size, size * s.R(0.6f, 1.1f), size * 0.7f, s.R(-25f, 25f), s.R(-25f, 25f), s.R(0f, 90f));
            }
            foreach (var (u, side) in new[] { (0.3f, 1f), (0.48f, -1f), (0.62f, 1f), (0.82f, -1f) })
            {
                var c = VoidCrackAt(u, out float width);
                s.Box(rubble, c.x + side * (width + 0.36f), c.y + s.R(-0.06f, 0.06f), 0.045f, 0.34f, 0.15f, 0.08f, s.R(-6f, 6f), side * s.R(8f, 16f), s.R(-12f, 12f));
            }
            for (int t = 0; t < 4; t++)
            {
                Vector3 at = VoidCrackPath[1 + t];
                at.z = 0.03f;
                var dir = new Vector3(t % 2 == 0 ? -0.5f : 0.5f, s.R(-0.3f, 0.3f), 1f).normalized;
                const float radius = 0.05f;
                for (int k = 0; k < 7; k++)
                {
                    var next = at + dir * 0.13f;
                    s.Rod(flesh, at, next, radius * (1f - k / 8f) + 0.006f, 5);
                    at = next;
                    dir = Quaternion.AngleAxis(t % 2 == 0 ? 24f : -24f, new Vector3(0f, 1f, 0.3f)) * dir;
                }
                GlowAt(s, MeshKit.Ball(0.025f, 6, 4), Hue.Void, at, Vector3.zero, Vector3.one);
            }
            for (int k = 0; k < 6; k++)
                s.Box(rubble, s.R(-0.45f, 0.45f), 0.05f, s.R(0.08f, 0.35f), s.R(0.08f, 0.18f), s.R(0.06f, 0.12f), s.R(0.08f, 0.16f), s.R(-20f, 20f), s.R(0f, 90f), s.R(-20f, 20f));
        }

        private static void WallRuneSlab(Spot s)
        {
            string slab = Tinted(Mat.Obsidian, new Color(0.12f, 0.1f, 0.15f)), iron = Tinted(Mat.Steel, Hue.Iron);
            s.Box(slab, 0f, 1.1f, 0.3f, 1.1f, 2.2f, 0.22f, -8f, 0f, 0f);
            s.Box(slab, 0f, 2.26f, 0.15f, 0.9f, 0.18f, 0.2f, -8f, 0f, 30f);
            var tilt = Quaternion.Euler(-8f, 0f, 0f);
            System.Func<float, float, Vector3> onFace = (x, y) => new Vector3(0f, 1.1f, 0.3f) + tilt * new Vector3(x, y - 1.1f, 0.115f);
            for (int r = 0; r < 6; r++)
            {
                float y = 1.85f - r * 0.24f;
                for (int g = 0; g < 3; g++)
                {
                    var at = onFace(-0.3f + g * 0.3f, y);
                    int shape = s.Rng.Next(4);
                    var glow = Hue.Void * 0.8f;
                    GlowAt(s, MeshKit.Box(new Vector3(0.02f, 0.14f, 0.01f)), glow, at, new Vector3(-8f, 0f, shape == 1 ? 20f : 0f), Vector3.one);
                    if (shape != 0) GlowAt(s, MeshKit.Box(new Vector3(0.1f, 0.02f, 0.01f)), glow, at + new Vector3(0f, shape == 2 ? 0.06f : -0.03f, 0f), new Vector3(-8f, 0f, shape == 3 ? 35f : 0f), Vector3.one);
                }
            }
            foreach (float x in new[] { -0.6f, 0.6f })
            {
                s.Box(iron, x, 2.5f, 0.02f, 0.14f, 0.14f, 0.04f);
                Chain(s, iron, new Vector3(x, 2.48f, 0.06f), new Vector3(x * 0.75f, 1.9f, 0.32f), 0.05f, 0.07f);
            }
            for (int k = 0; k < 5; k++) s.Put(WallShard, Tinted(Mat.Obsidian, VoidShellHue), new Vector3(s.R(-0.7f, 0.7f), 0f, s.R(0.5f, 0.75f)), new Vector3(s.R(-30f, 30f), s.R(0f, 360f), s.R(-30f, 30f)), Vector3.one * s.R(0.8f, 1.4f));
        }

        private static void WallSunkenDelver(Spot s)
        {
            string rock = Tinted(Mat.Voidstone, new Color(0.24f, 0.21f, 0.28f)), steel = Tinted(Mat.Steel, new Color(0.42f, 0.42f, 0.46f)), bone = Tinted(Mat.Bone, Hue.OldBone);
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI * 2f / 8f;
                s.Put(MeshKit.Ball(0.22f, 8, 6), rock, new Vector3(Mathf.Cos(a) * 0.45f, 1.5f + Mathf.Sin(a) * 0.55f, 0.08f), Vector3.zero, new Vector3(1.3f, 1f, 0.6f));
            }
            var helm = MeshKit.Lathe("wallDelverHelm", new[] { new Vector2(0f, 0.3f), new Vector2(0.11f, 0.28f), new Vector2(0.16f, 0.18f), new Vector2(0.17f, 0.02f), new Vector2(0.2f, 0f), new Vector2(0.2f, -0.02f) }, 10);
            s.Put(helm, steel, new Vector3(0.05f, 1.72f, 0.16f), new Vector3(-30f, 10f, 15f), Vector3.one);
            s.SkullAt(new Vector3(0.06f, 1.66f, 0.24f), 10f, 0.75f, 20f);
            s.Put(MeshKit.Ball(0.2f, 8, 6), steel, new Vector3(-0.2f, 1.45f, 0.16f), Vector3.zero, new Vector3(1.2f, 0.8f, 0.9f));
            s.Box(steel, 0.02f, 1.3f, 0.12f, 0.4f, 0.32f, 0.16f, 10f, 0f, 8f);
            var shoulder = new Vector3(-0.3f, 1.42f, 0.25f);
            var elbow = new Vector3(-0.45f, 1.3f, 0.6f);
            var hand = new Vector3(-0.4f, 1.55f, 0.85f);
            s.Bone(shoulder, elbow, 0.8f, bone);
            s.Bone(elbow, hand, 0.7f, bone);
            s.Put(MeshKit.Cylinder(0.05f, 0.045f, 0.18f, 8), steel, elbow, Quaternion.FromToRotation(Vector3.up, hand - elbow), Vector3.one);
            for (int f = 0; f < 4; f++) s.Bone(hand, hand + new Vector3(-0.04f + f * 0.03f, 0.1f, 0.06f), 0.25f, bone);
            var lantern = hand + new Vector3(0f, -0.2f, 0.04f);
            s.Rod(steel, hand, lantern + Vector3.up * 0.12f, 0.006f, 3);
            s.Box(Tinted(Mat.Steel, Hue.Rust), lantern.x, lantern.y + 0.1f, lantern.z, 0.12f, 0.02f, 0.12f);
            s.Box(Tinted(Mat.Steel, Hue.Rust), lantern.x, lantern.y - 0.06f, lantern.z, 0.12f, 0.02f, 0.12f);
            GlowAt(s, MeshKit.Box(new Vector3(0.08f, 0.13f, 0.08f)), new Color(0.6f, 0.9f, 1f) * 0.5f, lantern + Vector3.up * 0.02f, Vector3.zero, Vector3.one);
            for (int k = 0; k < 6; k++) s.Put(WallShard, Tinted(Mat.Obsidian, VoidShellHue), new Vector3(s.R(-0.5f, 0.5f), s.R(1f, 2f), 0.12f), new Vector3(s.R(50f, 90f), 0f, s.R(-70f, 70f)), Vector3.one * s.R(0.5f, 1f));
        }

        private static void WallAmmonite(Spot s)
        {
            string fossil = Tinted(Mat.Voidstone, new Color(0.5f, 0.45f, 0.5f)), rib = Tinted(Mat.Voidstone, new Color(0.62f, 0.56f, 0.6f));
            var c = new Vector3(0f, 1.75f, 0.04f);
            Disc(s, Tinted(Mat.Voidstone, new Color(0.18f, 0.15f, 0.2f)), c - new Vector3(0f, 0f, 0.02f), 0.85f, 0.04f);
            const int steps = 46;
            for (int k = 0; k < steps; k++)
            {
                float t = k / (float)steps * Mathf.PI * 4.2f, r = 0.07f * Mathf.Exp(0.2f * t), t2 = (k + 1f) / steps * Mathf.PI * 4.2f, r2 = 0.07f * Mathf.Exp(0.2f * t2);
                var p = c + new Vector3(Mathf.Cos(t) * r, Mathf.Sin(t) * r, 0.04f + r * 0.08f);
                var q = c + new Vector3(Mathf.Cos(t2) * r2, Mathf.Sin(t2) * r2, 0.04f + r2 * 0.08f);
                var d = q - p;
                float thick = 0.03f + r * 0.18f;
                s.Put(MeshKit.Box(new Vector3(thick, d.magnitude + 0.02f, thick * 0.8f)), fossil, (p + q) * 0.5f, Quaternion.FromToRotation(Vector3.up, d), Vector3.one);
                if (k % 2 == 0 && r > 0.12f)
                {
                    var outward = new Vector3(Mathf.Cos(t), Mathf.Sin(t), 0f);
                    s.Put(MeshKit.Box(new Vector3(0.025f, r * 0.55f, 0.025f)), rib, p - outward * r * 0.25f + new Vector3(0f, 0f, 0.02f), Quaternion.FromToRotation(Vector3.up, outward), Vector3.one);
                }
            }
            GlowAt(s, MeshKit.Ball(0.08f, 8, 6), Hue.Void * 0.6f, c + new Vector3(0f, 0f, 0.06f), Vector3.zero, new Vector3(1f, 1f, 0.5f));
            for (int k = 0; k < 5; k++)
                s.Box(Mat.Dark, s.R(-0.7f, 0.7f), s.R(1.1f, 2.4f), 0.045f, s.R(0.15f, 0.35f), 0.015f, 0.01f, 0f, 0f, s.R(0f, 180f));
        }

        private static void WallMeatHooks(Spot s)
        {
            string iron = Tinted(Mat.Steel, new Color(0.2f, 0.18f, 0.18f)), meat = Tinted(Mat.Leather, MeatHue), fat = Tinted(Mat.Leather, FatHue);
            float rail = Mathf.Min(2.9f, s.Ceiling - 0.3f);
            s.Rod(iron, new Vector3(-1f, rail, 0.38f), new Vector3(1f, rail, 0.38f), 0.03f);
            foreach (float x in new[] { -0.95f, 0.95f })
            {
                s.Box(iron, x, rail, 0.02f, 0.12f, 0.24f, 0.04f);
                s.Rod(iron, new Vector3(x, rail, 0.04f), new Vector3(x, rail, 0.38f), 0.025f);
                s.Rod(iron, new Vector3(x, rail - 0.3f, 0.04f), new Vector3(x, rail, 0.3f), 0.015f);
            }
            var hook = MeshKit.Lathe("wallHook", new[] { new Vector2(0.06f, -0.012f), new Vector2(0.08f, -0.012f), new Vector2(0.08f, 0.012f), new Vector2(0.06f, 0.012f) }, 10, false, 220f);
            for (int k = 0; k < 4; k++)
            {
                float x = -0.7f + k * 0.47f, drop = s.R(0.35f, 0.7f);
                var top = new Vector3(x, rail - 0.02f, 0.38f);
                var end = top + Vector3.down * drop;
                Chain(s, iron, top, end, 0.01f, 0.06f);
                s.Put(hook, iron, end + Vector3.down * 0.07f, new Vector3(0f, 90f, 90f), Vector3.one);
                if (k % 2 == 1) continue;
                const float size = 1.3f;
                var slab = end + Vector3.down * 0.44f * size;
                var q = new Vector3(s.R(-6f, 6f), s.R(-20f, 20f), s.R(-5f, 5f));
                var turn = Quaternion.Euler(q);
                s.Put(MeatSide(false), meat, slab, q, Vector3.one * size);
                s.Put(MeatSide(true), meat, slab, q, Vector3.one * size);
                s.Put(PropKit.Bevel(new Vector3(0.07f, 0.56f, 0.05f), 0.02f), fat, slab + turn * new Vector3(0.08f, 0.02f, -0.06f) * size, q, Vector3.one * size);
                for (int r = 0; r < 4; r++)
                {
                    var rib = slab + turn * new Vector3(-0.02f, 0.2f - r * 0.13f, -0.165f) * size;
                    s.Put(PropKit.Arc(0.18f, 0.2f, 58f, 122f, 0.026f, 5), Tinted(Mat.Bone, FatHue), rib, (turn * Quaternion.Euler(0f, 0f, 90f + (r - 1.5f) * 4f)).eulerAngles, Vector3.one * size);
                    s.Put(PropKit.Stud(0.016f, 0.03f), Tinted(Mat.Bone, FatHue), slab + turn * new Vector3(-0.13f, 0.2f - r * 0.13f, 0.005f) * size, (turn * Quaternion.Euler(0f, 0f, 90f)).eulerAngles, Vector3.one * size);
                }
                s.Put(PropKit.Puddle(0.22f, k + 3, 0.004f, 14), Tinted(Mat.Dark, new Color(0.2f, 0.02f, 0.02f)), new Vector3(x + s.R(-0.06f, 0.06f), 0.006f, 0.4f), Vector3.zero, new Vector3(1.2f, 1f, 0.9f));
                for (int d = 0; d < 3; d++)
                    s.Put(PropKit.Puddle(0.035f, d + k, 0.003f, 8), Tinted(Mat.Dark, new Color(0.2f, 0.02f, 0.02f)), new Vector3(x + s.R(-0.3f, 0.3f), 0.006f, 0.4f + s.R(-0.25f, 0.25f)), Vector3.zero, Vector3.one);
            }
        }

        private static Mesh MeatSide(bool back) => PropKit.Surface("meatSide" + back, (u, v) =>
        {
            float half = 0.17f * Mathf.Pow(Mathf.Sin(Mathf.PI * (0.12f + v * 0.82f)), 0.55f) * (0.85f + v * 0.2f);
            float x = (u - 0.5f) * 2f * half * (back ? -1f : 1f);
            float bulge = Mathf.Sin(Mathf.PI * u) * Mathf.Sin(Mathf.PI * v) * (back ? -0.08f : 0.025f);
            return new Vector3(x, (v - 0.5f) * 0.72f, bulge + Mathf.Sin(v * 9f + u * 3f) * 0.006f);
        }, 6, 8, false);

        private static void WallCage(Spot s)
        {
            string iron = Tinted(Mat.Steel, new Color(0.18f, 0.16f, 0.16f));
            s.Box(iron, 0f, 2.75f, 0.03f, 0.3f, 0.2f, 0.06f);
            s.Rod(iron, new Vector3(0f, 2.7f, 0.05f), new Vector3(0f, 2.6f, 0.45f), 0.03f);
            var top = new Vector3(0f, 2.3f, 0.45f);
            Chain(s, iron, new Vector3(0f, 2.6f, 0.45f), top + Vector3.up * 0.08f, 0f, 0.06f);
            const float r = 0.36f, h = 1.25f;
            float bottom = top.y - h;
            Ring(s, iron, new Vector3(0f, top.y, 0.45f), r, 0.02f, Vector3.zero);
            Ring(s, iron, new Vector3(0f, bottom, 0.45f), r, 0.02f, Vector3.zero);
            Ring(s, iron, new Vector3(0f, bottom + h * 0.5f, 0.45f), r, 0.015f, Vector3.zero);
            for (int k = 0; k < 10; k++)
            {
                float a = k * 36f * Mathf.Deg2Rad;
                var off = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r + 0.45f);
                s.Rod(iron, new Vector3(off.x, bottom, off.z), new Vector3(off.x, top.y, off.z), 0.012f, 4);
                s.Rod(iron, new Vector3(off.x, top.y, off.z), new Vector3(0f, top.y + 0.12f, 0.45f), 0.01f, 4);
            }
            s.Box(iron, 0f, bottom, 0.45f, 0.6f, 0.03f, 0.6f);
            s.SkullAt(new Vector3(0.05f, bottom + 0.6f, 0.5f), 20f, 0.95f, 25f);
            for (int k = 0; k < 4; k++) s.Bone(new Vector3(-0.15f + k * 0.08f, bottom + 0.15f + k * 0.05f, 0.4f), new Vector3(-0.1f + k * 0.08f, bottom + 0.45f, 0.55f), 0.4f);
            s.Bone(new Vector3(0.12f, bottom + 0.38f, 0.6f), new Vector3(0.3f, bottom + 0.05f, 0.95f), 0.7f);
            s.Bone(new Vector3(-0.2f, bottom + 0.05f, 0.45f), new Vector3(0.2f, bottom + 0.06f, 0.35f), 0.7f);
        }

        private static void WallHideFrames(Spot s)
        {
            string wood = Tinted(Mat.Wood, new Color(0.18f, 0.12f, 0.08f)), cord = Tinted(Mat.Cloth, new Color(0.4f, 0.32f, 0.22f));
            foreach (var (x, w, h, tint) in new[] { (-0.5f, 0.85f, 1.3f, new Color(0.62f, 0.42f, 0.33f)), (0.5f, 0.75f, 1.1f, new Color(0.5f, 0.3f, 0.24f)) })
            {
                float cy = 1.55f + (x > 0f ? 0.15f : 0f), z = 0.12f;
                foreach (float e in new[] { -0.5f, 0.5f })
                {
                    s.Rod(wood, new Vector3(x + e * w, cy - h / 2f - 0.1f, z), new Vector3(x + e * w, cy + h / 2f + 0.1f, z), 0.025f, 5);
                    s.Rod(wood, new Vector3(x - w / 2f - 0.08f, cy + e * h, z), new Vector3(x + w / 2f + 0.08f, cy + e * h, z), 0.025f, 5);
                }
                string hide = Tinted(Mat.Leather, tint);
                const int n = 6;
                for (int r = 0; r < n; r++)
                {
                    float v = (r + 0.5f) / n, rowW = w * 0.82f * (0.55f + 0.45f * Mathf.Sin(v * Mathf.PI));
                    s.Box(hide, x, cy + h * 0.42f - v * h * 0.84f, z + 0.01f, rowW, h * 0.84f / n + 0.01f, 0.01f);
                }
                foreach (var (fx, fy) in new[] { (-1f, 1f), (1f, 1f), (-1f, -1f), (1f, -1f), (0f, 1f), (0f, -1f), (-1f, 0f), (1f, 0f) })
                {
                    var from = new Vector3(x + fx * w * 0.36f, cy + fy * h * 0.38f, z + 0.015f);
                    var to = new Vector3(x + fx * w * 0.5f, cy + fy * h * 0.5f, z);
                    if (fx == 0f) to.x = from.x;
                    if (fy == 0f) to.y = from.y;
                    s.Rod(cord, from, to, 0.005f, 3);
                }
                s.Box(Tinted(Mat.Cloth, new Color(0.3f, 0.06f, 0.04f)), x, cy, z + 0.02f, 0.04f, h * 0.5f, 0.005f);
            }
            s.Box(Tinted(Mat.Steel, Hue.Iron), 0f, 0.95f, 0.2f, 0.14f, 0.03f, 0.3f);
            s.Put(MeshKit.Box(new Vector3(0.04f, 0.22f, 0.008f)), Tinted(Mat.Steel, new Color(0.6f, 0.6f, 0.62f)), new Vector3(0f, 1.0f, 0.3f), new Vector3(-70f, 0f, 0f), Vector3.one);
        }

        private static void WallHornedSkulls(Spot s)
        {
            string stone = Tinted(Mat.Basalt, new Color(0.24f, 0.2f, 0.18f)), horn = Tinted(Mat.Bone, new Color(0.25f, 0.2f, 0.17f)), bone = Tinted(Mat.Bone, new Color(0.7f, 0.62f, 0.5f));
            for (int tier = 0; tier < 2; tier++)
            {
                float y = 1.35f + tier * 0.75f;
                s.Box(stone, 0f, y, 0.18f, 2f, 0.08f, 0.36f);
                foreach (float x in new[] { -0.8f, 0f, 0.8f }) s.Box(stone, x, y - 0.14f, 0.06f, 0.08f, 0.22f, 0.12f, 30f, 0f, 0f);
                int n = tier == 0 ? 4 : 3;
                for (int k = 0; k < n; k++)
                {
                    float x = -0.72f + k * 1.44f / (n - 1);
                    var at = new Vector3(x, y + 0.14f, 0.2f);
                    var m = Matrix4x4.TRS(s.P(at.x, at.y, at.z), s.Q(0f, s.R(-15f, 15f), 0f), new Vector3(0.34f, 0.3f, 0.4f)) * Matrix4x4.Translate(new Vector3(0f, -0.5f, 0f));
                    s.B.Add(SkullMesh(2), bone, m);
                    s.B.Add(SkullHoles(2), Mat.Dark, m);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        var root = at + new Vector3(side * 0.08f, 0.1f, -0.02f);
                        var dir = new Vector3(side, 0.5f, -0.2f).normalized;
                        float rad = 0.035f;
                        for (int seg = 0; seg < 5; seg++)
                        {
                            var next = root + dir * 0.09f;
                            s.Rod(horn, root, next, rad, 5);
                            root = next;
                            rad *= 0.78f;
                            dir = Quaternion.Euler(0f, 0f, side * (tier == 0 ? 28f : -22f)) * dir;
                        }
                    }
                }
            }
            s.Candle(new Vector3(-0.92f, 1.39f, 0.25f), 0.1f, 0.025f);
            s.Candle(new Vector3(0.92f, 2.14f, 0.25f), 0.08f, 0.025f);
        }

        private static void WallBrimstoneVent(Spot s)
        {
            string iron = Tinted(Mat.Steel, new Color(0.16f, 0.14f, 0.13f)), sulphur = Tinted(Mat.Rubble, Sulphur), soot = Tinted(Mat.Dark, SootHue);
            var c = new Vector3(0f, 0.75f, 0.03f);
            for (int k = 0; k < 4; k++)
                s.Put(PropKit.Puddle(0.36f - k * 0.06f, k + 2, 0.0015f, 20), soot, new Vector3((k % 2 == 0 ? -0.04f : 0.05f) * k, 1.35f + k * 0.26f, 0.004f + k * 0.0008f), new Vector3(90f, 0f, 0f), new Vector3(1.25f - k * 0.08f, 1f, 1.5f));
            s.Box(Mat.Dark, c.x, c.y, c.z, 0.9f, 0.7f, 0.04f);
            GlowAt(s, MeshKit.Box(new Vector3(0.8f, 0.55f, 0.01f)), Hue.Ember * 0.7f, c + new Vector3(0f, -0.05f, 0.02f), Vector3.zero, Vector3.one);
            for (int k = 0; k < 6; k++)
                GlowAt(s, MeshKit.Ball(0.07f, 6, 4), Hue.Ember * s.R(0.8f, 1.2f), c + new Vector3(s.R(-0.35f, 0.35f), s.R(-0.28f, -0.1f), 0.04f), Vector3.zero, Vector3.one * s.R(0.7f, 1.4f));
            s.Box(iron, c.x, c.y + 0.4f, c.z + 0.06f, 1.08f, 0.1f, 0.1f);
            s.Box(iron, c.x, c.y - 0.4f, c.z + 0.06f, 1.08f, 0.1f, 0.1f);
            foreach (float x in new[] { -0.5f, 0.5f }) s.Box(iron, c.x + x, c.y, c.z + 0.06f, 0.1f, 0.9f, 0.1f);
            for (int k = 0; k < 7; k++) s.Rod(iron, new Vector3(c.x - 0.36f + k * 0.12f, c.y - 0.36f, c.z + 0.08f), new Vector3(c.x - 0.36f + k * 0.12f, c.y + 0.36f, c.z + 0.08f), 0.017f, 6);
            s.Rod(iron, new Vector3(c.x - 0.45f, c.y + 0.05f, c.z + 0.1f), new Vector3(c.x + 0.45f, c.y + 0.05f, c.z + 0.1f), 0.014f, 6);
            foreach (float x in new[] { -0.5f, 0.5f })
                foreach (float y in new[] { -0.4f, 0.4f })
                    s.Put(PropKit.Stud(0.03f, 0.025f), iron, c + new Vector3(x, y, 0.11f), new Vector3(90f, 0f, 0f), Vector3.one);
            s.Put(PropKit.Extrude("ventHood", new[] { new Vector2(-0.6f, 0f), new Vector2(0.6f, 0f), new Vector2(0.38f, 0.26f), new Vector2(-0.38f, 0.26f) }, 0.18f), iron, c + new Vector3(0f, 0.45f, 0.1f), new Vector3(0f, 90f, 0f), Vector3.one);
            s.Box(iron, c.x, c.y + 0.72f, c.z + 0.07f, 0.28f, 0.2f, 0.14f);
            s.Fire(c + new Vector3(-0.15f, 0.05f, 0.05f), 0.35f, Hue.Ember);
            s.Fire(c + new Vector3(0.2f, 0f, 0.05f), 0.28f, Hue.Ember);
            for (int k = 0; k < 12; k++)
                s.Put(MeshKit.Ball(s.R(0.03f, 0.07f), 6, 4), sulphur, new Vector3(s.R(-0.6f, 0.6f), c.y + 0.42f + s.R(0f, 0.25f), 0.06f), Vector3.zero, new Vector3(1.4f, 0.7f, 0.8f));
            for (int k = 0; k < 4; k++)
                s.Put(MeshKit.Ball(s.R(0.06f, 0.1f), 6, 4), sulphur, new Vector3(s.R(-0.5f, 0.5f), 0.02f, s.R(0.2f, 0.5f)), Vector3.zero, new Vector3(1.4f, 0.5f, 1.2f));
        }

        private static void WallBrandingRack(Spot s)
        {
            string wood = Tinted(Mat.Wood, new Color(0.2f, 0.13f, 0.09f)), iron = Tinted(Mat.Steel, new Color(0.18f, 0.16f, 0.15f));
            s.Box(wood, 0f, 1.85f, 0.05f, 1.5f, 0.14f, 0.1f);
            for (int k = 0; k < 5; k++) s.Rod(iron, new Vector3(-0.6f + k * 0.3f, 1.85f, 0.1f), new Vector3(-0.6f + k * 0.3f, 1.93f, 0.2f), 0.012f, 4);
            for (int k = 0; k < 4; k++)
            {
                float x = -0.45f + k * 0.3f;
                var grip = new Vector3(x, 1.95f, 0.18f);
                var tip = new Vector3(x + s.R(-0.04f, 0.04f), 0.95f, 0.16f);
                s.Rod(wood, grip + Vector3.up * 0.18f, grip, 0.022f, 6);
                s.Rod(iron, grip, tip, 0.01f, 4);
                bool hot = k % 2 == 0;
                if (hot)
                {
                    GlowAt(s, MeshKit.Box(new Vector3(0.12f, 0.03f, 0.05f)), Hue.Ember * 1.1f, tip, Vector3.zero, Vector3.one);
                    GlowAt(s, MeshKit.Box(new Vector3(0.03f, 0.1f, 0.05f)), Hue.Ember * 1.1f, tip + new Vector3(k == 0 ? 0.045f : -0.045f, 0.04f, 0f), Vector3.zero, Vector3.one);
                }
                else
                {
                    s.Put(RingMesh(0.05f, 0.012f, 8), iron, tip, new Vector3(90f, 0f, 0f), Vector3.one);
                    s.Box(iron, tip.x, tip.y, tip.z, 0.08f, 0.012f, 0.02f, 0f, 0f, 45f);
                }
            }
            var bowl = MeshKit.Lathe("wallCoalBowl", new[] { new Vector2(0f, 0f), new Vector2(0.18f, 0.02f), new Vector2(0.28f, 0.12f), new Vector2(0.3f, 0.2f), new Vector2(0.27f, 0.2f), new Vector2(0f, 0.14f) }, 10);
            foreach (float a in new[] { 0f, 120f, 240f })
            {
                float r = a * Mathf.Deg2Rad;
                s.Rod(iron, new Vector3(Mathf.Sin(r) * 0.24f, 0f, 0.5f + Mathf.Cos(r) * 0.24f), new Vector3(Mathf.Sin(r) * 0.16f, 0.42f, 0.5f + Mathf.Cos(r) * 0.16f), 0.018f, 4);
            }
            s.Put(bowl, iron, new Vector3(0f, 0.42f, 0.5f), Vector3.zero, Vector3.one);
            for (int k = 0; k < 7; k++)
                GlowAt(s, MeshKit.Ball(0.05f, 6, 4), Hue.Ember * s.R(0.7f, 1.2f), new Vector3(s.R(-0.15f, 0.15f), 0.6f, 0.5f + s.R(-0.15f, 0.15f)), Vector3.zero, Vector3.one * s.R(0.8f, 1.3f));
            s.Fire(new Vector3(0f, 0.65f, 0.5f), 0.25f, Hue.Ember, 0.8f, 3f);
            s.Rod(iron, new Vector3(0.1f, 0.6f, 0.45f), new Vector3(0.55f, 1.05f, 0.25f), 0.01f, 4);
            s.Rod(wood, new Vector3(0.55f, 1.05f, 0.25f), new Vector3(0.62f, 1.2f, 0.22f), 0.02f, 6);
        }
    }
}
