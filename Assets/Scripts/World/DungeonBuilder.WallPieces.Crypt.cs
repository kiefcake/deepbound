using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        private static readonly Color CorkHue = new Color(0.72f, 0.56f, 0.36f), CordHue = new Color(0.55f, 0.5f, 0.38f), BrassHue = new Color(0.62f, 0.46f, 0.24f),
            ShellHue = new Color(0.78f, 0.76f, 0.68f), CoralHue = new Color(0.9f, 0.42f, 0.38f), SeaGlow = new Color(0.3f, 1f, 0.8f) * 0.7f;

        private static void WallSkullNiches(Spot s)
        {
            string stone = Tinted(Mat.Charnel, new Color(0.5f, 0.47f, 0.42f)), dark = Mat.Dark;
            s.Box(stone, 0f, 1.55f, 0.08f, 1.9f, 1.9f, 0.16f);
            s.Box(stone, 0f, 2.56f, 0.13f, 2.1f, 0.14f, 0.26f);
            s.Box(stone, 0f, 0.56f, 0.13f, 2.05f, 0.12f, 0.26f);
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < 4; col++)
                {
                    float x = -0.69f + col * 0.46f, y = 0.86f + row * 0.56f;
                    s.Box(dark, x, y + 0.13f, 0.161f, 0.34f, 0.3f, 0.01f);
                    Disc(s, dark, new Vector3(x, y + 0.28f, 0.156f), 0.17f, 0.01f, 1f, 0.6f);
                    s.Box(stone, x, y - 0.03f, 0.2f, 0.42f, 0.05f, 0.1f);
                    double roll = s.Rng.NextDouble();
                    if (roll < 0.78) s.SkullAt(new Vector3(x + s.R(-0.03f, 0.03f), y + 0.01f, 0.2f), s.R(-25f, 25f), 0.62f, s.R(-8f, 8f));
                    else if (roll < 0.9) s.Bone(new Vector3(x - 0.14f, y + 0.02f, 0.2f), new Vector3(x + 0.13f, y + 0.05f, 0.21f), 0.6f);
                }
            s.SkullAt(new Vector3(0f, 2.66f, 0.18f), 0f, 0.9f);
            s.Bone(new Vector3(-0.32f, 2.6f, 0.2f), new Vector3(0.32f, 2.78f, 0.2f), 0.8f);
            s.Bone(new Vector3(-0.32f, 2.78f, 0.2f), new Vector3(0.32f, 2.6f, 0.2f), 0.8f);
        }

        private static void WallFemurRack(Spot s)
        {
            string wood = Tinted(Mat.Wood, Hue.Rotwood), iron = Tinted(Mat.Steel, Hue.Iron);
            foreach (float x in new[] { -0.85f, 0.85f })
            {
                s.Box(wood, x, 1.25f, 0.07f, 0.1f, 2.5f, 0.12f);
                s.Box(wood, x, 0.05f, 0.25f, 0.14f, 0.1f, 0.5f);
            }
            for (int tier = 0; tier < 3; tier++)
            {
                float y = 0.55f + tier * 0.7f;
                s.Box(wood, 0f, y - 0.07f, 0.2f, 1.82f, 0.06f, 0.36f);
                foreach (float px in new[] { -0.5f, 0f, 0.5f }) s.Rod(iron, new Vector3(px, y - 0.04f, 0.05f), new Vector3(px, y + 0.3f, 0.38f), 0.012f, 4);
                int stack = 4 + s.Rng.Next(3);
                for (int k = 0; k < stack; k++)
                {
                    float z = 0.1f + (k % 3) * 0.09f, yy = y + 0.03f + (k / 3) * 0.08f, jitter = s.R(-0.04f, 0.04f);
                    s.Bone(new Vector3(-0.68f + jitter, yy, z), new Vector3(0.68f + jitter, yy + s.R(-0.02f, 0.02f), z), 1.15f);
                }
                if (tier < 2) s.SkullAt(new Vector3(tier == 0 ? 0.62f : -0.62f, y + 0.3f, 0.24f), tier == 0 ? -20f : 20f, 0.75f);
            }
            s.Box(wood, 0f, 2.5f, 0.12f, 1.95f, 0.1f, 0.2f);
            s.SkullAt(new Vector3(0f, 2.58f, 0.13f), 0f, 0.85f);
        }

        private static void WallBoneSconce(Spot s)
        {
            string iron = Tinted(Mat.Steel, Hue.Iron);
            s.Box(Tinted(Mat.Charnel, new Color(0.42f, 0.39f, 0.35f)), 0f, 1.78f, 0.04f, 0.42f, 0.62f, 0.08f);
            s.Rod(iron, new Vector3(0f, 1.62f, 0.07f), new Vector3(0f, 1.98f, 0.07f), 0.03f);
            foreach (float side in new[] { -1f, 1f })
            {
                s.Bone(new Vector3(side * 0.12f, 1.5f, 0.06f), new Vector3(side * 0.05f, 1.86f, 0.36f), 0.9f);
                for (int f = 0; f < 3; f++)
                {
                    var knuckle = new Vector3(side * (0.02f + f * 0.04f), 1.88f, 0.36f + (f - 1) * 0.04f);
                    s.Bone(knuckle, knuckle + new Vector3(side * 0.03f, 0.1f, 0.02f), 0.28f);
                }
            }
            var m = Matrix4x4.TRS(s.P(0f, 1.98f, 0.36f), s.Q(180f, 0f, 0f), Vector3.one * 0.3f) * Matrix4x4.Translate(new Vector3(0f, -0.5f, 0f));
            s.B.Add(SkullMesh(2), Tinted(Mat.Bone, Hue.OldBone), m);
            s.Candle(new Vector3(0f, 1.98f, 0.36f), 0.14f, 0.035f);
            s.Fire(new Vector3(0f, 2.18f, 0.36f), 0.16f, Dressing.Fire);
            for (int k = 0; k < 4; k++)
                s.Box(Tinted(Mat.Cloth, Dressing.Wax), s.R(-0.1f, 0.1f), 1.88f - k * 0.02f, 0.33f + s.R(-0.06f, 0.06f), 0.018f, s.R(0.05f, 0.14f), 0.018f);
        }

        private static void WallEpitaph(Spot s)
        {
            string stone = Tinted(Mat.Tomb, new Color(0.6f, 0.58f, 0.54f)), cut = Mat.Dark;
            s.Box(stone, 0f, 1.35f, 0.07f, 0.92f, 1.2f, 0.14f);
            Disc(s, stone, new Vector3(0f, 1.95f, 0f), 0.46f, 0.14f, 1f, 0.55f);
            for (int r = 0; r < 6; r++)
            {
                float w = r == 0 ? 0.5f : s.R(0.4f, 0.68f);
                s.Box(cut, s.R(-0.04f, 0.04f), 1.78f - r * 0.15f, 0.142f, w, r == 0 ? 0.045f : 0.025f, 0.006f);
            }
            foreach (float x in new[] { -0.56f, 0.56f })
            {
                s.Put(MeshKit.Cylinder(0.07f, 0.06f, 1.4f, 8), stone, new Vector3(x, 0.7f, 0.12f), Vector3.zero, Vector3.one);
                s.Box(stone, x, 0.66f, 0.12f, 0.2f, 0.08f, 0.2f);
                s.Box(stone, x, 2.13f, 0.12f, 0.2f, 0.08f, 0.2f);
            }
            s.Box(stone, 0f, 0.7f, 0.15f, 1.35f, 0.1f, 0.3f);
            s.SkullAt(new Vector3(0f, 2.18f, 0.15f), 0f, 0.6f);
            s.Bone(new Vector3(-0.3f, 0.82f, 0.22f), new Vector3(0.3f, 0.98f, 0.24f), 0.7f);
            s.Bone(new Vector3(-0.3f, 0.98f, 0.24f), new Vector3(0.3f, 0.82f, 0.22f), 0.7f);
            s.Candle(new Vector3(0.48f, 0.75f, 0.2f), 0.1f, 0.03f);
        }

        private static void WallManacles(Spot s)
        {
            string iron = Tinted(Mat.Steel, new Color(0.26f, 0.24f, 0.24f)), stain = Tinted(Mat.Dark, new Color(0.2f, 0.14f, 0.1f));
            s.Box(iron, 0f, 2.2f, 0.03f, 1.15f, 0.13f, 0.05f);
            s.Box(iron, 0f, 2.2f, 0.058f, 1.05f, 0.05f, 0.012f);
            var rivet = PropKit.Rivet(0.022f);
            foreach (float x in new[] { -0.5f, -0.17f, 0.17f, 0.5f })
                s.Put(rivet, iron, new Vector3(x, 2.2f, 0.055f), new Vector3(90f, 0f, 0f), Vector3.one);
            for (int k = 0; k < 4; k++)
            {
                float x = -0.22f + k * 0.15f + s.R(-0.03f, 0.03f), len = s.R(0.4f, 0.9f);
                s.Put(PropKit.Puddle(0.06f, k + 11, 0.002f, 10), stain, new Vector3(x, 2.14f - len / 2f, 0.004f + k * 0.0005f), new Vector3(90f, 0f, 0f), new Vector3(0.8f, 1f, len / 0.12f));
            }
            var shoulder = new Vector3[2];
            foreach (float side in new[] { -1f, 1f })
            {
                int i = side < 0f ? 0 : 1;
                var eye = new Vector3(side * 0.42f, 2.14f, 0.1f);
                Ring(s, iron, eye, 0.07f, 0.022f, new Vector3(0f, 0f, 90f));
                var cuff = new Vector3(side * 0.44f, 1.26f + i * 0.06f, 0.2f);
                Chain(s, iron, eye + Vector3.down * 0.07f, cuff + Vector3.up * 0.07f, 0.04f, 0.12f, 0.2f);
                s.Put(MeshKit.Cylinder(0.068f, 0.068f, 0.1f, 10), iron, cuff - new Vector3(0f, 0.05f, 0f), new Vector3(0f, 0f, side * 12f), Vector3.one);
                s.Box(iron, cuff.x + side * 0.07f, cuff.y, cuff.z, 0.04f, 0.06f, 0.05f);
                shoulder[i] = new Vector3(side * 0.17f, 0.74f, 0.24f);
                var elbow = new Vector3(side * 0.36f, 0.98f, 0.3f);
                s.Bone(cuff + Vector3.down * 0.03f, elbow, 0.55f);
                s.Bone(elbow, shoulder[i], 0.62f);
                foreach (float f in new[] { -0.03f, 0f, 0.03f })
                    s.Bone(cuff + new Vector3(f, 0.03f, 0f), cuff + new Vector3(f * 1.6f, 0.13f, 0.03f), 0.2f);
            }
            s.Bone(new Vector3(0f, 0.2f, 0.18f), new Vector3(0f, 0.74f, 0.17f), 0.55f);
            for (int r = 0; r < 4; r++)
            {
                float y = 0.66f - r * 0.07f, w = 0.12f - Mathf.Abs(r - 1.2f) * 0.012f;
                foreach (float side in new[] { -1f, 1f })
                {
                    var back = new Vector3(side * 0.02f, y, 0.17f);
                    var flank = new Vector3(side * w, y - 0.025f, 0.24f);
                    s.Bone(back, flank, 0.3f);
                    s.Bone(flank, new Vector3(side * 0.035f, y - 0.06f, 0.33f), 0.28f);
                }
            }
            s.Bone(shoulder[0], shoulder[1], 0.45f);
            s.SkullAt(new Vector3(0.04f, 0.86f, 0.27f), 14f, 1f, 38f);
            s.Put(MeshKit.Ball(0.13f, 8, 5), Tinted(Mat.Bone, Hue.OldBone), new Vector3(0f, 0.16f, 0.24f), Vector3.zero, new Vector3(1.4f, 0.6f, 0.9f));
            foreach (float side in new[] { -1f, 1f })
            {
                var knee = new Vector3(side * 0.17f, 0.38f, 0.52f);
                var foot = new Vector3(side * 0.22f, 0.05f, 0.78f);
                s.Bone(new Vector3(side * 0.1f, 0.15f, 0.28f), knee, 0.75f);
                s.Bone(knee, foot, 0.65f);
                s.Put(MeshKit.Cylinder(0.06f, 0.06f, 0.08f, 10), iron, foot + Vector3.up * 0.03f, new Vector3(90f, 0f, 0f), Vector3.one);
            }
            var staple = new Vector3(0f, 0.08f, 0.05f);
            Ring(s, iron, staple, 0.06f, 0.018f, new Vector3(0f, 0f, 90f));
            Chain(s, iron, staple + new Vector3(0f, 0f, 0.04f), new Vector3(-0.22f, 0.05f, 0.72f), 0f, 0.09f, 0.18f);
            Chain(s, iron, staple + new Vector3(0f, 0f, 0.04f), new Vector3(0.22f, 0.05f, 0.72f), 0f, 0.09f, 0.18f);
        }

        private static void WallCharnelFrieze(Spot s)
        {
            string stone = Tinted(Mat.Charnel, new Color(0.46f, 0.43f, 0.38f));
            s.Box(stone, 0f, 2.42f, 0.06f, 2.3f, 0.7f, 0.12f);
            s.Box(stone, 0f, 2.82f, 0.14f, 2.4f, 0.1f, 0.28f);
            s.Box(stone, 0f, 2.03f, 0.14f, 2.4f, 0.1f, 0.28f);
            for (int k = 0; k < 7; k++)
            {
                float x = -0.99f + k * 0.33f;
                if (k % 2 == 0) s.SkullAt(new Vector3(x, 2.24f, 0.13f), s.R(-6f, 6f), 0.95f);
                else
                {
                    s.Bone(new Vector3(x - 0.12f, 2.16f, 0.15f), new Vector3(x + 0.12f, 2.68f, 0.15f), 0.55f);
                    s.Bone(new Vector3(x + 0.12f, 2.16f, 0.15f), new Vector3(x - 0.12f, 2.68f, 0.15f), 0.55f);
                }
            }
            for (int k = 0; k < 12; k++)
                s.Bone(new Vector3(-1.1f + k * 0.2f, 1.98f, 0.27f), new Vector3(-1.1f + k * 0.2f, 1.7f - (k % 3) * 0.08f, 0.24f), 0.35f);
        }

        private static void WallCorkNet(Spot s)
        {
            string cord = Tinted(Mat.Cloth, CordHue), cork = Tinted(Mat.Wood, CorkHue), iron = Tinted(Mat.Steel, Hue.Rust), plank = Tinted(Mat.Wood, new Color(0.34f, 0.27f, 0.2f));
            const float w = 2.1f, top = 2.5f, bottom = 0.85f;
            const int cols = 9, rows = 7;
            s.Box(plank, 0f, top + 0.16f, 0.04f, w + 0.35f, 0.18f, 0.08f, 0f, 0f, 1.5f);
            var hooks = new[] { -1f, -0.5f, 0f, 0.5f, 1f };
            foreach (float x in hooks)
            {
                s.Rod(iron, new Vector3(x, top + 0.12f, 0.08f), new Vector3(x, top + 0.12f, 0.15f), 0.016f, 5);
                s.Rod(iron, new Vector3(x, top + 0.12f, 0.15f), new Vector3(x, top + 0.04f, 0.17f), 0.014f, 5);
                s.Put(PropKit.Rivet(0.02f), iron, new Vector3(x, top + 0.12f, 0.08f), new Vector3(90f, 0f, 0f), Vector3.one);
            }
            var node = new Vector3[cols + 1, rows + 1];
            for (int c = 0; c <= cols; c++)
                for (int r = 0; r <= rows; r++)
                {
                    float u = (float)c / cols, v = (float)r / rows;
                    float sag = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 4f)) * 0.1f;
                    float y = Mathf.Lerp(top + 0.03f - sag, bottom + 0.25f - Mathf.Sin(u * Mathf.PI) * 0.25f, v);
                    float pinch = 1f - 0.12f * v * v;
                    node[c, r] = new Vector3((u - 0.5f) * w * pinch + s.R(-0.025f, 0.025f), y + s.R(-0.02f, 0.02f), 0.16f + Mathf.Sin(u * Mathf.PI) * 0.16f * v);
                }
            var knot = MeshKit.Ball(0.022f, 4, 3);
            for (int c = 0; c <= cols; c++)
                for (int r = 0; r <= rows; r++)
                {
                    if (r < rows) s.Line(cord, node[c, r], node[c, r + 1], 0.012f, 4);
                    if (c < cols) s.Line(cord, node[c, r], node[c + 1, r], r == 0 ? 0.018f : 0.011f, r == 0 ? 5 : 4);
                    if (r > 0) s.PutLoose(knot, cord, node[c, r], Quaternion.identity, Vector3.one);
                }
            var bob = MeshKit.Cylinder(0.055f, 0.055f, 0.1f, 10);
            for (int c = 0; c <= cols; c += 2)
                s.Put(bob, cork, node[c, 0] + new Vector3(0.05f, -0.01f, 0.02f), new Vector3(0f, 0f, 90f), Vector3.one);
            var glass = node[6, 4] + new Vector3(0f, -0.02f, 0.14f);
            s.Put(MeshKit.Ball(0.17f, 12, 9), Tinted(Mat.Water, new Color(0.25f, 0.55f, 0.4f)), glass, Vector3.zero, Vector3.one);
            Ring(s, cord, glass, 0.172f, 0.012f, new Vector3(0f, 0f, 90f));
            Ring(s, cord, glass, 0.172f, 0.012f, new Vector3(90f, 0f, 0f));
            Ring(s, cord, glass, 0.172f, 0.012f, Vector3.zero);
            s.Line(cord, glass + Vector3.up * 0.17f, node[6, 3], 0.012f, 4);
            var catchAt = node[2, rows] + new Vector3(0f, -0.04f, 0.04f);
            s.Put(MeshKit.Ball(0.1f, 8, 6), Tinted(Mat.Tufa, ShellHue), catchAt, new Vector3(20f, 40f, 0f), new Vector3(1.3f, 0.5f, 1f));
            for (int k = 0; k < 5; k++)
            {
                int c = 1 + k * 2;
                var from = node[Mathf.Min(c, cols), s.Rng.Next(2, rows)] + new Vector3(0f, 0f, 0.02f);
                KelpDrape(s, from, s.R(0.4f, 0.8f));
            }
        }

        private static void KelpDrape(Spot s, Vector3 from, float length)
        {
            int segs = Mathf.CeilToInt(length / 0.16f);
            for (int k = 0; k < segs; k++)
            {
                float wave = Mathf.Sin(k * 1.1f + from.x * 3f) * 0.04f;
                s.Box(Tinted(Mat.Cloth, Hue.Kelp * (0.85f + 0.1f * (k % 2))), from.x + wave, from.y - k * 0.15f - 0.08f, from.z + 0.006f * k, 0.075f - k * 0.006f, 0.17f, 0.014f, 0f, 0f, wave * 150f);
            }
        }

        private static void WallPorthole(Spot s)
        {
            string brass = Tinted(Mat.Gold, BrassHue), shell = Tinted(Mat.Rubble, ShellHue);
            var c = new Vector3(0f, 1.65f, 0f);
            Disc(s, Tinted(Mat.SeaStone, new Color(0.3f, 0.36f, 0.34f)), c, 0.62f, 0.05f);
            Ring(s, brass, c + new Vector3(0f, 0f, 0.11f), 0.4f, 0.07f, new Vector3(90f, 0f, 0f));
            Ring(s, brass, c + new Vector3(0f, 0f, 0.2f), 0.34f, 0.035f, new Vector3(90f, 0f, 0f));
            Disc(s, Tinted(Mat.Water, new Color(0.08f, 0.22f, 0.22f)), c + new Vector3(0f, 0f, 0.1f), 0.33f, 0.02f);
            GlowAt(s, DiscMesh(0.26f, 0.01f), SeaGlow * 0.5f, c + new Vector3(0f, 0f, 0.125f), new Vector3(90f, 0f, 0f), Vector3.one);
            for (int k = 0; k < 10; k++)
            {
                float a = k * 36f * Mathf.Deg2Rad;
                s.Put(MeshKit.Cylinder(0.025f, 0.02f, 0.05f, 6), brass, c + new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f, 0.05f), new Vector3(90f, 0f, 0f), Vector3.one);
            }
            s.Box(brass, 0.47f, 0f + 1.65f, 0.18f, 0.12f, 0.14f, 0.08f);
            s.Rod(brass, new Vector3(-0.42f, 1.5f, 0.12f), new Vector3(-0.6f, 1.38f, 0.22f), 0.025f, 6);
            var barnacle = MeshKit.Lathe("wallBarnacle", new[] { new Vector2(0.035f, 0f), new Vector2(0.028f, 0.026f), new Vector2(0.014f, 0.04f), new Vector2(0f, 0.03f) }, 6);
            for (int k = 0; k < 16; k++)
            {
                float a = s.R(200f, 340f) * Mathf.Deg2Rad, d = s.R(0.46f, 0.66f);
                s.Put(barnacle, shell, c + new Vector3(Mathf.Cos(a) * d, Mathf.Sin(a) * d, 0.05f), new Vector3(90f + s.R(-15f, 15f), 0f, s.R(-15f, 15f)), Vector3.one * s.R(0.7f, 1.4f));
            }
            string rust = Tinted(Mat.Dark, new Color(0.25f, 0.18f, 0.12f));
            for (int k = 0; k < 5; k++)
            {
                float x = -0.16f + k * 0.08f + s.R(-0.02f, 0.02f), len = s.R(0.35f, 0.85f) * (k % 2 == 0 ? 1f : 0.7f);
                s.Put(PropKit.Puddle(0.05f, k, 0.002f, 10), rust, new Vector3(x, 1.04f - len / 2f, 0.004f + k * 0.0005f), new Vector3(90f, 0f, 0f), new Vector3(1f - k % 2 * 0.3f, 1f, len / 0.1f));
                s.Put(PropKit.Puddle(0.03f, k + 5, 0.002f, 8), rust, new Vector3(x, 1.04f - len, 0.006f), new Vector3(90f, 0f, 0f), new Vector3(1.2f, 1f, 1.5f));
            }
        }

        private static void WallAnchorChain(Spot s)
        {
            string iron = Tinted(Mat.Steel, Hue.Rust);
            foreach (float x in new[] { -0.95f, 0.95f })
            {
                s.Box(iron, x, 2.5f, 0.03f, 0.2f, 0.28f, 0.06f);
                s.Rod(iron, new Vector3(x, 2.5f, 0.05f), new Vector3(x, 2.48f, 0.24f), 0.03f);
                s.Rod(iron, new Vector3(x, 2.48f, 0.24f), new Vector3(x, 2.62f, 0.3f), 0.025f);
            }
            Chain(s, iron, new Vector3(-0.95f, 2.5f, 0.24f), new Vector3(0.95f, 2.5f, 0.24f), 0.65f, 0.16f);
            Chain(s, iron, new Vector3(0.95f, 2.48f, 0.24f), new Vector3(1.05f, 0.25f, 0.3f), 0.02f, 0.16f);
            for (int k = 0; k < 9; k++)
            {
                float a = k * 40f * Mathf.Deg2Rad, r = 0.22f + (k % 3) * 0.05f;
                s.Put(RingMesh(0.08f, 0.02f, 8), iron, new Vector3(0.95f + Mathf.Cos(a) * r, 0.04f + (k / 4) * 0.04f, 0.42f + Mathf.Sin(a) * r * 0.7f), Quaternion.Euler(s.R(-20f, 20f), k * 40f + 90f, 0f), new Vector3(1f, 1f, 1.5f));
            }
            s.Box(Tinted(Mat.Cloth, Hue.Kelp), -0.3f, 2.0f, 0.3f, 0.05f, 0.5f, 0.01f, 0f, 0f, 6f);
            s.Box(Tinted(Mat.Cloth, Hue.Kelp), 0.25f, 1.95f, 0.3f, 0.04f, 0.42f, 0.01f, 0f, 0f, -5f);
        }

        private static void WallCoralRelief(Spot s)
        {
            string stone = Tinted(Mat.SeaStone, new Color(0.36f, 0.4f, 0.38f)), carved = Tinted(Mat.Marble, new Color(0.62f, 0.68f, 0.62f)), coral = Tinted(Mat.Cloth, CoralHue), shell = Tinted(Mat.Rubble, ShellHue);
            s.Box(stone, 0f, 1.6f, 0.06f, 1.5f, 1.8f, 0.12f);
            s.Box(stone, 0f, 2.56f, 0.12f, 1.62f, 0.12f, 0.22f);
            s.Box(stone, 0f, 0.66f, 0.12f, 1.62f, 0.12f, 0.22f);
            var fishBody = MeshKit.Lathe("wallFish", new[] { new Vector2(0f, 0f), new Vector2(0.07f, 0.06f), new Vector2(0.1f, 0.2f), new Vector2(0.06f, 0.34f), new Vector2(0.02f, 0.4f) }, 8);
            foreach (var (x, y, tilt) in new[] { (-0.3f, 1.95f, 80f), (0.25f, 1.35f, -100f) })
            {
                s.Put(fishBody, carved, new Vector3(x, y, 0.13f), new Vector3(0f, 0f, tilt), new Vector3(1.5f, 1.5f, 0.45f));
                float dir = tilt > 0f ? 1f : -1f;
                s.Box(carved, x + dir * 0.62f, y, 0.15f, 0.18f, 0.24f, 0.04f, 0f, 0f, 45f);
                for (int f = 0; f < 3; f++) s.Box(carved, x + dir * (0.05f + f * 0.12f), y + 0.13f, 0.14f, 0.08f, 0.1f, 0.03f, 0f, 0f, dir * 30f);
                s.Box(Mat.Dark, x - dir * 0.04f, y + 0.03f, 0.18f, 0.025f, 0.025f, 0.01f);
            }
            for (int k = 0; k < 4; k++)
                Branch(s, coral, new Vector3(-0.65f + k * 0.42f, 0.72f, 0.2f), new Vector3(s.R(-0.3f, 0.3f), 1f, 0.15f), s.R(0.3f, 0.42f), 0.04f, 3, 30f);
            Branch(s, coral, new Vector3(0.6f, 2.5f, 0.18f), new Vector3(-0.3f, -1f, 0.2f), 0.3f, 0.035f, 3, 35f);
            var scallop = MeshKit.Lathe("wallScallop", new[] { new Vector2(0f, 0f), new Vector2(0.09f, 0.01f), new Vector2(0.1f, 0.025f), new Vector2(0f, 0.03f) }, 10, true, 180f);
            for (int k = 0; k < 5; k++)
                s.Put(scallop, shell, new Vector3(s.R(-0.6f, 0.6f), s.R(0.9f, 2.4f), 0.13f), new Vector3(90f, 0f, s.R(-30f, 30f)), Vector3.one * s.R(0.7f, 1.2f));
        }

        private static void WallShipsWheel(Spot s)
        {
            string wood = Tinted(Mat.Wood, new Color(0.42f, 0.28f, 0.16f)), brass = Tinted(Mat.Gold, BrassHue), rope = Tinted(Mat.Cloth, CordHue);
            var hub = new Vector3(0f, 1.7f, 0.32f);
            s.Box(wood, 0f, 1.25f, 0.06f, 0.24f, 1.3f, 0.12f);
            s.Rod(wood, new Vector3(0f, 1.7f, 0.1f), hub, 0.07f, 8);
            Ring(s, wood, hub, 0.5f, 0.045f, new Vector3(90f, 0f, 0f));
            Ring(s, brass, hub + new Vector3(0f, 0f, 0.02f), 0.36f, 0.015f, new Vector3(90f, 0f, 0f));
            s.Put(MeshKit.Cylinder(0.1f, 0.1f, 0.1f, 10), brass, hub - new Vector3(0f, 0f, 0.05f), new Vector3(90f, 0f, 0f), Vector3.one);
            for (int k = 0; k < 8; k++)
            {
                float a = (k * 45f + 12f) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                s.Rod(wood, hub + dir * 0.08f, hub + dir * 0.5f, 0.022f, 6);
                s.Put(MeshKit.Lathe("wallSpoke", new[] { new Vector2(0f, 0f), new Vector2(0.028f, 0.02f), new Vector2(0.022f, 0.1f), new Vector2(0.032f, 0.16f), new Vector2(0f, 0.2f) }, 6), wood, hub + dir * 0.5f, Quaternion.FromToRotation(Vector3.up, dir), Vector3.one);
            }
            for (int k = 0; k < 6; k++) Ring(s, rope, new Vector3(-0.65f, 0.9f + k * 0.035f, 0.14f), 0.16f - k * 0.004f, 0.022f, new Vector3(90f, 0f, 0f));
            s.Rod(Tinted(Mat.Steel, Hue.Iron), new Vector3(-0.65f, 1.12f, 0.02f), new Vector3(-0.65f, 1.1f, 0.2f), 0.02f, 4);
        }

        private static void WallLobsterPots(Spot s)
        {
            string wicker = Tinted(Mat.Wood, new Color(0.55f, 0.42f, 0.24f)), rope = Tinted(Mat.Cloth, CordHue), cork = Tinted(Mat.Wood, CorkHue);
            const float r = 0.33f, half = 0.36f;
            var skin = PropKit.Surface("wallPotNet", (u, v) => new Vector3((u - 0.5f) * half * 2f, Mathf.Sin(v * Mathf.PI) * r, Mathf.Cos(v * Mathf.PI) * r), 4, 8, false);
            var hoop = PropKit.Arc(r - 0.016f, r + 0.006f, -90f, 90f, 0.03f, 8);
            var slat = PropKit.Bevel(new Vector3(half * 2f, 0.025f, 0.07f), 0.008f);
            foreach (var (x, y, z, yaw) in new[] { (-0.45f, 0f, 0.36f, 0f), (0.32f, 0f, 0.38f, 10f), (-0.08f, 0.36f, 0.36f, -8f) })
            {
                var at = new Vector3(x, y, z);
                var turn = Quaternion.Euler(0f, yaw, 0f);
                s.Put(skin, Tinted(Mat.Cloth, CordHue * 0.55f), at + Vector3.up * 0.02f, turn, Vector3.one);
                for (int k = 0; k < 9; k++)
                    s.Put(slat, wicker, at + turn * new Vector3(0f, 0.0125f, -r + 0.035f + k * (r * 2f - 0.07f) / 8f), turn, Vector3.one);
                for (int k = -2; k <= 2; k++)
                    s.Put(hoop, wicker, at + turn * new Vector3(k * (half - 0.02f) / 2f, 0.02f, 0f), turn, Vector3.one);
                for (int k = 1; k < 6; k++)
                {
                    float a = k * Mathf.PI / 6f;
                    var off = new Vector3(0f, 0.02f + Mathf.Sin(a) * (r + 0.004f), Mathf.Cos(a) * (r + 0.004f));
                    s.Rod(rope, at + turn * (off + Vector3.left * half), at + turn * (off + Vector3.right * half), 0.007f, 4);
                }
                s.Put(MeshKit.Lathe("wallPotFunnel", new[] { new Vector2(0.15f, 0f), new Vector2(0.07f, 0.16f), new Vector2(0.06f, 0.18f), new Vector2(0.055f, 0.17f), new Vector2(0.13f, 0f) }, 8, false), wicker, at + turn * new Vector3(half, 0.17f, 0f), (turn * Quaternion.Euler(0f, 0f, 90f)).eulerAngles, Vector3.one);
                s.Put(DiscMesh(0.055f, 0.01f, 8), Mat.Dark, at + turn * new Vector3(half - 0.18f, 0.17f, 0f), (turn * Quaternion.Euler(0f, 0f, 90f)).eulerAngles, Vector3.one);
            }
            s.Put(MeshKit.Ball(0.11f, 8, 6), Tinted(Mat.Cloth, new Color(0.72f, 0.18f, 0.12f)), new Vector3(0.62f, 0.62f, 0.2f), Vector3.zero, new Vector3(1f, 1.3f, 1f));
            s.Rod(rope, new Vector3(0.62f, 0.75f, 0.2f), new Vector3(0.6f, 1.6f, 0.05f), 0.01f, 4);
            s.Rod(Tinted(Mat.Steel, Hue.Iron), new Vector3(0.6f, 1.6f, 0f), new Vector3(0.6f, 1.62f, 0.1f), 0.02f, 4);
            for (int k = 0; k < 3; k++) s.Put(MeshKit.Cylinder(0.04f, 0.04f, 0.09f, 8), cork, new Vector3(-0.75f + k * 0.08f, 0.04f, 0.6f), new Vector3(90f, k * 30f, 0f), Vector3.one);
        }
    }
}
