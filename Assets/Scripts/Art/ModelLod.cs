using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public static class ModelLod
    {
        public const string Folder = "ReducedModels";

        private static readonly Dictionary<string, ReducedModel> cache = new Dictionary<string, ReducedModel>();

        public static bool Add(MeshKit.Batcher batcher, string slug, float height, Vector3 floor, float yaw) =>
            Add(batcher, slug, height, Matrix4x4.TRS(floor, Quaternion.Euler(0f, yaw, 0f), Vector3.one));

        public static bool Add(MeshKit.Batcher batcher, string slug, float height, Matrix4x4 at)
        {
            var model = Load(slug);
            if (model == null) return false;
            var world = at * Matrix4x4.Scale(Vector3.one * height);
            foreach (var p in model.Parts) batcher.Add(p.Mesh, "@" + p.Material, world * p.Local);
            return true;
        }

        public static ReducedModel Load(string slug)
        {
            if (cache.TryGetValue(slug, out var hit)) return hit;
            var model = Resources.Load<ReducedModel>(Folder + "/" + slug);
            string fault = !ModelBudgets.All.TryGetValue(slug, out int budget) ? "it is not in ModelBudgets"
                : model == null ? "its baked asset is missing"
                : model.Budget != budget ? "it was baked for " + model.Budget + " triangles, not " + budget
                : null;
            if (fault != null)
            {
                Debug.LogError("[ModelLod] No reduced " + slug + ": " + fault + ". Run Deepbound/Bake Procedural Art.");
                model = null;
            }
            cache[slug] = model;
            return model;
        }

        public static void AddDistanceLod(Transform root, float share, float switchHeight, string shared)
        {
            var near = new List<Renderer>();
            var far = new List<Renderer>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.TryGetComponent<MeshFilter>(out var f) || f.sharedMesh == null) continue;
                if (Under(r.transform, root, shared))
                {
                    near.Add(r);
                    far.Add(r);
                    continue;
                }
                near.Add(r);
                int tris = WornLod.Triangles(f.sharedMesh), target = Mathf.Max(12, Mathf.RoundToInt(tris * share));
                if (tris <= target)
                {
                    far.Add(r);
                    continue;
                }
                var mesh = WornLod.Simplify(f.sharedMesh, target);
                mesh.name = f.sharedMesh.name + "_far";
                mesh.RecalculateTangents();
                var copy = new GameObject(r.name + "Far");
                copy.transform.SetParent(r.transform.parent, false);
                copy.transform.SetLocalPositionAndRotation(r.transform.localPosition, r.transform.localRotation);
                copy.transform.localScale = r.transform.localScale;
                copy.AddComponent<MeshFilter>().sharedMesh = mesh;
                copy.AddComponent<MergedMesh>().Mesh = mesh;
                var fr = copy.AddComponent<MeshRenderer>();
                fr.sharedMaterial = r.sharedMaterial;
                fr.shadowCastingMode = r.shadowCastingMode;
                far.Add(fr);
            }
            var group = root.gameObject.AddComponent<LODGroup>();
            // The shared renderers sit in both levels, so they never swap; the last level has no cull height, so nothing vanishes in the fog.
            group.SetLODs(new[] { new LOD(switchHeight, near.ToArray()), new LOD(0f, far.ToArray()) });
            group.RecalculateBounds();
        }

        private static bool Under(Transform t, Transform root, string name)
        {
            for (; t != null && t != root; t = t.parent)
                if (t.name == name) return true;
            return false;
        }
    }
}
