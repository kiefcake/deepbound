using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonLayout
    {
        public const int DescentTiers = 3;
        public const float DescentStep = 3.2f, DescentRim = 3f, DescentRing = 4.6f, DescentRoomSize = 34f;
        public const float DescentStairWidth = 2.4f, DescentSlope = 0.6f, DescentLanding = 1.8f, DescentRiser = 0.4f;

        public static float DescentBottom => -DescentStep * DescentTiers;
        public static float DescentStairLength => DescentStep / DescentSlope;

        public static Rect Shrink(Rect r, float by) => new Rect(r.xMin + by, r.yMin + by, r.width - by * 2f, r.height - by * 2f);

        private static void ShapeDescent(Room room, System.Random rng)
        {
            room.Size = new Vector2(Mathf.Max(room.Size.x, DescentRoomSize), Mathf.Max(room.Size.y, DescentRoomSize));
            room.Height = 9f;
            room.Low = Shrink(room.Bounds, DescentRim);
            for (int i = 0; i < DescentTiers; i++) room.Tiers.Add((Shrink(room.Low, i * DescentRing), -DescentStep * (i + 1)));

            int first = rng.Next(4);
            float turn = rng.NextDouble() < 0.5 ? 1f : -1f;
            for (int i = 0; i < DescentTiers; i++)
            {
                var (r, y) = room.Tiers[i];
                var d = Dir[(first + i * 2) % 4];
                var outward = new Vector3(d.x, 0f, d.y);
                var along = new Vector3(-d.y, 0f, d.x) * turn;
                float half = (d.x != 0 ? r.width : r.height) / 2f;
                var mid = new Vector3(r.center.x, y, r.center.y) + outward * (half - DescentRiser - DescentStairWidth / 2f);
                float len = DescentStairLength;
                var low = mid - along * ((len + DescentLanding) / 2f);
                var high = low + along * len + Vector3.up * DescentStep;
                room.Flights.Add((low, high, DescentStairWidth));
            }

            var (bottom, by) = room.Tiers[DescentTiers - 1];
            var last = Dir[(first + (DescentTiers - 1) * 2) % 4];
            var back = new Vector3(-last.x, 0f, -last.y);
            var side = new Vector3(-last.y, 0f, last.x);
            float bh = bottom.width / 2f - DescentRiser - 1.3f;
            var bc = new Vector3(bottom.center.x, by, bottom.center.y);
            room.FeatureSpots.Add(bc + back * bh + side * 1.7f);
            room.FeatureSpots.Add(bc + back * bh - side * 1.7f);
            room.FeatureSpots.Add(bc + back * (bh - 2.4f));
        }

        public static int DescentTierAt(Room room, Vector3 p)
        {
            var at = new Vector2(p.x, p.z);
            for (int i = room.Tiers.Count - 1; i >= 0; i--)
                if (room.Tiers[i].r.Contains(at)) return i;
            return -1;
        }

        public static float DescentY(Room room, Vector3 p)
        {
            int i = DescentTierAt(room, p);
            return i < 0 ? 0f : room.Tiers[i].y;
        }

        private static bool OnFlight(Room room, Vector3 p, float margin)
        {
            foreach (var (low, high, w) in room.Flights)
            {
                var a = new Vector2(low.x, low.z);
                var run = new Vector2(high.x, high.z) - a;
                float len = run.magnitude + DescentLanding;
                var dir = run / run.magnitude;
                var rel = new Vector2(p.x, p.z) - a;
                float t = Vector2.Dot(rel, dir);
                float s = Mathf.Abs(rel.x * dir.y - rel.y * dir.x);
                if (t > -margin && t < len + margin && s < w / 2f + margin) return true;
            }
            return false;
        }

        private static void PlaceDescentSpawns(Room room, System.Random rng, int depth)
        {
            var tiers = new List<List<Vector3>>();
            for (int i = 0; i < room.Tiers.Count; i++)
            {
                var (r, y) = room.Tiers[i];
                var inner = i + 1 < room.Tiers.Count ? room.Tiers[i + 1].r : new Rect();
                var area = Shrink(r, DescentRiser + 0.9f);
                var keepOut = inner.width > 0f ? Shrink(inner, -0.9f) : new Rect();
                int want = 2 + (i == room.Tiers.Count - 1 ? 1 : 0) + (depth >= 2 ? 1 : 0);
                var list = new List<Vector3>();
                for (int tries = 0; list.Count < want && tries < 80; tries++)
                {
                    var p = new Vector3(area.xMin + (float)rng.NextDouble() * area.width, y + 0.1f, area.yMin + (float)rng.NextDouble() * area.height);
                    if (keepOut.width > 0f && keepOut.Contains(new Vector2(p.x, p.z))) continue;
                    if (OnFlight(room, p, 0.8f)) continue;
                    list.Add(p);
                }
                tiers.Add(list);
            }
            for (int k = 0; ; k++)
            {
                bool any = false;
                for (int i = tiers.Count - 1; i >= 0; i--)
                    if (k < tiers[i].Count) { room.EnemySpawns.Add(tiers[i][k]); any = true; }
                if (!any) break;
            }
        }
    }
}
