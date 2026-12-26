using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.World
{
    public enum RoomKind { Start, Combat, Side, Boss }

    public enum RoomFeature { None, GreatHall, Chasm, Crypt, Vault, Fountain, Gallery, SunkenCourt, Cistern, Pendulums, Ritual, Library, Pyre, Gauntlet, Treasury, Beggar, Proving, Armoury, Mirror, Terrace, Ziggurat, Oath, Lightless, Panoply, Statues, Chimes, Mirrors, Scales, Draught, Mezzanine, Belfry, Undercroft, Ruin, Rampart, Crucible, Descent, Stairwell, Undervault, Underward, Annex, Lavafield, Sinkhole, PilloryYard, CollapsedMine, OssuaryMaze, BloodwellAltar, ClockworkHall, FloodgateLock, GibbetCages, AlchemistWorkshop, GhoulKennel, OssuaryLift, WardingBell, ScryingPool, PressureVault }

    public enum BossArena : byte { Colonnade = 0, Dais = 1, Ruins = 2 }

    public enum BossQuirk : byte { None = 0, Pylons = 1, Ballistas = 2, Chandelier = 3, Sanctum = 4 }

    public class WallHole
    {
        public const float Width = 2.4f, Height = 2.8f, NicheDepth = 3.6f;
        public int Side;

        public float Along;

        public bool Breach;

        public bool Lever;
    }

    public partial class DungeonLayout
    {
        public const float CellSize = 40f;

        public const int VaultLevers = 3;

        public static int HiddenLevers(int depth) => depth < 2 ? 0 : depth < 5 ? 1 : depth < 8 ? 2 : VaultLevers;

        public const float CorridorWidth = 4.6f;
        public const float CorridorHeight = 4.4f;

        public class Room
        {
            public int Id;
            public RoomKind Kind;

            public bool Peaceful;

            public bool Cellar;

            public bool Under;

            public Room AnnexHost;
            public Rect Passage;
            public float PassageHeight;
            public bool PassageAlongX;
            public readonly List<Opening> Openings = new List<Opening>();
            public Vector3 HatchSpot;
            public Vector3 CellarCenter => new Vector3(HatchSpot.x, Center.y - CellarDrop, HatchSpot.z);

            public BossArena Arena;
            public BossQuirk Quirk;

            public readonly List<(Rect r, float h)> Raised = new List<(Rect, float)>();
            public readonly List<Rect> Rocks = new List<Rect>();
            public readonly List<Masonry> Stonework = new List<Masonry>();
            public readonly List<(Vector3 at, Vector3 along)> Gaps = new List<(Vector3 at, Vector3 along)>();

            public readonly List<(Vector3 low, Vector3 high, float w)> Ramps = new List<(Vector3, Vector3, float)>();

            public readonly List<(Rect r, float h)> Decks = new List<(Rect, float)>();

            public readonly List<(Rect r, float y)> Tiers = new List<(Rect, float)>();

            public readonly List<(Vector3 low, Vector3 high, float w)> Flights = new List<(Vector3, Vector3, float)>();

            public float RaisedAt(Vector3 p)
            {
                if (Tiers.Count > 0) return DescentY(this, p);
                float h = 0f;
                foreach (var (r, top) in Raised) if (r.Contains(new Vector2(p.x, p.z)) && top > h) h = top;
                return h;
            }

            public bool Special => SpecialFeature(Feature);
            public Vector2Int Cell;
            public Vector3 Center;

            public Vector2 Size;
            public float Height;

            public readonly bool[] Doors = new bool[4];
            public readonly List<Vector3> EnemySpawns = new List<Vector3>();

            public int DecorSeed;

            public RoomFeature Feature;

            public readonly List<Vector3> FeatureSpots = new List<Vector3>();

            public Rect Pit;
            public Rect Shaft;
            public Rect Hollow => Shaft.width > 0f ? Shaft : Pit;

            public readonly List<int> Balconies = new List<int>();
            public Rect Low;
            public LavaShape Lava;

            public Room VaultHost;

            public readonly List<WallHole> Holes = new List<WallHole>();

            public WallHole HoleOn(int side) => Holes.Find(h => h.Side == side);

            public Vector3 HoleFace(WallHole h)
            {
                var d = Dir[h.Side];
                bool alongX = h.Side == 0 || h.Side == 2;
                float half = (alongX ? Size.y : Size.x) / 2f;
                return Center + new Vector3(d.x, 0f, d.y) * half + (alongX ? new Vector3(h.Along, 0f, 0f) : new Vector3(0f, 0f, h.Along));
            }

            public static Vector3 HoleOutward(WallHole h) => new Vector3(Dir[h.Side].x, 0f, Dir[h.Side].y);

            public Rect Bounds => new Rect(Center.x - Size.x / 2f, Center.z - Size.y / 2f, Size.x, Size.y);

            public bool Contains(Vector3 p, float margin = 0f)
            {
                if ((p.y < UnderLine) != Under) return false;
                return Mathf.Abs(p.x - Center.x) <= Size.x / 2f + margin && Mathf.Abs(p.z - Center.z) <= Size.y / 2f + margin;
            }
        }

        public struct Link
        {
            public int A, B;
            public int Dir;
        }

        public static readonly Vector2Int[] Dir = { new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(0, -1), new Vector2Int(-1, 0) };

        public struct FlameTrap { public Vector3 At, Across; public int Phase; }
        public readonly List<FlameTrap> FlameTraps = new List<FlameTrap>();

        public struct TripWire { public Vector3 At, Across; public bool High; }
        public readonly List<TripWire> TripWires = new List<TripWire>();
        public const float TripLowHeight = 0.32f, TripHighHeight = 1.25f;

        public static float TripWireChance(int depth) => Mathf.Min(0.5f, 0.15f + 0.05f * depth);

        public Vector3? PeddlerSpot;

        public const float CellarDrop = 14f, CellarSize = 9f, CellarHeight = 3.6f, LiftDrop = 12f, LiftAlcove = 6.4f, LiftAlcoveHeight = 3.4f;
        public static float CellarChance(int depth) => depth < 1 ? 0f : 0.45f;

        public bool InCellar(Vector3 p)
        {
            foreach (var r in Rooms)
            {
                if (!r.Cellar) continue;
                var c = r.CellarCenter;
                if (Mathf.Abs(p.x - c.x) < CellarSize / 2f + 1f && Mathf.Abs(p.z - c.z) < CellarSize / 2f + 1f && p.y > c.y - 2f && p.y < c.y + CellarHeight + 1f) return true;
            }
            return false;
        }
        public Vector3 PeddlerFacing;

        public readonly List<Room> Rooms = new List<Room>();
        public readonly List<Link> Links = new List<Link>();
        public int Seed { get; private set; }
        public int Depth { get; private set; }

        public Room StartRoom => Rooms[0];
        public Room BossRoom { get; private set; }

        public Vector3 PlayerSpawn => StartRoom.Center;
        public Vector3 BossSpawn
        {
            get { var p = BossRoom.Center + new Vector3(0f, 0f, BossRoom.Size.y * 0.2f); p.y = BossRoom.RaisedAt(p); return p; }
        }

        public Vector3 LiftSpot
        {
            get
            {
                if (BossRoom.Arena == BossArena.Dais && BossRoom.Raised.Count > 0)
                {
                    var (r, top) = BossRoom.Raised[0];
                    return new Vector3(r.center.x, top, r.center.y);
                }
                var p = BossRoom.Center;
                p.y = BossRoom.RaisedAt(p);
                return p;
            }
        }

        public Vector3 WaystonePosition
        {
            get
            {
                var c = StartRoom.Center;
                float hx = StartRoom.Size.x / 2f, hz = StartRoom.Size.y / 2f;
                for (int side = 0; side < 4; side++)
                {
                    if (StartRoom.Doors[side]) continue;
                    var d = Dir[side];
                    return c + new Vector3(d.x, 0f, d.y) * ((side == 0 || side == 2 ? hz : hx) - 1.2f);
                }
                return c + Vector3.forward * 4f;
            }
        }

        public Vector3 MerchantPosition
        {
            get
            {
                for (int side = 0; side < 4; side++)
                {
                    if (StartRoom.Doors[side]) continue;
                    var d = Dir[side];
                    return StartRoom.Center + new Vector3(d.x, 0f, d.y) * (StartRoom.Size.y / 2f - 1.6f);
                }
                return StartRoom.Center + Vector3.forward * 4f;
            }
        }

        public Vector3 PlayerSpawnFor(ulong clientId)
        {
            float angle = clientId * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
            return PlayerSpawn + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 2f + Vector3.up * 0.1f;
        }

        public Vector3 CorridorMidpoint(Link link)
        {
            var a = Rooms[link.A];
            var b = Rooms[link.B];
            var d = Dir[link.Dir];
            bool alongX = d.x != 0;
            var axis = new Vector3(d.x, 0f, d.y);
            var start = a.Center + axis * ((alongX ? a.Size.x : a.Size.y) / 2f + 0.8f);
            var end = b.Center - axis * ((alongX ? b.Size.x : b.Size.y) / 2f + 0.8f);
            return (start + end) / 2f;
        }

        public Room RoomAt(Vector3 position, float margin = 0.5f)
        {
            foreach (var room in Rooms)
            {
                if (room.Contains(position, margin)) return room;
            }
            return null;
        }

        public static DungeonLayout Generate(int seed, int depth)
        {
            if (seed == TutorialSeed) return Tutorial();

            for (int attempt = 0; attempt < 64; attempt++)
            {
                var layout = TryGenerate(seed + attempt * 7919, depth);
                if (layout != null)
                {
                    layout.Seed = seed;
                    return layout;
                }
            }

            Debug.LogError("[Dungeon] Could not generate a layout for seed " + seed);
            return TryGenerate(0, 0);
        }

        public const int TutorialSeed = int.MaxValue;

        public const int TutorialRooms = 10;

        public static DungeonLayout Tutorial()
        {
            var layout = new DungeonLayout { Depth = 0, Seed = TutorialSeed };
            var rng = new System.Random(0x7E57);
            Room previous = null;
            for (int i = 0; i < TutorialRooms; i++)
            {
                var kind = i == 0 ? RoomKind.Start : i == TutorialRooms - 1 ? RoomKind.Boss : RoomKind.Combat;
                var size = kind == RoomKind.Start ? new Vector2(14f, 14f) : kind == RoomKind.Boss ? new Vector2(30f, 30f)
                    : i == 4 || i == 8 ? new Vector2(22f, 22f) : new Vector2(18f, 18f);
                var room = new Room
                {
                    Id = i,
                    Kind = kind,
                    Cell = new Vector2Int(0, i),
                    Center = new Vector3(0f, 0f, i * CellSize),
                    Size = size,
                    Height = kind == RoomKind.Boss ? 12f : 6.5f,
                    DecorSeed = rng.Next(),
                };
                layout.Rooms.Add(room);
                if (previous != null) Connect(layout, previous, room, 0);
                previous = room;
            }
            layout.BossRoom = previous;
            previous.Arena = BossArena.Colonnade;
            previous.Quirk = BossQuirk.None;
            return layout;
        }

        private static DungeonLayout TryGenerate(int seed, int depth)
        {
            var rng = new System.Random(seed);
            var plan = PlanFor(depth);
            var rules = RulesFor(plan);
            var layout = new DungeonLayout { Depth = depth, Plan = plan };
            var occupied = new Dictionary<Vector2Int, Room>();

            int mainLength = 5 + Mathf.Min(depth, 3);
            if ((rules.LoopCount > 0 || plan == LayoutPlan.Cruciform) && mainLength > 5) mainLength--;
            var cell = Vector2Int.zero;
            int lastDir = 0;
            var main = new List<Room>();
            var inDir = new List<int>();

            Room previous = null;
            for (int i = 0; i <= mainLength; i++)
            {
                RoomKind kind = i == 0 ? RoomKind.Start : i == mainLength ? RoomKind.Boss : RoomKind.Combat;
                var room = AddRoom(layout, occupied, cell, kind, rng, rules);

                if (previous != null) Connect(layout, previous, room, lastDir);
                main.Add(room);
                inDir.Add(lastDir);
                previous = room;

                if (i == mainLength) break;

                var options = new List<int>();
                for (int d = 0; d < 4; d++)
                {
                    if (occupied.ContainsKey(cell + Dir[d])) continue;
                    if (FreeNeighbours(occupied, cell + Dir[d]) == 0 && i < mainLength - 1) continue;
                    for (int w = d == lastDir ? rules.Straight : rules.Turn; w > 0; w--) options.Add(d);
                }
                if (options.Count == 0) return null;

                lastDir = options[rng.Next(options.Count)];
                cell += Dir[lastDir];
            }

            layout.BossRoom = previous;

            var hosts = main.GetRange(1, main.Count - 2);
            int sideCount = 3 + (depth > 1 ? 1 : 0) + (depth > 4 ? 1 : 0) + rules.ExtraSides;
            if (rules.LoopCount > 0) layout.Loops = AddLoops(layout, occupied, main, hosts, rules, rng);
            if (plan == LayoutPlan.Cruciform) sideCount -= AddTransepts(layout, occupied, main, inDir, hosts, rules, rng);
            if (plan == LayoutPlan.Procession)
            {
                layout.Antechamber = main[main.Count - 2];
                sideCount -= AddWings(layout, occupied, main, inDir, sideCount, rng, rules);
            }
            for (int s = 0, tries = 0; s < sideCount && tries < 50; tries++)
            {
                var host = hosts[rng.Next(hosts.Count)];
                int d = rng.Next(4);
                var target = host.Cell + Dir[d];
                if (occupied.ContainsKey(target)) continue;

                if (IsNeighbour(target, layout.BossRoom.Cell)) continue;

                var side = AddRoom(layout, occupied, target, RoomKind.Side, rng, rules);
                Connect(layout, host, side, d);
                s++;
            }

            AssignFeatures(layout, rng);

            var arena = layout.BossRoom;
            if (arena != null)
            {
                arena.Arena = (BossArena)rng.Next(3);
                // The act openers fight with ankle-high threads, walls and charges that a raised step would break.
                if (arena.Arena == BossArena.Dais && DungeonDirector.OpensAct(depth)) arena.Arena = BossArena.Colonnade;
                arena.Quirk = depth == 0 ? BossQuirk.Ballistas : (BossQuirk)rng.Next(5);
                if (arena.Arena == BossArena.Dais)
                {
                    float half = 6f, th = 0.6f;
                    var bc = arena.Center + new Vector3(0f, 0f, arena.Size.y * 0.2f);
                    arena.Raised.Add((new Rect(bc.x - half, bc.z - half, half * 2f, half * 2f), th));
                    foreach (var dir in new[] { Vector3.left, Vector3.right, Vector3.back, Vector3.forward })
                        arena.Ramps.Add((bc + dir * (half + 2.2f), bc + dir * half + Vector3.up * th, 3.2f));
                }
            }
            PlacePeddler(layout, rng);
            AssignSpecialRooms(layout, rng);
            PlaceEnemySpawns(layout, rng, depth);
            PlaceFlameTraps(layout, rng);
            PlaceTripWires(layout, new System.Random(layout.Seed ^ 0x7121));
            PlaceWaterways(layout, new System.Random(layout.Seed ^ 0x3a7e));
            PlaceDeadfalls(layout, new System.Random(layout.Seed ^ 0x5d0f));
            PlaceRubble(layout, new System.Random(layout.Seed ^ 0x7b1e));
            PlaceUnderlevel(layout, new System.Random(layout.Seed ^ 0x0d0e), depth);
            PlaceAnnexes(layout, new System.Random(layout.Seed ^ 0x0a77), depth);
            return layout;
        }

        private static Room AddRoom(DungeonLayout layout, Dictionary<Vector2Int, Room> occupied, Vector2Int cell, RoomKind kind, System.Random rng, PlanRules rules)
        {
            Vector2 size;
            float height;
            switch (kind)
            {
                case RoomKind.Start: size = new Vector2(12f, 12f); height = 5f; break;
                case RoomKind.Boss: size = new Vector2(30f, 30f); height = 12f; break;
                case RoomKind.Side: size = new Vector2(Even(rng, 14, 18), Even(rng, 14, 18)); height = 5.5f; break;
                default: size = new Vector2(Even(rng, rules.MinSize, rules.MaxSize), Even(rng, rules.MinSize, rules.MaxSize)); height = rules.MinHeight + rng.Next(rules.MaxHeight - rules.MinHeight + 1); break;
            }

            var room = new Room
            {
                Id = layout.Rooms.Count,
                Kind = kind,
                Cell = cell,
                Center = new Vector3(cell.x * CellSize, 0f, cell.y * CellSize),
                Size = size,
                Height = height,
                DecorSeed = rng.Next(),
            };

            layout.Rooms.Add(room);
            occupied[cell] = room;
            return room;
        }

        private static void Connect(DungeonLayout layout, Room a, Room b, int dir)
        {
            a.Doors[dir] = true;
            b.Doors[(dir + 2) % 4] = true;
            layout.Links.Add(new Link { A = a.Id, B = b.Id, Dir = dir });
        }

        private static void AssignFeatures(DungeonLayout layout, System.Random rng)
        {
            AssignOtherFeatures(layout, rng);
            AssignHoles(layout, rng);

            foreach (var room in layout.Rooms)
            {
                if (room.Holes.Count == 0 || room.FeatureSpots.Count <= 1) continue;
                var keep = room.FeatureSpots.FindAll(spot =>
                {
                    foreach (var h in room.Holes)
                        if (Vector3.Distance(room.HoleFace(h), spot) < WallHole.Width / 2f + 2.8f) return false;
                    return true;
                });
                if (keep.Count > 0 && keep.Count < room.FeatureSpots.Count) { room.FeatureSpots.Clear(); room.FeatureSpots.AddRange(keep); }
            }
        }

        private const int HoleAttempts = 6;
        private const float HoleApproach = 3.2f, HoleApproachStep = 0.7f, HoleStepLimit = 0.3f;

        private static bool ApproachClear(Room room, WallHole hole)
        {
            var face = room.HoleFace(hole);
            var d = Dir[hole.Side];
            var inward = -new Vector3(d.x, 0f, d.y);
            var across = new Vector3(Mathf.Abs(d.y), 0f, Mathf.Abs(d.x));
            float ground = FloorY(room, face + inward * 0.2f);
            for (float t = 0.4f; t <= HoleApproach; t += HoleApproachStep)
                for (int o = -1; o <= 1; o++)
                {
                    var p = face + inward * t + across * (o * WallHole.Width / 2f);
                    if (Mathf.Abs(FloorY(room, p) - ground) > HoleStepLimit || Blocked(room, p, 0f)) return false;
                }
            return true;
        }

        private static void AssignHoles(DungeonLayout layout, System.Random rng)
        {
            bool Eligible(Room r, bool breach) =>
                r.Kind != RoomKind.Start && r.Kind != RoomKind.Boss && (!breach || r.Kind == RoomKind.Combat) &&
                !PitFloor(r.Feature) && r.Feature != RoomFeature.Vault && r.Feature != RoomFeature.Fountain && r.Holes.Count == 0 &&
                !r.Special && r.Feature != RoomFeature.Terrace && r.Feature != RoomFeature.Ziggurat && r.Decks.Count == 0 && r.Feature != RoomFeature.Undercroft && r.Feature != RoomFeature.Descent && r.Feature != RoomFeature.Ruin && r.Feature != RoomFeature.Rampart;

            // Beside a balcony the end wall carries the deck and its ramp, and a niche there opens onto their posts.
            float CornerKeep(Room r, float wall) => r.Balconies.Count > 0 ? Mathf.Min(wall / 2f - 0.5f, BalconyDepth + 2.2f + 1.2f + WallHole.Width / 2f) : 3f;

            void Place(bool breach, int count, bool lever = false)
            {
                var pool = layout.Rooms.FindAll(r => Eligible(r, breach));
                for (int n = 0; n < count && pool.Count > 0;)
                {
                    var room = pool[rng.Next(pool.Count)];
                    pool.Remove(room);

                    float doorClear = CorridorWidth / 2f + WallHole.Width / 2f + 2.4f;
                    var sides = new List<int>();
                    for (int s = 0; s < 4; s++)
                    {
                        float len = (s == 0 || s == 2) ? room.Size.x : room.Size.y;
                        if (!room.Doors[s] && len >= 10f && !room.Balconies.Contains(s)) sides.Add(s);
                    }
                    if (sides.Count == 0)
                        for (int s = 0; s < 4; s++)
                        {
                            float len = (s == 0 || s == 2) ? room.Size.x : room.Size.y;
                            if (room.Doors[s] && len / 2f - Mathf.Max(2.5f, room.Balconies.Count > 0 ? CornerKeep(room, len) : 0f) > doorClear && !room.Balconies.Contains(s)) sides.Add(s);
                        }
                    if (sides.Count == 0) continue;
                    int side = sides[rng.Next(sides.Count)];
                    float wallLen = (side == 0 || side == 2) ? room.Size.x : room.Size.y;

                    float cornerKeep = CornerKeep(room, wallLen);
                    WallHole placed = null;
                    for (int attempt = 0; attempt < HoleAttempts && placed == null; attempt++)
                    {
                        float along = room.Doors[side]
                            ? (rng.Next(2) == 0 ? -1f : 1f) * Mathf.Lerp(doorClear, Mathf.Max(doorClear, wallLen / 2f - Mathf.Max(2.5f, cornerKeep)), (float)rng.NextDouble())
                            : ((float)rng.NextDouble() * 2f - 1f) * Mathf.Max(0f, wallLen / 2f - cornerKeep);
                        var hole = new WallHole { Side = side, Along = along, Breach = breach, Lever = lever };
                        if (ApproachClear(room, hole)) placed = hole;
                    }
                    if (placed == null) continue;
                    room.Holes.Add(placed);
                    n++;
                }
            }

            Place(false, 2 + (rng.NextDouble() < 0.5 ? 1 : 0) + (layout.Depth >= 3 ? 1 : 0));
            Place(true, layout.Depth >= 1 ? 2 : 1);
            if (layout.Rooms.Exists(r => r.Feature == RoomFeature.Vault)) Place(false, HiddenLevers(layout.Depth), lever: true);
        }

        private static void AssignOtherFeatures(DungeonLayout layout, System.Random rng)
        {
            var combat = layout.Rooms.FindAll(r => r.Kind == RoomKind.Combat);

            for (int i = combat.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (combat[i], combat[j]) = (combat[j], combat[i]);
            }
            var stately = layout.Crossing ?? layout.Antechamber;
            if (stately != null && combat.Remove(stately)) combat.Insert(0, stately);

            int next = 0;
            Room Take() => next < combat.Count ? combat[next++] : null;

            var hall = Take();
            if (hall != null) ShapeGreatHall(hall);

            var chasm = Take();
            if (chasm != null) ShapeChasm(chasm);

            var crypt = Take();
            if (crypt != null) ShapeCrypt(crypt);

            var extras = new List<RoomFeature> { RoomFeature.Gallery, RoomFeature.SunkenCourt, RoomFeature.Cistern, RoomFeature.Pendulums, RoomFeature.Ritual, RoomFeature.Library, RoomFeature.Pyre, RoomFeature.Gauntlet, RoomFeature.Terrace, RoomFeature.Ziggurat };
            extras.Add(RoomFeature.Mezzanine);
            extras.Add(RoomFeature.Belfry);
            extras.Add(RoomFeature.Undercroft);
            extras.Add(RoomFeature.Ruin);
            extras.Add(RoomFeature.Rampart);

            if (layout.Depth >= 1) extras.Add(RoomFeature.Lightless);
            if (layout.Depth >= 1 && !Flooded(layout.Depth)) extras.Add(RoomFeature.Sinkhole);
            if (!Flooded(layout.Depth)) extras.Add(RoomFeature.Descent);
            if (Flooded(layout.Depth)) extras.RemoveAll(IsTrapRoom);
            bool molten = Molten(layout.Depth);
            if (molten) extras.Remove(RoomFeature.Cistern);
            for (int i = extras.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (extras[i], extras[j]) = (extras[j], extras[i]);
            }

            int hi = extras.FindIndex(f => f == RoomFeature.Mezzanine || f == RoomFeature.Belfry || f == RoomFeature.Undercroft || f == RoomFeature.Descent || f == RoomFeature.Gallery || f == RoomFeature.Terrace || f == RoomFeature.Ziggurat);
            if (hi > 0) (extras[0], extras[hi]) = (extras[hi], extras[0]);

            if (!Flooded(layout.Depth) && (ForceUnderlevel || rng.NextDouble() < UnderlevelChance(layout.Depth))) extras.Insert(0, RoomFeature.Stairwell);
            if (ForceFeatures != null)
                for (int fi = ForceFeatures.Length - 1; fi >= 0; fi--) if (!SpecialFeature(ForceFeatures[fi])) { extras.Remove(ForceFeatures[fi]); extras.Insert(0, ForceFeatures[fi]); }
            for (int k = 0; ; k++)
            {
                var room = Take();
                if (room == null) break;
                ShapeFeature(room, molten && room.Kind == RoomKind.Combat && rng.NextDouble() < LavaRoomChance ? RoomFeature.Lavafield : extras[k % extras.Count], rng);
            }

            foreach (var pr in layout.Rooms)
                if (pr.Kind == RoomKind.Combat && (pr.Feature == RoomFeature.None || pr.Feature == RoomFeature.Chasm) && rng.NextDouble() < PerchChance) AddPerches(pr, rng);

            var sides = layout.Rooms.FindAll(r => r.Kind == RoomKind.Side);
            Room HostOf(Room side)
            {
                foreach (var link in layout.Links)
                {
                    if (link.B == side.Id) return layout.Rooms[link.A];
                    if (link.A == side.Id) return layout.Rooms[link.B];
                }
                return null;
            }

            var vault = sides.Find(r => HostOf(r) != null && HostOf(r).Kind != RoomKind.Boss);
            if (vault != null)
            {
                vault.Feature = RoomFeature.Vault;
                vault.VaultHost = HostOf(vault);

                var host = vault.VaultHost;
                if (host != null)
                {
                    for (int side = 0, placed = 0; side < 4 && placed < 3; side++)
                    {
                        var d = Dir[side];
                        bool alongX = side == 0 || side == 2;
                        float off = (alongX ? host.Size.y : host.Size.x) / 2f - 0.6f;
                        float t = (alongX ? host.Size.x : host.Size.y) * (host.Doors[side] ? 0.32f : 0f);
                        vault.FeatureSpots.Add(host.Center + new Vector3(d.x, 0f, d.y) * off + (alongX ? new Vector3(t, 0f, 0f) : new Vector3(0f, 0f, t)));
                        placed++;
                    }
                }
            }
            var fountain = sides.Find(r => r != vault);
            if (fountain != null)
            {
                fountain.Feature = RoomFeature.Fountain;
                fountain.FeatureSpots.Add(fountain.Center);
            }
        }

        public const float BalconyHeight = 3.8f, BalconyDepth = 3.2f, SunkenDepth = 1.8f, CisternDepth = 0.6f, ZigguratStep = 0.8f;

        public static RoomFeature[] ForceFeatures;

        private static bool SpecialFeature(RoomFeature f) => f == RoomFeature.Treasury || f == RoomFeature.Beggar || f == RoomFeature.Proving || f == RoomFeature.Armoury || f == RoomFeature.Mirror || f == RoomFeature.Oath || f == RoomFeature.Panoply || f == RoomFeature.Statues || f == RoomFeature.Chimes || f == RoomFeature.Mirrors || f == RoomFeature.Scales || f == RoomFeature.Draught || f == RoomFeature.Crucible || MechanicRoom(f);
        public const float RampartHeight = 3.6f, RampartWidth = 2.6f;
        public const float UndercroftDepth = 4f, UndercroftRim = 2.6f, PerchHeight = 3f, PerchSize = 3.6f, PerchChance = 0.45f;

        private static void AddPerches(Room room, System.Random rng)
        {
            if (Mathf.Min(room.Size.x, room.Size.y) < 22f) return;
            var corners = new List<(float sx, float sz)> { (1f, 1f), (-1f, 1f), (1f, -1f), (-1f, -1f) };
            for (int i = corners.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (corners[i], corners[j]) = (corners[j], corners[i]); }
            int n = rng.NextDouble() < 0.4 ? 2 : 1;
            for (int i = 0; i < n; i++)
            {
                var (sx, sz) = corners[i];
                var cc = room.Center + new Vector3(sx * (room.Size.x / 2f - PerchSize / 2f), 0f, sz * (room.Size.y / 2f - PerchSize / 2f));
                room.Decks.Add((new Rect(cc.x - PerchSize / 2f, cc.z - PerchSize / 2f, PerchSize, PerchSize), PerchHeight));
                var high = new Vector3(cc.x - sx * PerchSize / 2f, PerchHeight, cc.z);
                room.Ramps.Add((high + new Vector3(-sx * PerchHeight / 0.62f, -PerchHeight, 0f), high, 2.2f));
            }
        }
        public const float MezzanineLow = 3.6f, MezzanineHigh = 5.4f, BelfryLow = 5.4f, BelfryHigh = 10f, DeckThickness = 0.4f, LedgeDepth = 3.4f;

        private static void PlaceStones(Room room, System.Random rng)
        {
            switch (rng.Next(3))
            {
                case 0:
                    for (float x = -room.Size.x / 2f + 6f; x <= room.Size.x / 2f - 6f; x += 5.5f)
                        for (float z = -room.Size.y / 2f + 6f; z <= room.Size.y / 2f - 6f; z += 5.5f)
                            if (rng.NextDouble() < 0.6)
                                room.FeatureSpots.Add(room.Center + new Vector3(x + (float)(rng.NextDouble() - 0.5) * 1.5f, 0f, z + (float)(rng.NextDouble() - 0.5) * 1.5f));
                    break;
                case 1:
                    room.FeatureSpots.Add(room.Center);
                    for (int side = 0; side < 4; side++)
                    {
                        if (!room.Doors[side]) continue;
                        var d = Dir[side];
                        float reach = (d.x != 0 ? room.Size.x : room.Size.y) / 2f - 3.4f;
                        for (float t = 2.4f; t <= reach; t += 2.4f)
                            room.FeatureSpots.Add(room.Center + new Vector3(d.x, 0f, d.y) * t + new Vector3(-d.y, 0f, d.x) * (float)(rng.NextDouble() - 0.5) * 0.5f);
                    }
                    break;
                default:
                    room.FeatureSpots.Add(room.Center);
                    float ring = Mathf.Min(room.Size.x, room.Size.y) * 0.25f;
                    int stones = 8 + rng.Next(3);
                    for (int i = 0; i < stones; i++)
                    {
                        float a = (i + (float)rng.NextDouble() * 0.3f) / stones * Mathf.PI * 2f;
                        room.FeatureSpots.Add(room.Center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * ring);
                    }
                    break;
            }
        }

        private static void ShapeFeature(Room room, RoomFeature feature, System.Random rng)
        {
            room.Feature = feature;
            switch (feature)
            {
                case RoomFeature.Descent:
                    ShapeDescent(room, rng);
                    break;
                case RoomFeature.Stairwell:
                    ShapeStairwell(room);
                    break;
                case RoomFeature.Lavafield:
                    ShapeLavafield(room, rng);
                    break;
                case RoomFeature.Sinkhole: ShapeSinkhole(room); break;
                case RoomFeature.Gallery: ShapeGallery(room); break;
                case RoomFeature.SunkenCourt: ShapeCloister(room); break;
                case RoomFeature.Cistern: ShapeCistern(room, rng); break;
                case RoomFeature.Pendulums: ShapePendulums(room, rng); break;
                case RoomFeature.Library:
                    room.Size = new Vector2(Mathf.Max(room.Size.x, 24f), Mathf.Max(room.Size.y, 24f));
                    room.Height = 9f;
                    break;
                case RoomFeature.Pyre: ShapePyre(room); break;
                case RoomFeature.Lightless: ShapeLightless(room); break;
                case RoomFeature.Gauntlet:

                    if (room.Size.x >= room.Size.y) room.Size = new Vector2(Mathf.Max(room.Size.x, 26f), Mathf.Clamp(room.Size.y, 14f, 20f));
                    else room.Size = new Vector2(Mathf.Clamp(room.Size.x, 14f, 20f), Mathf.Max(room.Size.y, 26f));
                    room.Height = 7f;
                    break;
                case RoomFeature.Terrace:
                    if (!ShapeTerrace(room)) ShapeFeature(room, RoomFeature.Ziggurat, rng);
                    break;
                case RoomFeature.Ziggurat:
                {
                    room.Size = new Vector2(Mathf.Max(room.Size.x, 26f), Mathf.Max(room.Size.y, 26f));
                    room.Height = 10f;
                    float m = Mathf.Min(room.Size.x, room.Size.y);
                    float[] sizes = { m * 0.46f, m * 0.3f, m * 0.16f };
                    for (int i = 0; i < 3; i++)
                        room.Raised.Add((new Rect(room.Center.x - sizes[i] / 2f, room.Center.z - sizes[i] / 2f, sizes[i], sizes[i]), ZigguratStep * (i + 1)));
                    var x = Vector3.right;
                    foreach (float s in new[] { 1f, -1f })
                        room.Ramps.Add((room.Center + x * s * (sizes[0] / 2f + 3.4f), room.Center + x * s * (sizes[0] / 2f) + Vector3.up * ZigguratStep, 2.4f));
                    room.Ramps.Add((room.Center - x * (sizes[0] / 2f - 0.15f) + Vector3.up * ZigguratStep, room.Center - x * (sizes[1] / 2f) + Vector3.up * ZigguratStep * 2f, 2f));
                    room.Ramps.Add((room.Center + x * (sizes[1] / 2f - 0.15f) + Vector3.up * ZigguratStep * 2f, room.Center + x * (sizes[2] / 2f) + Vector3.up * ZigguratStep * 3f, 1.8f));
                    room.FeatureSpots.Add(room.Center + Vector3.up * ZigguratStep * 3f);
                    break;
                }
                case RoomFeature.Mezzanine:
                {
                    room.Size = new Vector2(Mathf.Max(room.Size.x, 24f), Mathf.Max(room.Size.y, 24f));
                    int side = -1;
                    for (int sd = 3; sd >= 0; sd--) if (!room.Doors[sd] && (side < 0 || room.Doors[(sd + 2) % 4])) side = sd;

                    float h = side >= 0 ? MezzanineLow : MezzanineHigh;
                    if (side < 0) side = rng.Next(4);
                    var dd = Dir[side];
                    var outward = new Vector3(dd.x, 0f, dd.y);
                    bool mAlongX = side == 0 || side == 2;
                    var along = mAlongX ? Vector3.right : Vector3.forward;
                    float wallLen = mAlongX ? room.Size.x : room.Size.y, span = mAlongX ? room.Size.y : room.Size.x;
                    float depth = Mathf.Min(Mathf.Clamp(span * 0.4f, 8f, 11f), span / 2f - CorridorWidth / 2f - 0.4f);
                    var mid = room.Center + outward * (span / 2f - depth / 2f);
                    var size = mAlongX ? new Vector2(wallLen, depth) : new Vector2(depth, wallLen);
                    room.Decks.Add((new Rect(mid.x - size.x / 2f, mid.z - size.y / 2f, size.x, size.y), h));

                    var face = room.Center + outward * (span / 2f - depth);
                    float s = rng.NextDouble() < 0.5 ? 1f : -1f;
                    var high = face + along * (s * wallLen * 0.3f) + Vector3.up * h;
                    room.Ramps.Add((high - outward * (h / 0.58f) - Vector3.up * h, high, 2.6f));
                    room.Height = h + 4.8f;
                    ArcadeUnderDeck(room, face, outward, along, wallLen, s * wallLen * 0.3f, h - DeckThickness);
                    break;
                }
                case RoomFeature.Ruin:
                {
                    room.Size = new Vector2(Mathf.Max(room.Size.x, 24f), Mathf.Max(room.Size.y, 24f));
                    room.Height = 9f;
                    float[] heights = { 0.9f, 1.3f, 1.7f, 2f, 2f, 3.4f };
                    int want = 7 + rng.Next(3);
                    for (int tries = 0; tries < 80 && room.Raised.Count < want; tries++)
                    {
                        float bw = 1.6f + (float)rng.NextDouble() * 2.6f, bd = 1.4f + (float)rng.NextDouble() * 2f;
                        if (rng.NextDouble() < 0.5) (bw, bd) = (bd, bw);
                        float bx = (float)(rng.NextDouble() - 0.5) * (room.Size.x - 5f - bw), bz = (float)(rng.NextDouble() - 0.5) * (room.Size.y - 5f - bd);

                        if (Mathf.Abs(bx) < CorridorWidth / 2f + 0.8f + bw / 2f || Mathf.Abs(bz) < CorridorWidth / 2f + 0.8f + bd / 2f) continue;
                        var br = new Rect(room.Center.x + bx - bw / 2f, room.Center.z + bz - bd / 2f, bw, bd);
                        var grown = new Rect(br.x - 1.6f, br.y - 1.6f, br.width + 3.2f, br.height + 3.2f);
                        if (room.Raised.Exists(o => o.r.Overlaps(grown))) continue;
                        room.Raised.Add((br, room.Raised.Count < 2 ? 3.4f : heights[rng.Next(heights.Length)]));
                    }
                    break;
                }
                case RoomFeature.Rampart: ShapeRampart(room); break;
                case RoomFeature.Undercroft:
                {
                    room.Size = new Vector2(Mathf.Max(room.Size.x, 24f), Mathf.Max(room.Size.y, 24f));
                    room.Height = 10f;
                    room.Low = new Rect(room.Center.x - room.Size.x / 2f + UndercroftRim, room.Center.z - room.Size.y / 2f + UndercroftRim, room.Size.x - UndercroftRim * 2f, room.Size.y - UndercroftRim * 2f);
                    const float walk = 3f, landing = 5.5f;
                    var uc = room.Center;
                    room.Decks.Add((new Rect(uc.x - landing / 2f, uc.z - landing / 2f, landing, landing), 0f));
                    int doorCount = 0;
                    for (int sd = 0; sd < 4; sd++) if (room.Doors[sd]) doorCount++;
                    for (int sd = 0; sd < 4; sd++)
                    {
                        if (!room.Doors[sd] && !(doorCount < 2 && room.Doors[(sd + 2) % 4])) continue;
                        var dv = Dir[sd];
                        bool runsZ = dv.x == 0;
                        float halfSpan = (runsZ ? room.Size.y : room.Size.x) / 2f;
                        float from = landing / 2f - 0.05f, to = halfSpan - 0.05f;
                        var mc = uc + new Vector3(dv.x, 0f, dv.y) * ((from + to) / 2f);
                        float walkLen = to - from;
                        room.Decks.Add((runsZ ? new Rect(mc.x - walk / 2f, mc.z - walkLen / 2f, walk, walkLen) : new Rect(mc.x - walkLen / 2f, mc.z - walk / 2f, walkLen, walk), 0f));
                    }
                    foreach (float sg in new[] { 1f, -1f })
                    {
                        var edge = new Vector3(uc.x + sg * (room.Low.width / 2f - 0.4f), 0f, uc.z + sg * (room.Low.height / 2f - 4.5f));
                        room.Ramps.Add((edge + new Vector3(-sg * UndercroftDepth / 0.6f, -UndercroftDepth, 0f), edge, 2.6f));
                    }
                    break;
                }
                case RoomFeature.Belfry:
                {
                    room.Size = new Vector2(Mathf.Max(room.Size.x, 22f), Mathf.Max(room.Size.y, 22f));
                    room.Height = 15f;
                    bool bAlongX = rng.NextDouble() < 0.5;
                    int sideA = bAlongX ? 0 : 1;
                    if (rng.NextDouble() < 0.5) sideA = (sideA + 2) % 4;
                    var outA = new Vector3(Dir[sideA].x, 0f, Dir[sideA].y);
                    var along = bAlongX ? Vector3.right : Vector3.forward;
                    float wallLen = bAlongX ? room.Size.x : room.Size.y, span = bAlongX ? room.Size.y : room.Size.x;
                    Rect Ledge(Vector3 outward)
                    {
                        var m = room.Center + outward * (span / 2f - LedgeDepth / 2f);
                        var sz = bAlongX ? new Vector2(wallLen, LedgeDepth) : new Vector2(LedgeDepth, wallLen);
                        return new Rect(m.x - sz.x / 2f, m.z - sz.y / 2f, sz.x, sz.y);
                    }
                    room.Decks.Add((Ledge(outA), BelfryLow));
                    room.Decks.Add((Ledge(-outA), BelfryHigh));
                    var faceA = room.Center + outA * (span / 2f - LedgeDepth);
                    var faceB = room.Center - outA * (span / 2f - LedgeDepth);
                    float s = rng.NextDouble() < 0.5 ? 1f : -1f;

                    var highA = faceA + along * (s * wallLen * 0.28f) + Vector3.up * BelfryLow;
                    room.Ramps.Add((highA - outA * (BelfryLow / 0.58f) - Vector3.up * BelfryLow, highA, 2.6f));

                    float bridgeAt = -s * wallLen * 0.22f;
                    room.Ramps.Add((faceA + along * bridgeAt + Vector3.up * BelfryLow, faceB + along * bridgeAt + Vector3.up * BelfryHigh, 2f));

                    room.FeatureSpots.Add(room.Center - outA * (span / 2f - LedgeDepth / 2f - 0.3f) + along * (s * wallLen * 0.3f) + Vector3.up * BelfryHigh);
                    break;
                }
                case RoomFeature.Ritual: ShapeRitual(room); break;
            }
        }

        public static List<Rect> LibraryShelves(Room room)
        {
            var list = new List<Rect>();
            if (room.Feature != RoomFeature.Library) return list;
            bool alongX = room.Size.x >= room.Size.y;
            float len = alongX ? room.Size.x : room.Size.y, wid = alongX ? room.Size.y : room.Size.x;
            for (float t = -len / 2f + 4f; t <= len / 2f - 4f; t += 3.6f)
            {
                if (Mathf.Abs(t) < CorridorWidth / 2f + 1.8f) continue;
                foreach (int s in new[] { -1, 1 })
                {
                    float a0 = s < 0 ? -wid / 2f + 1.8f : 2.2f, a1 = s < 0 ? -2.2f : wid / 2f - 1.8f;
                    if (a1 - a0 < 1.5f) continue;
                    list.Add(alongX
                        ? new Rect(room.Center.x + t - 0.35f, room.Center.z + a0, 0.7f, a1 - a0)
                        : new Rect(room.Center.x + a0, room.Center.z + t - 0.35f, a1 - a0, 0.7f));
                }
            }
            return list;
        }

        public static bool InLowArea(Room room, Vector3 p) =>
            (room.Feature == RoomFeature.SunkenCourt || room.Feature == RoomFeature.Cistern) && room.Low.Contains(new Vector2(p.x, p.z));

        public static bool PendulumsAlongX(Room room) => room.Size.x >= room.Size.y;

        public static bool InCisternWater(Room room, Vector3 p) =>
            room.Feature == RoomFeature.Cistern && room.Low.Contains(new Vector2(p.x, p.z)) && p.y < -0.15f;

        private static void PlaceEnemySpawns(DungeonLayout layout, System.Random rng, int depth)
        {
            foreach (var room in layout.Rooms)
            {
                if (room.Kind == RoomKind.Start || room.Kind == RoomKind.Boss) continue;
                if (room.Peaceful) continue;

                if (room.Feature == RoomFeature.Crypt || room.Feature == RoomFeature.Vault || room.Feature == RoomFeature.Fountain) continue;
                if (room.Special && room.Feature != RoomFeature.Treasury) continue;
                if (room.Feature == RoomFeature.Descent) { PlaceDescentSpawns(room, rng, depth); continue; }

                int count = room.Kind == RoomKind.Side ? 2 : 3 + rng.Next(2) + Mathf.Min(depth, 3);
                if (room.Feature == RoomFeature.GreatHall) count += 3;
                for (int i = 0, tries = 0; i < count && tries < 60; tries++)
                {
                    float x = (float)(rng.NextDouble() - 0.5) * (room.Size.x - 4f);
                    float z = (float)(rng.NextDouble() - 0.5) * (room.Size.y - 4f);
                    var p = room.Center + new Vector3(x, 0.1f, z);

                    if (NearDoor(room, p) || Blocked(room, p, SpawnClear)) continue;
                    if (room.Feature == RoomFeature.Terrace || room.Feature == RoomFeature.Rampart) p.y = room.RaisedAt(p) + 0.1f;
                    if (PitFloor(room.Feature) && room.Hollow.Contains(new Vector2(p.x, p.z), true)) continue;
                    if (room.Feature == RoomFeature.Pyre && Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(room.Center.x, 0f, room.Center.z)) < PyreFire.CoreRadius + 1.2f) continue;
                    if (room.Feature == RoomFeature.Library && LibraryShelves(room).Exists(r => { var g = r; g.xMin -= 0.6f; g.yMin -= 0.6f; g.xMax += 0.6f; g.yMax += 0.6f; return g.Contains(new Vector2(p.x, p.z)); })) continue;
                    if (room.Feature == RoomFeature.SunkenCourt && room.Low.Contains(new Vector2(p.x, p.z))) p.y = -SunkenDepth + 0.1f;
                    if (room.Feature == RoomFeature.Cistern && room.Low.Contains(new Vector2(p.x, p.z))) p.y = -CisternDepth + 0.1f;
                    if (room.Feature == RoomFeature.Lavafield && !OnRock(room, p)) p.y = -LavaFloor + 0.1f;
                    if (room.Feature == RoomFeature.Undercroft && room.Low.Contains(new Vector2(p.x, p.z))) p.y = -UndercroftDepth + 0.1f;

                    if (room.Feature == RoomFeature.Ruin && room.Raised.Exists(o => { var g = o.r; g.xMin -= 0.7f; g.yMin -= 0.7f; g.xMax += 0.7f; g.yMax += 0.7f; return g.Contains(new Vector2(p.x, p.z)); })) continue;
                    room.EnemySpawns.Add(p);
                    i++;
                }

                for (int step = 0; step < room.Raised.Count; step++)
                {
                    float top = room.Raised[step].h;
                    var rr = Tread(room, step);
                    if (room.Feature == RoomFeature.Ruin && (top < 1.7f || top > 2.5f || Mathf.Min(rr.width, rr.height) < 1.8f || rng.NextDouble() < 0.6)) continue;
                    var raisedAt = new Vector3(rr.center.x, top + 0.1f, rr.center.y);
                    double chance = room.Feature == RoomFeature.Terrace && room.Raised.Count > TerraceTiers ? 0.35 : 0.7;
                    if (rng.NextDouble() < chance && (top > 1f || !NearDoor(room, raisedAt))) room.EnemySpawns.Add(raisedAt);
                }

                foreach (int side in room.Balconies)
                {
                    var d = Dir[side];
                    bool alongX = side == 0 || side == 2;
                    float off = (alongX ? room.Size.y : room.Size.x) / 2f - BalconyDepth / 2f;
                    float t = (float)(rng.NextDouble() - 0.5) * (alongX ? room.Size.x : room.Size.y) * 0.4f;
                    room.EnemySpawns.Add(room.Center + new Vector3(d.x, 0f, d.y) * off + (alongX ? new Vector3(t, 0f, 0f) : new Vector3(0f, 0f, t)) + Vector3.up * (BalconyHeight + 0.1f));
                }

                foreach (var (dr, top) in room.Decks)
                {
                    int n = 1 + (rng.NextDouble() < 0.6 ? 1 : 0);
                    bool longX = dr.width >= dr.height;
                    for (int k = 0; k < n; k++)
                    {
                        float f = n == 1 ? 0.1f : (k == 0 ? -0.3f : 0.32f);
                        var deckAt = new Vector3(dr.center.x + (longX ? dr.width * f : 0f), top + 0.1f, dr.center.y + (longX ? 0f : dr.height * f));
                        if (top < 1f && NearDoor(room, deckAt)) continue;
                        room.EnemySpawns.Add(deckAt);
                    }
                }
            }
        }

        public const float DoorClear = 4.5f, SpawnClear = 0.9f;

        public const float CoffinSpacing = 2.7f;

        public static List<Vector3> CoffinSpots(Room crypt, float spacing)
        {
            var spots = new List<Vector3>();
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side == 0 || side == 2;
                var d = Dir[side];
                float off = (alongX ? crypt.Size.y : crypt.Size.x) / 2f - 1.6f;
                for (int i = 0; i < CoffinsPerWall; i++)
                {
                    float t = (i - (CoffinsPerWall - 1) / 2f) * CoffinStep;
                    if (crypt.Doors[side] && Mathf.Abs(t) < CorridorWidth + 1f) continue;
                    var spot = crypt.Center + new Vector3(d.x, 0f, d.y) * off + (alongX ? new Vector3(t, 0f, 0f) : new Vector3(0f, 0f, t));
                    bool blocks = false;
                    foreach (var hollow in crypt.Holes)
                        if (Vector3.Distance(crypt.HoleFace(hollow), spot) < WallHole.Width / 2f + 2.8f) blocks = true;
                    if (blocks || spots.Exists(o => Vector3.Distance(o, spot) < spacing)) continue;
                    spots.Add(spot);
                }
            }
            return spots;
        }

        public static bool NearDoor(Room room, Vector3 p, float clear = DoorClear)
        {
            for (int side = 0; side < 4; side++)
            {
                if (!room.Doors[side]) continue;
                var d = Dir[side];
                float half = (d.x != 0 ? room.Size.x : room.Size.y) / 2f;
                var door = room.Center + new Vector3(d.x, 0f, d.y) * half;
                if (new Vector2(p.x - door.x, p.z - door.z).magnitude < clear) return true;
            }
            return false;
        }

        private const double DraughtChance = 0.6;

        private static void AssignSpecialRooms(DungeonLayout layout, System.Random rng)
        {
            var sides = layout.Rooms.FindAll(r => r.Kind == RoomKind.Side);
            // A forced room takes its place first: what the special rooms and the cellar leave over is often nothing.
            bool forcedRoom = ForcedMechanicRoom != RoomFeature.None;
            if (forcedRoom) AssignMechanicRooms(layout, sides);

            if (DungeonDirector.PanoplyFloor(layout.Depth))
                foreach (var side in sides)
                {
                    if (side.Feature != RoomFeature.None || side.Peaceful) continue;
                    side.Feature = RoomFeature.Panoply;
                    int pe = 0;
                    for (int s = 0; s < 4; s++) if (side.Doors[s]) pe = s;
                    var pback = -new Vector3(Dir[pe].x, 0f, Dir[pe].y);
                    float pto = (pe == 0 || pe == 2 ? side.Size.y : side.Size.x) / 2f - 1.8f;
                    side.FeatureSpots.Add(side.Center + pback * pto);
                    side.FeatureSpots.Add(side.Center + pback * (pto * 0.2f));
                    break;
                }

            var specials = new List<RoomFeature> { RoomFeature.Treasury, RoomFeature.Beggar, RoomFeature.Proving, RoomFeature.Armoury, RoomFeature.Mirror, RoomFeature.Oath, RoomFeature.Statues, RoomFeature.Chimes, RoomFeature.Crucible };

            if (DungeonDirector.Act(layout.Depth) >= 2) specials.Add(RoomFeature.Mirrors);
            if (DungeonDirector.Act(layout.Depth) >= 1) specials.Add(RoomFeature.Scales);
            for (int i = specials.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (specials[i], specials[j]) = (specials[j], specials[i]); }
            if (ForceFeatures != null)
                for (int fi = ForceFeatures.Length - 1; fi >= 0; fi--) if (specials.Remove(ForceFeatures[fi])) specials.Insert(0, ForceFeatures[fi]);
            int nextSpecial = 0;
            foreach (var side in sides)
            {
                if (side.Feature != RoomFeature.None || side.Peaceful || nextSpecial >= specials.Count) continue;
                if (rng.NextDouble() > 0.9) continue;
                int pick = specials.FindIndex(nextSpecial, f => ShapeSide(side, f));
                if (pick < 0) continue;
                (specials[nextSpecial], specials[pick]) = (specials[pick], specials[nextSpecial]);
                side.Feature = specials[nextSpecial++];
                int entry = 0;
                for (int s = 0; s < 4; s++) if (side.Doors[s]) entry = s;
                var back = -new Vector3(Dir[entry].x, 0f, Dir[entry].y);
                float toBack = (entry == 0 || entry == 2 ? side.Size.y : side.Size.x) / 2f - 2.2f;
                if (side.Feature == RoomFeature.Treasury)
                {
                    var across = new Vector3(-back.z, 0f, back.x);
                    for (int k = -1; k <= 1; k++) side.FeatureSpots.Add(side.Center + back * (toBack - Mathf.Abs(k) * 1.2f) + across * (k * 2.6f));
                }
                else if (side.Feature == RoomFeature.Proving) side.FeatureSpots.Add(side.Center + back * toBack * 0.4f);
                else if (side.Feature == RoomFeature.Oath)
                {
                    var across = new Vector3(-back.z, 0f, back.x);
                    float halfAcross = (entry == 0 || entry == 2 ? side.Size.x : side.Size.y) / 2f - 2.4f;
                    side.FeatureSpots.Add(side.Center + across * halfAcross + back * 0.5f);
                    side.FeatureSpots.Add(side.Center - across * halfAcross + back * 0.5f);
                    side.FeatureSpots.Add(side.Center - back * (toBack * 0.55f) + across * 1.6f);
                    side.FeatureSpots.Add(side.Center + back * toBack);
                }
                else if (side.Feature == RoomFeature.Statues || side.Feature == RoomFeature.Chimes || side.Feature == RoomFeature.Mirrors || side.Feature == RoomFeature.Scales)
                {
                    side.FeatureSpots.Add(side.Center + back * toBack);
                    side.FeatureSpots.Add(side.Center - back * 1.2f);
                }
                else side.FeatureSpots.Add(side.Center + back * toBack);
            }

            {
                var crng = new System.Random(layout.Seed ^ 0xce11);
                var cand = sides.FindAll(r => r.Feature == RoomFeature.None && !r.Peaceful && r.Holes.Count == 0);

                if (cand.Count == 0) cand = sides.FindAll(r => !r.Peaceful && r.Holes.Count == 0 && r.Feature != RoomFeature.Vault && r.Feature != RoomFeature.Mirrors
                    && r.Feature != RoomFeature.Statues && r.Feature != RoomFeature.Chimes && r.Feature != RoomFeature.Scales && r.Feature != RoomFeature.Oath && !ShapedSide(r.Feature) && !MechanicBuilt(r.Feature));
                if (cand.Count > 0 && (DungeonDirector.TestMode || crng.NextDouble() < CellarChance(layout.Depth)))
                {
                    var cr = cand[crng.Next(cand.Count)];
                    cr.Cellar = true;
                    float ox = (crng.NextDouble() < 0.5 ? -1f : 1f) * cr.Size.x * 0.22f, oz = (crng.NextDouble() < 0.5 ? -1f : 1f) * cr.Size.y * 0.22f;
                    cr.HatchSpot = cr.Center + new Vector3(ox, 0f, oz);
                }
            }
            var drng = new System.Random(layout.Seed ^ 0x0d4a);
            var plain = sides.FindAll(r => r.Feature == RoomFeature.None && !r.Peaceful && !r.Cellar);
            Shuffle(plain, drng);
            if (drng.NextDouble() < DraughtChance)
            {
                var tower = plain.Find(r => ShapeSide(r, RoomFeature.Draught));
                if (tower != null)
                {
                    tower.Feature = RoomFeature.Draught;
                    tower.FeatureSpots.Add(tower.Center);
                }
            }
            if (!forcedRoom) AssignMechanicRooms(layout, sides);
        }

        private static void PlacePeddler(DungeonLayout layout, System.Random rng)
        {
            if (layout.Depth < 1 || rng.NextDouble() > 0.6) return;
            var pool = layout.Rooms.FindAll(r => r.Kind == RoomKind.Side && r.Feature == RoomFeature.None);
            if (pool.Count == 0) return;
            var room = pool[rng.Next(pool.Count)];

            int entry = 0;
            for (int s = 0; s < 4; s++) if (room.Doors[s]) entry = s;
            int back = (entry + 2) % 4;
            for (int side = 0; side < 4; side++)
            {
                if (room.Doors[side] || room.HoleOn(side) != null || side == back) continue;
                var d = Dir[side];
                var outward = new Vector3(d.x, 0f, d.y);
                float half = (side == 0 || side == 2 ? room.Size.y : room.Size.x) / 2f;
                var spot = room.Center + outward * (half - 1.4f) + new Vector3(-outward.z, 0f, outward.x) * 2.5f;
                layout.PeddlerSpot = spot;
                layout.PeddlerFacing = -outward;

                room.Peaceful = true;
                room.EnemySpawns.Clear();
                return;
            }
        }

        public static bool Flooded(int depth) => DungeonTheme.ForDepth(depth).WaterDepth > 0f;

        public static bool PitFloor(RoomFeature f) => f == RoomFeature.Chasm || f == RoomFeature.Sinkhole;

        public const float PitDepth = 10f, PitStairWidth = 2.2f, PitStairSlope = 0.62f, PitLanding = 2.4f;

        public static (Vector3 high, Vector3 low, float width)[] PitStairs(Room room)
        {
            var s = room.Hollow;
            float w = PitStairWidth, lane = s.yMin + w / 2f, column = s.xMin + w / 2f;
            float firstRun = s.width - PitLanding;
            float firstDrop = Mathf.Min(PitDepth - 1.5f, firstRun * PitStairSlope);
            float secondRun = (PitDepth - firstDrop) / PitStairSlope;
            return new[]
            {
                (new Vector3(s.xMax, 0f, lane), new Vector3(s.xMax - firstRun, -firstDrop, lane), w),
                (new Vector3(column, -firstDrop, s.yMin + PitLanding), new Vector3(column, -PitDepth, s.yMin + PitLanding + secondRun), w),
            };
        }

        public static bool OnPitStair(Room room, Vector3 p)
        {
            if (!PitFloor(room.Feature)) return false;
            var flat = new Vector2(p.x, p.z);
            if (PitStairLanding(room).Contains(flat)) return true;
            foreach (var (high, low, w) in PitStairs(room))
            {
                var a = new Vector2(high.x, high.z);
                var b = new Vector2(low.x, low.z);
                var ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(flat - a, ab) / ab.sqrMagnitude);
                if (Vector2.Distance(flat, a + ab * t) < w / 2f + 0.3f) return true;
            }
            return false;
        }

        public static Rect PitStairLanding(Room room)
        {
            var s = room.Hollow;
            return new Rect(s.xMin, s.yMin, PitLanding, PitLanding);
        }

        public static bool IsTrapRoom(RoomFeature f) => f == RoomFeature.Pendulums || f == RoomFeature.Pyre || f == RoomFeature.Gauntlet;

        private static void PlaceTripWires(DungeonLayout layout, System.Random rng)
        {
            if (Flooded(layout.Depth)) return;
            foreach (var link in layout.Links)
            {
                var a = layout.Rooms[link.A];
                var b = layout.Rooms[link.B];
                if (a.Kind == RoomKind.Boss || b.Kind == RoomKind.Boss || a.Kind == RoomKind.Start || b.Kind == RoomKind.Start) continue;
                if (rng.NextDouble() > TripWireChance(layout.Depth)) continue;
                var d = Dir[link.Dir];
                bool alongX = d.x != 0;
                var axis = new Vector3(d.x, 0f, d.y);
                var start = a.Center + axis * ((alongX ? a.Size.x : a.Size.y) / 2f + 1.5f);
                var end = b.Center - axis * ((alongX ? b.Size.x : b.Size.y) / 2f + 1.5f);
                if (Vector3.Distance(start, end) < 6f) continue;
                var at = Vector3.Lerp(start, end, 0.3f + (float)rng.NextDouble() * 0.4f);
                at.y = 0f;
                if (layout.FlameTraps.Exists(f => Vector3.Distance(f.At, at) < 4f)) continue;
                layout.TripWires.Add(new TripWire { At = at, Across = new Vector3(-axis.z, 0f, axis.x), High = layout.Depth >= 1 && rng.NextDouble() < 0.5 });
            }
        }

        private static void PlaceFlameTraps(DungeonLayout layout, System.Random rng)
        {
            if (Flooded(layout.Depth)) return;
            int n = 0;
            foreach (var link in layout.Links)
            {
                var a = layout.Rooms[link.A];
                var b = layout.Rooms[link.B];
                var d = Dir[link.Dir];
                bool alongX = d.x != 0;
                var axis = new Vector3(d.x, 0f, d.y);
                var start = a.Center + axis * ((alongX ? a.Size.x : a.Size.y) / 2f + 0.8f);
                var end = b.Center - axis * ((alongX ? b.Size.x : b.Size.y) / 2f + 0.8f);
                float len = Vector3.Distance(start, end);
                if (len < 9f || rng.NextDouble() > 0.45) continue;
                var at = Vector3.Lerp(start, end, rng.NextDouble() < 0.5 ? 0.3f : 0.7f);
                if (layout.FlameTraps.Exists(f => Vector3.Distance(f.At, at) < SpikeTrap.MinGap + 2f * FlameJet.HalfWidth)) continue;
                layout.FlameTraps.Add(new FlameTrap
                {
                    At = at,
                    Across = new Vector3(-axis.z, 0f, axis.x),
                    Phase = n++,
                });
            }
        }

        private static int FreeNeighbours(Dictionary<Vector2Int, Room> occupied, Vector2Int cell)
        {
            int free = 0;
            foreach (var d in Dir)
            {
                if (!occupied.ContainsKey(cell + d)) free++;
            }
            return free;
        }

        private static bool IsNeighbour(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y) == 1;

        private static float Even(System.Random rng, int min, int max) => (min + rng.Next(max - min + 1)) / 2 * 2;
    }
}
