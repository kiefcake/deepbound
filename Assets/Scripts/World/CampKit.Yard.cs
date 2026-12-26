using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class CampKit
    {
        private static readonly Color Burlap = new Color(0.62f, 0.49f, 0.31f), Straw = new Color(0.78f, 0.64f, 0.36f), Rope = new Color(0.32f, 0.23f, 0.14f), TargetRed = new Color(0.62f, 0.12f, 0.09f), Bark = new Color(0.5f, 0.38f, 0.28f);

        private static void StrawTuft(Sink put, Vector3 at, Vector3 dir, int count, float length, int seed)
        {
            var rng = new System.Random(seed);
            var blade = MeshKit.Cylinder(0.0065f, 0.002f, length, 5);
            for (int i = 0; i < count; i++)
            {
                var spread = new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f);
                put(blade, Mat.Cloth, Straw, at + spread * 0.05f, Quaternion.FromToRotation(Vector3.up, (dir + spread * 1.1f).normalized));
            }
        }

        private static void Lashing(Sink put, string key, Vector3 at, Quaternion rotation, float halfX, float halfZ, int turns)
        {
            const float cord = 0.02f;
            var coil = Loft("Cord" + key, new[] { new Row(-cord * 0.55f, halfX - 0.01f, halfZ - 0.01f), new Row(-cord * 0.3f, halfX + 0.006f, halfZ + 0.006f), new Row(cord * 0.3f, halfX + 0.006f, halfZ + 0.006f), new Row(cord * 0.55f, halfX - 0.01f, halfZ - 0.01f) }, 20, 1, 1f);
            for (int i = 0; i < turns; i++)
                put(coil, Mat.Leather, Rope, at + rotation * Vector3.up * (i - (turns - 1) * 0.5f) * cord, rotation * Quaternion.Euler(0f, 0f, i % 2 == 0 ? 2f : -2f));
        }

        public static void DummyStand(Transform root)
        {
            var stand = MeshKit.Pivot(root, "Stand", Vector3.zero);
            var put = Into(stand, "Part");
            for (int i = 0; i < 2; i++)
            {
                var turn = Quaternion.Euler(0f, i * 90f + 45f, 0f);
                put(PropKit.Bevel(new Vector3(0.13f, 0.09f, 0.82f), 0.02f), Mat.Wood, Oak, Vector3.up * (0.045f + i * 0.012f), turn);
                foreach (float s in new[] { -1f, 1f })
                    Rod(put, turn * new Vector3(0f, 0.08f, s * 0.33f), turn * new Vector3(0f, 0.42f, s * 0.04f), 0.055f, Mat.Wood, Oak);
            }
            put(MeshKit.Lathe("campDummyPost", new[] { new Vector2(0.062f, 0.05f), new Vector2(0.056f, 0.5f), new Vector2(0.05f, 1.0f), new Vector2(0f, 1.0f) }, 14, false), Mat.Wood, Oak, Vector3.zero, Quaternion.identity);
            MeshKit.MergeParts(stand);
        }

        // body pivots at the hips, 0.9 m up, and faces +z.
        public static void DummyBody(Transform body)
        {
            var put = Into(body, "Part");
            var upright = Quaternion.identity;
            put(Loft("DummyTorso", new[]
            {
                new Row(-0.05f, 0.08f, 0.07f), new Row(-0.01f, 0.15f, 0.115f), new Row(0.06f, 0.185f, 0.142f), new Row(0.14f, 0.193f, 0.15f, 0.006f), new Row(0.22f, 0.19f, 0.146f), new Row(0.285f, 0.18f, 0.137f),
                new Row(0.35f, 0.198f, 0.15f), new Row(0.44f, 0.222f, 0.165f, -0.005f), new Row(0.53f, 0.248f, 0.158f), new Row(0.59f, 0.243f, 0.138f), new Row(0.64f, 0.185f, 0.112f), new Row(0.68f, 0.1f, 0.08f), new Row(0.71f, 0.06f, 0.055f),
            }, 28, 2, 0.8f), Mat.Cloth, Burlap, Vector3.zero, upright);
            Lashing(put, "Waist", Vector3.up * 0.285f, upright, 0.19f, 0.15f, 3);
            Lashing(put, "Neck", Vector3.up * 0.7f, upright, 0.062f, 0.057f, 2);
            StrawTuft(put, Vector3.down * 0.03f, Vector3.down, 16, 0.16f, 3);
            StrawTuft(put, Vector3.up * 0.7f, new Vector3(0f, 0.25f, 0.9f), 7, 0.1f, 4);

            put(MeshKit.Lathe("campDummyArms", new[] { new Vector2(0f, -0.56f), new Vector2(0.026f, -0.555f), new Vector2(0.03f, 0f), new Vector2(0.026f, 0.555f), new Vector2(0f, 0.56f) }, 12, false), Mat.Wood, Oak, Vector3.up * 0.54f, Quaternion.Euler(0f, 0f, 90f));
            foreach (float s in new[] { -1f, 1f })
            {
                var along = Quaternion.Euler(0f, 0f, -90f * s);
                put(Loft("DummySleeve", new[] { new Row(0f, 0.09f, 0.095f), new Row(0.06f, 0.098f, 0.098f), new Row(0.14f, 0.082f, 0.08f, 0.012f), new Row(0.22f, 0.07f, 0.068f, 0.014f), new Row(0.25f, 0.045f, 0.045f), new Row(0.28f, 0.058f, 0.056f) }, 18, 2, 0.95f), Mat.Cloth, Burlap, new Vector3(s * 0.17f, 0.54f, 0f), along);
                Lashing(put, "Cuff", new Vector3(s * 0.42f, 0.54f, 0f), along, 0.045f, 0.045f, 2);
                StrawTuft(put, new Vector3(s * 0.44f, 0.54f, 0f), new Vector3(s, -0.15f, 0f), 11, 0.12f, s > 0f ? 5 : 6);
            }

            put(Loft("DummyHead", new[]
            {
                new Row(0.7f, 0.06f, 0.055f), new Row(0.74f, 0.105f, 0.105f), new Row(0.8f, 0.132f, 0.14f), new Row(0.87f, 0.135f, 0.145f), new Row(0.94f, 0.118f, 0.125f), new Row(0.99f, 0.07f, 0.075f), new Row(1.005f, 0.02f, 0.02f),
            }, 20, 2, 0.95f), Mat.Cloth, Burlap, Vector3.zero, upright);
            foreach (float s in new[] { -1f, 1f })
                foreach (float tilt in new[] { -45f, 45f })
                    put(PropKit.Bevel(new Vector3(0.05f, 0.011f, 0.008f), 0.002f), Mat.Leather, Rope, new Vector3(s * 0.052f, 0.862f, 0.136f), Quaternion.Euler(0f, s * 18f, tilt));
            for (int i = 0; i < 5; i++)
                put(PropKit.Bevel(new Vector3(0.007f, 0.026f, 0.008f), 0.002f), Mat.Leather, Rope, new Vector3((i - 2) * 0.024f, 0.786f, 0.132f - Mathf.Abs(i - 2) * 0.004f), upright);

            var hat = Quaternion.Euler(-7f, 0f, 6f);
            put(MeshKit.Lathe("campDummyHelm", new[]
            {
                new Vector2(0.15f, 0.0f), new Vector2(0.235f, -0.035f), new Vector2(0.24f, -0.027f), new Vector2(0.155f, 0.02f), new Vector2(0.146f, 0.07f), new Vector2(0.115f, 0.125f), new Vector2(0.06f, 0.155f), new Vector2(0.016f, 0.163f), new Vector2(0f, 0.178f),
            }, 24, false), Mat.Steel, Iron, new Vector3(0f, 0.915f, 0f), hat);
            put(ItemKit.Torus(0.151f, 0.007f, 24, 5), Mat.Steel, Iron, new Vector3(0f, 0.915f, 0f) + hat * Vector3.up * 0.026f, hat);

            var target = new Vector3(0f, 0.45f, 0.158f);
            var face = Quaternion.Euler(90f, 0f, 0f);
            put(ItemKit.Tube(0.128f, 0.128f, 0.024f, 16), Mat.Wood, Oak, target, face);
            put(MeshKit.Cylinder(0.116f, 0.116f, 0.004f, 28), Mat.Cloth, TargetRed, target + Vector3.forward * 0.023f, face);
            put(MeshKit.Cylinder(0.078f, 0.078f, 0.004f, 24), Mat.Cloth, Straw, target + Vector3.forward * 0.025f, face);
            put(MeshKit.Cylinder(0.04f, 0.04f, 0.004f, 18), Mat.Cloth, TargetRed, target + Vector3.forward * 0.027f, face);
            Lashing(put, "Chest", Vector3.up * 0.45f, upright, 0.236f, 0.174f, 2);
            put(PropKit.Bevel(new Vector3(0.09f, 0.08f, 0.008f), 0.003f), Mat.Leather, Rope, new Vector3(-0.08f, 0.13f, 0.143f), Quaternion.Euler(0f, -12f, 8f));
            MeshKit.MergeParts(body);
        }

        // at is the knot the string ties to: a rope of garlic bulbs, or a cured ham.
        public static void Hanging(Sink put, Vector3 at, bool garlic)
        {
            if (!garlic)
            {
                put(MeshKit.Lathe("campHam", new[] { new Vector2(0f, -0.32f), new Vector2(0.05f, -0.31f), new Vector2(0.085f, -0.25f), new Vector2(0.088f, -0.18f), new Vector2(0.055f, -0.09f), new Vector2(0.024f, -0.045f), new Vector2(0.03f, -0.01f), new Vector2(0f, 0f) }, 16, false), Mat.Leather, Hide, at, Quaternion.identity);
                put(ItemKit.Torus(0.026f, 0.007f, 12, 4), Mat.Leather, Rope, at + Vector3.down * 0.045f, Quaternion.identity);
                return;
            }
            var bulb = MeshKit.Lathe("campGarlic", new[] { new Vector2(0f, -0.032f), new Vector2(0.024f, -0.028f), new Vector2(0.036f, -0.008f), new Vector2(0.028f, 0.014f), new Vector2(0.008f, 0.03f), new Vector2(0f, 0.045f) }, 12, false);
            put(MeshKit.Cylinder(0.008f, 0.008f, 0.3f, 6), Mat.Leather, Rope, at + Vector3.down * 0.3f, Quaternion.identity);
            for (int i = 0; i < 9; i++)
            {
                var turn = Quaternion.Euler(0f, i * 128f, 0f);
                put(bulb, Mat.Cloth, Straw, at + Vector3.down * (0.04f + i * 0.029f) + turn * Vector3.forward * 0.036f, turn * Quaternion.Euler(-28f, 0f, 0f));
            }
        }

        public static void Bucket(Sink put, Vector3 foot)
        {
            var upright = Quaternion.identity;
            put(MeshKit.Lathe("campBucket", new[] { new Vector2(0f, 0.02f), new Vector2(0.155f, 0.0f), new Vector2(0.2f, 0.32f), new Vector2(0.18f, 0.32f), new Vector2(0.17f, 0.26f), new Vector2(0f, 0.255f) }, 18, false), Mat.Wood, Oak, foot, upright);
            put(MeshKit.Cylinder(0.172f, 0.172f, 0.01f, 18), Mat.Water, Water, foot + Vector3.up * 0.262f, upright);
            foreach (float y in new[] { 0.07f, 0.25f }) put(ItemKit.Torus(0.156f + y * 0.14f, 0.009f, 20, 4), Mat.Steel, DarkIron, foot + Vector3.up * y, upright);
            put(ItemKit.Torus(0.195f, 0.008f, 20, 4, 180f), Mat.Steel, DarkIron, foot + Vector3.up * 0.3f, Quaternion.Euler(0f, 0f, 90f) * Quaternion.Euler(12f, 0f, 0f));
        }

        public static void Sack(Sink put, Vector3 foot, float yaw, float height)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            float h = height;
            put(Loft("Sack" + h.ToString("F2"), new[]
            {
                new Row(0f, 0.27f * h, 0.23f * h), new Row(0.06f * h, 0.35f * h, 0.29f * h), new Row(0.25f * h, 0.37f * h, 0.31f * h, 0.01f * h), new Row(0.48f * h, 0.33f * h, 0.27f * h, 0.02f * h), new Row(0.68f * h, 0.22f * h, 0.18f * h, 0.02f * h),
                new Row(0.77f * h, 0.085f * h, 0.075f * h, 0.03f * h), new Row(0.82f * h, 0.08f * h, 0.07f * h, 0.03f * h), new Row(0.9f * h, 0.17f * h, 0.09f * h, 0.04f * h), new Row(0.99f * h, 0.21f * h, 0.07f * h, 0.05f * h),
            }, 24, 2, 0.75f, lined: true), Mat.Cloth, Burlap, foot, turn);
            Lashing(put, "Sack" + h.ToString("F2"), foot + turn * new Vector3(0.03f * h, 0.795f * h, 0f), turn, 0.082f * h, 0.072f * h, 2);
        }

        public static void HearthStone(MeshKit.Batcher d, Vector3 at, Quaternion rotation, Vector3 size, int i) =>
            d.Add(PropKit.Rock(i, 0.14f), Mat.Rubble + "#" + ColorUtility.ToHtmlStringRGB(new Color(0.58f, 0.54f, 0.51f)), Matrix4x4.TRS(at, rotation, size));

        // foot is the ground under one end; along is the flat direction the log lies in.
        public static void LogSeat(MeshKit.Batcher d, Vector3 foot, Vector3 along, float length, int variant)
        {
            var put = Into(d);
            var lie = Quaternion.LookRotation(Vector3.up, along);
            var from = foot + Vector3.up * 0.27f;
            var rng = new System.Random(variant * 31 + 7);
            const int rings = 7;
            var bark = new Row[rings];
            for (int i = 0; i < rings; i++)
            {
                float swell = 0.232f + (float)rng.NextDouble() * 0.022f;
                bark[i] = new Row(length * i / (rings - 1f), swell, swell * 0.96f, ((float)rng.NextDouble() - 0.5f) * 0.02f, ((float)rng.NextDouble() - 0.5f) * 0.015f);
            }
            put(Loft("Log" + variant + "_" + length.ToString("F2"), bark, 18, 1, 0.92f), Mat.Wood, Bark, from, lie);
            foreach (bool far in new[] { false, true })
            {
                var end = from + along * (far ? length : 0f);
                var outward = far ? along : -along;
                var cap = Quaternion.FromToRotation(Vector3.up, outward);
                put(MeshKit.Lathe("campLogEnd", new[] { new Vector2(0.246f, -0.05f), new Vector2(0.238f, 0.004f), new Vector2(0.214f, 0.02f), new Vector2(0f, 0.022f) }, 18, false), Mat.Wood, Bark, end, cap);
                put(MeshKit.Cylinder(0.205f, 0.2f, 0.004f, 18), Mat.Wood, Oak, end + outward * 0.021f, cap);
                foreach (float r in new[] { 0.07f, 0.135f })
                    put(ItemKit.Torus(r, 0.004f, 18, 3), Mat.Wood, DarkOak, end + outward * 0.025f, cap);
            }
            var side = Vector3.Cross(Vector3.up, along);
            float stub = length * (0.3f + variant % 3 * 0.2f), s = variant % 2 == 0 ? 1f : -1f;
            Vector3 root = from + along * stub + side * s * 0.19f, grow = (side * s + Vector3.up * 0.35f + along * 0.3f).normalized;
            put(MeshKit.Lathe("campLogStub", new[] { new Vector2(0.075f, 0f), new Vector2(0.052f, 0.06f), new Vector2(0.046f, 0.13f), new Vector2(0f, 0.135f) }, 12, false), Mat.Wood, DarkOak, root, Quaternion.FromToRotation(Vector3.up, grow));
            foreach (float t in new[] { 0.18f, 0.82f })
                foreach (float e in new[] { -1f, 1f })
                    put(PropKit.Bevel(new Vector3(0.12f, 0.12f, 0.16f), 0.025f), Mat.Wood, DarkOak, new Vector3(0f, 0.05f, 0f) + foot + along * length * t + side * e * 0.19f, Quaternion.LookRotation(side) * Quaternion.Euler(e * 24f, 0f, 0f));
        }
    }
}
