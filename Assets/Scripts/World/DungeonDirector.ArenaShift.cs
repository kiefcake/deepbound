using System.Collections.Generic;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.World
{
    public enum ArenaShift : byte { None, Graves, Surge, Collapse, Fissures, Searchlights, Voidfall }

    public partial class DungeonDirector
    {
        public const float ShiftFirst = 16f, ShiftEvery = 24f, ShiftEscalate = 3f, ShiftRetry = 1.5f, LingerTick = 0.5f;
        public const float GraveLength = 2.6f, GraveWidth = 1.5f, GraveWarn = 1.5f, GraveOpen = 8f, GraveBite = 0.2f, GraveLinger = 0.05f, GraveRoot = 1.6f, GraveGrabEvery = 1f;
        public const float SurgeWarn = 2.2f, SurgeSpeed = 9f, SurgeCrest = 0.9f, SurgeGap = 4.2f, SurgeGapStep = 0.6f, SurgeBite = 0.22f, SurgeKnock = 11f, SurgeStagger = 2.8f, SurgeHeight = 2.4f;
        public const float MasonryRadius = 2.2f, MasonryWarn = 1.8f, MasonryBite = 0.26f, MasonryBossShare = 0.025f, MasonryStagger = 0.3f, MasonryClear = 1.7f, MasonryWait = 3f;
        public const int MaxMasonry = 6;
        public const float FissureWidth = 1.7f, FissureWarn = 1.8f, FissureBite = 0.24f, FissureLinger = 12f, FissureBurn = 0.045f;
        public const float LightRadius = 2.1f, LightWarn = 1.3f, LightLife = 8f, LightSpeed = 2.6f, LightBite = 0.07f, LightSync = 0.15f;
        public const float VoidCell = 4.2f, VoidWarn = 2.8f, VoidBite = 0.18f, VoidKeep = 3.2f, VoidMaxShare = 0.55f, VoidFallCooldown = 1.2f;

        public static bool ForceArenaShifts;
        public static event System.Action ArenaShiftsEnded;

        public readonly NetworkVariable<ulong> ArenaVoid = new NetworkVariable<ulong>();
        public readonly NetworkVariable<ulong> ArenaCrack = new NetworkVariable<ulong>();

        public int ArenaShiftsCast { get; private set; }
        public int ArenaShiftHits { get; private set; }
        public int ActiveShiftZones => shiftZones.Count;
        public int MasonryStanding { get { masonry.RemoveAll(m => m == null || !m.IsSpawned); return masonry.Count; } }
        public Transform LevelRoot => built != null ? built.transform : null;

        private sealed class ShiftZone
        {
            public ArenaShift Kind;
            public Vector3 At, Dir;
            public float Length, Width, Radius, GapAt, GapWidth, Speed;
            public float ArmAt, Until, NextSync;
            public bool Armed;
            public SweptBand Band;
            public byte Id;
            public ulong Target, Cells;
            public readonly HashSet<Health> Struck = new HashSet<Health>();
        }

        private readonly List<ShiftZone> shiftZones = new List<ShiftZone>();
        private readonly Dictionary<Health, float> shiftTickAt = new Dictionary<Health, float>();
        private readonly Dictionary<Health, float> voidFellAt = new Dictionary<Health, float>();
        private readonly List<(Vector3 at, float until)> masonryPending = new List<(Vector3, float)>();
        private readonly List<Breakable> masonry = new List<Breakable>();
        private readonly List<GameObject> voidObstacles = new List<GameObject>();
        private readonly List<PlayerLife> shiftTargets = new List<PlayerLife>();
        private float nextShiftAt = -1f;
        private int shiftStage;
        private byte shiftsAnnounced, nextLightId;
        private Health bossHealth;
        private ulong voidEligible;
        private int voidEligibleRoom = -1;

        public struct VoidGrid
        {
            public int Cols, Rows;
            public float CellX, CellZ, Floor;
            public Vector3 Min;

            public int Count => Cols * Rows;
            public Vector3 Centre(int i) => new Vector3(Min.x + (i % Cols + 0.5f) * CellX, Floor, Min.z + (i / Cols + 0.5f) * CellZ);
            public int Ring(int i) => Mathf.Min(Mathf.Min(i % Cols, Cols - 1 - i % Cols), Mathf.Min(i / Cols, Rows - 1 - i / Cols));

            public int IndexAt(Vector3 p)
            {
                int c = Mathf.FloorToInt((p.x - Min.x) / CellX), r = Mathf.FloorToInt((p.z - Min.z) / CellZ);
                return c < 0 || r < 0 || c >= Cols || r >= Rows ? -1 : r * Cols + c;
            }

            public float RectDistance(int i, Vector3 p)
            {
                var c = Centre(i);
                float dx = Mathf.Max(0f, Mathf.Abs(p.x - c.x) - CellX / 2f), dz = Mathf.Max(0f, Mathf.Abs(p.z - c.z) - CellZ / 2f);
                return Mathf.Sqrt(dx * dx + dz * dz);
            }
        }

        public static VoidGrid GridOf(DungeonLayout.Room room)
        {
            int cols = Mathf.Clamp(Mathf.RoundToInt(room.Size.x / VoidCell), 3, 8), rows = Mathf.Clamp(Mathf.RoundToInt(room.Size.y / VoidCell), 3, 8);
            return new VoidGrid
            {
                Cols = cols, Rows = rows, CellX = room.Size.x / cols, CellZ = room.Size.y / rows, Floor = room.Center.y,
                Min = new Vector3(room.Center.x - room.Size.x / 2f, room.Center.y, room.Center.z - room.Size.y / 2f),
            };
        }

        public static ArenaShift ShiftOf(ThemeKit kit) => kit switch
        {
            ThemeKit.Ossuary => ArenaShift.Graves,
            ThemeKit.Drowned => ArenaShift.Surge,
            ThemeKit.Throne => ArenaShift.Collapse,
            ThemeKit.Hell => ArenaShift.Fissures,
            ThemeKit.Cathedral => ArenaShift.Searchlights,
            ThemeKit.Abyss => ArenaShift.Voidfall,
            _ => ArenaShift.None,
        };

        public static ArenaShift FloorShift => Layout == null || InLobby || InTutorial ? ArenaShift.None : ShiftOf(DungeonTheme.ForDepth(Layout.Depth).Kit);

        public static float VoidWarnSeconds(int depth) => VoidWarn * Difficulty.Tell(depth);

        public static bool InArenaVoid(Vector3 p)
        {
            if (Instance == null || Layout?.BossRoom == null) return false;
            ulong fallen = Instance.ArenaVoid.Value;
            if (fallen == 0 || !Layout.BossRoom.Contains(p)) return false;
            int i = GridOf(Layout.BossRoom).IndexAt(p);
            return i >= 0 && (fallen & (1UL << i)) != 0;
        }

        private float ShiftTell(float seconds) => seconds * Difficulty.Tell(Layout.Depth);

        private float ShiftBite(Health h, float share) =>
            h.Max.Value * share * Mathf.Lerp(0.8f, 1.15f, Mathf.Clamp01(Layout.Depth / 9f)) * Difficulty.Level.Damage + h.Defense * Health.DefenseWeight;

        private void ResetArenaShift()
        {
            shiftZones.Clear();
            shiftTickAt.Clear();
            voidFellAt.Clear();
            masonryPending.Clear();
            masonry.Clear();
            ClearVoidObstacles();
            nextShiftAt = -1f;
            shiftStage = 0;
            shiftsAnnounced = 0;
            bossHealth = null;
            voidEligibleRoom = -1;
            if (!IsServer) return;
            ArenaVoid.Value = 0;
            ArenaCrack.Value = 0;
        }

        private void ClearVoidObstacles()
        {
            foreach (var o in voidObstacles) if (o != null) Destroy(o);
            voidObstacles.Clear();
        }

        private void EndArenaShifts()
        {
            if (shiftZones.Count == 0 && ArenaVoid.Value == 0 && ArenaCrack.Value == 0 && nextShiftAt < 0f) return;
            shiftZones.Clear();
            masonryPending.Clear();
            ClearVoidObstacles();
            ArenaVoid.Value = 0;
            ArenaCrack.Value = 0;
            nextShiftAt = -1f;
            ShiftsEndedRpc();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ShiftsEndedRpc() => ArenaShiftsEnded?.Invoke();

        public void ServerDebugEndShifts()
        {
            EndArenaShifts();
            foreach (var m in masonry) if (m != null && m.IsSpawned) m.NetworkObject.Despawn();
            masonry.Clear();
        }

        public Breakable ServerDebugMasonry(Vector3 at) => ServerSpawnMasonry(at, Quaternion.identity);

        public Breakable ServerSpawnMasonry(Vector3 at, Quaternion rot)
        {
            if (!IsServer || breakablePrefab == null) return null;
            var obj = Instantiate(breakablePrefab, at, rot);
            var piece = obj.GetComponent<Breakable>();
            piece.Type.Value = Breakable.Kind.Masonry;
            obj.Spawn(destroyWithScene: true);
            masonry.Add(piece);
            return piece;
        }

        public void ServerHoldShifts(float seconds) => nextShiftAt = Mathf.Max(nextShiftAt < 0f ? Time.time + ShiftFirst : nextShiftAt, Time.time + seconds);

        public void ServerShiftCast() => nextShiftAt = Time.time + ShiftEvery;

        public bool CastVoidfallToward(Vector3 at, int cells, float warn)
        {
            var room = Layout?.BossRoom;
            if (!IsServer || room == null || cells <= 0) return false;
            var grid = GridOf(room);
            if (voidEligibleRoom != room.Id) { voidEligible = VoidEligible(room, grid); voidEligibleRoom = room.Id; }
            ulong taken = ArenaVoid.Value | ArenaCrack.Value;
            int eligible = 0, gone = 0;
            for (int i = 0; i < grid.Count; i++)
            {
                if ((voidEligible & (1UL << i)) == 0) continue;
                eligible++;
                if ((taken & (1UL << i)) != 0) gone++;
            }
            int budget = Mathf.Min(cells, Mathf.FloorToInt(eligible * VoidMaxShare) - gone);
            if (budget <= 0) return false;
            var bossAt = boss != null ? boss.transform.position : Vector3.one * 1e5f;
            var free = new List<int>();
            for (int i = 0; i < grid.Count; i++)
                if ((voidEligible & (1UL << i)) != 0 && (taken & (1UL << i)) == 0 && grid.RectDistance(i, bossAt) > 1.5f) free.Add(i);
            if (free.Count == 0) return false;
            free.Sort((a, b) =>
            {
                int ring = grid.Ring(a).CompareTo(grid.Ring(b));
                return ring != 0 ? ring : grid.RectDistance(a, at).CompareTo(grid.RectDistance(b, at));
            });
            ulong picked = 0;
            for (int k = 0; k < free.Count && k < budget; k++) picked |= 1UL << free[k];
            ArenaCrack.Value |= picked;
            shiftZones.Add(new ShiftZone { Kind = ArenaShift.Voidfall, Cells = picked, ArmAt = Time.time + warn, Until = Time.time + warn });
            return true;
        }

        private void TickArenaShift()
        {
            if (Layout?.BossRoom == null) return;
            if (boss != null && boss.IsDead) { EndArenaShifts(); return; }
            TickShiftZones();
            TickVoidFalls();
            TickMasonryPending();
            if (!bossSealed || boss == null) return;

            var kind = FloorShift;
            if (kind == ArenaShift.None || (TestMode && !ForceArenaShifts) || boss.Dormant) return;
            if (bossHealth == null) bossHealth = boss.GetComponent<Health>();
            if (nextShiftAt < 0f) nextShiftAt = Time.time + ShiftFirst;
            int stage = bossHealth.Fraction <= 1f / 3f ? 2 : bossHealth.Fraction <= 2f / 3f ? 1 : 0;
            if (stage > shiftStage)
            {
                shiftStage = stage;
                nextShiftAt = Mathf.Min(nextShiftAt, Time.time + ShiftEscalate);
            }
            if (Time.time < nextShiftAt) return;
            if (boss.Immune || boss.InEntrance || shiftZones.Exists(z => !z.Armed))
            {
                nextShiftAt = Time.time + ShiftRetry;
                return;
            }
            if (CastArenaShift(kind, shiftStage)) nextShiftAt = Time.time + ShiftEvery / (shiftTargets.Count <= 1 ? 0.8f : 1f);
            else nextShiftAt = Time.time + ShiftRetry;
        }

        public bool CastArenaShift(ArenaShift kind, int stage)
        {
            var room = Layout?.BossRoom;
            if (!IsServer || room == null) return false;
            CollectShiftTargets(room);
            if (shiftTargets.Count == 0) return false;
            bool cast = kind switch
            {
                ArenaShift.Graves => CastGraves(room, stage),
                ArenaShift.Surge => CastSurge(room, stage),
                ArenaShift.Collapse => CastCollapse(room, stage),
                ArenaShift.Fissures => CastFissures(room, stage),
                ArenaShift.Searchlights => CastSearchlights(room, stage),
                ArenaShift.Voidfall => CastVoidfall(room, stage),
                _ => false,
            };
            if (!cast) return false;
            ArenaShiftsCast++;
            byte bit = (byte)(1 << ((int)kind - 1));
            if ((shiftsAnnounced & bit) == 0)
            {
                shiftsAnnounced |= bit;
                ShiftAnnounceRpc((byte)kind);
            }
            return true;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ShiftAnnounceRpc(byte kind)
        {
            var (text, colour) = (ArenaShift)kind switch
            {
                ArenaShift.Graves => ("The graves of the arena open.", new Color(0.85f, 0.8f, 0.65f)),
                ArenaShift.Surge => ("The flood surges through the hall.", new Color(0.45f, 0.75f, 0.95f)),
                ArenaShift.Collapse => ("The ceiling gives way.", new Color(0.8f, 0.72f, 0.6f)),
                ArenaShift.Fissures => ("The floor splits and burns.", new Color(1f, 0.5f, 0.2f)),
                ArenaShift.Searchlights => ("The windows turn their light on you.", new Color(1f, 0.9f, 0.6f)),
                _ => ("The floor falls away into the dark.", new Color(0.7f, 0.5f, 1f)),
            };
            UI.GameHud.Feed(text, colour);
            var local = NetworkPlayer.Local;
            if (local != null) local.AddShake(0.25f);
        }

        private void CollectShiftTargets(DungeonLayout.Room room)
        {
            shiftTargets.Clear();
            foreach (var p in PlayerLife.All)
                if (p != null && p.Targetable && room.Contains(p.transform.position, 0.5f)) shiftTargets.Add(p);
        }

        private static Vector3 ShiftPredict(PlayerLife p, float seconds)
        {
            var v = p.ServerVelocity;
            v.y = 0f;
            var at = p.transform.position + v * seconds * 0.6f;
            return NavMesh.SamplePosition(at, out var hit, 2.5f, NavMesh.AllAreas) ? hit.position : p.transform.position;
        }

        private static bool ArenaPoint(DungeonLayout.Room room, float margin, out Vector3 at)
        {
            for (int tries = 0; tries < 6; tries++)
            {
                var p = room.Center + new Vector3(Random.Range(-1f, 1f) * (room.Size.x / 2f - margin), 0f, Random.Range(-1f, 1f) * (room.Size.y / 2f - margin));
                p.y = room.RaisedAt(p);
                if (NavMesh.SamplePosition(p, out var hit, 1.5f, NavMesh.AllAreas) && room.Contains(hit.position, -margin * 0.5f))
                {
                    at = hit.position;
                    return true;
                }
            }
            at = room.Center;
            return false;
        }

        private static bool Spaced(List<Vector3> spots, Vector3 p, float gap)
        {
            foreach (var s in spots) if (Vector3.Distance(Flat(s), Flat(p)) < gap) return false;
            return true;
        }

        private static Vector3 Flat(Vector3 p) => new Vector3(p.x, 0f, p.z);

        private List<Vector3> ShiftSpots(DungeonLayout.Room room, int count, float warn, float gap, float margin)
        {
            var spots = new List<Vector3>();
            foreach (var p in shiftTargets)
            {
                var at = ShiftPredict(p, warn);
                if (spots.Count < count && Spaced(spots, at, gap)) spots.Add(at);
            }
            for (int tries = 0; spots.Count < count && tries < 30; tries++)
                if (ArenaPoint(room, margin, out var at) && Spaced(spots, at, gap)) spots.Add(at);
            return spots;
        }

        private static Vector3 DoorMouth(DungeonLayout.Room room, int side)
        {
            var d = DungeonLayout.Dir[side];
            float half = side % 2 == 0 ? room.Size.y / 2f : room.Size.x / 2f;
            return room.Center + new Vector3(d.x, 0f, d.y) * half;
        }

        private static bool NearDoorMouth(DungeonLayout.Room room, Vector3 p, float reach)
        {
            for (int s = 0; s < 4; s++)
                if (room.Doors[s] && Vector3.Distance(Flat(DoorMouth(room, s)), Flat(p)) < reach) return true;
            return false;
        }

        private bool CastGraves(DungeonLayout.Room room, int stage)
        {
            float warn = ShiftTell(GraveWarn), open = GraveOpen + 2f * stage;
            var spots = ShiftSpots(room, Mathf.Min(7, shiftTargets.Count + 1 + stage), warn, 3f, 2f);
            foreach (var at in spots)
            {
                float yaw = Random.Range(0f, 180f);
                shiftZones.Add(new ShiftZone
                {
                    Kind = ArenaShift.Graves, At = at, Dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward,
                    Length = GraveLength, Width = GraveWidth, ArmAt = Time.time + warn, Until = Time.time + warn + open,
                });
                GraveRpc(at, yaw, warn, open);
            }
            return spots.Count > 0;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GraveRpc(Vector3 at, float yaw, float warn, float open) => Art.ArenaGrave.Spawn(LevelRoot, at, yaw, warn, open);

        private bool CastSurge(DungeonLayout.Room room, int stage)
        {
            int first = Random.Range(0, 4);
            float warn = ShiftTell(SurgeWarn), gap = Mathf.Max(3f, SurgeGap - stage * SurgeGapStep);
            for (int k = 0; k <= stage; k++)
            {
                int side = k == 0 ? first : k == 1 ? (first + 2) % 4 : (first + 1) % 4;
                var d = DungeonLayout.Dir[side];
                var outward = new Vector3(d.x, 0f, d.y);
                float depth = side % 2 == 0 ? room.Size.y : room.Size.x, width = side % 2 == 0 ? room.Size.x : room.Size.y;
                var start = room.Center + outward * (depth / 2f - 0.4f);
                float spare = Mathf.Max(0f, width / 2f - gap / 2f - 1f);
                float gapAt = Random.Range(-spare, spare);
                float delay = warn + k * SurgeStagger;
                shiftZones.Add(new ShiftZone
                {
                    Kind = ArenaShift.Surge, At = start, Dir = -outward, Length = depth - 0.8f, Width = width,
                    GapAt = gapAt, GapWidth = gap, Speed = SurgeSpeed, ArmAt = Time.time + delay, Until = Time.time + delay + (depth - 0.8f) / SurgeSpeed + 0.3f,
                });
                SurgeRpc(start, -outward, depth - 0.8f, width, gapAt, gap, delay, warn, SurgeSpeed);
            }
            return true;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SurgeRpc(Vector3 start, Vector3 dir, float length, float width, float gapAt, float gap, float delay, float warn, float speed) =>
            Art.SurgeWave.Spawn(LevelRoot, start, dir, length, width, gapAt, gap, delay, warn, speed);

        private bool CastCollapse(DungeonLayout.Room room, int stage)
        {
            float warn = ShiftTell(MasonryWarn);
            var spots = ShiftSpots(room, Mathf.Min(8, shiftTargets.Count + 2 + stage), warn, 3.4f, 2.5f);
            float ceiling = room.Center.y + room.Height;
            foreach (var at in spots)
            {
                shiftZones.Add(new ShiftZone { Kind = ArenaShift.Collapse, At = at, Radius = MasonryRadius, ArmAt = Time.time + warn, Until = Time.time + warn });
                MasonryRpc(at, MasonryRadius, warn, ceiling);
            }
            return spots.Count > 0;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MasonryRpc(Vector3 at, float radius, float warn, float ceiling) => Art.FallingMasonry.Spawn(LevelRoot, at, radius, warn, ceiling);

        private bool CastFissures(DungeonLayout.Room room, int stage)
        {
            float warn = ShiftTell(FissureWarn), linger = FissureLinger + 3f * stage;
            int lines = Mathf.Min(3, 1 + stage);
            float baseAngle = Random.Range(0f, 180f);
            for (int k = 0; k < lines; k++)
            {
                var through = ShiftPredict(shiftTargets[k % shiftTargets.Count], warn);
                float a = (baseAngle + k * 60f) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                if (!ClipToRoom(room, through, dir, 0.8f, out var start, out float length) || length < 4f) continue;
                shiftZones.Add(new ShiftZone
                {
                    Kind = ArenaShift.Fissures, At = start, Dir = dir, Length = length, Width = FissureWidth,
                    ArmAt = Time.time + warn, Until = Time.time + warn + linger,
                });
                FissureRpc(start, dir, length, FissureWidth, warn, linger);
            }
            return shiftZones.Exists(z => z.Kind == ArenaShift.Fissures && !z.Armed);
        }

        private static bool ClipToRoom(DungeonLayout.Room room, Vector3 through, Vector3 dir, float inset, out Vector3 start, out float length)
        {
            float hx = room.Size.x / 2f - inset, hz = room.Size.y / 2f - inset;
            float lo = float.NegativeInfinity, hi = float.PositiveInfinity;
            var rel = through - room.Center;
            Clip(rel.x, dir.x, hx, ref lo, ref hi);
            Clip(rel.z, dir.z, hz, ref lo, ref hi);
            start = through + dir * lo;
            start.y = through.y;
            length = hi - lo;
            return hi > lo && !float.IsInfinity(lo) && !float.IsInfinity(hi);
        }

        private static void Clip(float p, float d, float half, ref float lo, ref float hi)
        {
            if (Mathf.Abs(d) < 1e-4f)
            {
                if (Mathf.Abs(p) > half) { lo = 1f; hi = 0f; }
                return;
            }
            float a = (-half - p) / d, b = (half - p) / d;
            lo = Mathf.Max(lo, Mathf.Min(a, b));
            hi = Mathf.Min(hi, Mathf.Max(a, b));
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void FissureRpc(Vector3 start, Vector3 dir, float length, float width, float warn, float linger) =>
            Art.LavaFissure.Spawn(LevelRoot, start, dir, length, width, warn, linger);

        private bool CastSearchlights(DungeonLayout.Room room, int stage)
        {
            float warn = ShiftTell(LightWarn), life = LightLife + stage;
            int beams = Mathf.Min(Mathf.Min(3, 1 + stage), shiftTargets.Count + 1);
            for (int k = 0; k < beams; k++)
            {
                var target = shiftTargets[k % shiftTargets.Count];
                int side = Random.Range(0, 4);
                var d = DungeonLayout.Dir[side];
                float depth = side % 2 == 0 ? room.Size.y : room.Size.x, width = side % 2 == 0 ? room.Size.x : room.Size.y;
                var along = side % 2 == 0 ? Vector3.right : Vector3.forward;
                var start = room.Center + new Vector3(d.x, 0f, d.y) * (depth / 2f - 2.5f) + along * Random.Range(-1f, 1f) * (width / 2f - 2.5f);
                if (NavMesh.SamplePosition(start, out var hit, 2.5f, NavMesh.AllAreas)) start = hit.position;
                else start.y = room.Center.y;
                byte id = nextLightId++;
                shiftZones.Add(new ShiftZone
                {
                    Kind = ArenaShift.Searchlights, Id = id, At = start, Radius = LightRadius, Speed = LightSpeed + 0.4f * stage,
                    Target = target.NetworkObjectId, ArmAt = Time.time + warn, Until = Time.time + warn + life,
                });
                LightRpc(id, start, LightRadius, warn, life, room.Center.y + room.Height);
            }
            return beams > 0;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void LightRpc(byte id, Vector3 at, float radius, float warn, float life, float ceiling) => Art.JudgingLight.Spawn(LevelRoot, id, at, radius, warn, life, ceiling);

        [Rpc(SendTo.ClientsAndHost, Delivery = RpcDelivery.Unreliable)]
        private void LightAtRpc(byte id, Vector3 at) => Art.JudgingLight.MoveTo(id, at);

        private bool CastVoidfall(DungeonLayout.Room room, int stage)
        {
            var grid = GridOf(room);
            if (voidEligibleRoom != room.Id) { voidEligible = VoidEligible(room, grid); voidEligibleRoom = room.Id; }
            ulong taken = ArenaVoid.Value | ArenaCrack.Value;
            int eligible = 0, gone = 0;
            for (int i = 0; i < grid.Count; i++)
            {
                if ((voidEligible & (1UL << i)) == 0) continue;
                eligible++;
                if ((taken & (1UL << i)) != 0) gone++;
            }
            int budget = Mathf.Min(2 + 2 * stage + (shiftTargets.Count > 2 ? 1 : 0), Mathf.FloorToInt(eligible * VoidMaxShare) - gone);
            if (budget <= 0) return false;

            var bossAt = boss != null ? boss.transform.position : Vector3.one * 1e5f;
            bool Free(int i) => (voidEligible & (1UL << i)) != 0 && (taken & (1UL << i)) == 0 && grid.RectDistance(i, bossAt) > 1.5f;
            int ring = int.MaxValue;
            for (int i = 0; i < grid.Count; i++) if (Free(i)) ring = Mathf.Min(ring, grid.Ring(i));
            if (ring == int.MaxValue) return false;

            var open = new List<int>();
            for (int i = 0; i < grid.Count; i++) if (Free(i) && grid.Ring(i) == ring) open.Add(i);
            ulong picked = 0;
            int seed = open[Random.Range(0, open.Count)];
            var frontier = new List<int> { seed };
            while (frontier.Count > 0 && budget > 0)
            {
                int i = frontier[0];
                frontier.RemoveAt(0);
                if ((picked & (1UL << i)) != 0 || !Free(i) || grid.Ring(i) > ring + (stage >= 2 ? 1 : 0)) continue;
                picked |= 1UL << i;
                budget--;
                int c = i % grid.Cols, r = i / grid.Cols;
                if (c > 0) frontier.Add(i - 1);
                if (c < grid.Cols - 1) frontier.Add(i + 1);
                if (r > 0) frontier.Add(i - grid.Cols);
                if (r < grid.Rows - 1) frontier.Add(i + grid.Cols);
                if (frontier.Count == 0 && budget > 0)
                    foreach (int j in open) if ((picked & (1UL << j)) == 0) { frontier.Add(j); break; }
            }
            if (picked == 0) return false;
            ArenaCrack.Value |= picked;
            float warn = VoidWarnSeconds(Layout.Depth);
            shiftZones.Add(new ShiftZone { Kind = ArenaShift.Voidfall, Cells = picked, ArmAt = Time.time + warn, Until = Time.time + warn });
            return true;
        }

        private ulong VoidEligible(DungeonLayout.Room room, VoidGrid grid)
        {
            ulong mask = 0;
            var lift = Layout.LiftSpot;
            var hits = new Collider[16];
            for (int i = 0; i < grid.Count; i++)
            {
                var c = grid.Centre(i);
                if (grid.RectDistance(i, lift) < VoidKeep || NearDoorMouth(room, c, 3.2f + Mathf.Max(grid.CellX, grid.CellZ) / 2f)) continue;
                bool level = true;
                for (int k = 0; k < 4; k++)
                {
                    var corner = c + new Vector3((k % 2 == 0 ? -0.4f : 0.4f) * grid.CellX, 0f, (k < 2 ? -0.4f : 0.4f) * grid.CellZ);
                    if (Mathf.Abs(room.RaisedAt(corner) - room.Center.y) > 0.05f || DungeonLayout.InLowArea(room, corner)) level = false;
                }
                if (!level) continue;
                int n = Physics.OverlapBoxNonAlloc(c + Vector3.up * 1f, new Vector3(grid.CellX / 2f - 0.3f, 0.7f, grid.CellZ / 2f - 0.3f), hits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                bool blocked = false;
                for (int h = 0; h < n && !blocked; h++)
                {
                    var hp = hits[h].GetComponentInParent<Health>();
                    if (hp == null || hp.Team == Team.Props) blocked = true;
                }
                if (!blocked) mask |= 1UL << i;
            }
            return mask;
        }

        private void TickShiftZones()
        {
            for (int zi = shiftZones.Count - 1; zi >= 0; zi--)
            {
                var z = shiftZones[zi];
                if (Time.time < z.ArmAt) continue;
                bool first = !z.Armed;
                z.Armed = true;
                switch (z.Kind)
                {
                    case ArenaShift.Graves: TickGrave(z, first); break;
                    case ArenaShift.Surge: TickSurge(z); break;
                    case ArenaShift.Collapse: if (first) DropMasonry(z); break;
                    case ArenaShift.Fissures: TickFissure(z, first); break;
                    case ArenaShift.Searchlights: TickLight(z); break;
                    case ArenaShift.Voidfall: if (first) OpenVoid(z.Cells); break;
                }
                if (Time.time >= z.Until) shiftZones.RemoveAt(zi);
            }
        }

        private static bool InRect(ShiftZone z, Vector3 p, float body)
        {
            var rel = p - z.At;
            if (Mathf.Abs(rel.y) > 1.6f) return false;
            var across = Vector3.Cross(Vector3.up, z.Dir);
            return Mathf.Abs(Vector3.Dot(rel, z.Dir)) <= z.Length / 2f + body && Mathf.Abs(Vector3.Dot(rel, across)) <= z.Width / 2f + body;
        }

        private static bool InLane(ShiftZone z, Vector3 p, float body)
        {
            var rel = p - z.At;
            if (Mathf.Abs(rel.y) > 1.4f) return false;
            float along = Vector3.Dot(rel, z.Dir);
            return along >= -body && along <= z.Length + body && Mathf.Abs(Vector3.Dot(rel, Vector3.Cross(Vector3.up, z.Dir))) <= z.Width / 2f + body * 0.5f;
        }

        private bool Lingering(Health h, float every)
        {
            if (shiftTickAt.TryGetValue(h, out float t) && Time.time - t < every) return false;
            shiftTickAt[h] = Time.time;
            return true;
        }

        private void HitPlayer(Health h, float share, Vector3 from, Vector3 knock)
        {
            ArenaShiftHits++;
            h.Tag("Arena").ServerDamage(ShiftBite(h, share), from, boss != null ? boss.NetworkObjectId : ulong.MaxValue);
            if (knock != Vector3.zero && h.TryGetComponent<KnockbackReceiver>(out var k)) k.KnockbackRpc(knock);
        }

        private static IEnumerable<PlayerLife> StandingPlayers()
        {
            foreach (var p in PlayerLife.All)
                if (p != null && p.Health != null && p.Health.IsAlive && !p.Downed.Value) yield return p;
        }

        private void TickGrave(ShiftZone z, bool first)
        {
            foreach (var p in StandingPlayers())
            {
                var h = p.Health;
                if (!InRect(z, p.transform.position, h.BodyRadius)) continue;
                if (first)
                {
                    HitPlayer(h, GraveBite, z.At, Vector3.up * 3.5f);
                    if (p.TryGetComponent<PlayerDebuffs>(out var deb)) deb.ServerRoot(GraveRoot);
                    shiftTickAt[h] = Time.time;
                }
                else if (Lingering(h, GraveGrabEvery))
                {
                    HitPlayer(h, GraveLinger, z.At, Vector3.zero);
                    if (p.TryGetComponent<PlayerDebuffs>(out var deb)) deb.ServerRoot(GraveRoot * 0.5f);
                }
            }
        }

        public void ServerDebugSurge(Vector3 start, Vector3 dir, float length, float speed) => shiftZones.Add(new ShiftZone
        {
            Kind = ArenaShift.Surge, At = start, Dir = dir, Length = length, Width = 6f, Speed = speed, ArmAt = Time.time, Until = Time.time + length / speed + 0.3f,
        });

        private void TickSurge(ShiftZone z)
        {
            z.Band.Advance((Mathf.Min(Time.time, z.Until) - z.ArmAt) * z.Speed);
            var across = Vector3.Cross(Vector3.up, z.Dir);
            foreach (var p in StandingPlayers())
            {
                var h = p.Health;
                if (z.Struck.Contains(h)) continue;
                var rel = p.transform.position - z.At;
                if (Mathf.Abs(rel.y) > SurgeHeight + 0.2f) continue;
                float along = Vector3.Dot(rel, z.Dir), lat = Vector3.Dot(rel, across);
                if (!z.Band.Covers(along, SurgeCrest + h.BodyRadius) || Mathf.Abs(lat) > z.Width / 2f) continue;
                if (Mathf.Abs(lat - z.GapAt) < z.GapWidth / 2f - h.BodyRadius * 0.3f) continue;
                z.Struck.Add(h);
                HitPlayer(h, SurgeBite, p.transform.position - z.Dir, z.Dir * SurgeKnock + Vector3.up * 3.5f);
                if (p.TryGetComponent<PlayerDebuffs>(out var deb)) deb.ServerFrostbite(3f);
            }
        }

        private void DropMasonry(ShiftZone z)
        {
            foreach (var p in StandingPlayers())
            {
                var h = p.Health;
                var away = p.transform.position - z.At;
                away.y = 0f;
                if (away.magnitude > z.Radius + h.BodyRadius || Mathf.Abs(p.transform.position.y - z.At.y) > 2.5f) continue;
                HitPlayer(h, MasonryBite, z.At, (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward) * 6f + Vector3.up * 3f);
                if (p.TryGetComponent<PlayerDebuffs>(out var deb)) deb.ServerDaze(1.5f);
            }
            foreach (var h in CombatQuery.Circle(z.At, z.Radius, Team.Enemies))
            {
                if (!h.TryGetComponent<EnemyBrain>(out var brain)) continue;
                if (brain is BossBrain b)
                {
                    if (b != boss) continue;
                    h.Tag("Masonry").ServerDamage(h.Max.Value * MasonryBossShare, z.At + Vector3.up * 3f);
                    b.ServerAddStagger(MasonryStagger);
                    ShiftComboRpc(h.transform.position + Vector3.up * 2.5f, 0);
                }
                else h.Tag("Masonry").ServerDamage(h.Max.Value * 0.45f, z.At + Vector3.up * 3f);
            }
            if (MasonryStanding + masonryPending.Count < MaxMasonry && breakablePrefab != null && MasonryFits(z.At))
                masonryPending.Add((z.At, Time.time + MasonryWait));
        }

        private bool MasonryFits(Vector3 at)
        {
            var room = Layout.BossRoom;
            if (Vector3.Distance(Flat(at), Flat(Layout.LiftSpot)) < 3.2f || NearDoorMouth(room, at, 4f) || !room.Contains(at, -1.6f)) return false;
            foreach (var m in masonry) if (m != null && Vector3.Distance(Flat(m.transform.position), Flat(at)) < 3.2f) return false;
            foreach (var (pending, _) in masonryPending) if (Vector3.Distance(Flat(pending), Flat(at)) < 3.2f) return false;
            return true;
        }

        private void TickMasonryPending()
        {
            for (int i = masonryPending.Count - 1; i >= 0; i--)
            {
                var (at, until) = masonryPending[i];
                if (Time.time > until) { masonryPending.RemoveAt(i); continue; }
                bool clear = true;
                foreach (var h in Health.All)
                {
                    if (h == null || !h.IsAlive || h.Team == Team.Props) continue;
                    if (Vector3.Distance(Flat(h.transform.position), Flat(at)) < MasonryClear + h.BodyRadius) { clear = false; break; }
                }
                if (!clear) continue;
                masonryPending.RemoveAt(i);
                ServerSpawnMasonry(at, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ShiftComboRpc(Vector3 at, byte how) =>
            UI.GameHud.ShowCombo(at, how == 0 ? "CRUSHED" : "TAKEN BY THE VOID", how == 0 ? new Color(0.9f, 0.82f, 0.65f) : new Color(0.72f, 0.5f, 1f));

        private void TickFissure(ShiftZone z, bool first)
        {
            foreach (var p in StandingPlayers())
            {
                var h = p.Health;
                if (!InLane(z, p.transform.position, h.BodyRadius)) continue;
                if (first)
                {
                    HitPlayer(h, FissureBite, p.transform.position + Vector3.down, Vector3.up * 5f);
                    h.ServerScorch(4f, ulong.MaxValue);
                    shiftTickAt[h] = Time.time;
                }
                else if (Lingering(h, LingerTick))
                {
                    HitPlayer(h, FissureBurn, p.transform.position + Vector3.down, Vector3.zero);
                    h.ServerScorch(2f, ulong.MaxValue);
                }
            }
            if (!first && Time.time < z.NextSync) return;
            z.NextSync = Time.time + LingerTick;
            var mid = z.At + z.Dir * (z.Length / 2f);
            foreach (var h in CombatQuery.Circle(mid, z.Length / 2f + 1f, Team.Enemies))
            {
                if (!h.TryGetComponent<EnemyBrain>(out var brain) || brain is BossBrain || !InLane(z, h.transform.position, h.BodyRadius)) continue;
                h.Tag("Fissure").ServerDamage(h.Max.Value * (first ? 0.3f : 0.04f), h.transform.position + Vector3.down);
                h.ServerScorch(first ? 4f : 2f, ulong.MaxValue);
                if (!h.IsAlive) EnvKillRpc(h.Center, 1);
            }
        }

        private void TickLight(ShiftZone z)
        {
            var room = Layout.BossRoom;
            PlayerLife target = null;
            foreach (var p in shiftTargets) if (p != null && p.NetworkObjectId == z.Target && p.Targetable) target = p;
            if (target == null)
            {
                CollectShiftTargets(room);
                float best = float.MaxValue;
                foreach (var p in shiftTargets)
                {
                    float d = Vector3.Distance(Flat(p.transform.position), Flat(z.At));
                    if (d < best) { best = d; target = p; }
                }
                if (target != null) z.Target = target.NetworkObjectId;
            }
            if (target != null)
            {
                var goal = target.transform.position;
                var next = Vector3.MoveTowards(Flat(z.At), Flat(goal), z.Speed * Time.deltaTime);
                next.x = Mathf.Clamp(next.x, room.Center.x - room.Size.x / 2f + 1f, room.Center.x + room.Size.x / 2f - 1f);
                next.z = Mathf.Clamp(next.z, room.Center.z - room.Size.y / 2f + 1f, room.Center.z + room.Size.y / 2f - 1f);
                z.At = new Vector3(next.x, Mathf.MoveTowards(z.At.y, goal.y, 4f * Time.deltaTime), next.z);
            }
            if (Time.time >= z.NextSync)
            {
                z.NextSync = Time.time + LightSync;
                LightAtRpc(z.Id, z.At);
            }
            foreach (var p in StandingPlayers())
            {
                var h = p.Health;
                if (Vector3.Distance(Flat(p.transform.position), Flat(z.At)) > z.Radius + h.BodyRadius * 0.5f || Mathf.Abs(p.transform.position.y - z.At.y) > 2.5f) continue;
                if (Lingering(h, LingerTick)) HitPlayer(h, LightBite, z.At + Vector3.up * 6f, Vector3.zero);
            }
        }

        private void OpenVoid(ulong cells)
        {
            ArenaCrack.Value &= ~cells;
            ArenaVoid.Value |= cells;
            var room = Layout.BossRoom;
            var grid = GridOf(room);
            for (int i = 0; i < grid.Count; i++)
            {
                if ((cells & (1UL << i)) == 0) continue;
                var go = new GameObject("VoidObstacle");
                go.transform.SetParent(LevelRoot, false);
                go.transform.position = grid.Centre(i);
                var obstacle = go.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.center = Vector3.up;
                obstacle.size = new Vector3(grid.CellX - 0.1f, 2f, grid.CellZ - 0.1f);
                obstacle.carving = true;
                voidObstacles.Add(go);
            }
        }

        private void TickVoidFalls()
        {
            ulong fallen = ArenaVoid.Value;
            if (fallen == 0) return;
            var room = Layout.BossRoom;
            var grid = GridOf(room);
            foreach (var p in PlayerLife.All)
            {
                if (p == null || p.Health == null || !p.Health.IsAlive) continue;
                var feet = p.transform.position;
                int i = grid.IndexAt(feet);
                if (i < 0 || (fallen & (1UL << i)) == 0 || feet.y > grid.Floor + 0.7f || !room.Contains(feet)) continue;
                if (voidFellAt.TryGetValue(p.Health, out float t) && Time.time - t < VoidFallCooldown) continue;
                voidFellAt[p.Health] = Time.time;
                var safe = NearestSolidCell(grid, fallen, feet);
                HitPlayer(p.Health, VoidBite, feet + Vector3.down * 3f, Vector3.zero);
                if (p.TryGetComponent<PlayerDebuffs>(out var deb)) deb.ServerDaze(1f);
                if (p.TryGetComponent<NetworkPlayer>(out var np)) np.RescueRpc(safe + Vector3.up * 0.1f);
                VoidFallRpc(feet, safe);
            }
            foreach (var h in CombatQuery.Circle(room.Center, Mathf.Max(room.Size.x, room.Size.y), Team.Enemies))
            {
                if (!h.TryGetComponent<EnemyBrain>(out var brain) || brain is BossBrain) continue;
                int i = grid.IndexAt(h.transform.position);
                if (i < 0 || (fallen & (1UL << i)) == 0 || h.transform.position.y > grid.Floor + 0.7f) continue;
                brain.ServerFallIntoAbyss(h.transform.position, ulong.MaxValue);
                ShiftComboRpc(h.transform.position + Vector3.up * 1.5f, 1);
            }
        }

        private static Vector3 NearestSolidCell(VoidGrid grid, ulong fallen, Vector3 from)
        {
            float best = float.MaxValue;
            var spot = from;
            for (int i = 0; i < grid.Count; i++)
            {
                if ((fallen & (1UL << i)) != 0) continue;
                var c = grid.Centre(i);
                float d = Vector3.Distance(Flat(c), Flat(from));
                if (d >= best || !NavMesh.SamplePosition(c, out var hit, Mathf.Min(grid.CellX, grid.CellZ) / 2f, NavMesh.AllAreas)) continue;
                best = d;
                spot = hit.position;
            }
            return spot;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void VoidFallRpc(Vector3 from, Vector3 to) => Art.ArenaVoidView.Fell(from, to);
    }
}
