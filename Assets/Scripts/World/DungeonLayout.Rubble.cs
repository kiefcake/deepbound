using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonLayout
    {
        public struct RubbleWall { public Vector3 At, Along; }

        public const float RubbleChance = 0.65f, RubbleClear = 4f;

        public readonly List<RubbleWall> RubbleWalls = new List<RubbleWall>();

        private static void PlaceRubble(DungeonLayout layout, System.Random rng)
        {
            foreach (var link in layout.Links)
            {
                var a = layout.Rooms[link.A];
                var b = layout.Rooms[link.B];
                if (a.Kind == RoomKind.Start || b.Kind == RoomKind.Start || a.Kind == RoomKind.Boss || b.Kind == RoomKind.Boss) continue;
                if (a.Under || b.Under || a.Feature == RoomFeature.Stairwell || b.Feature == RoomFeature.Stairwell) continue;
                if (rng.NextDouble() > RubbleChance) continue;
                var d = Dir[link.Dir];
                bool alongX = d.x != 0;
                var axis = new Vector3(d.x, 0f, d.y);
                var start = a.Center + axis * ((alongX ? a.Size.x : a.Size.y) / 2f + 1.6f);
                var end = b.Center - axis * ((alongX ? b.Size.x : b.Size.y) / 2f + 1.6f);
                if (Vector3.Distance(start, end) < 3f) continue;
                var at = Vector3.Lerp(start, end, rng.NextDouble() < 0.5 ? 0.15f : 0.85f);
                at.y = 0f;
                if (layout.FlameTraps.Exists(f => Vector3.Distance(f.At, at) < RubbleClear)) continue;
                if (layout.TripWires.Exists(t => Vector3.Distance(t.At, at) < RubbleClear)) continue;
                if (layout.Deadfalls.Exists(f => Vector3.Distance(f.At, at) < RubbleClear)) continue;
                layout.RubbleWalls.Add(new RubbleWall { At = at, Along = axis });
            }
        }
    }
}
