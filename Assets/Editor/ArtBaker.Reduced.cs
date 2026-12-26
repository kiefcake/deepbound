using System.Collections.Generic;
using System.IO;
using Deepbound.Art;
using UnityEditor;
using UnityEngine;

namespace Deepbound.EditorTools
{
    public static partial class ArtBaker
    {
        private const string ReducedDir = "Assets/Resources/" + ModelLod.Folder;

        // Part of every bake's stamp, so a change to how models are reduced bakes them all again.
        private static readonly string[] ReducerSources = { "Assets/Scripts/Art/WornLod.cs", "Assets/Scripts/Art/ModelKit.cs", "Assets/Editor/ArtBaker.Reduced.cs" };

        private struct Piece
        {
            public Mesh Mesh;
            public int Sub, Triangles;
            public string Material;
            public Matrix4x4 Local;
        }

        private static void BakeReducedModels()
        {
            EnsureFolder(ReducedDir);
            foreach (var entry in ModelBudgets.All) BakeReduced(entry.Key, entry.Value);
        }

        private static void BakeReduced(string slug, int budget)
        {
            var pieces = new List<Piece>();
            int total = 0;
            bool found = ModelKit.Batch(slug, 1f, Matrix4x4.identity, (mesh, sub, mat, m) =>
            {
                int tris = (int)mesh.GetIndexCount(sub) / 3;
                total += tris;
                pieces.Add(new Piece { Mesh = mesh, Sub = sub, Triangles = tris, Material = mat.name, Local = m });
            });
            if (!found || pieces.Count == 0)
            {
                Debug.LogError("[Art] No model to reduce: " + slug);
                return;
            }

            var path = ReducedDir + "/" + slug + ".asset";
            var model = AssetDatabase.LoadAssetAtPath<ReducedModel>(path);
            var stamp = Stamp(slug, budget, pieces);
            if (model != null && model.Source == stamp && Whole(model)) return;
            if (model == null)
            {
                model = ScriptableObject.CreateInstance<ReducedModel>();
                AssetDatabase.CreateAsset(model, path);
            }

            // Meshes are overwritten in place: a new sub-asset would get a new random id and show as a change.
            var old = new Dictionary<string, Mesh>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is Mesh m) old[m.name] = m;
            var parts = new ReducedModel.Part[pieces.Count];
            for (int i = 0; i < parts.Length; i++)
            {
                var piece = pieces[i];
                int share = Mathf.Max(8, Mathf.RoundToInt(budget * piece.Triangles / (float)total));
                var single = Single(piece);
                var mesh = WornLod.Simplify(single, share, true);
                Object.DestroyImmediate(single);
                mesh.RecalculateTangents();
                mesh.name = slug + "_" + i;
                if (old.TryGetValue(mesh.name, out var kept))
                {
                    old.Remove(mesh.name);
                    EditorUtility.CopySerialized(mesh, kept);
                    Object.DestroyImmediate(mesh);
                    mesh = kept;
                }
                else AssetDatabase.AddObjectToAsset(mesh, model);
                parts[i] = new ReducedModel.Part { Mesh = mesh, Material = piece.Material, Local = piece.Local };
            }
            foreach (var unused in old.Values) Object.DestroyImmediate(unused, true);

            model.Budget = budget;
            model.Source = stamp;
            model.Parts = parts;
            EditorUtility.SetDirty(model);
            Debug.Log("[Art] Reduced " + slug + ": " + total + " to " + model.Triangles + " triangles");
        }

        private static bool Whole(ReducedModel model)
        {
            foreach (var p in model.Parts)
                if (p.Mesh == null) return false;
            return true;
        }

        private static Mesh Single(Piece piece)
        {
            var source = piece.Mesh;
            var mesh = new Mesh { indexFormat = source.indexFormat, vertices = source.vertices, uv = source.uv };
            mesh.SetTriangles(source.GetTriangles(piece.Sub), 0);
            return mesh;
        }

        private static string Stamp(string slug, int budget, List<Piece> pieces)
        {
            var hash = new Hash128();
            hash.Append(budget);
            var model = ModelDir + "/" + slug + "/" + slug + ".fbx";
            hash.Append(File.ReadAllBytes(model));
            hash.Append(Text(model + ".meta"));
            foreach (var source in ReducerSources) hash.Append(Text(source));
            foreach (var piece in pieces) hash.Append(piece.Material);
            return hash.ToString();
        }

        // Git may check a file out with either line ending; the stamp must not depend on which.
        private static string Text(string path) => File.ReadAllText(path).Replace("\r\n", "\n");
    }
}
