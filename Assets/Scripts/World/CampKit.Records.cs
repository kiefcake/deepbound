using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class CampKit
    {
        public static readonly Color RecordStone = new Color(0.5f, 0.48f, 0.46f);
        private const float FaceDepth = 0.13f, CutDepth = 0.014f, CutHeight = 0.05f, Guard = 0.004f, FaceHalfZ = 0.48f, FaceLow = 0.47f, FaceHigh = 1.99f;

        // Word ends along each line, left to right as the reader sees them, in metres from the slab's middle.
        private static readonly float[][] Words =
        {
            new[] { -0.4f, -0.27f, -0.235f, -0.03f, 0.005f, 0.09f, 0.125f, 0.385f },
            new[] { -0.3f, -0.225f, -0.19f, 0.045f, 0.08f, 0.26f },
            new[] { -0.39f, -0.18f, -0.145f, -0.085f, -0.05f, 0.19f, 0.225f, 0.4f },
            new[] { -0.275f, -0.06f, -0.025f, 0.11f, 0.145f, 0.3f },
            new[] { -0.4f, -0.31f, -0.275f, -0.075f, -0.04f, 0.13f, 0.165f, 0.35f },
        };

        private static float CutY(int line) => 1.75f - line * 0.2f;

        // foot is the middle of the slab on the ground; the slab's own face is 0.11 m out along +x.
        public static void RecordsSlab(MeshKit.Batcher d, Vector3 foot)
        {
            var goods = IntoDecor(d);
            Sink put = (mesh, material, tint, at, rotation) => goods(mesh, material, tint, foot + at, rotation);
            var straight = Quaternion.identity;
            float below = FaceLow;
            for (int i = Words.Length - 1; i >= 0; i--)
            {
                float low = CutY(i) - CutHeight * 0.5f - Guard, high = CutY(i) + CutHeight * 0.5f + Guard;
                put(PlainFace(below, low), Mat.Marble, RecordStone, Vector3.zero, straight);
                put(CutLine(i), Mat.Marble, RecordStone, Vector3.zero, straight);
                for (int w = 0; w < Words[i].Length; w += 2) put(CutGilding(i, w), Mat.Gold, Color.white, Vector3.zero, straight);
                below = high;
            }
            put(PlainFace(below, FaceHigh), Mat.Marble, RecordStone, Vector3.zero, straight);

            put(PropKit.Bevel(new Vector3(0.52f, 0.08f, 1.36f), 0.022f), Mat.Marble, RecordStone, new Vector3(0f, 0.43f, 0f), straight);
            put(PropKit.Bevel(new Vector3(0.78f, 0.1f, 1.58f), 0.025f), Mat.Marble, RecordStone, new Vector3(0f, 0.05f, 0f), straight);
            foreach (float s in new[] { -1f, 1f })
            {
                float z = s * 0.545f;
                var shaft = MeshKit.Lathe("recordsShaft", new[]
                {
                    new Vector2(0.066f, 0f), new Vector2(0.07f, 0.025f), new Vector2(0.056f, 0.05f), new Vector2(0.047f, 0.07f), new Vector2(0.041f, 1.26f), new Vector2(0.05f, 1.28f), new Vector2(0.05f, 1.3f), new Vector2(0.068f, 1.36f),
                }, 14, false);
                put(PropKit.Bevel(new Vector3(0.15f, 0.07f, 0.16f), 0.012f), Mat.Marble, RecordStone, new Vector3(0.14f, 0.5f, z), straight);
                put(shaft, Mat.Marble, RecordStone, new Vector3(0.14f, 0.535f, z), straight);
                put(PropKit.Bevel(new Vector3(0.15f, 0.06f, 0.16f), 0.012f), Mat.Marble, RecordStone, new Vector3(0.14f, 1.925f, z), straight);
            }
            put(PropKit.Bevel(new Vector3(0.12f, 0.08f, 1.28f), 0.016f), Mat.Marble, RecordStone, new Vector3(0.15f, 1.995f, 0f), straight);

            put(PropKit.Bevel(new Vector3(0.33f, 0.135f, 1.35f), 0.02f), Mat.Marble, RecordStone, new Vector3(0f, 2.1f, 0f), straight);
            put(PropKit.Extrude("recordsGable", new[] { new Vector2(-0.64f, 0f), new Vector2(0.64f, 0f), new Vector2(0f, 0.27f) }, 0.2f), Mat.Marble, RecordStone, new Vector3(0f, 2.155f, 0f), straight);
            foreach (float s in new[] { -1f, 1f })
                Rod(put, new Vector3(0.02f, 2.175f, s * 0.67f), new Vector3(0.02f, 2.455f, 0f), 0.065f, Mat.Marble, RecordStone);
            put(PropKit.Arc(0.052f, 0.07f, 0f, 360f, 0.02f, 20), Mat.Gold, Color.white, new Vector3(0.108f, 2.255f, 0f), straight);
            put(MeshKit.Lathe("recordsBoss", new[] { new Vector2(0.036f, 0f), new Vector2(0.03f, 0.014f), new Vector2(0.016f, 0.023f), new Vector2(0f, 0.026f) }, 16, false), Mat.Gold, Color.white, new Vector3(0.1f, 2.255f, 0f), Quaternion.Euler(0f, 0f, -90f));

            // The two flames beside the plinth burn in these.
            foreach (float s in new[] { -1f, 1f })
            {
                put(PropKit.Bevel(new Vector3(0.1f, 0.13f, 0.02f), 0.006f), Mat.Steel, Iron, new Vector3(0.1f, 0.3f, s * 0.757f), straight);
                Rod(put, new Vector3(0.1f, 0.27f, s * 0.76f), new Vector3(0.1f, 0.41f, s * 0.85f), 0.02f, Mat.Steel, Iron);
                put(MeshKit.Lathe("recordsLamp", new[] { new Vector2(0f, 0f), new Vector2(0.03f, 0f), new Vector2(0.062f, 0.03f), new Vector2(0.07f, 0.062f), new Vector2(0.058f, 0.062f), new Vector2(0.04f, 0.045f), new Vector2(0f, 0.042f) }, 14, false),
                    Mat.Steel, Iron, new Vector3(0.1f, 0.41f, s * 0.85f), straight);
            }
        }

        private static float Cut(int line, float y, float x)
        {
            float down = 1f - Mathf.Abs(y - CutY(line)) / (CutHeight * 0.5f);
            var words = Words[line];
            for (int w = 0; w < words.Length && down > 0f; w += 2)
            {
                float along = Mathf.Min(x - words[w], words[w + 1] - x) / CutDepth;
                if (along > 0f) return CutDepth * Mathf.Min(down, Mathf.Min(1f, along));
            }
            return 0f;
        }

        private static float Knot(float[] knots, float t)
        {
            float f = Mathf.Clamp01(t) * (knots.Length - 1);
            int i = Mathf.Min((int)f, knots.Length - 2);
            return Mathf.Lerp(knots[i], knots[i + 1], f - i);
        }

        private static Mesh PlainFace(float low, float high) => PropKit.Surface("recordsPlain" + low.ToString("F3"), (u, v) =>
            new Vector3(FaceDepth, Mathf.Lerp(low, high, v), Mathf.Lerp(FaceHalfZ, -FaceHalfZ, u)), 1, 1, false);

        // The grid lines fall on the edges of every cut and just outside them, so the grooves come out sharp and the flat stone stays flat.
        private static Mesh CutLine(int line)
        {
            var words = Words[line];
            var across = new float[words.Length * 3 + 2];
            across[0] = -FaceHalfZ;
            across[across.Length - 1] = FaceHalfZ;
            for (int w = 0; w < words.Length; w++)
            {
                float inward = w % 2 == 0 ? 1f : -1f;
                int at = 1 + w * 3;
                across[at + (w % 2 == 0 ? 0 : 2)] = words[w] - Guard * inward;
                across[at + 1] = words[w];
                across[at + (w % 2 == 0 ? 2 : 0)] = words[w] + CutDepth * inward;
            }
            float half = CutHeight * 0.5f, y = CutY(line);
            var up = new[] { y - half - Guard, y - half, y, y + half, y + half + Guard };
            return PropKit.Surface("recordsLine" + line, (u, v) =>
            {
                float x = Knot(across, u), at = Knot(up, v);
                return new Vector3(FaceDepth - Cut(line, at, x), at, -x);
            }, across.Length - 1, up.Length - 1, false);
        }

        private static Mesh CutGilding(int line, int word)
        {
            float from = Words[line][word], to = Words[line][word + 1], y = CutY(line);
            var across = new[] { from, from + CutDepth, to - CutDepth, to };
            return PropKit.Surface("recordsGilt" + line + "_" + word, (u, v) =>
            {
                float x = Knot(across, u), at = y + (v - 0.5f) * CutHeight;
                return new Vector3(FaceDepth - Cut(line, at, x) + 0.0015f, at, -x);
            }, 3, 2, false);
        }
    }
}
