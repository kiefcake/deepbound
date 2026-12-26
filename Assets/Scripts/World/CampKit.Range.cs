using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class CampKit
    {
        private static readonly Color PaintBone = new Color(0.68f, 0.62f, 0.5f), PaintDark = new Color(0.16f, 0.13f, 0.11f);

        // Bale bands share the rails' plain wood, and a butt's lacing its straw: each other tint would be one more renderer per square or target.
        // The bevelled block is what arrows and players meet; the bulging straw over it is only drawn. Its length runs along local z.
        public static void StrawBale(MeshKit.Batcher d, Vector3 centre, Vector3 size, Quaternion turn, int seed)
        {
            Into(d)(PropKit.Bevel(size, 0.05f), Mat.Cloth, Straw, centre, turn);
            var goods = IntoDecor(d);
            float hx = size.x * 0.5f, hy = size.y * 0.5f, hz = size.z * 0.5f, band = hz * 0.45f;
            var lie = turn * Quaternion.Euler(90f, 0f, 0f);
            Row At(float z, float swell) => new Row(z, hx + swell, hy + swell);
            goods(Loft("Bale" + size.x.ToString("F2") + size.z.ToString("F2"), new[]
            {
                At(-hz, 0.012f), At(-band - 0.13f, 0.022f), At(-band, 0.004f), At(0f, 0.028f), At(band, 0.004f), At(band + 0.13f, 0.022f), At(hz, 0.012f),
            }, 16, 1, 0.15f), Mat.Cloth, Straw, centre, lie);
            var withy = Loft("BaleBand" + size.x.ToString("F2"), new[] { At(-0.018f, 0.002f), At(0f, 0.02f), At(0.018f, 0.002f) }, 16, 1, 0.15f);
            foreach (float s in new[] { -1f, 1f }) goods(withy, Mat.Wood, Color.white, centre + turn * new Vector3(0f, 0f, s * band), lie);

            // Loose stalks only along the upper edge and the face towards the shooters (local -x): the wall hides the rest.
            var rng = new System.Random(seed);
            float Any(float half) => ((float)rng.NextDouble() * 2f - 1f) * half;
            var stalk = MeshKit.Cylinder(0.007f, 0.004f, 0.2f, 3);
            for (int i = 0; i < 18; i++)
            {
                float along = Any(hz - 0.12f);
                bool edge = i % 3 != 0;
                var from = edge ? new Vector3(-hx * 0.96f, hy * 0.96f, along) : new Vector3(-hx - 0.02f, Any(hy * 0.7f), along);
                var lay = edge ? new Vector3(-0.5f + Any(0.4f), 0.35f + Any(0.4f), Any(1f)) : new Vector3(-0.05f, Any(0.5f), i % 2 == 0 ? 1f : -1f);
                goods(stalk, Mat.Cloth, Straw, centre + turn * from, turn * Quaternion.FromToRotation(Vector3.up, lay.normalized));
            }
        }

        public static void ArrowTub(MeshKit.Batcher d, Vector3 foot)
        {
            var put = IntoDecor(d);
            put(MeshKit.Lathe("campArrowTub", new[] { new Vector2(0f, 0f), new Vector2(0.13f, 0f), new Vector2(0.16f, 0.42f), new Vector2(0.14f, 0.42f), new Vector2(0.125f, 0.1f), new Vector2(0f, 0.1f) }, 16, false), Mat.Wood, Color.white, foot, Quaternion.identity);
            foreach (float y in new[] { 0.09f, 0.34f }) put(ItemKit.Torus(0.132f + y * 0.072f, 0.01f, 20, 4), Mat.Steel, Iron, foot + Vector3.up * y, Quaternion.identity);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 51f;
                var lean = Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(9f + i % 3 * 2f, 0f, 0f);
                Arrow(put, foot + Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.11f, 0.035f + i % 2 * 0.03f), lean * Vector3.up, 0.74f, Mat.Wood, Color.white);
            }
        }

        // The fletching sits at the far end of along.
        private static void Arrow(Sink put, Vector3 from, Vector3 along, float length, string shaft, Color tint)
        {
            var turn = Quaternion.FromToRotation(Vector3.up, along);
            put(MeshKit.Cylinder(0.007f, 0.007f, length, 5), shaft, tint, from, turn);
            for (int k = 0; k < 3; k++)
                put(MeshKit.Box(new Vector3(0.004f, 0.11f, 0.032f)), Mat.Cloth, Straw, from + turn * (Quaternion.Euler(0f, k * 120f, 0f) * new Vector3(0f, length - 0.08f, 0.02f)), turn * Quaternion.Euler(0f, k * 120f, 0f));
        }

        // Local to the target: the sledge rides the rails, the easel leans behind the butt.
        public static void TargetEasel(Transform root, float length, float width)
        {
            var put = Into(root, "Easel");
            foreach (float s in new[] { -1f, 1f }) put(PropKit.Bevel(new Vector3(length, 0.09f, 0.1f), 0.02f), Mat.Wood, Color.white, new Vector3(0f, 0.05f, s * (width - 0.1f) * 0.5f), Quaternion.identity);
            for (int i = 0; i < 5; i++)
                put(PropKit.Bevel(new Vector3(length / 5f - 0.012f, 0.05f, width), 0.01f), Mat.Wood, Color.white, new Vector3((i - 2) * length / 5f, 0.13f, 0f), Quaternion.identity);
            foreach (float s in new[] { -1f, 1f }) Rod(put, new Vector3(s * 0.36f, 0.15f, 0.02f), new Vector3(s * 0.24f, 1.14f, -0.05f), 0.07f, Mat.Wood, Color.white);
            Rod(put, new Vector3(0f, 0.15f, -0.25f), new Vector3(0f, 1.08f, -0.09f), 0.07f, Mat.Wood, Color.white);
            Rod(put, new Vector3(-0.31f, 0.55f, -0.01f), new Vector3(0.31f, 0.55f, -0.01f), 0.055f, Mat.Wood, Color.white);
            Rod(put, new Vector3(-0.33f, 1.1f, -0.05f), new Vector3(0.33f, 1.1f, -0.05f), 0.06f, Mat.Wood, Color.white);
        }

        // Local to the pivot the butt rocks on; its middle is 0.35 m above that and its front faces +z.
        public static void TargetButt(Transform face)
        {
            var put = Into(face, "Butt");
            var middle = new Vector3(0f, 0.35f, 0f);
            var forward = Quaternion.Euler(90f, 0f, 0f);
            put(MeshKit.Lathe("campButt", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(0.545f, 0.02f), new Vector2(0.55f, 0.045f), new Vector2(0.53f, 0.06f), new Vector2(0.55f, 0.075f), new Vector2(0.55f, 0.105f),
                new Vector2(0.53f, 0.12f), new Vector2(0.55f, 0.135f), new Vector2(0.545f, 0.16f), new Vector2(0.52f, 0.18f), new Vector2(0f, 0.18f),
            }, 32, false), Mat.Cloth, Straw, middle, forward);
            for (int i = 0; i < 12; i++)
            {
                var spoke = Quaternion.Euler(0f, 0f, i * 30f + 15f);
                put(PropKit.Bevel(new Vector3(0.022f, 0.014f, 0.19f), 0.004f), Mat.Cloth, Straw, middle + spoke * Vector3.up * 0.55f + Vector3.forward * 0.09f, spoke);
                put(PropKit.Bevel(new Vector3(0.022f, 0.05f, 0.012f), 0.004f), Mat.Cloth, Straw, middle + spoke * Vector3.up * 0.53f + Vector3.forward * 0.183f, spoke);
            }
            var rings = new[] { PaintBone, PaintDark, PaintBone, TargetRed };
            for (int i = 0; i < rings.Length; i++)
            {
                float r = 0.5f - i * 0.12f;
                put(MeshKit.Lathe("campButtRing" + i, new[] { new Vector2(r, 0f), new Vector2(r - 0.004f, 0.008f), new Vector2(0f, 0.008f) }, 32, true), Mat.Cloth, rings[i], middle + Vector3.forward * (0.18f + i * 0.005f), forward);
            }
            Arrow(put, middle + new Vector3(0.13f, 0.1f, 0.15f), new Vector3(0.1f, 0.12f, 1f).normalized, 0.5f, Mat.Cloth, Straw);
            Arrow(put, middle + new Vector3(-0.2f, -0.16f, 0.15f), new Vector3(-0.08f, 0.16f, 1f).normalized, 0.5f, Mat.Cloth, Straw);
        }

        // Two peaked shells, one before and one behind, on a gilt band; the origin is the middle of the rim.
        public static void Mitre(Sink put, Color cloth)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                float yaw = s > 0f ? 0f : 180f;
                var turn = Quaternion.Euler(0f, yaw, 0f);
                put(MitreShell("mitreHorn", 0f, 1f, 0f, 1f, 0f, 14, 8), Mat.Cloth, cloth, Vector3.zero, turn);
                put(MitreShell("mitreStripe", 0.44f, 0.56f, 0.12f, 0.97f, 0.006f, 3, 8), Mat.Gold, Color.white, Vector3.zero, turn);
                put(MitreShell("mitreBand", 0f, 1f, 0f, 0.14f, 0.007f, 14, 1), Mat.Gold, Color.white, Vector3.zero, turn);
            }
            put(ItemKit.Torus(0.028f, 0.007f, 14, 5), Mat.Gold, Color.white, new Vector3(0f, 0.25f, 0.128f), Quaternion.Euler(80f, 0f, 0f));
        }

        private static Mesh MitreShell(string key, float fromU, float toU, float fromV, float toV, float lift, int nu, int nv) => PropKit.Surface(key, (u, v) =>
        {
            float side = Mathf.Lerp(fromU, toU, u), up = Mathf.Lerp(fromV, toV, v), angle = Mathf.PI * (1f - side), middle = 1f - Mathf.Abs(side * 2f - 1f);
            float top = 0.2f + 0.26f * Mathf.Pow(middle, 0.8f), swell = 1f + 0.16f * Mathf.Sin(up * Mathf.PI * 0.8f), close = 1f - 0.75f * up * up * middle;
            return new Vector3(Mathf.Cos(angle) * (0.165f * swell + lift), top * up, Mathf.Sin(angle) * (0.115f * swell * close + lift));
        }, nu, nv, true);
    }
}
