using UnityEngine;
using UnityEngine.Rendering;

namespace Deepbound.Art
{
    public static class Dressing
    {
        public static readonly Color Wax = new Color(0.93f, 0.88f, 0.74f), Fire = new Color(1f, 0.62f, 0.25f) * 1.6f;

        public static GameObject Wear(Transform p, Mesh m, string mat, Color tint, Vector3 at, Vector3 euler = default, Vector3? scale = null)
        {
            var go = MeshKit.Part(p, "Garb", m, mat, at, euler, scale);
            ArtLibrary.Tint(go.GetComponent<Renderer>(), tint);
            return go;
        }

        public static void Glow(Transform p, Mesh m, Color glow, Vector3 at, Vector3 euler = default, Vector3? scale = null)
        {
            var r = MeshKit.Part(p, "GarbGlow", m, Mat.Glow, at, euler, scale).GetComponent<Renderer>();
            ArtLibrary.SetGlow(r, glow);
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        public static void Rod(Transform p, Vector3 a, Vector3 b, float r0, float r1, string mat, Color tint, int sides = 6)
        {
            var d = b - a;
            float len = d.magnitude;
            if (len < 0.001f) return;
            Wear(p, MeshKit.Cylinder(r0, r1, len, sides), mat, tint, a, Quaternion.FromToRotation(Vector3.up, d / len).eulerAngles);
        }

        public static void Strap(Transform p, Vector3 a, Vector3 b, float width, float thick, string mat, Color tint)
        {
            var d = b - a;
            Wear(p, MeshKit.Box(new Vector3(width, d.magnitude, thick)), mat, tint, (a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, d.normalized).eulerAngles);
        }

        public static void Chain(Transform p, Vector3 a, Vector3 b, float size, string mat, Color tint)
        {
            var d = b - a;
            int n = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / (size * 2.3f)));
            for (int i = 0; i < n; i++) Link(p, Vector3.Lerp(a, b, (i + 0.5f) / n), d, size, i % 2 == 1, mat, tint);
        }

        public static void Link(Transform p, Vector3 at, Vector3 along, float size, bool turned, string mat, Color tint)
        {
            var q = Quaternion.FromToRotation(Vector3.up, along.normalized) * Quaternion.Euler(0f, turned ? 90f : 0f, 0f) * Quaternion.Euler(90f, 0f, 0f);
            Wear(p, Ring(size, size * 0.28f), mat, tint, at, q.eulerAngles, new Vector3(1f, 1f, 1.5f));
        }

        public static void Candle(Transform p, Vector3 at, float height, float radius = 0.02f)
        {
            Wear(p, MeshKit.Cylinder(radius, radius * 0.9f, height, 8), Mat.Cloth, Wax, at);
            Glow(p, MeshKit.Ball(0.016f, 6, 4), Fire, at + new Vector3(0f, height + 0.022f, 0f), default, new Vector3(0.8f, 1.7f, 0.8f));
        }

        public static Mesh Ring(float major, float minor)
        {
            var pts = new Vector2[7];
            for (int i = 0; i < 7; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                pts[i] = new Vector2(major + Mathf.Cos(a) * minor, Mathf.Sin(a) * minor);
            }
            return MeshKit.Lathe("garbRing" + Mathf.RoundToInt(major * 1000f) + "_" + Mathf.RoundToInt(minor * 1000f), pts, 12);
        }

        public static Mesh Cone(string key, float radius, float height, int sides = 4) => MeshKit.Lathe(key, new[] { new Vector2(radius, 0f), new Vector2(0f, height) }, sides);

        public static float Range(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
    }
}
