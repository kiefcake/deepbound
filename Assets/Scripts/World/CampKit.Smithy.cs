using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class CampKit
    {
        private static readonly Color Block = new Color(0.46f, 0.43f, 0.4f), PaleBlock = new Color(0.52f, 0.49f, 0.45f), Water = new Color(0.12f, 0.22f, 0.26f), Hide = new Color(0.5f, 0.34f, 0.24f);

        private static void Courses(Sink put, Vector3 foot, Vector3 size, int rows, float blockLength, int seed)
        {
            const float joint = 0.014f, depth = 0.16f;
            var rng = new System.Random(seed);
            float high = size.y / rows;
            put(MeshKit.Box(new Vector3(size.x - depth, size.y - 0.02f, size.z - depth)), Mat.Dark, new Color(0.03f, 0.025f, 0.02f), foot + Vector3.up * size.y * 0.5f, Quaternion.identity);
            for (int row = 0; row < rows; row++)
                for (int side = 0; side < 4; side++)
                {
                    bool alongX = side % 2 == 0;
                    float s = side < 2 ? 1f : -1f;
                    // Alternate courses run through at the corners, so the joints bond like laid stone.
                    float run = (alongX ? size.x : size.z) - ((row % 2 == 0) == alongX ? 0f : depth * 2f);
                    float reach = (alongX ? size.z : size.x) * 0.5f - depth * 0.5f;
                    int count = Mathf.Max(1, Mathf.RoundToInt(run / blockLength));
                    float skew = count > 1 ? ((row + side) % 2 == 0 ? 0.06f : -0.06f) : 0f;
                    float from = -run * 0.5f;
                    for (int i = 0; i < count; i++)
                    {
                        float to = i == count - 1 ? run * 0.5f : -run * 0.5f + run * (i + 1f) / count + skew * (i % 2 == 0 ? 1f : -1f);
                        float proud = (float)rng.NextDouble() * 0.014f, mid = (from + to) * 0.5f, length = to - from - joint;
                        var at = new Vector3(alongX ? mid : s * (reach + proud), (row + 0.5f) * high, alongX ? s * (reach + proud) : mid);
                        var block = alongX ? new Vector3(length, high - joint, depth) : new Vector3(depth, high - joint, length);
                        put(PropKit.Bevel(block, 0.022f), Mat.Marble, rng.Next(3) == 0 ? PaleBlock : Block, foot + at, Quaternion.identity);
                        from = to;
                    }
                }
        }

        private static void HollowTub(Sink put, Vector3 foot, Vector3 size, float wall, float waterDrop, string material, Color tint)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                put(PropKit.Bevel(new Vector3(size.x, size.y, wall), 0.02f), material, tint, foot + new Vector3(0f, size.y * 0.5f, s * (size.z - wall) * 0.5f), Quaternion.identity);
                put(PropKit.Bevel(new Vector3(wall, size.y, size.z - wall * 1.6f), 0.02f), material, tint, foot + new Vector3(s * (size.x - wall) * 0.5f, size.y * 0.5f, 0f), Quaternion.identity);
            }
            put(MeshKit.Box(new Vector3(size.x - wall * 1.5f, 0.02f, size.z - wall * 1.5f)), Mat.Water, Water, foot + Vector3.up * (size.y - waterDrop), Quaternion.identity);
        }

        private static void Tongs(Sink put, Vector3 at, Quaternion lie)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                Rod(put, at + lie * new Vector3(s * 0.045f, 0f, -0.3f), at + lie * new Vector3(-s * 0.008f, 0f, 0.1f), 0.016f, Mat.Steel, Iron);
                Rod(put, at + lie * new Vector3(-s * 0.008f, 0f, 0.1f), at + lie * new Vector3(-s * 0.034f, 0f, 0.15f), 0.02f, Mat.Steel, Iron);
                Rod(put, at + lie * new Vector3(-s * 0.034f, 0f, 0.15f), at + lie * new Vector3(-s * 0.008f, 0f, 0.22f), 0.018f, Mat.Steel, Iron);
            }
            put(PropKit.Rivet(0.016f), Mat.Steel, Iron, at + lie * new Vector3(0f, 0.008f, 0.09f), lie);
        }

        public static void Horseshoe(Sink put, Vector3 at, Quaternion facing) =>
            put(ItemKit.Torus(0.062f, 0.012f, 18, 6, 280f), Mat.Steel, Iron, at, facing * Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, -140f, 0f));

        // Returns the glowing bed under the coals, which flares when a smith works the hearth.
        public static Renderer Forge(MeshKit.Batcher d, Transform lights, Vector3 at, Color ember)
        {
            var put = Into(d);
            var upright = Quaternion.identity;
            Courses(put, at, new Vector3(1.8f, 1.24f, 1.4f), 4, 0.46f, 11);
            foreach (float s in new[] { -1f, 1f })
            {
                put(PropKit.Bevel(new Vector3(1.92f, 0.16f, 0.32f), 0.025f), Mat.Marble, PaleBlock, at + new Vector3(0f, 1.32f, s * 0.6f), upright);
                put(PropKit.Bevel(new Vector3(0.34f, 0.16f, 0.88f), 0.025f), Mat.Marble, PaleBlock, at + new Vector3(s * 0.79f, 1.32f, 0f), upright);
            }
            Courses(put, at + new Vector3(0f, 1.4f, -0.58f), new Vector3(1.7f, 0.66f, 0.26f), 2, 0.42f, 23);

            foreach (float s in new[] { -1f, 1f })
            {
                var post = at + new Vector3(s * 0.78f, 1.4f, 0.58f);
                PostIron(put, post, 0.7f);
            }
            put(PropKit.Bevel(new Vector3(1.78f, 0.1f, 0.07f), 0.012f), Mat.Steel, DarkIron, at + new Vector3(0f, 2.1f, 0.6f), upright);
            put(PropKit.Bevel(new Vector3(1.78f, 0.1f, 0.07f), 0.012f), Mat.Steel, DarkIron, at + new Vector3(0f, 2.1f, -0.7f), upright);
            foreach (float s in new[] { -1f, 1f })
                put(PropKit.Bevel(new Vector3(0.07f, 0.1f, 1.24f), 0.012f), Mat.Steel, DarkIron, at + new Vector3(s * 0.855f, 2.1f, -0.05f), upright);
            put(Loft("ForgeHood", new[]
            {
                new Row(2.12f, 0.87f, 0.66f, 0f, -0.05f), new Row(2.3f, 0.79f, 0.61f, 0f, -0.08f), new Row(2.62f, 0.58f, 0.5f, 0f, -0.18f), new Row(3.0f, 0.44f, 0.44f, 0f, -0.3f),
            }, 28, 2, 0.16f, lined: true), Mat.Steel, Iron, at, upright);
            put(Loft("ForgeCollar", new[] { new Row(2.96f, 0.44f, 0.44f, 0f, -0.3f), new Row(2.97f, 0.475f, 0.475f, 0f, -0.3f), new Row(3.07f, 0.475f, 0.475f, 0f, -0.3f), new Row(3.08f, 0.4f, 0.4f, 0f, -0.3f) }, 28, 1, 0.14f), Mat.Steel, DarkIron, at, upright);
            for (int i = 0; i < 9; i++)
            {
                float x = -0.76f + i * 0.19f;
                put(PropKit.Rivet(0.016f), Mat.Steel, Iron, at + new Vector3(x, 2.1f, 0.634f), Quaternion.Euler(90f, 0f, 0f));
                if (i < 7) put(PropKit.Rivet(0.016f), Mat.Steel, Iron, at + new Vector3(0.889f, 2.1f, -0.62f + i * 0.19f), Quaternion.Euler(0f, 0f, -90f));
            }

            var door = at + new Vector3(-0.35f, 0.72f, 0.71f);
            put(PropKit.Bevel(new Vector3(0.52f, 0.42f, 0.05f), 0.014f), Mat.Steel, DarkIron, door, upright);
            put(PropKit.Bevel(new Vector3(0.42f, 0.32f, 0.04f), 0.012f), Mat.Steel, Iron, door + Vector3.forward * 0.02f, upright);
            put(ItemKit.Torus(0.04f, 0.009f, 14, 5), Mat.Steel, DarkIron, door + new Vector3(0.12f, -0.01f, 0.05f), Quaternion.Euler(90f, 0f, 0f));

            var bed = PropKit.Glow(lights, "ForgeCoals", ItemKit.Orb(0.5f, 24, 12), ember, at + new Vector3(0f, 1.33f, 0f), Vector3.zero, new Vector3(1.18f, 0.2f, 0.8f));
            CoalBed(put, lights, at + new Vector3(0f, 1.38f, 0f), new Vector2(0.56f, 0.36f), 46, 31);
            Props.AddFlame(lights, at + new Vector3(-0.12f, 1.4f, 0.02f), 0.9f, new Color(1f, 0.5f, 0.18f), 0f, 1f, false, light: false);
            Props.AddFlame(lights, at + new Vector3(0.24f, 1.4f, -0.08f), 0.6f, new Color(1f, 0.5f, 0.18f), 0f, 1f, false, light: false);
            Rod(put, at + new Vector3(0.7f, 1.45f, 0.24f), at + new Vector3(0.15f, 1.4f, 0.1f), 0.026f, Mat.Steel, DarkIron);

            Bellows(put, at + new Vector3(0.94f, 0.98f, -0.02f), at.y);
            var trough = at + new Vector3(0.2f, 0f, 1.35f);
            HollowTub(put, trough, new Vector3(1.2f, 0.62f, 0.56f), 0.1f, 0.09f, Mat.Marble, Block);
            Tongs(put, trough + new Vector3(-0.3f, 0.64f, 0.02f), Quaternion.Euler(0f, 18f, 0f));
            Tongs(put, trough + new Vector3(0.02f, 0.64f, 0.0f), Quaternion.Euler(0f, 196f, 0f));
            return bed;
        }

        private static void PostIron(Sink put, Vector3 foot, float height)
        {
            put(MeshKit.Lathe("campForgePost" + height.ToString("F2"), new[]
            {
                new Vector2(0.07f, 0f), new Vector2(0.07f, 0.04f), new Vector2(0.036f, 0.08f), new Vector2(0.032f, height * 0.46f), new Vector2(0.052f, height * 0.5f), new Vector2(0.032f, height * 0.54f),
                new Vector2(0.036f, height - 0.08f), new Vector2(0.06f, height - 0.03f), new Vector2(0.06f, height),
            }, 14, false), Mat.Steel, DarkIron, foot, Quaternion.identity);
        }

        private static Mesh BellowsBoard(float grow, float thick)
        {
            const int n = 22;
            var outline = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                float along = 0.5f - 0.5f * Mathf.Cos(a);
                float wide = Mathf.Sin(a) * Mathf.Lerp(0.16f, 0.32f, along) * grow;
                outline[i] = new Vector2(wide, 0.04f + along * 0.72f * Mathf.Lerp(1f, grow, 0.5f));
            }
            return PropKit.Extrude("campBellows" + grow.ToString("F3"), outline, thick, true);
        }

        private static void Bellows(Sink put, Vector3 nozzle, float ground)
        {
            // Extrude runs along local x; this turns the outline flat, narrow end at the nozzle.
            var flat = Quaternion.LookRotation(Vector3.back, Vector3.right);
            const float open = 20f;
            const int folds = 7;
            put(BellowsBoard(1f, 0.035f), Mat.Wood, DarkOak, nozzle, flat);
            for (int i = 0; i < folds; i++)
            {
                var tilt = Quaternion.Euler(0f, 0f, open * (i + 0.8f) / (folds + 0.6f));
                put(BellowsBoard(i % 2 == 0 ? 0.95f : 0.84f, 0.03f), Mat.Leather, i % 2 == 0 ? Hide : Rope, nozzle + Vector3.up * 0.03f, tilt * flat);
            }
            var top = Quaternion.Euler(0f, 0f, open);
            put(BellowsBoard(1f, 0.035f), Mat.Wood, Oak, nozzle + Vector3.up * 0.05f, top * flat);
            put(MeshKit.Lathe("campTuyere", new[] { new Vector2(0f, -0.12f), new Vector2(0.03f, -0.12f), new Vector2(0.034f, 0.0f), new Vector2(0.07f, 0.1f), new Vector2(0.075f, 0.14f), new Vector2(0f, 0.14f) }, 14, false),
                Mat.Steel, DarkIron, nozzle + new Vector3(0f, 0.025f, 0f), Quaternion.Euler(0f, 0f, -90f));
            var hinge = nozzle + Vector3.up * 0.05f;
            foreach (float z in new[] { -0.12f, 0.12f })
                Rod(put, hinge + top * new Vector3(0.18f, 0.024f, z * 0.6f), hinge + top * new Vector3(0.7f, 0.024f, z), 0.03f, Mat.Wood, DarkOak);
            Rod(put, hinge + top * new Vector3(0.6f, 0.04f, 0f), hinge + top * new Vector3(0.98f, 0.06f, 0f), 0.038f, Mat.Wood, Oak);
            foreach (float z in new[] { -0.2f, 0.2f })
            {
                Rod(put, new Vector3(nozzle.x + 0.6f, ground, nozzle.z + z * 1.25f), new Vector3(nozzle.x + 0.55f, nozzle.y - 0.03f, nozzle.z + z), 0.06f, Mat.Wood, DarkOak);
                Rod(put, new Vector3(nozzle.x + 0.16f, ground, nozzle.z + z * 0.9f), new Vector3(nozzle.x + 0.2f, nozzle.y - 0.03f, nozzle.z + z * 0.7f), 0.06f, Mat.Wood, DarkOak);
                Rod(put, new Vector3(nozzle.x + 0.18f, ground + 0.3f, nozzle.z + z * 0.86f), new Vector3(nozzle.x + 0.59f, ground + 0.3f, nozzle.z + z * 1.17f), 0.045f, Mat.Wood, DarkOak);
            }
            Rod(put, new Vector3(nozzle.x + 0.57f, nozzle.y - 0.05f, nozzle.z - 0.28f), new Vector3(nozzle.x + 0.57f, nozzle.y - 0.05f, nozzle.z + 0.28f), 0.055f, Mat.Wood, DarkOak);
        }

        // Returns the wheel, which turns about its own y axis with the crank on it.
        public static Transform Grindstone(MeshKit.Batcher d, Transform lights, Vector3 at)
        {
            var put = Into(d);
            var axle = at + Vector3.up * 0.78f;
            foreach (float s in new[] { -1f, 1f })
            {
                foreach (float z in new[] { -1f, 1f })
                    Rod(put, at + new Vector3(s * 0.23f, 0f, z * 0.36f), axle + new Vector3(s * 0.19f, -0.02f, z * 0.035f), 0.075f, Mat.Wood, DarkOak);
                Rod(put, at + new Vector3(s * 0.225f, 0.24f, -0.27f), at + new Vector3(s * 0.225f, 0.24f, 0.27f), 0.055f, Mat.Wood, Oak);
                put(PropKit.Bevel(new Vector3(0.1f, 0.1f, 0.16f), 0.018f), Mat.Wood, Oak, axle + Vector3.right * s * 0.19f, Quaternion.identity);
                put(PropKit.Arc(0.03f, 0.044f, -90f, 90f, 0.05f, 8), Mat.Steel, DarkIron, axle + new Vector3(s * 0.19f, 0.022f, 0f), Quaternion.identity);
            }
            HollowTub(put, at + Vector3.up * 0.27f, new Vector3(0.34f, 0.17f, 0.62f), 0.04f, 0.04f, Mat.Wood, Oak);

            var wheel = MeshKit.Pivot(lights, "GrindWheel", axle, new Vector3(0f, 0f, 90f));
            var turn = Into(wheel, "Part");
            var sandstone = new Color(0.62f, 0.66f, 0.74f);
            turn(MeshKit.Lathe("campGrindstone", new[]
            {
                new Vector2(0f, -0.045f), new Vector2(0.2f, -0.047f), new Vector2(0.325f, -0.053f), new Vector2(0.34f, -0.04f), new Vector2(0.336f, 0f), new Vector2(0.34f, 0.04f), new Vector2(0.325f, 0.053f), new Vector2(0.2f, 0.047f), new Vector2(0f, 0.045f),
            }, 36, false), Mat.Tufa, sandstone, Vector3.zero, Quaternion.identity);
            foreach (float s in new[] { -1f, 1f })
            {
                turn(PropKit.Bevel(new Vector3(0.13f, 0.02f, 0.13f), 0.008f), Mat.Steel, Iron, Vector3.up * s * 0.056f, Quaternion.identity);
                foreach (float x in new[] { -0.042f, 0.042f })
                    foreach (float z in new[] { -0.042f, 0.042f })
                        turn(PropKit.Rivet(0.011f), Mat.Steel, DarkIron, new Vector3(x, s * 0.064f, z), Quaternion.Euler(s > 0f ? 0f : 180f, 0f, 0f));
            }
            turn(MeshKit.Cylinder(0.02f, 0.02f, 0.56f, 12), Mat.Steel, DarkIron, Vector3.down * 0.3f, Quaternion.identity);
            Rod(turn, new Vector3(0f, -0.29f, 0f), new Vector3(0.17f, -0.31f, 0f), 0.028f, Mat.Steel, DarkIron);
            turn(MeshKit.Lathe("campCrankGrip", new[] { new Vector2(0f, 0f), new Vector2(0.02f, 0.004f), new Vector2(0.026f, 0.06f), new Vector2(0.02f, 0.12f), new Vector2(0f, 0.125f) }, 12, false), Mat.Wood, Oak, new Vector3(0.17f, -0.31f, 0f), Quaternion.Euler(180f, 0f, 0f));
            MeshKit.MergeParts(wheel);
            return wheel;
        }
    }
}
