using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public class RigLodMirror : MonoBehaviour
    {
        private const int StyleSlice = 12;
        private const string OutlineName = "Outline", TwinName = "Lod1";

        private readonly struct Pair
        {
            public readonly Renderer Source, Twin;
            public readonly bool Posed;

            public Pair(Renderer source, Renderer twin, bool posed)
            {
                Source = source;
                Twin = twin;
                Posed = posed;
            }
        }

        private readonly List<Pair> pairs = new List<Pair>();
        private readonly List<MeshRenderer> queue = new List<MeshRenderer>();
        private readonly List<(MeshRenderer source, Mesh lod)> reduced = new List<(MeshRenderer, Mesh)>();
        private MaterialPropertyBlock block;
        private HumanoidRig rig;
        private int next, cursor;

        public bool Ready { get; private set; }
        public int FullTriangles { get; private set; }
        public int ReducedTriangles { get; private set; }

        internal void Begin(HumanoidRig owner, List<MeshRenderer> sources)
        {
            rig = owner;
            queue.AddRange(sources);
        }

        private void Update()
        {
            if (Ready) Mirror();
            else Prepare();
        }

        private void Prepare()
        {
            while (next < queue.Count && RigLod.HasBudget())
            {
                var source = queue[next++];
                if (source == null || !source.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null) continue;
                reduced.Add((source, RigLod.Keeps(source, filter.sharedMesh) ? RigLod.Reduced(filter.sharedMesh) : null));
            }
            if (next >= queue.Count) Finish();
        }

        private void Finish()
        {
            block ??= new MaterialPropertyBlock();
            var near = new List<Renderer>();
            var far = new List<Renderer>();
            var glowing = rig != null && rig.GlowRenderers != null ? new HashSet<Renderer>(rig.GlowRenderers) : null;
            var glowTwins = new List<Renderer>();
            foreach (var (source, lod) in reduced)
            {
                if (source == null) continue;
                near.Add(source);
                FullTriangles += WornLod.Triangles(source.GetComponent<MeshFilter>().sharedMesh);
                var shell = ShellOf(source.transform);
                if (shell != null) near.Add(shell);
                if (lod == null) continue;
                var twin = Twin(source, source.transform.parent, lod, TwinName);
                CopyPose(source.transform, twin.transform);
                pairs.Add(new Pair(source, twin, true));
                far.Add(twin);
                ReducedTriangles += WornLod.Triangles(lod);
                if (glowing != null && glowing.Contains(source)) glowTwins.Add(twin);
                if (shell == null) continue;
                var outline = Twin(shell, twin.transform, RigLod.Shell(lod, shell.GetComponent<MeshFilter>().sharedMesh), OutlineName);
                CopyPose(shell.transform, outline.transform);
                pairs.Add(new Pair(shell, outline, false));
                far.Add(outline);
            }
            reduced.Clear();
            queue.Clear();
            var group = gameObject.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(RigLod.NearHeight, near.ToArray()), new LOD(RigLod.CullHeight, far.ToArray()) });
            group.RecalculateBounds();
            if (glowTwins.Count > 0)
            {
                var all = new List<Renderer>(rig.GlowRenderers);
                all.AddRange(glowTwins);
                rig.GlowRenderers = all.ToArray();
            }
            var flash = GetComponentInParent<HitFlash>();
            if (flash != null) flash.Invalidate();
            Ready = true;
        }

        private static MeshRenderer ShellOf(Transform source)
        {
            foreach (Transform c in source)
                if (c.name == OutlineName && c.TryGetComponent<MeshRenderer>(out var r)) return r;
            return null;
        }

        private MeshRenderer Twin(Renderer source, Transform parent, Mesh mesh, string name)
        {
            var go = new GameObject(name) { layer = source.gameObject.layer };
            go.transform.SetParent(parent, false);
            go.SetActive(source.gameObject.activeSelf);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var twin = go.AddComponent<MeshRenderer>();
            twin.sharedMaterials = source.sharedMaterials;
            twin.shadowCastingMode = source.shadowCastingMode;
            twin.receiveShadows = source.receiveShadows;
            twin.lightProbeUsage = source.lightProbeUsage;
            twin.enabled = source.enabled;
            Style(source, twin);
            return twin;
        }

        private void Style(Renderer source, Renderer twin)
        {
            if (twin.sharedMaterial != source.sharedMaterial) twin.sharedMaterials = source.sharedMaterials;
            if (!source.HasPropertyBlock())
            {
                if (twin.HasPropertyBlock()) twin.SetPropertyBlock(null);
                return;
            }
            source.GetPropertyBlock(block);
            twin.SetPropertyBlock(block);
        }

        private static void CopyPose(Transform from, Transform to)
        {
            if (to.localPosition != from.localPosition) to.localPosition = from.localPosition;
            if (to.localRotation != from.localRotation) to.localRotation = from.localRotation;
            if (to.localScale != from.localScale) to.localScale = from.localScale;
        }

        private void Mirror()
        {
            for (int i = pairs.Count - 1; i >= 0; i--)
            {
                var p = pairs[i];
                if (p.Source == null || p.Twin == null)
                {
                    if (p.Twin != null) Destroy(p.Twin.gameObject);
                    pairs.RemoveAt(i);
                    continue;
                }
                var s = p.Source.gameObject;
                var t = p.Twin.gameObject;
                if (t.activeSelf != s.activeSelf) t.SetActive(s.activeSelf);
                if (p.Twin.enabled != p.Source.enabled) p.Twin.enabled = p.Source.enabled;
                if (!p.Posed) continue;
                if (t.transform.parent != s.transform.parent) t.transform.SetParent(s.transform.parent, false);
                CopyPose(s.transform, t.transform);
            }
            for (int k = 0; k < StyleSlice && pairs.Count > 0; k++)
            {
                cursor = (cursor + 1) % pairs.Count;
                Style(pairs[cursor].Source, pairs[cursor].Twin);
            }
        }
    }
}
