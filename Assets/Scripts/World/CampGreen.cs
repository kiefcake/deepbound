using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static class CampGreen
    {
        public static readonly Color Moss = new Color(0.16f, 0.3f, 0.12f), Grass = new Color(0.21f, 0.34f, 0.14f);
        private static readonly Color[] Petals = { new Color(0.95f, 0.94f, 0.88f), new Color(0.7f, 0.58f, 0.92f), new Color(0.96f, 0.62f, 0.72f), new Color(0.96f, 0.84f, 0.32f) };
        private static readonly Color BenchWood = new Color(0.36f, 0.27f, 0.19f);

        public static string Tinted(string material, Color c) => material + "#" + ColorUtility.ToHtmlStringRGB(c);

        public static void Lawn(Transform parent, string name, Vector3 centre, float radiusX, float radiusZ, float wobble, Color tint, System.Random rng, int rim = 56)
        {
            var lawn = MeshKit.Part(parent, name, LawnMesh(radiusX, radiusZ, wobble, rng, rim), Mat.Cloth, centre);
            ArtLibrary.Tint(lawn.GetComponent<Renderer>(), tint);
        }

        private static Mesh LawnMesh(float radiusX, float radiusZ, float wobble, System.Random rng, int rim)
        {
            var verts = new Vector3[rim + 1];
            var uvs = new Vector2[rim + 1];
            var tris = new int[rim * 3];
            float phaseA = (float)rng.NextDouble() * 6.28f, phaseB = (float)rng.NextDouble() * 6.28f;
            for (int i = 0; i < rim; i++)
            {
                float a = i * Mathf.PI * 2f / rim;
                float w = 1f + wobble * Mathf.Sin(a * 3f + phaseA) + wobble * 0.6f * Mathf.Sin(a * 5f + phaseB);
                verts[i + 1] = new Vector3(Mathf.Cos(a) * radiusX * w, 0f, Mathf.Sin(a) * radiusZ * w);
                uvs[i + 1] = new Vector2(verts[i + 1].x, verts[i + 1].z) * 0.5f;
                tris[i * 3] = 0;
                tris[i * 3 + 1] = (i + 1) % rim + 1;
                tris[i * 3 + 2] = i + 1;
            }
            var mesh = new Mesh { name = "campLawn", vertices = verts, uv = uvs, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // A small wild patch: a ragged lawn, taller growth toward its edge, a few flowers and two mossy stones.
        public static void Verge(Transform parent, MeshKit.Batcher d, Vector3 centre, float radius, System.Random rng)
        {
            float R(float lo, float hi) => lo + (float)rng.NextDouble() * (hi - lo);
            Vector3 Spot(float from, float to)
            {
                float a = R(0f, 6.28f), reach = radius * R(from, to);
                return centre + new Vector3(Mathf.Cos(a) * reach, 0f, Mathf.Sin(a) * reach);
            }
            Lawn(parent, "Verge", centre + Vector3.up * 0.012f, radius, radius * 0.85f, 0.09f, Grass, rng);
            for (int i = 0; i < 34; i++) Tuft(d, Spot(0.15f, 0.82f), R);
            for (int i = 0; i < 5; i++) Fern(d, Spot(0.5f, 0.78f), R);
            for (int i = 0; i < 4; i++) Flowers(d, Spot(0.3f, 0.68f), i, R);
            var stone = MeshKit.Ball(0.5f, 8, 6);
            for (int i = 0; i < 2; i++)
            {
                var at = Spot(0.45f, 0.7f);
                float size = R(0.5f, 0.85f);
                var turn = Quaternion.Euler(R(-6f, 6f), R(0f, 360f), R(-6f, 6f));
                d.Add(stone, Tinted(Mat.StoneWall, new Color(0.5f, 0.49f, 0.47f)), Matrix4x4.TRS(at + Vector3.up * (0.16f * size), turn, new Vector3(1.1f, 0.62f, 0.85f) * size));
                d.Add(stone, Tinted(Mat.Cloth, Moss), Matrix4x4.TRS(at + Vector3.up * (0.35f * size), turn, new Vector3(0.75f, 0.3f, 0.6f) * size));
            }
        }

        public static void Tuft(MeshKit.Batcher d, Vector3 at, System.Func<float, float, float> r)
        {
            var tint = Color.Lerp(new Color(0.18f, 0.32f, 0.1f), new Color(0.32f, 0.44f, 0.16f), r(0f, 1f));
            d.Add(MeshKit.Cylinder(0.026f, 0.002f, 1f, 4), Tinted(Mat.Cloth, tint), Matrix4x4.TRS(at, Quaternion.Euler(r(-14f, 14f), r(0f, 360f), r(-14f, 14f)), new Vector3(1f, r(0.16f, 0.34f), 1f)));
        }

        public static void Flowers(MeshKit.Batcher d, Vector3 at, int colour, System.Func<float, float, float> r)
        {
            var stem = MeshKit.Cylinder(0.008f, 0.006f, 1f, 4);
            var head = MeshKit.Ball(0.5f, 6, 4);
            string leaf = Tinted(Mat.Cloth, new Color(0.22f, 0.36f, 0.14f)), petal = Tinted(Mat.Cloth, Petals[colour % Petals.Length]);
            int n = 4 + (int)r(0f, 4f);
            for (int k = 0; k < n; k++)
            {
                var foot = at + new Vector3(r(-0.45f, 0.45f), 0f, r(-0.45f, 0.45f));
                float h = r(0.22f, 0.46f), size = r(0.07f, 0.11f);
                var rot = Quaternion.Euler(r(-8f, 8f), 0f, r(-8f, 8f));
                d.Add(stem, leaf, Matrix4x4.TRS(foot, rot, new Vector3(1f, h, 1f)));
                d.Add(head, petal, Matrix4x4.TRS(foot + rot * Vector3.up * h, Quaternion.identity, new Vector3(size, size * 0.7f, size)));
            }
        }

        public static void Fern(MeshKit.Batcher d, Vector3 at, System.Func<float, float, float> r)
        {
            var frond = MeshKit.Box(new Vector3(0.07f, 0.012f, 0.6f));
            for (int k = 0; k < 7; k++)
            {
                var rot = Quaternion.Euler(0f, k * 51f + r(-12f, 12f), 0f) * Quaternion.Euler(-34f, 0f, 0f);
                var tint = Color.Lerp(new Color(0.12f, 0.28f, 0.1f), new Color(0.22f, 0.4f, 0.14f), r(0f, 1f));
                d.Add(frond, Tinted(Mat.Cloth, tint), Matrix4x4.TRS(at + Vector3.up * 0.14f + rot * Vector3.forward * 0.26f, rot, Vector3.one));
            }
        }

        // The sitter faces the turn's back: the backrest stands on its forward side.
        public static void Bench(MeshKit.Batcher d, Vector3 at, Quaternion turn)
        {
            void Board(Vector3 offset, Vector3 size, float shade) => d.AddBox(at + turn * offset, size, Mat.Wood, BenchWood * shade, turn);
            Board(new Vector3(0f, 0.46f, 0f), new Vector3(1.8f, 0.07f, 0.5f), 1f);
            Board(new Vector3(0f, 0.9f, 0.23f), new Vector3(1.8f, 0.4f, 0.06f), 0.9f);
            Board(new Vector3(0f, 0.62f, 0.23f), new Vector3(1.8f, 0.2f, 0.05f), 0.85f);
            foreach (float x in new[] { -0.8f, 0.8f })
            {
                Board(new Vector3(x, 0.22f, -0.15f), new Vector3(0.08f, 0.44f, 0.08f), 0.7f);
                Board(new Vector3(x, 0.4f, 0.23f), new Vector3(0.08f, 0.8f, 0.08f), 0.7f);
                Board(new Vector3(x, 0.56f, 0.05f), new Vector3(0.07f, 0.07f, 0.5f), 0.7f);
            }
        }

        public static void GardenLantern(Transform parent, MeshKit.Batcher d, Vector3 at)
        {
            d.Add(MeshKit.Cylinder(0.16f, 0.12f, 1.2f, 8), Tinted(Mat.StoneWall, new Color(0.6f, 0.58f, 0.54f)), Matrix4x4.Translate(at));
            d.AddBox(at + Vector3.up * 1.28f, new Vector3(0.3f, 0.06f, 0.3f), Mat.StoneWall);
            d.AddBox(at + Vector3.up * 1.6f, new Vector3(0.28f, 0.05f, 0.28f), Mat.StoneWall);
            var pane = MeshKit.Part(parent, "GardenLantern", MeshKit.Box(new Vector3(0.18f, 0.24f, 0.18f)), Mat.Glow, at + Vector3.up * 1.43f).GetComponent<Renderer>();
            pane.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ArtLibrary.SetGlow(pane, new Color(1f, 0.62f, 0.28f) * 0.55f);
            PointLight(parent, "GardenLanternLight", at + Vector3.up * 1.4f, new Color(1f, 0.7f, 0.4f), 8f, 1.5f);
        }

        public static void PointLight(Transform parent, string name, Vector3 at, Color color, float range, float intensity)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.localPosition = at;
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
        }
    }
}
