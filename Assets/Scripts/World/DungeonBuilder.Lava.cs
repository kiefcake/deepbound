using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        public static readonly Color LavaHeat = new Color(0.36f, 0.07f, 0.005f), LavaBody = new Color(0.3f, 0.04f, 0.01f), RockTop = new Color(0.72f, 0.62f, 0.56f), LavaGlow = new Color(1f, 0.36f, 0.07f), Basalt = new Color(0.16f, 0.12f, 0.11f), Hellfire = new Color(1f, 0.32f, 0.08f);

        private static void BuildLavaFloor(DungeonLayout.Room room, MeshKit.Batcher b, MeshKit.Batcher dressing, System.Random rng)
        {
            var c = room.Center;
            var low = room.Low;
            float depth = DungeonLayout.LavaFloor;
            float fullW = room.Size.x + WallThickness * 2f, fullD = room.Size.y + WallThickness * 2f;
            float minX = c.x - fullW / 2f, maxX = c.x + fullW / 2f, minZ = c.z - fullD / 2f, maxZ = c.z + fullD / 2f;

            void Slab(float x0, float x1, float z0, float z1, float top, string mat)
            {
                if (x1 - x0 < 0.05f || z1 - z0 < 0.05f) return;
                b.AddBox(new Vector3((x0 + x1) / 2f, top - FloorThickness / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, FloorThickness, z1 - z0), mat);
            }
            Slab(minX, maxX, minZ, low.yMin, 0f, Mat.Flagstone);
            Slab(minX, maxX, low.yMax, maxZ, 0f, Mat.Flagstone);
            Slab(minX, low.xMin, low.yMin, low.yMax, 0f, Mat.Flagstone);
            Slab(low.xMax, maxX, low.yMin, low.yMax, 0f, Mat.Flagstone);
            Slab(low.xMin, low.xMax, low.yMin, low.yMax, -depth, Mat.Rubble);

            foreach (var r in room.Rocks)
            {
                var rect = Rect.MinMaxRect(Mathf.Max(r.xMin, low.xMin), Mathf.Max(r.yMin, low.yMin), Mathf.Min(r.xMax, low.xMax), Mathf.Min(r.yMax, low.yMax));
                if (rect.width <= 0.05f || rect.height <= 0.05f) continue;
                b.AddBox(new Vector3(rect.center.x, -depth / 2f - 0.02f, rect.center.y), new Vector3(rect.width, depth, rect.height), Mat.StoneWall, Basalt);
                b.AddBox(new Vector3(rect.center.x, -0.04f, rect.center.y), new Vector3(rect.width - 0.06f, 0.08f, rect.height - 0.06f), Mat.Flagstone, RockTop);
                RockEdges(rect, depth, dressing, rng);
            }
        }

        private static void RockEdges(Rect r, float depth, MeshKit.Batcher b, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            void Edge(Vector3 a, Vector3 e, Vector3 outward)
            {
                float len = Vector3.Distance(a, e);
                for (float t = 0.4f; t < len - 0.2f; t += 0.7f + R() * 0.6f)
                {
                    var p = Vector3.Lerp(a, e, t / len) + outward * (0.1f + R() * 0.2f);
                    float s = 0.35f + R() * 0.4f;
                    b.AddBox(new Vector3(p.x, -depth * 0.55f, p.z), new Vector3(s, depth * (0.6f + R() * 0.5f), s * (0.7f + R() * 0.5f)), Mat.Rubble, Basalt, Quaternion.Euler(R() * 18f, R() * 90f, R() * 18f));
                }
            }
            Edge(new Vector3(r.xMin, 0f, r.yMin), new Vector3(r.xMax, 0f, r.yMin), Vector3.back);
            Edge(new Vector3(r.xMin, 0f, r.yMax), new Vector3(r.xMax, 0f, r.yMax), Vector3.forward);
            Edge(new Vector3(r.xMin, 0f, r.yMin), new Vector3(r.xMin, 0f, r.yMax), Vector3.left);
            Edge(new Vector3(r.xMax, 0f, r.yMin), new Vector3(r.xMax, 0f, r.yMax), Vector3.right);
        }

        private static void DressLava(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            var low = room.Low;
            float surface = -DungeonLayout.LavaSurface;
            float R() => (float)rng.NextDouble();

            var sheet = MeshKit.Part(lights, "LavaSheet", MeshKit.Box(new Vector3(low.width, 0.02f, low.height)), Mat.Glow, new Vector3(low.center.x, surface, low.center.y));
            var sheetRenderer = sheet.GetComponent<Renderer>();
            ArtLibrary.Tint(sheetRenderer, LavaBody);
            ArtLibrary.SetGlow(sheetRenderer, LavaHeat);
            sheetRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            int plates = Mathf.RoundToInt(low.width * low.height / 0.8f);
            for (int i = 0; i < plates; i++)
            {
                var p = new Vector3(Mathf.Lerp(low.xMin + 0.4f, low.xMax - 0.4f, R()), 0f, Mathf.Lerp(low.yMin + 0.4f, low.yMax - 0.4f, R()));
                if (DungeonLayout.OnRock(room, p)) continue;
                float s = 0.4f + R() * 1.1f;
                b.AddBox(new Vector3(p.x, surface + 0.01f + R() * 0.03f, p.z), new Vector3(s, 0.05f, s * (0.5f + R() * 0.6f)), Mat.Rubble, Color.Lerp(new Color(0.08f, 0.04f, 0.03f), new Color(0.3f, 0.08f, 0.03f), R() * R()), Quaternion.Euler(0f, R() * 180f, 0f));
            }

            var heat = new GameObject("LavaHeat").transform;
            heat.SetParent(lights, false);
            heat.position = new Vector3(low.center.x, surface, low.center.y);
            foreach (var (sx, sz) in new[] { (0.28f, 0.28f), (-0.28f, -0.28f), (0.28f, -0.28f) })
            {
                var l = new GameObject("LavaLight").AddComponent<Light>();
                l.transform.SetParent(heat, false);
                l.transform.localPosition = new Vector3(sx * low.width, 0.7f, sz * low.height);
                l.type = LightType.Point; l.color = LavaGlow; l.range = 11f; l.intensity = 2f; l.shadows = LightShadows.None;
            }
            heat.gameObject.AddComponent<LavaBubbles>().Radius = Mathf.Min(low.width, low.height) * 0.5f;

            foreach (var spot in room.FeatureSpots) Props.Brazier(lights, spot, Hellfire, false);
            for (int i = 0; i < 4; i++)
                HangChain(b, new Vector3(Mathf.Lerp(low.xMin, low.xMax, R()), room.Height, Mathf.Lerp(low.yMin, low.yMax, R())), 2.5f + R() * 3f, rng);
            WallSpikes(room, b, rng);
            foreach (var spot in room.FeatureSpots)
                if (R() < 0.5f) Props.BonePile(b, spot + new Vector3(0.9f, 0f, 0.6f), rng);
            DressRoomCorners(room, b, rng);
        }

        private static void HangChain(MeshKit.Batcher b, Vector3 top, float length, System.Random rng)
        {
            const float link = 0.16f;
            for (int i = 0; i * link < length; i++)
            {
                var p = top + Vector3.down * (i * link + link / 2f);
                b.AddBox(p, new Vector3(i % 2 == 0 ? 0.1f : 0.03f, link * 1.1f, i % 2 == 0 ? 0.03f : 0.1f), Mat.Steel, new Color(0.25f, 0.2f, 0.18f));
            }
            var hook = top + Vector3.down * length;
            b.Add(MeshKit.Lathe("hellHook", new[] { new Vector2(0.05f, 0f), new Vector2(0f, -0.35f) }, 5), Mat.Steel, Matrix4x4.Translate(hook));
        }

        private static void WallSpikes(DungeonLayout.Room room, MeshKit.Batcher b, System.Random rng)
        {
            for (int side = 0; side < 4; side++)
            {
                var d = DungeonLayout.Dir[side];
                var outward = new Vector3(d.x, 0f, d.y);
                bool alongX = side == 0 || side == 2;
                float len = alongX ? room.Size.x : room.Size.y, half = (alongX ? room.Size.y : room.Size.x) / 2f;
                for (float t = -len / 2f + 1.5f; t < len / 2f - 1.5f; t += 1.1f + (float)rng.NextDouble() * 1.4f)
                {
                    if (room.Doors[side] && Mathf.Abs(t) < DungeonLayout.CorridorWidth / 2f + 1f) continue;
                    var at = room.Center + outward * (half - 0.05f) + (alongX ? new Vector3(t, 0f, 0f) : new Vector3(0f, 0f, t)) + Vector3.up * (2.6f + (float)rng.NextDouble() * 1.5f);
                    b.Add(MeshKit.Lathe("hellSpike", new[] { new Vector2(0.09f, 0f), new Vector2(0f, 0.7f) }, 5), Mat.Bone, Matrix4x4.TRS(at, Quaternion.FromToRotation(Vector3.up, -outward) * Quaternion.Euler(0f, 0f, ((float)rng.NextDouble() - 0.5f) * 30f), Vector3.one));
                }
            }
        }
    }
}
