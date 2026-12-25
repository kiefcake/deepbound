using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deepbound.Art
{
    public sealed class WornTemplate
    {
        public readonly List<(Mesh mesh, Material material, ShadowCastingMode shadows)> Parts = new List<(Mesh, Material, ShadowCastingMode)>();
        public Vector2 Dims;
        public Bounds Local;
        public int Triangles;

        private static int Share(int budget, int tris, int total) => Mathf.Max(8, Mathf.RoundToInt(budget * tris / (float)Mathf.Max(1, total)));

        private static int Total(Transform root)
        {
            int total = 0;
            foreach (Transform c in root)
                if (c.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null) total += WornLod.Triangles(mf.sharedMesh);
            return total;
        }

        public static WornTemplate From(Transform root, string name, int budget, Vector2 dims, Transform keep = null)
        {
            if (keep != null) keep.SetParent(null, false);
            WornKit.Flatten(root);
            var t = new WornTemplate { Dims = dims };
            int total = Total(root);
            foreach (Transform c in root)
            {
                if (!c.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null || !c.TryGetComponent<MeshRenderer>(out var mr)) continue;
                t.Add(WornLod.Simplify(mf.sharedMesh, Share(budget, WornLod.Triangles(mf.sharedMesh), total)), name, mr);
            }
            if (keep == null) return t;
            WornKit.Flatten(keep);
            foreach (Transform c in keep)
            {
                if (!c.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null || !c.TryGetComponent<MeshRenderer>(out var mr)) continue;
                if (c.TryGetComponent<MergedMesh>(out var owner)) owner.Mesh = null;
                t.Add(mf.sharedMesh, name, mr);
            }
            Object.DestroyImmediate(keep.gameObject);
            return t;
        }

        private void Add(Mesh mesh, string name, MeshRenderer from)
        {
            mesh.name = name;
            Parts.Add((mesh, from.sharedMaterial, from.shadowCastingMode));
            Triangles += WornLod.Triangles(mesh);
            if (Parts.Count == 1) Local = mesh.bounds;
            else Local.Encapsulate(mesh.bounds);
        }

        public static void Reduce(Transform root, int budget)
        {
            WornKit.Flatten(root);
            int total = Total(root);
            foreach (Transform c in root)
            {
                if (!c.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null) continue;
                var old = mf.sharedMesh;
                var lod = WornLod.Simplify(old, Share(budget, WornLod.Triangles(old), total));
                lod.name = old.name;
                mf.sharedMesh = lod;
                if (c.TryGetComponent<MergedMesh>(out var owner)) owner.Mesh = lod;
                Object.Destroy(old);
            }
        }

        public Transform Instance(Transform parent, string name)
        {
            var item = MeshKit.Pivot(parent, name, Vector3.zero);
            foreach (var p in Parts)
            {
                var go = new GameObject("WornMesh");
                go.transform.SetParent(item, false);
                go.AddComponent<MeshFilter>().sharedMesh = p.mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = p.material;
                r.shadowCastingMode = p.shadows;
            }
            return item;
        }

        public void Release()
        {
            foreach (var p in Parts) if (p.mesh != null) Object.Destroy(p.mesh);
            Parts.Clear();
        }
    }
}
