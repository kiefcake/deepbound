using UnityEngine;

namespace Deepbound.World
{
    public enum LavaShape : byte { Pool, River, Caldera }

    public partial class DungeonLayout
    {
        public const float LavaFloor = 0.55f, LavaSurface = 0.28f, LavaRim = 2.4f, LavaBridge = 3.2f, LavaRoomChance = 0.7f;
        public const float LavaIsleMin = 2.4f, LavaIsleMax = 3.4f;

        public static bool Molten(int depth) => !DungeonDirector.InPit && !DungeonDirector.InTutorial && (depth == 5 || depth == 7);

        public const float RiverWidth = 6.4f, CalderaShare = 0.5f;

        private static void ShapeLavafield(Room room, System.Random rng)
        {
            room.Size = new Vector2(Mathf.Max(room.Size.x, 24f), Mathf.Max(room.Size.y, 24f));
            room.Height = 9f;
            room.Lava = (LavaShape)rng.Next(3);
            if (room.Lava == LavaShape.River)
            {
                ShapeLavaRiver(room, rng);
                return;
            }
            var c = room.Center;
            room.Low = new Rect(c.x - room.Size.x / 2f + LavaRim, c.z - room.Size.y / 2f + LavaRim, room.Size.x - LavaRim * 2f, room.Size.y - LavaRim * 2f);
            float isle = Mathf.Min(room.Size.x, room.Size.y) * (room.Lava == LavaShape.Caldera ? CalderaShare : 0.3f);
            room.Rocks.Add(new Rect(c.x - isle / 2f, c.z - isle / 2f, isle, isle));

            int doors = 0;
            for (int side = 0; side < 4; side++) if (room.Doors[side]) doors++;
            int extra = doors < 3 ? rng.Next(4) : -1;
            for (int side = 0; side < 4; side++)
            {
                if (!room.Doors[side] && side != extra) continue;
                var d = Dir[side];
                float reach = (d.x != 0 ? room.Size.x : room.Size.y) / 2f;
                room.Rocks.Add(Strip(new Vector2(c.x, c.z), new Vector2(c.x + d.x * reach, c.z + d.y * reach), LavaBridge));
            }

            int isles = room.Lava == LavaShape.Caldera ? 1 + rng.Next(2) : 2 + rng.Next(3);
            for (int i = 0, tries = 0; i < isles && tries < 40; tries++)
            {
                float s = Mathf.Lerp(LavaIsleMin, LavaIsleMax, (float)rng.NextDouble());
                float x = Mathf.Lerp(room.Low.xMin + s, room.Low.xMax - s, (float)rng.NextDouble());
                float z = Mathf.Lerp(room.Low.yMin + s, room.Low.yMax - s, (float)rng.NextDouble());
                var r = new Rect(x - s / 2f, z - s / 2f, s, s);
                var grown = new Rect(r.x - 1.6f, r.y - 1.6f, r.width + 3.2f, r.height + 3.2f);
                if (room.Rocks.Exists(o => o.Overlaps(grown))) continue;
                room.Rocks.Add(r);
                room.FeatureSpots.Add(new Vector3(x, 0f, z));
                i++;
            }
        }

        private static void ShapeLavaRiver(Room room, System.Random rng)
        {
            var c = room.Center;
            int alongXDoors = (room.Doors[1] ? 1 : 0) + (room.Doors[3] ? 1 : 0);
            int alongZDoors = (room.Doors[0] ? 1 : 0) + (room.Doors[2] ? 1 : 0);
            bool flowsX = alongXDoors <= alongZDoors;
            float length = (flowsX ? room.Size.x : room.Size.y) - 0.4f;
            room.Low = flowsX
                ? new Rect(c.x - length / 2f, c.z - RiverWidth / 2f, length, RiverWidth)
                : new Rect(c.x - RiverWidth / 2f, c.z - length / 2f, RiverWidth, length);
            for (int side = 0; side < 4; side++)
            {
                if (!room.Doors[side]) continue;
                var d = Dir[side];
                bool onFlow = flowsX ? d.x != 0 : d.y != 0;
                if (!onFlow) continue;
                float half = (flowsX ? room.Size.x : room.Size.y) / 2f;
                var mouth = new Vector2(c.x + d.x * half, c.z + d.y * half);
                var inner = new Vector2(c.x + d.x * (half - 3.6f), c.z + d.y * (half - 3.6f));
                room.Rocks.Add(flowsX
                    ? Rect.MinMaxRect(Mathf.Min(mouth.x, inner.x), room.Low.yMin - 0.1f, Mathf.Max(mouth.x, inner.x), room.Low.yMax + 0.1f)
                    : Rect.MinMaxRect(room.Low.xMin - 0.1f, Mathf.Min(mouth.y, inner.y), room.Low.xMax + 0.1f, Mathf.Max(mouth.y, inner.y)));
            }
            int bridges = 2 + rng.Next(2);
            for (int i = 0; i < bridges; i++)
            {
                float t = Mathf.Lerp(-0.32f, 0.32f, bridges == 1 ? 0.5f : i / (bridges - 1f)) * length + ((float)rng.NextDouble() - 0.5f) * 1.5f;
                var at = flowsX ? new Vector2(c.x + t, c.z) : new Vector2(c.x, c.z + t);
                room.Rocks.Add(flowsX
                    ? new Rect(at.x - LavaBridge / 2f, room.Low.yMin - 0.1f, LavaBridge, RiverWidth + 0.2f)
                    : new Rect(room.Low.xMin - 0.1f, at.y - LavaBridge / 2f, RiverWidth + 0.2f, LavaBridge));
            }
            for (int i = 0, tries = 0; i < 2 && tries < 30; tries++)
            {
                float s = LavaIsleMin * 0.8f;
                float t = ((float)rng.NextDouble() - 0.5f) * (length - 4f);
                var at = flowsX ? new Vector2(c.x + t, c.z) : new Vector2(c.x, c.z + t);
                var r = new Rect(at.x - s / 2f, at.y - s / 2f, s, s);
                var grown = new Rect(r.x - 1.4f, r.y - 1.4f, r.width + 2.8f, r.height + 2.8f);
                if (room.Rocks.Exists(o => o.Overlaps(grown))) continue;
                room.Rocks.Add(r);
                room.FeatureSpots.Add(new Vector3(at.x, 0f, at.y));
                i++;
            }
        }

        private static Rect Strip(Vector2 a, Vector2 b, float width) =>
            Mathf.Abs(a.x - b.x) > Mathf.Abs(a.y - b.y)
                ? new Rect(Mathf.Min(a.x, b.x), a.y - width / 2f, Mathf.Abs(a.x - b.x), width)
                : new Rect(a.x - width / 2f, Mathf.Min(a.y, b.y), width, Mathf.Abs(a.y - b.y));

        public static bool OnRock(Room room, Vector3 p)
        {
            var q = new Vector2(p.x, p.z);
            if (!room.Low.Contains(q)) return true;
            foreach (var r in room.Rocks) if (r.Contains(q)) return true;
            return false;
        }

        // Covers the bed and the crust plates floating on it, and stops short of the rock tops and banks, which stay walkable.
        public static Bounds LavaBed(Room room) =>
            new Bounds(new Vector3(room.Low.center.x, room.Center.y - 0.5f, room.Low.center.y), new Vector3(room.Low.width, 0.7f, room.Low.height));

        public static bool InLavaPool(Room room, Vector3 p) =>
            room != null && room.Feature == RoomFeature.Lavafield && !OnRock(room, p) && p.y < room.Center.y - 0.15f;
    }
}
