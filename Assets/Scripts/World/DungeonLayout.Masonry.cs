using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonLayout
    {
        // Overhead spans open floor: walls and pillars stand on it, an overhead mass hangs above it.
        public enum MasonryKind : byte { Wall, Pier, Column, Parapet, Rack, Corner, Overhead, Grille }

        public readonly struct Masonry
        {
            public readonly MasonryKind Kind;
            public readonly Vector3 At;
            public readonly Vector2 Half;
            public readonly float Yaw, Low, High;

            public Masonry(MasonryKind kind, Vector3 at, float halfX, float halfZ, float low, float high, float yaw = 0f)
            {
                Kind = kind;
                At = new Vector3(at.x, 0f, at.z);
                Half = new Vector2(halfX, halfZ);
                Yaw = yaw;
                Low = low;
                High = high;
            }

            public bool Holds(Vector3 p, float pad)
            {
                float dx = p.x - At.x, dz = p.z - At.z, r = Yaw * Mathf.Deg2Rad, cos = Mathf.Cos(r), sin = Mathf.Sin(r);
                return Mathf.Abs(dx * cos - dz * sin) < Half.x + pad && Mathf.Abs(dx * sin + dz * cos) < Half.y + pad;
            }

            public Props.Footprint Footprint => new Props.Footprint { At = At + Vector3.up * Low, Half = Half, Yaw = Yaw, Height = High - Low, What = "Masonry" };
        }

        public const float HeadRoom = 2.2f, LowCeiling = 4.7f;
        public const float NaveHalf = 6f, HallPier = 0.6f, HallPierFirst = 4f, HallPierStep = 4.4f, AisleHeight = 5.2f;
        public const float CryptSize = 22f, CoffinStep = 4.6f, BayDivider = 3.2f, CryptPier = 0.8f, CryptPierInset = 5.9f;
        public const int CoffinsPerWall = 4;
        public const float RitualRing = 5.2f, AmbulatoryRadius = 8f, ParapetHeight = 1f;
        public const float PyreArm = 7.5f, PyreCellHeight = 3.2f, PyreCellDoor = 2.3f, PyreCellWall = 0.3f;
        public const float WarrenGap = 2.7f, WarrenWall = 0.28f, WarrenPost = 0.4f;
        public const int WarrenCells = 3, WarrenLoops = 2;
        public const float TierRise = 1.3f, TierStart = 3.9f, TierDepth = 2.8f, TierStairRun = 2f, TierStairWidth = 5f, TierFlank = 0.3f, TierTop = 4.5f, ValleyWidth = 32f;
        public const int TerraceTiers = 3;
        public const float GateHalf = 2.1f, GateHeight = 3f;
        public const float ProvingRing = 5.5f, RackHeight = 1.9f, RackHalfLength = 3.5f, RackHalfDepth = 0.35f, HoleShrineClear = 3.6f;

        public const float CourtSize = 28f, CourtWalkHeight = CorridorHeight + 0.1f, CourtPier = 0.5f;
        public const float CisternGrid = 2.9f, CisternBay = 5.2f, CisternColumn = 0.45f;
        public const float BladeGate = 3.2f, BladeGateHeight = 4.2f, BladeGateSet = 1.3f;
        public const float DeckPierFirst = 2.9f, DeckPierStep = 4.2f, DeckPier = 0.45f;
        public const float PylonHalf = 0.45f, PylonHeight = 4.6f, ChasmBridge = 2.2f;
        public const float VaultBars = 0.6f, VaultGate = 1.6f, VaultLintel = 3.3f;
        public const float HearthHalf = 1.8f, HearthPier = 0.9f, HearthDeep = 1.6f, HearthHeight = 3.6f, GutterAcross = 3f, GutterHalf = 0.4f, GutterHeight = 0.9f;

        public static bool Blocked(Room room, Vector3 p, float pad, float low = 0f, float high = HeadRoom)
        {
            foreach (var m in room.Stonework)
                if (m.Low < high && m.High > low && m.Holds(p, pad)) return true;
            return false;
        }

        private const float HollowHeight = 1.9f, HollowHalf = 0.5f;

        // Stone and raised blocks big enough for a foe to stand inside. Their colliders are only a skin, so the floor within would bake as walkable.
        public static IEnumerable<Masonry> Hollows(Room room)
        {
            foreach (var (r, top) in room.Raised)
                if (top > HollowHeight && Mathf.Min(r.width, r.height) / 2f > HollowHalf)
                    yield return new Masonry(MasonryKind.Wall, new Vector3(r.center.x, 0f, r.center.y), r.width / 2f, r.height / 2f, 0f, top);
            foreach (var m in room.Stonework)
                if (m.Low <= 0f && m.High > HollowHeight && Mathf.Min(m.Half.x, m.Half.y) > HollowHalf) yield return m;
        }

        public static bool LaneOpen(Room room, Vector3 from, Vector3 to, float half)
        {
            int steps = Mathf.CeilToInt(Vector3.Distance(from, to));
            for (int i = 0; i <= steps; i++)
                if (Blocked(room, Vector3.Lerp(from, to, i / (float)steps), half)) return false;
            return true;
        }

        private static Vector3 Toward(float yaw) => new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(yaw * Mathf.Deg2Rad));

        private static void CutCorners(Room room, float leg, Vector3 toward = default)
        {
            float half = leg / Mathf.Sqrt(2f);
            foreach (var (sx, sz) in Corners)
            {
                if (toward != default && Vector3.Dot(toward, new Vector3(sx, 0f, sz)) < 0f) continue;
                var corner = room.Center + new Vector3(sx * room.Size.x / 2f, 0f, sz * room.Size.y / 2f);
                var inward = new Vector3(-sx, 0f, -sz).normalized;
                room.Stonework.Add(new Masonry(MasonryKind.Corner, corner + inward * (half / 2f), half, half / 2f, 0f, room.Height, sx * sz > 0f ? 45f : -45f));
            }
        }

        private static readonly (float sx, float sz)[] Corners = { (1f, 1f), (-1f, 1f), (1f, -1f), (-1f, -1f) };

        private static float OctagonLeg(float size) => size * (1f - 1f / Mathf.Sqrt(2f));

        public static bool HallRunsX(Room room) => room.Size.x > room.Size.y;

        private static void ShapeGreatHall(Room room)
        {
            room.Feature = RoomFeature.GreatHall;
            int alongX = (room.Doors[1] ? 1 : 0) + (room.Doors[3] ? 1 : 0), alongZ = (room.Doors[0] ? 1 : 0) + (room.Doors[2] ? 1 : 0);
            room.Size = alongX > alongZ ? new Vector2(34f, 24f) : new Vector2(24f, 34f);
            room.Height = 13f;
            bool runsX = HallRunsX(room);
            var run = runsX ? Vector3.right : Vector3.forward;
            var across = runsX ? Vector3.forward : Vector3.right;
            float half = 17f, wall = 12f;
            foreach (float s in new[] { -1f, 1f })
            {
                float deep = (wall - NaveHalf) / 2f;
                var aisle = room.Center + across * (s * (NaveHalf + deep));
                room.Stonework.Add(new Masonry(MasonryKind.Overhead, aisle, runsX ? half : deep, runsX ? deep : half, AisleHeight, room.Height));
                foreach (float e in new[] { -1f, 1f })
                    for (float t = HallPierFirst; t < half; t += HallPierStep)
                        room.Stonework.Add(new Masonry(MasonryKind.Pier, room.Center + across * (s * (NaveHalf + HallPier)) + run * (e * t), HallPier, HallPier, 0f, AisleHeight));
            }
        }

        private static void ShapeCrypt(Room room)
        {
            room.Feature = RoomFeature.Crypt;
            room.Size = new Vector2(CryptSize, CryptSize);
            room.Height = LowCeiling;
            room.FeatureSpots.AddRange(CoffinSpots(room, CoffinSpacing));
            foreach (var (sx, sz) in Corners)
                room.Stonework.Add(new Masonry(MasonryKind.Pier, room.Center + new Vector3(sx * (room.Size.x / 2f - CryptPierInset), 0f, sz * (room.Size.y / 2f - CryptPierInset)), CryptPier, CryptPier, 0f, room.Height));
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side == 0 || side == 2;
                var outward = new Vector3(Dir[side].x, 0f, Dir[side].y);
                var along = alongX ? Vector3.right : Vector3.forward;
                for (int i = 1 - CoffinsPerWall / 2; i < CoffinsPerWall / 2; i++)
                {
                    float t = i * CoffinStep;
                    if (room.Doors[side] && i == 0) continue;
                    var at = room.Center + outward * (CryptSize / 2f - BayDivider / 2f) + along * t;
                    room.Stonework.Add(new Masonry(MasonryKind.Wall, at, alongX ? 0.25f : BayDivider / 2f, alongX ? BayDivider / 2f : 0.25f, 0f, room.Height));
                }
            }
        }

        private static void ShapeRitual(Room room)
        {
            room.Size = new Vector2(26f, 26f);
            room.Height = 8f;
            for (int i = 0; i < 3; i++)
                room.FeatureSpots.Add(room.Center + Toward(i * 120f) * RitualRing);
            CutCorners(room, OctagonLeg(26f));
            for (int k = 0; k < 8; k++)
                room.Stonework.Add(new Masonry(MasonryKind.Column, room.Center + Toward(22.5f + k * 45f) * AmbulatoryRadius, 0.55f, 0.55f, 0f, room.Height, 22.5f + k * 45f));
            float reach = AmbulatoryRadius * Mathf.Cos(22.5f * Mathf.Deg2Rad), length = AmbulatoryRadius * Mathf.Sin(22.5f * Mathf.Deg2Rad) - 0.5f;
            for (int k = 0; k < 4; k++)
                room.Stonework.Add(new Masonry(MasonryKind.Parapet, room.Center + Toward(45f + k * 90f) * reach, length, 0.22f, 0f, ParapetHeight, 45f + k * 90f));
        }

        private static void ShapePyre(Room room)
        {
            room.Size = new Vector2(Mathf.Max(room.Size.x, 26f), Mathf.Max(room.Size.y, 26f));
            room.Height = 11f;
            room.FeatureSpots.Add(room.Center);
            float hx = room.Size.x / 2f, hz = room.Size.y / 2f;
            foreach (var (sx, sz) in Corners)
            {
                Vector3 At(float x, float z) => room.Center + new Vector3(sx * x, 0f, sz * z);
                float dx = (hx - PyreArm) / 2f, dz = (hz - PyreArm) / 2f;
                room.Stonework.Add(new Masonry(MasonryKind.Overhead, At(PyreArm + dx, PyreArm + dz), dx, dz, PyreCellHeight, room.Height));
                float endX = (hx - PyreArm - PyreCellDoor) / 4f, endZ = (hz - PyreArm - PyreCellDoor) / 4f;
                foreach (bool far in new[] { false, true })
                {
                    float x = far ? hx - endX : PyreArm + endX, z = far ? hz - endZ : PyreArm + endZ;
                    room.Stonework.Add(new Masonry(MasonryKind.Wall, At(x, PyreArm + PyreCellWall), endX, PyreCellWall, 0f, PyreCellHeight));
                    float inset = far ? 0f : PyreCellWall;
                    room.Stonework.Add(new Masonry(MasonryKind.Wall, At(PyreArm + PyreCellWall, z + inset), PyreCellWall, endZ - inset, 0f, PyreCellHeight));
                }
            }
        }

        private static void ShapeLightless(Room room)
        {
            room.Size = new Vector2(Mathf.Max(room.Size.x, 23f), Mathf.Max(room.Size.y, 23f));
            room.Height = LowCeiling;
            int door = System.Array.IndexOf(room.Doors, true);
            var inward = -new Vector3(Dir[door].x, 0f, Dir[door].y);
            var across = new Vector3(-inward.z, 0f, inward.x);
            float half = (door == 0 || door == 2 ? room.Size.y : room.Size.x) / 2f, wide = (door == 0 || door == 2 ? room.Size.x : room.Size.y) / 2f;
            room.FeatureSpots.Add(room.Center - inward * (half - 2.4f) + across * 1.8f);
            room.FeatureSpots.Add(room.Center + inward * (half - 1.8f) + across * ((room.DecorSeed & 1) == 0 ? wide : -wide) * (2f / WarrenCells));
            CutWarren(room, new System.Random(room.DecorSeed ^ 0x3c3c));
        }

        // Every cell joins the others through a spanning tree of gaps, so no seed walls one off; a few extra gaps make loops.
        private static void CutWarren(Room room, System.Random rng)
        {
            const int n = WarrenCells;
            var edges = new List<(int a, int b)>();
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    if (x + 1 < n) edges.Add((z * n + x, z * n + x + 1));
                    if (z + 1 < n) edges.Add((z * n + x, (z + 1) * n + x));
                }
            Shuffle(edges, rng);
            var group = new int[n * n];
            for (int i = 0; i < group.Length; i++) group[i] = i;
            var closed = new List<(int a, int b)>();
            foreach (var (a, b) in edges)
            {
                int from = group[b], to = group[a];
                if (from == to) { closed.Add((a, b)); continue; }
                for (int i = 0; i < group.Length; i++) if (group[i] == from) group[i] = to;
            }
            closed.RemoveRange(0, WarrenLoops);
            float cx = room.Size.x / n, cz = room.Size.y / n;
            foreach (var (sx, sz) in Corners)
                room.Stonework.Add(new Masonry(MasonryKind.Pier, room.Center + new Vector3(sx * cx / 2f, 0f, sz * cz / 2f), WarrenPost, WarrenPost, 0f, room.Height));
            foreach (var (a, b) in edges)
            {
                bool eastWest = b == a + 1;
                var cell = room.Center + new Vector3((a % n - 1) * cx, 0f, (a / n - 1) * cz);
                var mid = cell + (eastWest ? new Vector3(cx / 2f, 0f, 0f) : new Vector3(0f, 0f, cz / 2f));
                var along = eastWest ? Vector3.forward : Vector3.right;
                float length = eastWest ? cz : cx;
                void Wall(float from, float to)
                {
                    var at = mid + along * ((from + to) / 2f);
                    float h = (to - from) / 2f;
                    room.Stonework.Add(new Masonry(MasonryKind.Wall, at, eastWest ? WarrenWall : h, eastWest ? h : WarrenWall, 0f, room.Height));
                }
                int row = eastWest ? a / n : a % n;
                float low = row == 0 ? -length / 2f : WarrenPost - length / 2f, high = row == n - 1 ? length / 2f : length / 2f - WarrenPost;
                if (closed.Contains((a, b))) { Wall(low, high); continue; }
                float gap = ((float)rng.NextDouble() * 2f - 1f) * (length / 2f - WarrenGap / 2f - 1f);
                Wall(low, gap - WarrenGap / 2f);
                Wall(gap + WarrenGap / 2f, high);
                room.Gaps.Add((mid + along * gap, along));
            }
        }

        private static bool ShapeTerrace(Room room)
        {
            room.Size = new Vector2(Mathf.Max(room.Size.x, 28f), Mathf.Max(room.Size.y, 28f));
            room.Height = 10f;
            int side = System.Array.IndexOf(room.Doors, false);
            if (side < 0) return false;
            for (int s = 0; s < 4; s++) if (!room.Doors[s] && room.Doors[(s + 2) % 4]) { side = s; break; }
            // Doors only in two facing walls: a bank on each of the others makes the way through a valley.
            if (!room.Doors[side] && !room.Doors[(side + 2) % 4])
            {
                room.Size = side % 2 == 0 ? new Vector2(room.Size.x, ValleyWidth) : new Vector2(ValleyWidth, room.Size.y);
                float start = ValleyWidth / 2f - TierDepth * (TerraceTiers - 1) - TierTop;
                RaiseBank(room, side, start);
                RaiseBank(room, (side + 2) % 4, start);
            }
            else RaiseBank(room, side, TierStart);
            return true;
        }

        private static bool TopTier(int step) => step % TerraceTiers == TerraceTiers - 1;

        private static void RaiseBank(Room room, int side, float start)
        {
            var outward = new Vector3(Dir[side].x, 0f, Dir[side].y);
            bool alongX = side == 0 || side == 2;
            var along = alongX ? Vector3.right : Vector3.forward;
            float wallLen = alongX ? room.Size.x : room.Size.y, half = (alongX ? room.Size.y : room.Size.x) / 2f;
            for (int i = 0; i < TerraceTiers; i++)
            {
                float from = start + TierDepth * i, deep = half - from, rise = TierRise * (i + 1);
                var mid = room.Center + outward * (from + deep / 2f);
                var size = alongX ? new Vector2(wallLen, deep) : new Vector2(deep, wallLen);
                room.Raised.Add((new Rect(mid.x - size.x / 2f, mid.z - size.y / 2f, size.x, size.y), rise));
                foreach (float t in i == 0 ? new[] { 0f, -TierFlank, TierFlank } : new[] { 0f })
                {
                    var high = room.Center + outward * from + along * (t * wallLen) + Vector3.up * rise;
                    room.Ramps.Add((high - outward * TierStairRun - Vector3.up * TierRise, high, t == 0f ? TierStairWidth : 2.4f));
                }
            }
        }

        // The part of a raised step that no higher step covers.
        public static Rect Tread(Room room, int step)
        {
            var r = room.Raised[step].r;
            if (room.Feature != RoomFeature.Terrace || TopTier(step)) return r;
            var next = room.Raised[step + 1].r;
            if (next.yMin > r.yMin + 0.1f) return Rect.MinMaxRect(r.xMin, r.yMin, r.xMax, next.yMin);
            if (next.yMax < r.yMax - 0.1f) return Rect.MinMaxRect(r.xMin, next.yMax, r.xMax, r.yMax);
            return next.xMin > r.xMin + 0.1f ? Rect.MinMaxRect(r.xMin, r.yMin, next.xMin, r.yMax) : Rect.MinMaxRect(next.xMax, r.yMin, r.xMax, r.yMax);
        }

        // The wall stands across the way in, so the gate faces whoever opens the door.
        private static void ShapeRampart(Room room)
        {
            room.Size = new Vector2(Mathf.Max(room.Size.x, 28f), Mathf.Max(room.Size.y, 28f));
            room.Height = 10f;
            int entry = System.Array.FindIndex(room.Doors, d => d);
            for (int s = 0; s < 4; s++) if (room.Doors[s] && room.Doors[(s + 2) % 4]) { entry = s; break; }
            bool runsX = entry % 2 == 0;
            float sign = -(runsX ? Dir[entry].y : Dir[entry].x), length = runsX ? room.Size.x : room.Size.y;
            var along = runsX ? Vector3.right : Vector3.forward;
            var across = (runsX ? Vector3.forward : Vector3.right) * sign;
            var mid = room.Center + across * (CorridorWidth / 2f + RampartWidth / 2f + 0.9f);
            float segment = length / 2f - GateHalf;
            foreach (float s in new[] { -1f, 1f })
            {
                var at = mid + along * (s * (GateHalf + segment / 2f));
                var size = runsX ? new Vector2(segment, RampartWidth) : new Vector2(RampartWidth, segment);
                room.Raised.Add((new Rect(at.x - size.x / 2f, at.z - size.y / 2f, size.x, size.y), RampartHeight));
                var high = mid + along * (s * (length / 2f - 1.7f)) + across * (RampartWidth / 2f) + Vector3.up * RampartHeight;
                room.Ramps.Add((high + across * (RampartHeight / 0.6f) - Vector3.up * RampartHeight, high, 2.4f));
            }
            room.Stonework.Add(new Masonry(MasonryKind.Overhead, mid, runsX ? GateHalf : RampartWidth / 2f, runsX ? RampartWidth / 2f : GateHalf, GateHeight, RampartHeight));
        }

        // Roofs the walk round an open middle that rises to the full height.
        private static void RoofWalk(Room room, Rect open)
        {
            var b = room.Bounds;
            void Mass(float x0, float x1, float z0, float z1) =>
                room.Stonework.Add(new Masonry(MasonryKind.Overhead, new Vector3((x0 + x1) / 2f, 0f, (z0 + z1) / 2f), (x1 - x0) / 2f, (z1 - z0) / 2f, CourtWalkHeight, room.Height));
            Mass(b.xMin, b.xMax, b.yMin, open.yMin);
            Mass(b.xMin, b.xMax, open.yMax, b.yMax);
            Mass(b.xMin, open.xMin, open.yMin, open.yMax);
            Mass(open.xMax, b.xMax, open.yMin, open.yMax);
        }

        private static void ShapeCloister(Room room)
        {
            room.Size = new Vector2(CourtSize, CourtSize);
            room.Height = 11f;
            room.Low = new Rect(room.Center.x - room.Size.x * 0.3f, room.Center.z - room.Size.y * 0.3f, room.Size.x * 0.6f, room.Size.y * 0.6f);
            RoofWalk(room, room.Low);
            float line = room.Low.width / 2f + CourtPier;
            foreach (var (sx, sz) in Corners)
            {
                room.Stonework.Add(new Masonry(MasonryKind.Pier, room.Center + new Vector3(sx * line, 0f, sz * line), CourtPier, CourtPier, 0f, CourtWalkHeight));
                foreach (float t in CloisterPiers)
                {
                    room.Stonework.Add(new Masonry(MasonryKind.Pier, room.Center + new Vector3(sx * t, 0f, sz * line), CourtPier, CourtPier, 0f, CourtWalkHeight));
                    room.Stonework.Add(new Masonry(MasonryKind.Pier, room.Center + new Vector3(sx * line, 0f, sz * t), CourtPier, CourtPier, 0f, CourtWalkHeight));
                }
            }
        }

        public static readonly float[] CloisterPiers = { 2.7f, 5.8f };

        private static void ShapeCistern(Room room, System.Random rng)
        {
            room.Size = new Vector2(24f, 24f);
            room.Height = 5f;
            room.Low = new Rect(room.Center.x - room.Size.x / 2f + 2.5f, room.Center.z - room.Size.y / 2f + 2.5f, room.Size.x - 5f, room.Size.y - 5f);
            foreach (var (sx, sz) in Corners)
                foreach (float x in CisternLines)
                    foreach (float z in CisternLines)
                        room.Stonework.Add(new Masonry(MasonryKind.Column, room.Center + new Vector3(sx * x, 0f, sz * z), CisternColumn, CisternColumn, -CisternDepth, room.Height));
            PlaceStones(room, rng);
            room.FeatureSpots.RemoveAll(p => Blocked(room, p, 1.1f));
        }

        public static readonly float[] CisternLines = { CisternGrid, CisternGrid + CisternBay };

        // Every blade hangs just behind its own gate, seen from the middle of the hall.
        private static void ShapePendulums(Room room, System.Random rng)
        {
            int across = (room.Doors[1] ? 1 : 0) + (room.Doors[3] ? 1 : 0), up = (room.Doors[0] ? 1 : 0) + (room.Doors[2] ? 1 : 0);
            bool alongX = across > up;
            room.Size = alongX ? new Vector2(30f, 16f) : new Vector2(16f, 30f);
            room.Height = 9f;
            var run = alongX ? Vector3.right : Vector3.forward;
            var side = alongX ? Vector3.forward : Vector3.right;
            foreach (float s in new[] { -1f, 1f })
                foreach (float t in new[] { 5.6f, 11.4f })
                {
                    float blade = t + (float)(rng.NextDouble() - 0.5) * 0.4f;
                    room.FeatureSpots.Add(room.Center + run * (s * blade));
                    var gate = room.Center + run * (s * (blade - BladeGateSet));
                    float stub = (8f - BladeGate) / 2f;
                    foreach (float e in new[] { -1f, 1f })
                        room.Stonework.Add(new Masonry(MasonryKind.Wall, gate + side * (e * (BladeGate + stub)), alongX ? 0.3f : stub, alongX ? stub : 0.3f, 0f, room.Height));
                    room.Stonework.Add(new Masonry(MasonryKind.Overhead, gate, alongX ? 0.3f : BladeGate, alongX ? BladeGate : 0.3f, BladeGateHeight, room.Height));
                }
        }

        private static void ShapeGallery(Room room)
        {
            int across = (room.Doors[1] ? 1 : 0) + (room.Doors[3] ? 1 : 0), up = (room.Doors[0] ? 1 : 0) + (room.Doors[2] ? 1 : 0);
            bool longX = across > up;
            room.Size = longX ? new Vector2(32f, 20f) : new Vector2(20f, 32f);
            room.Height = 11f;
            room.Balconies.Add(longX ? 0 : 1);
            room.Balconies.Add(longX ? 2 : 3);
        }

        // An arcade under the deck's edge, so the mezzanine shows the door a front of two storeys.
        private static void ArcadeUnderDeck(Room room, Vector3 face, Vector3 outward, Vector3 along, float wallLen, float stairAt, float top)
        {
            foreach (float s in new[] { -1f, 1f })
                for (float t = DeckPierFirst; t < wallLen / 2f - 0.6f; t += DeckPierStep)
                    if (Mathf.Abs(s * t - stairAt) > 2.2f) room.Stonework.Add(new Masonry(MasonryKind.Pier, face + outward * DeckPier + along * (s * t), DeckPier, DeckPier, 0f, top));
        }

        private static void ShapeSinkhole(Room room)
        {
            room.Size = new Vector2(Mathf.Max(room.Size.x, 24f), Mathf.Max(room.Size.y, 24f));
            room.Height = 14f;
            room.Pit = new Rect(room.Center.x - room.Size.x * 0.3f, room.Center.z - room.Size.y * 0.3f, room.Size.x * 0.6f, room.Size.y * 0.6f);
            room.Shaft = new Rect(room.Pit.xMin, room.Pit.yMin - PitStairWidth, room.Pit.width, room.Pit.height + PitStairWidth);
            RoofWalk(room, room.Hollow);
        }

        private static void ShapeChasm(Room room)
        {
            room.Feature = RoomFeature.Chasm;
            room.Size = new Vector2(Mathf.Max(room.Size.x, 26f), Mathf.Max(room.Size.y, 26f));
            room.Height = 12f;
            float pw = room.Size.x * 0.55f, pd = room.Size.y * 0.5f;
            room.Pit = new Rect(room.Center.x - pw / 2f, room.Center.z - pd / 2f, pw, pd);
            room.Shaft = room.Pit;
            float gate = ChasmBridge / 2f + PylonHalf + 0.25f;
            foreach (var (sx, sz) in Corners)
            {
                room.Stonework.Add(new Masonry(MasonryKind.Pier, room.Center + new Vector3(sx * (pw / 2f + PylonHalf + 0.3f), 0f, sz * gate), PylonHalf, PylonHalf, 0f, PylonHeight));
                room.Stonework.Add(new Masonry(MasonryKind.Pier, room.Center + new Vector3(sx * gate, 0f, sz * (pd / 2f + PylonHalf + 0.3f)), PylonHalf, PylonHalf, 0f, PylonHeight));
            }
        }

        public static bool ShapedSide(RoomFeature f) => f == RoomFeature.Proving || f == RoomFeature.Mirror || f == RoomFeature.Armoury
            || f == RoomFeature.Crucible || f == RoomFeature.Treasury || f == RoomFeature.Beggar || f == RoomFeature.Draught;

        // False leaves the room as it was: its secret niche has no wall to go in under the new shape.
        private static bool ShapeSide(Room room, RoomFeature feature)
        {
            if (!ShapedSide(feature)) return true;
            var (size, height) = (room.Size, room.Height);
            BuildSide(room, feature);
            if (room.Holes.TrueForAll(hole => MoveHole(room, hole))) return true;
            (room.Size, room.Height) = (size, height);
            room.Stonework.Clear();
            return false;
        }

        private static bool MoveHole(Room room, WallHole hole)
        {
            var (side, along) = (hole.Side, hole.Along);
            var frame = new RoomFrame(room);
            for (int turn = 0; turn < 4; turn++)
            {
                hole.Side = (side + turn) % 4;
                float reach = (hole.Side % 2 == 0 ? room.Size.x : room.Size.y) / 2f - WallHole.Width / 2f - 1f;
                foreach (float t in new[] { Mathf.Clamp(along, -reach, reach), 0f, reach * 0.5f, -reach * 0.5f, reach, -reach })
                {
                    hole.Along = t;
                    var face = room.HoleFace(hole);
                    if (room.Doors[hole.Side] || Blocked(room, face, WallHole.Width / 2f) || Vector3.Distance(face, frame.At(0f, frame.HalfBack)) < HoleShrineClear) continue;
                    if (ApproachClear(room, hole)) return true;
                }
            }
            (hole.Side, hole.Along) = (side, along);
            return false;
        }

        private static void BuildSide(Room room, RoomFeature feature)
        {
            var frame = new RoomFrame(room);
            bool deepZ = Mathf.Abs(frame.Back.z) > 0.5f;
            void Size(float wide, float deep, float height)
            {
                room.Size = deepZ ? new Vector2(wide, deep) : new Vector2(deep, wide);
                room.Height = height;
            }
            switch (feature)
            {
                case RoomFeature.Proving:
                {
                    Size(18f, 18f, 9f);
                    CutCorners(room, OctagonLeg(18f));
                    float length = ProvingRing * Mathf.Tan(22.5f * Mathf.Deg2Rad), first = deepZ ? 0f : 90f;
                    for (int k = 0; k < 8; k++)
                        if (k % 4 != 0)
                            room.Stonework.Add(new Masonry(MasonryKind.Parapet, room.Center + Toward(first + k * 45f) * ProvingRing, length, 0.22f, 0f, ParapetHeight, first + k * 45f));
                    break;
                }
                case RoomFeature.Mirror: Size(8f, 20f, 7f); break;
                case RoomFeature.Crucible:
                {
                    Size(14f, 17f, 8f);
                    float hearth = (deepZ ? room.Size.y : room.Size.x) / 2f - HearthDeep, front = -(deepZ ? room.Size.y : room.Size.x) / 2f + 4.6f, back = hearth - HearthDeep;
                    void Add(MasonryKind kind, float across, float depth, float halfAcross, float halfDepth, float low, float high) =>
                        room.Stonework.Add(new Masonry(kind, frame.At(across, depth), deepZ ? halfAcross : halfDepth, deepZ ? halfDepth : halfAcross, low, high));
                    foreach (float s in new[] { -1f, 1f })
                    {
                        Add(MasonryKind.Pier, s * (HearthHalf + HearthPier), hearth, HearthPier, HearthDeep, 0f, room.Height);
                        Add(MasonryKind.Parapet, s * GutterAcross, (front + back) / 2f, GutterHalf, (back - front) / 2f, 0f, GutterHeight);
                    }
                    Add(MasonryKind.Overhead, 0f, hearth, HearthHalf, HearthDeep, HearthHeight, room.Height);
                    break;
                }
                case RoomFeature.Treasury:
                    Size(14f, 18f, LowCeiling);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        room.Stonework.Add(new Masonry(MasonryKind.Wall, frame.At(s * 6.1f, VaultBars), deepZ ? 0.9f : 0.35f, deepZ ? 0.35f : 0.9f, 0f, room.Height));
                        float half = (5.2f - VaultGate) / 2f;
                        room.Stonework.Add(new Masonry(MasonryKind.Grille, frame.At(s * (VaultGate + half), VaultBars), deepZ ? half : 0.08f, deepZ ? 0.08f : half, 0f, VaultLintel));
                    }
                    room.Stonework.Add(new Masonry(MasonryKind.Overhead, frame.At(0f, VaultBars), deepZ ? 5.2f : 0.35f, deepZ ? 0.35f : 5.2f, VaultLintel, room.Height));
                    break;
                case RoomFeature.Beggar:
                {
                    Size(14f, 18f, 9f);
                    CutCorners(room, 4.2f, frame.Back);
                    float turn = (room.DecorSeed & 1) == 0 ? 1f : -1f;
                    foreach (var (across, depth, high) in new[] { (-4.3f, -4.6f, 5.8f), (4.3f, -4.6f, 1.3f), (-4.3f, 0.4f, 2.7f), (4.3f, 0.4f, 7f) })
                        room.Stonework.Add(new Masonry(MasonryKind.Column, frame.At(across * turn, depth), 0.5f, 0.5f, 0f, high));
                    break;
                }
                case RoomFeature.Draught:
                    Size(12f, 12f, 14f);
                    CutCorners(room, OctagonLeg(12f));
                    break;
                case RoomFeature.Armoury:
                    Size(14f, 18f, LowCeiling);
                    foreach (var (depth, side) in new[] { (-3.4f, -1f), (0.8f, 1f) })
                        room.Stonework.Add(new Masonry(MasonryKind.Rack, frame.At(side * 1.4f, depth), deepZ ? RackHalfLength : RackHalfDepth, deepZ ? RackHalfDepth : RackHalfLength, 0f, RackHeight));
                    break;
            }
        }
    }
}
