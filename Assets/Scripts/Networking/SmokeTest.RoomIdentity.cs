using System.Collections.Generic;
using System.Linq;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private static readonly RoomFeature[] ShapedRooms =
        {
            RoomFeature.GreatHall, RoomFeature.Crypt, RoomFeature.Ritual, RoomFeature.Pyre, RoomFeature.Lightless,
            RoomFeature.Terrace, RoomFeature.Rampart, RoomFeature.Proving, RoomFeature.Mirror, RoomFeature.Armoury,
            RoomFeature.Crucible, RoomFeature.Treasury, RoomFeature.Beggar, RoomFeature.Draught, RoomFeature.SunkenCourt, RoomFeature.Cistern,
            RoomFeature.Pendulums, RoomFeature.Mezzanine, RoomFeature.Sinkhole, RoomFeature.Chasm,
        };

        private void CheckRoomShapes()
        {
            const int floors = 80;
            var seen = new Dictionary<RoomFeature, int>();
            int bad = 0;
            string why = "";
            void Bad(string what, DungeonLayout.Room room, int seed) { bad++; if (why.Length == 0) why = what + " in " + room.Feature + " (seed " + seed + ")"; }
            for (int i = 1; i <= floors; i++)
            {
                int seed = i * 3571;
                var layout = DungeonLayout.Generate(seed, i % 10);
                var again = DungeonLayout.Generate(seed, i % 10);
                for (int n = 0; n < layout.Rooms.Count; n++)
                {
                    var room = layout.Rooms[n];
                    if (!ShapedRooms.Contains(room.Feature)) continue;
                    seen[room.Feature] = seen.TryGetValue(room.Feature, out int count) ? count + 1 : 1;
                    if (!SameStone(room, again.Rooms[n])) Bad("a second build differs", room, seed);
                    if (room.EnemySpawns.Any(p => DungeonLayout.Blocked(room, p, 0.5f))) Bad("an enemy spawns in stone", room, seed);
                    if (room.FeatureSpots.Any(p => DungeonLayout.Blocked(room, p, 0.3f))) Bad("a fixture stands in stone", room, seed);
                    if (!FloorJoined(room)) Bad("part of the floor is walled off", room, seed);
                }
            }
            string counts = string.Join(", ", ShapedRooms.Select(f => f + " " + (seen.TryGetValue(f, out int count) ? count : 0)));
            Log("room shapes", $"{counts}; bad {bad} {why}", bad == 0 && seen.Count == ShapedRooms.Length);
        }

        private static bool SameStone(DungeonLayout.Room a, DungeonLayout.Room b)
        {
            if (a.Feature != b.Feature || a.Size != b.Size || a.Height != b.Height || a.Stonework.Count != b.Stonework.Count) return false;
            for (int i = 0; i < a.Stonework.Count; i++)
                if (a.Stonework[i].At != b.Stonework[i].At || a.Stonework[i].Half != b.Stonework[i].Half) return false;
            return true;
        }

        private static bool FloorJoined(DungeonLayout.Room room)
        {
            const float cell = 0.5f, body = 0.45f, stray = 1f;
            int wide = Mathf.FloorToInt(room.Size.x / cell), deep = Mathf.FloorToInt(room.Size.y / cell);
            var open = new HashSet<Vector2Int>();
            for (int x = 1; x < wide - 1; x++)
                for (int z = 1; z < deep - 1; z++)
                    if (!DungeonLayout.Blocked(room, room.Center + new Vector3((x + 0.5f) * cell - room.Size.x / 2f, 0f, (z + 0.5f) * cell - room.Size.y / 2f), body)) open.Add(new Vector2Int(x, z));
            var queue = new Queue<Vector2Int>();
            void Reach(Vector2Int at) { if (open.Remove(at)) queue.Enqueue(at); }
            Reach(open.First());
            while (queue.Count > 0)
            {
                var at = queue.Dequeue();
                foreach (var step in DungeonLayout.Dir) Reach(at + step);
            }
            return open.Count * cell * cell < stray;
        }
    }
}
