using System.Collections.Generic;
using Deepbound.Classes;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deepbound.Art
{
    public enum HandStyle { Plate, Glove, Robe, Bare }

    public static class ArmoryKit
    {
        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        public static readonly Color Iron = new Color(0.52f, 0.53f, 0.57f), DarkIron = new Color(0.27f, 0.27f, 0.3f), BrightSteel = new Color(0.8f, 0.82f, 0.88f),
            Brass = new Color(0.8f, 0.6f, 0.32f), Ash = new Color(0.38f, 0.26f, 0.17f), DarkWood = new Color(0.21f, 0.14f, 0.1f),
            Hide = new Color(0.3f, 0.2f, 0.14f), Cord = new Color(0.55f, 0.42f, 0.28f), Bone = new Color(0.86f, 0.8f, 0.66f), Skin = new Color(0.78f, 0.66f, 0.58f);

        private static string K(string name, params float[] v)
        {
            var s = new System.Text.StringBuilder(name);
            foreach (var f in v) s.Append('_').Append(f.ToString("F4"));
            return s.ToString();
        }

        public static Mesh Block(Vector3 size)
        {
            string key = K("block", size.x, size.y, size.z);
            if (Cache.TryGetValue(key, out var cached)) return cached;
            var h = size * 0.5f;
            float c = Mathf.Min(Mathf.Min(Mathf.Min(size.x, size.y), size.z) * 0.22f, 0.004f);
            Vector3 V(int axis, int sx, int sy, int sz)
            {
                var v = new Vector3(sx * (h.x - c), sy * (h.y - c), sz * (h.z - c));
                v[axis] = new Vector3(sx, sy, sz)[axis] * h[axis];
                return v;
            }
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var tris = new List<int>();
            void Poly(List<Vector3> pts, Vector3 outward)
            {
                var centre = Vector3.zero;
                foreach (var q in pts) centre += q;
                centre /= pts.Count;
                var u = (pts[0] - centre).normalized;
                var w = Vector3.Cross(outward, u);
                pts.Sort((a, b) => Mathf.Atan2(Vector3.Dot(a - centre, w), Vector3.Dot(a - centre, u)).CompareTo(Mathf.Atan2(Vector3.Dot(b - centre, w), Vector3.Dot(b - centre, u))));
                int start = verts.Count;
                foreach (var q in pts) { verts.Add(q); normals.Add(outward); }
                for (int i = 1; i < pts.Count - 1; i++) { tris.Add(start); tris.Add(start + i); tris.Add(start + i + 1); }
            }
            int[] signs = { -1, 1 };
            for (int axis = 0; axis < 3; axis++)
                foreach (int s0 in signs)
                {
                    var pts = new List<Vector3>();
                    foreach (int a in signs) foreach (int b in signs)
                    {
                        var sg = new int[3];
                        sg[axis] = s0; sg[(axis + 1) % 3] = a; sg[(axis + 2) % 3] = b;
                        pts.Add(V(axis, sg[0], sg[1], sg[2]));
                    }
                    var n = Vector3.zero; n[axis] = s0;
                    Poly(pts, n);
                }
            for (int axis = 0; axis < 3; axis++)
            {
                int a1 = (axis + 1) % 3, a2 = (axis + 2) % 3;
                foreach (int s1 in signs) foreach (int s2 in signs)
                {
                    var pts = new List<Vector3>();
                    foreach (int s0 in signs)
                    {
                        var sg = new int[3];
                        sg[axis] = s0; sg[a1] = s1; sg[a2] = s2;
                        pts.Add(V(a1, sg[0], sg[1], sg[2]));
                        pts.Add(V(a2, sg[0], sg[1], sg[2]));
                    }
                    var n = Vector3.zero; n[a1] = s1; n[a2] = s2;
                    Poly(pts, n.normalized);
                }
            }
            foreach (int sx in signs) foreach (int sy in signs) foreach (int sz in signs)
                Poly(new List<Vector3> { V(0, sx, sy, sz), V(1, sx, sy, sz), V(2, sx, sy, sz) }, new Vector3(sx, sy, sz).normalized);
            var mesh = new Mesh { name = key };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            Cache[key] = mesh;
            return mesh;
        }

        public static Mesh Spike(float radius, float length, int sides = 6) =>
            MeshKit.Lathe("armSpike" + K("", radius, length) + sides, new[]
            {
                new Vector2(0f, 0f), new Vector2(radius, 0f), new Vector2(radius * 0.6f, length * 0.42f), new Vector2(0f, length),
            }, sides, false);

        public static Mesh Loft(string key, IList<Vector3[]> rings, bool crisp, bool capStart = true, bool capEnd = true)
        {
            if (Cache.TryGetValue(key, out var cached)) return cached;
            int n = rings[0].Length, rows = rings.Count;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            if (crisp)
            {
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n, start = verts.Count;
                    for (int r = 0; r < rows; r++)
                    {
                        float v = r / (rows - 1f);
                        verts.Add(rings[r][i]); verts.Add(rings[r][j]);
                        uvs.Add(new Vector2(i / (float)n, v)); uvs.Add(new Vector2((i + 1f) / n, v));
                    }
                    for (int r = 0; r < rows - 1; r++)
                    {
                        int a = start + r * 2;
                        tris.Add(a); tris.Add(a + 2); tris.Add(a + 1);
                        tris.Add(a + 1); tris.Add(a + 2); tris.Add(a + 3);
                    }
                }
            }
            else
            {
                for (int r = 0; r < rows; r++)
                    for (int i = 0; i <= n; i++)
                    {
                        verts.Add(rings[r][i % n]);
                        uvs.Add(new Vector2(i / (float)n, r / (rows - 1f)));
                    }
                for (int r = 0; r < rows - 1; r++)
                    for (int i = 0; i < n; i++)
                    {
                        int a = r * (n + 1) + i, c = a + n + 1;
                        tris.Add(a); tris.Add(c); tris.Add(a + 1);
                        tris.Add(a + 1); tris.Add(c); tris.Add(c + 1);
                    }
            }
            void Cap(Vector3[] ring, bool end)
            {
                var centre = Vector3.zero;
                foreach (var p in ring) centre += p;
                centre /= ring.Length;
                int c = verts.Count;
                verts.Add(centre); uvs.Add(new Vector2(0.5f, 0.5f));
                for (int i = 0; i < n; i++) { verts.Add(ring[i]); uvs.Add(new Vector2(0.5f, 0.5f)); }
                for (int i = 0; i < n; i++)
                {
                    int a = c + 1 + i, b = c + 1 + (i + 1) % n;
                    if (end) { tris.Add(c); tris.Add(b); tris.Add(a); }
                    else { tris.Add(c); tris.Add(a); tris.Add(b); }
                }
            }
            if (capStart) Cap(rings[0], false);
            if (capEnd) Cap(rings[rows - 1], true);
            var mesh = new Mesh { name = key };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Cache[key] = mesh;
            return mesh;
        }

        public static Mesh Plate(string key, Vector2[] outline, float bow, float thick, int rings = 5)
        {
            int shape = outline.Length;
            foreach (var v in outline) shape = shape * 31 + Mathf.RoundToInt(v.x * 1e4f) * 7 + Mathf.RoundToInt(v.y * 1e4f) * 13;
            string full = K("plate" + key + shape, bow, thick, rings);
            if (Cache.TryGetValue(full, out var cached)) return cached;
            int n = outline.Length;
            var c = Centroid(outline);
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            void Tri(int a, int b, int d, Vector3 want)
            {
                bool flip = Vector3.Dot(Vector3.Cross(verts[b] - verts[a], verts[d] - verts[a]), want) < 0f;
                tris.Add(a); tris.Add(flip ? d : b); tris.Add(flip ? b : d);
            }
            foreach (float side in new[] { 1f, -1f })
            {
                int start = verts.Count;
                var want = new Vector3(0f, 0f, side);
                verts.Add(new Vector3(c.x, c.y, side * thick + bow)); uvs.Add(new Vector2(0.5f, 0.5f));
                for (int k = 1; k <= rings; k++)
                {
                    float s = k / (float)rings;
                    for (int i = 0; i < n; i++)
                    {
                        var p = c + (outline[i] - c) * s;
                        verts.Add(new Vector3(p.x, p.y, side * thick + bow * (1f - s * s)));
                        uvs.Add(new Vector2(0.5f + (p.x - c.x), 0.5f + (p.y - c.y)));
                    }
                }
                for (int i = 0; i < n; i++) Tri(start, start + 1 + i, start + 1 + (i + 1) % n, want);
                for (int k = 1; k < rings; k++)
                    for (int i = 0; i < n; i++)
                    {
                        int a = start + 1 + (k - 1) * n + i, b = start + 1 + (k - 1) * n + (i + 1) % n;
                        Tri(a, a + n, b, want);
                        Tri(b, a + n, b + n, want);
                    }
            }
            for (int i = 0; i < n; i++)
            {
                var p = outline[i];
                var q = outline[(i + 1) % n];
                int s0 = verts.Count;
                verts.Add(new Vector3(p.x, p.y, thick)); verts.Add(new Vector3(q.x, q.y, thick));
                verts.Add(new Vector3(p.x, p.y, -thick)); verts.Add(new Vector3(q.x, q.y, -thick));
                uvs.Add(new Vector2(0f, 1f)); uvs.Add(new Vector2(1f, 1f)); uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f));
                var mid = (p + q) * 0.5f - c;
                var want = new Vector3(mid.x, mid.y, 0f);
                Tri(s0, s0 + 1, s0 + 2, want);
                Tri(s0 + 1, s0 + 3, s0 + 2, want);
            }
            var mesh = new Mesh { name = full };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Cache[full] = mesh;
            return mesh;
        }

        public static Vector2 Centroid(Vector2[] outline)
        {
            var c = Vector2.zero;
            foreach (var p in outline) c += p;
            return c / outline.Length;
        }

        public static Vector2[] Shrink(Vector2[] outline, float scale)
        {
            var c = Centroid(outline);
            var o = new Vector2[outline.Length];
            for (int i = 0; i < o.Length; i++) o[i] = c + (outline[i] - c) * scale;
            return o;
        }

        public static float PlateDepth(Vector2[] outline, Vector2 p, float bow)
        {
            var c = Centroid(outline);
            var d = p - c;
            if (d.sqrMagnitude < 1e-10f) return bow;
            static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
            float hit = float.MaxValue;
            for (int i = 0; i < outline.Length; i++)
            {
                var a = outline[i];
                var e = outline[(i + 1) % outline.Length] - a;
                float den = Cross(d, e);
                if (Mathf.Abs(den) < 1e-9f) continue;
                float t = Cross(a - c, e) / den, u = Cross(a - c, d) / den;
                if (t > 0f && u >= 0f && u <= 1f && t < hit) hit = t;
            }
            float s = hit < float.MaxValue ? 1f / hit : 1f;
            return bow * (1f - s * s);
        }

        public static void ChainAlong(Transform p, string name, Vector3[] path, float link, Color tint)
        {
            float total = 0f;
            for (int i = 1; i < path.Length; i++) total += Vector3.Distance(path[i - 1], path[i]);
            int count = Mathf.Max(2, Mathf.RoundToInt(total / (link * 1.3f)));
            var mesh = ItemKit.Torus(link * 0.5f, link * 0.13f, 8, 4);
            int seg = 1;
            float walked = 0f;
            for (int k = 0; k < count; k++)
            {
                float d = (k + 0.5f) / count * total;
                while (seg < path.Length - 1 && walked + Vector3.Distance(path[seg - 1], path[seg]) < d)
                {
                    walked += Vector3.Distance(path[seg - 1], path[seg]);
                    seg++;
                }
                float len = Vector3.Distance(path[seg - 1], path[seg]);
                var at = Vector3.Lerp(path[seg - 1], path[seg], len > 0f ? (d - walked) / len : 0f);
                var t = (path[seg] - path[seg - 1]).normalized;
                var up = Mathf.Abs(Vector3.Dot(t, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up;
                var rot = Quaternion.LookRotation(t, up) * Quaternion.Euler(0f, 0f, k % 2 == 0 ? 0f : 90f);
                Put(p, name + k, mesh, Mat.Steel, tint, at, rot.eulerAngles, new Vector3(1f, 1f, 1.6f));
            }
        }

        public static Vector3[] Loop(Vector3 centre, Vector3 u, Vector3 v, float radius, float from, float to, int n, float lift = 0f)
        {
            var pts = new Vector3[n];
            var w = Vector3.Cross(u, v);
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f), a = Mathf.Lerp(from, to, t) * Mathf.Deg2Rad;
                pts[i] = centre + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * radius + w * (lift * t);
            }
            return pts;
        }

        public static Mesh Blade(float length, float width, float thick, float fuller = 0.5f, float tip = 0.2f, float taper = 0.78f, float curve = 0f)
        {
            string key = K("blade", length, width, thick, fuller, tip, taper, curve);
            if (Cache.TryGetValue(key, out var cached)) return cached;
            var rings = new List<Vector3[]>();
            float body = length * (1f - tip);
            const int bodyRows = 9, tipRows = 6;
            for (int r = 0; r <= bodyRows + tipRows; r++)
            {
                float y, w, t;
                if (r <= bodyRows)
                {
                    float u = r / (float)bodyRows;
                    y = body * u;
                    w = width * Mathf.Lerp(1f, taper, u);
                    t = thick * Mathf.Lerp(1f, 0.85f, u);
                }
                else
                {
                    float u = (r - bodyRows) / (float)tipRows;
                    y = body + (length - body) * u;
                    float k = 1f - Mathf.Pow(u, 1.5f);
                    w = Mathf.Max(width * taper * k, 0.0006f);
                    t = Mathf.Max(thick * 0.85f * Mathf.Sqrt(k), 0.0004f);
                }
                float yu = y / length;
                float fr = fuller > 0f ? Mathf.Clamp01(Mathf.Min((yu - 0.03f) / 0.08f, (0.7f - yu) / 0.1f)) : 0f;
                float fw = w * 0.26f * fuller * fr, fd = t * 0.6f * fr;
                float x0 = curve * yu * yu * length;
                Vector3 P(float x, float z) => new Vector3(x0 + x, y, z);
                rings.Add(fuller > 0f
                    ? new[] { P(w, 0f), P(w * 0.5f, t * 0.82f), P(fw, t), P(0f, t - fd), P(-fw, t), P(-w * 0.5f, t * 0.82f), P(-w, 0f), P(-w * 0.5f, -t * 0.82f), P(-fw, -t), P(0f, -t + fd), P(fw, -t), P(w * 0.5f, -t * 0.82f) }
                    : new[] { P(w, 0f), P(w * 0.55f, t * 0.55f), P(w * 0.1f, t * 0.96f), P(0f, t), P(-w * 0.1f, t * 0.96f), P(-w * 0.55f, t * 0.55f), P(-w, 0f), P(-w * 0.55f, -t * 0.55f), P(-w * 0.1f, -t * 0.96f), P(0f, -t), P(w * 0.1f, -t * 0.96f), P(w * 0.55f, -t * 0.55f) });
            }
            return Loft(key, rings, true, true, false);
        }

        public static Mesh AxeBlade(float reach, float socketHalf, float edgeHalf, float beard, float thick)
        {
            string key = K("axe", reach, socketHalf, edgeHalf, beard, thick);
            if (Cache.TryGetValue(key, out var cached)) return cached;
            var rings = new List<Vector3[]>();
            float[] us = { 0f, 0.18f, 0.36f, 0.52f, 0.66f, 0.78f, 0.8f, 0.9f, 0.97f, 1f };
            foreach (float u in us)
            {
                float h = Mathf.Lerp(socketHalf, edgeHalf, Mathf.Pow(u, 1.6f));
                float c = -beard * u * u;
                float t = u < 0.78f ? Mathf.Lerp(thick, thick * 0.55f, u / 0.78f) : Mathf.Lerp(thick * 0.32f, 0.0006f, (u - 0.8f) / 0.2f);
                float y = reach * u;
                float bulge = h * (1f - 0.08f * Mathf.Sin(u * Mathf.PI));
                rings.Add(new[]
                {
                    new Vector3(c + bulge, y, 0f), new Vector3(c + bulge * 0.82f, y, t), new Vector3(c - bulge * 0.82f, y, t),
                    new Vector3(c - bulge, y, 0f), new Vector3(c - bulge * 0.82f, y, -t), new Vector3(c + bulge * 0.82f, y, -t),
                });
            }
            return Loft(key, rings, true);
        }

        public static Vector3[] Curve(Vector3 a, Vector3 ctrl, Vector3 b, int n)
        {
            var pts = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f);
                pts[i] = Vector3.Lerp(Vector3.Lerp(a, ctrl, t), Vector3.Lerp(ctrl, b, t), t);
            }
            return pts;
        }

        public static Vector3[] Arc(float radius, float from, float to, int n, float rise = 0f)
        {
            var pts = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f), a = Mathf.Lerp(from, to, t) * Mathf.Deg2Rad;
                pts[i] = new Vector3(Mathf.Cos(a) * radius, rise * t, Mathf.Sin(a) * radius);
            }
            return pts;
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        public static void Bake(Transform root, ICollection<Transform> moving = null)
        {
            var block = new MaterialPropertyBlock();
            var groups = new Dictionary<(Transform, Material, Color, Color, ShadowCastingMode), List<MeshRenderer>>();
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>())
            {
                var t = mr.transform;
                if (t == root || t.childCount > 0 || mr.sharedMaterial == null || mr.name.EndsWith("Core") || mr.GetComponents<Component>().Length != 3) continue;
                if ((moving != null && moving.Contains(t)) || !mr.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null) continue;
                var bone = t.parent;
                while (bone != root && !(moving != null && moving.Contains(bone)) && bone.GetComponents<Component>().Length == 1) bone = bone.parent;
                mr.GetPropertyBlock(block);
                var key = (bone, mr.sharedMaterial, block.isEmpty ? Color.clear : block.GetColor(BaseColorId), block.isEmpty ? Color.clear : block.GetColor(EmissionId), mr.shadowCastingMode);
                if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<MeshRenderer>();
                list.Add(mr);
            }
            foreach (var kv in groups)
            {
                var list = kv.Value;
                if (list.Count < 2) continue;
                var bone = kv.Key.Item1;
                var toBone = bone.worldToLocalMatrix;
                var parts = new CombineInstance[list.Count];
                int verts = 0;
                for (int i = 0; i < list.Count; i++)
                {
                    var mesh = list[i].GetComponent<MeshFilter>().sharedMesh;
                    parts[i] = new CombineInstance { mesh = mesh, transform = toBone * list[i].transform.localToWorldMatrix };
                    verts += mesh.vertexCount;
                }
                var merged = new Mesh { name = bone.name + "_baked" };
                if (verts > 65000) merged.indexFormat = IndexFormat.UInt32;
                merged.CombineMeshes(parts, true, true);
                var first = list[0];
                var go = new GameObject("Baked");
                go.transform.SetParent(bone, false);
                go.layer = first.gameObject.layer;
                go.AddComponent<MeshFilter>().sharedMesh = merged;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = first.sharedMaterial;
                r.shadowCastingMode = first.shadowCastingMode;
                r.receiveShadows = first.receiveShadows;
                first.GetPropertyBlock(block);
                if (!block.isEmpty) r.SetPropertyBlock(block);
                go.AddComponent<MergedMesh>().Mesh = merged;
                foreach (var old in list) Object.DestroyImmediate(old.gameObject);
            }
        }

        public static void BakeWeapons(Transform rig)
        {
            var roots = new List<Transform>();
            foreach (var t in rig.GetComponentsInChildren<Transform>(true))
                if (WeaponPulse.Pivots.Contains(t.name) && (t.parent == null || !WeaponPulse.OnWeapon(t.parent, rig))) roots.Add(t);
            foreach (var t in roots) Bake(t);
        }

        public static Mesh Turn(string key, Vector2[] profile, int segments, bool flat = true, float sweep = 360f)
        {
            if (segments < 8) return MeshKit.Lathe(key, profile, segments, flat, sweep);
            if (profile.Length < 3) return MeshKit.Lathe("turn" + key, profile, segments, false, sweep);
            var smooth = new Vector2[profile.Length * 2 - 2];
            smooth[0] = profile[0];
            int n = 1;
            for (int i = 0; i < profile.Length - 1; i++)
            {
                if (i > 0) smooth[n++] = Vector2.Lerp(profile[i], profile[i + 1], 0.25f);
                if (i < profile.Length - 2) smooth[n++] = Vector2.Lerp(profile[i], profile[i + 1], 0.75f);
            }
            smooth[n] = profile[profile.Length - 1];
            return MeshKit.Lathe("turn" + key, smooth, segments, false, sweep);
        }

        public static Mesh Sweep(string key, Vector3[] path, float r0, float r1, int sides = 10, float squash = 1f, bool crisp = false, float roll = 0f)
        {
            int shape = path.Length;
            foreach (var v in path) shape = shape * 31 + Mathf.RoundToInt(v.x * 1e4f) * 7 + Mathf.RoundToInt(v.y * 1e4f) * 13 + Mathf.RoundToInt(v.z * 1e4f) * 17;
            string full = K("sweep" + key + shape, r0, r1, sides, squash, crisp ? 1f : 0f, roll);
            if (Cache.TryGetValue(full, out var cached)) return cached;
            var rings = new List<Vector3[]>();
            var tangent = (path[1] - path[0]).normalized;
            var normal = Vector3.Cross(tangent, Mathf.Abs(tangent.y) < 0.95f ? Vector3.up : Vector3.right).normalized;
            normal = Quaternion.AngleAxis(roll, tangent) * normal;
            for (int i = 0; i < path.Length; i++)
            {
                var t = i == 0 ? path[1] - path[0] : i == path.Length - 1 ? path[i] - path[i - 1] : path[i + 1] - path[i - 1];
                t.Normalize();
                normal = Vector3.ProjectOnPlane(normal, t).normalized;
                var bi = Vector3.Cross(normal, t);
                float u = i / (path.Length - 1f), r = Mathf.Lerp(r0, r1, u);
                var ring = new Vector3[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    ring[s] = path[i] + normal * (Mathf.Cos(a) * r) + bi * (Mathf.Sin(a) * r * squash);
                }
                rings.Add(ring);
            }
            return Loft(full, rings, crisp);
        }

        public static GameObject Put(Transform p, string name, Mesh mesh, string mat, Color tint, Vector3 at, Vector3 euler = default, Vector3? scale = null)
        {
            var go = MeshKit.Part(p, name, mesh, mat, at, euler, scale);
            ArtLibrary.Tint(go.GetComponent<Renderer>(), tint);
            return go;
        }

        public static Color Hot(Color hue, float level)
        {
            Color.RGBToHSV(hue, out float h, out float sat, out _);
            return Color.HSVToRGB(h, sat < 0.05f ? sat : Mathf.Max(sat, 0.6f), 1f) * Mathf.Min(level, 1.6f);
        }

        public static GameObject Glass(Transform p, string name, Mesh mesh, Color hue, Vector3 at, Vector3 euler = default, Vector3? scale = null)
        {
            Color.RGBToHSV(hue, out float h, out float sat, out _);
            var tint = Color.HSVToRGB(h, Mathf.Clamp(sat, 0.35f, 0.7f), 0.9f);
            tint.a = 0.38f;
            var go = Put(p, name, mesh, Mat.Smoke, tint, at, euler, scale);
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        public static Renderer Lantern(Transform p, string name, Mesh shell, Mesh core, Color hue, Vector3 at, Vector3 euler = default, float coreScale = 0.55f)
        {
            var heart = Glow(p, name + "Core", core, Hot(hue, 1.5f), at, euler, Vector3.one * coreScale);
            Glass(p, name, shell, hue, at, euler);
            return heart.GetComponent<Renderer>();
        }

        public static GameObject Glow(Transform p, string name, Mesh mesh, Color glow, Vector3 at, Vector3 euler = default, Vector3? scale = null)
        {
            var go = MeshKit.Part(p, name, mesh, Mat.Glow, at, euler, scale);
            ArtLibrary.SetGlow(go.GetComponent<Renderer>(), glow);
            return go;
        }

        public static void Rod(Transform p, string name, Vector3 a, Vector3 b, float r0, float r1, string mat, Color tint)
        {
            var d = b - a;
            Put(p, name, ItemKit.Tube(r0, r1, d.magnitude, 6), mat, tint, a, Quaternion.FromToRotation(Vector3.up, d.normalized).eulerAngles);
        }

        public static void Wrap(Transform p, string name, float y0, float y1, float radius, Color leather, Color cord, float tilt = 14f)
        {
            Put(p, name, ItemKit.Tube(radius, radius, y1 - y0, 6), Mat.Leather, leather, new Vector3(0f, y0, 0f));
            float step = radius * 1.5f;
            int n = Mathf.Max(3, Mathf.RoundToInt((y1 - y0) / step));
            var ring = ItemKit.Torus(radius * 1.04f, radius * 0.2f, 8, 3);
            for (int i = 0; i < n; i++)
            {
                float y = Mathf.Lerp(y0 + step * 0.5f, y1 - step * 0.5f, n > 1 ? i / (n - 1f) : 0.5f);
                Put(p, name + "Cord" + i, ring, Mat.Leather, i % 2 == 0 ? cord : cord * 0.85f, new Vector3(0f, y, 0f), new Vector3(i % 2 == 0 ? tilt : -tilt, i * 37f, 0f));
            }
        }

        public static void Studs(Transform p, string name, Vector3 center, Vector3 normal, float radius, int count, float size, Color tint, float phase = 0f)
        {
            var rot = Quaternion.FromToRotation(Vector3.up, normal);
            var mesh = ItemKit.Orb(size, 6, 4);
            for (int i = 0; i < count; i++)
            {
                float a = phase + i * Mathf.PI * 2f / count;
                Put(p, name + i, mesh, Mat.Steel, tint, center + rot * new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }
        }

        public static void Tassel(Transform parent, string name, Vector3 at, float length, Color thread, Color cap)
        {
            var t = MeshKit.Pivot(parent, name, at, Vector3.zero);
            Put(t, "Cap", ItemKit.Tube(length * 0.12f, length * 0.06f, length * 0.2f, 6), Mat.Gold, cap, new Vector3(0f, -length * 0.2f, 0f));
            Put(t, "Knot", ItemKit.Orb(length * 0.1f, 6, 4), Mat.Gold, cap * 1.1f, Vector3.zero);
            var strand = MeshKit.Cylinder(length * 0.03f, length * 0.014f, length * 0.8f, 4);
            for (int i = 0; i < 7; i++)
            {
                float a = i * Mathf.PI * 2f / 7f;
                var dir = new Vector3(Mathf.Cos(a) * 0.14f, -1f, Mathf.Sin(a) * 0.14f).normalized;
                var start = new Vector3(Mathf.Cos(a) * length * 0.07f, -length * 0.2f, Mathf.Sin(a) * length * 0.07f);
                Put(t, "Strand" + i, strand, Mat.Cloth, thread * (0.85f + 0.15f * (i % 3)), start, Quaternion.FromToRotation(Vector3.up, dir).eulerAngles);
            }
        }

        public static void Band(Transform p, string name, float y, float radius, float width, Color metal, int rivets = 0)
        {
            Put(p, name, ItemKit.Tube(radius, radius, width, 6), Mat.Gold, metal, new Vector3(0f, y - width * 0.5f, 0f));
            Put(p, name + "Lip", ItemKit.Torus(radius, width * 0.22f, 14, 4), Mat.Gold, metal * 1.08f, new Vector3(0f, y + width * 0.5f, 0f));
            Put(p, name + "Foot", ItemKit.Torus(radius, width * 0.22f, 14, 4), Mat.Gold, metal * 1.08f, new Vector3(0f, y - width * 0.5f, 0f));
            if (rivets > 0) Studs(p, name + "Rivet", new Vector3(0f, y, 0f), Vector3.up, radius * 1.02f, rivets, width * 0.2f, metal * 1.2f);
        }

        public static void HaloBlade(Transform arm, Color gold, Color glow)
        {
            Put(arm, "Blade", Blade(0.3f, 0.024f, 0.0055f, 0f, 0.24f, 0.62f), Mat.Steel, new Color(0.7f, 0.74f, 0.8f), new Vector3(0f, -0.03f, 0f));
            Glow(arm, "Edge", MeshKit.Box(new Vector3(0.006f, 0.19f, 0.0125f)), Hot(glow, 1.4f), new Vector3(0f, 0.08f, 0f));
            Put(arm, "Hilt", Block(new Vector3(0.11f, 0.014f, 0.02f)), Mat.Gold, gold, new Vector3(0f, -0.037f, 0f));
            foreach (float s in new[] { -1f, 1f })
                Put(arm, "Quillon", Spike(0.008f, 0.03f), Mat.Gold, gold, new Vector3(s * 0.055f, -0.037f, 0f), new Vector3(0f, 0f, -s * 70f));
            Put(arm, "Grip", ItemKit.Tube(0.008f, 0.009f, 0.05f, 6), Mat.Leather, new Color(0.2f, 0.16f, 0.2f), new Vector3(0f, -0.094f, 0f));
            Put(arm, "Pommel", ItemKit.Orb(0.014f, 8, 6), Mat.Gold, gold, new Vector3(0f, -0.1f, 0f));
            MeshKit.MergeParts(arm);
        }

        public static void Pommel(Transform p, string name, float y, float radius, Color metal, bool spiked = false)
        {
            Put(p, name, Turn("armPommel", new[]
            {
                new Vector2(0.001f, -1f), new Vector2(0.55f, -0.92f), new Vector2(0.92f, -0.55f), new Vector2(1f, 0f), new Vector2(0.88f, 0.42f), new Vector2(0.5f, 0.74f), new Vector2(0.42f, 0.95f), new Vector2(0.001f, 1f),
            }, 8), Mat.Steel, metal, new Vector3(0f, y, 0f), Vector3.zero, Vector3.one * radius);
            Put(p, name + "Ring", ItemKit.Torus(radius * 0.98f, radius * 0.12f, 12, 3), Mat.Gold, metal * 1.1f, new Vector3(0f, y, 0f));
            if (spiked) Put(p, name + "Spike", Spike(radius * 0.4f, radius * 1.4f, 8), Mat.Steel, metal, new Vector3(0f, y - radius * 0.9f, 0f), new Vector3(180f, 0f, 0f));
            else Put(p, name + "Cap", ItemKit.Orb(radius * 0.32f, 6, 4), Mat.Gold, metal * 1.15f, new Vector3(0f, y - radius * 0.98f, 0f));
        }

        public static void Guard(Transform p, string name, float y, float span, float bar, Color metal, float droop = 12f)
        {
            Put(p, name, Block(new Vector3(span * 0.34f, bar * 1.25f, bar * 1.5f)), Mat.Gold, metal, new Vector3(0f, y, 0f));
            foreach (float s in new[] { -1f, 1f })
            {
                var arm = Curve(new Vector3(s * span * 0.15f, y, 0f), new Vector3(s * span * 0.34f, y + bar * 0.2f, 0f), new Vector3(s * span * 0.5f, y + bar * 1.2f + span * Mathf.Sin(droop * Mathf.Deg2Rad) * 0.3f, 0f), 7);
                Put(p, name + "Arm", Sweep("guardArm", arm, bar * 0.62f, bar * 0.44f, 8, 1.3f, true, 45f), Mat.Gold, metal, Vector3.zero);
                Put(p, name + "Block", Block(new Vector3(bar * 1.3f, bar * 1.5f, bar * 1.6f)), Mat.Gold, metal * 1.06f, arm[arm.Length - 1], new Vector3(0f, 0f, s * -droop));
            }
            Put(p, name + "Langet", Block(new Vector3(bar * 1.5f, bar * 2.4f, bar * 1.7f)), Mat.Gold, metal * 0.95f, new Vector3(0f, y + bar * 1.2f, 0f));
        }

        public static Color Fittings(int rarity) => rarity switch
        {
            1 => Brass,
            2 => new Color(0.78f, 0.8f, 0.86f),
            3 => ItemKit.Gold,
            _ => DarkIron,
        };

        public static Color SteelOf(int rarity) => rarity switch
        {
            0 => new Color(0.46f, 0.46f, 0.48f),
            2 => new Color(0.74f, 0.78f, 0.86f),
            3 => new Color(0.82f, 0.82f, 0.84f),
            _ => Iron * 1.25f,
        };

        public static void Gem(Transform p, string name, Vector3 at, Vector3 euler, float radius, int rarity, Color metal)
        {
            if (rarity < 3) return;
            ItemKit.Setting(p, name, at, euler, radius, Weapons.RarityColor(rarity) * 0.9f, metal, 6);
        }

        public static void Engrave(Transform p, string name, float y, float radius, int rarity, Color metal)
        {
            if (rarity < 2) return;
            ItemKit.Engrave(p, name, new Vector3(0f, y, 0f), Vector3.zero, radius, radius * 0.08f, metal * 1.1f, 10);
        }

        public static void MarkAdorn(Transform root, WeaponMark mark, float y0, float edge, float radius, float tip)
        {
            if (mark == WeaponMark.None) return;
            var c = Weapons.MarkColor(mark);
            var a = MeshKit.Pivot(root, "Mark" + mark, Vector3.zero);
            float r = Mathf.Max(radius, 0.012f);
            switch (mark)
            {
                case WeaponMark.Thundering:
                {
                    int turns = 5;
                    var coil = new Vector3[turns * 10 + 1];
                    for (int i = 0; i < coil.Length; i++)
                    {
                        float t = i / (coil.Length - 1f), ang = t * turns * Mathf.PI * 2f;
                        coil[i] = new Vector3(Mathf.Cos(ang) * r * 1.35f, Mathf.Lerp(y0, edge, t), Mathf.Sin(ang) * r * 1.35f);
                    }
                    Put(a, "Coil", Sweep("markCoil" + r, coil, r * 0.16f, r * 0.16f, 6), Mat.Gold, new Color(0.85f, 0.5f, 0.3f), Vector3.zero);
                    foreach (float y in new[] { y0, edge })
                        Glow(a, "Node", ItemKit.Orb(r * 0.32f, 12, 8), Hot(c, 1.5f), new Vector3(r * 1.35f, y, 0f));
                    var bolt = new[] { new Vector3(0f, 0f, 0f), new Vector3(0.012f, 0.03f, 0f), new Vector3(-0.008f, 0.05f, 0f), new Vector3(0.01f, 0.085f, 0f) };
                    for (int s = 0; s < 3; s++)
                        Glow(a, "Fork" + s, Sweep("markFork", bolt, 0.0035f, 0.0012f, 5), Hot(c, 1.5f), new Vector3(0f, tip - 0.06f, 0f), new Vector3(0f, s * 120f, 30f));
                    break;
                }
                case WeaponMark.Ravenous:
                {
                    int turns = 4;
                    var sinew = new Vector3[turns * 10 + 1];
                    for (int i = 0; i < sinew.Length; i++)
                    {
                        float t = i / (sinew.Length - 1f), ang = t * turns * Mathf.PI * 2f;
                        sinew[i] = new Vector3(Mathf.Cos(ang) * r * 1.2f, Mathf.Lerp(y0, edge, t), Mathf.Sin(ang) * r * 1.2f);
                    }
                    Put(a, "Sinew", Sweep("markSinew" + r, sinew, r * 0.3f, r * 0.22f, 7), Mat.Leather, new Color(0.38f, 0.07f, 0.06f), Vector3.zero);
                    for (int i = 0; i < 6; i++)
                    {
                        float ang = i * 60f + 15f;
                        var dir = Quaternion.Euler(0f, ang, 0f) * Vector3.right;
                        Put(a, "Tooth" + i, ItemKit.Thorn(r * 0.3f, r * 1.5f), Mat.Bone, Bone, new Vector3(0f, Mathf.Lerp(y0, edge, i / 5f), 0f) + dir * r * 1.15f, Quaternion.FromToRotation(Vector3.up, (dir + Vector3.up * 0.6f).normalized).eulerAngles);
                    }
                    for (int i = 0; i < 3; i++)
                        Glow(a, "Drip" + i, ItemKit.Orb(r * 0.22f, 10, 8), Hot(c, 1.5f), new Vector3(Mathf.Cos(i * 2.1f) * r * 1.3f, y0 - 0.012f - i * 0.006f, Mathf.Sin(i * 2.1f) * r * 1.3f), Vector3.zero, new Vector3(1f, 1.7f, 1f));
                    break;
                }
                default:
                {
                    Put(a, "Collar", ItemKit.Torus(r * 1.3f, r * 0.2f, 24, 8), Mat.Obsidian, new Color(0.2f, 0.16f, 0.26f), new Vector3(0f, edge, 0f));
                    for (int i = 0; i < 5; i++)
                    {
                        float ang = i * 72f;
                        var dir = Quaternion.Euler(0f, ang, 0f) * Vector3.right;
                        var tilt = Quaternion.FromToRotation(Vector3.up, (Vector3.up * 1.6f + dir).normalized).eulerAngles;
                        Glow(a, "Shard" + i, ItemKit.Gem(r * 0.32f, r * 1.8f, 6), Hot(c, 1.4f), new Vector3(0f, edge + r * 0.2f, 0f) + dir * r * 1.3f, tilt);
                    }
                    Glow(a, "Rift", ItemKit.Tube(r * 0.18f, r * 0.05f, Mathf.Max(0.04f, (tip - edge) * 0.5f), 8), Hot(c, 1.5f), new Vector3(0f, edge + r * 0.4f, r * 0.9f));
                    Glow(a, "Split", ItemKit.Tube(r * 0.18f, r * 0.05f, Mathf.Max(0.04f, (tip - edge) * 0.5f), 8), Hot(c, 1.5f), new Vector3(0f, edge + r * 0.4f, -r * 0.9f));
                    break;
                }
            }
        }

        private static Mesh coin;

        public static Mesh Coin => coin != null ? coin : coin = MeshKit.Lathe("lootCoin", new[]
        {
            new Vector2(0.001f, 0f), new Vector2(0.056f, 0f), new Vector2(0.062f, 0.004f), new Vector2(0.062f, 0.012f), new Vector2(0.057f, 0.016f), new Vector2(0.049f, 0.016f), new Vector2(0.045f, 0.012f), new Vector2(0.001f, 0.012f),
        }, 12, false);

        public static void CoinPile(Transform parent, int amount)
        {
            const float floor = -0.3f;
            var gold = new Color(1f, 0.82f, 0.42f);
            Put(parent, "Mound", ItemKit.Lathe("coinMoundHq", new[] { new Vector2(0.001f, 0f), new Vector2(0.17f, 0f), new Vector2(0.15f, 0.02f), new Vector2(0.11f, 0.045f), new Vector2(0.06f, 0.062f), new Vector2(0.001f, 0.068f) }, 10), Mat.Gold, gold * 0.85f, new Vector3(0f, floor, 0f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * 2.4f, rr = 0.03f + (i % 4) * 0.035f;
                float h = 0.068f * (1f - rr / 0.17f);
                Put(parent, "Crust", Coin, Mat.Gold, gold * (0.9f + (i % 3) * 0.06f), new Vector3(Mathf.Cos(a) * rr, floor + h - 0.004f, Mathf.Sin(a) * rr), new Vector3(18f + i * 7f % 20f, -a * Mathf.Rad2Deg, 0f));
            }
            int stacks = amount >= 30 ? 3 : amount >= 12 ? 2 : 1;
            for (int s = 0; s < stacks; s++)
            {
                float a = s * 2.3f + 0.6f, rr = stacks == 1 ? 0.02f : 0.075f;
                int height = 3 + (amount / 6 + s * 2) % 4;
                var at = new Vector3(Mathf.Cos(a) * rr, floor + 0.05f, Mathf.Sin(a) * rr);
                for (int i = 0; i < height; i++)
                    Put(parent, "Stack", Coin, Mat.Gold, gold * (i % 2 == 0 ? 1f : 0.93f), at + new Vector3(Mathf.Sin(i * 1.7f + s) * 0.005f, i * 0.0165f, Mathf.Cos(i * 2.3f + s) * 0.005f), new Vector3(Mathf.Sin(i * 3.1f) * 3f, i * 41f, 0f));
            }
            int loose = Mathf.Clamp(amount / 5, 3, 7);
            for (int i = 0; i < loose; i++)
            {
                float a = i * 2.4f + 0.3f, rr = 0.17f + (i % 3) * 0.035f;
                bool leaning = i % 3 == 1;
                Put(parent, "Loose", Coin, Mat.Gold, gold * 0.95f, new Vector3(Mathf.Cos(a) * rr, floor + (leaning ? 0.03f : 0.001f), Mathf.Sin(a) * rr), new Vector3(leaning ? 62f : (i % 2) * 8f - 4f, -a * Mathf.Rad2Deg, 0f));
            }
            if (amount >= 30)
            {
                var purse = MeshKit.Pivot(parent, "Purse", new Vector3(-0.13f, floor + 0.05f, 0.06f), new Vector3(0f, 30f, 78f));
                Put(purse, "Sack", ItemKit.Lathe("lootPurse", new[] { new Vector2(0.001f, -0.06f), new Vector2(0.05f, -0.055f), new Vector2(0.068f, -0.02f), new Vector2(0.062f, 0.03f), new Vector2(0.032f, 0.06f), new Vector2(0.026f, 0.07f), new Vector2(0.042f, 0.09f), new Vector2(0.03f, 0.1f) }, 10), Mat.Leather, new Color(0.42f, 0.26f, 0.15f), Vector3.zero);
                Put(purse, "Tie", ItemKit.Torus(0.029f, 0.005f, 18, 6), Mat.Cloth, Cord, new Vector3(0f, 0.066f, 0f));
                for (int i = 0; i < 3; i++) Put(purse, "Spill", Coin, Mat.Gold, gold, new Vector3(0.015f * i, 0.11f + i * 0.02f, 0.01f * i), new Vector3(70f + i * 20f, i * 50f, 0f));
            }
            MeshKit.MergeParts(parent);
        }

        private static void Shine(Transform p, Vector3 at, float height, Vector3 euler)
        {
            var go = Glow(p, "Shine", ItemKit.Slab(new Vector3(0.008f, height, 0.004f)), new Color(1f, 0.97f, 0.9f) * 0.55f, at, euler);
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public static void Potion(Transform parent, Color liquid, bool mana)
        {
            if (mana)
            {
                Put(parent, "Glass", MeshKit.Lathe("manaVial", new[] { new Vector2(0.001f, -0.16f), new Vector2(0.048f, -0.156f), new Vector2(0.064f, -0.13f), new Vector2(0.066f, 0.0f), new Vector2(0.044f, 0.05f), new Vector2(0.022f, 0.075f), new Vector2(0.022f, 0.115f), new Vector2(0.028f, 0.122f) }, 8, true), Mat.Smoke, new Color(0.75f, 0.85f, 1f, 0.3f), Vector3.zero);
                Glow(parent, "Liquid", MeshKit.Lathe("manaFill", new[] { new Vector2(0.001f, -0.152f), new Vector2(0.044f, -0.149f), new Vector2(0.058f, -0.126f), new Vector2(0.06f, -0.02f), new Vector2(0.001f, -0.02f) }, 8, true), liquid * 1.1f, Vector3.zero);
                Put(parent, "Cap", ItemKit.Lathe("manaCap", new[] { new Vector2(0.026f, 0f), new Vector2(0.03f, 0.01f), new Vector2(0.026f, 0.03f), new Vector2(0.012f, 0.045f), new Vector2(0.001f, 0.05f) }, 10), Mat.Steel, BrightSteel, new Vector3(0f, 0.118f, 0f));
                for (int i = 0; i < 4; i++)
                {
                    var dir = Quaternion.Euler(0f, i * 90f + 45f, 0f) * Vector3.forward;
                    Put(parent, "Cage" + i, Sweep("manaCage", Curve(dir * 0.05f + Vector3.down * 0.158f, dir * 0.072f + Vector3.down * 0.06f, dir * 0.026f + Vector3.up * 0.09f, 8), 0.0028f, 0.0028f, 6), Mat.Steel, BrightSteel, Vector3.zero);
                }
                Put(parent, "Foot", ItemKit.Torus(0.05f, 0.004f, 28, 6), Mat.Steel, BrightSteel, new Vector3(0f, -0.156f, 0f));
                Shine(parent, new Vector3(0.042f, -0.06f, 0.046f), 0.09f, new Vector3(0f, -45f, 0f));
            }
            else
            {
                Put(parent, "Glass", ItemKit.Lathe("healFlask", new[] { new Vector2(0.001f, -0.15f), new Vector2(0.06f, -0.145f), new Vector2(0.098f, -0.112f), new Vector2(0.108f, -0.06f), new Vector2(0.098f, -0.012f), new Vector2(0.058f, 0.028f), new Vector2(0.03f, 0.048f), new Vector2(0.027f, 0.1f), new Vector2(0.033f, 0.11f) }, 12), Mat.Smoke, new Color(1f, 0.8f, 0.8f, 0.28f), Vector3.zero);
                Glow(parent, "Liquid", ItemKit.Lathe("healFill", new[] { new Vector2(0.001f, -0.142f), new Vector2(0.056f, -0.138f), new Vector2(0.092f, -0.108f), new Vector2(0.1f, -0.06f), new Vector2(0.094f, -0.03f), new Vector2(0.001f, -0.03f) }, 12), liquid * 1.1f, Vector3.zero);
                Put(parent, "Band", ItemKit.Torus(0.03f, 0.0045f, 22, 6), Mat.Gold, Brass, new Vector3(0f, 0.06f, 0f));
                Shine(parent, new Vector3(0.06f, -0.06f, 0.07f), 0.08f, new Vector3(0f, -40f, 12f));
            }
            Put(parent, "Cork", ItemKit.Tube(0.024f, 0.028f, 0.045f, 10), Mat.Wood, new Color(0.62f, 0.46f, 0.3f), new Vector3(0f, mana ? 0.1f : 0.098f, 0f));
            if (!mana)
            {
                Put(parent, "Wax", ItemKit.Lathe("potionWax", new[] { new Vector2(0.034f, 0f), new Vector2(0.035f, 0.012f), new Vector2(0.022f, 0.024f), new Vector2(0.001f, 0.028f) }, 10), Mat.Cloth, new Color(0.55f, 0.07f, 0.06f), new Vector3(0f, 0.132f, 0f));
                Put(parent, "Cord", ItemKit.Torus(0.029f, 0.003f, 18, 6), Mat.Cloth, Cord, new Vector3(0f, 0.085f, 0f));
                Put(parent, "Tag", ItemKit.Slab(new Vector3(0.03f, 0.042f, 0.003f)), Mat.Cloth, new Color(0.85f, 0.78f, 0.6f), new Vector3(0.036f, 0.05f, 0.012f), new Vector3(0f, 30f, -18f));
            }
            MeshKit.MergeParts(parent);
        }

        public static void Tome(Transform parent, Color glow)
        {
            var book = MeshKit.Pivot(parent, "Tome", Vector3.zero, new Vector3(0f, 20f, 0f));
            var hide = new Color(0.3f, 0.12f, 0.12f);
            foreach (float y in new[] { -0.028f, 0.028f }) Put(book, "Cover", ItemKit.Slab(new Vector3(0.26f, 0.014f, 0.34f)), Mat.Leather, hide, new Vector3(0f, y, 0f));
            Put(book, "Pages", ItemKit.Slab(new Vector3(0.244f, 0.044f, 0.322f)), Mat.Cloth, new Color(0.86f, 0.8f, 0.64f), new Vector3(0.006f, 0f, 0f));
            for (int i = 0; i < 3; i++) Put(book, "Leaf" + i, ItemKit.Slab(new Vector3(0.002f, 0.04f, 0.32f)), Mat.Cloth, new Color(0.7f, 0.64f, 0.5f), new Vector3(0.129f, 0f, 0f) + Vector3.up * (i - 1) * 0.012f);
            Put(book, "Spine", ItemKit.Tube(0.035f, 0.035f, 0.344f, 10), Mat.Leather, hide * 0.8f, new Vector3(-0.124f, 0f, -0.172f), new Vector3(90f, 0f, 0f), new Vector3(0.6f, 1f, 1f));
            for (int i = 0; i < 4; i++) Put(book, "Rib" + i, ItemKit.Torus(0.036f, 0.005f, 20, 6), Mat.Leather, hide * 0.6f, new Vector3(-0.124f, 0f, -0.12f + i * 0.08f), new Vector3(90f, 0f, 0f), new Vector3(0.6f, 1f, 1f));
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f })
                    Put(book, "Corner", ItemKit.Slab(new Vector3(0.04f, 0.066f, 0.04f)), Mat.Gold, ItemKit.Gold * 0.8f, new Vector3(x * 0.115f, 0f, z * 0.155f));
            Put(book, "Clasp", ItemKit.Slab(new Vector3(0.05f, 0.07f, 0.03f)), Mat.Leather, hide * 0.7f, new Vector3(0.13f, 0f, 0f));
            Put(book, "Hasp", ItemKit.Slab(new Vector3(0.02f, 0.03f, 0.034f)), Mat.Gold, ItemKit.Gold * 0.85f, new Vector3(0.155f, 0.012f, 0f));
            var sigil = MeshKit.Pivot(book, "Sigil", new Vector3(0.01f, 0.037f, 0f));
            Put(sigil, "Frame", ItemKit.Torus(0.07f, 0.006f, 36, 8), Mat.Gold, ItemKit.Gold * 0.85f, Vector3.zero);
            Glow(sigil, "Rune", ItemKit.Torus(0.05f, 0.003f, 32, 6), Hot(glow, 1.4f), Vector3.zero);
            for (int i = 0; i < 3; i++) Glow(sigil, "Stroke" + i, ItemKit.Slab(new Vector3(0.004f, 0.003f, 0.09f)), Hot(glow, 1.3f), Vector3.zero, new Vector3(0f, i * 60f, 0f));
            Glow(sigil, "Eye", ItemKit.Cabochon(0.016f, 0.01f), Hot(glow, 1.5f), Vector3.zero);
            Put(book, "Ribbon", ItemKit.Slab(new Vector3(0.016f, 0.003f, 0.1f)), Mat.Cloth, new Color(0.6f, 0.08f, 0.08f), new Vector3(0.05f, -0.01f, 0.2f), new Vector3(20f, 10f, 0f));
            MeshKit.MergeParts(book);
        }

        public static void Elixir(Transform parent, Color glow)
        {
            Put(parent, "Glass", ItemKit.Lathe("elixirGlass", new[] { new Vector2(0.001f, -0.17f), new Vector2(0.07f, -0.16f), new Vector2(0.12f, -0.11f), new Vector2(0.13f, -0.04f), new Vector2(0.11f, 0.02f), new Vector2(0.05f, 0.07f), new Vector2(0.034f, 0.1f), new Vector2(0.034f, 0.15f), new Vector2(0.04f, 0.16f) }, 12), Mat.Smoke, new Color(1f, 0.95f, 0.85f, 0.26f), Vector3.zero);
            Glow(parent, "Liquid", ItemKit.Lathe("elixirFill", new[] { new Vector2(0.001f, -0.16f), new Vector2(0.066f, -0.152f), new Vector2(0.112f, -0.106f), new Vector2(0.12f, -0.05f), new Vector2(0.108f, 0f), new Vector2(0.001f, 0f) }, 12), Hot(glow, 1.25f), Vector3.zero);
            foreach (var (y, rad) in new[] { (-0.16f, 0.07f), (-0.06f, 0.13f), (0.02f, 0.11f) }) ItemKit.Filigree(parent, "Filigree", new Vector3(0f, y, 0f), Vector3.zero, rad + 0.004f, 6, 0.0035f, ItemKit.Gold * 0.85f);
            for (int i = 0; i < 6; i++)
            {
                var dir = Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward;
                Put(parent, "Rib" + i, Sweep("elixirRib", Curve(dir * 0.074f + Vector3.down * 0.16f, dir * 0.15f + Vector3.down * 0.06f, dir * 0.05f + Vector3.up * 0.07f, 9), 0.003f, 0.003f, 6), Mat.Gold, ItemKit.Gold * 0.8f, Vector3.zero);
            }
            Put(parent, "Neck", ItemKit.Torus(0.036f, 0.006f, 22, 6), Mat.Gold, ItemKit.Gold, new Vector3(0f, 0.12f, 0f));
            Put(parent, "Stopper", ItemKit.Lathe("elixirStopper", new[] { new Vector2(0.03f, 0f), new Vector2(0.044f, 0.01f), new Vector2(0.04f, 0.025f), new Vector2(0.014f, 0.035f), new Vector2(0.001f, 0.04f) }, 12), Mat.Gold, ItemKit.Gold, new Vector3(0f, 0.155f, 0f));
            Glow(parent, "Jewel", ItemKit.Gem(0.018f, 0.03f, 8), Hot(glow, 1.4f), new Vector3(0f, 0.21f, 0f));
            Shine(parent, new Vector3(0.08f, -0.06f, 0.09f), 0.1f, new Vector3(0f, -40f, 10f));
            MeshKit.MergeParts(parent);
        }

        public static void Casket(Transform parent, Color seam)
        {
            var wood = new Color(0.3f, 0.2f, 0.16f);
            var iron = DarkIron * 1.4f;
            var gilt = ItemKit.Gold * 0.8f;
            Put(parent, "Casket", ItemKit.Slab(new Vector3(0.9f, 0.15f, 0.26f)), Mat.Wood, wood, Vector3.zero);
            Put(parent, "Plinth", ItemKit.Slab(new Vector3(0.94f, 0.03f, 0.29f)), Mat.Wood, wood * 0.75f, new Vector3(0f, -0.075f, 0f));
            Put(parent, "Lid", ItemKit.Slab(new Vector3(0.92f, 0.05f, 0.28f)), Mat.Wood, wood * 0.8f, new Vector3(0f, 0.1f, 0f));
            Put(parent, "Roof", ItemKit.Slab(new Vector3(0.84f, 0.04f, 0.2f)), Mat.Wood, wood * 0.7f, new Vector3(0f, 0.14f, 0f));
            Put(parent, "Ridge", ItemKit.Slab(new Vector3(0.78f, 0.022f, 0.06f)), Mat.Gold, gilt, new Vector3(0f, 0.17f, 0f));
            for (int i = 0; i < 9; i++) Put(parent, "Crest" + i, ItemKit.Thorn(0.01f, i % 2 == 0 ? 0.04f : 0.026f), Mat.Gold, gilt, new Vector3(-0.36f + i * 0.09f, 0.18f, 0f));
            foreach (float x in new[] { -0.32f, 0f, 0.32f })
            {
                Put(parent, "Band", ItemKit.Slab(new Vector3(0.04f, 0.2f, 0.275f)), Mat.Steel, iron, new Vector3(x, 0.02f, 0f));
                Put(parent, "BandTop", ItemKit.Slab(new Vector3(0.04f, 0.012f, 0.21f)), Mat.Steel, iron, new Vector3(x, 0.162f, 0f));
                foreach (float z in new[] { -1f, 1f }) foreach (float y in new[] { -0.04f, 0.06f })
                    Put(parent, "Rivet", ItemKit.Orb(0.007f, 10, 6), Mat.Gold, gilt, new Vector3(x, y, z * 0.139f));
            }
            foreach (float x in new[] { -1f, 1f })
            {
                Put(parent, "Handle", ItemKit.Torus(0.035f, 0.007f, 20, 6), Mat.Steel, iron, new Vector3(x * 0.465f, 0.02f, 0f), new Vector3(0f, 0f, 90f));
                Put(parent, "HandleMount", ItemKit.Slab(new Vector3(0.012f, 0.05f, 0.05f)), Mat.Steel, iron, new Vector3(x * 0.452f, 0.05f, 0f));
                foreach (float z in new[] { -1f, 1f }) Put(parent, "Foot", ItemKit.Orb(0.022f, 12, 8), Mat.Gold, gilt, new Vector3(x * 0.42f, -0.095f, z * 0.11f));
            }
            Put(parent, "LockPlate", ItemKit.Slab(new Vector3(0.08f, 0.09f, 0.012f)), Mat.Gold, gilt, new Vector3(0f, 0.03f, 0.134f));
            Put(parent, "Keyhole", ItemKit.Slab(new Vector3(0.012f, 0.03f, 0.004f)), Mat.Dark, new Color(0.04f, 0.03f, 0.03f), new Vector3(0f, 0.02f, 0.141f));
            Put(parent, "CrossV", ItemKit.Slab(new Vector3(0.024f, 0.006f, 0.12f)), Mat.Gold, gilt, new Vector3(0.16f, 0.163f, 0f));
            Put(parent, "CrossH", ItemKit.Slab(new Vector3(0.07f, 0.006f, 0.024f)), Mat.Gold, gilt, new Vector3(0.16f, 0.163f, 0.02f));
            Glow(parent, "Seam", ItemKit.Slab(new Vector3(0.9f, 0.01f, 0.265f)), Hot(seam, 1.3f), new Vector3(0f, 0.077f, 0f));
            MeshKit.MergeParts(parent);
        }

        public static void Tablet(Transform parent, Color glow)
        {
            var stone = new Color(0.55f, 0.53f, 0.5f);
            Put(parent, "Tablet", ItemKit.Slab(new Vector3(0.22f, 0.22f, 0.055f)), Mat.StoneWall, stone, new Vector3(0f, -0.03f, 0f));
            Put(parent, "Arch", ItemKit.Tube(0.11f, 0.11f, 0.055f, 16), Mat.StoneWall, stone, new Vector3(0f, 0.08f, -0.0275f), new Vector3(90f, 0f, 0f));
            Put(parent, "Plinth", ItemKit.Slab(new Vector3(0.25f, 0.035f, 0.07f)), Mat.StoneWall, stone * 0.8f, new Vector3(0f, -0.15f, 0f));
            Put(parent, "Border", ItemKit.Torus(0.085f, 0.006f, 36, 6), Mat.StoneWall, stone * 0.75f, new Vector3(0f, 0.03f, 0.028f), new Vector3(90f, 0f, 0f));
            var face = MeshKit.Pivot(parent, "Glyph", new Vector3(0f, 0.03f, 0.03f), new Vector3(90f, 0f, 0f));
            Glow(face, "Ring", ItemKit.Torus(0.062f, 0.004f, 32, 6), Hot(glow, 1.5f), Vector3.zero);
            Glow(face, "Stem", ItemKit.Slab(new Vector3(0.012f, 0.005f, 0.14f)), Hot(glow, 1.5f), Vector3.zero);
            Glow(face, "Bar", ItemKit.Slab(new Vector3(0.09f, 0.005f, 0.012f)), Hot(glow, 1.5f), new Vector3(0f, 0f, -0.03f));
            foreach (float s in new[] { -1f, 1f }) Glow(face, "Arm", ItemKit.Slab(new Vector3(0.01f, 0.005f, 0.05f)), Hot(glow, 1.5f), new Vector3(s * 0.025f, 0f, 0.03f), new Vector3(0f, s * 35f, 0f));
            for (int i = 0; i < 3; i++) Put(parent, "Chip" + i, ItemKit.Orb(0.012f, 10, 6), Mat.StoneWall, stone * 0.6f, new Vector3(-0.1f + i * 0.1f, -0.13f + (i % 2) * 0.2f, 0.024f), Vector3.zero, new Vector3(1f, 0.6f, 0.5f));
            MeshKit.MergeParts(parent);
        }

        public static void BoneScrap(Transform parent)
        {
            var bone = Bone;
            var femur = MeshKit.Pivot(parent, "Femur", new Vector3(0f, -0.21f, 0f), new Vector3(0f, 20f, 82f));
            Put(femur, "Shaft", ItemKit.Lathe("lootFemur", new[] { new Vector2(0.001f, -0.16f), new Vector2(0.026f, -0.155f), new Vector2(0.03f, -0.13f), new Vector2(0.018f, -0.1f), new Vector2(0.015f, 0f), new Vector2(0.018f, 0.1f), new Vector2(0.03f, 0.13f), new Vector2(0.026f, 0.155f), new Vector2(0.001f, 0.16f) }, 10), Mat.Bone, bone, Vector3.zero);
            foreach (float y in new[] { -0.15f, 0.15f })
                foreach (float s in new[] { -1f, 1f })
                    Put(femur, "Condyle", ItemKit.Orb(0.022f, 12, 8), Mat.Bone, bone * 0.95f, new Vector3(s * 0.016f, y, 0f));
            Put(parent, "Rib", Sweep("lootRib", Arc(0.11f, 20f, 150f, 9), 0.008f, 0.005f, 7, 0.5f), Mat.Bone, bone * 0.9f, new Vector3(0.02f, -0.23f, -0.02f), new Vector3(0f, 40f, 0f));
            Put(parent, "Vertebra", ItemKit.Orb(0.026f, 12, 8), Mat.Bone, bone * 0.88f, new Vector3(-0.08f, -0.23f, 0.06f), Vector3.zero, new Vector3(1f, 0.7f, 1f));
            for (int i = 0; i < 3; i++) Put(parent, "Process" + i, ItemKit.Thorn(0.008f, 0.03f), Mat.Bone, bone * 0.85f, new Vector3(-0.08f, -0.23f, 0.06f), new Vector3(i == 0 ? 0f : 90f, i * 90f, 0f));
            MeshKit.MergeParts(parent);
        }

        public static void ClothScrap(Transform parent)
        {
            var cloth = new Color(0.42f, 0.3f, 0.48f);
            var roll = MeshKit.Pivot(parent, "Bolt", new Vector3(0f, -0.2f, 0f), new Vector3(0f, 25f, 90f));
            Put(roll, "Roll", ItemKit.Tube(0.05f, 0.05f, 0.24f, 12), Mat.Cloth, cloth, new Vector3(0f, -0.12f, 0f));
            foreach (float y in new[] { -0.121f, 0.121f })
                for (int i = 0; i < 3; i++) Put(roll, "Layer", ItemKit.Torus(0.014f + i * 0.013f, 0.003f, 22, 6), Mat.Cloth, cloth * (0.75f + i * 0.08f), new Vector3(0f, y, 0f));
            foreach (float y in new[] { -0.06f, 0.06f }) Put(roll, "Tie", ItemKit.Torus(0.052f, 0.004f, 24, 6), Mat.Cloth, Cord, new Vector3(0f, y, 0f));
            Put(roll, "Flap", ItemKit.Slab(new Vector3(0.006f, 0.2f, 0.09f)), Mat.Cloth, cloth * 0.9f, new Vector3(0.05f, 0f, 0.04f), new Vector3(0f, 20f, 0f));
            Put(roll, "Trim", ItemKit.Slab(new Vector3(0.007f, 0.2f, 0.012f)), Mat.Gold, Brass, new Vector3(0.053f, 0f, 0.085f), new Vector3(0f, 20f, 0f));
            MeshKit.MergeParts(roll);
        }

        public static void IronScrap(Transform parent)
        {
            var iron = Iron;
            var bar = Curve(new Vector3(-0.11f, -0.27f, 0f), new Vector3(0.0f, -0.24f, 0.05f), new Vector3(0.1f, -0.275f, 0.02f), 8);
            Put(parent, "Bar", Sweep("lootBar", bar, 0.014f, 0.012f, 4, 1f, true, 45f), Mat.Steel, iron, Vector3.zero);
            Put(parent, "Shoe", ItemKit.Torus(0.06f, 0.011f, 24, 6, 220f), Mat.Steel, iron * 0.85f, new Vector3(0.02f, -0.285f, -0.06f), new Vector3(0f, 30f, 0f), new Vector3(1f, 0.6f, 1f));
            for (int i = 0; i < 3; i++)
            {
                var at = new Vector3(-0.06f + i * 0.05f, -0.28f, 0.07f);
                var e = new Vector3(85f, i * 50f, 0f);
                Put(parent, "Nail" + i, ItemKit.Tube(0.004f, 0.002f, 0.07f, 8), Mat.Steel, iron * 0.7f, at, e);
                Put(parent, "NailHead" + i, ItemKit.Tube(0.009f, 0.009f, 0.004f, 8), Mat.Steel, iron * 0.75f, at, e);
            }
            Studs(parent, "Rivet", new Vector3(-0.02f, -0.29f, -0.02f), Vector3.up, 0.04f, 3, 0.008f, iron * 0.8f);
            MeshKit.MergeParts(parent);
        }

        public static void EmberCluster(Transform parent, int amount, Color c)
        {
            int shards = Mathf.Clamp(2 + amount / 3, 3, 9);
            Put(parent, "Coal", ItemKit.Orb(0.045f, 14, 10), Mat.Basalt, new Color(0.12f, 0.08f, 0.07f), new Vector3(0f, -0.25f, 0f), Vector3.zero, new Vector3(1.3f, 0.6f, 1.1f));
            for (int i = 0; i < 4; i++) Glow(parent, "Crack" + i, ItemKit.Slab(new Vector3(0.004f, 0.004f, 0.06f)), Hot(c, 1.3f), new Vector3(0f, -0.225f, 0f), new Vector3(0f, i * 47f, 0f));
            for (int i = 0; i < shards; i++)
            {
                float a = i * 2.4f, rr = 0.03f + (i % 3) * 0.035f;
                var at = new Vector3(Mathf.Cos(a) * rr, -0.2f + (i % 4) * 0.035f, Mathf.Sin(a) * rr);
                var tilt = Quaternion.FromToRotation(Vector3.up, (Vector3.up * 2f + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a))).normalized).eulerAngles + new Vector3(0f, i * 61f, 0f);
                Glow(parent, "Ember" + i, ItemKit.Gem(0.018f + (i % 3) * 0.006f, 0.08f + (i % 2) * 0.03f, 6), Hot(c, 1.4f), at, tilt);
            }
            Glow(parent, "Heart", ItemKit.Orb(0.02f, 12, 8), Hot(c, 1.5f), new Vector3(0f, -0.18f, 0f));
            MeshKit.MergeParts(parent);
        }

        public static void Cuirass(Transform parent, Color trim)
        {
            var steel = Iron * 1.3f;
            var body = MeshKit.Pivot(parent, "Cuirass", new Vector3(0f, -0.2f, 0f));
            Put(body, "Plate", ItemKit.Lathe("lootCuirass", new[] { new Vector2(0.15f, 0f), new Vector2(0.165f, 0.06f), new Vector2(0.185f, 0.18f), new Vector2(0.18f, 0.28f), new Vector2(0.14f, 0.36f), new Vector2(0.08f, 0.39f) }, 12), Mat.Steel, steel, Vector3.zero, Vector3.zero, new Vector3(1f, 1f, 0.62f));
            Put(body, "Ridge", ItemKit.Slab(new Vector3(0.018f, 0.3f, 0.02f)), Mat.Steel, steel * 1.1f, new Vector3(0f, 0.2f, 0.11f), new Vector3(-6f, 0f, 0f));
            Put(body, "Gorget", ItemKit.Torus(0.08f, 0.014f, 28, 8), Mat.Steel, steel * 0.9f, new Vector3(0f, 0.39f, 0f), Vector3.zero, new Vector3(1f, 1f, 0.7f));
            Put(body, "Belt", ItemKit.Torus(0.152f, 0.012f, 36, 6), Mat.Leather, Hide, new Vector3(0f, 0.02f, 0f), Vector3.zero, new Vector3(1f, 1f, 0.62f));
            Put(body, "Buckle", ItemKit.Slab(new Vector3(0.04f, 0.032f, 0.01f)), Mat.Gold, Brass, new Vector3(0f, 0.02f, 0.095f));
            for (int i = 0; i < 3; i++) Put(body, "Tasset" + i, ItemKit.Slab(new Vector3(0.1f, 0.05f, 0.012f)), Mat.Steel, steel * (0.9f + i * 0.04f), new Vector3(0f, -0.02f - i * 0.042f, 0.09f - i * 0.004f), new Vector3(8f, 0f, 0f));
            foreach (float s in new[] { -1f, 1f })
            {
                var pad = MeshKit.Pivot(body, "Pauldron", new Vector3(s * 0.19f, 0.33f, 0f), new Vector3(0f, 0f, s * -28f));
                Put(pad, "Dome", ItemKit.Lathe("lootPauldron", new[] { new Vector2(0.09f, 0f), new Vector2(0.085f, 0.03f), new Vector2(0.06f, 0.06f), new Vector2(0.001f, 0.075f) }, 12), Mat.Steel, steel, Vector3.zero, Vector3.zero, new Vector3(1f, 1f, 0.9f));
                for (int k = 0; k < 2; k++) Put(pad, "Lame" + k, ItemKit.Torus(0.09f - k * 0.004f, 0.007f, 28, 6, 200f), Mat.Steel, steel * 0.92f, new Vector3(0f, -0.016f - k * 0.02f, 0f), new Vector3(0f, 170f, 0f), new Vector3(1f, 1f, 0.9f));
                Studs(pad, "PadRivet", new Vector3(0f, 0.012f, 0f), Vector3.up, 0.08f, 5, 0.006f, Brass);
            }
            Glow(body, "Trim", ItemKit.Torus(0.15f, 0.005f, 36, 6), trim * 1.4f, new Vector3(0f, 0.0f, 0f), Vector3.zero, new Vector3(1.01f, 1f, 0.63f));
            Glow(body, "Heart", ItemKit.Cabochon(0.022f, 0.01f), trim * 1.3f, new Vector3(0f, 0.25f, 0.118f), new Vector3(80f, 0f, 0f));
            MeshKit.MergeParts(body);
        }

        public static void Amulet(Transform parent, Color stone)
        {
            var gilt = ItemKit.Gold * 0.85f;
            var a = MeshKit.Pivot(parent, "Amulet", Vector3.zero);
            Put(a, "Frame", ItemKit.Torus(0.09f, 0.012f, 40, 8), Mat.Gold, gilt, Vector3.zero, new Vector3(90f, 0f, 0f));
            Put(a, "Back", ItemKit.Cabochon(0.085f, 0.012f), Mat.Gold, gilt * 0.8f, new Vector3(0f, 0f, -0.006f), new Vector3(-90f, 0f, 0f));
            ItemKit.Setting(a, "Stone", new Vector3(0f, 0f, 0.008f), Vector3.zero, 0.05f, stone, gilt, 8);
            for (int i = 0; i < 8; i++)
            {
                float ang = i * Mathf.PI / 4f;
                Put(a, "Bead" + i, ItemKit.Orb(0.009f, 12, 8), Mat.Gold, gilt * 1.15f, new Vector3(Mathf.Cos(ang) * 0.103f, Mathf.Sin(ang) * 0.103f, 0f));
            }
            for (int i = 0; i < 4; i++)
            {
                float ang = i * 90f + 45f;
                Put(a, "Curl" + i, ItemKit.Torus(0.016f, 0.003f, 18, 6), Mat.Gold, gilt, Quaternion.Euler(0f, 0f, ang) * new Vector3(0.07f, 0f, 0.01f), new Vector3(0f, 0f, ang));
            }
            Put(a, "Bail", ItemKit.Torus(0.018f, 0.005f, 20, 6), Mat.Gold, gilt, new Vector3(0f, 0.115f, 0f), new Vector3(0f, 90f, 90f));
            ItemKit.Chain(a, "Chain", new Vector3(0f, 0.135f, 0f), new Vector3(0f, 0.24f, 0f), 0.02f, gilt);
            MeshKit.MergeParts(a);
        }

        public static Transform Forearm(Transform hand, HandStyle style, Color sleeve, Color trim)
        {
            var arm = MeshKit.Pivot(hand, "Forearm", Vector3.zero);
            var back = new Vector3(-100f, 0f, 0f);
            switch (style)
            {
                case HandStyle.Plate:
                    Put(arm, "Vambrace", ItemKit.Lathe("vambrace", new[] { new Vector2(0.074f, 0f), new Vector2(0.078f, 0.12f), new Vector2(0.08f, 0.24f), new Vector2(0.086f, 0.33f), new Vector2(0.09f, 0.36f) }, 12), Mat.Steel, Iron * 1.2f, new Vector3(0f, -0.035f, -0.06f), back);
                    Put(arm, "Cuff", ItemKit.Lathe("gauntCuff", new[] { new Vector2(0.06f, 0f), new Vector2(0.075f, 0.03f), new Vector2(0.094f, 0.07f), new Vector2(0.098f, 0.09f) }, 12), Mat.Steel, Iron * 1.3f, new Vector3(0f, -0.02f, 0.01f), back);
                    Put(arm, "CuffRoll", ItemKit.Torus(0.097f, 0.007f, 28, 6), Mat.Gold, trim, new Vector3(0f, -0.036f, -0.08f), back);
                    foreach (float z in new[] { -0.17f, -0.27f })
                    {
                        Put(arm, "Strap", ItemKit.Torus(0.082f, 0.0065f, 28, 6), Mat.Leather, Hide, new Vector3(0f, -0.055f + z * 0.17f, z), back);
                        Put(arm, "Buckle", ItemKit.Slab(new Vector3(0.022f, 0.006f, 0.018f)), Mat.Gold, trim, new Vector3(0.078f, -0.055f + z * 0.17f, z), new Vector3(0f, 0f, 90f));
                    }
                    Studs(arm, "VamRivet", new Vector3(0f, -0.03f, -0.06f), Quaternion.Euler(back) * Vector3.up, 0.096f, 8, 0.005f, trim);
                    break;
                case HandStyle.Bare:
                    Put(arm, "Skin", ItemKit.Lathe("bareArm", new[] { new Vector2(0.045f, 0f), new Vector2(0.052f, 0.1f), new Vector2(0.066f, 0.26f), new Vector2(0.075f, 0.4f) }, 12), Mat.Marble, Skin, new Vector3(0f, -0.02f, -0.04f), back);
                    for (int i = 0; i < 5; i++)
                        Put(arm, "Binding" + i, ItemKit.Torus(0.05f + i * 0.0035f, 0.006f, 24, 6), Mat.Cloth, i % 2 == 0 ? new Color(0.62f, 0.56f, 0.46f) : new Color(0.5f, 0.42f, 0.34f), new Vector3(0f, -0.025f - i * 0.004f, -0.05f - i * 0.028f), back + new Vector3(i % 2 == 0 ? 10f : -10f, 0f, 0f));
                    Put(arm, "Stain", ItemKit.Torus(0.06f, 0.004f, 24, 6), Mat.Cloth, new Color(0.45f, 0.08f, 0.06f), new Vector3(0f, -0.04f, -0.2f), back);
                    break;
                default:
                {
                    bool robe = style == HandStyle.Robe;
                    Put(arm, "Glove", ItemKit.Lathe("gloveCuff", new[] { new Vector2(0.05f, 0f), new Vector2(0.056f, 0.04f), new Vector2(0.07f, 0.09f), new Vector2(0.074f, 0.1f) }, 12), Mat.Leather, robe ? Hide * 1.2f : Hide, new Vector3(0f, -0.02f, -0.02f), back);
                    Put(arm, "Sleeve", ItemKit.Lathe(robe ? "robeSleeve" : "coatSleeve", robe
                        ? new[] { new Vector2(0.072f, 0f), new Vector2(0.09f, 0.1f), new Vector2(0.11f, 0.26f), new Vector2(0.12f, 0.42f) }
                        : new[] { new Vector2(0.068f, 0f), new Vector2(0.074f, 0.14f), new Vector2(0.082f, 0.3f), new Vector2(0.09f, 0.42f) }, 12), Mat.Cloth, sleeve, new Vector3(0f, -0.036f, -0.1f), back);
                    Put(arm, "Hem", ItemKit.Torus(robe ? 0.074f : 0.07f, 0.008f, 28, 6), Mat.Cloth, trim, new Vector3(0f, -0.036f, -0.1f), back);
                    if (!robe)
                    {
                        Put(arm, "Turnback", ItemKit.Tube(0.078f, 0.08f, 0.05f, 12), Mat.Cloth, sleeve * 0.75f, new Vector3(0f, -0.04f, -0.12f), back);
                        for (int i = 0; i < 3; i++) Put(arm, "Button" + i, ItemKit.Orb(0.007f, 10, 6), Mat.Gold, trim, new Vector3(0.078f, -0.045f - i * 0.004f, -0.13f - i * 0.02f));
                    }
                    break;
                }
            }
            return arm;
        }

        public static Transform Palm(Transform grip, HandStyle style)
        {
            var palm = MeshKit.Pivot(grip, "Fist", new Vector3(0f, 0.08f, 0f));
            string mat = style == HandStyle.Plate ? Mat.Steel : style == HandStyle.Bare ? Mat.Marble : Mat.Leather;
            var tint = style == HandStyle.Plate ? Iron * 1.25f : style == HandStyle.Bare ? Skin : Hide * 1.2f;
            Put(palm, "Back", ItemKit.Slab(new Vector3(0.08f, 0.026f, 0.085f)), mat, tint, Vector3.zero);
            Put(palm, "Heel", ItemKit.Orb(0.036f, 14, 10), mat, tint * 0.95f, new Vector3(0f, -0.006f, -0.04f), Vector3.zero, new Vector3(1.2f, 0.6f, 1f));
            for (int f = 0; f < 4; f++)
            {
                float x = -0.03f + f * 0.02f, len = 0.07f - Mathf.Abs(f - 1.5f) * 0.01f;
                var path = Curve(new Vector3(x, 0f, 0.035f), new Vector3(x * 1.1f, 0.008f, 0.035f + len * 0.6f), new Vector3(x * 1.15f, 0.026f, 0.035f + len), 6);
                Put(palm, "Finger" + f, Sweep("palmFinger" + f, path, 0.0105f, 0.0085f, 9), mat, tint, Vector3.zero);
            }
            var thumb = Curve(new Vector3(-0.04f, 0f, -0.01f), new Vector3(-0.07f, 0.01f, 0.02f), new Vector3(-0.07f, 0.03f, 0.05f), 6);
            Put(palm, "Thumb", Sweep("palmThumb", thumb, 0.012f, 0.0095f, 9), mat, tint, Vector3.zero);
            return palm;
        }

        public static Transform Fist(Transform grip, HandStyle style, float haft, float yaw = 0f, float y = 0f)
        {
            var fist = MeshKit.Pivot(grip, "Fist", new Vector3(0f, y, 0f), new Vector3(0f, yaw, 0f));
            string mat = style == HandStyle.Plate ? Mat.Steel : style == HandStyle.Bare ? Mat.Marble : Mat.Leather;
            var tint = style == HandStyle.Plate ? Iron * 1.25f : style == HandStyle.Bare ? Skin : style == HandStyle.Robe ? Hide * 1.2f : Hide;
            float fr = style == HandStyle.Plate ? 0.0125f : 0.011f;
            float wrap = haft + fr * 1.05f;
            Put(fist, "Back", ItemKit.Slab(new Vector3(0.03f, 0.092f, 0.072f)), mat, tint, new Vector3(-wrap - 0.004f, 0f, -0.026f), new Vector3(0f, -28f, 0f));
            Put(fist, "Heel", ItemKit.Orb(0.034f, 14, 10), mat, tint * 0.95f, new Vector3(-wrap * 0.6f, -0.026f, -0.05f), Vector3.zero, new Vector3(1f, 1.3f, 1.1f));
            for (int f = 0; f < 4; f++)
            {
                float fy = 0.034f - f * 0.022f;
                var path = Arc(wrap, 160f, 395f - f * 6f, 9);
                Put(fist, "Finger" + f, Sweep("finger" + style, path, fr, fr * 0.86f, style == HandStyle.Plate ? 6 : 9, 1f, style == HandStyle.Plate), mat, f % 2 == 0 ? tint : tint * 0.94f, new Vector3(0f, fy, 0f), new Vector3(0f, 0f, 0f));
                Put(fist, "Knuckle" + f, ItemKit.Orb(fr * 1.18f, 12, 8), mat, tint * 1.05f, new Vector3(Mathf.Cos(160f * Mathf.Deg2Rad) * wrap, fy, Mathf.Sin(160f * Mathf.Deg2Rad) * wrap));
                if (style == HandStyle.Plate)
                    Put(fist, "Plate" + f, ItemKit.Slab(new Vector3(0.012f, 0.02f, 0.026f)), Mat.Steel, Iron * 1.35f, new Vector3(Mathf.Cos(178f * Mathf.Deg2Rad) * (wrap + fr), fy, Mathf.Sin(178f * Mathf.Deg2Rad) * (wrap + fr)), new Vector3(0f, -10f, 0f));
            }
            var thumb = Curve(new Vector3(-wrap * 0.6f, -0.03f, -0.05f), new Vector3(-wrap * 0.2f, 0.06f, -wrap * 1.6f), new Vector3(wrap * 0.6f, 0.05f, -wrap * 0.6f), 8);
            Put(fist, "Thumb", Sweep("thumb" + style, thumb, fr * 1.25f, fr * 0.95f, 9, 1f, style == HandStyle.Plate), mat, tint, Vector3.zero);
            if (style == HandStyle.Plate)
            {
                Put(fist, "KnuckleGuard", Sweep("knuckleGuard", Arc(wrap + fr * 1.9f, 135f, 205f, 6), 0.05f, 0.05f, 8, 0.18f, true, 90f), Mat.Steel, Iron * 1.4f, Vector3.zero, new Vector3(0f, 0f, 0f));
                Studs(fist, "GuardRivet", Vector3.zero, Vector3.up, wrap + fr * 2.2f, 2, 0.0045f, Brass, 2.6f);
            }
            return fist;
        }
    }
}
