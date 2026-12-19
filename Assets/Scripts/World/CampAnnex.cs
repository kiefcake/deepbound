using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static class CampAnnex
    {
        public const float GapCentre = -30f, GapHalf = 24f, WallRadius = 17.5f, ArcFrom = -130f, ArcTo = 70f, ArcStep = 20f;
        public static readonly Vector3 Centre = Lobby.Origin + new Vector3(29.4f, 0f, -17f);
        public static readonly Vector3 LawnCentre = Lobby.Origin + new Vector3(33.5f, 0f, -19.5f);
        public const float LawnX = 11.5f, LawnZ = 9.5f;
        private const int TowerStepA = 2, TowerStepB = 8;
        public static readonly float[] TowerDegrees = { ArcFrom + TowerStepA * ArcStep, ArcFrom + TowerStepB * ArcStep };
        private static readonly Color Grass = new Color(0.21f, 0.34f, 0.14f);

        public static bool InGap(float degrees) => Mathf.Abs(Mathf.DeltaAngle(degrees, GapCentre)) <= GapHalf;

        public static void Build(Transform root, MeshKit.Batcher structure, MeshKit.Batcher dressing, Transform lights)
        {
            structure.Add(MeshKit.Cylinder(WallRadius + 0.8f, WallRadius + 0.8f, 0.4f, 48), Mat.Flagstone, Matrix4x4.Translate(Centre + Vector3.down * 0.41f));
            BuildWall(structure, dressing, lights);
            BuildLawn(root);
        }

        private static void BuildWall(MeshKit.Batcher s, MeshKit.Batcher d, Transform lights)
        {
            float wallHeight = Lobby.WallHeight, thick = Lobby.WallThick;
            float segLen = Mathf.Deg2Rad * ArcStep * (WallRadius + thick * 0.5f) * 1.04f;
            int i = 0;
            for (float deg = ArcFrom; deg <= ArcTo + 0.01f; deg += ArcStep, i++)
            {
                float a = deg * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var rot = Quaternion.LookRotation(dir);
                var mid = Centre + dir * (WallRadius + thick * 0.5f);
                s.AddBox(mid + Vector3.up * wallHeight * 0.5f, new Vector3(segLen, wallHeight, thick), Mat.StoneWall, rot);
                d.AddBox(mid - dir * (thick * 0.5f + 0.3f) + Vector3.up * (wallHeight - 0.9f), new Vector3(segLen, 0.3f, 0.6f), Mat.StoneWall, rot);
                if (i % 2 == 0) d.AddBox(mid + Vector3.up * (wallHeight + 0.55f), new Vector3(segLen * 0.55f, 1.1f, thick), Mat.StoneWall, rot);
                if (i % 2 == 1) d.AddBox(mid - dir * (thick * 0.5f + 0.5f) + Vector3.up * wallHeight * 0.35f, new Vector3(1f, wallHeight * 0.7f, 1f), Mat.StoneWall, rot);
                if (i % 2 == 1 && deg > ArcFrom + 1f && deg < ArcTo - 1f)
                    Props.WallTorch(lights, Centre + dir * (WallRadius - 0.05f) + Vector3.up * 3.4f, -dir, false, new Color(1f, 0.6f, 0.3f));
                if (i == TowerStepA || i == TowerStepB)
                    Lobby.AddTower(Centre + dir * (WallRadius + 0.6f), dir, s, d, lights, true);
                else if (i % 4 == 2)
                    Props.Banner(lights, Centre + dir * (WallRadius - 0.05f) + Vector3.up * 7.2f, -dir, i % 8 == 2 ? new Color(0.45f, 0.08f, 0.08f) : new Color(0.12f, 0.12f, 0.3f));
            }
        }

        private static void BuildLawn(Transform root)
        {
            var rng = new System.Random(88);
            var lawn = LawnMesh(LawnCentre, LawnX, LawnZ, 0.09f, rng, 56);
            var part = MeshKit.Part(root, "AnnexLawn", lawn, Mat.Cloth, Vector3.up * 0.012f);
            ArtLibrary.Tint(part.GetComponent<Renderer>(), Grass);
            for (int k = 0; k < 5; k++)
            {
                var at = LawnCentre + new Vector3((float)(rng.NextDouble() - 0.5) * 12f, 0f, (float)(rng.NextDouble() - 0.5) * 10f);
                var patch = MeshKit.Part(root, "AnnexMoss" + k, LawnMesh(at, 1.6f + (float)rng.NextDouble() * 1.6f, 1.3f + (float)rng.NextDouble() * 1.3f, 0.2f, rng, 20), Mat.Cloth, Vector3.up * 0.02f);
                ArtLibrary.Tint(patch.GetComponent<Renderer>(), Color.Lerp(new Color(0.1f, 0.2f, 0.08f), new Color(0.2f, 0.32f, 0.12f), (float)rng.NextDouble()));
            }
        }

        private static Mesh LawnMesh(Vector3 centre, float radiusX, float radiusZ, float wobble, System.Random rng, int rim)
        {
            var verts = new Vector3[rim + 1];
            var uvs = new Vector2[rim + 1];
            var tris = new int[rim * 3];
            uvs[0] = Vector2.zero;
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
            for (int i = 0; i < verts.Length; i++) verts[i] += centre;
            var mesh = new Mesh { name = "annexLawn", vertices = verts, uv = uvs, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
