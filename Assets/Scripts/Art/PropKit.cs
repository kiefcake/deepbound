using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deepbound.Art
{
    public static class PropKit
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        public static readonly Color Iron = new Color(0.36f, 0.35f, 0.36f), DarkIron = new Color(0.22f, 0.21f, 0.22f), Brass = new Color(0.86f, 0.66f, 0.34f),
            Oak = new Color(0.82f, 0.66f, 0.5f), DarkOak = new Color(0.5f, 0.38f, 0.28f), Wax = new Color(0.93f, 0.88f, 0.74f), Soot = new Color(0.08f, 0.07f, 0.07f);

        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        private static string K(string head, params float[] v)
        {
            var s = new System.Text.StringBuilder(head);
            foreach (var f in v) s.Append('_').Append(f.ToString("F4"));
            return s.ToString();
        }

        private class Builder
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Vector3> N = new List<Vector3>();
            public readonly List<Vector2> U = new List<Vector2>();
            public readonly List<int> T = new List<int>();

            private static Vector2 Uv(Vector3 p, Vector3 n)
            {
                var a = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
                var uv = a.x >= a.y && a.x >= a.z ? new Vector2(p.z, p.y) : a.y >= a.z ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y);
                return uv * MeshKit.UvPerMetre;
            }

            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
            {
                var n = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(n, outward) < 0f) { (b, c) = (c, b); n = -n; }
                float m = n.magnitude;
                // Not Normalize(): Unity returns zero below a length of 1e-5, which small triangles fall under.
                n = m > 1e-12f ? n / m : outward.normalized;
                int s = V.Count;
                V.Add(a); V.Add(b); V.Add(c);
                for (int i = 0; i < 3; i++) N.Add(n);
                U.Add(Uv(a, n)); U.Add(Uv(b, n)); U.Add(Uv(c, n));
                T.Add(s); T.Add(s + 1); T.Add(s + 2);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
            {
                Tri(a, b, c, outward);
                Tri(a, c, d, outward);
            }

            public void SmoothQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd)
            {
                var face = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(face, na + nb + nc + nd) < 0f) { (b, d) = (d, b); (nb, nd) = (nd, nb); }
                int s = V.Count;
                V.Add(a); V.Add(b); V.Add(c); V.Add(d);
                N.Add(na); N.Add(nb); N.Add(nc); N.Add(nd);
                U.Add(Uv(a, na)); U.Add(Uv(b, nb)); U.Add(Uv(c, nc)); U.Add(Uv(d, nd));
                T.Add(s); T.Add(s + 1); T.Add(s + 2);
                T.Add(s); T.Add(s + 2); T.Add(s + 3);
            }

            public Mesh Bake(string key)
            {
                var m = new Mesh { name = key };
                m.SetVertices(V);
                m.SetNormals(N);
                m.SetUVs(0, U);
                m.SetTriangles(T, 0);
                m.RecalculateTangents();
                m.RecalculateBounds();
                Cache[key] = m;
                return m;
            }
        }

        public static Mesh Bevel(Vector3 size, float chamfer = 0.012f)
        {
            float c = Mathf.Min(chamfer, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.3f);
            string key = K("bevel", size.x, size.y, size.z, c);
            if (Cache.TryGetValue(key, out var hit)) return hit;
            var b = new Builder();
            var h = size * 0.5f;
            Vector3 P(int ax, float va, int bx, float vb, int tx, float vt)
            {
                var p = Vector3.zero;
                p[ax] = va; p[bx] = vb; p[tx] = vt;
                return p;
            }
            for (int a = 0; a < 3; a++)
            {
                int u = (a + 1) % 3, w = (a + 2) % 3;
                foreach (float s in new[] { -1f, 1f })
                {
                    float fa = s * h[a], iu = h[u] - c, iw = h[w] - c;
                    b.Quad(P(a, fa, u, -iu, w, -iw), P(a, fa, u, iu, w, -iw), P(a, fa, u, iu, w, iw), P(a, fa, u, -iu, w, iw), P(a, s, u, 0f, w, 0f));
                }
            }
            for (int a = 0; a < 3; a++)
            {
                int bx = (a + 1) % 3, t = (a + 2) % 3;
                foreach (float sa in new[] { -1f, 1f })
                    foreach (float sb in new[] { -1f, 1f })
                    {
                        float it = h[t] - c;
                        var p1a = P(a, sa * h[a], bx, sb * (h[bx] - c), t, -it);
                        var p1b = P(a, sa * h[a], bx, sb * (h[bx] - c), t, it);
                        var p2b = P(a, sa * (h[a] - c), bx, sb * h[bx], t, it);
                        var p2a = P(a, sa * (h[a] - c), bx, sb * h[bx], t, -it);
                        b.Quad(p1a, p1b, p2b, p2a, P(a, sa, bx, sb, t, 0f));
                    }
            }
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sy in new[] { -1f, 1f })
                    foreach (float sz in new[] { -1f, 1f })
                        b.Tri(new Vector3(sx * h.x, sy * (h.y - c), sz * (h.z - c)), new Vector3(sx * (h.x - c), sy * h.y, sz * (h.z - c)),
                            new Vector3(sx * (h.x - c), sy * (h.y - c), sz * h.z), new Vector3(sx, sy, sz));
            return b.Bake(key);
        }

        public static Mesh Extrude(string name, Vector2[] poly, float length, bool smooth = false)
        {
            string key = "ext_" + name + "_" + length.ToString("F4") + smooth;
            if (Cache.TryGetValue(key, out var hit)) return hit;
            var b = new Builder();
            var centre = Vector2.zero;
            foreach (var p in poly) centre += p;
            centre /= poly.Length;
            float hx = length * 0.5f;
            Vector3 At(Vector2 p, float x) => new Vector3(x, p.y, p.x);
            int n = poly.Length;
            var edgeN = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                var d = poly[(i + 1) % n] - poly[i];
                var nn = new Vector2(d.y, -d.x).normalized;
                var mid = (poly[(i + 1) % n] + poly[i]) * 0.5f;
                if (Vector2.Dot(nn, mid - centre) < 0f) nn = -nn;
                edgeN[i] = new Vector3(0f, nn.y, nn.x);
            }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                var a = At(poly[i], -hx); var bb = At(poly[j], -hx); var c = At(poly[j], hx); var d = At(poly[i], hx);
                if (!smooth) { b.Quad(a, bb, c, d, edgeN[i]); continue; }
                var prev = edgeN[(i + n - 1) % n]; var next = edgeN[j];
                var ni = Vector3.Dot(prev, edgeN[i]) > 0.64f ? (prev + edgeN[i]).normalized : edgeN[i];
                var nj = Vector3.Dot(next, edgeN[i]) > 0.64f ? (next + edgeN[i]).normalized : edgeN[i];
                b.SmoothQuad(a, bb, c, d, ni, nj, nj, ni);
            }
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < n; i++)
                    b.Tri(At(centre, s * hx), At(poly[i], s * hx), At(poly[(i + 1) % n], s * hx), new Vector3(s, 0f, 0f));
            return b.Bake(key);
        }

        public static Mesh Arc(float inner, float outer, float fromDeg, float toDeg, float length, int segments)
        {
            string key = K("arc", inner, outer, fromDeg, toDeg, length, segments);
            if (Cache.TryGetValue(key, out var hit)) return hit;
            var b = new Builder();
            float hx = length * 0.5f;
            Vector3 R(float deg) => new Vector3(0f, Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));
            for (int i = 0; i < segments; i++)
            {
                float a0 = Mathf.Lerp(fromDeg, toDeg, i / (float)segments), a1 = Mathf.Lerp(fromDeg, toDeg, (i + 1f) / segments);
                Vector3 r0 = R(a0), r1 = R(a1), x0 = Vector3.right * -hx, x1 = Vector3.right * hx;
                b.SmoothQuad(r0 * outer + x0, r1 * outer + x0, r1 * outer + x1, r0 * outer + x1, r0, r1, r1, r0);
                if (inner > 0.0005f) b.SmoothQuad(r0 * inner + x0, r0 * inner + x1, r1 * inner + x1, r1 * inner + x0, -r0, -r0, -r1, -r1);
                foreach (float s in new[] { -1f, 1f })
                    b.Quad(r0 * inner + x0 * -s, r0 * outer + x0 * -s, r1 * outer + x0 * -s, r1 * inner + x0 * -s, new Vector3(s, 0f, 0f));
            }
            foreach (var deg in new[] { fromDeg, toDeg })
            {
                var r = R(deg);
                var tangent = new Vector3(0f, -r.z, r.y) * (deg == fromDeg ? -1f : 1f);
                b.Quad(r * inner + Vector3.left * hx, r * outer + Vector3.left * hx, r * outer + Vector3.right * hx, r * inner + Vector3.right * hx, tangent);
            }
            return b.Bake(key);
        }

        public static Mesh Rivet(float radius)
        {
            return MeshKit.Lathe("pkRivet" + radius.ToString("F4"), new[]
            {
                new Vector2(radius, 0f), new Vector2(radius * 0.8f, radius * 0.5f), new Vector2(radius * 0.38f, radius * 0.76f), new Vector2(0f, radius * 0.8f),
            }, 6, false);
        }

        public static Mesh Rock(int variant, float rough = 0.22f)
        {
            variant = Mathf.Abs(variant) % 12;
            string key = K("rock" + variant, rough);
            if (Cache.TryGetValue(key, out var hit)) return hit;
            var corners = new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
            var faces = new[] { (0, 4, 3), (0, 3, 5), (0, 5, 2), (0, 2, 4), (1, 3, 4), (1, 5, 3), (1, 2, 5), (1, 4, 2) };
            var rng = new System.Random(variant * 7919 + 17);
            var jitter = new Dictionary<Vector3Int, float>();
            Vector3 J(Vector3 v)
            {
                v.Normalize();
                var k = Vector3Int.RoundToInt(v * 1000f);
                if (!jitter.TryGetValue(k, out float r)) jitter[k] = r = 1f + ((float)rng.NextDouble() - 0.5f) * 2f * rough;
                var flat = new Vector3(v.x, v.y * (v.y > 0.6f ? 0.7f : 1f), v.z);
                return flat * r;
            }
            var b = new Builder();
            foreach (var (i0, i1, i2) in faces)
            {
                Vector3 a = corners[i0], c = corners[i1], d = corners[i2];
                Vector3 ac = (a + c).normalized, cd = (c + d).normalized, da = (d + a).normalized;
                foreach (var (x, y, z) in new[] { (a, ac, da), (ac, c, cd), (da, cd, d), (ac, cd, da) })
                {
                    Vector3 px = J(x), py = J(y), pz = J(z);
                    b.Tri(px * 0.5f, py * 0.5f, pz * 0.5f, (px + py + pz));
                }
            }
            return b.Bake(key);
        }

        public static GameObject Put(Transform p, string name, Mesh mesh, string mat, Color tint, Vector3 at, Vector3 euler = default, Vector3? scale = null)
        {
            var go = MeshKit.Part(p, name, mesh, mat, at, euler, scale);
            if (tint != Color.white) ArtLibrary.Tint(go.GetComponent<Renderer>(), tint);
            return go;
        }

        public static Renderer Glow(Transform p, string name, Mesh mesh, Color glow, Vector3 at, Vector3 euler = default, Vector3? scale = null)
        {
            var r = MeshKit.Part(p, name, mesh, Mat.Glow, at, euler, scale).GetComponent<Renderer>();
            ArtLibrary.SetGlow(r, glow);
            r.shadowCastingMode = ShadowCastingMode.Off;
            return r;
        }

        public static GameObject Block(Transform p, string name, Vector3 size, string mat, Color tint, Vector3 at, Vector3 euler = default, float chamfer = 0.012f) =>
            Put(p, name, Bevel(size, chamfer), mat, tint, at, euler);

        public static void Unify(Transform root)
        {
            var first = new Dictionary<string, Renderer>();
            foreach (Transform c in root)
            {
                if (!c.TryGetComponent<MeshRenderer>(out var r) || r.sharedMaterial == null || r.sharedMaterial.name == Mat.Glow) continue;
                // Tints are cached material clones that keep the base name, so the name groups every tint of one base material.
                if (!first.TryGetValue(r.sharedMaterial.name, out var lead)) { first[r.sharedMaterial.name] = r; continue; }
                r.sharedMaterial = lead.sharedMaterial;
                r.shadowCastingMode = lead.shadowCastingMode;
            }
        }

        public static void Bake(Transform root, MeshKit.Batcher into)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                var c = root.GetChild(i);
                if (!c.TryGetComponent<MeshFilter>(out var f) || f.sharedMesh == null || !c.TryGetComponent<MeshRenderer>(out var r)) continue;
                var m = r.sharedMaterial;
                if (m == null || m.name == Mat.Glow || !m.HasProperty(BaseColorId)) continue;
                into.Add(f.sharedMesh, m.name + "#" + ColorUtility.ToHtmlStringRGB(m.GetColor(BaseColorId)), c.localToWorldMatrix);
                // Detached first: Destroy waits for the frame's end, and MergeParts runs on the root before then.
                c.SetParent(null, false);
                Object.Destroy(c.gameObject);
            }
        }

        public static Color Grain(Color tint, int seed, float spread = 0.12f)
        {
            float k = 1f + ((seed & 1) == 0 ? -spread : spread) * 0.5f;
            return new Color(tint.r * k, tint.g * k, tint.b * k * (1f - spread * 0.2f));
        }

        public static void Planks(Transform p, string name, Vector3 centre, Vector2 face, float thick, int count, bool vertical, Quaternion rot, Color tint, int seed, float gap = 0.006f)
        {
            float span = vertical ? face.x : face.y;
            float w = (span - gap * (count - 1)) / count;
            for (int i = 0; i < count; i++)
            {
                float o = -span / 2f + w / 2f + i * (w + gap);
                var size = vertical ? new Vector3(w, face.y, thick) : new Vector3(face.x, w, thick);
                var off = vertical ? new Vector3(o, 0f, ((seed + i) % 3 - 1) * 0.002f) : new Vector3(0f, o, ((seed + i) % 3 - 1) * 0.002f);
                Put(p, name, Bevel(size, Mathf.Min(0.008f, thick * 0.3f)), Mat.Wood, Grain(tint, seed + i), centre + rot * off, rot.eulerAngles);
            }
        }

        public static void RivetAt(Transform p, string name, Vector3 at, Vector3 normal, float radius, Color tint, string mat = Mat.Steel) =>
            Put(p, name, Rivet(radius), mat, tint, at, Quaternion.FromToRotation(Vector3.up, normal).eulerAngles);

        public static void RivetRow(Transform p, string name, Vector3 from, Vector3 to, Vector3 normal, int count, float radius, Color tint)
        {
            for (int i = 0; i < count; i++) RivetAt(p, name, count == 1 ? (from + to) * 0.5f : Vector3.Lerp(from, to, i / (count - 1f)), normal, radius, tint);
        }

        public static void Strap(Transform p, string name, Vector3 from, Vector3 to, Vector3 normal, float width, float thick, Color tint, int rivets, string mat = Mat.Steel)
        {
            var d = to - from;
            var rot = Quaternion.LookRotation(normal, d.normalized);
            Put(p, name, Bevel(new Vector3(width, d.magnitude, thick), Mathf.Min(0.006f, thick * 0.4f)), mat, tint, (from + to) * 0.5f, rot.eulerAngles);
            if (rivets <= 0) return;
            var inset = d.normalized * Mathf.Min(width * 0.7f, d.magnitude * 0.2f);
            RivetRow(p, name + "Rivet", from + inset + normal * thick * 0.5f, to - inset + normal * thick * 0.5f, normal, rivets, Mathf.Clamp(width * 0.16f, 0.006f, 0.02f), tint * 1.12f);
        }

        public static void StrapHinge(Transform p, string name, Vector3 knuckle, Vector3 along, Vector3 normal, float length, float width, Color tint)
        {
            var dir = along.normalized;
            Strap(p, name, knuckle, knuckle + dir * length, normal, width, 0.012f, tint, Mathf.Clamp(Mathf.RoundToInt(length / 0.22f), 2, 5));
            var tip = knuckle + dir * (length + width * 0.55f);
            Put(p, name + "Tip", Bevel(new Vector3(width * 1.05f, width * 1.05f, 0.011f), 0.004f), Mat.Steel, tint, tip, Quaternion.LookRotation(normal, dir).eulerAngles + new Vector3(0f, 0f, 45f));
            RivetAt(p, name + "TipRivet", tip + normal * 0.006f, normal, width * 0.18f, tint * 1.12f);
            var cross = Vector3.Cross(normal, dir).normalized;
            Put(p, name + "Knuckle", MeshKit.Cylinder(width * 0.32f, width * 0.32f, width * 1.6f, 8), Mat.Steel, tint * 0.9f, knuckle - cross * width * 0.8f, Quaternion.FromToRotation(Vector3.up, cross).eulerAngles);
        }

        public static void LockPlate(Transform p, string name, Vector3 at, Vector3 normal, Vector3 up, float size, Color tint, string plate = Mat.Gold, string rivets = Mat.Steel)
        {
            var rot = Quaternion.LookRotation(normal, up);
            Put(p, name, Bevel(new Vector3(size, size * 1.2f, 0.014f), 0.006f), plate, tint, at, rot.eulerAngles);
            Put(p, name + "Boss", Bevel(new Vector3(size * 0.62f, size * 0.74f, 0.01f), 0.004f), plate, tint * 1.1f, at + normal * 0.011f, rot.eulerAngles);
            Put(p, name + "Hole", MeshKit.Cylinder(size * 0.09f, size * 0.09f, 0.006f, 8), Mat.Dark, Soot, at + normal * 0.014f + rot * new Vector3(0f, size * 0.08f, 0f), (rot * Quaternion.Euler(90f, 0f, 0f)).eulerAngles);
            Put(p, name + "Slot", Bevel(new Vector3(size * 0.07f, size * 0.22f, 0.006f), 0.001f), Mat.Dark, Soot, at + normal * 0.014f + rot * new Vector3(0f, -size * 0.06f, 0f), rot.eulerAngles);
            foreach (float x in new[] { -1f, 1f })
                foreach (float y in new[] { -1f, 1f })
                    RivetAt(p, name + "Rivet", at + normal * 0.007f + rot * new Vector3(x * size * 0.39f, y * size * 0.49f, 0f), normal, size * 0.06f, tint * 1.15f, rivets);
        }

        public static void RingPull(Transform p, string name, Vector3 at, Vector3 normal, float radius, Color tint)
        {
            Put(p, name + "Rose", MeshKit.Lathe("pkRose", new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.86f, 0.22f), new Vector2(0.42f, 0.42f), new Vector2(0.26f, 0.7f), new Vector2(0f, 0.74f) }, 12, false),
                Mat.Steel, tint, at, Quaternion.FromToRotation(Vector3.up, normal).eulerAngles, Vector3.one * radius * 0.55f);
            var down = Vector3.ProjectOnPlane(Vector3.down, normal).normalized;
            var side = Vector3.Cross(normal, down);
            Put(p, name, ItemKit.Torus(radius, radius * 0.13f, 20, 6), Mat.Steel, tint, at + normal * radius * 0.28f + down * radius * 0.92f,
                Quaternion.LookRotation(down, normal).eulerAngles);
            Put(p, name + "Staple", ItemKit.Torus(radius * 0.2f, radius * 0.07f, 10, 5), Mat.Steel, tint * 0.9f, at + normal * radius * 0.3f, Quaternion.LookRotation(down, side).eulerAngles);
        }

        public static void Drips(Transform p, string name, Vector3 rimCentre, float radius, int count, float length, Color wax, int seed)
        {
            for (int i = 0; i < count; i++)
            {
                float a = (i * 137.5f + seed * 41f) * Mathf.Deg2Rad;
                float len = length * (0.45f + ((seed + i * 7) % 5) * 0.14f);
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Put(p, name, ItemKit.Orb(1f, 6, 4), Mat.Cloth, wax, rimCentre + dir * radius * 0.96f + Vector3.down * len * 0.45f, Quaternion.LookRotation(dir).eulerAngles,
                    new Vector3(radius * 0.32f, len * 0.55f, radius * 0.22f));
                Put(p, name, ItemKit.Orb(1f, 6, 4), Mat.Cloth, wax, rimCentre + dir * radius * 0.97f + Vector3.down * len * 0.95f, Vector3.zero, Vector3.one * radius * 0.2f);
            }
        }

        public static Vector3 Candle(Transform p, string name, Vector3 at, float height, float radius, Color wax, int seed)
        {
            Put(p, name, MeshKit.Lathe("pkCandle", new[]
            {
                new Vector2(0f, 0f), new Vector2(1.04f, 0f), new Vector2(1f, 0.08f), new Vector2(0.98f, 0.9f), new Vector2(0.86f, 0.97f), new Vector2(0.5f, 0.94f), new Vector2(0f, 0.92f),
            }, 10, false), Mat.Cloth, wax, at, new Vector3(0f, seed * 37f, 0f), new Vector3(radius, height, radius));
            Drips(p, name + "Drip", at + Vector3.up * height * 0.95f, radius, 2 + seed % 3, Mathf.Min(height * 0.5f, radius * 3.5f), wax * 0.97f, seed);
            Put(p, name + "Wick", MeshKit.Cylinder(radius * 0.08f, radius * 0.05f, radius * 0.5f, 5), Mat.Dark, Soot, at + Vector3.up * height * 0.92f);
            return at + Vector3.up * (height * 0.92f + radius * 0.5f);
        }

        public static void Moulding(Transform p, string name, Vector3 centre, Quaternion rot, float length, float depth, float height, string mat, Color tint)
        {
            var poly = new[]
            {
                new Vector2(0f, 0f), new Vector2(depth, 0f), new Vector2(depth, height * 0.22f), new Vector2(depth * 0.78f, height * 0.36f),
                new Vector2(depth * 0.7f, height * 0.58f), new Vector2(depth * 0.5f, height * 0.7f), new Vector2(depth * 0.5f, height), new Vector2(0f, height),
            };
            Put(p, name, Extrude("mould" + depth.ToString("F3") + "_" + height.ToString("F3"), poly, length, true), mat, tint, centre, rot.eulerAngles);
        }

        public static void PlankWalls(Transform p, Vector3 centre, Vector3 size, int rows, Color wood, int seed, float thick = 0.03f)
        {
            Put(p, "Core", MeshKit.Box(size - new Vector3(thick, 0.02f, thick) * 1.6f), Mat.Dark, Soot, centre + Vector3.down * 0.01f);
            var h = size * 0.5f;
            for (int f = 0; f < 4; f++)
            {
                var rot = Quaternion.Euler(0f, f * 90f, 0f);
                float half = f % 2 == 0 ? h.z : h.x, across = f % 2 == 0 ? size.x : size.z;
                Planks(p, "Plank", centre + rot * new Vector3(0f, 0f, half - thick / 2f), new Vector2(across - (f % 2 == 0 ? 0f : thick * 2f), size.y), thick, rows, false, rot, wood, seed + f * 5);
            }
        }

        public static void CornerGuards(Transform p, Vector3 centre, Vector3 size, float width, Color iron, int rivets, bool top = true)
        {
            var h = size * 0.5f;
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                {
                    var corner = centre + new Vector3(sx * h.x, 0f, sz * h.z);
                    var nx = new Vector3(sx, 0f, 0f); var nz = new Vector3(0f, 0f, sz);
                    Strap(p, "Guard", corner - nx * width / 2f + nz * 0.006f + Vector3.down * h.y, corner - nx * width / 2f + nz * 0.006f + Vector3.up * h.y, nz, width, 0.01f, iron, rivets);
                    Strap(p, "Guard", corner - nz * width / 2f + nx * 0.006f + Vector3.down * h.y, corner - nz * width / 2f + nx * 0.006f + Vector3.up * h.y, nx, width, 0.01f, iron, rivets);
                }
        }

        public static void BunFeet(Transform p, Vector3 centre, Vector2 half, float radius, Color tint)
        {
            var mesh = MeshKit.Lathe("pkBun", new[] { new Vector2(0f, 0f), new Vector2(0.7f, 0f), new Vector2(1f, 0.35f), new Vector2(0.92f, 0.7f), new Vector2(0.62f, 0.9f), new Vector2(0.66f, 1f), new Vector2(0f, 1f) }, 10, false);
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f })
                    Put(p, "Foot", mesh, Mat.Steel, tint, centre + new Vector3(x * half.x, 0f, z * half.y), Vector3.zero, new Vector3(radius, radius * 0.9f, radius));
        }

        public static Vector2[] Segment(float radius, float halfDeg, int steps, float lift)
        {
            var poly = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Lerp(halfDeg, -halfDeg, i / (float)steps) * Mathf.Deg2Rad;
                poly[i] = new Vector2(Mathf.Sin(a) * radius, Mathf.Cos(a) * radius + lift);
            }
            return poly;
        }

        public static float ArchLid(Transform lid, float width, float depth, float rimH, float rise, Color wood, Color iron, float[] bands, int staves, int seed, string bandMat = Mat.Steel)
        {
            const float board = 0.034f;
            float c = depth / 2f, radius = (c * c + rise * rise) / (2f * rise), half = Mathf.Asin(Mathf.Min(1f, c / radius)) * Mathf.Rad2Deg;
            var hub = new Vector3(0f, rimH + rise - radius, c);
            Put(lid, "LidCore", MeshKit.Box(new Vector3(width - board * 2f, rimH, depth - board * 2f)), Mat.Dark, Soot, new Vector3(0f, rimH / 2f, c));
            Block(lid, "Rim", new Vector3(width, rimH, board), Mat.Wood, Grain(wood, seed), new Vector3(0f, rimH / 2f, depth - board / 2f), default, 0.008f);
            Block(lid, "Rim", new Vector3(width, rimH, board), Mat.Wood, Grain(wood, seed + 1), new Vector3(0f, rimH / 2f, board / 2f), default, 0.008f);
            foreach (float s in new[] { -1f, 1f })
                Block(lid, "Rim", new Vector3(board, rimH, depth - board * 2f), Mat.Wood, Grain(wood, seed + 2), new Vector3(s * (width / 2f - board / 2f), rimH / 2f, c), default, 0.008f);
            float gap = 0.7f, step = (half * 2f) / staves;
            for (int i = 0; i < staves; i++)
            {
                float a0 = -half + i * step + gap / 2f, a1 = -half + (i + 1) * step - gap / 2f;
                Put(lid, "Stave", Arc(radius - board, radius, a0, a1, width - board * 2f, 4), Mat.Wood, Grain(wood, seed + 7 + i), hub);
            }
            Put(lid, "StaveBed", Arc(radius - board * 1.4f, radius - board * 0.6f, -half, half, width - board * 2.2f, 10), Mat.Dark, Soot, hub);
            foreach (float s in new[] { -1f, 1f })
            {
                Put(lid, "Cap", Extrude("cap" + radius.ToString("F3") + half.ToString("F2"), Segment(radius, half, 10, 0f), board), Mat.Wood, Grain(wood * 0.92f, seed + 3), new Vector3(s * (width / 2f - board / 2f), hub.y, hub.z));
                Put(lid, "CapBand", Arc(radius - 0.004f, radius + 0.012f, -half, half, 0.05f, 14), bandMat, iron, new Vector3(s * (width / 2f - 0.025f), hub.y, hub.z));
            }
            foreach (float x in bands)
            {
                Put(lid, "Band", Arc(radius - 0.003f, radius + 0.013f, -half - 1f, half + 1f, 0.07f, 16), bandMat, iron, new Vector3(x, hub.y, hub.z));
                for (int k = 0; k < 5; k++)
                {
                    float a = Mathf.Lerp(-half * 0.82f, half * 0.82f, k / 4f) * Mathf.Deg2Rad;
                    var n = new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a));
                    RivetAt(lid, "BandRivet", hub + new Vector3(x, 0f, 0f) + n * (radius + 0.013f), n, 0.011f, iron * 1.15f);
                }
                Strap(lid, "RimBand", new Vector3(x, 0f, depth + 0.006f), new Vector3(x, rimH + 0.012f, depth + 0.006f), Vector3.forward, 0.07f, 0.012f, iron, 1, bandMat);
                Strap(lid, "RimBand", new Vector3(x, 0f, -0.006f), new Vector3(x, rimH + 0.012f, -0.006f), Vector3.back, 0.07f, 0.012f, iron, 1, bandMat);
            }
            return rimH + rise;
        }

        public static GameObject Bar(Transform p, string name, Vector3 a, Vector3 b, float thick, string mat, Color tint, float twist = 0f)
        {
            var d = b - a;
            var rot = Quaternion.FromToRotation(Vector3.up, d.normalized) * Quaternion.Euler(0f, twist, 0f);
            return Put(p, name, Bevel(new Vector3(thick, d.magnitude + thick * 0.4f, thick), thick * 0.22f), mat, tint, (a + b) * 0.5f, rot.eulerAngles);
        }

        public const float EmberGlow = 0.62f;

        // Emission is HDR, so Unity does not convert it from sRGB: a colour picked by eye goes in as linear or it washes out pale.
        // Lit reads emission as linear light: a colour picked by eye shows pale unless it is converted first.
        public static Color Emissive(Color picked, float strength) => picked.linear * strength;

        public static Color FirePick(Color fire, float minSaturation = 0.82f)
        {
            Color.RGBToHSV(fire, out float h, out float s, out _);
            return Color.HSVToRGB(h, Mathf.Max(s, minSaturation), 1f);
        }
        public static readonly Color CoalTint = new Color(0.12f, 0.1f, 0.09f);

        public static void Coals(Transform p, Vector3 centre, float radius, int count, int seed, Color? ember = null, int glowEvery = 3)
        {
            var rng = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt((float)rng.NextDouble()) * radius;
                float size = radius * (0.2f + (float)rng.NextDouble() * 0.16f);
                var at = centre + new Vector3(Mathf.Cos(a) * r, size * 0.25f * (1.4f - r / radius), Mathf.Sin(a) * r);
                var euler = new Vector3((float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 360f, 0f);
                var scale = new Vector3(size, size * 0.62f, size * 0.82f) * 2f;
                if (ember.HasValue && i % glowEvery == 1)
                    Glow(p, "Ember", Rock(i + seed), ember.Value * EmberGlow, at, euler, scale * 0.9f);
                else
                    Put(p, "Coal", Rock(i + seed, 0.3f), Mat.Rubble, CoalTint, at, euler, scale);
            }
        }

        public static void Brazier(Transform p, float bowlY, float radius, float depth, int legs, Color iron, string mat, int seed)
        {
            string key = "pkBrazierH" + radius.ToString("F2") + depth.ToString("F2");
            Put(p, "Bowl", MeshKit.Lathe(key, new[]
            {
                new Vector2(0f, -0.04f), new Vector2(radius * 0.3f, -0.05f), new Vector2(radius * 0.6f, depth * 0.2f), new Vector2(radius * 0.86f, depth * 0.58f), new Vector2(radius, depth * 0.92f),
                new Vector2(radius * 1.06f, depth), new Vector2(radius * 1.02f, depth * 1.04f), new Vector2(radius * 0.92f, depth * 0.95f), new Vector2(radius * 0.78f, depth * 0.6f),
                new Vector2(radius * 0.5f, depth * 0.3f), new Vector2(0f, depth * 0.25f),
            }, 16), mat, iron, Vector3.up * bowlY);
            float rod = Mathf.Max(0.016f, radius * 0.032f);
            Put(p, "Lip", ItemKit.Torus(radius * 1.045f, rod, 24, 5), mat, iron * 1.2f, Vector3.up * (bowlY + depth * 1.02f));
            Put(p, "Girdle", ItemKit.Torus(radius * 0.88f, rod * 0.8f, 24, 4), mat, iron, Vector3.up * (bowlY + depth * 0.62f));
            var stud = Stud(rod * 0.7f, rod * 0.8f);
            for (int i = 0; i < 10; i++)
            {
                float a = (i + 0.5f) * 36f * Mathf.Deg2Rad;
                var n = new Vector3(Mathf.Sin(a), 0.25f, Mathf.Cos(a)).normalized;
                Put(p, "BowlRivet", stud, mat, iron * 1.2f, new Vector3(Mathf.Sin(a) * radius * 0.86f, bowlY + depth * 0.68f, Mathf.Cos(a) * radius * 0.86f) + n * rod * 0.6f, Quaternion.FromToRotation(Vector3.up, n).eulerAngles);
            }
            Put(p, "Knop", MeshKit.Lathe("pkKnop", new[] { new Vector2(0f, 0f), new Vector2(0.5f, 0.1f), new Vector2(0.7f, 0.5f), new Vector2(0.4f, 0.9f), new Vector2(0f, 1f) }, 10, false), mat, iron, Vector3.up * (bowlY - radius * 0.22f), Vector3.zero, Vector3.one * radius * 0.24f);
            float thick = Mathf.Max(0.04f, radius * 0.08f);
            var knob = MeshKit.Lathe("pkFinial", new[] { new Vector2(0f, 0f), new Vector2(0.55f, 0.05f), new Vector2(0.35f, 0.3f), new Vector2(0.9f, 0.55f), new Vector2(0.6f, 0.85f), new Vector2(0f, 1.05f) }, 8, false);
            float stayY = bowlY * 0.34f, stayR = radius;
            for (int i = 0; i < legs; i++)
            {
                var q = Quaternion.Euler(0f, i * 360f / legs + seed * 7f, 0f);
                var radial = q * Vector3.forward;
                var top = q * new Vector3(0f, bowlY + depth * 0.5f, radius * 0.84f);
                var knee = q * new Vector3(0f, bowlY * 0.5f, radius * 0.97f);
                var foot = q * new Vector3(0f, thick * 0.6f, radius * 1.08f);
                Twist(p, "Leg", top, knee, thick, mat, iron, 1.5f);
                Bar(p, "Leg", knee, foot, thick * 0.92f, mat, iron);
                Put(p, "Collar", Bevel(new Vector3(thick * 1.5f, thick * 0.8f, thick * 1.5f), thick * 0.2f), mat, iron * 1.2f, knee, Quaternion.LookRotation(radial).eulerAngles);
                var tangent = Vector3.Cross(Vector3.up, radial);
                Put(p, "Foot", Scroll(thick * 0.8f, thick * 1.6f, 1.25f, thick * 1.1f, thick * 0.8f, false), mat, iron, foot + tangent * thick * 0.4f + Vector3.down * thick * 0.05f, Quaternion.LookRotation(-tangent, Vector3.up).eulerAngles);
                var crest = q * new Vector3(0f, bowlY + depth + thick * 1.6f, radius * 1.1f);
                Bar(p, "Upright", top, crest, thick * 0.8f, mat, iron);
                Put(p, "Finial", knob, mat, iron * 1.2f, crest, Vector3.zero, Vector3.one * thick * 1.3f);
                var under = q * new Vector3(0f, bowlY + depth * 0.05f, radius * 0.4f);
                Put(p, "Bracket", Scroll(0f, radius * 0.18f, 0.9f, thick * 0.7f, thick * 0.55f, true), mat, iron, under + tangent * thick * 0.28f, Quaternion.LookRotation(-tangent, Vector3.up).eulerAngles + new Vector3(0f, 0f, -18f));
            }
            Put(p, "Stay", ItemKit.Torus(stayR, thick * 0.28f, 24, 4), mat, iron, Vector3.up * stayY);
        }

        public static void Arcade(Transform p, string name, Vector3 centre, Quaternion rot, int count, float width, float height, string mat, Color stone, Color? recessTint = null, Color? trimTint = null)
        {
            float bay = width / count, r = bay * 0.36f;
            var recess = recessTint ?? stone * 0.42f;
            var rim = trimTint ?? stone * 1.08f;
            var column = trimTint ?? stone * 1.06f;
            for (int i = 0; i < count; i++)
            {
                var at = centre + rot * new Vector3(-width / 2f + bay * (i + 0.5f), 0f, 0f);
                float spring = height / 2f - r - 0.03f;
                Put(p, name, Bevel(new Vector3(r * 2f, height - r - 0.06f, 0.02f), 0.003f), mat, recess, at + rot * new Vector3(0f, -r / 2f, 0f), rot.eulerAngles);
                Put(p, name, Extrude("arcadeHead" + r.ToString("F3"), Segment(r, 90f, 8, 0f), 0.02f), mat, recess, at + rot * new Vector3(0f, spring, 0f), (rot * Quaternion.Euler(0f, 90f, 0f)).eulerAngles);
                Put(p, name, Arc(r, r + 0.025f, -90f, 90f, 0.035f, 8), mat, rim, at + rot * new Vector3(0f, spring, 0.008f), (rot * Quaternion.Euler(0f, 90f, 0f)).eulerAngles);
                foreach (float sx in new[] { -1f, 1f })
                    Put(p, name, Bevel(new Vector3(0.035f, spring + height / 2f - 0.04f, 0.035f), 0.008f), mat, column, at + rot * new Vector3(sx * (r + 0.0125f), (spring - height / 2f + 0.04f) / 2f, 0.012f), rot.eulerAngles);
            }
        }

        public static Mesh Puddle(float radius, int seed, float dome = 0.006f, int segments = 28)
        {
            string key = K("puddle", radius, seed, dome, segments);
            if (Cache.TryGetValue(key, out var hit)) return hit;
            var b = new Builder();
            float p1 = seed * 1.7f, p2 = seed * 2.9f + 1f;
            Vector3 Rim(int i)
            {
                float a = i * Mathf.PI * 2f / segments;
                float r = radius * (0.82f + 0.12f * Mathf.Sin(a * 2f + p1) + 0.07f * Mathf.Sin(a * 3f + p2) + 0.04f * Mathf.Sin(a * 5f + p1 * 2f));
                return new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            }
            var top = Vector3.up * dome;
            for (int i = 0; i < segments; i++)
            {
                Vector3 a = Rim(i), c = Rim((i + 1) % segments), ma = Vector3.Lerp(a, top, 0.4f) + Vector3.up * dome * 0.5f, mc = Vector3.Lerp(c, top, 0.4f) + Vector3.up * dome * 0.5f;
                b.SmoothQuad(a, c, mc, ma, (Vector3.up + a.normalized * 0.5f).normalized, (Vector3.up + c.normalized * 0.5f).normalized, Vector3.up, Vector3.up);
                b.Tri(ma, mc, top, Vector3.up);
            }
            return b.Bake(key);
        }

        private static Mesh decal;

        public static Mesh Decal
        {
            get
            {
                if (decal != null) return decal;
                var b = new Builder();
                b.Quad(new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(-0.5f, 0f, 0.5f), Vector3.up);
                return decal = b.Bake("pkDecal");
            }
        }

        public static void Crack(Transform p, string name, Vector3 from, float length, float yaw, int seed, float width = 0.028f)
        {
            var at = from;
            float heading = yaw;
            for (int k = 0; k < 3; k++)
            {
                float seg = length / 3f;
                heading += ((seed * 31 + k * 17) % 7 - 3) * 12f;
                var dir = Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
                var r = Put(p, name, Decal, Mat.Dark, Soot, at + dir * seg / 2f + Vector3.up * 0.004f, new Vector3(0f, heading, 0f), new Vector3(width * (1f - k * 0.25f), 1f, seg + width)).GetComponent<Renderer>();
                r.shadowCastingMode = ShadowCastingMode.Off;
                at += dir * seg;
            }
        }

        public static Mesh LongBone(float length, float radius) => MeshKit.Lathe("pkBone" + length.ToString("F3") + radius.ToString("F3"), new[]
        {
            new Vector2(0f, -radius * 0.4f), new Vector2(radius * 1.5f, -radius * 0.1f), new Vector2(radius * 1.7f, radius * 0.8f), new Vector2(radius * 1.1f, radius * 2.2f), new Vector2(radius, length * 0.3f),
            new Vector2(radius * 0.9f, length * 0.5f), new Vector2(radius, length * 0.7f), new Vector2(radius * 1.2f, length - radius * 2.2f), new Vector2(radius * 1.8f, length - radius * 0.8f),
            new Vector2(radius * 1.4f, length + radius * 0.1f), new Vector2(0f, length + radius * 0.4f),
        }, 8, false);

        public static void Skull(Transform p, string name, Vector3 at, Vector3 euler, float size, Color bone)
        {
            var rot = Quaternion.Euler(euler);
            Put(p, name, ItemKit.Orb(size, 12, 8), Mat.Bone, bone, at, euler, new Vector3(0.88f, 0.92f, 1.08f));
            Put(p, name, Bevel(new Vector3(size * 1.15f, size * 0.62f, size * 0.7f), size * 0.18f), Mat.Bone, bone * 0.96f, at + rot * new Vector3(0f, -size * 0.55f, size * 0.5f), euler);
            Put(p, name, Bevel(new Vector3(size * 0.95f, size * 0.28f, size * 0.6f), size * 0.1f), Mat.Bone, bone * 0.9f, at + rot * new Vector3(0f, -size * 0.98f, size * 0.42f), euler);
            foreach (float s in new[] { -1f, 1f })
                Put(p, name + "Eye", ItemKit.Orb(size * 0.24f, 8, 6), Mat.Dark, Soot, at + rot * new Vector3(s * size * 0.36f, -size * 0.2f, size * 0.86f), euler, new Vector3(1f, 0.85f, 0.6f));
            Put(p, name + "Eye", ItemKit.Orb(size * 0.12f, 8, 6), Mat.Dark, Soot, at + rot * new Vector3(0f, -size * 0.55f, size * 0.86f), euler, new Vector3(0.8f, 1.2f, 0.6f));
        }

        public static void Links(Transform p, string name, Vector3 from, Vector3 to, float link, Color tint)
        {
            var d = to - from;
            int n = Mathf.Max(2, Mathf.RoundToInt(d.magnitude / (link * 1.55f)));
            var rot = Quaternion.LookRotation(d.normalized);
            var mesh = ItemKit.Torus(link * 0.5f, link * 0.13f, 8, 3);
            for (int i = 0; i < n; i++)
                Put(p, name, mesh, Mat.Steel, tint, Vector3.Lerp(from, to, (i + 0.5f) / n), (rot * Quaternion.Euler(0f, 0f, i % 2 == 0 ? 0f : 90f)).eulerAngles, new Vector3(1f, 1f, 1.55f));
        }

        public static Mesh Stud(float half, float height, float top = 0.35f)
        {
            string key = K("stud", half, height, top);
            if (Cache.TryGetValue(key, out var hit)) return hit;
            var b = new Builder();
            float t = half * top;
            var bottom = new[] { new Vector3(-half, 0f, -half), new Vector3(half, 0f, -half), new Vector3(half, 0f, half), new Vector3(-half, 0f, half) };
            var crown = new[] { new Vector3(-t, height, -t), new Vector3(t, height, -t), new Vector3(t, height, t), new Vector3(-t, height, t) };
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                var mid = (bottom[i] + bottom[j]) * 0.5f;
                b.Quad(bottom[i], bottom[j], crown[j], crown[i], new Vector3(mid.x, half * 0.6f, mid.z));
            }
            b.Quad(crown[0], crown[1], crown[2], crown[3], Vector3.up);
            return b.Bake(key);
        }

        public static Mesh Scroll(float lead, float radius, float turns, float width, float thick, bool mirror)
        {
            string key = K("scroll" + mirror, lead, radius, turns, width, thick);
            if (Cache.TryGetValue(key, out var hit)) return hit;
            const int perTurn = 12;
            int steps = Mathf.Max(3, Mathf.RoundToInt(turns * perTurn));
            float dA = Mathf.PI * 2f / perTurn, decay = Mathf.Pow(0.32f, 1f / steps);
            var spine = new List<Vector2> { Vector2.zero };
            var heading = new List<float> { 0f };
            if (lead > 0.0001f) { spine.Add(new Vector2(lead, 0f)); heading.Add(0f); }
            var at = spine[spine.Count - 1];
            float h = 0f, r = radius;
            for (int i = 0; i < steps; i++)
            {
                h += dA;
                at += new Vector2(Mathf.Cos(h - dA * 0.5f), Mathf.Sin(h - dA * 0.5f)) * r * dA;
                r *= decay;
                spine.Add(at);
                heading.Add(h);
            }
            float sy = mirror ? -1f : 1f;
            var b = new Builder();
            int n = spine.Count;
            var left = new Vector3[n];
            var right = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float w = width * 0.5f * Mathf.Lerp(1f, 0.55f, i / (n - 1f));
                var nrm = new Vector2(-Mathf.Sin(heading[i]), Mathf.Cos(heading[i]));
                var l = spine[i] + nrm * w;
                var rr = spine[i] - nrm * w;
                left[i] = new Vector3(l.x, l.y * sy, 0f);
                right[i] = new Vector3(rr.x, rr.y * sy, 0f);
            }
            var up = Vector3.forward * thick;
            for (int i = 0; i < n - 1; i++)
            {
                b.Quad(left[i] + up, left[i + 1] + up, right[i + 1] + up, right[i] + up, Vector3.forward);
                var outL = (left[i] + left[i + 1] - right[i] - right[i + 1]);
                b.Quad(left[i], left[i + 1], left[i + 1] + up, left[i] + up, outL);
                b.Quad(right[i], right[i + 1], right[i + 1] + up, right[i] + up, -outL);
            }
            var startOut = left[0] + right[0] - left[1] - right[1];
            b.Quad(left[0], right[0], right[0] + up, left[0] + up, startOut);
            var endOut = left[n - 1] + right[n - 1] - left[n - 2] - right[n - 2];
            b.Quad(left[n - 1], right[n - 1], right[n - 1] + up, left[n - 1] + up, endOut);
            return b.Bake(key);
        }

        public static Mesh TwistBar(float length, float thick, float turns, int rings = 10)
        {
            string key = K("twist", length, thick, turns, rings);
            if (Cache.TryGetValue(key, out var hit)) return hit;
            var b = new Builder();
            float a = thick * 0.5f * 1.41421f;
            Vector3 Corner(int ring, int c)
            {
                float y = length * ring / rings;
                float ang = (45f + c * 90f + turns * 360f * ring / rings) * Mathf.Deg2Rad;
                return new Vector3(Mathf.Cos(ang) * a, y, Mathf.Sin(ang) * a);
            }
            for (int k = 0; k < rings; k++)
                for (int c = 0; c < 4; c++)
                {
                    int d = (c + 1) % 4;
                    Vector3 p0 = Corner(k, c), p1 = Corner(k, d), p2 = Corner(k + 1, d), p3 = Corner(k + 1, c);
                    var mid = (p0 + p1 + p2 + p3) * 0.25f;
                    b.Quad(p0, p1, p2, p3, new Vector3(mid.x, 0f, mid.z));
                }
            b.Quad(Corner(0, 0), Corner(0, 1), Corner(0, 2), Corner(0, 3), Vector3.down);
            b.Quad(Corner(rings, 0), Corner(rings, 1), Corner(rings, 2), Corner(rings, 3), Vector3.up);
            return b.Bake(key);
        }

        public static GameObject Twist(Transform p, string name, Vector3 a, Vector3 b, float thick, string mat, Color tint, float turns)
        {
            var d = b - a;
            return Put(p, name, TwistBar(d.magnitude, thick, turns), mat, tint, a, Quaternion.FromToRotation(Vector3.up, d.normalized).eulerAngles);
        }

        public static Mesh Tongue(float height, float width, float bend, float flat = 0.62f, int rings = 7, int sides = 7, float sway = 0f)
        {
            string key = K("tongue", height, width, bend, flat, rings, sides, sway);
            if (Cache.TryGetValue(key, out var hit)) return hit;
            var b = new Builder();
            Vector3 Spine(float t) => new Vector3(bend * height * t * t, height * t, sway * height * Mathf.Sin(Mathf.PI * t) * t);
            float Radius(float t) => width * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.6f)), 1.2f);
            Vector3 Ring(int k, int s, out Vector3 normal)
            {
                float t = k / (float)rings;
                float ang = s * Mathf.PI * 2f / sides;
                var dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang) * flat);
                normal = new Vector3(Mathf.Cos(ang), 0.35f - t * 0.5f, Mathf.Sin(ang) / flat).normalized;
                return Spine(t) + dir * Radius(t);
            }
            for (int k = 1; k < rings - 1; k++)
                for (int s = 0; s < sides; s++)
                {
                    int s1 = (s + 1) % sides;
                    var a0 = Ring(k, s, out var n0); var a1 = Ring(k, s1, out var n1);
                    var c1 = Ring(k + 1, s1, out var n2); var c0 = Ring(k + 1, s, out var n3);
                    b.SmoothQuad(a0, a1, c1, c0, n0, n1, n2, n3);
                }
            var foot = Spine(0f) + Vector3.down * width * 0.15f;
            var tip = Spine(1f);
            for (int s = 0; s < sides; s++)
            {
                int s1 = (s + 1) % sides;
                var lo0 = Ring(1, s, out _); var lo1 = Ring(1, s1, out _);
                b.Tri(foot, lo0, lo1, (lo0 + lo1) * 0.5f - Spine(1f / rings) + Vector3.down * width * 0.3f);
                var hi0 = Ring(rings - 1, s, out _); var hi1 = Ring(rings - 1, s1, out _);
                b.Tri(tip, hi0, hi1, (hi0 + hi1) * 0.5f - Spine((rings - 1f) / rings) + Vector3.up * width * 0.3f);
            }
            return b.Bake(key);
        }

        public static Mesh Surface(string key, System.Func<float, float, Vector3> at, int nu, int nv, bool twoSided)
        {
            key = "surf_" + key + "_" + nu + "_" + nv + "_" + twoSided;
            if (Cache.TryGetValue(key, out var hit)) return hit;
            var b = new Builder();
            const float e = 0.002f;
            Vector3 Normal(float u, float v)
            {
                var du = at(Mathf.Min(1f, u + e), v) - at(Mathf.Max(0f, u - e), v);
                var dv = at(u, Mathf.Min(1f, v + e)) - at(u, Mathf.Max(0f, v - e));
                var n = Vector3.Cross(du, dv);
                float m = n.magnitude;
                // Not .normalized: Unity returns zero below a length of 1e-5, which a cross product on a small patch falls under.
                return m > 1e-12f ? n / m : Vector3.up;
            }
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                {
                    float u0 = i / (float)nu, u1 = (i + 1f) / nu, v0 = j / (float)nv, v1 = (j + 1f) / nv;
                    Vector3 a = at(u0, v0), c = at(u1, v0), d = at(u1, v1), f = at(u0, v1);
                    Vector3 na = Normal(u0, v0), nc = Normal(u1, v0), nd = Normal(u1, v1), nf = Normal(u0, v1);
                    b.SmoothQuad(a, c, d, f, na, nc, nd, nf);
                    if (twoSided) b.SmoothQuad(a, f, d, c, -na, -nf, -nd, -nc);
                }
            return b.Bake(key);
        }

        public static Mesh Frond(float length, float width, int seed)
        {
            float phase = seed * 1.37f;
            return Surface(K("frond", length, width, seed), (u, v) =>
            {
                float w = width * (0.3f + Mathf.Sin(Mathf.PI * Mathf.Pow(v, 0.7f)) * 0.7f) * (1f - v * 0.35f);
                float x = Mathf.Sin(v * Mathf.PI * 3f + phase) * width * 0.55f + (u - 0.5f) * w;
                float z = Mathf.Sin(v * Mathf.PI * 2f + phase * 0.7f) * width * 0.35f + (u - 0.5f) * (u - 0.5f) * w * 0.5f;
                return new Vector3(x, v * length, z);
            }, 2, 10, true);
        }

        public static Mesh Shell(float radius, float depth, int ribs, float flute, bool inner)
        {
            return Surface(K("shell" + inner, radius, depth, ribs, flute), (u, v) =>
            {
                float a = (inner ? -u : u) * Mathf.PI * 2f;
                float r = Mathf.Max(0.0001f, v);
                float rim = Mathf.Sin(a * ribs) * flute * Mathf.Pow(r, 1.6f);
                float rings = inner ? 0f : Mathf.Abs(Mathf.Sin(r * Mathf.PI * 4f)) * flute * 0.18f * r;
                float y = depth * (1f - r * r) + rim + rings - (inner ? depth * 0.08f * (1f - r * r) + 0.004f : 0f);
                float rr = radius * r * (1f + 0.05f * Mathf.Sin(a * ribs) * r);
                return new Vector3(Mathf.Cos(a) * rr * 1.25f, y, Mathf.Sin(a) * rr);
            }, ribs * 4, inner ? 6 : radius < 0.3f ? 4 : 10, false);
        }

        public static Mesh Sail(float width, float height, float billow, int seed)
        {
            var rng = new System.Random(seed);
            var tear = new float[9];
            for (int i = 0; i < tear.Length; i++) tear[i] = 0.55f + (float)rng.NextDouble() * 0.45f;
            return Surface(K("sail", width, height, billow, seed), (u, v) =>
            {
                float f = u * (tear.Length - 1);
                int i = Mathf.Min(tear.Length - 2, Mathf.FloorToInt(f));
                float bottom = Mathf.Lerp(tear[i], tear[i + 1], f - i);
                float y = -v * height * bottom;
                float z = Mathf.Sin(u * Mathf.PI) * billow * (0.4f + v * 0.6f) + Mathf.Sin(u * 9f + v * 4f + seed) * billow * 0.15f;
                return new Vector3((u - 0.5f) * width, y, z);
            }, 8, 6, true);
        }

        public static Mesh Shard(float radius, float height, int sides, float shoulder = 0.72f) =>
            MeshKit.Lathe("pkShard" + radius.ToString("F3") + height.ToString("F3") + shoulder.ToString("F2"), new[]
            {
                new Vector2(0f, 0f), new Vector2(radius, 0f), new Vector2(radius * 0.92f, height * shoulder), new Vector2(radius * 0.35f, height * 0.93f), new Vector2(0f, height),
            }, sides);
    }
}
