using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        public const float SinkholeDepth = 10f;

        private static void BuildSinkholeFloor(DungeonLayout.Room room, MeshKit.Batcher b, MeshKit.Batcher dressing, Transform lights)
        {
            var c = room.Center;
            var pit = room.Pit;
            float fullW = room.Size.x + WallThickness * 2f, fullD = room.Size.y + WallThickness * 2f;
            float minX = c.x - fullW / 2f, maxX = c.x + fullW / 2f, minZ = c.z - fullD / 2f, maxZ = c.z + fullD / 2f;
            float y = -FloorThickness / 2f;

            void Slab(float x0, float x1, float z0, float z1)
            {
                if (x1 - x0 < 0.05f || z1 - z0 < 0.05f) return;
                b.AddBox(new Vector3((x0 + x1) / 2f, y, (z0 + z1) / 2f), new Vector3(x1 - x0, FloorThickness, z1 - z0), Mat.Flagstone);
            }
            Slab(minX, maxX, minZ, pit.yMin);
            Slab(minX, maxX, pit.yMax, maxZ);
            Slab(minX, pit.xMin, pit.yMin, pit.yMax);
            Slab(pit.xMax, maxX, pit.yMin, pit.yMax);

            b.AddBox(new Vector3(pit.center.x, -SinkholeDepth / 2f, pit.yMin - 0.3f), new Vector3(pit.width, SinkholeDepth, 0.6f), Mat.Rubble);
            b.AddBox(new Vector3(pit.center.x, -SinkholeDepth / 2f, pit.yMax + 0.3f), new Vector3(pit.width, SinkholeDepth, 0.6f), Mat.Rubble);
            b.AddBox(new Vector3(pit.xMin - 0.3f, -SinkholeDepth / 2f, pit.center.y), new Vector3(0.6f, SinkholeDepth, pit.height), Mat.Rubble);
            b.AddBox(new Vector3(pit.xMax + 0.3f, -SinkholeDepth / 2f, pit.center.y), new Vector3(0.6f, SinkholeDepth, pit.height), Mat.Rubble);
            b.AddBox(new Vector3(pit.center.x, -SinkholeDepth - 0.2f, pit.center.y), new Vector3(pit.width, 0.4f, pit.height), Mat.Rubble);

            var rng = new System.Random(room.Id * 6113 + 29);
            for (int i = 0; i < 24; i++)
            {
                var at = new Vector3(Mathf.Lerp(pit.xMin + 0.5f, pit.xMax - 0.5f, (float)rng.NextDouble()), -SinkholeDepth, Mathf.Lerp(pit.yMin + 0.5f, pit.yMax - 0.5f, (float)rng.NextDouble()));
                float s = 0.3f + (float)rng.NextDouble() * 0.7f;
                dressing.AddBox(at + Vector3.up * s * 0.3f, new Vector3(s, s * 0.6f, s), Mat.Rubble, Quaternion.Euler(0f, (float)rng.NextDouble() * 90f, (float)rng.NextDouble() * 20f));
            }
            foreach (float z in new[] { pit.yMin, pit.yMax })
                dressing.AddBox(new Vector3(pit.center.x, 0.06f, z), new Vector3(pit.width + 0.35f, 0.12f, 0.35f), Mat.StoneWall);
            foreach (float x in new[] { pit.xMin, pit.xMax })
                dressing.AddBox(new Vector3(x, 0.06f, pit.center.y), new Vector3(0.35f, 0.12f, pit.height + 0.35f), Mat.StoneWall);

            foreach (var (height, range, power) in new[] { (-SinkholeDepth + 1.2f, 12f, 2.6f), (-SinkholeDepth * 0.45f, 9f, 1.1f), (-2.2f, 5f, 0.9f) })
            {
                var glow = new GameObject("SinkholeGlow").AddComponent<Light>();
                glow.transform.SetParent(lights, false);
                glow.transform.position = new Vector3(pit.center.x, height, pit.center.y);
                glow.type = LightType.Point;
                glow.color = Color.Lerp(theme.TorchColor, new Color(0.55f, 0.6f, 0.75f), 0.35f);
                glow.range = range;
                glow.intensity = power;
                glow.shadows = LightShadows.None;
            }
        }
    }
}
