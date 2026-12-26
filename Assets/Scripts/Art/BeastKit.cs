using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deepbound.Art
{
    public static class BeastKit
    {
        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();
        private static readonly Dictionary<Vector3Int, Vector3> WeldSum = new Dictionary<Vector3Int, Vector3>();
        private static readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
        private static readonly List<Vector2> U = new List<Vector2>();
        private static readonly List<int> T = new List<int>();

        public static string K(params float[] v)
        {
            var s = new System.Text.StringBuilder();
            foreach (var f in v) s.Append(f.ToString("F4")).Append('_');
            return s.ToString();
        }

        private static bool Cached(ref string key, string prefix, out Mesh mesh)
        {
            key = prefix + key;
            if (Cache.TryGetValue(key, out mesh)) return true;
            V.Clear(); N.Clear(); U.Clear(); T.Clear();
            return false;
        }

        private static void Tri(int a, int b, int c, Vector3 outward)
        {
            var n = Vector3.Cross(V[b] - V[a], V[c] - V[a]);
            if (n.sqrMagnitude < 1e-18f) return;
            if (Vector3.Dot(n, outward) >= 0f) { T.Add(a); T.Add(b); T.Add(c); }
            else { T.Add(a); T.Add(c); T.Add(b); }
        }

        private static void Quad(int a, int b, int c, int d, Vector3 outward)
        {
            Tri(a, b, d, outward);
            Tri(a, d, c, outward);
        }

        private static int Add(Vector3 p, Vector3 n, Vector2 uv)
        {
            V.Add(p); N.Add(n); U.Add(uv);
            return V.Count - 1;
        }

        private static Mesh Finish(string key, bool recalc)
        {
            var mesh = new Mesh { name = key };
            if (V.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(V);
            mesh.SetUVs(0, U);
            mesh.SetTriangles(T, 0);
            if (recalc)
            {
                mesh.RecalculateNormals();
                Weld(mesh);
            }
            else mesh.SetNormals(N);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            Cache[key] = mesh;
            return mesh;
        }

        private static Vector3Int Q(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 20000f), Mathf.RoundToInt(p.y * 20000f), Mathf.RoundToInt(p.z * 20000f));

        private static void Weld(Mesh mesh)
        {
            var v = mesh.vertices;
            var n = mesh.normals;
            WeldSum.Clear();
            for (int i = 0; i < v.Length; i++)
            {
                var k = Q(v[i]);
                WeldSum[k] = WeldSum.TryGetValue(k, out var s) ? s + n[i] : n[i];
            }
            for (int i = 0; i < v.Length; i++)
            {
                var s = WeldSum[Q(v[i])];
                float m = s.magnitude;
                // Vector3.normalized returns zero under 1e-5, which leaves black specks where seam normals nearly cancel.
                if (m > 1e-12f) n[i] = s / m;
            }
            mesh.normals = n;
            WeldSum.Clear();
        }

        private static int Lod(int count, int floor) => count > floor ? Mathf.Max(floor, Mathf.RoundToInt(count * 0.7f)) : count;

        private static Vector3 Unit(Vector3 v)
        {
            float m = v.magnitude;
            return m > 1e-12f ? v / m : Vector3.zero;
        }

        private static Vector3 Perp(Vector3 v) => Vector3.Cross(v, Mathf.Abs(v.y) < 0.9f ? Vector3.up : Vector3.right).normalized;

        public static Mesh Sweep(string key, IList<Vector3> pts, IList<float> rx, IList<float> ry, int sides, Vector3? up = null, bool caps = true, bool closed = false)
        {
            if (Cached(ref key, "sw", out var hit)) return hit;
            float widest = 0f;
            for (int i = 0; i < rx.Count; i++) widest = Mathf.Max(widest, Mathf.Max(rx[i], ry[i]));
            sides = widest < 0.011f ? Mathf.Min(sides, 4) : Lod(sides, 5);
            int n = pts.Count + (closed ? 1 : 0);
            Vector3 P(int i) => pts[closed ? i % pts.Count : i];
            float RX(int i) => rx[closed ? i % pts.Count : i];
            float RY(int i) => ry[closed ? i % pts.Count : i];
            var tan = new Vector3[n];
            var sd = new Vector3[n];
            var nr = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                var d = closed ? P(i + 1) - P(i == 0 ? pts.Count - 1 : i - 1) : P(Mathf.Min(i + 1, n - 1)) - P(Mathf.Max(i - 1, 0));
                tan[i] = d.sqrMagnitude > 1e-20f ? Unit(d) : i > 0 ? tan[i - 1] : Vector3.up;
            }
            for (int i = 0; i < n; i++)
            {
                var s = up.HasValue ? Vector3.Cross(up.Value, tan[i]) : Vector3.zero;
                if (s.sqrMagnitude < 1e-6f) s = i == 0 ? Perp(tan[0]) : sd[i - 1] - Vector3.Dot(sd[i - 1], tan[i]) * tan[i];
                sd[i] = s.normalized;
                nr[i] = Vector3.Cross(tan[i], sd[i]);
            }
            float maxR = 0.001f;
            for (int i = 0; i < n; i++) maxR = Mathf.Max(maxR, Mathf.Max(RX(i), RY(i)));
            float circ = Mathf.PI * 2f * maxR, len = 0f;
            int stride = sides + 1;
            for (int i = 0; i < n; i++)
            {
                if (i > 0) len += Vector3.Distance(P(i), P(i - 1));
                int i0 = Mathf.Max(i - 1, 0), i1 = Mathf.Min(i + 1, n - 1);
                float span = Vector3.Distance(P(i0), P(i1));
                float slope = span > 1e-6f ? (RX(i1) + RY(i1) - RX(i0) - RY(i0)) * 0.5f / span : 0f;
                float ax = Mathf.Max(RX(i), 1e-4f), ay = Mathf.Max(RY(i), 1e-4f);
                for (int j = 0; j <= sides; j++)
                {
                    float a = j * Mathf.PI * 2f / sides, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    var nn = (sd[i] * (c / ax) + nr[i] * (s / ay)).normalized - tan[i] * slope;
                    Add(P(i) + sd[i] * (c * RX(i)) + nr[i] * (s * RY(i)), nn.normalized, new Vector2(j / (float)sides * circ * MeshKit.UvPerMetre, len * MeshKit.UvPerMetre));
                }
            }
            for (int i = 0; i < n - 1; i++)
                for (int j = 0; j < sides; j++)
                {
                    int a = i * stride + j;
                    Quad(a, a + stride, a + 1, a + stride + 1, N[a] + N[a + stride + 1]);
                }
            if (caps && !closed)
            {
                Cap(P(0), -tan[0], sd[0], nr[0], RX(0), RY(0), sides);
                Cap(P(n - 1), tan[n - 1], sd[n - 1], nr[n - 1], RX(n - 1), RY(n - 1), sides);
            }
            return Finish(key, false);
        }

        private static void Cap(Vector3 p, Vector3 t, Vector3 s, Vector3 u, float rx, float ry, int sides)
        {
            if (rx < 0.0006f && ry < 0.0006f) return;
            float r = (rx + ry) * 0.5f;
            int a0 = V.Count;
            if (r < 0.008f)
            {
                for (int j = 0; j <= sides; j++)
                {
                    float a = j * Mathf.PI * 2f / sides;
                    var o = s * (Mathf.Cos(a) * rx) + u * (Mathf.Sin(a) * ry);
                    Add(p + o, (o.normalized + t * 0.6f).normalized, new Vector2(j / (float)sides, 0f));
                }
                int tip = Add(p + t * r * 0.6f, t, new Vector2(0.5f, 1f));
                for (int j = 0; j < sides; j++) Tri(a0 + j, a0 + j + 1, tip, t);
                return;
            }
            for (int j = 0; j <= sides; j++)
            {
                float a = j * Mathf.PI * 2f / sides, c = Mathf.Cos(a), sn = Mathf.Sin(a);
                var o = s * (c * rx) + u * (sn * ry);
                var on = (s * (c / Mathf.Max(rx, 1e-4f)) + u * (sn / Mathf.Max(ry, 1e-4f))).normalized;
                Add(p + o, (on + t * 0.35f).normalized, new Vector2(j / (float)sides, 0f));
                Add(p + o * 0.68f + t * r * 0.48f, (on * 0.7f + t * 0.75f).normalized, new Vector2(j / (float)sides, 0.5f));
            }
            int pole = Add(p + t * r * 0.66f, t, new Vector2(0.5f, 1f));
            for (int j = 0; j < sides; j++)
            {
                int a = a0 + j * 2;
                Quad(a, a + 1, a + 2, a + 3, N[a + 1] + N[a + 3]);
                Tri(a + 1, a + 3, pole, t);
            }
        }

        public static Mesh Tube(string key, IList<Vector3> pts, IList<float> r, int sides, bool caps = true) => Sweep("t" + key, pts, r, r, sides, null, caps);

        public static Mesh Rod(Vector3 a, Vector3 b, float r0, float r1, int sides = 6, bool caps = true) =>
            Sweep("rod" + K(a.x, a.y, a.z, b.x, b.y, b.z, r0, r1, sides, caps ? 1f : 0f), new[] { a, b }, new[] { r0, r1 }, new[] { r0, r1 }, sides, null, caps);

        public static Mesh Blob(string key, Vector3 radii, int segs, int rings, System.Func<Vector3, Vector3> warp = null)
        {
            if (Cached(ref key, "bl", out var hit)) return hit;
            float widest = Mathf.Max(radii.x, Mathf.Max(radii.y, radii.z));
            bool micro = widest < 0.008f, tiny = widest < 0.022f;
            segs = micro ? Mathf.Min(segs, 5) : tiny ? Mathf.Min(segs, 6) : Lod(segs, 6);
            rings = micro ? Mathf.Min(rings, 3) : tiny ? Mathf.Min(rings, 4) : Lod(rings, 4);
            var dirs = new List<Vector3>();
            for (int r = 0; r <= rings; r++)
            {
                float lat = Mathf.PI * r / rings;
                for (int s = 0; s <= segs; s++)
                {
                    float lon = Mathf.PI * 2f * s / segs;
                    var dir = new Vector3(Mathf.Sin(lon) * Mathf.Sin(lat), -Mathf.Cos(lat), Mathf.Cos(lon) * Mathf.Sin(lat));
                    var p = Vector3.Scale(dir, radii);
                    if (warp != null) p = warp(p);
                    V.Add(p);
                    U.Add(new Vector2(s / (float)segs, r / (float)rings));
                    dirs.Add(dir);
                }
            }
            int stride = segs + 1;
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segs; s++)
                {
                    int a = r * stride + s;
                    Quad(a, a + 1, a + stride, a + stride + 1, dirs[a] + dirs[a + stride + 1] + dirs[a + 1] + dirs[a + stride]);
                }
            return Finish(key, true);
        }

        public static Mesh Combine(string key, params (Mesh mesh, Matrix4x4 at)[] parts)
        {
            key = "cb" + key;
            if (Cache.TryGetValue(key, out var hit)) return hit;
            var ci = new CombineInstance[parts.Length];
            for (int i = 0; i < parts.Length; i++) ci[i] = new CombineInstance { mesh = parts[i].mesh, transform = parts[i].at };
            var mesh = new Mesh { name = key };
            mesh.CombineMeshes(ci, true, true);
            mesh.RecalculateBounds();
            Cache[key] = mesh;
            return mesh;
        }

        public static Mesh Ball(float r, int segs = 8, int rings = 6) => Blob("ball" + K(r, segs, rings), Vector3.one * r, segs, rings);

        public static Mesh Egg(Vector3 radii, int segs = 8, int rings = 6) => Blob("egg" + K(radii.x, radii.y, radii.z, segs, rings), radii, segs, rings);

        public static Mesh Block(Vector3 size, float bevel)
        {
            string key = K(size.x, size.y, size.z, bevel);
            if (Cached(ref key, "blk", out var hit)) return hit;
            var h = size * 0.5f;
            float b = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.9f);
            var idx = new Dictionary<int, int>();
            int Vert(int axis, int sx, int sy, int sz)
            {
                int id = axis * 27 + (sx + 1) * 9 + (sy + 1) * 3 + (sz + 1);
                if (idx.TryGetValue(id, out int found)) return found;
                var p = new Vector3(sx * (h.x - b), sy * (h.y - b), sz * (h.z - b));
                var n = Vector3.zero;
                int sign = axis == 0 ? sx : axis == 1 ? sy : sz;
                p[axis] = sign * h[axis];
                n[axis] = sign;
                int i0 = (axis + 1) % 3, i1 = (axis + 2) % 3;
                int vi = Add(p, n, new Vector2(p[i0], p[i1]) * MeshKit.UvPerMetre);
                idx[id] = vi;
                return vi;
            }
            int[] S = { -1, 1 };
            int[] C(int axis, int sa, int sb, int sc)
            {
                var c = new int[3];
                c[axis] = sa;
                c[(axis + 1) % 3] = sb;
                c[(axis + 2) % 3] = sc;
                return c;
            }
            for (int axis = 0; axis < 3; axis++)
                foreach (int s in S)
                {
                    var n = Vector3.zero;
                    n[axis] = s;
                    var q = new int[4];
                    for (int k = 0; k < 4; k++)
                    {
                        var c = C(axis, s, (k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1);
                        q[k] = Vert(axis, c[0], c[1], c[2]);
                    }
                    Quad(q[0], q[1], q[2], q[3], n);
                }
            for (int k = 0; k < 3; k++)
            {
                int i = (k + 1) % 3, j = (k + 2) % 3;
                foreach (int si in S)
                    foreach (int sj in S)
                    {
                        var lo = new int[3];
                        lo[i] = si; lo[j] = sj; lo[k] = -1;
                        var hi = new int[3];
                        hi[i] = si; hi[j] = sj; hi[k] = 1;
                        var o = Vector3.zero;
                        o[i] = si; o[j] = sj;
                        Quad(Vert(i, lo[0], lo[1], lo[2]), Vert(j, lo[0], lo[1], lo[2]), Vert(i, hi[0], hi[1], hi[2]), Vert(j, hi[0], hi[1], hi[2]), o);
                    }
            }
            foreach (int sx in S)
                foreach (int sy in S)
                    foreach (int sz in S)
                        Tri(Vert(0, sx, sy, sz), Vert(1, sx, sy, sz), Vert(2, sx, sy, sz), new Vector3(sx, sy, sz));
            return Finish(key, false);
        }

        public static Mesh Patch(string key, int nu, int nv, System.Func<float, float, Vector3> surf, float thick, Vector3 inside, bool wrapU = false)
        {
            if (Cached(ref key, "pt", out var hit)) return hit;
            nu = Lod(nu, 4);
            nv = Lod(nv, 4);
            int su = nu + 1, sv = nv + 1;
            var p = new Vector3[su * sv];
            var nn = new Vector3[su * sv];
            const float e = 0.0015f;
            Vector3 Cross(float u, float v)
            {
                var du = wrapU ? surf(u + e, v) - surf(u - e, v) : surf(Mathf.Min(u + e, 1f), v) - surf(Mathf.Max(u - e, 0f), v);
                var dv = surf(u, Mathf.Min(v + e, 1f)) - surf(u, Mathf.Max(v - e, 0f));
                return Vector3.Cross(du, dv);
            }
            float sign = Vector3.Dot(Cross(0.5f, 0.5f), surf(0.5f, 0.5f) - inside) >= 0f ? 1f : -1f;
            float lenV = 0f, lenU = 0f;
            for (int j = 1; j < sv; j++) lenV += Vector3.Distance(surf(0.5f, (j - 1f) / nv), surf(0.5f, j / (float)nv));
            for (int i = 1; i < su; i++) lenU += Vector3.Distance(surf((i - 1f) / nu, 0.5f), surf(i / (float)nu, 0.5f));
            for (int j = 0; j < sv; j++)
                for (int i = 0; i < su; i++)
                {
                    float u = i / (float)nu, v = j / (float)nv;
                    p[j * su + i] = surf(u, v);
                    var c = Cross(u, v) * sign;
                    float m = c.magnitude;
                    nn[j * su + i] = m > 1e-12f ? c / m : Vector3.up;
                }
            for (int side = 0; side < 2; side++)
            {
                float f = side == 0 ? 1f : -1f;
                int start = V.Count;
                for (int j = 0; j < sv; j++)
                    for (int i = 0; i < su; i++)
                    {
                        int k = j * su + i;
                        Add(side == 0 ? p[k] : p[k] - nn[k] * thick, nn[k] * f, new Vector2(i / (float)nu * lenU, j / (float)nv * lenV) * MeshKit.UvPerMetre);
                    }
                for (int j = 0; j < nv; j++)
                    for (int i = 0; i < nu; i++)
                    {
                        int a = start + j * su + i;
                        Quad(a, a + 1, a + su, a + su + 1, (N[a] + N[a + su + 1]));
                    }
            }
            void Edge(int k0, int k1, int in0, int in1)
            {
                var out0 = Unit(p[k0] - p[in0]);
                var out1 = Unit(p[k1] - p[in1]);
                int a = Add(p[k0], out0, Vector2.zero), b = Add(p[k1], out1, Vector2.right * 0.02f);
                int c = Add(p[k0] - nn[k0] * thick, out0, Vector2.up * 0.02f), d = Add(p[k1] - nn[k1] * thick, out1, Vector2.one * 0.02f);
                Quad(a, b, c, d, out0 + out1);
            }
            for (int i = 0; i < nu; i++)
            {
                Edge(i, i + 1, su + i, su + i + 1);
                Edge(nv * su + i, nv * su + i + 1, (nv - 1) * su + i, (nv - 1) * su + i + 1);
            }
            if (!wrapU)
                for (int j = 0; j < nv; j++)
                {
                    Edge(j * su, (j + 1) * su, j * su + 1, (j + 1) * su + 1);
                    Edge(j * su + nu, (j + 1) * su + nu, j * su + nu - 1, (j + 1) * su + nu - 1);
                }
            return Finish(key, false);
        }

        public static float Hash(int i)
        {
            uint h = (uint)i * 2654435761u;
            h ^= h >> 13;
            h *= 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFF) / 65535f;
        }

        public static Vector2 Sample(Vector2[] profile, float v)
        {
            float x = Mathf.Clamp01(v) * (profile.Length - 1);
            int i = Mathf.Min(Mathf.FloorToInt(x), profile.Length - 2);
            float t = x - i;
            var a = profile[Mathf.Max(i - 1, 0)];
            var b = profile[i];
            var c = profile[i + 1];
            var d = profile[Mathf.Min(i + 2, profile.Length - 1)];
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3);
        }

        public static float Tatter(float u, int nu, int seed)
        {
            float x = u * nu * 0.5f;
            int tooth = Mathf.FloorToInt(x);
            float f = x - tooth;
            float amp = Hash(tooth + seed * 977);
            return (1f - Mathf.Abs(f * 2f - 1f)) * (0.25f + 0.75f * amp * amp);
        }

        public static Mesh Drape(string key, Vector2[] profile, float centreDeg, float arcDeg, int folds, float foldDepth, float tear, int seed, float depth, float thick, int nu, int nv)
        {
            bool wrap = arcDeg >= 359.9f;
            return Patch("dr" + key, nu, nv, (u, v) =>
            {
                float th = (centreDeg + (u - 0.5f) * arcDeg) * Mathf.Deg2Rad;
                var pr = Sample(profile, v);
                float fold = foldDepth * (0.2f + 0.8f * v) * (Mathf.Sin(th * folds + seed) * 0.72f + Mathf.Sin(th * folds * 2.3f + seed * 1.7f) * 0.28f);
                float r = pr.x + fold;
                float y = pr.y - tear * Tatter(wrap ? Mathf.Repeat(u, 1f) : Mathf.Clamp01(u), nu, seed) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f, 1f, v));
                return new Vector3(Mathf.Sin(th) * r, y, Mathf.Cos(th) * r * depth);
            }, thick, new Vector3(0f, Sample(profile, 0.5f).y, 0f), wrap);
        }

        public static Mesh Shell(string key, Vector3 radii, float lat0, float lat1, float lon0, float lon1, float thick, int nu, int nv, float squareness = 0f)
        {
            bool wrap = lon1 - lon0 >= 359.9f;
            return Patch("sh" + key, nu, nv, (u, v) => ShellPoint(radii, Mathf.Lerp(lat0, lat1, v), Mathf.Lerp(lon0, lon1, u), squareness), thick, Vector3.zero, wrap);
        }

        public static Vector3 ShellPoint(Vector3 radii, float latDeg, float lonDeg, float squareness = 0f)
        {
            float lat = latDeg * Mathf.Deg2Rad, lon = lonDeg * Mathf.Deg2Rad;
            var d = new Vector3(Mathf.Cos(lat) * Mathf.Sin(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Cos(lon));
            if (squareness > 0f)
            {
                float m = Mathf.Max(Mathf.Abs(d.x), Mathf.Max(Mathf.Abs(d.y), Mathf.Abs(d.z)));
                d = Vector3.Lerp(d, d / Mathf.Max(m, 0.001f), squareness).normalized * Mathf.Lerp(1f, 1.08f, squareness);
            }
            return Vector3.Scale(d, radii);
        }

        private static List<int> EarClip(IList<Vector2> p)
        {
            var tris = new List<int>();
            var idx = new List<int>();
            for (int i = 0; i < p.Count; i++) idx.Add(i);
            int guard = p.Count * p.Count;
            while (idx.Count > 3 && guard-- > 0)
            {
                bool cut = false;
                for (int k = 0; k < idx.Count; k++)
                {
                    int a = idx[(k + idx.Count - 1) % idx.Count], b = idx[k], c = idx[(k + 1) % idx.Count];
                    var ab = p[b] - p[a];
                    var bc = p[c] - p[b];
                    if (ab.x * bc.y - ab.y * bc.x <= 1e-9f) continue;
                    bool inside = false;
                    foreach (int o in idx)
                    {
                        if (o == a || o == b || o == c) continue;
                        if (InTri(p[o], p[a], p[b], p[c])) { inside = true; break; }
                    }
                    if (inside) continue;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    idx.RemoveAt(k);
                    cut = true;
                    break;
                }
                if (!cut) break;
            }
            for (int k = 1; k + 1 < idx.Count; k++) { tris.Add(idx[0]); tris.Add(idx[k]); tris.Add(idx[k + 1]); }
            return tris;
        }

        private static bool InTri(Vector2 q, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (q.x - b.x) * (a.y - b.y) - (a.x - b.x) * (q.y - b.y);
            float d2 = (q.x - c.x) * (b.y - c.y) - (b.x - c.x) * (q.y - c.y);
            float d3 = (q.x - a.x) * (c.y - a.y) - (c.x - a.x) * (q.y - a.y);
            return !((d1 < 0f || d2 < 0f || d3 < 0f) && (d1 > 0f || d2 > 0f || d3 > 0f));
        }

        public static Mesh Extrude(string key, Vector2[] outline, float thick, float bevel)
        {
            if (Cached(ref key, "ex", out var hit)) return hit;
            int n = outline.Length;
            float area = 0f;
            for (int i = 0; i < n; i++) area += outline[i].x * outline[(i + 1) % n].y - outline[(i + 1) % n].x * outline[i].y;
            var o = new Vector2[n];
            for (int i = 0; i < n; i++) o[i] = area >= 0f ? outline[i] : outline[n - 1 - i];
            float h = thick * 0.5f, b = Mathf.Clamp(bevel, 0f, h * 0.9f);
            var inset = new Vector2[n];
            var outN = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                var e0 = (o[i] - o[(i + n - 1) % n]).normalized;
                var e1 = (o[(i + 1) % n] - o[i]).normalized;
                var n0 = new Vector2(-e0.y, e0.x);
                var n1 = new Vector2(-e1.y, e1.x);
                var m = (n0 + n1).normalized;
                if (m.sqrMagnitude < 0.5f) m = n1;
                inset[i] = o[i] + m * (b / Mathf.Max(0.35f, Vector2.Dot(m, n1)));
                outN[i] = -m;
            }
            var faces = EarClip(o);
            foreach (float side in new[] { 1f, -1f })
            {
                int start = V.Count;
                for (int i = 0; i < n; i++) Add(new Vector3(inset[i].x, inset[i].y, side * h), new Vector3(0f, 0f, side), inset[i] * MeshKit.UvPerMetre);
                for (int t = 0; t < faces.Count; t += 3) Tri(start + faces[t], start + faces[t + 1], start + faces[t + 2], new Vector3(0f, 0f, side));
            }
            void Ring(float za, float zb, bool insetA, bool insetB, float tiltA, float tiltB)
            {
                int start = V.Count;
                for (int i = 0; i <= n; i++)
                {
                    int k = i % n;
                    var pa = insetA ? inset[k] : o[k];
                    var pb = insetB ? inset[k] : o[k];
                    var nrm = new Vector3(outN[k].x, outN[k].y, 0f);
                    Add(new Vector3(pa.x, pa.y, za), (nrm + Vector3.forward * tiltA).normalized, new Vector2(i * 0.05f, za));
                    Add(new Vector3(pb.x, pb.y, zb), (nrm + Vector3.forward * tiltB).normalized, new Vector2(i * 0.05f, zb));
                }
                for (int i = 0; i < n; i++)
                {
                    int a = start + i * 2;
                    Quad(a, a + 1, a + 2, a + 3, N[a] + N[a + 3]);
                }
            }
            if (b > 0.0002f)
            {
                Ring(h, h - b, true, false, 1f, 0.35f);
                Ring(-h + b, -h, false, true, -0.35f, -1f);
            }
            Ring(h - b, -h + b, false, false, 0f, 0f);
            return Finish(key, false);
        }

        public static Mesh Blade(string key, float[] ys, float[] halfWidth, float[] halfThick, float flat = 0.42f)
        {
            if (Cached(ref key, "bd", out var hit)) return hit;
            int n = ys.Length;
            Vector3 P(int row, int c)
            {
                float w = halfWidth[row], t = halfThick[row], e = w * flat;
                switch (c % 6)
                {
                    case 0: return new Vector3(w, ys[row], 0f);
                    case 1: return new Vector3(e, ys[row], t);
                    case 2: return new Vector3(-e, ys[row], t);
                    case 3: return new Vector3(-w, ys[row], 0f);
                    case 4: return new Vector3(-e, ys[row], -t);
                    default: return new Vector3(e, ys[row], -t);
                }
            }
            for (int r = 0; r < n - 1; r++)
                for (int c = 0; c < 6; c++)
                {
                    var a = P(r, c); var bq = P(r, c + 1); var cq = P(r + 1, c); var d = P(r + 1, c + 1);
                    var mid = (a + bq + cq + d) * 0.25f;
                    var outward = new Vector3(mid.x, 0f, mid.z);
                    var nn = Vector3.Cross(bq - a, (cq + d) * 0.5f - a);
                    float len = nn.magnitude;
                    if (Vector3.Dot(nn, outward) < 0f) nn = -nn;
                    // Normalize() zeroes vectors under 1e-5, so tiny cloth cells divide by their own length.
                    nn = len > 1e-12f ? nn / len : outward.normalized;
                    int i0 = Add(a, nn, new Vector2(c * 0.1f, ys[r])), i1 = Add(cq, nn, new Vector2(c * 0.1f, ys[r + 1]));
                    int i2 = Add(bq, nn, new Vector2(c * 0.1f + 0.1f, ys[r])), i3 = Add(d, nn, new Vector2(c * 0.1f + 0.1f, ys[r + 1]));
                    Quad(i0, i1, i2, i3, nn);
                }
            int capStart = V.Count;
            for (int c = 0; c < 6; c++) Add(P(0, c), Vector3.down, Vector2.zero);
            for (int c = 1; c < 5; c++) Tri(capStart, capStart + c, capStart + c + 1, Vector3.down);
            return Finish(key, false);
        }

        public static Vector3[] Latitude(Vector3 radii, float latDeg, float lon0, float lon1, int count, float lift, float squareness = 0f)
        {
            var pts = new Vector3[count];
            for (int i = 0; i < count; i++)
                pts[i] = ShellPoint(radii + Vector3.one * lift, latDeg, Mathf.Lerp(lon0, lon1, count == 1 ? 0.5f : i / (count - 1f)), squareness);
            return pts;
        }

        public static Vector3[] Meridian(Vector3 radii, float lonDeg, float lat0, float lat1, int count, float lift, float squareness = 0f)
        {
            var pts = new Vector3[count];
            for (int i = 0; i < count; i++)
                pts[i] = ShellPoint(radii + Vector3.one * lift, Mathf.Lerp(lat0, lat1, count == 1 ? 0.5f : i / (count - 1f)), lonDeg, squareness);
            return pts;
        }

        public static Vector3[] Curve(int count, params Vector3[] ctrl)
        {
            var pts = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                float t = count == 1 ? 0f : i / (count - 1f);
                var tmp = (Vector3[])ctrl.Clone();
                for (int level = tmp.Length - 1; level > 0; level--)
                    for (int k = 0; k < level; k++) tmp[k] = Vector3.Lerp(tmp[k], tmp[k + 1], t);
                pts[i] = tmp[0];
            }
            return pts;
        }

        public static float[] Taper(int count, float r0, float r1, float power = 1f)
        {
            var r = new float[count];
            for (int i = 0; i < count; i++) r[i] = Mathf.Lerp(r0, r1, Mathf.Pow(count == 1 ? 0f : i / (count - 1f), power));
            return r;
        }

        public static float[] Fill(int count, float r)
        {
            var a = new float[count];
            for (int i = 0; i < count; i++) a[i] = r;
            return a;
        }

        public static float[] Scale(float[] a, float k)
        {
            var b = new float[a.Length];
            for (int i = 0; i < a.Length; i++) b[i] = a[i] * k;
            return b;
        }

        public static Mesh Horn(float length, float root, float curl, float spiral, int ridges, int sides = 7, int steps = 12)
        {
            string key = "horn" + K(length, root, curl, spiral, ridges, sides, steps);
            if (Cache.TryGetValue("sw" + key, out var hit)) return hit;
            steps = Lod(steps, 5);
            var pts = new Vector3[steps + 1];
            var r = new float[steps + 1];
            var p = Vector3.zero;
            var dir = Vector3.up;
            float seg = length / steps;
            var turn = Quaternion.Euler(-curl / steps, 0f, spiral / steps);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                pts[i] = p;
                float ridge = ridges > 0 ? 1f + 0.09f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * ridges * Mathf.PI)), 4f) * (1f - t) : 1f;
                r[i] = root * Mathf.Pow(1f - t, 0.85f) * ridge + 0.0006f;
                dir = turn * dir;
                p += dir * seg;
            }
            return Sweep(key, pts, r, r, sides, null, true);
        }

        public static Mesh Claw(float length, float root, float curve, float flat = 0.55f, int sides = 6, int steps = 6)
        {
            string key = "claw" + K(length, root, curve, flat, sides, steps);
            if (Cache.TryGetValue("sw" + key, out var hit)) return hit;
            var pts = new Vector3[steps + 1];
            var rx = new float[steps + 1];
            var ry = new float[steps + 1];
            var p = Vector3.zero;
            var dir = Vector3.up;
            float seg = length / steps;
            var turn = Quaternion.Euler(curve / steps, 0f, 0f);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                pts[i] = p;
                rx[i] = root * Mathf.Pow(1f - t, 0.9f) + 0.0004f;
                ry[i] = rx[i] * flat;
                dir = turn * dir;
                p += dir * seg;
            }
            return Sweep(key, pts, rx, ry, sides, Vector3.right, true);
        }

        public static GameObject Put(Transform parent, string name, Mesh mesh, string mat, Color tint, Vector3 at, Vector3 euler = default, Vector3? scale = null)
        {
            var go = MeshKit.Part(parent, name, mesh, mat, at, euler, scale);
            ArtLibrary.Tint(go.GetComponent<Renderer>(), tint);
            return go;
        }

        public static Renderer Lit(Transform parent, string name, Mesh mesh, Color glow, Vector3 at, Vector3 euler = default, Vector3? scale = null)
        {
            var r = MeshKit.Part(parent, name, mesh, Mat.Glow, at, euler, scale).GetComponent<Renderer>();
            ArtLibrary.SetGlow(r, glow);
            r.shadowCastingMode = ShadowCastingMode.Off;
            return r;
        }

        public static void Studs(Transform parent, string name, IList<Vector3> at, float r, string mat, Color tint)
        {
            var m = Ball(r, 6, 4);
            for (int i = 0; i < at.Count; i++) Put(parent, name, m, mat, tint, at[i]);
        }

        public static Vector3[] Every(IList<Vector3> pts, int step, int skip = 0)
        {
            var list = new List<Vector3>();
            for (int i = skip; i < pts.Count; i += step) list.Add(pts[i]);
            return list.ToArray();
        }

        public static Vector3[] Ellipse(Vector3 centre, Vector3 ax, Vector3 ay, int count, float a0 = 0f, float a1 = 360f)
        {
            var pts = new Vector3[count];
            bool full = a1 - a0 >= 359.9f;
            for (int i = 0; i < count; i++)
            {
                float a = Mathf.Lerp(a0, a1, full ? i / (float)count : i / (count - 1f)) * Mathf.Deg2Rad;
                pts[i] = centre + ax * Mathf.Cos(a) + ay * Mathf.Sin(a);
            }
            return pts;
        }

        public static Vector3[] Mirror(IList<Vector3> pts)
        {
            var o = new Vector3[pts.Count];
            for (int i = 0; i < pts.Count; i++) o[i] = new Vector3(-pts[i].x, pts[i].y, pts[i].z);
            return o;
        }
    }
}
