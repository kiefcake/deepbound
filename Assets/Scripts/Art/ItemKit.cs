using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public static class ItemKit
    {
        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        public static readonly Color Gold = new Color(1f, 0.78f, 0.36f), DarkGold = new Color(0.72f, 0.52f, 0.24f), Silver = new Color(0.82f, 0.84f, 0.88f),
            BlackIron = new Color(0.2f, 0.2f, 0.23f), Ivory = new Color(0.92f, 0.88f, 0.76f), Oxblood = new Color(0.45f, 0.06f, 0.07f);

        private static string K(params float[] v)
        {
            var s = new System.Text.StringBuilder();
            foreach (var f in v) s.Append(f.ToString("F4")).Append('_');
            return s.ToString();
        }

        public static Mesh Orb(float radius, int segments = 20, int rings = 14)
        {
            var profile = new Vector2[rings + 1];
            for (int i = 0; i <= rings; i++)
            {
                float a = Mathf.PI * i / rings;
                profile[i] = new Vector2(Mathf.Sin(a) * radius, -Mathf.Cos(a) * radius);
            }
            return MeshKit.Lathe("orb" + K(radius), profile, segments, false);
        }

        public static Mesh Tube(float bottom, float top, float height, int segments = 8)
        {
            if (segments <= 4) return MeshKit.Cylinder(bottom, top, height, segments);
            int segs = segments <= 6 ? 12 : Mathf.Max(segments * 2, 20);
            float bev = Mathf.Min(height * 0.18f, Mathf.Max(bottom, top) * 0.25f, 0.004f);
            var profile = new List<Vector2> { new Vector2(0f, 0f) };
            if (bottom > 0.0005f) { profile.Add(new Vector2(Mathf.Max(0f, bottom - bev), 0f)); profile.Add(new Vector2(bottom, bev)); }
            if (top > 0.0005f) { profile.Add(new Vector2(top, height - bev)); profile.Add(new Vector2(Mathf.Max(0f, top - bev), height)); }
            else profile.Add(new Vector2(0f, height));
            if (top > 0.0005f) profile.Add(new Vector2(0f, height));
            return MeshKit.Lathe("tube" + K(bottom, top, height) + segs, profile.ToArray(), segs, false);
        }

        public static Mesh Torus(float radius, float thickness, int segments = 32, int tube = 10, float sweep = 360f)
        {
            var profile = new Vector2[tube + 1];
            for (int i = 0; i <= tube; i++)
            {
                float a = i / (float)tube * Mathf.PI * 2f;
                profile[i] = new Vector2(radius + Mathf.Cos(a) * thickness, Mathf.Sin(a) * thickness);
            }
            return MeshKit.Lathe("torus" + K(radius, thickness, sweep) + segments, profile, segments, false, sweep);
        }

        public static Mesh Lathe(string key, Vector2[] profile, int segments, bool flat = true, float sweep = 360f)
        {
            if (segments < 8) return MeshKit.Lathe(key, profile, segments, flat, sweep);
            return MeshKit.Lathe("hq" + key, Smooth(profile), Mathf.Max(segments * 2, 24), false, sweep);
        }

        private static Vector2[] Smooth(Vector2[] p)
        {
            if (p.Length < 3) return p;
            var o = new List<Vector2> { p[0] };
            for (int i = 0; i < p.Length - 1; i++)
            {
                var a = p[i]; var b = p[i + 1];
                if (i > 0) o.Add(Vector2.Lerp(a, b, 0.25f));
                if (i < p.Length - 2) o.Add(Vector2.Lerp(a, b, 0.75f));
            }
            o.Add(p[p.Length - 1]);
            return o.ToArray();
        }

        public static Mesh Slab(Vector3 size)
        {
            float r = Mathf.Min(Mathf.Min(Mathf.Min(size.x, size.y), size.z) * 0.38f, 0.006f);
            if (r < 0.0006f) return MeshKit.Box(size);
            string key = "slab" + K(size.x, size.y, size.z);
            if (Cache.TryGetValue(key, out var cached)) return cached;
            var h = size * 0.5f;
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float[] Coords(float half) => new[] { -half, -half + r * 0.5f, -half + r, half - r, half - r * 0.5f, half };
            void Face(Vector3 n, Vector3 u, Vector3 v)
            {
                var cu = Coords(Mathf.Abs(Vector3.Dot(u, h)));
                var cv = Coords(Mathf.Abs(Vector3.Dot(v, h)));
                float depth = Mathf.Abs(Vector3.Dot(n, h));
                int start = verts.Count;
                for (int j = 0; j < 6; j++)
                    for (int i = 0; i < 6; i++)
                    {
                        var p = n * depth + u * cu[i] + v * cv[j];
                        var inner = new Vector3(Mathf.Clamp(p.x, -h.x + r, h.x - r), Mathf.Clamp(p.y, -h.y + r, h.y - r), Mathf.Clamp(p.z, -h.z + r, h.z - r));
                        var d = p - inner;
                        var nn = d.sqrMagnitude > 1e-12f ? d.normalized : n;
                        verts.Add(inner + nn * r);
                        normals.Add(nn);
                        uvs.Add(new Vector2(i / 5f, j / 5f));
                    }
                for (int j = 0; j < 5; j++)
                    for (int i = 0; i < 5; i++)
                    {
                        int a = start + j * 6 + i;
                        tris.Add(a); tris.Add(a + 6); tris.Add(a + 1);
                        tris.Add(a + 1); tris.Add(a + 6); tris.Add(a + 7);
                    }
            }
            Face(Vector3.forward, Vector3.left, Vector3.up);
            Face(Vector3.back, Vector3.right, Vector3.up);
            Face(Vector3.up, Vector3.right, Vector3.forward);
            Face(Vector3.down, Vector3.left, Vector3.forward);
            Face(Vector3.right, Vector3.forward, Vector3.up);
            Face(Vector3.left, Vector3.back, Vector3.up);
            var mesh = new Mesh { name = key };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            Cache[key] = mesh;
            return mesh;
        }

        public static Mesh Gem(float radius, float height, int facets = 10) =>
            MeshKit.Lathe("gem" + K(radius, height) + facets, new[]
            {
                new Vector2(0f, -height * 0.62f), new Vector2(radius, 0f), new Vector2(radius * 0.96f, height * 0.08f),
                new Vector2(radius * 0.62f, height * 0.3f), new Vector2(0f, height * 0.32f),
            }, facets, true);

        public static Mesh Cabochon(float radius, float height) =>
            MeshKit.Lathe("cab" + K(radius, height), new[]
            {
                new Vector2(0f, 0f), new Vector2(radius, 0f), new Vector2(radius * 0.96f, height * 0.35f),
                new Vector2(radius * 0.78f, height * 0.72f), new Vector2(radius * 0.45f, height * 0.94f), new Vector2(0f, height),
            }, 24, false);

        public static Mesh Thorn(float radius, float length) =>
            MeshKit.Lathe("thorn" + K(radius, length), new[]
            {
                new Vector2(0f, 0f), new Vector2(radius, 0f), new Vector2(radius * 0.7f, length * 0.35f),
                new Vector2(radius * 0.32f, length * 0.75f), new Vector2(0f, length),
            }, 12, false);

        private static GameObject Metal(Transform p, string name, Mesh mesh, Color tint, Vector3 at, Vector3 euler = default, Vector3? size = null)
        {
            var part = MeshKit.Part(p, name, mesh, Mat.Gold, at, euler, size);
            ArtLibrary.Tint(part.GetComponent<Renderer>(), tint);
            return part;
        }

        private static GameObject Glow(Transform p, string name, Mesh mesh, Color glow, Vector3 at, Vector3 euler = default, Vector3? size = null)
        {
            var part = MeshKit.Part(p, name, mesh, Mat.Glow, at, euler, size);
            ArtLibrary.SetGlow(part.GetComponent<Renderer>(), glow);
            return part;
        }

        public static Transform Setting(Transform parent, string name, Vector3 at, Vector3 euler, float radius, Color gem, Color metal, int prongs = 6)
        {
            var s = MeshKit.Pivot(parent, name, at, euler);
            Metal(s, "Bezel", Torus(radius * 1.02f, radius * 0.16f, 28, 8), metal, Vector3.zero, new Vector3(90f, 0f, 0f));
            Metal(s, "Cup", Tube(radius * 0.7f, radius * 1.05f, radius * 0.45f, 12), metal * 0.8f, new Vector3(0f, 0f, -radius * 0.45f), new Vector3(90f, 0f, 0f));
            for (int i = 0; i < prongs; i++)
            {
                float a = i * Mathf.PI * 2f / prongs;
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                Metal(s, "Prong" + i, Orb(radius * 0.17f, 10, 6), metal * 1.1f, dir * radius * 1.04f + Vector3.forward * radius * 0.18f, Vector3.zero, new Vector3(1f, 1f, 1.4f));
            }
            Glow(s, "Stone", Gem(radius * 0.92f, radius * 1.1f), gem * 1.15f, Vector3.forward * radius * 0.12f, new Vector3(90f, 0f, 0f));
            Glow(s, "Fire", Orb(radius * 0.32f, 10, 6), Color.Lerp(gem, Color.white, 0.55f) * 1.6f, Vector3.forward * radius * 0.3f);
            return s;
        }

        public static void Rivets(Transform parent, string name, Vector3 center, Vector3 normal, float radius, int count, float size, Color tint, float phase = 0f)
        {
            var rot = Quaternion.FromToRotation(Vector3.up, normal);
            for (int i = 0; i < count; i++)
            {
                float a = phase + i * Mathf.PI * 2f / count;
                var local = rot * new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                Metal(parent, name + i, Orb(size, 10, 6), tint, center + local, Vector3.zero, new Vector3(1f, 1f, 1f));
            }
        }

        public static void Filigree(Transform parent, string name, Vector3 center, Vector3 euler, float radius, int loops, float wire, Color tint)
        {
            var f = MeshKit.Pivot(parent, name, center, euler);
            Metal(f, "Band", Torus(radius, wire, 36, 8), tint, Vector3.zero);
            for (int i = 0; i < loops; i++)
            {
                float a = i * 360f / loops;
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                Metal(f, "Curl" + i, Torus(radius * 0.16f, wire * 0.8f, 18, 6), tint * 1.05f, dir * (radius + radius * 0.12f), new Vector3(90f, a, 0f));
                Metal(f, "Bead" + i, Orb(wire * 1.6f, 8, 6), tint * 1.15f, Quaternion.Euler(0f, a + 180f / loops, 0f) * Vector3.forward * radius);
            }
        }

        public static void Chain(Transform parent, string name, Vector3 from, Vector3 to, float link, Color tint)
        {
            var d = to - from;
            int n = Mathf.Max(2, Mathf.RoundToInt(d.magnitude / (link * 1.5f)));
            var rot = Quaternion.LookRotation(d.normalized);
            for (int i = 0; i < n; i++)
            {
                var at = Vector3.Lerp(from, to, (i + 0.5f) / n);
                var e = (rot * Quaternion.Euler(0f, 0f, i % 2 == 0 ? 0f : 90f)).eulerAngles;
                Metal(parent, name + i, Torus(link * 0.5f, link * 0.14f, 16, 6), tint, at, e + new Vector3(0f, 90f, 0f), new Vector3(1f, 1f, 1.6f));
            }
        }

        public static void Tassel(Transform parent, string name, Vector3 at, float length, Color thread, Color cap)
        {
            var t = MeshKit.Pivot(parent, name, at, Vector3.zero);
            Metal(t, "Cap", Tube(length * 0.12f, length * 0.06f, length * 0.2f, 12), cap, new Vector3(0f, -length * 0.2f, 0f));
            Metal(t, "Knot", Orb(length * 0.1f, 12, 8), cap * 1.1f, Vector3.zero);
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36f * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a) * 0.12f, -1f, Mathf.Sin(a) * 0.12f).normalized;
                var start = new Vector3(Mathf.Cos(a) * length * 0.08f, -length * 0.2f, Mathf.Sin(a) * length * 0.08f);
                var strand = MeshKit.Part(t, "Strand" + i, Tube(length * 0.022f, length * 0.012f, length * 0.8f, 6), Mat.Cloth, start, Quaternion.FromToRotation(Vector3.up, dir).eulerAngles);
                ArtLibrary.Tint(strand.GetComponent<Renderer>(), thread * (0.85f + 0.15f * (i % 3)));
            }
        }

        public static void Engrave(Transform parent, string name, Vector3 center, Vector3 euler, float radius, float wire, Color tint, int studs = 12)
        {
            var e = MeshKit.Pivot(parent, name, center, euler);
            Metal(e, "Line", Torus(radius, wire, 36, 6), tint, Vector3.zero);
            for (int i = 0; i < studs; i++)
            {
                float a = i * Mathf.PI * 2f / studs;
                Metal(e, "Stud" + i, Orb(wire * 1.4f, 8, 6), tint * 1.15f, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius);
            }
        }
    }
}
