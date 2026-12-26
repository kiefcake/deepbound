using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonLayout
    {
        public struct Current { public Vector3 From, To; public float Width; }
        public struct Vent { public Vector3 At; public float Phase; }

        public readonly List<Current> Currents = new List<Current>();
        public readonly List<Vent> Vents = new List<Vent>();

        public const float CorridorCurrentChance = 0.45f, RoomCurrentChance = 0.4f, VentChance = 0.55f, RoomCurrentWidth = 3.2f;
        public const float VentMargin = 3.5f, VentClear = 2.5f;

        public static float FloorY(Room room, Vector3 p)
        {
            if (room.Low.width > 0f && room.Low.Contains(new Vector2(p.x, p.z)))
            {
                if (room.Feature == RoomFeature.Undercroft) return -UndercroftDepth;
                if (room.Feature == RoomFeature.SunkenCourt) return -SunkenDepth;
                if (room.Feature == RoomFeature.Cistern) return -CisternDepth;
            }
            return room.RaisedAt(p);
        }

        private static void PlaceWaterways(DungeonLayout layout, System.Random rng)
        {
            if (!Flooded(layout.Depth)) return;
            foreach (var link in layout.Links)
            {
                var a = layout.Rooms[link.A];
                var b = layout.Rooms[link.B];
                if (a.Kind == RoomKind.Boss || b.Kind == RoomKind.Boss || rng.NextDouble() > CorridorCurrentChance) continue;
                var d = Dir[link.Dir];
                bool alongX = d.x != 0;
                var axis = new Vector3(d.x, 0f, d.y);
                var start = a.Center + axis * ((alongX ? a.Size.x : a.Size.y) / 2f + 0.4f);
                var end = b.Center - axis * ((alongX ? b.Size.x : b.Size.y) / 2f + 0.4f);
                start.y = end.y = 0f;
                if (Vector3.Distance(start, end) < 6f) continue;
                bool flip = rng.NextDouble() < 0.5;
                layout.Currents.Add(new Current { From = flip ? end : start, To = flip ? start : end, Width = CorridorWidth - 0.8f });
            }

            foreach (var room in layout.Rooms)
            {
                if (room.Kind != RoomKind.Combat || room.Special || room.Peaceful) continue;
                bool open = room.Low.width <= 0f && room.Raised.Count == 0 && room.Hollow.width <= 0f;
                int side = room.Doors[0] && room.Doors[2] ? 0 : room.Doors[1] && room.Doors[3] ? 1 : -1;
                if (open && side >= 0 && rng.NextDouble() < RoomCurrentChance)
                {
                    var dir = Dir[side];
                    var axis = new Vector3(dir.x, 0f, dir.y);
                    float half = (side == 0 ? room.Size.y : room.Size.x) / 2f;
                    var p0 = room.Center - axis * half;
                    var p1 = room.Center + axis * half;
                    p0.y = p1.y = 0f;
                    bool flip = rng.NextDouble() < 0.5;
                    if (LaneOpen(room, p0, p1, RoomCurrentWidth / 2f)) layout.Currents.Add(new Current { From = flip ? p1 : p0, To = flip ? p0 : p1, Width = RoomCurrentWidth });
                }

                bool pit = room.Feature == RoomFeature.Undercroft && room.Low.width > 0f;
                int vents = pit ? 1 : 0;
                if (rng.NextDouble() < VentChance) vents += 1 + (room.Size.x > 24f && room.Size.y > 24f ? rng.Next(2) : 0);
                for (int i = 0; i < vents; i++)
                {
                    Vector3 at;
                    if (i == 0 && pit)
                    {
                        float ox = ((float)rng.NextDouble() - 0.5f) * Mathf.Max(0f, room.Low.width - 4f);
                        float oz = ((float)rng.NextDouble() - 0.5f) * Mathf.Max(0f, room.Low.height - 4f);
                        at = new Vector3(room.Low.center.x + ox, -UndercroftDepth, room.Low.center.y + oz);
                    }
                    else
                    {
                        float hx = Mathf.Max(0.5f, room.Size.x / 2f - VentMargin), hz = Mathf.Max(0.5f, room.Size.y / 2f - VentMargin);
                        at = room.Center + new Vector3(((float)rng.NextDouble() * 2f - 1f) * hx, 0f, ((float)rng.NextDouble() * 2f - 1f) * hz);
                        at.y = 0f;
                        if (Vector3.Distance(new Vector3(at.x, 0f, at.z), new Vector3(room.Center.x, 0f, room.Center.z)) < VentClear) continue;
                        if (room.Low.width > 0f && room.Low.Contains(new Vector2(at.x, at.z))) continue;
                        if (room.Hollow.width > 0f && room.Hollow.Contains(new Vector2(at.x, at.z))) continue;
                        if (OnCurrent(layout, at, 1.5f) || Blocked(room, at, SpawnClear)) continue;
                        if (room.Decks.Exists(d => d.h > 0.5f && d.r.Contains(new Vector2(at.x, at.z)))) continue;
                        at.y = room.RaisedAt(at);
                    }
                    if (layout.Vents.Exists(v => (v.At - at).sqrMagnitude < 25f)) continue;
                    layout.Vents.Add(new Vent { At = at, Phase = (float)rng.NextDouble() });
                }
            }
        }

        public static bool OnCurrent(DungeonLayout layout, Vector3 p, float margin = 0f)
        {
            foreach (var c in layout.Currents) if (CurrentAt(c, p, margin)) return true;
            return false;
        }

        public static bool CurrentAt(Current c, Vector3 p, float margin = 0f)
        {
            var axis = c.To - c.From;
            axis.y = 0f;
            float length = axis.magnitude;
            if (length < 0.01f) return false;
            axis /= length;
            var rel = p - c.From;
            rel.y = 0f;
            float along = Vector3.Dot(rel, axis);
            if (along < -margin || along > length + margin) return false;
            return Mathf.Abs(Vector3.Dot(rel, new Vector3(-axis.z, 0f, axis.x))) <= c.Width / 2f + margin;
        }
    }
}
