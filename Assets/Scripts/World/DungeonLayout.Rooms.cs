using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonLayout
    {
        public static RoomFeature ForcedMechanicRoom;

        public const float MechanicRoomChance = 0.4f, MineBeamLane = 3.4f;

        public readonly struct RoomFrame
        {
            public readonly Vector3 Center, Back, Across;
            public readonly float HalfBack, HalfAcross;

            public RoomFrame(Room room)
            {
                int entry = 0;
                for (int s = 0; s < 4; s++) if (room.Doors[s]) entry = s;
                Center = room.Center;
                Back = -new Vector3(Dir[entry].x, 0f, Dir[entry].y);
                Across = new Vector3(-Back.z, 0f, Back.x);
                bool alongZ = entry == 0 || entry == 2;
                HalfBack = (alongZ ? room.Size.y : room.Size.x) / 2f;
                HalfAcross = (alongZ ? room.Size.x : room.Size.y) / 2f;
            }

            public Vector3 At(float across, float back) => Center + Across * across + Back * back;
        }

        public static bool MechanicRoom(RoomFeature f) => f == RoomFeature.PilloryYard || f == RoomFeature.OssuaryMaze || f == RoomFeature.BloodwellAltar || f == RoomFeature.ClockworkHall;

        public static bool MechanicBuilt(RoomFeature f) => MechanicRoom(f) || f == RoomFeature.CollapsedMine;

        public static string MechanicLabel(RoomFeature f) => f == RoomFeature.PilloryYard ? "PILLORY" : f == RoomFeature.OssuaryMaze ? "OSSUARY" : f == RoomFeature.BloodwellAltar ? "BLOODWELL" : f == RoomFeature.ClockworkHall ? "CLOCKWORK" : null;

        private static bool MechanicHost(Room r)
        {
            if (r.Kind != RoomKind.Side || r.Feature != RoomFeature.None || r.Peaceful || r.Cellar || r.Holes.Count != 0) return false;
            int doors = 0;
            for (int s = 0; s < 4; s++) if (r.Doors[s]) doors++;
            return doors == 1;
        }

        private static void AssignMechanicRooms(DungeonLayout layout, List<Room> sides)
        {
            var rng = new System.Random(layout.Seed ^ 0x6d3c);
            var hosts = sides.FindAll(MechanicHost);
            if (hosts.Count == 0) return;
            int act = DungeonDirector.Act(layout.Depth);
            var pool = new List<RoomFeature>();
            bool forced = ForcedMechanicRoom != RoomFeature.None;
            if (forced) pool.Add(ForcedMechanicRoom);
            else
            {
                if (act <= 1) pool.Add(RoomFeature.PilloryYard);
                if (act >= 1 && act <= 2) pool.Add(RoomFeature.CollapsedMine);
                if (act >= 2 && act <= 3) pool.Add(RoomFeature.OssuaryMaze);
                if (act >= 3) pool.Add(RoomFeature.BloodwellAltar);
                pool.Add(RoomFeature.ClockworkHall);
            }
            Shuffle(pool, rng);
            Shuffle(hosts, rng);
            int next = 0;
            foreach (var host in hosts)
            {
                if (next >= pool.Count) break;
                if (!forced && rng.NextDouble() > MechanicRoomChance) continue;
                PlaceMechanicRoom(layout, host, pool[next++]);
            }
        }

        private static void Shuffle<T>(List<T> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private static void PlaceMechanicRoom(DungeonLayout layout, Room room, RoomFeature feature)
        {
            room.Feature = feature;
            var f = new RoomFrame(room);
            float hb = f.HalfBack;
            switch (feature)
            {
                case RoomFeature.PilloryYard:
                    room.FeatureSpots.Add(f.At(0f, hb * 0.2f));
                    for (int k = -1; k <= 1; k++) room.FeatureSpots.Add(f.At(k * 3.4f, hb - 1.8f));
                    break;
                case RoomFeature.OssuaryMaze:
                    room.FeatureSpots.Add(OssuaryMaze.Of(room).HeartAt);
                    break;
                case RoomFeature.BloodwellAltar:
                    room.FeatureSpots.Add(f.At(0f, hb - 2.6f));
                    break;
                case RoomFeature.ClockworkHall:
                    room.FeatureSpots.Add(f.At(0f, hb - 1.8f));
                    room.FeatureSpots.Add(f.At(-3.2f, hb * 0.1f));
                    room.FeatureSpots.Add(f.At(3.2f, hb * 0.1f));
                    room.FeatureSpots.Add(f.At(0f, hb * 0.45f));
                    break;
                case RoomFeature.CollapsedMine:
                    room.FeatureSpots.Add(f.At(-(f.HalfAcross - 1.9f), hb * 0.1f));
                    room.FeatureSpots.Add(f.At(f.HalfAcross - 1.9f, hb * 0.1f));
                    foreach (float side in new[] { -1f, 1f })
                    {
                        if (layout.Deadfalls.Count >= MaxDeadfalls) break;
                        var at = f.At(side * MineBeamLane, hb * 0.55f);
                        at.y = room.Center.y;
                        layout.Deadfalls.Add(new Deadfall { At = at, Along = f.Back });
                    }
                    break;
            }
        }
    }
}
