using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonLayout
    {
        public struct Opening { public int Side; public float Along, Y, Height; }

        public const float DoorClearance = 1.4f, AnnexMinLevel = 1.5f, AnnexPassage = 3f, AnnexHeight = 5f, PitTunnelHeight = 2.8f, AnnexClearance = 0.8f;
        public static readonly float[] AnnexSizes = { 11f, 9f, 7f, 6f };

        private static readonly HashSet<RoomFeature> AnnexHosts = new HashSet<RoomFeature>
        {
            RoomFeature.Gallery, RoomFeature.Belfry, RoomFeature.Mezzanine, RoomFeature.Terrace, RoomFeature.Ziggurat, RoomFeature.Rampart, RoomFeature.Descent,
        };

        public bool InPassage(Vector3 p)
        {
            foreach (var r in Rooms)
            {
                if (r.AnnexHost == null) continue;
                if (r.Passage.Contains(new Vector2(p.x, p.z)) && p.y > r.Center.y - 2f && p.y < r.Center.y + AnnexHeight) return true;
            }
            return false;
        }

        private static IEnumerable<(Rect r, float y)> Levels(Room room)
        {
            foreach (var d in room.Decks) if (d.h >= AnnexMinLevel) yield return d;
            for (int i = 0; i < room.Raised.Count; i++) if (room.Raised[i].h >= AnnexMinLevel && (room.Feature != RoomFeature.Terrace || TopTier(i))) yield return room.Raised[i];
            foreach (int side in room.Balconies)
            {
                var b = room.Bounds;
                var dd = Dir[side];
                if (dd.x == 0) yield return (dd.y > 0 ? new Rect(b.xMin, b.yMax - BalconyDepth, b.width, BalconyDepth) : new Rect(b.xMin, b.yMin, b.width, BalconyDepth), BalconyHeight);
                else yield return (dd.x > 0 ? new Rect(b.xMax - BalconyDepth, b.yMin, BalconyDepth, b.height) : new Rect(b.xMin, b.yMin, BalconyDepth, b.height), BalconyHeight);
            }
        }

        private static bool Touches(Rect level, Room room, int side, out float from, out float to)
        {
            var b = room.Bounds;
            var d = Dir[side];
            const float slack = 0.6f;
            bool touches = d.y > 0 ? level.yMax > b.yMax - slack : d.y < 0 ? level.yMin < b.yMin + slack : d.x > 0 ? level.xMax > b.xMax - slack : level.xMin < b.xMin + slack;
            bool alongX = d.x == 0;
            from = (alongX ? level.xMin - room.Center.x : level.yMin - room.Center.z) + 0.4f;
            to = (alongX ? level.xMax - room.Center.x : level.yMax - room.Center.z) - 0.4f;
            return touches;
        }

        private static Rect Grow(Rect r, float by) => new Rect(r.xMin - by, r.yMin - by, r.width + by * 2f, r.height + by * 2f);

        private static Rect Footprint(Room r)
        {
            float w = DungeonBuilder.WallThickness;
            return new Rect(r.Center.x - r.Size.x / 2f - w, r.Center.z - r.Size.y / 2f - w, r.Size.x + w * 2f, r.Size.y + w * 2f);
        }

        private static bool Blocked(DungeonLayout layout, Room host, Rect area)
        {
            var test = Grow(area, AnnexClearance);
            foreach (var r in layout.Rooms)
            {
                if (r == host || r.Under) continue;
                if (test.Overlaps(Footprint(r))) return true;
                if (r.AnnexHost != null && test.Overlaps(Grow(r.Passage, 0.5f))) return true;
                if (r.Cellar)
                {
                    var c = r.CellarCenter;
                    float half = CellarSize / 2f + 1f;
                    if (test.Overlaps(new Rect(c.x - half, c.z - half, half * 2f, half * 2f))) return true;
                }
            }
            foreach (var link in layout.Links)
            {
                var a = layout.Rooms[link.A];
                var b = layout.Rooms[link.B];
                if (a.Under) continue;
                var min = Vector3.Min(a.Center, b.Center);
                var max = Vector3.Max(a.Center, b.Center);
                float half = CorridorWidth / 2f + DungeonBuilder.WallThickness;
                var corridor = link.Dir % 2 == 1 ? new Rect(min.x, a.Center.z - half, max.x - min.x, half * 2f) : new Rect(a.Center.x - half, min.z, half * 2f, max.z - min.z);
                if (test.Overlaps(corridor)) return true;
            }
            return false;
        }

        private static void PlaceAnnexes(DungeonLayout layout, System.Random rng, int depth)
        {
            int hosts = layout.Rooms.Count;
            for (int i = 0; i < hosts; i++)
            {
                var room = layout.Rooms[i];
                if (room.Under || !AnnexHosts.Contains(room.Feature) || room.Kind == RoomKind.Boss || room.Kind == RoomKind.Start) continue;
                int sides = rng.Next(4);
                bool placed = false;
                for (int k = 0; k < 4 && !placed; k++)
                {
                    int side = (sides + k) % 4;
                    if (room.HoleOn(side) != null) continue;
                    if (room.Feature == RoomFeature.Descent)
                    {
                        if (!room.Doors[side]) placed = TryPitAnnex(layout, room, side, rng, depth);
                        continue;
                    }
                    foreach (var (level, y) in Levels(room))
                    {
                        if (!Touches(level, room, side, out float from, out float to) || to - from < CorridorWidth + 0.4f) continue;
                        float height = Mathf.Min(CorridorHeight, room.Height - y - 0.4f);
                        if (height < 2.6f) continue;
                        float lo = from + CorridorWidth / 2f, hi = to - CorridorWidth / 2f;
                        foreach (float along in new[] { (lo + hi) / 2f, lo, hi, Mathf.Lerp(lo, hi, 0.25f), Mathf.Lerp(lo, hi, 0.75f) })
                        {
                            if (room.Doors[side] && Mathf.Abs(along) < CorridorWidth + DoorClearance) continue;
                            if (TryAnnex(layout, room, side, along, y, height, 0f, rng, depth)) { placed = true; break; }
                        }
                        if (placed) break;
                    }
                }
            }
        }

        private static bool TryPitAnnex(DungeonLayout layout, Room room, int side, System.Random rng, int depth)
        {
            if (room.Tiers.Count == 0 || room.Flights.Count == 0) return false;
            var last = room.Flights[room.Flights.Count - 1];
            var d = Dir[side];
            var outward = new Vector3(d.x, 0f, d.y);
            var (bottom, by) = room.Tiers[room.Tiers.Count - 1];
            var lane = (last.low + last.high) / 2f - new Vector3(bottom.center.x, (last.low.y + last.high.y) / 2f, bottom.center.y);
            if (Mathf.Abs(Vector3.Dot(lane.normalized, outward)) > 0.7f) return false;
            float bottomHalf = (d.x != 0 ? bottom.width : bottom.height) / 2f;
            float roomHalf = (d.x != 0 ? room.Size.x : room.Size.y) / 2f;
            float lead = roomHalf + DungeonBuilder.WallThickness - bottomHalf;
            float reach = bottomHalf - DescentRiser - CorridorWidth / 2f - 0.2f;
            foreach (float along in new[] { 0f, -reach, reach })
                if (TryAnnex(layout, room, side, along, by, PitTunnelHeight, lead, rng, depth)) return true;
            return false;
        }

        private static bool TryAnnex(DungeonLayout layout, Room host, int side, float along, float y, float height, float lead, System.Random rng, int depth)
        {
            var d = Dir[side];
            var outward = new Vector3(d.x, 0f, d.y);
            var across = d.x == 0 ? Vector3.right : Vector3.forward;
            float half = (d.x != 0 ? host.Size.x : host.Size.y) / 2f;
            float start = lead > 0f ? half + DungeonBuilder.WallThickness - lead : half + DungeonBuilder.WallThickness;
            foreach (float size in AnnexSizes)
            {
                float passage = AnnexPassage + lead;
                var centre = host.Center + outward * (start + passage + DungeonBuilder.WallThickness + size / 2f) + across * along + Vector3.up * y;
                var annexRect = new Rect(centre.x - size / 2f - DungeonBuilder.WallThickness, centre.z - size / 2f - DungeonBuilder.WallThickness, size + DungeonBuilder.WallThickness * 2f, size + DungeonBuilder.WallThickness * 2f);
                var p0 = host.Center + outward * start + across * along;
                var p1 = p0 + outward * passage;
                float pw = CorridorWidth / 2f + DungeonBuilder.WallThickness;
                var passageRect = d.x == 0
                    ? new Rect(p0.x - pw, Mathf.Min(p0.z, p1.z), pw * 2f, Mathf.Abs(p1.z - p0.z))
                    : new Rect(Mathf.Min(p0.x, p1.x), p0.z - pw, Mathf.Abs(p1.x - p0.x), pw * 2f);
                var outsideRect = lead > 0f ? Clip(passageRect, Footprint(host), d.x != 0) : passageRect;
                if (Blocked(layout, host, annexRect) || Blocked(layout, host, outsideRect)) continue;

                var annex = new Room
                {
                    Id = layout.Rooms.Count,
                    Kind = RoomKind.Combat,
                    Cell = host.Cell,
                    Center = centre,
                    Size = new Vector2(size, size),
                    Height = AnnexHeight,
                    DecorSeed = rng.Next(),
                    Feature = RoomFeature.Annex,
                    AnnexHost = host,
                    Passage = passageRect,
                    PassageHeight = height,
                    PassageAlongX = d.x != 0,
                };
                annex.Doors[(side + 2) % 4] = true;
                layout.Rooms.Add(annex);
                host.Openings.Add(new Opening { Side = side, Along = along, Y = y, Height = height });
                annex.FeatureSpots.Add(centre + outward * (size / 2f - 1.4f));
                int guards = 2 + rng.Next(2) + (depth >= 3 ? 1 : 0);
                for (int i = 0, tries = 0; i < guards && tries < 30; tries++)
                {
                    var p = centre + new Vector3((float)(rng.NextDouble() - 0.5) * (size - 3f), 0.1f, (float)(rng.NextDouble() - 0.5) * (size - 3f));
                    if (NearDoor(annex, p)) continue;
                    annex.EnemySpawns.Add(p);
                    i++;
                }
                foreach (float s in new[] { -1f, 1f })
                    if (annex.EnemySpawns.Count < 2)
                        annex.EnemySpawns.Add(centre + outward * (size / 2f - 1.2f) + across * s * (size / 2f - 1.2f) + Vector3.up * 0.1f);
                return true;
            }
            return false;
        }

        private static Rect Clip(Rect r, Rect cut, bool alongX)
        {
            if (!r.Overlaps(cut)) return r;
            float xMin = r.xMin, xMax = r.xMax, yMin = r.yMin, yMax = r.yMax;
            if (alongX)
            {
                if (cut.xMax < r.xMax && cut.xMax > r.xMin) xMin = cut.xMax;
                else if (cut.xMin > r.xMin) xMax = cut.xMin;
            }
            else
            {
                if (cut.yMax < r.yMax && cut.yMax > r.yMin) yMin = cut.yMax;
                else if (cut.yMin > r.yMin) yMax = cut.yMin;
            }
            return Rect.MinMaxRect(xMin, yMin, Mathf.Max(xMin, xMax), Mathf.Max(yMin, yMax));
        }
    }
}
