using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class CampKit
    {
        public const float SheetHeight = 1.6f, InkDepth = 0.0035f;
        private const float SheetHalfX = 0.31f, SheetHalfY = 0.4f;

        // foot is the middle of the board on the ground: sheets hang on its +x face, 0.07 m behind the posts' centre line.
        public static void NoticeBoard(MeshKit.Batcher d, Vector3 foot)
        {
            var goods = IntoDecor(d);
            Sink put = (mesh, material, tint, at, rotation) => goods(mesh, material, tint, foot + at, rotation);
            var straight = Quaternion.identity;
            foreach (float y in new[] { 0.94f, 2.17f })
                put(PropKit.Bevel(new Vector3(0.07f, 0.1f, 2.8f), 0.014f), Mat.Wood, Color.white, new Vector3(-0.045f, y, 0f), straight);
            foreach (float s in new[] { -1f, 1f })
            {
                float z = s * 1.5f;
                put(PropKit.Bevel(new Vector3(0.26f, 0.2f, 0.26f), 0.02f), Mat.Steel, Iron, new Vector3(-0.1f, 0.1f, z), straight);
                Rod(put, new Vector3(0f, 2.2f, z), new Vector3(0.24f, 2.6f, z), 0.07f, Mat.Wood, Color.white);
                foreach (float y in new[] { 1.02f, 2.09f })
                {
                    put(PropKit.Bevel(new Vector3(0.012f, 0.05f, 0.34f), 0.004f), Mat.Steel, Iron, new Vector3(-0.008f + 0.012f, y, z - s * 0.2f), straight);
                    foreach (float r in new[] { 0.09f, 0.31f })
                        put(PropKit.Rivet(0.012f), Mat.Steel, Iron, new Vector3(0.009f, y, z - s * r), Quaternion.Euler(0f, 0f, -90f));
                }
            }

            // The roof board under these leans 12 degrees towards the reader; the shingles share its slope.
            var slope = Quaternion.Euler(0f, 0f, -12f);
            var eaves = new Vector3(-0.1f, 2.7f, 0f);
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 12; i++)
                {
                    float z = -1.61f + i * 0.2927f + (row % 2) * 0.05f - 0.025f;
                    float slip = ((i * 7 + row * 5) % 4) * 0.008f;
                    put(PropKit.Bevel(new Vector3(0.36f, 0.024f, 0.282f), 0.006f), Mat.Wood, Color.white, eaves + slope * new Vector3(0.31f - row * 0.3f + slip, 0.066f + row * 0.004f, z), slope * Quaternion.Euler(0f, 0f, -3.5f));
                }
            put(PropKit.Bevel(new Vector3(0.09f, 0.06f, 3.5f), 0.014f), Mat.Wood, Color.white, eaves + slope * new Vector3(-0.44f, 0.075f, 0f), slope);
        }

        // Local to the notice: x runs along the sheet, z comes out of the board. Low corners curl furthest.
        public static float SheetCurl(float x, float y)
        {
            float low = Mathf.Clamp01((SheetHeight - y) / SheetHalfY), high = Mathf.Clamp01((y - SheetHeight) / SheetHalfY), side = Mathf.Abs(x) / SheetHalfX;
            return 0.004f + 0.05f * Mathf.Pow(low, 3f) * (0.35f + 0.65f * side * side) + 0.02f * Mathf.Pow(high, 4f) * side * side * side;
        }

        public static Mesh NoticeSheet() => PropKit.Surface("noticeSheet", (u, v) =>
        {
            float x = Mathf.Lerp(-SheetHalfX, SheetHalfX, u), y = Mathf.Lerp(SheetHeight - SheetHalfY, SheetHeight + SheetHalfY, v);
            return new Vector3(x, y, SheetCurl(x, y));
        }, 10, 12, true);

        // Every line follows the paper, so the curl never hides a word.
        public static Mesh NoticeLine(float width, float y) => PropKit.Surface("noticeLine" + width.ToString("F2") + y.ToString("F2"), (u, v) =>
        {
            float x = Mathf.Lerp(-width * 0.5f, width * 0.5f, u), at = y + Mathf.Lerp(-0.0125f, 0.0125f, v);
            return new Vector3(x, at, SheetCurl(x, at) + InkDepth);
        }, 8, 1, false);

        // Pressed wax: a lip that spread unevenly round the flat the stamp left.
        public static Mesh WaxSeal() => PropKit.Surface("noticeSeal", (u, v) =>
        {
            float a = -u * Mathf.PI * 2f;
            float rim = 0.07f * (1f + 0.07f * Mathf.Sin(a * 3f + 0.6f) + 0.045f * Mathf.Sin(a * 5f + 2f));
            float r = v < 0.75f ? Mathf.Lerp(0f, 0.046f, v / 0.75f) : Mathf.Lerp(0.046f, rim, (v - 0.75f) / 0.25f);
            float h = v < 0.7f ? 0.009f : 0.009f + 0.009f * Mathf.Sin((v - 0.7f) / 0.3f * Mathf.PI) - 0.009f * Mathf.Clamp01((v - 0.9f) / 0.1f);
            return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, h);
        }, 20, 10, false);
    }
}
