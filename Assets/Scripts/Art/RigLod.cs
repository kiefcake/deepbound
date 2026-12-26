using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Deepbound.Art
{
    public static class RigLod
    {
        public const float Keep = 0.38f, NearHeight = 0.11f, CullHeight = 0.02f;
        private const int MinTriangles = 40;
        private const float DropSize = 0.015f;
        private const double FrameBudgetMs = 1.5;

        internal sealed class Reduction
        {
            internal ulong Key;
            internal string Name;
            internal volatile int Users;
            internal Task<WornLod.Shape> Work;
            internal Mesh Mesh, Outline;
            internal bool Failed;

            internal bool Arrived => Mesh != null || Work.IsCompleted;
        }

        private static readonly Dictionary<ulong, Reduction> Reductions = new Dictionary<ulong, Reduction>();
        private static readonly System.Diagnostics.Stopwatch Clock = new System.Diagnostics.Stopwatch();
        private static Task worker = Task.CompletedTask;
        private static int budgetFrame = -1;
        private static double budgetSpent;

        public static double MainThreadMs { get; private set; }
        public static int Cached => Reductions.Count;

        // Call after MeshKit.MergeRig, which replaces the renderers this switches between meshes.
        public static RigLodSwitch Build(HumanoidRig rig)
        {
            if (rig == null || Application.isBatchMode || rig.TryGetComponent<RigLodSwitch>(out _)) return null;
            var sources = new List<MeshRenderer>();
            foreach (var r in rig.GetComponentsInChildren<MeshRenderer>(true))
                if (r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh != null && f.sharedMesh.isReadable) sources.Add(r);
            if (sources.Count == 0) return null;
            var lod = rig.gameObject.AddComponent<RigLodSwitch>();
            lod.Begin(sources);
            return lod;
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

        // Null when the mesh is too small to be worth reducing. Every other result is owed one Release.
        internal static Reduction Request(Mesh source)
        {
            int tris = WornLod.Triangles(source);
            if (tris < MinTriangles) return null;
            Clock.Restart();
            var vertices = source.vertices;
            ulong key = Fingerprint(vertices, tris);
            if (!Reductions.TryGetValue(key, out var hit))
            {
                hit = new Reduction { Key = key, Name = source.name + "_lod1", Users = 1 };
                var job = hit;
                var data = WornLod.Read(source, vertices);
                int target = Mathf.Max(12, Mathf.RoundToInt(tris * Keep));
                // One chained worker: a floor's worth of foes must not take every core from the game.
                hit.Work = worker.ContinueWith(_ => job.Users > 0 ? WornLod.Reduce(data, target) : null, TaskScheduler.Default);
                worker = hit.Work;
                Reductions[key] = hit;
            }
            else hit.Users++;
            Spend();
            return hit;
        }

        // Null when the reduction failed; the caller keeps the full mesh.
        internal static Mesh MeshOf(Reduction r)
        {
            if (r.Mesh != null) return r.Mesh;
            if (r.Work.IsFaulted)
            {
                if (!r.Failed) Debug.LogWarning("[RigLod] " + r.Name + " not reduced: " + r.Work.Exception.InnerException);
                r.Failed = true;
                return null;
            }
            Clock.Restart();
            r.Mesh = r.Work.Result.ToMesh(r.Name);
            Spend();
            return r.Mesh;
        }

        internal static Mesh OutlineOf(Reduction r)
        {
            if (r.Outline != null) return r.Outline;
            Clock.Restart();
            r.Outline = EnemyOutline.Smoothed(r.Mesh);
            Spend();
            return r.Outline;
        }

        internal static void Release(Reduction r)
        {
            if (--r.Users > 0) return;
            Reductions.Remove(r.Key);
            if (r.Mesh != null) Object.Destroy(r.Mesh);
            if (r.Outline != null) Object.Destroy(r.Outline);
        }

        private static void Spend()
        {
            double ms = Clock.Elapsed.TotalMilliseconds;
            budgetSpent += ms;
            MainThreadMs += ms;
        }

        private static ulong Fingerprint(Vector3[] vertices, int tris)
        {
            const ulong prime = 1099511628211UL;
            ulong h = 14695981039346656037UL;
            void Mix(int v)
            {
                h ^= (uint)v;
                h *= prime;
            }
            Mix(vertices.Length);
            Mix(tris);
            foreach (var v in vertices)
            {
                Mix(Mathf.RoundToInt(v.x * 20000f));
                Mix(Mathf.RoundToInt(v.y * 20000f));
                Mix(Mathf.RoundToInt(v.z * 20000f));
            }
            return h;
        }
    }
}
