using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        public const float WallThickness = 0.8f;
        private const float FloorThickness = 0.4f;

        private static DungeonTheme theme = DungeonTheme.ByDepth[0];

        public const float ShaftHeight = 16f, ShaftWall = 0.6f;

        public static float LiftHoleHalf => DungeonDirector.ExitRadius + 0.5f;

        private static DungeonLayout.Room liftRoom;
        private static Vector3 liftHole;

        private const float DrawnArea = 16f;

        public static GameObject Build(DungeonLayout layout)
        {
            theme = DungeonTheme.ForDepth(layout.Depth);
            ArtLibrary.Remap = Themed ? KitMaterial : null;
            liftRoom = layout.BossRoom;
            liftHole = liftRoom != null ? layout.LiftSpot : Vector3.zero;
            Furnished.Clear();
            UnderRuneRooms = 0;
            var root = new GameObject("Dungeon (seed " + layout.Seed + ", depth " + layout.Depth + ")");
            ThemeSpots.Clear();
            Ghosts.Clear();
            Parts.Clear();
            WallPieceSpots.Clear();
            Inscriptions.Clear();
            var structure = new MeshKit.Batcher();
            var dressing = new MeshKit.Batcher();
            var lights = new GameObject("Lights").transform;
            lights.SetParent(root.transform, false);
            doorParent = lights;
            fineParent = root.transform;

            foreach (var room in layout.Rooms)
            {
                BuildRoom(room, structure, dressing, lights);
                FlushFine();
            }
            foreach (var room in layout.Rooms) if (room.Cellar) BuildCellar(room, structure, dressing, lights);
            foreach (var room in layout.Rooms) if (room.AnnexHost != null) BuildPassage(room, structure, dressing);
            foreach (var link in layout.Links)
            {
                BuildCorridor(layout.Rooms[link.A], layout.Rooms[link.B], link.Dir, structure, dressing, lights);
                FlushFine();
            }
            for (int ti = 0; ti < layout.FlameTraps.Count; ti++) FlameJet.Build(lights, layout.FlameTraps[ti], dressing, ti);
            for (int wi = 0; wi < layout.TripWires.Count; wi++) Art.TripWireArt.Build(lights, layout.TripWires[wi], wi);
            for (int di = 0; di < layout.Deadfalls.Count; di++) Art.DeadfallArt.Build(lights, layout.Deadfalls[di], di);
            if (layout.PeddlerSpot.HasValue)
            {
                var at = layout.PeddlerSpot.Value;
                Props.Merchant(lights, at, at + layout.PeddlerFacing * 3f, dressing);
                Props.Crate(dressing, at - layout.PeddlerFacing * 0.6f + new Vector3(layout.PeddlerFacing.z, 0f, -layout.PeddlerFacing.x) * 1.2f, 0.9f, 20f);
                Props.Candles(lights, at + layout.PeddlerFacing * 1.2f, new Color(1f, 0.75f, 0.45f));
            }

            Art.AmbientLife.Populate(lights, layout);

            FlushFine();
            structure.Build(root.transform, "Structure", collide: true, KitTint, area: DrawnArea);
            dressing.Build(root.transform, "Dressing", collide: true, KitTint, area: DrawnArea);
            soft.Build(root.transform, "Decor", collide: false, KitTint, area: DrawnArea);
            ReleaseTransientMeshes();

            if (theme.WaterDepth > 0f) BuildWater(layout, root.transform);

            ApplyAtmosphere(theme);
            root.AddComponent<LightBudget>();
            PropColliders.Add(root.transform);
            return root;
        }

        private static void BuildWater(DungeonLayout layout, Transform parent)
        {
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            foreach (var room in layout.Rooms)
            {
                min = Vector2.Min(min, new Vector2(room.Center.x - room.Size.x, room.Center.z - room.Size.y));
                max = Vector2.Max(max, new Vector2(room.Center.x + room.Size.x, room.Center.z + room.Size.y));
            }

            var size = max - min;
            var center = new Vector3((min.x + max.x) / 2f, theme.WaterDepth, (min.y + max.y) / 2f);
            var water = MeshKit.Part(parent, "Water", MeshKit.Box(new Vector3(size.x, 0.01f, size.y)), Mat.Water, center);
            var r = water.GetComponent<Renderer>();
            ArtLibrary.Tint(r, theme.WaterColor);
            water.AddComponent<WaterFlow>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public static void ApplyAtmosphere(DungeonTheme t = null)
        {
            t ??= DungeonTheme.ByDepth[0];
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = t.AmbientSky;
            RenderSettings.ambientEquatorColor = t.AmbientEquator;
            RenderSettings.ambientGroundColor = t.AmbientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = t.Fog;
            RenderSettings.fogDensity = t.FogDensity;

            RenderSettings.reflectionIntensity = 0.12f;

            foreach (var cam in Camera.allCameras) cam.backgroundColor = t.Fog;
        }

        private static void BuildLiftShaft(DungeonLayout.Room room, MeshKit.Batcher structure, MeshKit.Batcher dressing, Transform lights)
        {
            float h = room.Height, half = LiftHoleHalf, y = h + FloorThickness / 2f;
            float minX = room.Center.x - room.Size.x / 2f - WallThickness, maxX = room.Center.x + room.Size.x / 2f + WallThickness;
            float minZ = room.Center.z - room.Size.y / 2f - WallThickness, maxZ = room.Center.z + room.Size.y / 2f + WallThickness;
            float hx0 = liftHole.x - half, hx1 = liftHole.x + half, hz0 = liftHole.z - half, hz1 = liftHole.z + half;

            void Slab(float x0, float x1, float z0, float z1)
            {
                if (x1 - x0 < 0.01f || z1 - z0 < 0.01f) return;
                structure.AddBox(new Vector3((x0 + x1) / 2f, y, (z0 + z1) / 2f), new Vector3(x1 - x0, FloorThickness, z1 - z0), Mat.StoneWall);
            }
            Slab(minX, maxX, minZ, hz0);
            Slab(minX, maxX, hz1, maxZ);
            Slab(minX, hx0, hz0, hz1);
            Slab(hx1, maxX, hz0, hz1);

            float mid = h + ShaftHeight / 2f, span = half * 2f + ShaftWall * 2f;
            var centre = new Vector3(liftHole.x, 0f, liftHole.z);
            structure.AddBox(centre + new Vector3(-half - ShaftWall / 2f, mid, 0f), new Vector3(ShaftWall, ShaftHeight, span), Mat.StoneWall);
            structure.AddBox(centre + new Vector3(half + ShaftWall / 2f, mid, 0f), new Vector3(ShaftWall, ShaftHeight, span), Mat.StoneWall);
            structure.AddBox(centre + new Vector3(0f, mid, -half - ShaftWall / 2f), new Vector3(half * 2f, ShaftHeight, ShaftWall), Mat.StoneWall);
            structure.AddBox(centre + new Vector3(0f, mid, half + ShaftWall / 2f), new Vector3(half * 2f, ShaftHeight, ShaftWall), Mat.StoneWall);
            structure.AddBox(centre + Vector3.up * (h + ShaftHeight + 0.2f), new Vector3(span, 0.4f, span), Mat.StoneWall);
            for (float band = h + 2.5f; band < h + ShaftHeight - 1f; band += 3.5f)
                foreach (var (dx, dz) in new[] { (1f, 0f), (-1f, 0f), (0f, 1f), (0f, -1f) })
                    dressing.AddBox(centre + new Vector3(dx * (half - 0.08f), band, dz * (half - 0.08f)), dx != 0f ? new Vector3(0.16f, 0.25f, half * 2f) : new Vector3(half * 2f, 0.25f, 0.16f), Mat.Wood);
            dressing.AddBox(centre + Vector3.up * (h - 0.15f), new Vector3(half * 2f + 0.5f, 0.3f, 0.25f), Mat.Steel);
            Art.LiftHatch.Build(lights, centre + Vector3.up * h, half);
        }

        private static void BuildRoom(DungeonLayout.Room room, MeshKit.Batcher structure, MeshKit.Batcher dressing, Transform lights)
        {
            var c = room.Center;
            float w = room.Size.x, d = room.Size.y, h = room.Height;
            string floorMat = Mat.Flagstone;

            if (room.Feature == RoomFeature.Chasm) BuildChasmFloor(room, structure, dressing, lights);
            else if (room.Feature == RoomFeature.Sinkhole) BuildSinkholeFloor(room, structure, dressing, lights);
            else if (room.Feature == RoomFeature.SunkenCourt) BuildLowFloor(room, DungeonLayout.SunkenDepth, 4.6f, structure, dressing, Mat.Flagstone);
            else if (room.Feature == RoomFeature.Cistern) BuildLowFloor(room, DungeonLayout.CisternDepth, 1.8f, structure, dressing, Mat.Rubble);
            else if (room.Feature == RoomFeature.Undercroft) BuildLowFloor(room, DungeonLayout.UndercroftDepth, 0f, structure, dressing, Mat.Rubble, edgeRamps: false);
            else if (room.Feature == RoomFeature.Descent) BuildDescent(room, structure, dressing);
            else if (room.Feature == RoomFeature.Stairwell) BuildStairFloor(room, structure);
            else if (room.Feature == RoomFeature.Lavafield) BuildLavaFloor(room, structure, dressing, new System.Random(room.DecorSeed ^ 0x1A7A));
            else structure.AddBox(c + Vector3.down * FloorThickness / 2f, new Vector3(w + WallThickness * 2f, FloorThickness, d + WallThickness * 2f), floorMat);
            if (room == liftRoom) BuildLiftShaft(room, structure, dressing, lights);
            else if (room.Feature == RoomFeature.Undervault) BuildStairCeiling(room, structure);
            else structure.AddBox(c + Vector3.up * (h + FloorThickness / 2f), new Vector3(w + WallThickness * 2f, FloorThickness, d + WallThickness * 2f), Mat.StoneWall);

            foreach (var (rr, top) in room.Raised)
            {
                var rc = new Vector3(rr.center.x, 0f, rr.center.y);
                structure.AddBox(rc + Vector3.up * (top / 2f - 0.02f), new Vector3(rr.width, top, rr.height), Mat.StoneWall);
                structure.AddBox(rc + Vector3.up * (top - 0.03f), new Vector3(rr.width - 0.1f, 0.08f, rr.height - 0.1f), Mat.Flagstone);
            }
            foreach (var (low, high, rw) in room.Ramps) Ramp(low, high, rw, structure, dressing);

            foreach (var (dr, top) in room.Decks) BuildDeck(room, dr, top, structure, lights);

            if (room.Feature == RoomFeature.Undercroft)
                foreach (var (sx, sz) in new[] { (1f, 1f), (-1f, 1f), (1f, -1f), (-1f, -1f) })
                    Props.Brazier(lights, new Vector3(room.Low.center.x + sx * (room.Low.width / 2f - 1.4f), -DungeonLayout.UndercroftDepth, room.Low.center.y + sz * (room.Low.height / 2f - 1.4f)), theme.TorchColor, false);

            for (int side = 0; side < 4; side++) BuildWall(room, side, structure);

            var rng = new System.Random(room.DecorSeed);

            bool dark = room.Feature == RoomFeature.Lightless;
            if (!dark) PlaceWallTorches(room, lights);
            WallBays(room, dressing, lights);
            shaftHoles.Clear();
            if (room.Kind != RoomKind.Start && !dark && room.Feature != RoomFeature.Descent && room.Feature != RoomFeature.Lavafield && room.Feature != RoomFeature.Stairwell && !room.Under) PlaceLightShafts(room, lights, dressing, rng);

            var kitRng = new System.Random(room.DecorSeed ^ 0x7a11);
            Ceiling(room, dressing, lights, kitRng);
            KitWalls(room, dressing);
            if (Themed) ThemedFloor(room, dressing, lights, kitRng);

            Revamp(room, dressing, lights);
            var middle = Centrepieces.Of(room);
            if (middle != Centrepieces.Kind.None) Centrepieces.Build(room, middle, dressing, lights, new System.Random(room.Id * 7919 + 17));

            switch (room.Feature)
            {
                case RoomFeature.Gallery: DressGallery(room, structure, dressing, lights, rng); return;
                case RoomFeature.SunkenCourt: DressSunken(room, dressing, lights, rng); return;
                case RoomFeature.Cistern: DressCistern(room, dressing, lights, lights, rng); return;
                case RoomFeature.Lavafield: DressLava(room, dressing, lights, rng); return;
                case RoomFeature.Pendulums: DressPendulums(room, dressing, lights, lights); return;
                case RoomFeature.Ritual: DressRitual(room, dressing, lights, rng); return;
                case RoomFeature.GreatHall: DressGreatHall(room, dressing, lights); return;
                case RoomFeature.Chasm: case RoomFeature.Sinkhole: return;
                case RoomFeature.Crypt: DressCrypt(room, dressing, lights, rng); return;
                case RoomFeature.Vault: DressVault(room, dressing, lights, rng); return;
                case RoomFeature.Fountain: return;
                case RoomFeature.Library: DressLibrary(room, dressing, lights, rng); return;
                case RoomFeature.Pyre: DressPyre(room, dressing, lights, rng); return;
                case RoomFeature.Gauntlet: DressGauntlet(room, dressing, lights, rng); return;
                case RoomFeature.Terrace: DressTerrace(room, dressing, lights, rng); return;
                case RoomFeature.Ziggurat: DressZiggurat(room, dressing, lights, rng); return;
                case RoomFeature.Treasury: case RoomFeature.Beggar: case RoomFeature.Proving: case RoomFeature.Armoury: case RoomFeature.Mirror: case RoomFeature.Oath: case RoomFeature.Statues: case RoomFeature.Chimes: case RoomFeature.Mirrors: case RoomFeature.Scales: case RoomFeature.Draught: case RoomFeature.Crucible:
                    DressSpecial(room, dressing, lights, rng); return;
                case RoomFeature.PilloryYard: case RoomFeature.CollapsedMine: case RoomFeature.OssuaryMaze: case RoomFeature.BloodwellAltar: case RoomFeature.ClockworkHall:
                case RoomFeature.FloodgateLock: case RoomFeature.GibbetCages: case RoomFeature.AlchemistWorkshop: case RoomFeature.GhoulKennel: case RoomFeature.OssuaryLift: case RoomFeature.WardingBell: case RoomFeature.ScryingPool: case RoomFeature.PressureVault:
                    DressMechanicRoom(room, structure, dressing, lights, rng); return;
                case RoomFeature.Panoply: DressSpecial(room, dressing, lights, rng); DressPanoply(room, dressing, lights); return;

                case RoomFeature.Mezzanine: case RoomFeature.Belfry: DressRoom(room, dressing, lights, rng, pillars: false); return;
                case RoomFeature.Undercroft: return;
                case RoomFeature.Descent: DressDescent(room, dressing, lights); return;
                case RoomFeature.Stairwell: BuildGrandStair(room, structure, dressing, lights); return;
                case RoomFeature.Undervault: case RoomFeature.Underward: case RoomFeature.Annex: DressUnder(room, dressing, lights, rng); return;
                case RoomFeature.Ruin: DressRuin(room, dressing, lights, rng); return;
                case RoomFeature.Rampart: DressRampart(room, dressing, lights, rng); return;
            }

            switch (room.Kind)
            {
                case RoomKind.Boss: DressBossRoom(room, dressing, lights); break;
                case RoomKind.Start: DressStartRoom(room, dressing, lights); ThemeDressing(room, dressing, lights, rng, 1); break;
                default: DressRoom(room, dressing, lights, rng); ThemeDressing(room, dressing, lights, rng, 2 + rng.Next(0, 3)); break;
            }
        }

        private static void DoorTrim(Vector3 wallCenter, Vector2 dir, bool alongX, MeshKit.Batcher b, float roomHeight)
        {
            if (Themed)
            {
                ThemedDoorTrim(wallCenter, dir, alongX, b, roomHeight);
                return;
            }
            float door = DungeonLayout.CorridorWidth;
            Vector3 Size(float len, float height) => alongX ? new Vector3(len, height, WallThickness) : new Vector3(WallThickness, height, len);
            Vector3 Along(float t) => alongX ? new Vector3(t, 0f, 0f) : new Vector3(0f, 0f, t);

            var inward = -new Vector3(dir.x, 0f, dir.y) * (WallThickness / 2f + 0.1f);
            b.AddBox(wallCenter + inward + Along(-door / 2f - 0.15f) + Vector3.up * DungeonLayout.CorridorHeight / 2f, Size(0.3f, DungeonLayout.CorridorHeight) + (alongX ? new Vector3(0, 0, -0.5f) : new Vector3(-0.5f, 0, 0)), Mat.Wood);
            b.AddBox(wallCenter + inward + Along(door / 2f + 0.15f) + Vector3.up * DungeonLayout.CorridorHeight / 2f, Size(0.3f, DungeonLayout.CorridorHeight) + (alongX ? new Vector3(0, 0, -0.5f) : new Vector3(-0.5f, 0, 0)), Mat.Wood);
            b.AddBox(wallCenter + inward + Vector3.up * (DungeonLayout.CorridorHeight + 0.15f), Size(door + 0.9f, 0.3f) + (alongX ? new Vector3(0, 0, -0.5f) : new Vector3(-0.5f, 0, 0)), Mat.Wood);

            var normal = new Vector3(dir.x, 0f, dir.y);
            float archY = DungeonLayout.CorridorHeight + 0.3f;
            float leg = door * 0.62f;
            foreach (float sgn in new[] { -1f, 1f })
            {
                var rot = Quaternion.AngleAxis(sgn * (alongX ? -32f : 32f), normal);
                b.AddBox(wallCenter + inward * 1.15f + Along(sgn * door * 0.25f) + Vector3.up * (archY + leg * 0.27f),
                    Size(leg, 0.32f) + (alongX ? new Vector3(0, 0, -0.55f) : new Vector3(-0.55f, 0, 0)), Mat.StoneWall, rot);
            }
            b.AddBox(wallCenter + inward * 1.2f + Vector3.up * (archY + leg * 0.55f), Size(0.32f, 0.42f) + (alongX ? new Vector3(0, 0, -0.5f) : new Vector3(-0.5f, 0, 0)), Mat.StoneWall);
        }

        private static Transform doorParent;

        private static void HangDoor(DungeonLayout.Room room, Vector3 wallCenter, Vector2 dir, bool alongX)
        {
            if (doorParent == null || room.Kind == RoomKind.Boss || room.Feature == RoomFeature.Vault || theme.Hell || theme.Kit == ThemeKit.Abyss) return;
            var inward = -new Vector3(dir.x, 0f, dir.y);
            var tangent = alongX ? Vector3.right : Vector3.forward;
            var center = wallCenter + inward * (WallThickness / 2f + SwingDoor.Standoff);
            SwingDoor.Build(doorParent, center, tangent, inward, DungeonLayout.CorridorWidth, DungeonLayout.CorridorHeight, SwingDoor.For(theme.Kit), soft);
        }

        private static void BuildWall(DungeonLayout.Room room, int side, MeshKit.Batcher b)
        {
            var c = room.Center;
            float h = room.Height;
            bool alongX = side == 0 || side == 2;
            float length = (alongX ? room.Size.x : room.Size.y) + WallThickness * 2f;
            var dir = DungeonLayout.Dir[side];
            float offset = (alongX ? room.Size.y : room.Size.x) / 2f + WallThickness / 2f;
            var wallCenter = c + new Vector3(dir.x, 0f, dir.y) * offset;

            Vector3 Size(float len, float height) => alongX ? new Vector3(len, height, WallThickness) : new Vector3(WallThickness, height, len);
            Vector3 Along(float t) => alongX ? new Vector3(t, 0f, 0f) : new Vector3(0f, 0f, t);

            var hole = room.HoleOn(side);
            int opened = room.Openings.FindIndex(o => o.Side == side && o.Y >= 0f);
            if (opened >= 0)
            {
                var op = room.Openings[opened];
                var gaps = new System.Collections.Generic.List<(float c, float w, float bottom, float top)> { (op.Along, DungeonLayout.CorridorWidth, op.Y, op.Y + op.Height) };
                if (room.Doors[side]) gaps.Add((0f, DungeonLayout.CorridorWidth, 0f, DungeonLayout.CorridorHeight));
                gaps.Sort((p, q) => p.c.CompareTo(q.c));
                float cursor = -length / 2f;
                foreach (var g in gaps)
                {
                    float left = g.c - g.w / 2f;
                    if (left - cursor > 0.01f) b.AddBox(wallCenter + Along((cursor + left) / 2f) + Vector3.up * h / 2f, Size(left - cursor, h), Mat.StoneWall);
                    if (g.bottom > 0.05f) b.AddBox(wallCenter + Along(g.c) + Vector3.up * g.bottom / 2f, Size(g.w, g.bottom), Mat.StoneWall);
                    if (h - g.top > 0.05f) b.AddBox(wallCenter + Along(g.c) + Vector3.up * (g.top + (h - g.top) / 2f), Size(g.w, h - g.top), Mat.StoneWall);
                    cursor = g.c + g.w / 2f;
                }
                if (length / 2f - cursor > 0.01f) b.AddBox(wallCenter + Along((cursor + length / 2f) / 2f) + Vector3.up * h / 2f, Size(length / 2f - cursor, h), Mat.StoneWall);
                if (room.Doors[side])
                {
                    DoorTrim(wallCenter, dir, alongX, b, h);
                    HangDoor(room, wallCenter, dir, alongX);
                }
            }
            else if (hole != null && room.Doors[side])
            {
                float door = DungeonLayout.CorridorWidth, hw = WallHole.Width, a = hole.Along;
                var gaps = new[] { (c: 0f, w: door, top: DungeonLayout.CorridorHeight), (c: a, w: hw, top: WallHole.Height) };
                System.Array.Sort(gaps, (p, q) => p.c.CompareTo(q.c));
                float cursor = -length / 2f;
                foreach (var g in gaps)
                {
                    float left = g.c - g.w / 2f;
                    if (left - cursor > 0.01f) b.AddBox(wallCenter + Along((cursor + left) / 2f) + Vector3.up * h / 2f, Size(left - cursor, h), Mat.StoneWall);
                    b.AddBox(wallCenter + Along(g.c) + Vector3.up * (g.top + (h - g.top) / 2f), Size(g.w, h - g.top), Mat.StoneWall);
                    cursor = g.c + g.w / 2f;
                }
                if (length / 2f - cursor > 0.01f) b.AddBox(wallCenter + Along((cursor + length / 2f) / 2f) + Vector3.up * h / 2f, Size(length / 2f - cursor, h), Mat.StoneWall);
                BuildNiche(wallCenter + Along(a), new Vector3(dir.x, 0f, dir.y), alongX, hole.Breach, b);
                DoorTrim(wallCenter, dir, alongX, b, h);
                HangDoor(room, wallCenter, dir, alongX);
            }
            else if (hole != null && !room.Doors[side])
            {
                float hw = WallHole.Width, a = hole.Along;
                float leftLen = (a - hw / 2f) + length / 2f, rightLen = length / 2f - (a + hw / 2f);
                b.AddBox(wallCenter + Along(-length / 2f + leftLen / 2f) + Vector3.up * h / 2f, Size(leftLen, h), Mat.StoneWall);
                b.AddBox(wallCenter + Along(length / 2f - rightLen / 2f) + Vector3.up * h / 2f, Size(rightLen, h), Mat.StoneWall);
                b.AddBox(wallCenter + Along(a) + Vector3.up * (WallHole.Height + (h - WallHole.Height) / 2f), Size(hw, h - WallHole.Height), Mat.StoneWall);
                BuildNiche(wallCenter + Along(a), new Vector3(dir.x, 0f, dir.y), alongX, hole.Breach, b);
            }
            else if (!room.Doors[side])
            {
                b.AddBox(wallCenter + Vector3.up * h / 2f, Size(length, h), Mat.StoneWall);
            }
            else
            {
                float door = DungeonLayout.CorridorWidth;
                float seg = (length - door) / 2f;
                b.AddBox(wallCenter + Along(-(door + seg) / 2f) + Vector3.up * h / 2f, Size(seg, h), Mat.StoneWall);
                b.AddBox(wallCenter + Along((door + seg) / 2f) + Vector3.up * h / 2f, Size(seg, h), Mat.StoneWall);
                float lintel = h - DungeonLayout.CorridorHeight;
                b.AddBox(wallCenter + Vector3.up * (DungeonLayout.CorridorHeight + lintel / 2f) + Along(0f), Size(door, lintel), Mat.StoneWall);

                DoorTrim(wallCenter, dir, alongX, b, h);
                HangDoor(room, wallCenter, dir, alongX);
            }

            var plinthIn = -new Vector3(dir.x, 0f, dir.y) * (WallThickness / 2f + 0.1f);
            if (!room.Doors[side] && hole == null)
            {
                b.AddBox(wallCenter + plinthIn + Vector3.up * 0.15f, Size(length - WallThickness * 2f, 0.3f) + (alongX ? new Vector3(0, 0, -0.6f) : new Vector3(-0.6f, 0, 0)), Mat.StoneWall);
            }
        }

        private static void BuildCellar(DungeonLayout.Room room, MeshKit.Batcher s, MeshKit.Batcher d, Transform lights)
        {
            var c = room.CellarCenter;
            float w = DungeonLayout.CellarSize, h = DungeonLayout.CellarHeight, full = w + WallThickness * 2f;
            s.AddBox(c + Vector3.down * FloorThickness / 2f, new Vector3(full, FloorThickness, full), Mat.Flagstone);
            s.AddBox(c + Vector3.up * (h + FloorThickness / 2f), new Vector3(full, FloorThickness, full), Mat.StoneWall);
            for (int k = 0; k < 4; k++)
            {
                var dir = DungeonLayout.Dir[k];
                var o = new Vector3(dir.x, 0f, dir.y);
                var size = dir.y != 0 ? new Vector3(full, h, WallThickness) : new Vector3(WallThickness, h, full);
                s.AddBox(c + o * (w / 2f + WallThickness / 2f) + Vector3.up * h / 2f, size, Mat.StoneWall);
            }
            Props.WallTorch(lights, c + new Vector3(0f, 2.2f, -w / 2f + 0.15f), Vector3.forward, false, theme.TorchColor);
            Props.WallTorch(lights, c + new Vector3(0f, 2.2f, w / 2f - 0.15f), Vector3.back, false, theme.TorchColor);
            Props.Crate(d, c + new Vector3(-w / 2f + 0.8f, 0f, w / 2f - 0.9f), 0.9f, 12f);
            Props.Crate(d, c + new Vector3(-w / 2f + 0.9f, 0f, w / 2f - 1.9f), 0.7f, -20f);
            Props.Crate(d, c + new Vector3(w / 2f - 0.8f, 0f, 0.6f), 0.8f, 33f);
            d.AddBox(c + new Vector3(w / 2f - 1.2f, 0.06f, w / 2f - 1.2f), new Vector3(1.4f, 0.12f, 0.9f), Mat.Bone, Quaternion.Euler(0f, 25f, 0f));
            DressCellar(c, w, h, d, lights);
        }

        private const float CellarPier = 0.6f, CellarPlinth = 0.3f, CellarBeam = 0.3f, CellarBeamOffset = 2.2f, CellarShelfHeight = 1.5f;

        private static void DressCellar(Vector3 c, float w, float h, MeshKit.Batcher d, Transform lights)
        {
            float edge = w / 2f;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    var corner = c + new Vector3(sx * (edge - CellarPier / 2f), 0f, sz * (edge - CellarPier / 2f));
                    d.AddBox(corner + Vector3.up * h / 2f, new Vector3(CellarPier, h, CellarPier), Mat.StoneWall);
                    d.AddBox(corner + Vector3.up * (CellarPlinth / 2f - 0.05f), new Vector3(CellarPier + 0.16f, CellarPlinth + 0.1f, CellarPier + 0.16f), Mat.Marble);
                }
            for (int k = 0; k < 4; k++)
            {
                var dir = DungeonLayout.Dir[k];
                var o = new Vector3(dir.x, 0f, dir.y);
                var size = dir.y != 0 ? new Vector3(w - CellarPier * 2f, CellarPlinth + 0.05f, 0.16f) : new Vector3(0.16f, CellarPlinth + 0.05f, w - CellarPier * 2f);
                d.AddBox(c + o * (edge - 0.08f) + Vector3.up * (CellarPlinth / 2f - 0.05f), size, Mat.Marble);
            }
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float x = sx * CellarBeamOffset;
                d.AddBox(c + new Vector3(x, h - CellarBeam / 2f, 0f), new Vector3(CellarBeam, CellarBeam, w), Mat.Wood);
                for (int sz = -1; sz <= 1; sz += 2)
                    d.AddBox(c + new Vector3(x, h - CellarBeam - 0.25f, sz * (edge - 0.2f)), new Vector3(CellarBeam * 0.8f, 0.5f, 0.4f), Mat.Wood);
            }
            Props.Barrel(d, c + new Vector3(-edge + 0.55f, 0f, -0.4f));
            Props.Barrel(d, c + new Vector3(-edge + 0.55f, 0f, 0.4f));
            Props.Barrel(d, c + new Vector3(edge - 0.55f, 0f, -0.6f));
            var shelf = c + new Vector3(-edge + 0.2f, CellarShelfHeight, -1.8f);
            d.AddBox(shelf, new Vector3(0.4f, 0.06f, 1.6f), Mat.Wood);
            for (int i = 0; i < 2; i++) d.AddBox(shelf + new Vector3(-0.05f, -0.18f, -0.6f + i * 1.2f), new Vector3(0.3f, 0.3f, 0.06f), Mat.Wood);
            for (int i = 0; i < 3; i++) d.AddBox(shelf + new Vector3(0f, 0.15f, -0.55f + i * 0.5f), new Vector3(0.2f, 0.24f + (i & 1) * 0.08f, 0.2f), Mat.Bone, Quaternion.Euler(0f, i * 31f, 0f));
            Props.Cobweb(lights, c + new Vector3(-edge + 0.05f, h - 0.1f, edge - 0.05f), Vector3.right, Vector3.back, 1.1f);
            Props.Cobweb(lights, c + new Vector3(edge - 0.05f, h - 0.1f, -edge + 0.05f), Vector3.left, Vector3.forward, 0.9f);
        }

        private static void BuildNiche(Vector3 wallMid, Vector3 outward, bool alongX, bool breach, MeshKit.Batcher b)
        {
            float w = WallHole.Width + 1.2f, depth = WallHole.NicheDepth, hh = WallHole.Height + 0.2f;
            var start = wallMid + outward * (WallThickness / 2f);
            var mid = start + outward * (depth / 2f);
            Vector3 S(float across, float height, float deep) => alongX ? new Vector3(across, height, deep) : new Vector3(deep, height, across);
            var across = alongX ? Vector3.right : Vector3.forward;

            b.AddBox(mid + Vector3.down * FloorThickness / 2f, S(w, FloorThickness, depth), breach ? Mat.Rubble : Mat.Flagstone);

            b.AddBox(wallMid + Vector3.down * FloorThickness / 2f, S(WallHole.Width + 0.4f, FloorThickness, WallThickness + 0.2f), breach ? Mat.Rubble : Mat.Flagstone);
            b.AddBox(mid + Vector3.up * (hh + 0.2f), S(w, 0.4f, depth), Mat.StoneWall);
            b.AddBox(start + outward * (depth + 0.4f) + Vector3.up * hh / 2f, S(w + 0.8f, hh + 0.4f, 0.8f), Mat.StoneWall);
            b.AddBox(mid + across * (w / 2f + 0.4f) + Vector3.up * hh / 2f, S(0.8f, hh + 0.4f, depth), Mat.StoneWall);
            b.AddBox(mid - across * (w / 2f + 0.4f) + Vector3.up * hh / 2f, S(0.8f, hh + 0.4f, depth), Mat.StoneWall);

            if (breach)
            {
                b.AddBox(mid + outward * 0.9f + across * 0.9f + Vector3.up * 0.25f, S(0.9f, 0.5f, 1.1f), Mat.Rubble, Quaternion.Euler(0f, 23f, 8f));
                b.AddBox(mid - outward * 0.2f - across * 1.1f + Vector3.up * 0.2f, S(0.7f, 0.4f, 0.8f), Mat.Rubble, Quaternion.Euler(0f, -31f, -6f));
            }
            else
            {
                b.AddBox(start + outward * (depth - 0.5f) + Vector3.up * 0.3f, S(1.6f, 0.6f, 0.6f), Mat.StoneWall);
            }
        }

        private static float WallSpacing(DungeonLayout.Room room) => room.Kind == RoomKind.Boss ? 6.5f : 7f;

        private static float WallLength(DungeonLayout.Room room, int side) => side == 0 || side == 2 ? room.Size.x : room.Size.y;

        private static System.Collections.Generic.List<float> TorchSlots(DungeonLayout.Room room, int side)
        {
            var slots = new System.Collections.Generic.List<float>();
            float len = WallLength(room, side);
            int count = Mathf.Max(1, Mathf.FloorToInt(len / WallSpacing(room)));
            var hole = room.HoleOn(side);
            for (int i = 0; i < count; i++)
            {
                float t = -len / 2f + (i + 0.5f) * len / count;
                if (room.Doors[side] && Mathf.Abs(t) < DungeonLayout.CorridorWidth) t += t >= 0f ? DungeonLayout.CorridorWidth : -DungeonLayout.CorridorWidth;
                if (hole != null && Mathf.Abs(t - hole.Along) < WallHole.Width) continue;
                if (Mathf.Abs(t) > len / 2f - 0.8f) continue;
                slots.Add(t);
            }
            return slots;
        }

        private static bool HasBays(DungeonLayout.Room room)
        {
            if (room.Height < 4.5f) return false;
            switch (room.Feature)
            {
                case RoomFeature.GreatHall: case RoomFeature.Library: case RoomFeature.Gallery: case RoomFeature.Mezzanine: case RoomFeature.Belfry:
                case RoomFeature.Chasm: case RoomFeature.Sinkhole: case RoomFeature.SunkenCourt: case RoomFeature.Cistern: case RoomFeature.Lavafield: case RoomFeature.Undercroft: case RoomFeature.Descent: case RoomFeature.Stairwell: case RoomFeature.Undervault: case RoomFeature.Ruin: case RoomFeature.Rampart: case RoomFeature.Terrace: case RoomFeature.Ziggurat:
                    return false;
                default:
                    return true;
            }
        }

        private static System.Collections.Generic.List<float> BaySlots(DungeonLayout.Room room, int side)
        {
            var slots = new System.Collections.Generic.List<float>();
            if (!HasBays(room) || room.Balconies.Contains(side)) return slots;
            float len = WallLength(room, side);
            int count = Mathf.Max(1, Mathf.FloorToInt(len / WallSpacing(room)));
            var torches = TorchSlots(room, side);
            var hole = room.HoleOn(side);
            for (int i = 1; i < count; i++)
            {
                float t = -len / 2f + i * len / count;
                if (torches.Exists(tt => Mathf.Abs(tt - t) < 1.1f)) continue;
                if (room.Doors[side] && Mathf.Abs(t) < DungeonLayout.CorridorWidth + 0.9f) continue;
                if (hole != null && Mathf.Abs(t - hole.Along) < WallHole.Width + 0.6f) continue;
                slots.Add(t);
            }
            return slots;
        }

        private static bool TorchNear(DungeonLayout.Room room, int side, float t, float pad) =>
            room.Feature != RoomFeature.Lightless && TorchSlots(room, side).Exists(tt => Mathf.Abs(tt - t) < pad);

        private static bool BayNear(DungeonLayout.Room room, int side, float t, float pad) => BaySlots(room, side).Exists(tt => Mathf.Abs(tt - t) < pad);

        private static void WallBays(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights)
        {
            bool arena = room.Kind == RoomKind.Boss;
            int hung = 0, entry = 0;
            for (int s = 0; s < 4; s++) if (room.Doors[s]) entry = s;
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side == 0 || side == 2;
                var dir = DungeonLayout.Dir[side];
                var inward = -new Vector3(dir.x, 0f, dir.y);
                float offset = (alongX ? room.Size.y : room.Size.x) / 2f;
                foreach (float t in BaySlots(room, side))
                {
                    var foot = room.Center + new Vector3(dir.x, 0f, dir.y) * offset + (alongX ? new Vector3(t, 0f, 0f) : new Vector3(0f, 0f, t)) + inward * 0.17f;
                    if (arena)
                    {
                        if (Themed && side == (entry + 2) % 4 && Mathf.Abs(t) < 5f) continue;
                        var col = hung++ % 2 == 0 ? Color.Lerp(theme.BrazierColor, new Color(0.1f, 0.08f, 0.1f), 0.55f) : new Color(0.36f, 0.05f, 0.07f);
                        Props.Banner(lights, foot - inward * 0.12f + Vector3.up * Mathf.Min(room.Height - 0.7f, 5.2f), inward, col);
                        continue;
                    }
                    if (Themed)
                    {
                        PutBay(room, foot, inward, true);
                        ThemedBay(room, b, lights, foot, inward, hung++);
                        continue;
                    }
                    PutBay(room, foot, inward, false);
                    var rot = Quaternion.LookRotation(inward);
                    b.AddBox(foot + Vector3.up * room.Height / 2f, new Vector3(0.62f, room.Height, 0.34f), Mat.StoneWall, new Color(0.74f, 0.72f, 0.7f), rot);
                    b.AddBox(foot + inward * 0.05f + Vector3.up * 0.25f, new Vector3(0.82f, 0.5f, 0.44f), Mat.StoneWall, new Color(0.74f, 0.72f, 0.7f), rot);
                    b.AddBox(foot + inward * 0.07f + Vector3.up * 0.56f, new Vector3(0.72f, 0.12f, 0.48f), Mat.StoneWall, new Color(0.74f, 0.72f, 0.7f), rot);
                    b.AddBox(foot + inward * 0.1f + Vector3.up * (room.Height - 0.45f), new Vector3(0.78f, 0.3f, 0.54f), Mat.StoneWall, new Color(0.74f, 0.72f, 0.7f), rot);
                }
            }
        }

        private static void PlaceWallTorches(DungeonLayout.Room room, Transform lights)
        {
            int shadowBudget = room.Kind == RoomKind.Boss ? 0 : 2;
            float y = Mathf.Min(2.6f, room.Height - 1f);
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side == 0 || side == 2;
                var dir = DungeonLayout.Dir[side];
                var outward = -new Vector3(dir.x, 0f, dir.y);
                float offset = (alongX ? room.Size.y : room.Size.x) / 2f;
                float ty = room.Balconies.Contains(side) ? DungeonLayout.BalconyHeight + 1.7f : y;
                foreach (float t in TorchSlots(room, side))
                {
                    var p = room.Center + new Vector3(dir.x, 0f, dir.y) * offset + (alongX ? new Vector3(t, ty, 0f) : new Vector3(0f, ty, t));
                    Props.WallTorch(lights, p, outward, shadowBudget-- > 0, theme.TorchColor);
                }
            }
        }

        private static void FloorStains(DungeonLayout.Room room, Transform parent, System.Random rng)
        {
            if (room.Feature != RoomFeature.None || parent == null) return;
            string[] kinds = { "Fx_dirt_01", "Fx_dirt_02", "Fx_dirt_03", "Fx_scorch_02" };
            int n = 3 + rng.Next(4);
            for (int i = 0; i < n; i++)
            {
                var p = room.Center + new Vector3((float)(rng.NextDouble() * 2 - 1) * (room.Size.x / 2f - 1.5f), 0.022f + i * 0.002f, (float)(rng.NextDouble() * 2 - 1) * (room.Size.y / 2f - 1.5f));
                float size = 1.4f + (float)rng.NextDouble() * 2.2f;
                bool blood = rng.NextDouble() < 0.2;
                var go = new GameObject("FloorStain");
                go.transform.SetParent(parent, false);
                go.transform.position = p;
                go.transform.rotation = Quaternion.Euler(90f, (float)rng.NextDouble() * 360f, 0f);
                go.transform.localScale = Vector3.one * size;
                go.AddComponent<MeshFilter>().sharedMesh = StainQuad;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = ArtLibrary.Get(kinds[rng.Next(kinds.Length)]);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                ArtLibrary.Tint(r, blood ? new Color(0.22f, 0.03f, 0.02f, 0.38f) : new Color(0.05f, 0.04f, 0.03f, 0.42f));
            }
        }

        private static Mesh stainQuad;
        private static Mesh StainQuad
        {
            get
            {
                if (stainQuad != null) return stainQuad;
                stainQuad = new Mesh { name = "StainQuad" };
                stainQuad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
                stainQuad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
                stainQuad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                stainQuad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
                stainQuad.RecalculateNormals();
                stainQuad.RecalculateBounds();
                return stainQuad;
            }
        }

        private const float ClutterFoot = 0.5f, RibFoot = 0.6f, BoulderFoot = 1f;
        private const float PillarFoot = 0.8f, BonePileHalf = 0.75f, BrazierHalf = 0.55f, RubbleHalf = 1.15f, BarrelHalf = 0.44f, CrateSlack = 1.37f, CornerHalf = 1.25f;

        private static void BuildHeap(MeshKit.Batcher b, Vector3 p, float sx, float sz, int kind, System.Random rng)
        {
            switch (kind)
            {
                case 0:
                    Crate(b, p, BigCrate, rng.Next(-CrateYaw, CrateYaw));
                    Crate(b, SideCrateAt(p, sx), SideCrate, rng.Next(-CrateYaw, CrateYaw));
                    if (CrateHalf(TopCrate, true) * CrateTurn <= CrateHalf(BigCrate, false)) Crate(b, p + Vector3.up * BigCrate, TopCrate, rng.Next(-CrateYaw, CrateYaw));
                    break;
                case 1:
                    float step = BarrelStep();
                    Barrel(b, p);
                    Barrel(b, p + new Vector3(-sx * step, 0f, 0f));
                    Barrel(b, p + new Vector3(0f, 0f, -sz * step));
                    break;
                case 2:
                    Props.Rubble(b, p, rng);
                    break;
                default:
                    Props.BonePile(b, p, rng);
                    break;
            }
        }

        private const float BigCrate = 1.1f, SideCrate = 0.9f, TopCrate = 0.7f, CrateGap = 0.12f, CrateTurn = 1.15f;
        private const int CrateYaw = 8;
        private static readonly string[] CrateModels = { "wooden_crate_01", "wooden_crate_02" };
        private const string BarrelModel = "wine_barrel_01";
        private const float TallestBarrel = 1.07f, StavedBarrelWidth = 0.84f;

        private static float CrateHalf(float size, bool widest)
        {
            float half = widest ? 0f : float.MaxValue;
            foreach (var slug in CrateModels)
            {
                if (!ModelKit.Size(slug, size, out var dims)) return size / 2f;
                half = widest ? Mathf.Max(half, Mathf.Max(dims.x, dims.z) / 2f) : Mathf.Min(half, Mathf.Min(dims.x, dims.z) / 2f);
            }
            return half;
        }

        private static void Crate(MeshKit.Batcher b, Vector3 floor, float size, float yaw)
        {
            Props.Crate(b, floor, size, yaw);
            if (Recording) RecordBuilt("Crate", floor, yaw, mb => Props.Crate(mb, floor, size, 0f));
        }

        private static void Barrel(MeshKit.Batcher b, Vector3 floor)
        {
            Props.Barrel(b, floor);
            if (Recording) RecordBuilt("Barrel", floor, 0f, mb => Props.Barrel(mb, floor));
        }

        private static float BarrelStep()
        {
            var size = ModelKit.Footprint(BarrelModel, TallestBarrel);
            return (size.x > 0f ? Mathf.Max(size.x, size.y) : StavedBarrelWidth) + CrateGap;
        }

        private static Vector3 SideCrateAt(Vector3 p, float sx) =>
            p + new Vector3(-sx * ((CrateHalf(BigCrate, true) + CrateHalf(SideCrate, true)) * CrateTurn + CrateGap), 0f, 0.2f);

        private static Props.Footprint[] CornerHeap(Vector3 p, float sx, float sz, int kind) => kind switch
        {
            0 => new[] { Square(p, CrateHalf(BigCrate, true) * CrateTurn, BigCrate + TopCrate, "Crates"), Square(SideCrateAt(p, sx), CrateHalf(SideCrate, true) * CrateTurn, SideCrate, "Crates") },
            1 => new[] { Square(p, BarrelStep() / 2f, TallestBarrel, "Barrels"), Square(p + new Vector3(-sx * BarrelStep(), 0f, 0f), BarrelStep() / 2f, TallestBarrel, "Barrels"), Square(p + new Vector3(0f, 0f, -sz * BarrelStep()), BarrelStep() / 2f, TallestBarrel, "Barrels") },
            2 => new[] { Square(p, RubbleHalf, 0.5f, "Rubble") },
            _ => new[] { Square(p, BonePileHalf, 0.25f, "BonePile") },
        };

        private static void DressRoom(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng, bool pillars = true)
        {
            var c = room.Center;
            float hx = room.Size.x / 2f, hz = room.Size.y / 2f;
            FloorStains(room, lights, rng);

            var centre = Centrepieces.Of(room);

            if (pillars && room.Size.x >= 16f && room.Size.y >= 16f)
            {
                float px = hx * 0.5f, pz = hz * 0.5f;
                foreach (var (sx, sz) in new[] { (1f, 1f), (-1f, 1f), (1f, -1f), (-1f, -1f) })
                {
                    var at = c + new Vector3(sx * px, 0f, sz * pz);
                    Occupancy.Put(Square(at, PillarFoot, PillarHeight(room, at), "Pillar"));
                    Props.Pillar(b, at, PillarHeight(room, at));
                }
            }

            for (int corner = 0; corner < 4; corner++)
            {
                if (rng.NextDouble() < 0.35) continue;
                float sx = (corner & 1) == 0 ? -1f : 1f, sz = (corner & 2) == 0 ? -1f : 1f;
                var p = c + new Vector3(sx * (hx - 1.3f), 0f, sz * (hz - 1.3f));

                int kind = rng.Next(8);

                bool byHole = false;
                foreach (var hole in room.Holes)
                    if (Vector3.Distance(room.HoleFace(hole), p) < WallHole.Width / 2f + 2.6f) byHole = true;
                if (byHole) continue;
                if (kind >= 4 && CornerFurniture(b, c, hx, hz, sx, sz, p, kind, rng)) continue;
                if (kind >= 4) kind -= 4;
                if (Occupancy.Take(PieceRule, CornerHeap(p, sx, sz, kind))) BuildHeap(b, p, sx, sz, kind, rng);
                else if (Recording) HauntHeap(p, sx, sz, kind);
            }

            bool pile = rng.NextDouble() < 0.5;
            var pileAt = c + new Vector3((float)rng.NextDouble() * 4f - 2f, 0f, (float)rng.NextDouble() * 4f - 2f);
            if (pile && centre == Centrepieces.Kind.None && Occupancy.Take(Square(pileAt, BonePileHalf, 0.25f, "BonePile"), PieceRule)) Props.BonePile(b, pileAt, rng);
            GothicDressing(room, b, lights, rng);
            if (room.Kind == RoomKind.Combat && room.Feature != RoomFeature.Lightless && rng.NextDouble() < 0.4 && centre == Centrepieces.Kind.None
                && Occupancy.Take(Square(c, BrazierHalf, 1.4f, "Brazier"), PieceRule)) Props.Brazier(lights, c, theme.BrazierColor, true);
        }

        private static void BuildChasmFloor(DungeonLayout.Room room, MeshKit.Batcher b, MeshKit.Batcher dressing, Transform lights)
        {
            var c = room.Center;
            var pit = room.Pit;
            float fullW = room.Size.x + WallThickness * 2f, fullD = room.Size.y + WallThickness * 2f;
            float minX = c.x - fullW / 2f, maxX = c.x + fullW / 2f, minZ = c.z - fullD / 2f, maxZ = c.z + fullD / 2f;
            float y = -FloorThickness / 2f;

            void Slab(float x0, float x1, float z0, float z1)
            {
                if (x1 - x0 < 0.05f || z1 - z0 < 0.05f) return;
                b.AddBox(new Vector3((x0 + x1) / 2f, y, (z0 + z1) / 2f), new Vector3(x1 - x0, FloorThickness, z1 - z0), Mat.Flagstone);
            }

            Slab(minX, maxX, minZ, pit.yMin);
            Slab(minX, maxX, pit.yMax, maxZ);
            Slab(minX, pit.xMin, pit.yMin, pit.yMax);
            Slab(pit.xMax, maxX, pit.yMin, pit.yMax);

            const float bridge = 2.2f;
            Slab(pit.xMin, pit.xMax, c.z - bridge / 2f, c.z + bridge / 2f);
            Slab(c.x - bridge / 2f, c.x + bridge / 2f, pit.yMin, pit.yMax);
            foreach (float s in new[] { -1f, 1f })
            {
                dressing.AddBox(new Vector3(c.x - pit.width / 4f - bridge / 4f, 0.25f, c.z + s * (bridge / 2f + 0.1f)), new Vector3(pit.width / 2f - bridge / 2f, 0.5f, 0.2f), Mat.StoneWall);
                dressing.AddBox(new Vector3(c.x + pit.width / 4f + bridge / 4f, 0.25f, c.z + s * (bridge / 2f + 0.1f)), new Vector3(pit.width / 2f - bridge / 2f, 0.5f, 0.2f), Mat.StoneWall);
                dressing.AddBox(new Vector3(c.x + s * (bridge / 2f + 0.1f), 0.25f, c.z - pit.height / 4f - bridge / 4f), new Vector3(0.2f, 0.5f, pit.height / 2f - bridge / 2f), Mat.StoneWall);
                dressing.AddBox(new Vector3(c.x + s * (bridge / 2f + 0.1f), 0.25f, c.z + pit.height / 4f + bridge / 4f), new Vector3(0.2f, 0.5f, pit.height / 2f - bridge / 2f), Mat.StoneWall);
            }

            const float depth = DungeonLayout.PitDepth;
            PitStairs(room, b, dressing, lights);
            b.AddBox(new Vector3(pit.center.x, -depth / 2f, pit.yMin - 0.3f), new Vector3(pit.width, depth, 0.6f), Mat.Rubble);
            b.AddBox(new Vector3(pit.center.x, -depth / 2f, pit.yMax + 0.3f), new Vector3(pit.width, depth, 0.6f), Mat.Rubble);
            b.AddBox(new Vector3(pit.xMin - 0.3f, -depth / 2f, pit.center.y), new Vector3(0.6f, depth, pit.height), Mat.Rubble);
            b.AddBox(new Vector3(pit.xMax + 0.3f, -depth / 2f, pit.center.y), new Vector3(0.6f, depth, pit.height), Mat.Rubble);
            b.AddBox(new Vector3(pit.center.x, -depth - 0.2f, pit.center.y), new Vector3(pit.width, 0.4f, pit.height), Mat.Rubble);

            void Kerb(Vector3 from, Vector3 to)
            {
                var mid = (from + to) / 2f;
                var size = new Vector3(Mathf.Abs(to.x - from.x) + 0.35f, 0.14f, Mathf.Abs(to.z - from.z) + 0.35f);
                if (size.x < 0.6f && size.z < 0.6f) return;
                dressing.AddBox(mid + Vector3.up * 0.07f, size, Mat.StoneWall);
            }
            float gap = bridge / 2f + 0.3f;
            foreach (float z in new[] { pit.yMin, pit.yMax })
            {
                Kerb(new Vector3(pit.xMin, 0f, z), new Vector3(c.x - gap, 0f, z));
                Kerb(new Vector3(c.x + gap, 0f, z), new Vector3(pit.xMax, 0f, z));
            }
            foreach (float x in new[] { pit.xMin, pit.xMax })
            {
                Kerb(new Vector3(x, 0f, pit.yMin), new Vector3(x, 0f, c.z - gap));
                Kerb(new Vector3(x, 0f, c.z + gap), new Vector3(x, 0f, pit.yMax));
            }

            var rng = new System.Random(room.Id * 7919 + 17);
            for (int i = 0; i < 18; i++)
            {
                float ex = Mathf.Lerp(pit.xMin + 0.6f, pit.xMax - 0.6f, (float)rng.NextDouble());
                float ez = Mathf.Lerp(pit.yMin + 0.6f, pit.yMax - 0.6f, (float)rng.NextDouble());
                float len = 0.6f + (float)rng.NextDouble() * 1.8f;
                bool alongX = rng.Next(2) == 0;
                dressing.AddBox(new Vector3(ex, -depth + 0.02f, ez), alongX ? new Vector3(len, 0.06f, 0.18f) : new Vector3(0.18f, 0.06f, len), Mat.Flame);
            }

            foreach (var (height, range, intensity) in new[] { (-depth + 1.5f, 14f, 5f), (-depth * 0.45f, 9f, 1.4f) })
            {
                var glow = new GameObject("AbyssGlow").AddComponent<Light>();
                glow.transform.SetParent(lights, false);
                glow.transform.position = new Vector3(pit.center.x, height, pit.center.y);
                glow.type = LightType.Point;
                glow.color = new Color(0.95f, 0.3f, 0.1f);
                glow.range = range;
                glow.intensity = intensity;
            }
        }

        private static void GothicDressing(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            var c = room.Center;
            float hx = room.Size.x / 2f, hz = room.Size.y / 2f;

            for (int side = 0; side < 4; side++)
            {
                if (room.Doors[side] || room.HoleOn(side) != null || room.Size.x < 12f || rng.NextDouble() < 0.5) continue;
                var d = DungeonLayout.Dir[side];
                var wall = c + new Vector3(d.x, 0f, d.y) * ((side == 0 || side == 2 ? hz : hx) - 0.9f);
                var along = side == 0 || side == 2 ? Vector3.right : Vector3.forward;
                var face = Quaternion.LookRotation(-new Vector3(d.x, 0f, d.y));
                var stand = wall - new Vector3(d.x, 0f, d.y) * 0.3f;
                var gargoyle = Measure(MeasureKey(Measured.Prop, 0, 0, 0f), (mb, _) => Props.Gargoyle(mb, Vector3.zero, Quaternion.identity));
                var candelabra = Measure(MeasureKey(Measured.Prop, 1, 0, 0f), (mb, mh) => Props.Candelabra(mh, mb, Vector3.zero, theme.TorchColor));
                if (!Occupancy.Take(PieceRule, Piece(wall + along * 2.2f, face, gargoyle, "Gargoyle"), Piece(wall - along * 2.2f, face, gargoyle, "Gargoyle"), Piece(stand, face, candelabra, "Candelabra"))) continue;
                Props.Gargoyle(b, wall + along * 2.2f, face);
                Props.Gargoyle(b, wall - along * 2.2f, face);
                Props.Candelabra(lights, b, stand, theme.TorchColor);
                break;
            }

            if (room.Height >= 5f && room.Size.x >= 10f && room.Size.y >= 10f && room.Feature != RoomFeature.Chasm && room.Feature != RoomFeature.Lightless)
            {
                float yTop = room.Height - 0.2f;
                foreach (float s in new[] { -1f, 1f })
                {
                    var dir = new Vector3(hx, 0f, s * hz);
                    float len = dir.magnitude * 2f - 0.6f;
                    b.AddBox(c + Vector3.up * yTop, new Vector3(0.32f, 0.36f, len), Mat.StoneWall, Quaternion.LookRotation(dir.normalized));
                }
                b.AddBox(c + Vector3.up * (yTop - 0.22f), new Vector3(0.7f, 0.3f, 0.7f), Mat.StoneWall, Quaternion.Euler(0f, 45f, 0f));
                b.AddBox(c + Vector3.up * (yTop - 0.4f), new Vector3(0.38f, 0.2f, 0.38f), Mat.Gold, theme.TorchColor * 0.5f + new Color(0.35f, 0.3f, 0.2f), Quaternion.Euler(0f, 45f, 0f));
                bool longX = room.Size.x >= room.Size.y;
                float run = longX ? hx : hz;
                for (float t = -run + 4f; t <= run - 4f; t += 4f)
                {
                    if (Mathf.Abs(t) < 1.5f) continue;
                    var at = c + (longX ? new Vector3(t, yTop, 0f) : new Vector3(0f, yTop, t));
                    b.AddBox(at, longX ? new Vector3(0.26f, 0.3f, room.Size.y - 0.2f) : new Vector3(room.Size.x - 0.2f, 0.3f, 0.26f), Mat.StoneWall);
                }
            }

            for (int corner = 0; corner < 4; corner++)
            {
                if (rng.NextDouble() < 0.4) continue;
                float sx = (corner & 1) == 0 ? -1f : 1f, sz = (corner & 2) == 0 ? -1f : 1f;
                var p = c + new Vector3(sx * (hx - 0.05f), room.Height - 0.1f, sz * (hz - 0.05f));
                Props.Cobweb(lights, p, new Vector3(-sx, 0f, 0f), new Vector3(0f, 0f, -sz), 1.4f + (float)rng.NextDouble());
            }
        }

        private static void DressGreatHall(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights)
        {
            var c = room.Center;

            int seed = room.DecorSeed;
            for (int side = 1; side < 4; side += 2)
            {
                var d = DungeonLayout.Dir[side];
                for (float z = -room.Size.y / 2f + 8f; z < room.Size.y / 2f - 6f; z += 6f)
                {
                    if (room.Doors[side] && Mathf.Abs(z) < DungeonLayout.CorridorWidth + 2f) continue;
                    if (room.HoleOn(side) != null && Mathf.Abs(z - room.HoleOn(side).Along) < 3f) continue;
                    var face = c + new Vector3(d.x * (room.Size.x / 2f), 0f, z);
                    Props.StainedGlass(lights, b, face, -new Vector3(d.x, 0f, 0f), room.Height * 0.55f, seed++);
                }
            }
            Props.Candelabra(lights, b, c + new Vector3(-2.5f, 0f, 0f), theme.TorchColor);
            Props.Candelabra(lights, b, c + new Vector3(2.5f, 0f, 0f), theme.TorchColor);
            for (int i = 0; i < 4; i++)
            {
                float z = -room.Size.y / 2f + room.Size.y * (i + 0.5f) / 4f;
                foreach (float sx in new[] { -1f, 1f })
                {
                    var at = c + new Vector3(sx * room.Size.x * 0.28f, 0f, z);
                    Props.Pillar(b, at, PillarHeight(room, at));
                }
            }
            for (int i = 0; i < 2; i++)
            {
                var at = c + new Vector3(0f, room.Height - 2.2f, (i == 0 ? -1f : 1f) * room.Size.y * 0.22f);
                Props.Chandelier(lights, b, at, room.Height - at.y, theme.TorchColor);
            }
            var bannerColor = theme.BrazierColor * 0.6f;
            for (int side = 1; side < 4; side += 2)
            {
                var d = DungeonLayout.Dir[side];
                for (float z = -room.Size.y / 2f + 5f; z < room.Size.y / 2f - 4f; z += 6f)
                {
                    if (room.Doors[side] && Mathf.Abs(z) < DungeonLayout.CorridorWidth + 1f) continue;
                    var p = c + new Vector3(d.x * (room.Size.x / 2f - 0.15f), room.Height - 3.2f, z);
                    Props.Banner(lights, p, -new Vector3(d.x, 0f, 0f), bannerColor);
                }
            }
        }

        private static void DressCrypt(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            var c = room.Center;
            Occupancy.Put(new Props.Footprint { At = c, Half = new Vector2(1.2f + PiecePad, 0.6f + PiecePad), Height = 0.9f, What = "CryptAltar" });
            b.AddBox(c + Vector3.up * 0.45f, new Vector3(2.4f, 0.9f, 1.2f), Mat.StoneWall);
            for (int i = 0; i < 6; i++)
            {
                var p = c + new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * (room.Size.x - 6f);
                if (Occupancy.Take(Square(p, BonePileHalf, 0.25f, "BonePile"), PieceRule)) Props.BonePile(b, p, rng);
            }
            Props.Candles(lights, c + Vector3.up * 0.9f, new Color(0.9f, 0.75f, 0.5f));
            Props.Candles(lights, c + new Vector3(-room.Size.x * 0.3f, 0f, room.Size.y * 0.3f), new Color(0.9f, 0.75f, 0.5f));
            Props.Candles(lights, c + new Vector3(room.Size.x * 0.3f, 0f, -room.Size.y * 0.3f), new Color(0.9f, 0.75f, 0.5f));
        }

        private static void DressVault(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            var c = room.Center;
            for (int i = 0; i < 7; i++)
            {
                var p = c + new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * (room.Size.x - 4f);
                float s = 0.5f + (float)rng.NextDouble() * 0.6f;
                b.Add(MeshKit.Lathe("goldHeap", new[] { new Vector2(0f, 0f), new Vector2(0.6f, 0f), new Vector2(0.3f, 0.3f), new Vector2(0f, 0.38f) }, 9),
                    Mat.Gold, Matrix4x4.TRS(p, Quaternion.Euler(0f, rng.Next(360), 0f), Vector3.one * s));
            }
            var glow = new GameObject("GoldGlow").AddComponent<Light>();
            glow.transform.SetParent(lights, false);
            glow.transform.position = c + Vector3.up * 2.5f;
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.8f, 0.4f);
            glow.range = 10f;
            glow.intensity = 3f;
        }

        private static void DressStartRoom(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights)
        {
            Props.Brazier(lights, room.Center + new Vector3(0f, 0f, 0f), new Color(1f, 0.6f, 0.3f), true);
            var crate = room.Center + new Vector3(-4.5f, 0f, -4.5f);
            var barrel = room.Center + new Vector3(4.5f, 0f, -4.5f);
            if (Occupancy.Take(Square(crate, 0.5f * CrateSlack, 1f, "Crate"), PieceRule)) Props.Crate(b, crate, 1f, 10f);
            if (Occupancy.Take(Square(barrel, BarrelHalf, 1.1f, "Barrel"), PieceRule)) Props.Barrel(b, barrel);

            var c = room.Center;
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90f + 20f) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var roll = MeshKit.Part(lights, "Bedroll" + i, MeshKit.Box(new Vector3(0.8f, 0.12f, 1.9f)), Mat.Cloth, c + dir * 4f + Vector3.up * 0.06f,
                    Quaternion.LookRotation(dir).eulerAngles);
                ArtLibrary.Tint(roll.GetComponent<Renderer>(), i % 2 == 0 ? new Color(0.4f, 0.12f, 0.1f) : new Color(0.25f, 0.3f, 0.22f));
                b.Add(MeshKit.Cylinder(0.14f, 0.14f, 0.8f, 8), Mat.Cloth, Matrix4x4.TRS(c + dir * 4.85f + Vector3.up * 0.14f, Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 90f, 90f) * Quaternion.Euler(0f, 0f, 0f), Vector3.one));
                b.AddBox(c + dir * 3.1f + Quaternion.Euler(0f, 90f, 0f) * dir * 0.9f + Vector3.up * 0.25f, new Vector3(0.45f, 0.5f, 0.3f), Mat.Leather, Quaternion.LookRotation(dir));
            }

            float hx = room.Size.x / 2f, hz = room.Size.y / 2f;
            Props.Crate(b, c + new Vector3(hx - 1.4f, 0f, hz - 1.4f), 1.1f, 15f);
            Props.Crate(b, c + new Vector3(hx - 2.6f, 0f, hz - 1.3f), 0.9f, -10f);
            Props.Crate(b, c + new Vector3(hx - 1.5f, 1.1f, hz - 1.4f), 0.7f, 40f);
            Props.Barrel(b, c + new Vector3(-hx + 1.3f, 0f, hz - 1.3f));
            Props.Barrel(b, c + new Vector3(-hx + 2.2f, 0f, hz - 1.4f));

            for (int side = 0; side < 4; side++)
            {
                if (room.Doors[side]) continue;
                var d = DungeonLayout.Dir[side];
                var outward = new Vector3(d.x, 0f, d.y);
                var at = c + outward * ((side == 0 || side == 2 ? hz : hx) - 1.2f);
                b.AddBox(at + Vector3.up * 0.15f, new Vector3(1.6f, 0.3f, 1.6f), Mat.StoneWall);
                b.Add(MeshKit.Lathe("waystone", new[] { new Vector2(0.45f, 0f), new Vector2(0.4f, 1.6f), new Vector2(0.28f, 2.4f), new Vector2(0f, 2.7f) }, 6),
                    Mat.StoneWall, Matrix4x4.TRS(at + Vector3.up * 0.3f, Quaternion.LookRotation(-outward), new Vector3(1f, 1f, 0.55f)));
                var rune = MeshKit.Part(lights, "WaystoneRune", MeshKit.Box(new Vector3(0.12f, 0.7f, 0.04f)), Mat.Glow, at - outward * 0.25f + Vector3.up * 1.5f, Quaternion.LookRotation(-outward).eulerAngles);
                ArtLibrary.SetGlow(rune.GetComponent<Renderer>(), new Color(0.5f, 0.8f, 1f) * 1.5f);
                var bar = MeshKit.Part(lights, "WaystoneRuneBar", MeshKit.Box(new Vector3(0.4f, 0.1f, 0.04f)), Mat.Glow, at - outward * 0.25f + Vector3.up * 1.65f, Quaternion.LookRotation(-outward).eulerAngles);
                ArtLibrary.SetGlow(bar.GetComponent<Renderer>(), new Color(0.5f, 0.8f, 1f) * 1.5f);
                var l = new GameObject("WaystoneLight").AddComponent<Light>();
                l.transform.SetParent(lights, false);
                l.transform.position = at - outward * 1f + Vector3.up * 1.6f;
                l.type = LightType.Point;
                l.color = new Color(0.5f, 0.75f, 1f);
                l.range = 5f;
                l.intensity = 1.5f;
                l.shadows = LightShadows.None;
                Props.Banner(lights, at + outward * 1.05f + Vector3.up * 3f + Quaternion.Euler(0f, 90f, 0f) * outward * 1.6f, -outward, theme.BrazierColor * 0.6f);
                Props.Banner(lights, at + outward * 1.05f + Vector3.up * 3f - Quaternion.Euler(0f, 90f, 0f) * outward * 1.6f, -outward, theme.BrazierColor * 0.6f);
                break;
            }
        }

        public static Pose ThronePose(DungeonLayout.Room room)
        {
            int entry = 0;
            for (int s = 0; s < 4; s++) if (room.Doors[s]) entry = s;
            var back = -new Vector3(DungeonLayout.Dir[entry].x, 0f, DungeonLayout.Dir[entry].y);
            var at = room.Center + back * (room.Size.y / 2f - 2.5f);
            at.y = room.RaisedAt(at);
            return new Pose(at, Quaternion.LookRotation(-back));
        }

        private static void DressBossRoom(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights)
        {
            var c = room.Center;
            var rng = new System.Random(room.DecorSeed);
            switch (room.Arena)
            {
                case BossArena.Colonnade:

                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4f + Mathf.PI / 8f;
                        var at = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 9.5f;
                        Props.Pillar(b, at, PillarHeight(room, at));
                    }
                    break;
                case BossArena.Dais:

                    foreach (var (rr, top) in room.Raised)
                        foreach (var (sx, sz) in new[] { (1f, 1f), (-1f, 1f), (1f, -1f), (-1f, -1f) })
                        {
                            var at = new Vector3(rr.center.x + sx * (rr.width / 2f - 0.6f), top, rr.center.y + sz * (rr.height / 2f - 0.6f));
                            Props.Pillar(b, at, PillarHeight(room, at) - top);
                        }
                    break;
                case BossArena.Ruins:

                    for (int i = 0; i < 7; i++)
                    {
                        float a = (i * 51f + 20f) * Mathf.Deg2Rad;
                        float r = 6.5f + (float)rng.NextDouble() * 5f;
                        var p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                        float h = 1.4f + (float)rng.NextDouble() * 3.5f;
                        Props.Pillar(b, p, h);
                        b.AddBox(p + new Vector3(1.2f, 0.35f, 0.4f), new Vector3(1.6f, 0.7f, 1.1f), Mat.StoneWall, Quaternion.Euler(0f, (float)rng.NextDouble() * 90f, 12f));
                    }
                    break;
            }

            var throne = ThronePose(room);
            var back = throne.rotation * Vector3.back;
            Props.Throne(b, throne.position, throne.rotation);

            if (Themed) ThemedArena(room, b, lights, back, rng);
            var cold = theme.Kit switch
            {
                ThemeKit.Hell => Hellfire,
                ThemeKit.Drowned => new Color(0.3f, 0.85f, 0.75f),
                ThemeKit.Ossuary => CorpseLight,
                ThemeKit.Cathedral => new Color(1f, 0.38f, 0.22f),
                ThemeKit.Abyss => new Color(0.62f, 0.38f, 1f),
                _ => new Color(0.35f, 0.65f, 1f),
            };
            Props.Brazier(lights, c + new Vector3(5f, 0f, 5f), cold, true);
            Props.Brazier(lights, c + new Vector3(-5f, 0f, 5f), cold, true);
            Props.Brazier(lights, c + new Vector3(5f, 0f, -5f), cold, false);
            Props.Brazier(lights, c + new Vector3(-5f, 0f, -5f), cold, false);
        }

        private static void BuildCorridor(DungeonLayout.Room a, DungeonLayout.Room bRoom, int dir, MeshKit.Batcher b, MeshKit.Batcher dressing, Transform lights)
        {
            var d = DungeonLayout.Dir[dir];
            var axis = new Vector3(d.x, 0f, d.y);
            bool alongX = d.x != 0;

            float aEdge = (alongX ? a.Size.x : a.Size.y) / 2f + WallThickness;
            float bEdge = (alongX ? bRoom.Size.x : bRoom.Size.y) / 2f + WallThickness;
            var start = a.Center + axis * aEdge;
            var end = bRoom.Center - axis * bEdge;
            float length = Vector3.Distance(start, end);
            var mid = (start + end) / 2f;

            float w = DungeonLayout.CorridorWidth, h = DungeonLayout.CorridorHeight;
            var side = new Vector3(-axis.z, 0f, axis.x);

            Vector3 Size(float along, float height, float across) => alongX ? new Vector3(along, height, across) : new Vector3(across, height, along);

            b.AddBox(mid + Vector3.down * FloorThickness / 2f, Size(length, FloorThickness, w + WallThickness * 2f), Mat.Flagstone);
            b.AddBox(mid + Vector3.up * (h + FloorThickness / 2f), Size(length, FloorThickness, w + WallThickness * 2f), Mat.StoneWall);
            b.AddBox(mid + side * (w / 2f + WallThickness / 2f) + Vector3.up * h / 2f, Size(length, h, WallThickness), Mat.StoneWall);
            b.AddBox(mid - side * (w / 2f + WallThickness / 2f) + Vector3.up * h / 2f, Size(length, h, WallThickness), Mat.StoneWall);
            CorridorWalls(mid, axis, side, length, w, dressing);

            var crng = new System.Random(a.Id * 7919 + bRoom.Id * 104729 + 11);
            int sets = Mathf.Max(1, Mathf.FloorToInt(length / 3.5f));
            for (int i = 0; i < sets; i++)
            {
                var p = start + axis * ((i + 0.5f) * length / sets);
                if (!Occupancy.Free(p, RibFoot, Occupancy.Rule.Hubs)) continue;
                if (Themed)
                {
                    ThemedCorridorRibs(p, axis, side, w, h, dressing, lights, crng);
                    continue;
                }
                dressing.AddBox(p + side * (w / 2f - 0.15f) + Vector3.up * h / 2f, new Vector3(0.28f, h, 0.28f), Mat.Wood);
                dressing.AddBox(p - side * (w / 2f - 0.15f) + Vector3.up * h / 2f, new Vector3(0.28f, h, 0.28f), Mat.Wood);
                dressing.AddBox(p + Vector3.up * (h - 0.18f), Size(0.3f, 0.36f, w), Mat.Wood);
            }

            for (float t = 2f; t < length - 2f; t += 2.5f + (float)crng.NextDouble() * 3f)
            {
                float s = crng.Next(2) == 0 ? 1f : -1f;
                var foot = start + axis * t + side * s * (w / 2f - 0.45f);
                if (!Occupancy.Free(foot, ClutterFoot, Occupancy.Rule.Hubs)) continue;
                Occupancy.Add(foot, ClutterFoot, Occupancy.Hold.Prop);
                if (Themed)
                {
                    ThemedCorridorClutter(foot, axis, side, s, h, dressing, lights, crng);
                    continue;
                }
                switch (crng.Next(6))
                {
                    case 0: Props.BonePile(dressing, foot, crng); break;
                    case 1: Props.Rubble(dressing, foot, crng); break;
                    case 2:

                        float len = 0.8f + (float)crng.NextDouble() * 1.4f;
                        dressing.AddBox(start + axis * t + side * s * 0.6f + Vector3.up * (h - 0.4f - len / 2f), new Vector3(0.04f, len, 0.04f), Mat.Steel,
                            Quaternion.Euler((float)crng.NextDouble() * 8f - 4f, 0f, (float)crng.NextDouble() * 8f - 4f));
                        break;
                    case 3:
                        Props.Cobweb(lights, start + axis * t + side * s * (w / 2f - 0.05f) + Vector3.up * (h - 0.1f), -side * s, axis, 0.9f + (float)crng.NextDouble() * 0.6f);
                        break;
                    case 4:
                        if (theme.WaterDepth <= 0f)
                        {
                            var puddle = MeshKit.Part(lights, "Puddle", MeshKit.Cylinder(0.6f + (float)crng.NextDouble() * 0.5f, 0.6f, 0.01f, 10), Mat.Water,
                                start + axis * t + side * s * 0.4f + Vector3.up * 0.005f, Vector3.zero, new Vector3(1f, 1f, 0.6f + (float)crng.NextDouble() * 0.5f));
                            ArtLibrary.Tint(puddle.GetComponent<Renderer>(), new Color(0.06f, 0.07f, 0.08f, 0.8f));
                            puddle.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        }
                        break;
                    case 5:

                        var by = start + axis * t + side * s * (w / 2f - 0.4f);
                        if (crng.Next(2) == 0) dressing.AddModel("wine_barrel_01", 0.8f, by, crng.Next(360));
                        else dressing.AddModel("wooden_bucket_01", 0.42f, by, crng.Next(360));
                        break;
                }
            }

            int torches = Mathf.Max(1, Mathf.FloorToInt(length / 9f));
            for (int i = 0; i < torches; i++)
            {
                float s = (i % 2 == 0) ? 1f : -1f;
                var p = start + axis * ((i + 0.5f) * length / torches + 1.7f) + side * s * (w / 2f) + Vector3.up * 2.3f;
                Props.WallTorch(lights, p, -side * s, false, theme.TorchColor);
            }
        }
    }
}
