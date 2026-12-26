using Deepbound.World;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        // Counts how the pools of this floor were baked: every bed point should answer to the lava area only, and the doors should
        // still reach each other over rock.
        private static string LavaBeds()
        {
            int lava = 1 << NavMesh.GetAreaFromName(DungeonDirector.LavaArea), rock = NavMesh.AllAreas & ~lava;
            int beds = 0, wade = 0, dry = 0, cut = 0, rooms = 0;
            var path = new NavMeshPath();
            foreach (var room in DungeonDirector.Layout.Rooms)
            {
                if (room.Feature != RoomFeature.Lavafield) continue;
                rooms++;
                for (float x = room.Low.xMin + 0.8f; x < room.Low.xMax; x += 1f)
                    for (float z = room.Low.yMin + 0.8f; z < room.Low.yMax; z += 1f)
                    {
                        var at = new Vector3(x, room.Center.y - DungeonLayout.LavaSurface, z);
                        if (!DungeonLayout.InLavaPool(room, at)) continue;
                        beds++;
                        if (NavMesh.SamplePosition(at, out var hit, 0.4f, lava) && DungeonLayout.InLavaPool(room, hit.position)) wade++;
                        if (NavMesh.SamplePosition(at, out hit, 0.4f, rock) && DungeonLayout.InLavaPool(room, hit.position)) dry++;
                    }
                var doors = Occupancy.Entries(room);
                for (int i = 1; i < doors.Count; i++)
                    if (!NavMesh.CalculatePath(doors[0], doors[i], rock, path) || path.status != NavMeshPathStatus.PathComplete) cut++;
            }
            return rooms + " rooms, " + beds + " bed points, " + wade + " wadeable, " + dry + " walkable by any foe, " + cut + " doors cut off over rock";
        }
    }
}
