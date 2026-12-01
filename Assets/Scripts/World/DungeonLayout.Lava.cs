using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonLayout
    {
        public const float LavaFloor = 0.55f, LavaSurface = 0.28f, LavaRim = 2.4f, LavaBridge = 3.2f, LavaRoomChance = 0.7f;
        public const float LavaIsleMin = 2.4f, LavaIsleMax = 3.4f;

        public static bool Molten(int depth) => !DungeonDirector.InPit && !DungeonDirector.InTutorial && (depth == 5 || depth == 7);

        private static void ShapeLavafield(Room room, System.Random rng)
        {
            room.Size = new Vector2(Mathf.Max(room.Size.x, 24f), Mathf.Max(room.Size.y, 24f));
            room.Height = 9f;
            var c = room.Center;
            room.Low = new Rect(c.x - room.Size.x / 2f + LavaRim, c.z - room.Size.y / 2f + LavaRim, room.Size.x - LavaRim * 2f, room.Size.y - LavaRim * 2f);
            float isle = Mathf.Min(room.Size.x, room.Size.y) * 0.3f;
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

            int isles = 2 + rng.Next(3);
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

        public static bool InLavaPool(Room room, Vector3 p) =>
            room != null && room.Feature == RoomFeature.Lavafield && !OnRock(room, p) && p.y < room.Center.y - 0.15f;
    }
}
