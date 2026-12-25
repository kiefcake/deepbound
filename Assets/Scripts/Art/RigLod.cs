using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public static class RigLod
    {
        public const float Keep = 0.38f, NearHeight = 0.11f, CullHeight = 0.02f;
        private const int MinTriangles = 40;
        private const float DropSize = 0.015f;
        private const double FrameBudgetMs = 3.0;

        private static readonly Dictionary<ulong, Mesh> Reductions = new Dictionary<ulong, Mesh>();
        private static readonly Dictionary<Mesh, Mesh> Shells = new Dictionary<Mesh, Mesh>();
        private static readonly HashSet<Mesh> Owned = new HashSet<Mesh>();
        private static readonly System.Diagnostics.Stopwatch Clock = new System.Diagnostics.Stopwatch();
        private static int budgetFrame = -1;
        private static double budgetSpent;

        public static double SimplifyMs { get; private set; }
        public static int Cached => Reductions.Count;

        // Call after MeshKit.MergeRig: MergeParts would fold the bare LOD1 twins into the LOD0 meshes.
        public static RigLodMirror Build(HumanoidRig rig)
        {
            if (rig == null || Application.isBatchMode || rig.TryGetComponent<LODGroup>(out _) || rig.TryGetComponent<RigLodMirror>(out _)) return null;
            var sources = new List<MeshRenderer>();
            foreach (var r in rig.GetComponentsInChildren<MeshRenderer>(true))
                if (r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh != null && f.sharedMesh.isReadable) sources.Add(r);
            if (sources.Count == 0) return null;
            var mirror = rig.gameObject.AddComponent<RigLodMirror>();
            mirror.Begin(rig, sources);
            return mirror;
        }

        internal static bool HasBudget()
        {
            if (Time.frameCount != budgetFrame)
            {
                budgetFrame = Time.frameCount;
                budgetSpent = 0;
            }
            return budgetSpent < FrameBudgetMs;
        }

        internal static bool Keeps(MeshRenderer source, Mesh mesh)
        {
            var scale = source.transform.lossyScale;
            var size = Vector3.Scale(mesh.bounds.size, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            return Mathf.Max(size.x, Mathf.Max(size.y, size.z)) >= DropSize || ArtLibrary.Is(source.sharedMaterial, Mat.Glow);
        }

        internal static Mesh Reduced(Mesh source)
        {
            int tris = WornLod.Triangles(source);
            if (tris < MinTriangles) return source;
            ulong key = Fingerprint(source, tris);
            if (Reductions.TryGetValue(key, out var hit) && hit != null) return hit;
            Clock.Restart();
            var lod = WornLod.Simplify(source, Mathf.Max(12, Mathf.RoundToInt(tris * Keep)));
            Clock.Stop();
            double ms = Clock.Elapsed.TotalMilliseconds;
            budgetSpent += ms;
            SimplifyMs += ms;
            lod.name = source.name + "_lod1";
            Reductions[key] = lod;
            Owned.Add(lod);
            return lod;
        }

        internal static Mesh Shell(Mesh lod, Mesh fallback)
        {
            if (!Owned.Contains(lod)) return fallback;
            if (Shells.TryGetValue(lod, out var hit) && hit != null) return hit;
            var shell = EnemyOutline.Smoothed(lod);
            Shells[lod] = shell;
            return shell;
        }

        private static ulong Fingerprint(Mesh mesh, int tris)
        {
            const ulong prime = 1099511628211UL;
            ulong h = 14695981039346656037UL;
            void Mix(int v)
            {
                h ^= (uint)v;
                h *= prime;
            }
            Mix(mesh.vertexCount);
            Mix(tris);
            foreach (var v in mesh.vertices)
            {
                Mix(Mathf.RoundToInt(v.x * 20000f));
                Mix(Mathf.RoundToInt(v.y * 20000f));
                Mix(Mathf.RoundToInt(v.z * 20000f));
            }
            return h;
        }
    }
}
