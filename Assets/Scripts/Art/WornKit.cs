using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deepbound.Art
{
    public static class WornKit
    {
        public static readonly Color Leather = new Color(0.21f, 0.13f, 0.085f), Thread = new Color(0.66f, 0.54f, 0.36f), Brass = ItemKit.DarkGold,
            Iron = ItemKit.BlackIron, Gilt = ItemKit.Gold;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"), EmissionId = Shader.PropertyToID("_EmissionColor");
        private static readonly List<Vector3> Verts = new List<Vector3>();

        public static GameObject Part(Transform p, Mesh mesh, string mat, Color tint, Vector3 at, Quaternion rot, Vector3? scale = null)
        {
            var go = MeshKit.Part(p, "WornPart", mesh, mat, at, Vector3.zero, scale);
            go.transform.localRotation = rot;
            ArtLibrary.Tint(go.GetComponent<Renderer>(), tint);
            return go;
        }

        public static void Gleam(Transform p, Mesh mesh, Color glow, Vector3 at, Quaternion rot)
        {
            var go = MeshKit.Part(p, "WornGlow", mesh, Mat.Glow, at);
            go.transform.localRotation = rot;
            var r = go.GetComponent<Renderer>();
            ArtLibrary.SetGlow(r, glow);
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static readonly Quaternion FaceOut = Quaternion.Euler(90f, 0f, 0f), Edge = Quaternion.Euler(0f, 0f, 90f);

        public static void Rivet(Transform p, Vector3 at, float size, Color tint) =>
            Part(p, ItemKit.Orb(size, 10, 6), Mat.Gold, tint, at, Quaternion.identity, new Vector3(1f, 1f, 0.6f));

        public static void Bail(Transform item, float y, Color metal)
        {
            Part(item, ItemKit.Torus(0.0072f, 0.0019f, 20, 6), Mat.Gold, metal, new Vector3(0f, y, 0.006f), Edge);
            Part(item, ItemKit.Orb(0.0032f, 10, 6), Mat.Gold, metal * 1.1f, new Vector3(0f, y + 0.0075f, 0.006f), Quaternion.identity);
        }

        public static void Tab(Transform item, float above)
        {
            Part(item, ItemKit.Slab(new Vector3(0.024f, above + 0.006f, 0.005f)), Mat.Leather, Leather, new Vector3(0f, above * 0.5f - 0.003f, 0.0025f), Quaternion.identity);
            Part(item, ItemKit.Slab(new Vector3(0.026f, 0.012f, 0.006f)), Mat.Leather, Leather * 0.8f, new Vector3(0f, above - 0.004f, 0.004f), Quaternion.identity);
            for (int i = 0; i < 4; i++)
            {
                float y = above * (0.2f + 0.2f * i);
                Part(item, ItemKit.Slab(new Vector3(0.0016f, 0.006f, 0.0012f)), Mat.Cloth, Thread, new Vector3(-0.009f, y, 0.0052f), Quaternion.identity);
                Part(item, ItemKit.Slab(new Vector3(0.0016f, 0.006f, 0.0012f)), Mat.Cloth, Thread, new Vector3(0.009f, y, 0.0052f), Quaternion.identity);
            }
            Rivet(item, new Vector3(0f, above * 0.62f, 0.0055f), 0.0042f, Brass);
            Part(item, ItemKit.Torus(0.0085f, 0.0021f, 20, 6), Mat.Gold, Brass, new Vector3(0f, -0.0075f, 0.005f), Edge);
        }

        public static void Brooch(Transform item, Color gem)
        {
            Part(item, ItemKit.Tube(0.0165f, 0.015f, 0.005f, 12), Mat.Gold, Brass * 0.85f, new Vector3(0f, 0f, 0f), FaceOut);
            Part(item, ItemKit.Torus(0.0158f, 0.0022f, 28, 6), Mat.Gold, Gilt, new Vector3(0f, 0f, 0.005f), FaceOut);
            ItemKit.Rivets(item, "Bead", new Vector3(0f, 0f, 0.0062f), Vector3.forward, 0.0118f, 8, 0.0021f, Gilt);
            Part(item, ItemKit.Cabochon(0.0082f, 0.0062f), Mat.Gold, Color.Lerp(gem, Color.black, 0.45f), new Vector3(0f, 0f, 0.005f), FaceOut);
            Gleam(item, ItemKit.Orb(0.0028f, 10, 6), gem * 1.3f, new Vector3(0.002f, 0.002f, 0.0108f), Quaternion.identity);
            Part(item, ItemKit.Torus(0.0062f, 0.0018f, 18, 6), Mat.Gold, Gilt, new Vector3(0f, -0.021f, 0.004f), Edge);
        }

        public static void Ring(Transform item, float above)
        {
            Part(item, ItemKit.Slab(new Vector3(0.018f, above + 0.006f, 0.004f)), Mat.Leather, Leather * 0.85f, new Vector3(0f, above * 0.5f - 0.002f, 0.002f), Quaternion.identity);
            Rivet(item, new Vector3(0f, above * 0.55f, 0.0045f), 0.0036f, Brass);
            Part(item, ItemKit.Torus(0.0078f, 0.002f, 20, 6), Mat.Gold, Brass, new Vector3(0f, -0.007f, 0.004f), Edge);
        }

        public static void Boss(Transform item, Vector3 centre, float radius)
        {
            Part(item, ItemKit.Tube(radius, radius * 0.9f, 0.009f, 14), Mat.Steel, Iron, centre, FaceOut);
            Part(item, ItemKit.Torus(radius, 0.0032f, 36, 8), Mat.Gold, Brass, centre + new Vector3(0f, 0f, 0.008f), FaceOut);
            ItemKit.Rivets(item, "Rivet", centre + new Vector3(0f, 0f, 0.0095f), Vector3.forward, radius * 0.8f, 10, 0.0034f, Brass * 1.1f);
            ItemKit.Engrave(item, "Ring", centre + new Vector3(0f, 0f, 0.0094f), new Vector3(90f, 0f, 0f), radius * 0.58f, 0.0013f, Iron * 1.8f, 16);
        }

        public static void Frame(Transform item, Vector3 centre, float radius, bool backed)
        {
            if (backed)
            {
                Part(item, MeshKit.Cylinder(radius, radius, 0.003f, 20), Mat.Steel, Iron, centre + new Vector3(0f, 0f, -0.0045f), FaceOut);
                Part(item, ItemKit.Torus(radius * 0.86f, 0.0011f, 24, 3), Mat.Gold, Brass, centre + new Vector3(0f, 0f, -0.0013f), FaceOut);
            }
            Part(item, ItemKit.Torus(radius, 0.0032f, 24, 4), Mat.Gold, Gilt, centre, FaceOut);
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                Part(item, ItemKit.Orb(0.0052f, 6, 4), Mat.Gold, Gilt * 1.1f, centre + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius + new Vector3(0f, 0f, 0.002f), Quaternion.identity);
            }
        }

        public static void Frog(Transform item, float above)
        {
            Part(item, ItemKit.Slab(new Vector3(0.034f, above + 0.008f, 0.006f)), Mat.Leather, Leather, new Vector3(0f, above * 0.5f - 0.004f, 0.003f), Quaternion.identity);
            Part(item, ItemKit.Slab(new Vector3(0.04f, 0.014f, 0.008f)), Mat.Leather, Leather * 0.75f, new Vector3(0f, above - 0.006f, 0.005f), Quaternion.identity);
            for (int i = 0; i < 5; i++)
            {
                float y = above * (0.12f + 0.16f * i);
                Part(item, ItemKit.Slab(new Vector3(0.0016f, 0.006f, 0.0012f)), Mat.Cloth, Thread, new Vector3(-0.013f, y, 0.0062f), Quaternion.identity);
                Part(item, ItemKit.Slab(new Vector3(0.0016f, 0.006f, 0.0012f)), Mat.Cloth, Thread, new Vector3(0.013f, y, 0.0062f), Quaternion.identity);
            }
            Rivet(item, new Vector3(-0.009f, above * 0.4f, 0.0065f), 0.0042f, Brass);
            Rivet(item, new Vector3(0.009f, above * 0.4f, 0.0065f), 0.0042f, Brass);
            Part(item, ItemKit.Torus(0.0105f, 0.0026f, 24, 6, 250f), Mat.Steel, Iron * 1.4f, new Vector3(0f, -0.012f, 0.009f), Quaternion.Euler(0f, 0f, 90f) * Quaternion.Euler(0f, -35f, 0f));
            Part(item, ItemKit.Orb(0.0034f, 10, 6), Mat.Steel, Iron * 1.4f, new Vector3(0f, -0.001f, 0.009f), Quaternion.identity);
        }

        public static void Chain(Transform p, List<Vector3> path, float link, Color tint)
        {
            float step = link * 1.45f, carry = step * 0.5f;
            var mesh = ItemKit.Torus(link * 0.5f, link * 0.15f, 14, 6);
            int n = 0;
            for (int i = 0; i + 1 < path.Count; i++)
            {
                var a = path[i];
                var d = path[i + 1] - a;
                float len = d.magnitude;
                if (len < 0.0001f) continue;
                var dir = d / len;
                for (float s = carry; s < len; s += step)
                {
                    var at = a + dir * s;
                    var radial = new Vector3(at.x, 0f, at.z);
                    var outward = Vector3.ProjectOnPlane(radial.sqrMagnitude > 0.0001f ? radial.normalized : Vector3.forward, dir);
                    var q = Quaternion.LookRotation(dir, outward) * (n % 2 == 0 ? Quaternion.identity : Quaternion.Euler(0f, 0f, 90f));
                    Part(p, mesh, Mat.Gold, tint, at, q, new Vector3(1f, 1f, 1.55f));
                    n++;
                }
                carry = (carry - len) % step;
                if (carry < 0f) carry += step;
            }
        }

        public static void Strap(Transform p, List<Vector3> path, float width, float thick, Color tint)
        {
            var slab = ItemKit.Slab(new Vector3(width, 1f, thick));
            for (int i = 0; i + 1 < path.Count; i++)
            {
                var a = path[i];
                var b = path[i + 1];
                var d = b - a;
                float len = d.magnitude;
                if (len < 0.0001f) continue;
                var mid = (a + b) * 0.5f;
                var radial = new Vector3(mid.x, 0f, mid.z).normalized;
                var q = Quaternion.LookRotation(Vector3.ProjectOnPlane(radial, d).normalized, d / len);
                Part(p, slab, Mat.Leather, tint, mid, q, new Vector3(1f, len * 1.12f, 1f));
                var stitch = ItemKit.Slab(new Vector3(0.0016f, len * 0.32f, 0.0012f));
                foreach (float side in new[] { -1f, 1f })
                    foreach (float t in new[] { -0.25f, 0.25f })
                        Part(p, stitch, Mat.Cloth, Thread, mid + q * new Vector3(side * (width * 0.5f - 0.0045f), t * len, thick * 0.5f), q);
            }
        }

        public static void StrapEnd(Transform p, Vector3 at, Vector3 along, float width)
        {
            var radial = new Vector3(at.x, 0f, at.z).normalized;
            var q = Quaternion.LookRotation(Vector3.ProjectOnPlane(radial, along).normalized, along.normalized);
            Part(p, ItemKit.Tube(width * 0.55f, width * 0.5f, 0.004f, 12), Mat.Gold, Brass, at + q * new Vector3(0f, 0f, 0.002f), q * FaceOut);
            Rivet(p, at + q * new Vector3(0f, 0f, 0.0065f), 0.005f, Gilt);
        }

        public static void Buckle(Transform p, Vector3 at, Vector3 along, float width)
        {
            var radial = new Vector3(at.x, 0f, at.z).normalized;
            var q = Quaternion.LookRotation(Vector3.ProjectOnPlane(radial, along).normalized, along.normalized);
            float w = width + 0.012f, h = width * 0.85f, bar = 0.0042f;
            var side = ItemKit.Slab(new Vector3(bar, h, bar));
            var top = ItemKit.Slab(new Vector3(w, bar, bar));
            Part(p, side, Mat.Gold, Brass, at + q * new Vector3(-w * 0.5f, 0f, 0.006f), q);
            Part(p, side, Mat.Gold, Brass, at + q * new Vector3(w * 0.5f, 0f, 0.006f), q);
            Part(p, top, Mat.Gold, Brass, at + q * new Vector3(0f, h * 0.5f, 0.006f), q);
            Part(p, top, Mat.Gold, Brass, at + q * new Vector3(0f, -h * 0.5f, 0.006f), q);
            Part(p, ItemKit.Slab(new Vector3(0.0034f, h * 0.9f, 0.003f)), Mat.Steel, Iron * 1.5f, at + q * new Vector3(0f, h * 0.05f, 0.008f), q);
            Part(p, ItemKit.Slab(new Vector3(width * 0.94f, 0.008f, 0.004f)), Mat.Leather, Leather * 0.7f, at + q * new Vector3(0f, -h * 0.95f, 0.0055f), q);
        }

        public static Bounds Measure(Transform root)
        {
            bool any = false;
            var b = new Bounds();
            var toRoot = root.worldToLocalMatrix;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = mf.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                var m = toRoot * mf.transform.localToWorldMatrix;
                mesh.GetVertices(Verts);
                foreach (var v in Verts)
                {
                    var p = m.MultiplyPoint3x4(v);
                    if (any) b.Encapsulate(p);
                    else { b = new Bounds(p, Vector3.zero); any = true; }
                }
            }
            return b;
        }

        public static Vector2 Fit(Transform model, float size, float top, float back)
        {
            var b = Measure(model);
            float s = size / Mathf.Max(0.001f, Mathf.Max(b.size.x, b.size.y));
            s = Mathf.Min(s, size * 0.55f / Mathf.Max(0.001f, b.size.z));
            model.localScale = Vector3.one * s;
            model.localPosition = new Vector3(-b.center.x * s, top - b.max.y * s, back - b.min.z * s);
            return new Vector2(b.size.x * s, b.size.y * s);
        }

        private const float CoreSize = 0.012f, CoreGlow = 1.2f, BodyGlow = 0.85f, Near = 0.1f;
        private const int Shades = 4;

        private sealed class Shade
        {
            public Material Material;
            public Color Color;
            public int Weight;
            public Shade Into;

            public Shade Root()
            {
                var s = this;
                while (s.Into != null) s = s.Into;
                return s;
            }
        }

        private static bool Glows(Material m) => ArtLibrary.Is(m, Mat.Glow) || ArtLibrary.Is(m, Mat.Flame);

        public static void Temper(Transform root)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterial;
                if (m == null || !Glows(m) || !m.HasProperty(EmissionId)) continue;
                var e = m.GetColor(EmissionId);
                float peak = Mathf.Max(e.r, Mathf.Max(e.g, e.b));
                var size = r.bounds.size;
                float cap = Mathf.Max(size.x, Mathf.Max(size.y, size.z)) <= CoreSize ? CoreGlow : BodyGlow;
                if (peak > cap) ArtLibrary.SetGlow(r, new Color(e.r * cap / peak, e.g * cap / peak, e.b * cap / peak, 1f));
            }
        }

        private static float Distance(Color a, Color b)
        {
            float r = (a.r + b.r) * 0.5f, dr = a.r - b.r, dg = a.g - b.g, db = a.b - b.b;
            return Mathf.Sqrt((2f + r) * dr * dr + 4f * dg * dg + (3f - r) * db * db);
        }

        private static void Quantise(List<Shade> shades)
        {
            shades.Sort((a, b) => b.Weight.CompareTo(a.Weight));
            var heads = new List<Shade>();
            foreach (var s in shades)
            {
                Shade best = null;
                float near = Near;
                foreach (var h in heads)
                {
                    float d = Distance(s.Color, h.Color);
                    if (d < near) { near = d; best = h; }
                }
                if (best == null) heads.Add(s);
                else { s.Into = best; best.Weight += s.Weight; }
            }
            while (heads.Count > Shades)
            {
                var light = heads[0];
                foreach (var h in heads) if (h.Weight < light.Weight) light = h;
                heads.Remove(light);
                Shade best = heads[0];
                foreach (var h in heads) if (Distance(light.Color, h.Color) < Distance(light.Color, best.Color)) best = h;
                light.Into = best;
                best.Weight += light.Weight;
            }
        }

        public static void Merge(Transform root)
        {
            var byMaterial = new Dictionary<Material, Shade>();
            var families = new Dictionary<(Shader, string, bool), List<Shade>>();
            var sources = new List<(MeshFilter filter, Shade shade, ShadowCastingMode mode)>();
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var m = mr.sharedMaterial;
                if (m == null || !mr.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null) continue;
                if (!byMaterial.TryGetValue(m, out var s))
                {
                    bool glow = Glows(m);
                    s = new Shade { Material = m, Color = glow ? m.GetColor(EmissionId) : m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : Color.white };
                    byMaterial[m] = s;
                    var family = (m.shader, m.name, glow);
                    if (!families.TryGetValue(family, out var list)) families[family] = list = new List<Shade>();
                    list.Add(s);
                }
                s.Weight += WornLod.Triangles(mf.sharedMesh);
                sources.Add((mf, s, mr.shadowCastingMode));
            }
            foreach (var list in families.Values) Quantise(list);

            var toRoot = root.worldToLocalMatrix;
            var batches = new Dictionary<ShadowCastingMode, Dictionary<Material, List<CombineInstance>>>();
            foreach (var (filter, shade, mode) in sources)
            {
                if (!batches.TryGetValue(mode, out var byMat)) batches[mode] = byMat = new Dictionary<Material, List<CombineInstance>>();
                var m = shade.Root().Material;
                if (!byMat.TryGetValue(m, out var parts)) byMat[m] = parts = new List<CombineInstance>();
                var at = toRoot * filter.transform.localToWorldMatrix;
                for (int i = 0; i < filter.sharedMesh.subMeshCount; i++) parts.Add(new CombineInstance { mesh = filter.sharedMesh, subMeshIndex = i, transform = at });
            }

            var made = new List<GameObject>();
            foreach (var (mode, byMat) in batches)
            {
                var materials = new Material[byMat.Count];
                var stages = new CombineInstance[byMat.Count];
                int verts = 0, k = 0;
                foreach (var (m, parts) in byMat)
                {
                    int count = 0;
                    foreach (var c in parts) count += c.mesh.vertexCount;
                    var stage = new Mesh();
                    if (count > 65000) stage.indexFormat = IndexFormat.UInt32;
                    stage.CombineMeshes(parts.ToArray(), true, true);
                    verts += count;
                    materials[k] = m;
                    stages[k++] = new CombineInstance { mesh = stage, transform = Matrix4x4.identity };
                }
                var merged = new Mesh { name = root.name + "_worn" };
                if (verts > 65000) merged.indexFormat = IndexFormat.UInt32;
                merged.CombineMeshes(stages, false, false);
                foreach (var c in stages) Object.DestroyImmediate(c.mesh);
                var go = new GameObject("Merged");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = merged;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterials = materials;
                r.shadowCastingMode = mode;
                go.AddComponent<MergedMesh>().Mesh = merged;
                made.Add(go);
            }
            var old = new List<GameObject>();
            foreach (Transform c in root) if (!made.Contains(c.gameObject)) old.Add(c.gameObject);
            foreach (var go in old) Object.DestroyImmediate(go);
        }

        public static void Flatten(Transform root)
        {
            var block = new MaterialPropertyBlock();
            var groups = new Dictionary<(Material, Color, Color, ShadowCastingMode), (MeshRenderer first, List<CombineInstance> parts)>();
            var toRoot = root.worldToLocalMatrix;
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!mr.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null || mr.sharedMaterial == null) continue;
                mr.GetPropertyBlock(block);
                var key = (mr.sharedMaterial, block.isEmpty ? Color.clear : block.GetColor(BaseColorId), block.isEmpty ? Color.clear : block.GetColor(EmissionId), mr.shadowCastingMode);
                if (!groups.TryGetValue(key, out var g)) groups[key] = g = (mr, new List<CombineInstance>());
                var m = toRoot * mr.transform.localToWorldMatrix;
                for (int s = 0; s < mf.sharedMesh.subMeshCount; s++) g.parts.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = s, transform = m });
            }
            var made = new List<GameObject>();
            foreach (var g in groups.Values)
            {
                int verts = 0;
                foreach (var c in g.parts) verts += c.mesh.vertexCount;
                var merged = new Mesh { name = root.name + "_worn" };
                if (verts > 65000) merged.indexFormat = IndexFormat.UInt32;
                merged.CombineMeshes(g.parts.ToArray(), true, true);
                var go = new GameObject("Merged");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = merged;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = g.first.sharedMaterial;
                r.shadowCastingMode = g.first.shadowCastingMode;
                g.first.GetPropertyBlock(block);
                if (!block.isEmpty) r.SetPropertyBlock(block);
                go.AddComponent<MergedMesh>().Mesh = merged;
                made.Add(go);
            }
            var old = new List<GameObject>();
            foreach (Transform c in root) if (!made.Contains(c.gameObject)) old.Add(c.gameObject);
            foreach (var go in old) Object.DestroyImmediate(go);
        }
    }
}
