using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonLayout
    {
        public struct Deadfall { public Vector3 At, Along; }

        public const int MaxDeadfalls = 64;
        public const float DeadfallGap = 5f;

        public readonly List<Deadfall> Deadfalls = new List<Deadfall>();

        public static float DeadfallChance(int depth) => Mathf.Min(0.35f, 0.12f + 0.04f * depth);

        private static void PlaceDeadfalls(DungeonLayout layout, System.Random rng)
        {
            if (Flooded(layout.Depth)) return;
            foreach (var link in layout.Links)
            {
                if (layout.Deadfalls.Count >= MaxDeadfalls) return;
                var a = layout.Rooms[link.A];
                var b = layout.Rooms[link.B];
                if (a.Kind == RoomKind.Boss || b.Kind == RoomKind.Boss || a.Kind == RoomKind.Start || b.Kind == RoomKind.Start) continue;
                if (rng.NextDouble() > DeadfallChance(layout.Depth)) continue;
                var d = Dir[link.Dir];
                bool alongX = d.x != 0;
                var axis = new Vector3(d.x, 0f, d.y);
                var start = a.Center + axis * ((alongX ? a.Size.x : a.Size.y) / 2f + 2f);
                var end = b.Center - axis * ((alongX ? b.Size.x : b.Size.y) / 2f + 2f);
                if (Vector3.Distance(start, end) < 7f) continue;
                var at = Vector3.Lerp(start, end, 0.25f + (float)rng.NextDouble() * 0.5f);
                at.y = Mathf.Min(a.Center.y, b.Center.y);
                if (layout.TripWires.Exists(t => Vector3.Distance(t.At, at) < DeadfallGap)) continue;
                if (layout.FlameTraps.Exists(f => Vector3.Distance(f.At, at) < DeadfallGap)) continue;
                layout.Deadfalls.Add(new Deadfall { At = at, Along = axis });
            }
        }
    }
}
