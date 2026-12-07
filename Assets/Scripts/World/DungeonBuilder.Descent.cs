using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        private const int DescentUnderSteps = 4;
        private const float DescentRailStart = 0.3f;
        private const float DescentShaftRadius = 2.4f, DescentTrim = 0.04f;

        private static void DescentSlab(MeshKit.Batcher b, float x0, float x1, float z0, float z1, float top, string mat)
        {
            if (x1 - x0 < 0.05f || z1 - z0 < 0.05f) return;
            b.AddBox(new Vector3((x0 + x1) / 2f, top - FloorThickness / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, FloorThickness, z1 - z0), mat);
        }

        private static void DescentRing(MeshKit.Batcher b, Rect outer, Rect inner, float top, string mat)
        {
            DescentSlab(b, outer.xMin, outer.xMax, outer.yMin, inner.yMin, top, mat);
            DescentSlab(b, outer.xMin, outer.xMax, inner.yMax, outer.yMax, top, mat);
            DescentSlab(b, outer.xMin, inner.xMin, inner.yMin, inner.yMax, top, mat);
            DescentSlab(b, inner.xMax, outer.xMax, inner.yMin, inner.yMax, top, mat);
        }

        private static void DescentRiser(MeshKit.Batcher b, Rect r, int side, float y, float step, float opening, float along)
        {
            const float t = DungeonLayout.DescentRiser;
            var d = DungeonLayout.Dir[side];
            bool alongX = d.x == 0;
            float len = alongX ? r.width : r.height;
            var centre = new Vector3(r.center.x, y + step / 2f, r.center.y) + new Vector3(d.x, 0f, d.y) * ((alongX ? r.height : r.width) / 2f - t / 2f);
            Vector3 Size(float l, float h) => alongX ? new Vector3(l, h, t) : new Vector3(t, h, l);
            Vector3 Along(float a) => alongX ? new Vector3(a, 0f, 0f) : new Vector3(0f, 0f, a);
            if (opening <= 0f)
            {
                b.AddBox(centre, Size(len, step), Mat.StoneWall);
                return;
            }
            float w = DungeonLayout.CorridorWidth, left = along - w / 2f, right = along + w / 2f;
            if (left + len / 2f > 0.05f) b.AddBox(centre + Along((-len / 2f + left) / 2f), Size(left + len / 2f, step), Mat.StoneWall);
            if (len / 2f - right > 0.05f) b.AddBox(centre + Along((right + len / 2f) / 2f), Size(len / 2f - right, step), Mat.StoneWall);
            float lintel = step - opening;
            if (lintel > 0.05f) b.AddBox(centre + Along(along) + Vector3.up * (step / 2f - lintel / 2f), Size(w, lintel), Mat.StoneWall);
        }

        private static void BuildPassage(DungeonLayout.Room annex, MeshKit.Batcher b, MeshKit.Batcher dressing)
        {
            var p = annex.Passage;
            float y = annex.Center.y, h = annex.PassageHeight, wall = WallThickness;
            bool alongX = annex.PassageAlongX;
            float len = alongX ? p.width : p.height, inner = DungeonLayout.CorridorWidth;
            var mid = new Vector3(p.center.x, y, p.center.y);
            Vector3 Size(float l, float height, float across) => alongX ? new Vector3(l, height, across) : new Vector3(across, height, l);
            var side = alongX ? Vector3.forward : Vector3.right;
            b.AddBox(mid + Vector3.down * FloorThickness / 2f, Size(len, FloorThickness, inner + wall * 2f), Mat.Flagstone);
            b.AddBox(mid + Vector3.up * (h + 0.1f), Size(len, 0.2f, inner + wall * 2f), Mat.StoneWall);
            b.AddBox(mid + side * (inner / 2f + wall / 2f) + Vector3.up * h / 2f, Size(len, h, wall), Mat.StoneWall);
            b.AddBox(mid - side * (inner / 2f + wall / 2f) + Vector3.up * h / 2f, Size(len, h, wall), Mat.StoneWall);
            for (float s = -len / 2f + 1.2f; s < len / 2f - 0.6f; s += 2.6f)
            {
                var at = mid + (alongX ? Vector3.right : Vector3.forward) * s;
                dressing.AddBox(at + Vector3.up * (h - 0.15f), Size(0.3f, 0.3f, inner), Mat.Wood);
            }
            if (h < DungeonLayout.CorridorHeight - 0.05f)
            {
                var toward = new Vector3(annex.Center.x - mid.x, 0f, annex.Center.z - mid.z);
                var end = mid + (alongX ? Vector3.right * Mathf.Sign(toward.x) : Vector3.forward * Mathf.Sign(toward.z)) * (len / 2f - 0.15f);
                float header = DungeonLayout.CorridorHeight - h;
                b.AddBox(end + Vector3.up * (h + header / 2f), Size(0.3f, header, inner), Mat.StoneWall);
            }
        }

        private static void BuildDescent(DungeonLayout.Room room, MeshKit.Batcher b, MeshKit.Batcher dressing)
        {
            var c = room.Center;
            var low = room.Low;
            float fullW = room.Size.x + WallThickness * 2f, fullD = room.Size.y + WallThickness * 2f;
            DescentRing(b, new Rect(c.x - fullW / 2f, c.z - fullD / 2f, fullW, fullD), low, 0f, Mat.Flagstone);

            const float t = DungeonLayout.DescentRiser, step = DungeonLayout.DescentStep;
            var tiers = room.Tiers;
            for (int i = 0; i < tiers.Count; i++)
            {
                var (r, y) = tiers[i];
                if (i + 1 < tiers.Count) DescentRing(b, r, tiers[i + 1].r, y, Mat.Flagstone);
                else DescentSlab(b, r.xMin, r.xMax, r.yMin, r.yMax, y, Mat.Rubble);

                for (int side = 0; side < 4; side++)
                {
                    int gap = i == tiers.Count - 1 ? room.Openings.FindIndex(o => o.Side == side && o.Y < 0f) : -1;
                    DescentRiser(b, r, side, y, step, gap >= 0 ? room.Openings[gap].Height : 0f, gap >= 0 ? room.Openings[gap].Along : 0f);
                }

                float lip = y + step + DescentTrim / 2f;
                dressing.AddBox(new Vector3(r.center.x, lip, r.yMin + t / 2f), new Vector3(r.width, DescentTrim, t + 0.1f), Mat.Bone);
                dressing.AddBox(new Vector3(r.center.x, lip, r.yMax - t / 2f), new Vector3(r.width, DescentTrim, t + 0.1f), Mat.Bone);
                dressing.AddBox(new Vector3(r.xMin + t / 2f, lip, r.center.y), new Vector3(t + 0.1f, DescentTrim, r.height), Mat.Bone);
                dressing.AddBox(new Vector3(r.xMax - t / 2f, lip, r.center.y), new Vector3(t + 0.1f, DescentTrim, r.height), Mat.Bone);
            }

            foreach (var (lo, hi, w) in room.Flights) DescentFlight(room, lo, hi, w, b, dressing);
        }

        private static void DescentFlight(DungeonLayout.Room room, Vector3 low, Vector3 high, float width, MeshKit.Batcher b, MeshKit.Batcher dressing)
        {
            var run = high - low;
            var flat = new Vector3(run.x, 0f, run.z);
            float length = run.magnitude, rise = run.y, reach = flat.magnitude;
            var dir = flat / reach;
            var rot = Quaternion.LookRotation(run / length, Vector3.up);
            var up = rot * Vector3.up;
            const float thick = 0.3f;
            b.AddBox((low + high) / 2f - up * thick / 2f, new Vector3(width, thick, length), Mat.StoneWall, rot);

            int treads = Mathf.Max(2, Mathf.RoundToInt(rise / 0.3f));
            for (int i = 0; i < treads; i++)
                dressing.AddBox(Vector3.Lerp(low, high, (i + 0.5f) / treads) + up * 0.01f, new Vector3(width * 0.98f, 0.03f, 0.12f), Mat.Flagstone, rot);

            var flatRot = Quaternion.LookRotation(dir, Vector3.up);
            for (int k = 1; k <= DescentUnderSteps; k++)
            {
                float f = (float)k / (DescentUnderSteps + 1);
                float h = rise * f - thick;
                if (h < 0.1f) continue;
                float from = reach * f, len = reach - from;
                var at = low + dir * (from + len / 2f) + Vector3.up * (h / 2f);
                b.AddBox(at, new Vector3(width - 0.1f, h, len), Mat.StoneWall, flatRot);
            }

            var landing = high + dir * (DungeonLayout.DescentLanding / 2f) + Vector3.down * (rise / 2f);
            b.AddBox(landing, new Vector3(width, rise, DungeonLayout.DescentLanding), Mat.StoneWall, flatRot);
            dressing.AddBox(landing + Vector3.up * (rise / 2f + 0.01f), new Vector3(width * 0.96f, 0.03f, DungeonLayout.DescentLanding * 0.96f), Mat.Flagstone, flatRot);

            var side = flatRot * Vector3.right;
            var middle = new Vector3(room.Center.x, 0f, room.Center.z) - new Vector3(low.x, 0f, low.z);
            float open = Vector3.Dot(side, middle) >= 0f ? 1f : -1f;
            var railFrom = Vector3.Lerp(low, high, DescentRailStart);
            dressing.AddBox((railFrom + high) / 2f + side * open * (width / 2f + 0.12f) + up * 0.2f, new Vector3(0.22f, 0.5f, length * (1f - DescentRailStart)), Mat.StoneWall, rot);
        }

        private static void DressDescent(DungeonLayout.Room room, MeshKit.Batcher dressing, Transform lights)
        {
            var tiers = room.Tiers;
            if (tiers.Count == 0) return;
            float inset = DungeonLayout.DescentRiser + 0.9f;
            for (int i = 0; i + 1 < tiers.Count; i++)
            {
                var (r, y) = tiers[i];
                float sx = i % 2 == 0 ? 1f : -1f;
                foreach (float s in new[] { 1f, -1f })
                    Props.Brazier(lights, new Vector3(r.center.x + s * sx * (r.width / 2f - inset), y, r.center.y + s * (r.height / 2f - inset)), theme.TorchColor, false);
            }

            var (bottom, by) = tiers[tiers.Count - 1];
            var bc = new Vector3(bottom.center.x, by, bottom.center.y);
            var flight = room.Flights[room.Flights.Count - 1];
            var along = new Vector3(flight.high.x - flight.low.x, 0f, flight.high.z - flight.low.z).normalized;
            foreach (float s in new[] { 1f, -1f })
                Props.Brazier(lights, bc + along * s * (bottom.width / 2f - inset), theme.TorchColor, false);

            LightShaft(lights, bc, room.Height - by, DescentShaftRadius, theme.ShaftColor, dressing);
        }
    }
}
