using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    // A paved walk from the central road to Aldric's shrine, with a planted bed on either side.
    public static class ShrineWalk
    {
        private const float Width = 2f;
        private static readonly Vector3 NorthBed = new Vector3(11.8f, 0f, -1.9f), SouthBed = new Vector3(11.6f, 0f, -9.3f);
        private static readonly Vector2 NorthSize = new Vector2(5.2f, 1.9f), SouthSize = new Vector2(5.4f, 2.7f);
        public static readonly Vector3 TreeAt = new Vector3(10.2f, 0f, -9.7f);

        public static void Build(Transform root, MeshKit.Batcher solid)
        {
            var walk = new GameObject("ShrineWalk").transform;
            walk.SetParent(root, false);
            walk.position = Lobby.Origin;
            var decor = new MeshKit.Batcher();
            var rng = new System.Random(63);
            float R(float lo, float hi) => lo + (float)rng.NextDouble() * (hi - lo);

            Pave(decor, R);
            Bed(walk, decor, NorthBed, NorthSize, 40, 9, rng, R);
            Bed(walk, decor, SouthBed, SouthSize, 80, 13, rng, R);
            decor.Build(walk, "ShrineWalkDecor", collide: false);

            float z = Lobby.ShrineSpot.z - Lobby.Origin.z;
            CampGreen.Bench(solid, Lobby.Origin + new Vector3(11.8f, 0f, z + Width * 0.5f + 0.55f), Quaternion.identity);
            CampGreen.Bench(solid, Lobby.Origin + new Vector3(14.4f, 0f, z - Width * 0.5f - 0.55f), Quaternion.Euler(0f, 180f, 0f));
            foreach (float x in new[] { 7.6f, 16.8f })
                foreach (float side in new[] { -1f, 1f })
                    CampGreen.GardenLantern(root, solid, Lobby.Origin + new Vector3(x, 0f, z + side * (Width * 0.5f + 0.35f)));
        }

        private static void Pave(MeshKit.Batcher d, System.Func<float, float, float> r)
        {
            float z = Lobby.ShrineSpot.z - Lobby.Origin.z, end = Lobby.ShrineSpot.x - Lobby.Origin.x - 1.75f;
            const float slab = 0.98f;
            int row = 0;
            for (float x = 3.35f; x < end - 0.3f; x += slab, row++)
            {
                float split = row % 2 == 0 ? 0.62f : 0.38f, length = Mathf.Min(slab, end - x);
                foreach (var (from, to) in new[] { (0f, split), (split, 1f) })
                {
                    var tint = Color.Lerp(new Color(0.62f, 0.6f, 0.56f), new Color(0.82f, 0.79f, 0.72f), r(0f, 1f));
                    var at = new Vector3(x + length * 0.5f, 0.02f, z + (Mathf.Lerp(from, to, 0.5f) - 0.5f) * Width);
                    d.AddBox(at, new Vector3(length - 0.05f, 0.05f, (to - from) * Width - 0.05f), Mat.StoneWall, tint, Quaternion.Euler(0f, r(-1.2f, 1.2f), 0f));
                }
            }
        }

        private static void Bed(Transform walk, MeshKit.Batcher d, Vector3 c, Vector2 size, int tufts, int blooms, System.Random rng, System.Func<float, float, float> r)
        {
            CampGreen.Lawn(walk, "ShrineLawn", c + Vector3.up * 0.012f, size.x, size.y, 0.05f, CampGreen.Grass, rng);
            Vector3 Spot(float reach)
            {
                float a = r(0f, 6.28f), k = Mathf.Sqrt(r(0.05f, 1f)) * reach;
                return c + new Vector3(Mathf.Cos(a) * size.x * k, 0f, Mathf.Sin(a) * size.y * k);
            }
            for (int i = 0; i < tufts; i++) CampGreen.Tuft(d, Spot(0.88f), r);
            for (int i = 0; i < blooms; i++)
            {
                var at = Spot(0.78f);
                if ((at - TreeAt).sqrMagnitude > 1f) CampGreen.Flowers(d, at, i, r);
            }

            var stone = MeshKit.Ball(0.5f, 8, 6);
            int kerb = Mathf.RoundToInt((size.x + size.y) * Mathf.PI / 0.62f);
            for (int i = 0; i < kerb; i++)
            {
                float a = i * Mathf.PI * 2f / kerb;
                var at = c + new Vector3(Mathf.Cos(a) * size.x, 0f, Mathf.Sin(a) * size.y);
                var tint = Color.Lerp(new Color(0.5f, 0.49f, 0.47f), new Color(0.72f, 0.7f, 0.66f), r(0f, 1f));
                var along = new Vector3(-Mathf.Sin(a) * size.x, 0f, Mathf.Cos(a) * size.y);
                var rot = Quaternion.LookRotation(along) * Quaternion.Euler(r(-5f, 5f), r(-14f, 14f), r(-5f, 5f));
                d.Add(stone, CampGreen.Tinted(Mat.StoneWall, tint), Matrix4x4.TRS(at + Vector3.up * 0.05f, rot, new Vector3(r(0.24f, 0.34f), r(0.2f, 0.28f), r(0.5f, 0.68f))));
            }
        }
    }
}
