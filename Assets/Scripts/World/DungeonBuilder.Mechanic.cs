using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        private static void DressMechanicRoom(DungeonLayout.Room room, MeshKit.Batcher structure, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            var f = new DungeonLayout.RoomFrame(room);
            switch (room.Feature)
            {
                case RoomFeature.PilloryYard: DressPillory(room, f, b, lights, rng); break;
                case RoomFeature.CollapsedMine: DressMine(room, f, structure, b, lights, rng); break;
                case RoomFeature.OssuaryMaze: DressMaze(room, structure, b, lights); break;
                case RoomFeature.BloodwellAltar: DressBloodwell(room, f, b, lights); break;
                case RoomFeature.ClockworkHall: DressClockwork(room, f, structure, b, lights); break;
                case RoomFeature.FloodgateLock: DressFloodgate(room, f, b, lights); break;
                case RoomFeature.GibbetCages: DressGibbet(room, f, b, lights); break;
                case RoomFeature.AlchemistWorkshop: DressWorkshop(room, f, b, lights); break;
                case RoomFeature.GhoulKennel: DressKennel(room, f, structure, b, lights); break;
                case RoomFeature.OssuaryLift: DressLift(room, f, structure, b, lights); break;
                case RoomFeature.WardingBell: DressWardingBell(room, f, b, lights); break;
                case RoomFeature.ScryingPool: DressScryingPool(room, f, b, lights); break;
                case RoomFeature.PressureVault: DressPressureVault(room, f, b, lights); break;
            }
        }

        private static void DressPillory(DungeonLayout.Room room, DungeonLayout.RoomFrame f, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            var rot = Quaternion.LookRotation(f.Back);
            var straw = new Color(0.55f, 0.45f, 0.22f);
            for (int k = 1; k <= 3; k++)
            {
                var spot = room.FeatureSpots[k];
                var at = spot - f.Back * 0.85f;
                foreach (float s in new[] { -1f, 1f })
                    b.AddBox(at + f.Across * s * 0.95f + Vector3.up * 0.8f, new Vector3(0.2f, 1.6f, 0.2f), Mat.Wood, rot);
                b.AddBox(at + Vector3.up * 1.0f, new Vector3(2.1f, 0.16f, 0.2f), Mat.Wood, rot);
                b.AddBox(at + Vector3.up * 1.3f, new Vector3(2.1f, 0.16f, 0.2f), Mat.Wood, rot);
                b.AddBox(at + f.Across * 1.0f + Vector3.up * 1.15f, new Vector3(0.14f, 0.24f, 0.28f), Mat.Steel, rot);
                b.AddBox(spot + Vector3.up * 0.015f, new Vector3(2.2f, 0.03f, 2.2f), Mat.Cloth, straw, Quaternion.Euler(0f, k * 23f, 0f));
                for (int i = 0; i < 4; i++)
                    b.AddBox(spot + f.Across * ((float)rng.NextDouble() - 0.5f) * 2f + f.Back * ((float)rng.NextDouble() - 0.5f) * 1.6f + Vector3.up * 0.04f, new Vector3(0.22f, 0.06f, 0.07f), Mat.Bone, Quaternion.Euler(0f, (float)rng.NextDouble() * 180f, 0f));
            }
            b.AddBox(room.FeatureSpots[0] + Vector3.up * 0.015f, new Vector3(1.6f, 0.03f, 1.6f), Mat.Dark);
            var amber = new Color(1f, 0.6f, 0.3f);
            Props.Candelabra(lights, b, f.At(f.HalfAcross - 1.6f, -f.HalfBack * 0.4f), amber);
            Props.Candelabra(lights, b, f.At(-(f.HalfAcross - 1.6f), -f.HalfBack * 0.4f), amber);
        }

        private static void DressMine(DungeonLayout.Room room, DungeonLayout.RoomFrame f, MeshKit.Batcher structure, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            var start = room.FeatureSpots[0];
            var run = room.FeatureSpots[1] - start;
            float len = run.magnitude;
            var dir = run / len;
            var rot = Quaternion.LookRotation(dir);
            var mid = start + run / 2f;
            foreach (float s in new[] { -1f, 1f })
                b.AddBox(mid + f.Back * s * 0.45f + Vector3.up * 0.07f, new Vector3(0.1f, 0.1f, len), Mat.Steel, rot);
            for (float u = 0.3f; u < len; u += 0.9f)
                b.AddBox(start + dir * u + Vector3.up * 0.02f, new Vector3(0.2f, 0.06f, 1.5f), Mat.Wood, rot);
            float beamBack = f.HalfBack * 0.55f;
            foreach (float side in new[] { -1f, 1f })
            {
                float laneAcross = side * DungeonLayout.MineBeamLane;
                float reach = DungeonLayout.CorridorWidth / 2f;
                foreach (float edge in new[] { -1f, 1f })
                    structure.AddBox(f.At(laneAcross + edge * reach, beamBack) + Vector3.up * 1.6f, new Vector3(0.28f, 3.2f, 0.28f), Mat.Wood);
                b.AddBox(f.At(laneAcross, beamBack) + Vector3.up * 3.2f, new Vector3(reach * 2f + 0.5f, 0.3f, 0.3f), Mat.Wood, Quaternion.LookRotation(f.Back));
            }
            for (int i = 0; i < 9; i++)
            {
                float across = ((float)rng.NextDouble() - 0.5f) * (f.HalfAcross * 2f - 3f);
                float back = f.HalfBack * (0.3f + (float)rng.NextDouble() * 0.7f);
                float size = 0.25f + (float)rng.NextDouble() * 0.4f;
                b.AddBox(f.At(across, back) + Vector3.up * size / 2f, new Vector3(size, size, size * 1.2f), Mat.Rubble, Quaternion.Euler(0f, (float)rng.NextDouble() * 180f, 0f));
            }
            for (int i = 0; i < 5; i++)
                b.AddBox(f.At(-f.HalfAcross + 1.2f + i * 0.35f, f.HalfBack * 0.1f + 1.1f) + Vector3.up * 0.1f, new Vector3(0.2f, 0.2f, 0.2f), Mat.Gold, Quaternion.Euler(0f, i * 37f, 0f));
            Props.Brazier(lights, f.At(0f, f.HalfBack * 0.25f), new Color(1f, 0.55f, 0.25f), false);
        }

        private static void DressMaze(DungeonLayout.Room room, MeshKit.Batcher structure, MeshKit.Batcher b, Transform lights)
        {
            var m = OssuaryMaze.Of(room);
            var f = m.Frame;
            var rot = Quaternion.LookRotation(f.Back);
            float t = OssuaryMaze.WallThickness;
            var skull = MeshKit.Ball(0.15f, 6, 4);
            for (int r = 0; r < m.Rows; r++)
            {
                float back = m.BackStart + (r + 0.5f) * m.CellBack;
                for (int c = 0; c < m.Cols - 1; c++)
                {
                    if (m.OpenAcross[c, r]) continue;
                    float across = (c + 0.5f - (m.Cols - 1) / 2f) * m.CellAcross;
                    BoneWall(structure, b, skull, f.At(across, back), new Vector3(t, OssuaryMaze.WallHeight, m.CellBack + t), rot, f.Back);
                }
            }
            for (int r = 0; r < m.Rows; r++)
            {
                float back = m.BackStart + r * m.CellBack;
                for (int c = 0; c < m.Cols; c++)
                {
                    if (r > 0 ? m.OpenBack[c, r - 1] : c == m.Start.x) continue;
                    float across = (c - (m.Cols - 1) / 2f) * m.CellAcross;
                    BoneWall(structure, b, skull, f.At(across, back), new Vector3(m.CellAcross + t, OssuaryMaze.WallHeight, t), rot, f.Across);
                }
            }
            for (int i = 0; i + 1 < m.Solution.Count; i += 2)
            {
                var cell = m.Solution[i];
                var next = m.Solution[i + 1];
                var toward = (m.CellCenter(next.x, next.y) - m.CellCenter(cell.x, cell.y)).normalized;
                if (!NicheSide(m, cell, next, out var side, out float reach)) continue;
                MazeNiche.Build(lights, m.CellCenter(cell.x, cell.y) + side * (reach - t / 2f), -side, toward);
            }
            var heart = m.HeartAt;
            b.Add(MeshKit.Cylinder(1.6f, 1.6f, 0.03f, 20), Mat.Gold, Matrix4x4.TRS(heart + Vector3.up * 0.02f, Quaternion.identity, Vector3.one));
            b.Add(MeshKit.Cylinder(1.4f, 1.4f, 0.03f, 20), Mat.Dark, Matrix4x4.TRS(heart + Vector3.up * 0.035f, Quaternion.identity, Vector3.one));
            foreach (float s in new[] { -1f, 1f })
                Props.Brazier(lights, heart + f.Across * s * 1.9f, new Color(0.5f, 0.85f, 1f), false);
        }

        private static bool NicheSide(OssuaryMaze m, Vector2Int cell, Vector2Int next, out Vector3 side, out float reach)
        {
            var f = m.Frame;
            var steps = new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            foreach (var s in steps)
            {
                var n = cell + s;
                if (n == next) continue;
                bool inside = n.x >= 0 && n.x < m.Cols && n.y >= 0 && n.y < m.Rows;
                bool closed = inside ? !m.Open(cell, n) : !(s.y < 0 && cell.x == m.Start.x);
                if (!closed) continue;
                bool across = s.x != 0;
                side = (across ? f.Across * s.x : f.Back * s.y);
                reach = (across ? m.CellAcross : m.CellBack) / 2f;
                return true;
            }
            side = Vector3.zero;
            reach = 0f;
            return false;
        }

        private static void BoneWall(MeshKit.Batcher structure, MeshKit.Batcher b, Mesh skull, Vector3 center, Vector3 size, Quaternion rot, Vector3 longAxis)
        {
            structure.AddBox(center + Vector3.up * size.y / 2f, size, Mat.Bone, rot);
            b.AddBox(center + Vector3.up * (size.y + 0.08f), new Vector3(size.x + 0.1f, 0.16f, size.z + 0.1f), Mat.Dark, rot);
            float length = Mathf.Max(size.x, size.z);
            for (float u = -length / 2f + 0.5f; u <= length / 2f - 0.4f; u += 0.8f)
                b.Add(skull, Mat.Bone, Matrix4x4.TRS(center + longAxis * u + Vector3.up * (size.y + 0.25f), rot, Vector3.one));
            for (float u = -length / 2f + 0.2f; u <= length / 2f - 0.1f; u += 0.9f)
                b.AddBox(center + longAxis * u + Vector3.up * size.y / 2f, size.x > size.z ? new Vector3(0.14f, size.y, size.z + 0.16f) : new Vector3(size.x + 0.16f, size.y, 0.14f), Mat.Bone, rot);
        }

        private static void DressBloodwell(DungeonLayout.Room room, DungeonLayout.RoomFrame f, MeshKit.Batcher b, Transform lights)
        {
            var rot = Quaternion.LookRotation(f.Back);
            float wellBack = f.HalfBack - 2.6f;
            float length = wellBack + f.HalfBack - 3.2f;
            b.AddBox(f.At(0f, (wellBack - f.HalfBack + 3.2f) / 2f), new Vector3(0.6f, 0.02f, length), Mat.Cloth, new Color(0.38f, 0.04f, 0.05f), rot);
            var skull = MeshKit.Ball(0.14f, 6, 4);
            var well = room.FeatureSpots[0];
            for (int i = 0; i < 9; i++)
            {
                float a = i * 40f * Mathf.Deg2Rad;
                b.Add(skull, Mat.Bone, Matrix4x4.TRS(well + new Vector3(Mathf.Cos(a), 0.14f, Mathf.Sin(a)) * 1.7f, Quaternion.Euler(0f, i * 40f, 0f), Vector3.one));
            }
            var red = new Color(1f, 0.2f, 0.15f);
            Props.Candelabra(lights, b, f.At(f.HalfAcross - 1.6f, f.HalfBack - 1.6f), red);
            Props.Candelabra(lights, b, f.At(-(f.HalfAcross - 1.6f), f.HalfBack - 1.6f), red);
            Props.Candelabra(lights, b, f.At(f.HalfAcross - 1.6f, -f.HalfBack * 0.3f), red);
            Props.Candelabra(lights, b, f.At(-(f.HalfAcross - 1.6f), -f.HalfBack * 0.3f), red);
        }

        private static void DressClockwork(DungeonLayout.Room room, DungeonLayout.RoomFrame f, MeshKit.Batcher structure, MeshKit.Batcher b, Transform lights)
        {
            for (int i = 1; i < room.FeatureSpots.Count; i++)
            {
                var spot = room.FeatureSpots[i];
                structure.Add(MeshKit.Cylinder(0.38f, 0.38f, room.Height, 10), Mat.Steel, Matrix4x4.TRS(spot + Vector3.up * room.Height / 2f, Quaternion.identity, Vector3.one));
                b.Add(MeshKit.Cylinder(ClockworkHall.Reach + 0.25f, ClockworkHall.Reach + 0.25f, 0.03f, 28), Mat.Gold, Matrix4x4.TRS(spot + Vector3.up * 0.015f, Quaternion.identity, Vector3.one));
                b.Add(MeshKit.Cylinder(ClockworkHall.Reach + 0.05f, ClockworkHall.Reach + 0.05f, 0.03f, 28), Mat.Dark, Matrix4x4.TRS(spot + Vector3.up * 0.03f, Quaternion.identity, Vector3.one));
                ClockworkPillar.Build(lights, spot, i);
            }
            b.AddBox(room.FeatureSpots[0] + Vector3.up * 0.015f, new Vector3(2.6f, 0.03f, 2f), Mat.Gold, Quaternion.LookRotation(f.Back));
            var brass = new Color(1f, 0.75f, 0.35f);
            Props.Candelabra(lights, b, f.At(f.HalfAcross - 1.5f, -f.HalfBack * 0.4f), brass);
            Props.Candelabra(lights, b, f.At(-(f.HalfAcross - 1.5f), -f.HalfBack * 0.4f), brass);
        }
    }
}
