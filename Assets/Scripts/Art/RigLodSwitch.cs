using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public class RigLodSwitch : MonoBehaviour
    {
        public const int Near = 0, Far = 1, Culled = 2;
        private const string OutlineName = "Outline";
        private const float Hysteresis = 0.05f;

        private sealed class Part
        {
            public MeshRenderer Renderer, Shell;
            public MeshFilter Filter, ShellFilter;
            public Mesh NearMesh, FarMesh, NearShell, FarShell;
            public RigLod.Reduction Reduction;
            public bool Kept;
        }

        private readonly List<Part> parts = new List<Part>();
        private readonly List<MeshRenderer> queue = new List<MeshRenderer>();
        private int next, built, level, forced = -1;
        private float size;

        public bool Ready { get; private set; }
        public int FullTriangles { get; private set; }
        public int ReducedTriangles { get; private set; }

        internal void Begin(List<MeshRenderer> sources) => queue.AddRange(sources);

        public void Force(int to) => forced = to;

        private void LateUpdate()
        {
            if (!Ready) Prepare();
            else Show(forced >= 0 ? forced : Wanted());
        }

        private void Prepare()
        {
            while (next < queue.Count && RigLod.HasBudget())
            {
                var source = queue[next++];
                if (source == null || !source.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null) continue;
                var part = new Part { Renderer = source, Filter = filter, NearMesh = filter.sharedMesh, Kept = RigLod.Keeps(source, filter.sharedMesh) };
                if (part.Kept) part.Reduction = RigLod.Request(filter.sharedMesh);
                parts.Add(part);
            }
            if (next < queue.Count) return;
            while (built < parts.Count && RigLod.HasBudget())
            {
                var part = parts[built];
                if (part.Reduction != null && !part.Reduction.Arrived) return;
                Complete(part);
                built++;
            }
            if (built == parts.Count) Finish();
        }

        private void Complete(Part part)
        {
            if (part.Renderer == null) return;
            var reduced = part.Reduction != null ? RigLod.MeshOf(part.Reduction) : null;
            part.FarMesh = reduced != null ? reduced : part.NearMesh;
            FullTriangles += WornLod.Triangles(part.NearMesh);
            if (part.Kept) ReducedTriangles += WornLod.Triangles(part.FarMesh);
            foreach (Transform c in part.Renderer.transform)
                if (c.name == OutlineName && c.TryGetComponent(out part.Shell)) break;
            if (part.Shell == null) return;
            part.ShellFilter = part.Shell.GetComponent<MeshFilter>();
            part.NearShell = part.ShellFilter.sharedMesh;
            part.FarShell = reduced != null ? RigLod.OutlineOf(part.Reduction) : part.NearShell;
        }

        private void Finish()
        {
            queue.Clear();
            bool any = false;
            var bounds = new Bounds(transform.position, Vector3.zero);
            foreach (var p in parts)
            {
                if (p.Renderer == null) continue;
                if (!any) { bounds = p.Renderer.bounds; any = true; }
                else bounds.Encapsulate(p.Renderer.bounds);
            }
            size = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z)) / Mathf.Max(0.001f, transform.lossyScale.y);
            Ready = true;
        }

        private int Wanted()
        {
            var cam = ViewCamera.Current;
            if (cam == null) return level;
            float dist = Mathf.Max(0.01f, Vector3.Distance(cam.transform.position, transform.position));
            float height = size * transform.lossyScale.y * QualitySettings.lodBias / (2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad));
            float near = RigLod.NearHeight * (level == Near ? 1f - Hysteresis : 1f + Hysteresis);
            float cull = RigLod.CullHeight * (level == Culled ? 1f + Hysteresis : 1f - Hysteresis);
            return height >= near ? Near : height >= cull ? Far : Culled;
        }

        private void Show(int to)
        {
            if (to == level) return;
            level = to;
            foreach (var p in parts)
            {
                if (p.Renderer == null) continue;
                bool hidden = to == Culled || (to == Far && !p.Kept);
                p.Renderer.forceRenderingOff = hidden;
                if (p.Shell != null) p.Shell.forceRenderingOff = hidden;
                if (hidden) continue;
                p.Filter.sharedMesh = to == Near ? p.NearMesh : p.FarMesh;
                if (p.Shell != null) p.ShellFilter.sharedMesh = to == Near ? p.NearShell : p.FarShell;
            }
        }

        private void OnDestroy()
        {
            foreach (var p in parts)
                if (p.Reduction != null) RigLod.Release(p.Reduction);
        }
    }
}
