using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public static class ModelLod
    {
        private readonly struct Part
        {
            public readonly Mesh Mesh;
            public readonly string Material;
            public readonly Matrix4x4 Local;

            public Part(Mesh mesh, string material, Matrix4x4 local)
            {
                Mesh = mesh;
                Material = material;
                Local = local;
            }
        }

        private static readonly Dictionary<(string, int), List<Part>> cache = new Dictionary<(string, int), List<Part>>();

        public static bool Add(MeshKit.Batcher batcher, string slug, float height, Vector3 floor, float yaw, int budget) =>
            Add(batcher, slug, height, Matrix4x4.TRS(floor, Quaternion.Euler(0f, yaw, 0f), Vector3.one), budget);

        public static bool Add(MeshKit.Batcher batcher, string slug, float height, Matrix4x4 at, int budget)
        {
            var parts = Parts(slug, budget);
            if (parts == null) return false;
            var world = at * Matrix4x4.Scale(Vector3.one * height);
            foreach (var p in parts) batcher.Add(p.Mesh, p.Material, world * p.Local);
            return true;
        }

        private static List<Part> Parts(string slug, int budget)
        {
            if (cache.TryGetValue((slug, budget), out var hit)) return hit;
            var found = new List<(Mesh mesh, int sub, Material mat, Matrix4x4 m)>();
            if (!ModelKit.Batch(slug, 1f, Matrix4x4.identity, (mesh, sub, mat, m) => found.Add((mesh, sub, mat, m))))
            {
                cache[(slug, budget)] = null;
                return null;
            }
            int total = 0;
            foreach (var f in found) total += (int)f.mesh.GetIndexCount(f.sub) / 3;
            var parts = new List<Part>(found.Count);
            foreach (var f in found)
            {
                int tris = (int)f.mesh.GetIndexCount(f.sub) / 3;
                int share = Mathf.Max(8, Mathf.RoundToInt(budget * tris / (float)Mathf.Max(1, total)));
                var piece = f.mesh.subMeshCount == 1 ? f.mesh : Piece(f.mesh, f.sub);
                var lod = tris > share ? WornLod.Simplify(piece, share) : piece;
                if (piece != f.mesh && lod != piece) Object.Destroy(piece);
                if (lod != piece)
                {
                    lod.name = slug + "_lod" + parts.Count;
                    lod.RecalculateTangents();
                }
                parts.Add(new Part(lod, "@" + f.mat.name, f.m));
            }
            cache[(slug, budget)] = parts;
            return parts;
        }

        private static Mesh Piece(Mesh source, int sub)
        {
            var m = new Mesh { indexFormat = source.indexFormat, vertices = source.vertices, normals = source.normals, tangents = source.tangents, uv = source.uv };
            m.SetTriangles(source.GetTriangles(sub), 0);
            return m;
        }
    }
}
