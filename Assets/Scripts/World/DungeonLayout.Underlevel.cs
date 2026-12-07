using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonLayout
    {
        public const float UnderDepth = 21.6f, UnderLine = -15f, UnderHeight = 6f, UnderRoomHeight = 5f, UnderRoomSize = 13f, UnderGap = 8f;
        public const float StairLane = 3f, StairRun = 12f, StairLanding = 3f, StairWall = 0.5f, StairHallX = 30f, StairHallZ = 24f;
        public const int StairFlights = 3;
        public static readonly Vector2 UnderHubSize = new Vector2(28f, 20f);

        public static float StairDrop => UnderDepth / StairFlights;
        public static float WellHalfX => StairRun / 2f + StairLanding;
        public static float WellHalfZ => StairLane * StairFlights / 2f;
        public static bool ForceUnderlevel;

        public static float UnderlevelChance(int depth) => depth < 1 ? 0f : 0.5f;

        public Room Stairwell, Undervault;

        public bool InUnderlevel(Vector3 p)
        {
            var hub = Undervault;
            if (hub == null || p.y >= UnderLine || p.y < hub.Center.y - 3f) return false;
            float reachX = UnderHubSize.x / 2f + UnderGap + UnderRoomSize, reachZ = UnderHubSize.y / 2f + UnderGap + UnderRoomSize;
            return Mathf.Abs(p.x - hub.Center.x) < reachX && Mathf.Abs(p.z - hub.Center.z) < reachZ;
        }

        public static float StairLaneZ(int flight) => WellHalfZ - StairLane * (flight + 0.5f);

        public static (Vector3 high, Vector3 low) StairFlight(Room host, int flight)
        {
            float sign = flight % 2 == 0 ? 1f : -1f;
            float z = StairLaneZ(flight);
            var high = host.Center + new Vector3(-sign * StairRun / 2f, -StairDrop * flight, z);
            var low = host.Center + new Vector3(sign * StairRun / 2f, -StairDrop * (flight + 1), z);
            return (high, low);
        }

        public static Rect StairLandingRect(Room host, int landing)
        {
            float sign = landing % 2 == 0 ? -1f : 1f;
            float x0 = host.Center.x + sign * (StairRun / 2f + StairLanding / 2f) - StairLanding / 2f;
            if (landing == 0) return new Rect(x0, host.Center.z + StairLaneZ(0) - StairLane / 2f, StairLanding, StairLane);
            float zTop = host.Center.z + StairLaneZ(landing - 1) + StairLane / 2f;
            return new Rect(x0, zTop - StairLane * 2f, StairLanding, StairLane * 2f);
        }

        public static Bounds[] StairMassVolumes(Room host)
        {
            float bottom = host.Center.y - UnderDepth, upper = WellHalfZ - StairLane * 2f, lowRampEnd = StairRun * 0.2f;
            var lanes = new Bounds(new Vector3(host.Center.x, bottom + 2.25f, host.Center.z + (upper + WellHalfZ) / 2f), new Vector3(WellHalfX * 2f - 0.2f, 5f, WellHalfZ - upper - 0.2f));
            float footX0 = host.Center.x - WellHalfX + 0.1f, footX1 = host.Center.x + lowRampEnd;
            var foot = new Bounds(new Vector3((footX0 + footX1) / 2f, bottom + 0.65f, host.Center.z + StairLaneZ(StairFlights - 1)), new Vector3(footX1 - footX0, 2.3f, StairLane - 0.2f));
            return new[] { lanes, foot };
        }

        public static bool InWell(Room room, Vector3 p, float margin)
        {
            var d = p - room.Center;
            return Mathf.Abs(d.x) < WellHalfX + StairWall + margin && Mathf.Abs(d.z) < WellHalfZ + StairWall + margin;
        }

        private static void ShapeStairwell(Room room)
        {
            room.Size = new Vector2(Mathf.Max(room.Size.x, StairHallX), Mathf.Max(room.Size.y, StairHallZ));
            room.Height = Mathf.Max(room.Height, 8f);
        }

        private static void PlaceUnderlevel(DungeonLayout layout, System.Random rng, int depth)
        {
            var host = layout.Rooms.Find(r => r.Feature == RoomFeature.Stairwell);
            if (host == null) return;
            host.EnemySpawns.RemoveAll(p => InWell(host, p, 1.4f));
            layout.Stairwell = host;

            var hub = new Room
            {
                Id = layout.Rooms.Count,
                Kind = RoomKind.Combat,
                Cell = host.Cell,
                Center = host.Center + Vector3.down * UnderDepth,
                Size = UnderHubSize,
                Height = UnderHeight,
                DecorSeed = rng.Next(),
                Feature = RoomFeature.Undervault,
                Under = true,
            };
            layout.Rooms.Add(hub);
            layout.Undervault = hub;
            float ix = UnderHubSize.x / 2f - 2.2f, iz = UnderHubSize.y / 2f - 2.2f;
            foreach (var (sx, sz) in new[] { (-1f, 1f), (1f, 1f), (-1f, -1f), (1f, -1f) })
                hub.FeatureSpots.Add(hub.Center + new Vector3(sx * ix, 0f, sz * iz));

            for (int side = 0; side < 4; side++)
            {
                var d = Dir[side];
                float spread = (d.x != 0 ? UnderHubSize.x : UnderHubSize.y) / 2f + UnderGap + UnderRoomSize / 2f;
                var room = new Room
                {
                    Id = layout.Rooms.Count,
                    Kind = RoomKind.Combat,
                    Cell = host.Cell,
                    Center = hub.Center + new Vector3(d.x, 0f, d.y) * spread,
                    Size = new Vector2(UnderRoomSize, UnderRoomSize),
                    Height = UnderRoomHeight,
                    DecorSeed = rng.Next(),
                    Feature = RoomFeature.Underward,
                    Under = true,
                };
                layout.Rooms.Add(room);
                Connect(layout, hub, room, side);
                room.FeatureSpots.Add(room.Center + new Vector3(d.x, 0f, d.y) * (UnderRoomSize / 2f - 2.4f));
                int guards = 3 + rng.Next(2) + Mathf.Min(depth / 3, 2);
                for (int i = 0, tries = 0; i < guards && tries < 40; tries++)
                {
                    var p = room.Center + new Vector3((float)(rng.NextDouble() - 0.5) * (UnderRoomSize - 4f), 0.1f, (float)(rng.NextDouble() - 0.5) * (UnderRoomSize - 4f));
                    if (NearDoor(room, p)) continue;
                    room.EnemySpawns.Add(p);
                    i++;
                }
            }

            int hubGuards = 3 + Mathf.Min(depth / 2, 3);
            for (int i = 0, tries = 0; i < hubGuards && tries < 60; tries++)
            {
                var p = hub.Center + new Vector3((float)(rng.NextDouble() - 0.5) * (UnderHubSize.x - 4f), 0.1f, (float)(rng.NextDouble() - 0.5) * (UnderHubSize.y - 4f));
                if (InWell(hub, p, 1.4f) || NearDoor(hub, p)) continue;
                hub.EnemySpawns.Add(p);
                i++;
            }
        }
    }
}
