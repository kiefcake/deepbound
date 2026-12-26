using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public static class WornLod
    {
        private const float WeldGrid = 1e-5f, SmoothCos = 0.5f, FlipCos = 0.2f, BorderWeight = 8f;

        private struct Entry
        {
            public double Cost;
            public int U, V, StampU, StampV;
            public Vector3 At;
            public float Along;
        }

        private sealed class Heap
        {
            private readonly List<Entry> items = new List<Entry>();

            public int Count => items.Count;

            public void Push(Entry e)
            {
                items.Add(e);
                int i = items.Count - 1;
                while (i > 0)
                {
                    int p = (i - 1) >> 1;
                    if (items[p].Cost <= e.Cost) break;
                    items[i] = items[p];
                    i = p;
                }
                items[i] = e;
            }

            public Entry Pop()
            {
                var top = items[0];
                var last = items[items.Count - 1];
                items.RemoveAt(items.Count - 1);
                if (items.Count == 0) return top;
                int i = 0, n = items.Count;
                while (true)
                {
                    int l = i * 2 + 1;
                    if (l >= n) break;
                    int c = l + 1 < n && items[l + 1].Cost < items[l].Cost ? l + 1 : l;
                    if (items[c].Cost >= last.Cost) break;
                    items[i] = items[c];
                    i = c;
                }
                items[i] = last;
                return top;
            }
        }

        public static int Triangles(Mesh m)
        {
            int n = 0;
            for (int s = 0; s < m.subMeshCount; s++) n += (int)m.GetIndexCount(s) / 3;
            return n;
        }

        public readonly struct Source
        {
            public readonly Vector3[] Vertices;
            public readonly Vector2[] Uv;
            public readonly int[] Triangles;

            public Source(Vector3[] vertices, Vector2[] uv, int[] triangles)
            {
                Vertices = vertices;
                Uv = uv;
                Triangles = triangles;
            }
        }

        public sealed class Shape
        {
            internal List<Vector3> Vertices, Normals;
            internal List<Vector2> Uv;
            internal List<int> Triangles;

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                if (Vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(Vertices);
                mesh.SetNormals(Normals);
                mesh.SetUVs(0, Uv);
                mesh.SetTriangles(Triangles, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        public static Source Read(Mesh mesh, Vector3[] vertices) => new Source(vertices, mesh.uv, mesh.triangles);

        // keepSeams is for textured models: without it each position keeps one UV, which smears the texture across UV seams.
        public static Mesh Simplify(Mesh source, int target, bool keepSeams = false) => Reduce(Read(source, source.vertices), target, keepSeams).ToMesh("WornLod");

        // Runs on a worker thread for enemy rigs: no Unity object may be touched here or in anything it calls.
        public static Shape Reduce(Source source, int target, bool keepSeams = false)
        {
            var srcVerts = source.Vertices;
            var srcUv = source.Uv;
            bool hasUv = srcUv != null && srcUv.Length == srcVerts.Length;
            var srcTris = source.Triangles;

            var weld = new Dictionary<Vector3Int, int>();
            var remap = new int[srcVerts.Length];
            var pos = new List<Vector3>();
            var uv = new List<Vector2>();
            for (int i = 0; i < srcVerts.Length; i++)
            {
                var v = srcVerts[i];
                var key = new Vector3Int(Mathf.RoundToInt(v.x / WeldGrid), Mathf.RoundToInt(v.y / WeldGrid), Mathf.RoundToInt(v.z / WeldGrid));
                if (!weld.TryGetValue(key, out int w))
                {
                    w = pos.Count;
                    weld[key] = w;
                    pos.Add(v);
                    uv.Add(hasUv ? srcUv[i] : Vector2.zero);
                }
                remap[i] = w;
            }

            int vc = pos.Count;
            var faces = new List<int>(srcTris.Length);
            var corners = keepSeams && hasUv ? new List<Vector2>(srcTris.Length) : null;
            for (int i = 0; i + 2 < srcTris.Length; i += 3)
            {
                int a = remap[srcTris[i]], b = remap[srcTris[i + 1]], c = remap[srcTris[i + 2]];
                if (a == b || b == c || a == c) continue;
                faces.Add(a); faces.Add(b); faces.Add(c);
                if (corners == null) continue;
                corners.Add(srcUv[srcTris[i]]); corners.Add(srcUv[srcTris[i + 1]]); corners.Add(srcUv[srcTris[i + 2]]);
            }
            int fc = faces.Count / 3, alive = fc;
            if (alive <= target) return Build(pos, uv, corners, faces, null);

            var faceAlive = new bool[fc];
            var around = new List<int>[vc];
            for (int i = 0; i < vc; i++) around[i] = new List<int>(6);
            var q = new double[vc * 10];
            var edgeUse = new Dictionary<long, int>();
            for (int f = 0; f < fc; f++)
            {
                faceAlive[f] = true;
                int a = faces[f * 3], b = faces[f * 3 + 1], c = faces[f * 3 + 2];
                around[a].Add(f); around[b].Add(f); around[c].Add(f);
                var n = Vector3.Cross(pos[b] - pos[a], pos[c] - pos[a]);
                float area = n.magnitude;
                if (area > 1e-12f)
                {
                    n /= area;
                    AddPlane(q, a, n, pos[a], area); AddPlane(q, b, n, pos[a], area); AddPlane(q, c, n, pos[a], area);
                }
                Count(edgeUse, a, b); Count(edgeUse, b, c); Count(edgeUse, c, a);
            }
            var seams = corners != null ? new Seams(faces, corners, faceAlive, around) : null;
            for (int f = 0; f < fc; f++)
            {
                int a = faces[f * 3], b = faces[f * 3 + 1], c = faces[f * 3 + 2];
                var n = Vector3.Cross(pos[b] - pos[a], pos[c] - pos[a]);
                float area = n.magnitude;
                if (area < 1e-12f) continue;
                n /= area;
                Border(q, edgeUse, seams, pos, a, b, n);
                Border(q, edgeUse, seams, pos, b, c, n);
                Border(q, edgeUse, seams, pos, c, a, n);
            }

            var stamp = new int[vc];
            var dead = new bool[vc];
            var heap = new Heap();
            foreach (var e in edgeUse.Keys) Push(heap, q, pos, stamp, seams, (int)(e >> 32), (int)(e & 0xffffffff));

            var ring = new HashSet<int>();
            while (alive > target && heap.Count > 0)
            {
                var e = heap.Pop();
                if (dead[e.U] || dead[e.V] || stamp[e.U] != e.StampU || stamp[e.V] != e.StampV) continue;
                if (Flips(faces, faceAlive, around, pos, e.U, e.V, e.At) || Flips(faces, faceAlive, around, pos, e.V, e.U, e.At)) continue;
                int u = e.U, v = e.V;
                seams?.Collapse(u, v, e.Along);
                pos[u] = e.At;
                for (int k = 0; k < 10; k++) q[u * 10 + k] += q[v * 10 + k];
                foreach (int f in around[v])
                {
                    if (!faceAlive[f]) continue;
                    int i0 = f * 3;
                    bool hasU = faces[i0] == u || faces[i0 + 1] == u || faces[i0 + 2] == u;
                    if (hasU) { faceAlive[f] = false; alive--; continue; }
                    for (int k = 0; k < 3; k++) if (faces[i0 + k] == v) faces[i0 + k] = u;
                    around[u].Add(f);
                }
                dead[v] = true;
                around[v].Clear();
                around[u].RemoveAll(f => !faceAlive[f]);
                stamp[u]++;
                ring.Clear();
                foreach (int f in around[u])
                    for (int k = 0; k < 3; k++)
                    {
                        int w = faces[f * 3 + k];
                        if (w != u) ring.Add(w);
                    }
                foreach (int w in ring) Push(heap, q, pos, stamp, seams, u, w);
            }
            return Build(pos, uv, corners, faces, faceAlive);
        }

        // A vertex on a UV seam has one UV per side. Each edge collapse moves every side by its own pair of UVs, and one that
        // would drag a side with no such pair (a move off the seam) is refused.
        private sealed class Seams
        {
            private readonly List<int> faces;
            private readonly List<Vector2> corners;
            private readonly bool[] alive;
            private readonly List<int>[] around;
            private readonly List<(Vector2 U, Vector2 V)> pairs = new List<(Vector2, Vector2)>(4);

            public Seams(List<int> faces, List<Vector2> corners, bool[] alive, List<int>[] around)
            {
                this.faces = faces;
                this.corners = corners;
                this.alive = alive;
                this.around = around;
            }

            private int Corner(int f, int v) => faces[f * 3] == v ? f * 3 : faces[f * 3 + 1] == v ? f * 3 + 1 : faces[f * 3 + 2] == v ? f * 3 + 2 : -1;

            private void Pair(int u, int v)
            {
                pairs.Clear();
                foreach (int f in around[u])
                {
                    if (!alive[f]) continue;
                    int cv = Corner(f, v);
                    if (cv < 0) continue;
                    var pair = (corners[Corner(f, u)], corners[cv]);
                    if (!pairs.Contains(pair)) pairs.Add(pair);
                }
            }

            public bool Splits(int u, int v)
            {
                Pair(u, v);
                return pairs.Count > 1;
            }

            public void Allowed(int u, int v, out bool toU, out bool toV)
            {
                Pair(u, v);
                toU = Moves(v, false);
                toV = Moves(u, true);
            }

            private bool Moves(int vertex, bool isU)
            {
                foreach (int f in around[vertex])
                {
                    if (!alive[f]) continue;
                    var at = corners[Corner(f, vertex)];
                    int hits = 0;
                    foreach (var p in pairs) if ((isU ? p.U : p.V).Equals(at)) hits++;
                    if (hits != 1) return false;
                }
                return true;
            }

            public void Collapse(int u, int v, float along)
            {
                Pair(u, v);
                Shift(u, true, along);
                Shift(v, false, along);
            }

            private void Shift(int vertex, bool isU, float along)
            {
                if (along == (isU ? 0f : 1f)) return;
                foreach (int f in around[vertex])
                {
                    if (!alive[f]) continue;
                    int c = Corner(f, vertex);
                    foreach (var p in pairs)
                    {
                        if (!(isU ? p.U : p.V).Equals(corners[c])) continue;
                        corners[c] = Vector2.LerpUnclamped(p.U, p.V, along);
                        break;
                    }
                }
            }
        }

        private static void Count(Dictionary<long, int> uses, int a, int b)
        {
            long k = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            uses.TryGetValue(k, out int n);
            uses[k] = n + 1;
        }

        private static void Border(double[] q, Dictionary<long, int> uses, Seams seams, List<Vector3> pos, int a, int b, Vector3 faceNormal)
        {
            long k = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            if (uses[k] != 1 && (seams == null || !seams.Splits(a, b))) return;
            var edge = pos[b] - pos[a];
            var n = Vector3.Cross(edge, faceNormal);
            float len = n.magnitude;
            if (len < 1e-12f) return;
            n /= len;
            float w = edge.sqrMagnitude * BorderWeight;
            AddPlane(q, a, n, pos[a], w);
            AddPlane(q, b, n, pos[a], w);
        }

        private static void AddPlane(double[] q, int v, Vector3 n, Vector3 on, float weight)
        {
            double a = n.x, b = n.y, c = n.z, d = -(n.x * on.x + n.y * on.y + n.z * on.z);
            int o = v * 10;
            q[o] += weight * a * a; q[o + 1] += weight * a * b; q[o + 2] += weight * a * c; q[o + 3] += weight * a * d;
            q[o + 4] += weight * b * b; q[o + 5] += weight * b * c; q[o + 6] += weight * b * d;
            q[o + 7] += weight * c * c; q[o + 8] += weight * c * d; q[o + 9] += weight * d * d;
        }

        private static double Error(double[] q, int u, int v, Vector3 p)
        {
            int a = u * 10, b = v * 10;
            double x = p.x, y = p.y, z = p.z;
            double q0 = q[a] + q[b], q1 = q[a + 1] + q[b + 1], q2 = q[a + 2] + q[b + 2], q3 = q[a + 3] + q[b + 3], q4 = q[a + 4] + q[b + 4];
            double q5 = q[a + 5] + q[b + 5], q6 = q[a + 6] + q[b + 6], q7 = q[a + 7] + q[b + 7], q8 = q[a + 8] + q[b + 8], q9 = q[a + 9] + q[b + 9];
            return q0 * x * x + 2 * q1 * x * y + 2 * q2 * x * z + 2 * q3 * x + q4 * y * y + 2 * q5 * y * z + 2 * q6 * y + q7 * z * z + 2 * q8 * z + q9;
        }

        private static void Push(Heap heap, double[] q, List<Vector3> pos, int[] stamp, Seams seams, int u, int v)
        {
            Vector3 a = pos[u], b = pos[v], mid = (a + b) * 0.5f;
            double ea = Error(q, u, v, a), eb = Error(q, u, v, b), em = Error(q, u, v, mid);
            if (seams != null)
            {
                seams.Allowed(u, v, out bool toU, out bool toV);
                if (!toU && !toV) return;
                if (!toU) ea = double.PositiveInfinity;
                if (!toV) eb = double.PositiveInfinity;
                if (!toU || !toV) em = double.PositiveInfinity;
            }
            float along = em <= ea && em <= eb ? 0.5f : ea <= eb ? 0f : 1f;
            var at = along == 0.5f ? mid : along == 0f ? a : b;
            double cost = System.Math.Max(0.0, System.Math.Min(em, System.Math.Min(ea, eb)));
            heap.Push(new Entry { Cost = cost, U = u, V = v, StampU = stamp[u], StampV = stamp[v], At = at, Along = along });
        }

        private static bool Flips(List<int> faces, bool[] faceAlive, List<int>[] around, List<Vector3> pos, int moving, int other, Vector3 to)
        {
            foreach (int f in around[moving])
            {
                if (!faceAlive[f]) continue;
                int i0 = f * 3;
                int a = faces[i0], b = faces[i0 + 1], c = faces[i0 + 2];
                if (a == other || b == other || c == other) continue;
                var before = Vector3.Cross(pos[b] - pos[a], pos[c] - pos[a]);
                Vector3 pa = a == moving ? to : pos[a], pb = b == moving ? to : pos[b], pc = c == moving ? to : pos[c];
                var after = Vector3.Cross(pb - pa, pc - pa);
                float lb = before.magnitude, la = after.magnitude;
                if (la < 1e-14f) return true;
                if (lb > 1e-14f && Vector3.Dot(before, after) / (lb * la) < FlipCos) return true;
            }
            return false;
        }

        // Vector3.normalized returns zero below a length of 1e-5, which a cross product of millimetre triangles falls under.
        private static Vector3 Unit(Vector3 v, Vector3 fallback)
        {
            float length = v.magnitude;
            return length > 1e-12f ? v / length : fallback;
        }

        private static Shape Build(List<Vector3> pos, List<Vector2> uv, List<Vector2> corners, List<int> faces, bool[] faceAlive)
        {
            int fc = faces.Count / 3;
            var normals = new Vector3[fc];
            var areaNormals = new Vector3[fc];
            var around = new Dictionary<int, List<int>>();
            for (int f = 0; f < fc; f++)
            {
                if (faceAlive != null && !faceAlive[f]) continue;
                int a = faces[f * 3], b = faces[f * 3 + 1], c = faces[f * 3 + 2];
                var n = Vector3.Cross(pos[b] - pos[a], pos[c] - pos[a]);
                areaNormals[f] = n;
                normals[f] = Unit(n, Vector3.up);
                foreach (int v in new[] { a, b, c })
                {
                    if (!around.TryGetValue(v, out var list)) around[v] = list = new List<int>(6);
                    list.Add(f);
                }
            }
            var outVerts = new List<Vector3>();
            var outNormals = new List<Vector3>();
            var outUv = new List<Vector2>();
            var outTris = new List<int>();
            var made = new Dictionary<(int, Vector3Int, Vector2), int>();
            for (int f = 0; f < fc; f++)
            {
                if (faceAlive != null && !faceAlive[f]) continue;
                for (int k = 0; k < 3; k++)
                {
                    int v = faces[f * 3 + k];
                    var sum = Vector3.zero;
                    foreach (int g in around[v]) if (Vector3.Dot(normals[g], normals[f]) > SmoothCos) sum += areaNormals[g];
                    var n = Unit(sum, normals[f]);
                    var tex = corners != null ? corners[f * 3 + k] : uv[v];
                    var key = (v, new Vector3Int(Mathf.RoundToInt(n.x * 24f), Mathf.RoundToInt(n.y * 24f), Mathf.RoundToInt(n.z * 24f)), tex);
                    if (!made.TryGetValue(key, out int idx))
                    {
                        idx = outVerts.Count;
                        made[key] = idx;
                        outVerts.Add(pos[v]);
                        outNormals.Add(n);
                        outUv.Add(tex);
                    }
                    outTris.Add(idx);
                }
            }
            return new Shape { Vertices = outVerts, Normals = outNormals, Uv = outUv, Triangles = outTris };
        }
    }
}
