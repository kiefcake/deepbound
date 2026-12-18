using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        private const float StairParapet = 1f, StairParapetThick = 0.24f;
        private const int StairFillSteps = 14;
        private const float StairPostHeight = 1.6f, StairPostWidth = 0.7f;
        private const float MassPlinth = 0.35f, MassCornice = 0.3f, MassPilasterWidth = 0.6f, MassPilasterGap = 3.2f, MassSink = 0.05f;

        private static Rect WellHole(DungeonLayout.Room room)
        {
            float hx = DungeonLayout.WellHalfX + DungeonLayout.StairWall, hz = DungeonLayout.WellHalfZ + DungeonLayout.StairWall;
            return new Rect(room.Center.x - hx, room.Center.z - hz, hx * 2f, hz * 2f);
        }

        private static Rect FullRect(DungeonLayout.Room room)
        {
            float w = room.Size.x + WallThickness * 2f, d = room.Size.y + WallThickness * 2f;
            return new Rect(room.Center.x - w / 2f, room.Center.z - d / 2f, w, d);
        }

        private static void BuildStairFloor(DungeonLayout.Room room, MeshKit.Batcher b) =>
            DescentRing(b, FullRect(room), WellHole(room), room.Center.y, Mat.Flagstone);

        private static void BuildStairCeiling(DungeonLayout.Room room, MeshKit.Batcher b) =>
            DescentRing(b, FullRect(room), WellHole(room), room.Center.y + room.Height + FloorThickness, Mat.StoneWall);

        private static void StairBlock(MeshKit.Batcher b, Rect r, float bottom, float top, string mat = Mat.StoneWall)
        {
            if (top - bottom < 0.05f) return;
            b.AddBox(new Vector3(r.center.x, (bottom + top) / 2f, r.center.y), new Vector3(r.width, top - bottom, r.height), mat);
        }

        private static void StairParapetAlong(MeshKit.Batcher b, MeshKit.Batcher dressing, Vector3 from, Vector3 to)
        {
            var run = to - from;
            float len = run.magnitude;
            if (len < 0.1f) return;
            var rot = Quaternion.LookRotation(run / len, Vector3.up);
            var up = rot * Vector3.up;
            var mid = (from + to) / 2f;
            b.AddBox(mid + up * (StairParapet / 2f), new Vector3(StairParapetThick, StairParapet, len), Mat.StoneWall, rot);
            dressing.AddBox(mid + up * (StairParapet + 0.05f), new Vector3(StairParapetThick + 0.12f, 0.1f, len + 0.1f), Mat.Flagstone, rot);
        }

        private static void BuildGrandStair(DungeonLayout.Room room, MeshKit.Batcher structure, MeshKit.Batcher dressing, Transform lights)
        {
            var c = room.Center;
            float top = c.y, bottom = c.y - DungeonLayout.UnderDepth, hubCeiling = bottom + DungeonLayout.UnderHeight;
            float hx = DungeonLayout.WellHalfX, hz = DungeonLayout.WellHalfZ, wall = DungeonLayout.StairWall, lane = DungeonLayout.StairLane;

            float shaftMid = (hubCeiling + top) / 2f, shaftHeight = top - hubCeiling;
            structure.AddBox(new Vector3(c.x + hx + wall / 2f, shaftMid, c.z), new Vector3(wall, shaftHeight, (hz + wall) * 2f), Mat.StoneWall);
            structure.AddBox(new Vector3(c.x - hx - wall / 2f, shaftMid, c.z), new Vector3(wall, shaftHeight, (hz + wall) * 2f), Mat.StoneWall);
            structure.AddBox(new Vector3(c.x, shaftMid, c.z + hz + wall / 2f), new Vector3(hx * 2f, shaftHeight, wall), Mat.StoneWall);
            structure.AddBox(new Vector3(c.x, shaftMid, c.z - hz - wall / 2f), new Vector3(hx * 2f, shaftHeight, wall), Mat.StoneWall);

            for (int k = 0; k < DungeonLayout.StairFlights; k++)
            {
                var (high, low) = DungeonLayout.StairFlight(room, k);
                Ramp(low, high, lane, structure, dressing);
                for (int j = 0; j < StairFillSteps; j++)
                {
                    float t0 = (float)j / StairFillSteps, t1 = (float)(j + 1) / StairFillSteps;
                    float x0 = Mathf.Lerp(high.x, low.x, t0), x1 = Mathf.Lerp(high.x, low.x, t1);
                    float surface = Mathf.Lerp(high.y, low.y, t1) - 0.3f;
                    StairBlock(structure, new Rect(Mathf.Min(x0, x1), high.z - lane / 2f, Mathf.Abs(x1 - x0), lane), bottom, surface);
                }
                var side = new Vector3(0f, 0f, -lane / 2f + StairParapetThick / 2f);
                StairParapetAlong(structure, dressing, high + side, low + side);
            }

            for (int l = 0; l < DungeonLayout.StairFlights; l++)
            {
                var r = DungeonLayout.StairLandingRect(room, l);
                float y = top - DungeonLayout.StairDrop * l;
                StairBlock(structure, r, bottom, y);
                dressing.AddBox(new Vector3(r.center.x, y + 0.015f, r.center.y), new Vector3(r.width * 0.96f, 0.03f, r.height * 0.96f), Mat.Flagstone);
                if (l < DungeonLayout.StairFlights - 1)
                    StairParapetAlong(structure, dressing, new Vector3(r.xMin, y, r.yMin + StairParapetThick / 2f), new Vector3(r.xMax, y, r.yMin + StairParapetThick / 2f));
            }

            float e = hz + wall + StairParapetThick / 2f, ex = hx + wall + StairParapetThick / 2f;
            var landing0 = DungeonLayout.StairLandingRect(room, 0);
            var o = new Vector3(c.x, top, c.z);
            StairParapetAlong(structure, dressing, new Vector3(landing0.xMax, top, o.z + e), new Vector3(o.x + ex, top, o.z + e));
            StairParapetAlong(structure, dressing, new Vector3(o.x + ex, top, o.z + e), new Vector3(o.x + ex, top, o.z - e));
            StairParapetAlong(structure, dressing, new Vector3(o.x + ex, top, o.z - e), new Vector3(o.x - ex, top, o.z - e));
            StairParapetAlong(structure, dressing, new Vector3(o.x - ex, top, o.z - e), new Vector3(o.x - ex, top, landing0.yMin));

            for (int l = 1; l < DungeonLayout.StairFlights; l++)
            {
                var r = DungeonLayout.StairLandingRect(room, l);
                float y = top - DungeonLayout.StairDrop * l;
                float wallX = l % 2 == 1 ? c.x + hx - 0.15f : c.x - hx + 0.15f;
                if (y < hubCeiling) continue;
                Props.WallTorch(lights, new Vector3(wallX, y + 2.4f, r.center.y), new Vector3(l % 2 == 1 ? -1f : 1f, 0f, 0f), false, theme.TorchColor);
            }
            Props.WallTorch(lights, new Vector3(c.x - hx + 0.15f, top - 2.2f, c.z + DungeonLayout.StairLaneZ(0)), Vector3.right, false, theme.TorchColor);

            var gate = DungeonLayout.StairLandingRect(room, 0);
            foreach (var post in new[] { new Vector3(gate.xMin - 0.6f, top, c.z + e + 0.5f), new Vector3(gate.xMax + 0.4f, top, c.z + e + 0.5f) })
            {
                structure.AddBox(post + Vector3.up * StairPostHeight / 2f, new Vector3(StairPostWidth, StairPostHeight, StairPostWidth), Mat.StoneWall);
                dressing.AddBox(post + Vector3.up * (StairPostHeight + 0.08f), new Vector3(StairPostWidth + 0.2f, 0.16f, StairPostWidth + 0.2f), Mat.Flagstone);
                Props.Brazier(lights, post + Vector3.up * (StairPostHeight + 0.16f), theme.TorchColor, false);
            }
            var exit = DungeonLayout.StairFlight(room, DungeonLayout.StairFlights - 1).low;
            foreach (float s in new[] { 1f, -1f })
                Props.Brazier(lights, new Vector3(c.x + hx + 1.6f, bottom, exit.z + s * 2.4f), theme.TorchColor, false);

            float exitX = c.x + hx - DungeonLayout.StairLanding, exitZ = exit.z + lane / 2f;
            DressStairMass(dressing, new Vector3(c.x - hx, bottom, c.z - hz), new Vector3(c.x - hx, bottom, c.z + hz), Vector3.left, hubCeiling);
            DressStairMass(dressing, new Vector3(c.x - hx, bottom, c.z + hz), new Vector3(c.x + hx, bottom, c.z + hz), Vector3.forward, hubCeiling);
            DressStairMass(dressing, new Vector3(c.x + hx, bottom, exitZ), new Vector3(c.x + hx, bottom, c.z + hz), Vector3.right, hubCeiling);
            DressStairMass(dressing, new Vector3(c.x - hx, bottom, c.z - hz), new Vector3(exitX, bottom, c.z - hz), Vector3.back, hubCeiling);
        }

        private static void DressStairMass(MeshKit.Batcher dressing, Vector3 from, Vector3 to, Vector3 outward, float ceiling)
        {
            var run = to - from;
            float len = run.magnitude, floor = from.y;
            var rot = Quaternion.LookRotation(run / len, Vector3.up);
            var mid = (from + to) / 2f;
            dressing.AddBox(mid + outward * 0.06f + Vector3.up * ((MassPlinth - MassSink) / 2f), new Vector3(0.12f, MassPlinth + MassSink, len + 0.24f), Mat.Marble, rot);
            dressing.AddBox(new Vector3(mid.x, ceiling - (MassCornice - MassSink) / 2f, mid.z) + outward * 0.09f, new Vector3(0.18f, MassCornice + MassSink, len + 0.36f), Mat.Marble, rot);

            int bays = Mathf.Max(1, Mathf.RoundToInt(len / MassPilasterGap));
            float shaftBottom = floor + MassPlinth, shaftTop = ceiling - MassCornice - 0.2f;
            for (int i = 0; i <= bays; i++)
            {
                var at = Vector3.Lerp(from, to, Mathf.Lerp(0.04f, 0.96f, (float)i / bays));
                dressing.AddBox(new Vector3(at.x, (shaftBottom + shaftTop) / 2f, at.z) + outward * 0.08f, new Vector3(0.16f, shaftTop - shaftBottom + MassSink * 2f, MassPilasterWidth), Mat.StoneWall, rot);
                dressing.AddBox(new Vector3(at.x, shaftTop + 0.1f + MassSink / 2f, at.z) + outward * 0.12f, new Vector3(0.24f, 0.2f + MassSink, MassPilasterWidth + 0.2f), Mat.Marble, rot);
                dressing.AddBox(new Vector3(at.x, shaftBottom + 0.12f - MassSink / 2f, at.z) + outward * 0.11f, new Vector3(0.22f, 0.24f + MassSink, MassPilasterWidth + 0.14f), Mat.Marble, rot);
            }
        }

        private static void DressUnder(DungeonLayout.Room room, MeshKit.Batcher dressing, Transform lights, System.Random rng)
        {
            var c = room.Center;
            if (room.Under) UnderRunes(room, rng);
            float hx = room.Size.x / 2f - 1f, hz = room.Size.y / 2f - 1f;
            for (int i = 0; i < 6; i++)
            {
                var at = c + new Vector3((float)(rng.NextDouble() * 2.0 - 1.0) * hx, 0f, (float)(rng.NextDouble() * 2.0 - 1.0) * hz);
                if (room.Feature == RoomFeature.Undervault && DungeonLayout.InWell(room, at, 1f)) continue;
                if (DungeonLayout.NearDoor(room, at)) continue;
                dressing.AddBox(at + Vector3.up * 0.06f, new Vector3(0.5f + (float)rng.NextDouble() * 0.6f, 0.12f, 0.12f), Mat.Bone, Quaternion.Euler(0f, (float)rng.NextDouble() * 180f, 0f));
            }
            if (room.Feature != RoomFeature.Underward || room.FeatureSpots.Count == 0) return;
            var inward = (c - room.FeatureSpots[0]).normalized;
            var across = new Vector3(-inward.z, 0f, inward.x);
            foreach (float s in new[] { 1f, -1f })
                Props.Brazier(lights, room.FeatureSpots[0] + across * (s * 2.4f) + inward * 0.4f, theme.TorchColor, false);
        }
    }
}
