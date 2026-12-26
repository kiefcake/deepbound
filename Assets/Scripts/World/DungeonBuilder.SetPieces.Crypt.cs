using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        private static void BoneWheel(Spot s)
        {
            const float hub = 1.85f;
            var c = new Vector3(0f, hub, 0.15f);
            string iron = Tinted(Mat.Steel, Hue.Iron), wood = Tinted(Mat.Wood, Hue.Rotwood);
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120f + 30f) * Mathf.Deg2Rad;
                s.Bone(new Vector3(Mathf.Sin(a) * 0.55f, 0.02f, c.z + Mathf.Cos(a) * 0.55f), new Vector3(0f, 0.55f, c.z), 1.3f);
            }
            s.Rod(wood, new Vector3(0f, 0.3f, c.z), c + Vector3.up * 0.1f, 0.055f);
            for (int i = 0; i < 6; i++) s.Put(MeshKit.Cylinder(0.075f, 0.07f, 0.05f, 8), Tinted(Mat.Bone, Hue.OldBone), new Vector3(0f, 0.6f + i * 0.17f, c.z), new Vector3(0f, i * 25f, 0f), Vector3.one);
            const int n = 8;
            const float radius = 0.66f;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                var p0 = c + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radius;
                var p1 = c + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radius;
                s.Bone(p0, p1, 1.15f);
                s.Bone(c, p0 + Vector3.down * 0.02f, 0.7f);
                float yaw = 90f - a0 * Mathf.Rad2Deg;
                s.SkullAt(p0 + Vector3.up * 0.12f, yaw, 0.85f);
                if (i % 2 == 1) s.Candle(p0 + Vector3.up * 0.22f, 0.12f, 0.022f);
                else s.Rod(iron, p0 + Vector3.down * 0.03f, p0 + Vector3.down * 0.42f, 0.008f, 4);
            }
            s.Put(MeshKit.Ball(0.1f, 8, 6), iron, c, Vector3.zero, Vector3.one);
            s.SkullAt(c + Vector3.up * 0.2f, 0f, 1.5f);
            s.Candle(c + Vector3.up * 0.36f, 0.22f, 0.04f);
            for (int i = 0; i < 3; i++)
                s.Put(MeshKit.Ball(0.03f, 6, 4), Tinted(Mat.Cloth, new Color(0.9f, 0.85f, 0.7f)), c + new Vector3(Mathf.Cos(i * 2.3f) * radius, -0.05f - i * 0.03f, Mathf.Sin(i * 2.3f) * radius), Vector3.zero, new Vector3(0.8f, 1.6f, 0.8f));
        }

        private static void SkullPyramid(Spot s)
        {
            s.Box(Tinted(Mat.Tomb, new Color(0.62f, 0.58f, 0.52f)), 0f, 0.14f, 0f, 1.35f, 0.28f, 1.35f);
            s.Box(Tinted(Mat.Tomb, new Color(0.5f, 0.47f, 0.42f)), 0f, 0.31f, 0f, 1.2f, 0.06f, 1.2f);
            float y = 0.45f;
            for (int layer = 4; layer >= 1; layer--)
            {
                float step = 0.25f, half = (layer - 1) * step / 2f;
                for (int i = 0; i < layer; i++)
                    for (int k = 0; k < layer; k++)
                        s.SkullAt(new Vector3(-half + i * step, y, -half + k * step), s.R(-12f, 12f), 1.05f, s.R(-6f, 6f));
                y += 0.2f;
            }
            s.Candle(new Vector3(0f, y - 0.06f, 0f), 0.16f, 0.03f);
            for (int i = 0; i < 4; i++)
            {
                float a = s.R(0f, 360f);
                var p = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad), 0.08f, Mathf.Cos(a * Mathf.Deg2Rad) * 0.5f + 0.7f) * 0.9f;
                p.y = 0.09f;
                s.SkullAt(p, s.R(0f, 360f), 1f, s.R(-20f, 30f));
            }
            for (int i = 0; i < 5; i++)
            {
                var a = new Vector3(s.R(-0.9f, 0.9f), 0.03f, s.R(0.75f, 1.1f));
                s.Bone(a, a + Quaternion.Euler(0f, s.R(0f, 360f), 0f) * new Vector3(0.42f, 0.02f, 0f), 0.9f);
            }
        }

        private static void GibbetCage(Spot s)
        {
            string wood = Tinted(Mat.Wood, Hue.Rotwood), iron = Tinted(Mat.Steel, Hue.Rust);
            var foot = new Vector3(-0.75f, 0f, -0.35f);
            s.Box(wood, foot.x, 1.75f, foot.z, 0.2f, 3.5f, 0.2f);
            s.Box(wood, 0f, 3.4f, 0.05f, 0.18f, 0.18f, 1.9f, 0f, -55f, 0f);
            s.Rod(wood, foot + new Vector3(0f, 2.5f, 0f), foot + new Vector3(0.55f, 3.35f, 0.45f), 0.06f);
            s.Box(Tinted(Mat.StoneWall, new Color(0.5f, 0.48f, 0.45f)), foot.x, 0.15f, foot.z, 0.55f, 0.3f, 0.55f);
            var hook = new Vector3(0.62f, 3.32f, 0.72f);
            float top = 2.55f, bottom = 0.95f;
            s.Rod(iron, hook, new Vector3(hook.x, top + 0.12f, hook.z), 0.014f);
            var cage = new Vector3(hook.x, 0f, hook.z);
            var widths = new[] { 0.16f, 0.27f, 0.3f, 0.26f, 0.2f, 0.14f };
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                for (int k = 0; k < widths.Length - 1; k++)
                {
                    float y0 = Mathf.Lerp(top, bottom, k / (float)(widths.Length - 1)), y1 = Mathf.Lerp(top, bottom, (k + 1) / (float)(widths.Length - 1));
                    s.Rod(iron, cage + dir * widths[k] + Vector3.up * y0, cage + dir * widths[k + 1] + Vector3.up * y1, 0.012f, 4);
                }
            }
            foreach (int k in new[] { 0, 2, 5 })
            {
                float y = Mathf.Lerp(top, bottom, k / (float)(widths.Length - 1));
                s.Put(MeshKit.Lathe("gibbetHoop" + k, new[] { new Vector2(widths[k] + 0.018f, -0.02f), new Vector2(widths[k] + 0.018f, 0.02f) }, 10, false), iron, cage + Vector3.up * y, Vector3.zero, Vector3.one);
            }
            s.Put(MeshKit.Cylinder(0.17f, 0.04f, 0.1f, 8), iron, cage + Vector3.up * top, Vector3.zero, Vector3.one);
            s.SkullAt(cage + new Vector3(0.03f, top - 0.2f, 0.04f), 25f, 1f, 35f);
            var chest = cage + Vector3.up * (top - 0.55f);
            for (int r = 0; r < 4; r++)
                s.Put(MeshKit.Lathe("gibbetRib", new[] { new Vector2(0.11f, -0.012f), new Vector2(0.12f, 0f), new Vector2(0.11f, 0.012f) }, 8, false, 220f), Tinted(Mat.Bone, Hue.OldBone), chest + Vector3.down * r * 0.07f, new Vector3(0f, -20f, 0f), new Vector3(1f, 1f, 0.8f));
            s.Rod(Tinted(Mat.Bone, Hue.OldBone), chest + Vector3.down * 0.3f, cage + Vector3.up * (bottom + 0.05f), 0.025f);
            s.Bone(chest + new Vector3(0.12f, 0.05f, 0f), chest + new Vector3(0.36f, -0.55f, 0.08f), 0.7f);
            s.Bone(chest + new Vector3(0.36f, -0.55f, 0.08f), chest + new Vector3(0.38f, -0.95f, 0.12f), 0.55f);
        }

        private static void CharnelCart(Spot s)
        {
            string wood = Tinted(Mat.Wood, Hue.Rotwood), iron = Tinted(Mat.Steel, Hue.Iron);
            const float axle = 0.46f;
            foreach (float side in new[] { -0.62f, 0.62f })
            {
                s.Put(MeshKit.Lathe("cartTyre", new[] { new Vector2(0.4f, -0.04f), new Vector2(0.46f, -0.04f), new Vector2(0.46f, 0.04f), new Vector2(0.4f, 0.04f) }, 14, false), iron, new Vector3(side, axle, -0.05f), new Vector3(0f, 0f, 90f), Vector3.one);
                s.Put(MeshKit.Cylinder(0.07f, 0.07f, 0.12f, 8), wood, new Vector3(side - 0.06f, axle, -0.05f), new Vector3(0f, 0f, 90f), Vector3.one);
                for (int k = 0; k < 6; k++)
                    s.Box(wood, side, axle, -0.05f, 0.04f, 0.8f, 0.05f, k * 30f, 0f, 0f);
            }
            s.Rod(wood, new Vector3(-0.66f, axle, -0.05f), new Vector3(0.66f, axle, -0.05f), 0.035f);
            s.Box(wood, 0f, 0.62f, 0.15f, 1.05f, 0.06f, 1.3f, -7f, 0f, 0f);
            foreach (float side in new[] { -0.52f, 0.52f })
                for (int k = 0; k < 3; k++)
                    s.Box(wood, side, 0.74f + k * 0.12f, 0.15f, 0.05f, 0.08f, 1.3f, -7f, 0f, 0f);
            s.Box(wood, 0f, 0.86f, -0.48f, 1.05f, 0.42f, 0.05f, -7f, 0f, 0f);
            foreach (float side in new[] { -0.4f, 0.4f })
                s.Rod(wood, new Vector3(side, 0.7f, 0.75f), new Vector3(side * 1.1f, 0.12f, 1.55f), 0.035f);
            for (int i = 0; i < 16; i++)
            {
                var a = new Vector3(s.R(-0.42f, 0.42f), s.R(0.72f, 1.02f), s.R(-0.35f, 0.65f));
                s.Bone(a, a + Quaternion.Euler(s.R(-30f, 30f), s.R(0f, 360f), 0f) * new Vector3(0.44f, 0f, 0f), s.R(0.8f, 1.1f));
            }
            for (int i = 0; i < 5; i++) s.SkullAt(new Vector3(s.R(-0.35f, 0.35f), s.R(1.0f, 1.15f), s.R(-0.3f, 0.55f)), s.R(0f, 360f), 1f, s.R(-25f, 25f));
            s.Rod(wood, new Vector3(0.78f, 0.05f, 0.55f), new Vector3(0.66f, 1.35f, 0.2f), 0.025f);
            s.Box(iron, 0.8f, 0.17f, 0.57f, 0.22f, 0.3f, 0.03f, -10f, 5f, 0f);
        }

        private static void OssuaryLectern(Spot s)
        {
            string bone = Tinted(Mat.Bone, Hue.OldBone);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                s.Bone(new Vector3(Mathf.Sin(a) * 0.42f, 0.02f, Mathf.Cos(a) * 0.42f), new Vector3(0f, 0.32f, 0f), 1.15f);
            }
            for (int i = 0; i < 9; i++)
            {
                float y = 0.3f + i * 0.09f;
                s.Put(MeshKit.Cylinder(0.065f, 0.06f, 0.05f, 8), bone, new Vector3(0f, y, 0f), new Vector3(0f, i * 17f, 0f), Vector3.one);
                s.Box(bone, 0f, y + 0.025f, -0.06f, 0.04f, 0.03f, 0.07f, 0f, i * 9f, 0f);
                s.Put(MeshKit.Ball(0.04f, 6, 4), Mat.Dark, new Vector3(0f, y + 0.07f, 0f), Vector3.zero, Vector3.one);
            }
            var top = new Vector3(0f, 1.15f, 0.04f);
            s.Box(Tinted(Mat.Wood, Hue.Ebony), top.x, top.y, top.z, 0.62f, 0.05f, 0.46f, 28f, 0f, 0f);
            for (int r = 0; r < 3; r++)
                s.Put(MeshKit.Lathe("lecternRib", new[] { new Vector2(0.24f, -0.015f), new Vector2(0.26f, 0f), new Vector2(0.24f, 0.015f) }, 10, false, 150f), bone, top + new Vector3(0f, -0.1f - r * 0.06f, -0.04f), new Vector3(0f, 105f, 0f), new Vector3(1f, 1f, 0.7f));
            string page = Tinted(Mat.Cloth, new Color(0.86f, 0.8f, 0.64f));
            foreach (float side in new[] { -1f, 1f })
                s.Box(page, side * 0.15f, top.y + 0.05f, top.z, 0.28f, 0.035f, 0.36f, 28f, 0f, side * -6f);
            s.Box(Tinted(Mat.Leather, new Color(0.3f, 0.1f, 0.08f)), 0f, top.y + 0.04f, top.z, 0.62f, 0.02f, 0.4f, 28f, 0f, 0f);
            s.Box(Tinted(Mat.Cloth, Hue.Velvet), 0.02f, top.y - 0.12f, top.z + 0.2f, 0.025f, 0.32f, 0.006f, 10f, 0f, 0f);
            s.SkullAt(new Vector3(0.42f, 0.02f + 0.08f, 0.25f), -30f, 1.1f);
            s.Candle(new Vector3(0.42f, 0.2f, 0.25f), 0.2f, 0.032f);
            s.Candle(new Vector3(-0.3f, 0.02f, 0.38f), 0.32f, 0.035f);
        }

        private static void BoneThrone(Spot s)
        {
            string stone = Tinted(Mat.Tomb, new Color(0.45f, 0.42f, 0.4f));
            s.Box(stone, 0f, 0.12f, 0.1f, 1.7f, 0.24f, 1.4f);
            s.Box(stone, 0f, 0.48f, -0.05f, 1.0f, 0.5f, 0.8f);
            s.Box(Tinted(Mat.Cloth, Hue.Velvet), 0f, 0.75f, 0.02f, 0.92f, 0.06f, 0.7f);
            var back = new Vector3(0f, 0.75f, -0.45f);
            for (int i = 0; i < 11; i++)
            {
                float a = Mathf.Lerp(-58f, 58f, i / 10f);
                float len = 1.55f - Mathf.Abs(a) / 58f * 0.6f;
                var dir = Quaternion.Euler(0f, 0f, -a) * Vector3.up;
                s.Bone(back + dir * 0.05f, back + dir * len, 1.25f);
                s.SkullAt(back + dir * (len + 0.08f), 0f, i % 5 == 0 ? 1.25f : 0.95f, -10f);
            }
            s.SkullAt(back + new Vector3(0f, 1.95f, 0.02f), 0f, 1.8f, -8f);
            foreach (float side in new[] { -1f, 1f })
            {
                s.Bone(new Vector3(side * 0.55f, 0.95f, -0.3f), new Vector3(side * 0.55f, 0.95f, 0.45f), 1.3f);
                s.Bone(new Vector3(side * 0.55f, 0.25f, 0.4f), new Vector3(side * 0.55f, 0.9f, 0.42f), 1.1f);
                s.SkullAt(new Vector3(side * 0.55f, 1.04f, 0.5f), side * -10f, 1.05f);
            }
            string gold = Tinted(Mat.Gold, Hue.Gilt * 0.8f);
            var crown = new Vector3(0.25f, 0.83f, 0.25f);
            s.Put(MeshKit.Lathe("thronecrown", new[] { new Vector2(0.11f, 0f), new Vector2(0.11f, 0.05f) }, 10, false), gold, crown, new Vector3(0f, 0f, 70f), Vector3.one);
            for (int i = 0; i < 5; i++)
                s.Put(MeshKit.Cylinder(0.02f, 0.002f, 0.08f, 4), gold, crown + Quaternion.Euler(0f, 0f, 70f) * (Quaternion.Euler(0f, i * 72f, 0f) * new Vector3(0f, 0.05f, 0.11f)), new Vector3(0f, i * 72f, 70f), Vector3.one);
        }

        private static void FouledAnchor(Spot s)
        {
            string iron = Tinted(Mat.Steel, Hue.Rust * 0.85f);
            var basis = Quaternion.Euler(-16f, 0f, 8f);
            Vector3 L(float x, float y, float z) => new Vector3(0f, 0f, -0.3f) + basis * new Vector3(x, y, z);
            s.Put(MeshKit.Cylinder(0.075f, 0.06f, 2.4f, 8), iron, L(0f, 0.32f, 0f), basis, Vector3.one);
            s.Put(MeshKit.Lathe("anchorRing", new[] { new Vector2(0.17f, -0.03f), new Vector2(0.22f, -0.03f), new Vector2(0.22f, 0.03f), new Vector2(0.17f, 0.03f) }, 12, false), iron, L(0f, 2.86f, 0f), basis * Quaternion.Euler(90f, 0f, 0f), Vector3.one);
            s.Put(MeshKit.Cylinder(0.05f, 0.05f, 1.5f, 6), Tinted(Mat.Wood, Hue.Rotwood), L(-0.75f, 2.4f, 0f), basis * Quaternion.Euler(0f, 0f, -90f), Vector3.one);
            for (int i = 0; i <= 8; i++)
            {
                float a = Mathf.Lerp(-80f, 80f, i / 8f) * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Sin(a) * 0.82f, 0.95f - Mathf.Cos(a) * 0.82f + 0.32f, 0f);
                s.Put(MeshKit.Box(new Vector3(0.24f, 0.13f, 0.12f)), iron, L(p.x, p.y, p.z), basis * Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg), Vector3.one);
            }
            foreach (float side in new[] { -1f, 1f })
            {
                var tip = new Vector3(side * 0.82f, 1.27f, 0f);
                s.Put(MeshKit.Lathe("anchorFluke", new[] { new Vector2(0f, 0f), new Vector2(0.2f, 0.06f), new Vector2(0.12f, 0.3f), new Vector2(0f, 0.42f) }, 4), iron, L(tip.x, tip.y - 0.1f, tip.z), basis * Quaternion.Euler(0f, 45f, side * -25f), new Vector3(1f, 1f, 0.35f));
            }
            string link = Tinted(Mat.Steel, Hue.Rust);
            for (int i = 0; i < 18; i++)
            {
                float a = i * 0.62f;
                var p = new Vector3(0.55f + Mathf.Cos(a) * (0.25f + i * 0.012f), 0.05f + (i / 6) * 0.07f, 0.45f + Mathf.Sin(a) * (0.25f + i * 0.012f));
                s.Put(MeshKit.Lathe("anchorLink", new[] { new Vector2(0.045f, -0.015f), new Vector2(0.065f, -0.015f), new Vector2(0.065f, 0.015f), new Vector2(0.045f, 0.015f) }, 8, false), link, p, new Vector3(i % 2 == 0 ? 0f : 90f, a * Mathf.Rad2Deg, 0f), new Vector3(1f, 1f, 1.5f));
            }
            s.Rod(link, L(0f, 2.86f, 0f) + Vector3.down * 0.2f, new Vector3(0.62f, 0.12f, 0.35f), 0.03f, 4);
            Barnacles(s, L(0f, 0.6f, 0.07f), 9, 0.3f);
            Barnacles(s, L(-0.7f, 1.2f, 0.06f), 6, 0.18f);
            KelpStrands(s, L(0f, 2.3f, 0.08f), 3, 1.3f);
        }

        private static void Barnacles(Spot s, Vector3 around, int count, float spread)
        {
            string shell = Tinted(Mat.Tufa, new Color(0.74f, 0.72f, 0.64f));
            var cone = MeshKit.Lathe("barnacle", new[] { new Vector2(0f, 0f), new Vector2(0.045f, 0f), new Vector2(0.03f, 0.04f), new Vector2(0.014f, 0.045f), new Vector2(0.01f, 0.03f) }, 6, true);
            for (int i = 0; i < count; i++)
            {
                var p = around + new Vector3(s.R(-spread, spread), s.R(-spread, spread), s.R(-0.03f, 0.03f));
                float k = s.R(0.6f, 1.3f);
                s.Put(cone, shell, p, new Vector3(-90f + s.R(-20f, 20f), s.R(0f, 360f), 0f), Vector3.one * k);
            }
        }

        private static void KelpStrands(Spot s, Vector3 from, int count, float length)
        {
            for (int i = 0; i < count; i++)
            {
                var p = from + new Vector3(s.R(-0.2f, 0.2f), 0f, 0f);
                float segs = Mathf.Ceil(length / 0.18f);
                for (int k = 0; k < segs; k++)
                {
                    float wave = Mathf.Sin(k * 0.9f + i) * 0.05f;
                    s.Box(Tinted(Mat.Cloth, Hue.Kelp * s.R(0.8f, 1.15f)), p.x + wave, p.y - k * 0.17f, p.z + 0.01f * k, 0.07f - k * 0.004f, 0.19f, 0.012f, 0f, 0f, wave * 160f);
                }
            }
        }

        private static void BarnacledChest(Spot s)
        {
            const float k = 1.3f;
            s.Put(MeshKit.Ball(0.9f, 10, 6), Tinted(Mat.Tidefloor, new Color(0.62f, 0.58f, 0.48f)), new Vector3(0f, -0.64f, 0.15f), Vector3.zero, new Vector3(1.5f, 0.82f, 1.2f));
            var q = Quaternion.Euler(-8f, 14f, 10f);
            Vector3 L(float x, float y, float z) => new Vector3(0.2f, 0.14f, 0.1f) + q * new Vector3(x, y, z) * k;
            string wood = Tinted(Mat.Wood, new Color(0.36f, 0.3f, 0.22f)), iron = Tinted(Mat.Steel, Hue.Rust);
            var big = Vector3.one * k;
            s.Put(MeshKit.Box(new Vector3(0.95f, 0.42f, 0.6f)), wood, L(0f, 0.21f, 0f), q, big);
            const float open = 32f;
            var hinge = L(0f, 0.42f, -0.3f);
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.Lerp(-75f, 75f, i / 5f);
                var off = Quaternion.Euler(-open, 0f, 0f) * (Quaternion.Euler(a, 0f, 0f) * new Vector3(0f, 0.3f, 0f) + new Vector3(0f, 0f, 0.3f));
                s.Put(MeshKit.Box(new Vector3(0.95f, 0.035f, 0.16f)), wood, hinge + q * off * k, q * Quaternion.Euler(a - open, 0f, 0f), big);
            }
            foreach (float x in new[] { -0.32f, 0.32f })
            {
                s.Put(MeshKit.Box(new Vector3(0.06f, 0.44f, 0.62f)), iron, L(x, 0.21f, 0f), q, big);
                for (int i = 0; i < 6; i++)
                {
                    float a = Mathf.Lerp(-75f, 75f, i / 5f);
                    var off = Quaternion.Euler(-open, 0f, 0f) * (Quaternion.Euler(a, 0f, 0f) * new Vector3(0f, 0.315f, 0f) + new Vector3(0f, 0f, 0.3f));
                    s.Put(MeshKit.Box(new Vector3(0.06f, 0.02f, 0.165f)), iron, hinge + q * (off + new Vector3(x, 0f, 0f)) * k, q * Quaternion.Euler(a - open, 0f, 0f), big);
                }
            }
            s.Put(MeshKit.Box(new Vector3(0.12f, 0.14f, 0.04f)), Tinted(Mat.Gold, Hue.Gilt * 0.6f), L(0f, 0.36f, 0.31f), q, big);
            var coin = MeshKit.Cylinder(0.045f, 0.045f, 0.012f, 8);
            for (int i = 0; i < 22; i++)
                s.Put(coin, Mat.Gold, L(s.R(-0.38f, 0.38f), 0.43f + s.R(0f, 0.06f), s.R(-0.2f, 0.22f)), new Vector3(s.R(-25f, 25f), s.R(0f, 360f), 0f), big);
            for (int i = 0; i < 3; i++)
            {
                var pearl = L(s.R(-0.3f, 0.3f), 0.47f, s.R(-0.1f, 0.15f));
                s.Glow(MeshKit.Ball(0.04f, 6, 4), new Color(0.75f, 0.85f, 1f) * 0.55f, pearl.x, pearl.y, pearl.z);
            }
            Barnacles(s, L(-0.2f, 0.12f, 0.31f), 9, 0.26f);
            Barnacles(s, L(0.4f, 0.25f, 0.31f), 6, 0.15f);
            KelpStrands(s, L(0.3f, 0.42f, 0.31f), 2, 0.5f);
            var crab = L(-0.25f, 0.62f, 0.05f);
            string shell = Tinted(Mat.Leather, new Color(0.62f, 0.22f, 0.14f));
            s.Put(MeshKit.Ball(0.09f, 8, 5), shell, crab, Vector3.zero, new Vector3(1.3f, 0.5f, 1f) * k);
            foreach (float side in new[] { -1f, 1f })
            {
                for (int l = 0; l < 3; l++)
                    s.Put(MeshKit.Box(new Vector3(0.14f, 0.015f, 0.015f)), shell, crab + new Vector3(side * 0.13f, -0.03f, -0.04f + l * 0.04f) * k, new Vector3(0f, side * (l * 15f - 15f), side * -30f), big);
                s.Put(MeshKit.Ball(0.035f, 6, 4), shell, crab + new Vector3(side * 0.1f, 0f, 0.1f) * k, Vector3.zero, new Vector3(1f, 0.6f, 1.5f) * k);
            }
            ChestMast(s);
        }

        private static void ChestMast(Spot s)
        {
            string spar = Tinted(Mat.Wood, new Color(0.3f, 0.26f, 0.2f)), iron = Tinted(Mat.Steel, Hue.Rust), rope = Tinted(Mat.Cloth, new Color(0.5f, 0.42f, 0.3f));
            float height = Mathf.Min(2.6f, s.Ceiling - 0.6f);
            var foot = new Vector3(-0.75f, -0.2f, -0.35f);
            var lean = Quaternion.Euler(-6f, 0f, -8f);
            Vector3 M(float h, float forward = 0f) => foot + lean * new Vector3(0f, h, forward);
            s.Put(MeshKit.Cylinder(0.17f, 0.12f, height, 10), spar, foot, lean, Vector3.one);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f + s.R(-15f, 15f);
                var off = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 0.075f);
                s.Put(PropKit.Shard(0.045f, s.R(0.12f, 0.32f), 4, 0.5f), spar, foot + lean * (new Vector3(0f, height - 0.02f, 0f) + off), lean * Quaternion.Euler(s.R(-12f, 12f), a, s.R(-12f, 12f)), Vector3.one);
            }
            foreach (float h in new[] { 0.55f, 1.45f })
                s.Put(RingMesh(0.165f - h * 0.022f, 0.022f, 12), iron, M(h), lean, Vector3.one);
            float yardAt = height - 0.62f;
            var yard = M(yardAt, 0.16f);
            var droop = lean * Quaternion.Euler(0f, 0f, -16f);
            var along = droop * Vector3.right;
            s.Rod(spar, yard - along * 0.75f, yard + along * 1.05f, 0.06f, 8);
            s.Put(MeshKit.Box(new Vector3(0.1f, 0.2f, 0.2f)), iron, M(yardAt, 0.08f), lean, Vector3.one);
            s.Put(PropKit.Sail(1.05f, 1.15f, 0.08f, 5), Tinted(Mat.Cloth, new Color(0.46f, 0.44f, 0.36f)), yard - along * 0.1f + lean * new Vector3(0f, -0.04f, 0.07f), droop, Vector3.one);
            s.Line(rope, yard + along * 1f, new Vector3(0.75f, 0.42f, 0.2f), 0.022f, 5);
            s.Line(rope, M(height - 0.3f), new Vector3(-1.45f, 0.02f, 0.55f), 0.022f, 5);
            s.Put(RingMesh(0.12f, 0.03f, 10), rope, new Vector3(-1.38f, 0.04f, 0.6f), Vector3.zero, new Vector3(1f, 1.2f, 1f));
            s.Put(RingMesh(0.09f, 0.03f, 10), rope, new Vector3(-1.38f, 0.1f, 0.6f), new Vector3(4f, 0f, 3f), Vector3.one);
            Barnacles(s, M(0.5f, 0.16f), 8, 0.14f);
            Barnacles(s, M(1.1f, 0.14f), 4, 0.1f);
            KelpStrands(s, M(yardAt - 0.1f, 0.18f), 2, 0.7f);
        }

        private static void WreckedRowboat(Spot s)
        {
            var hull = MeshKit.Lathe("rowboatHull", new[]
            {
                new Vector2(0f, -1.45f), new Vector2(0.18f, -1.25f), new Vector2(0.38f, -0.9f), new Vector2(0.5f, -0.4f), new Vector2(0.53f, 0.1f),
                new Vector2(0.48f, 0.7f), new Vector2(0.32f, 1.15f), new Vector2(0f, 1.4f),
            }, 16, false, 180f);
            string wood = Tinted(Mat.Wood, new Color(0.38f, 0.33f, 0.27f));
            s.Put(hull, wood, new Vector3(0f, 0.04f, 0.1f), new Vector3(0f, 0f, 90f), new Vector3(1.1f, 1f, 1.25f));
            s.Put(hull, Tinted(Mat.Wood, new Color(0.22f, 0.18f, 0.15f)), new Vector3(0f, 0.02f, 0.1f), new Vector3(0f, 0f, 90f), new Vector3(1.05f, 0.98f, 1.2f));
            s.Box(Tinted(Mat.Wood, Hue.Rotwood), 0f, 0.6f, 0.1f, 2.7f, 0.06f, 0.08f);
            for (int i = -3; i <= 3; i++)
            {
                float x = i * 0.36f;
                float w = Mathf.Sqrt(Mathf.Max(0f, 1f - (x / 1.45f) * (x / 1.45f))) * 0.66f;
                s.Box(Tinted(Mat.Wood, new Color(0.28f, 0.23f, 0.18f)), x, Mathf.Max(0.08f, w * 0.85f), 0.1f, 0.04f, 0.035f, w * 2.1f);
            }
            var hole = new Vector3(0.35f, 0.5f, 0.45f);
            s.Put(MeshKit.Ball(0.2f, 8, 5), Mat.Dark, hole, Vector3.zero, new Vector3(1.3f, 0.3f, 1f));
            for (int i = 0; i < 5; i++)
                s.Box(wood, hole.x + s.R(-0.18f, 0.18f), hole.y + 0.05f, hole.z + s.R(-0.1f, 0.12f), 0.035f, 0.02f, s.R(0.2f, 0.38f), s.R(20f, 50f), s.R(-30f, 30f), s.R(-20f, 20f));
            s.Rod(Tinted(Mat.Wood, Hue.Rotwood), new Vector3(-1.1f, 0.02f, 0.85f), new Vector3(0.4f, 1.6f, -0.55f), 0.03f);
            s.Box(Tinted(Mat.Wood, Hue.Rotwood), -0.97f, 0.12f, 0.73f, 0.16f, 0.36f, 0.025f, -42f, -45f, 0f);
            s.Rod(Tinted(Mat.Wood, Hue.Rotwood), new Vector3(0.55f, 0.03f, 1.15f), new Vector3(1.25f, 0.03f, 0.75f), 0.03f);
            Barnacles(s, new Vector3(-0.8f, 0.45f, 0.42f), 7, 0.2f);
            string rope = Tinted(Mat.Cloth, new Color(0.55f, 0.48f, 0.34f));
            for (int i = 0; i < 10; i++)
            {
                float a = i * 0.8f;
                s.Put(MeshKit.Lathe("ropeCoil", new[] { new Vector2(0.15f, -0.02f), new Vector2(0.19f, -0.02f), new Vector2(0.19f, 0.02f), new Vector2(0.15f, 0.02f) }, 12, false), rope, new Vector3(1.0f, 0.02f + i * 0.03f, 0.75f), new Vector3(0f, a * 30f, 0f), Vector3.one * (1f - i * 0.04f));
            }
        }

        private static void NetRack(Spot s)
        {
            string wood = Tinted(Mat.Wood, new Color(0.4f, 0.34f, 0.26f));
            foreach (float x in new[] { -1.1f, 1.1f })
            {
                s.Rod(wood, new Vector3(x, 0f, -0.45f), new Vector3(x, 2.05f, 0f), 0.05f);
                s.Rod(wood, new Vector3(x, 0f, 0.45f), new Vector3(x, 2.05f, 0f), 0.05f);
                s.Rod(wood, new Vector3(x, 0.7f, -0.3f), new Vector3(x, 0.7f, 0.3f), 0.03f);
            }
            s.Rod(wood, new Vector3(-1.25f, 2.05f, 0f), new Vector3(1.25f, 2.05f, 0f), 0.045f);
            string net = Tinted(Mat.Cloth, new Color(0.5f, 0.45f, 0.34f));
            foreach (float side in new[] { -1f, 1f })
            {
                const int cols = 12, rows = 9;
                for (int c = 0; c <= cols; c++)
                {
                    float x = Mathf.Lerp(-1f, 1f, c / (float)cols);
                    float sag = (1f - x * x) * 0.22f;
                    for (int r = 0; r < rows; r++)
                    {
                        float t0 = r / (float)rows, t1 = (r + 1) / (float)rows;
                        var a = new Vector3(x, 2.02f - t0 * 1.7f - Mathf.Sin(t0 * Mathf.PI) * sag * 0.3f, side * (0.04f + t0 * 0.42f + Mathf.Sin(t0 * Mathf.PI) * sag));
                        var b = new Vector3(x, 2.02f - t1 * 1.7f - Mathf.Sin(t1 * Mathf.PI) * sag * 0.3f, side * (0.04f + t1 * 0.42f + Mathf.Sin(t1 * Mathf.PI) * sag));
                        if (side > 0f || r < 6) s.Rod(net, a, b, 0.006f, 3);
                    }
                }
                for (int r = 1; r < 9; r++)
                {
                    float t = r / 9f;
                    if (side < 0f && r >= 6) continue;
                    for (int c = 0; c < 12; c++)
                    {
                        float x0 = Mathf.Lerp(-1f, 1f, c / 12f), x1 = Mathf.Lerp(-1f, 1f, (c + 1) / 12f);
                        float s0 = (1f - x0 * x0) * 0.22f, s1 = (1f - x1 * x1) * 0.22f;
                        var a = new Vector3(x0, 2.02f - t * 1.7f - Mathf.Sin(t * Mathf.PI) * s0 * 0.3f, side * (0.04f + t * 0.42f + Mathf.Sin(t * Mathf.PI) * s0));
                        var b = new Vector3(x1, 2.02f - t * 1.7f - Mathf.Sin(t * Mathf.PI) * s1 * 0.3f, side * (0.04f + t * 0.42f + Mathf.Sin(t * Mathf.PI) * s1));
                        s.Rod(net, a, b, 0.006f, 3);
                    }
                }
            }
            string cork = Tinted(Mat.Wood, new Color(0.7f, 0.55f, 0.32f));
            for (int i = 0; i < 6; i++)
                s.Put(MeshKit.Ball(0.07f, 8, 5), i % 2 == 0 ? cork : Tinted(Mat.Leather, new Color(0.55f, 0.15f, 0.1f)), new Vector3(-0.85f + i * 0.34f, 0.48f, 0.5f), Vector3.zero, new Vector3(1f, 0.8f, 1f));
            var trap = MeshKit.Lathe("eelTrap", new[] { new Vector2(0.02f, 0f), new Vector2(0.2f, 0.12f), new Vector2(0.22f, 0.55f), new Vector2(0.12f, 0.8f), new Vector2(0.04f, 0.85f) }, 10, false);
            s.Put(trap, Tinted(Mat.Wood, new Color(0.55f, 0.45f, 0.3f)), new Vector3(0.7f, 0.2f, 0.85f), new Vector3(0f, 30f, 82f), Vector3.one);
            var lamp = new Vector3(-1.1f, 1.55f, 0.18f);
            s.Rod(Tinted(Mat.Steel, Hue.Iron), new Vector3(-1.1f, 1.9f, 0.12f), lamp + Vector3.up * 0.12f, 0.008f, 4);
            s.Box(Tinted(Mat.Steel, Hue.Iron), lamp.x, lamp.y + 0.1f, lamp.z, 0.13f, 0.025f, 0.13f);
            s.Box(Tinted(Mat.Steel, Hue.Iron), lamp.x, lamp.y - 0.1f, lamp.z, 0.13f, 0.025f, 0.13f);
            s.Glow(MeshKit.Ball(0.045f, 6, 5), new Color(0.6f, 0.9f, 0.8f) * 0.8f, lamp.x, lamp.y, lamp.z, new Vector3(1f, 1.4f, 1f));
        }

        private static void DrownedBell(Spot s)
        {
            var bell = MeshKit.Lathe("drownedBellSmooth", new[]
            {
                new Vector2(0f, 1.05f), new Vector2(0.18f, 1.04f), new Vector2(0.3f, 0.98f), new Vector2(0.36f, 0.8f), new Vector2(0.4f, 0.5f),
                new Vector2(0.5f, 0.22f), new Vector2(0.62f, 0.07f), new Vector2(0.66f, 0f), new Vector2(0.6f, 0.03f), new Vector2(0.5f, 0.18f),
                new Vector2(0.38f, 0.48f), new Vector2(0.32f, 0.78f), new Vector2(0f, 0.92f),
            }, 18, false);
            const float k = 1.3f;
            string bronze = Tinted(Mat.Steel, new Color(0.34f, 0.5f, 0.44f)), iron = Tinted(Mat.Steel, Hue.Rust);
            var q = Quaternion.Euler(-62f, 30f, 0f);
            var mouth = new Vector3(0.05f, 0.74f, 0.5f);
            s.Put(bell, bronze, mouth, q, Vector3.one * k);
            s.Put(MeshKit.Box(new Vector3(0.18f, 0.2f, 0.12f)), bronze, mouth + q * new Vector3(0f, 1.1f, 0f) * k, q, Vector3.one * k);
            for (int i = 0; i < 3; i++)
                s.Put(MeshKit.Lathe("bellBand" + i, new[] { new Vector2(0.405f + i * 0.08f, -0.012f), new Vector2(0.425f + i * 0.085f, 0.012f) }, 18, false), Tinted(Mat.Gold, new Color(0.55f, 0.45f, 0.28f)), mouth + q * new Vector3(0f, 0.5f - i * 0.15f, 0f) * k, q, Vector3.one * k);
            s.Rod(iron, new Vector3(0.5f, 0.08f, 1.05f), new Vector3(0.95f, 0.12f, 1.35f), 0.045f);
            s.Put(MeshKit.Ball(0.15f, 8, 6), iron, new Vector3(1.03f, 0.14f, 1.4f), Vector3.zero, new Vector3(1f, 1f, 1.3f));
            BellFrameRuin(s);
            Barnacles(s, mouth + q * new Vector3(0.3f, 0.6f, 0.2f) * k, 12, 0.3f);
            KelpStrands(s, mouth + q * new Vector3(-0.2f, 0.95f, 0.2f) * k, 2, 0.6f);
            s.Put(MeshKit.Ball(0.9f, 10, 6), Tinted(Mat.Tidefloor, new Color(0.55f, 0.52f, 0.44f)), new Vector3(0.1f, -0.72f, 0.3f), Vector3.zero, new Vector3(1.6f, 0.88f, 1.25f));
        }

        private static void BellFrameRuin(Spot s)
        {
            string beam = Tinted(Mat.Wood, new Color(0.3f, 0.26f, 0.21f)), iron = Tinted(Mat.Steel, Hue.Rust);
            const float z = -1f, post = 1.12f, stub = 1.5f;
            float top = Mathf.Min(2.7f, s.Ceiling - 0.5f);
            s.Box(beam, 0f, 0.1f, z, 2.6f, 0.26f, 0.28f, 0f, 0f, 2f);
            s.Box(beam, post, top * 0.5f + 0.1f, z, 0.26f, top, 0.26f);
            s.Box(beam, -post, stub * 0.5f + 0.1f, z, 0.26f, stub, 0.26f, 0f, 0f, -5f);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + 30f + s.R(-15f, 15f);
                var off = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 0.07f);
                s.Put(PropKit.Shard(0.05f, s.R(0.12f, 0.3f), 4, 0.5f), beam, new Vector3(-post + 0.13f + off.x, stub + 0.08f, z + off.z), new Vector3(s.R(-10f, 10f), a, s.R(-10f, 10f)), Vector3.one);
            }
            foreach (float side in new[] { -1f, 1f })
            {
                float h = side > 0f ? 0.75f : 0.6f;
                var a = new Vector3(side * (post - 0.55f), 0.2f, z);
                var b = new Vector3(side * (post - 0.1f), h, z);
                var d = b - a;
                s.Box(beam, (a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, z, d.magnitude, 0.15f, 0.15f, 0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            }
            var high = new Vector3(post + 0.05f, top + 0.05f, z + 0.02f);
            var low = new Vector3(-post + 0.25f, stub + 0.2f, z + 0.02f);
            var span = high - low;
            float tilt = Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg;
            s.Box(beam, (high.x + low.x) * 0.5f, (high.y + low.y) * 0.5f, z + 0.02f, span.magnitude + 0.25f, 0.3f, 0.3f, 0f, 0f, tilt);
            s.Box(iron, post, top - 0.15f, z, 0.3f, 0.06f, 0.3f);
            var gudgeon = Vector3.Lerp(low, high, 0.45f) + Vector3.down * 0.16f;
            s.Box(iron, gudgeon.x, gudgeon.y + 0.05f, z + 0.02f, 0.08f, 0.24f, 0.34f, 0f, 0f, tilt);
            Chain(s, iron, gudgeon + new Vector3(0f, -0.05f, 0.17f), gudgeon + new Vector3(0.06f, -0.95f, 0.22f), 0f, 0.09f);
            Barnacles(s, new Vector3(post, 0.6f, z + 0.13f), 6, 0.2f);
            Barnacles(s, new Vector3(-0.6f, 0.2f, z + 0.14f), 5, 0.3f);
            KelpStrands(s, new Vector3(0.4f, top - 0.2f, z + 0.15f), 2, 0.8f);
        }

        private static void KelpSaint(Spot s)
        {
            string stone = Tinted(Mat.SeaStone, new Color(0.6f, 0.68f, 0.64f));
            s.Box(stone, 0f, 0.25f, -0.1f, 0.95f, 0.5f, 0.8f);
            s.Box(stone, 0f, 0.54f, -0.1f, 0.8f, 0.08f, 0.66f);
            var robe = MeshKit.Lathe("saintRobe", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.38f, 0f), new Vector2(0.36f, 0.25f), new Vector2(0.28f, 0.8f), new Vector2(0.24f, 1.15f),
                new Vector2(0.27f, 1.35f), new Vector2(0.18f, 1.5f), new Vector2(0.08f, 1.55f), new Vector2(0f, 1.55f),
            }, 14);
            s.Put(robe, stone, new Vector3(0f, 0.58f, -0.12f), Vector3.zero, new Vector3(1f, 1f, 0.8f));
            for (int i = 0; i < 5; i++)
                s.Box(stone, -0.2f + i * 0.1f, 0.95f, 0.13f, 0.05f, 0.7f, 0.04f, 4f, 0f, (i - 2) * 3f);
            s.Put(MeshKit.Ball(0.16f, 10, 8), stone, new Vector3(0f, 2.3f, -0.1f), new Vector3(10f, 0f, 0f), new Vector3(0.9f, 1.05f, 1f));
            s.Put(MeshKit.Lathe("saintVeil", new[] { new Vector2(0.18f, 0.25f), new Vector2(0.2f, 0.1f), new Vector2(0.24f, -0.12f), new Vector2(0.27f, -0.3f) }, 12, false, 240f), stone, new Vector3(0f, 2.3f, -0.12f), new Vector3(0f, 180f - 120f, 0f), Vector3.one);
            foreach (float side in new[] { -1f, 1f })
                s.Rod(stone, new Vector3(side * 0.25f, 1.95f, -0.08f), new Vector3(side * 0.12f, 1.55f, 0.28f), 0.07f);
            var bowl = MeshKit.Lathe("saintBowl", new[] { new Vector2(0f, 0f), new Vector2(0.12f, 0.02f), new Vector2(0.22f, 0.1f), new Vector2(0.24f, 0.13f), new Vector2(0.2f, 0.12f), new Vector2(0f, 0.06f) }, 14);
            s.Put(bowl, stone, new Vector3(0f, 1.48f, 0.3f), new Vector3(-12f, 0f, 0f), Vector3.one);
            var basin = Quaternion.Euler(-12f, 0f, 0f) * new Vector3(0f, 0.1f, 0f) + new Vector3(0f, 1.48f, 0.3f);
            var pool = s.Glow(MeshKit.Ball(0.13f, 12, 4), new Color(0.35f, 0.85f, 0.75f) * 0.4f, basin.x, basin.y, basin.z, new Vector3(1.3f, 0.12f, 1.3f));
            pool.transform.rotation = s.Q(-12f, 0f, 0f);
            string shell = Tinted(Mat.Tufa, new Color(0.9f, 0.82f, 0.72f));
            var scallop = MeshKit.Lathe("scallop", new[] { new Vector2(0f, 0f), new Vector2(0.06f, 0.01f), new Vector2(0.09f, 0.02f), new Vector2(0f, 0.025f) }, 8, true, 180f);
            for (int i = 0; i < 9; i++)
            {
                float a = Mathf.Lerp(-80f, 80f, i / 8f) * Mathf.Deg2Rad;
                s.Put(scallop, shell, new Vector3(Mathf.Sin(a) * 0.33f, 2.32f + Mathf.Cos(a) * 0.33f, -0.3f), new Vector3(-90f, 0f, -a * Mathf.Rad2Deg), Vector3.one * 1.3f);
            }
            for (int i = 0; i < 5; i++)
            {
                var root = new Vector3(s.R(-0.42f, 0.42f), 0.58f, s.R(0.1f, 0.3f));
                float h = s.R(0.6f, 1.4f);
                for (int k = 0; k < Mathf.CeilToInt(h / 0.16f); k++)
                {
                    float wave = Mathf.Sin(k * 0.8f + i * 1.7f) * 0.06f;
                    s.Box(Tinted(Mat.Cloth, Hue.Kelp * s.R(0.85f, 1.2f)), root.x + wave, root.y + k * 0.15f + 0.08f, root.z + 0.02f, 0.07f, 0.17f, 0.012f, 0f, 0f, wave * 180f);
                }
            }
            KelpStrands(s, new Vector3(0.12f, 2.15f, 0.08f), 2, 0.9f);
            Barnacles(s, new Vector3(-0.3f, 0.4f, 0.31f), 8, 0.15f);
        }
    }
}
