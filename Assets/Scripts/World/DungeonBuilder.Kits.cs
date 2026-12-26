using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        private static readonly Color SeaDark = new Color(0.5f, 0.6f, 0.55f), Algae = new Color(0.13f, 0.3f, 0.12f), Coral = new Color(0.85f, 0.42f, 0.36f), CoralPale = new Color(0.9f, 0.72f, 0.55f),
            Ash = new Color(0.09f, 0.085f, 0.08f), Rust = new Color(0.42f, 0.2f, 0.1f), Sand = new Color(0.62f, 0.55f, 0.4f);

        private static readonly MeshKit.Batcher soft = new MeshKit.Batcher();

        private static bool DrownedTheme => theme.Kit == ThemeKit.Drowned;

        private static bool Themed => theme.Kit != ThemeKit.Brick;

        public static float WallInset => theme.Kit switch
        {
            ThemeKit.Ossuary => CharnelDepth,
            ThemeKit.Throne => DadoDepth,
            ThemeKit.Cathedral => PlinthDepth,
            _ => 0f,
        };

        private static readonly System.Collections.Generic.List<Vector3> shaftHoles = new System.Collections.Generic.List<Vector3>();

        private static string KitMaterial(string mat)
        {
            bool wall = mat == Mat.StoneWall;
            if (!wall && mat != Mat.Flagstone) return mat;
            switch (theme.Kit)
            {
                case ThemeKit.Hell: return wall ? Mat.Basalt : Mat.Obsidian;
                case ThemeKit.Drowned: return wall ? Mat.SeaStone : Mat.Tidefloor;
                case ThemeKit.Ossuary: return wall ? Mat.Tufa : Mat.Earthen;
                case ThemeKit.Throne: return wall ? Mat.Royal : Mat.Court;
                case ThemeKit.Cathedral: return wall ? Mat.Ashlar : Mat.Tomb;
                case ThemeKit.Abyss: return wall ? Mat.Voidstone : Mat.Rift;
                default: return mat;
            }
        }

        private static Color KitTint(string mat)
        {
            if (mat != Mat.StoneWall && mat != Mat.Flagstone) return Color.white;
            switch (theme.Kit)
            {
                case ThemeKit.Brick: return mat == Mat.StoneWall ? theme.StoneTint : theme.FloorTint;
                case ThemeKit.Hell: case ThemeKit.Drowned: return Color.white;
                default: return new Color(theme.Shade, theme.Shade, theme.Shade, 1f);
            }
        }

        private static int SideFacing(Vector3 outward)
        {
            for (int s = 0; s < 4; s++)
                if (outward.x * DungeonLayout.Dir[s].x + outward.z * DungeonLayout.Dir[s].y > 0.7f) return s;
            return 0;
        }

        private static System.Collections.Generic.List<(float a, float b)> WallRuns(DungeonLayout.Room room, int side, float yLow, float yHigh, float margin = 0f, float doorTop = DungeonLayout.CorridorHeight)
        {
            bool alongX = side == 0 || side == 2;
            float len = alongX ? room.Size.x : room.Size.y;
            float door = DungeonLayout.CorridorWidth / 2f + margin;
            var gaps = new System.Collections.Generic.List<(float a, float b)>();
            if (room == hallNave && alongX == DungeonLayout.HallRunsX(room) && yLow < DungeonLayout.AisleHeight) return gaps;
            if (room.Stonework.Count > 0) MasonryGaps(room, side, yLow, yHigh, margin, gaps);
            if (room.Doors[side] && yLow < doorTop) gaps.Add((-door, door));
            var hole = room.HoleOn(side);
            if (hole != null && yLow < WallHole.Height) gaps.Add((hole.Along - WallHole.Width / 2f - margin, hole.Along + WallHole.Width / 2f + margin));
            foreach (var op in room.Openings)
                if (op.Side == side && yLow < op.Y + op.Height && yHigh > op.Y) gaps.Add((op.Along - door, op.Along + door));
            gaps.Sort((p, q) => p.a.CompareTo(q.a));
            var runs = new System.Collections.Generic.List<(float a, float b)>();
            float cursor = -len / 2f;
            foreach (var g in gaps)
            {
                if (g.a > cursor) runs.Add((cursor, g.a));
                cursor = Mathf.Max(cursor, g.b);
            }
            if (cursor < len / 2f) runs.Add((cursor, len / 2f));
            return runs;
        }

        private static void MasonryGaps(DungeonLayout.Room room, int side, float yLow, float yHigh, float margin, System.Collections.Generic.List<(float a, float b)> gaps)
        {
            const float touch = 0.2f;
            WallFrame(room, side, out var face, out var tangent, out var outward);
            float reach = Vector3.Dot(face, outward) - touch;
            foreach (var m in room.Stonework)
            {
                if (m.Low >= yHigh || m.High <= yLow) continue;
                var rot = Quaternion.Euler(0f, m.Yaw, 0f);
                Vector3 x = rot * Vector3.right * m.Half.x, z = rot * Vector3.forward * m.Half.y;
                if (Vector3.Dot(m.At, outward) + Mathf.Abs(Vector3.Dot(x, outward)) + Mathf.Abs(Vector3.Dot(z, outward)) < reach) continue;
                float at = Vector3.Dot(m.At - face, tangent), half = Mathf.Abs(Vector3.Dot(x, tangent)) + Mathf.Abs(Vector3.Dot(z, tangent)) + margin;
                gaps.Add((at - half, at + half));
            }
        }

        // Rooms too low for a kit's ceiling: their own masonry carries the vault.
        private static bool LowVaulted(DungeonLayout.Room room) => room.Feature == RoomFeature.Crypt || room.Feature == RoomFeature.Lightless || room.Feature == RoomFeature.Armoury || room.Feature == RoomFeature.Cistern || room.Feature == RoomFeature.Treasury;

        private static bool WallFree(DungeonLayout.Room room, int side, float along, float margin, float yLow, float yHigh)
        {
            foreach (var (a, b) in WallRuns(room, side, yLow, yHigh, margin))
                if (along >= a && along <= b) return true;
            return false;
        }

        private static bool NearShaft(Vector3 p, float pad)
        {
            foreach (var s in shaftHoles)
                if (new Vector2(p.x - s.x, p.z - s.z).magnitude < s.y + pad) return true;
            return false;
        }

        private static bool NearLift(DungeonLayout.Room room, Vector3 p, float pad) =>
            room == liftRoom && new Vector2(p.x - liftHole.x, p.z - liftHole.z).magnitude < LiftHoleHalf + pad;

        private static void SegmentArch(MeshKit.Batcher b, Vector3 mid, Vector3 axis, float across, float spring, float rise, float width, float depth, string mat, int segs = 9)
        {
            float half = across / 2f;
            float radius = (half * half + rise * rise) / (2f * rise);
            float a0 = Mathf.Asin(Mathf.Clamp(half / radius, -1f, 1f));
            var centre = mid + Vector3.up * (spring + rise - radius);
            Vector3 P(int i)
            {
                float a = Mathf.Lerp(-a0, a0, i / (float)segs);
                return centre + axis * (Mathf.Sin(a) * radius) + Vector3.up * (Mathf.Cos(a) * radius);
            }
            for (int i = 0; i < segs; i++)
            {
                var p0 = P(i);
                var p1 = P(i + 1);
                var m = (p0 + p1) / 2f;
                b.AddBox(m + (m - centre).normalized * (depth / 2f), new Vector3(width, depth, (p1 - p0).magnitude + 0.05f), mat, Quaternion.LookRotation(p1 - p0, (m - centre).normalized));
            }
        }

        private static float PointedRise(float u, float rho = 1.6f) =>
            Mathf.Sqrt(Mathf.Max(0f, rho * rho - Sq(Mathf.Clamp01(u) - 1f + rho))) / Mathf.Sqrt(2f * rho - 1f);

        private static float Sq(float x) => x * x;

        private static void PointedArch(MeshKit.Batcher b, Vector3 mid, Vector3 axis, float across, float spring, float rise, float width, float depth, string mat, int segs = 6)
        {
            float half = across / 2f;
            Vector3 P(float x) => mid + axis * x + Vector3.up * (spring + rise * PointedRise(Mathf.Abs(x) / half));
            foreach (float s in new[] { -1f, 1f })
            {
                for (int i = 0; i < segs; i++)
                {
                    float t0 = 1f - Mathf.Sin(i / (float)segs * Mathf.PI / 2f), t1 = 1f - Mathf.Sin((i + 1) / (float)segs * Mathf.PI / 2f);
                    var p0 = P(s * half * t0);
                    var p1 = P(s * half * t1);
                    var dir = p1 - p0;
                    var outward = Vector3.Cross(Vector3.Cross(axis, Vector3.up), dir).normalized;
                    if (Vector3.Dot(outward, axis * s + Vector3.up) < 0f) outward = -outward;
                    b.AddBox((p0 + p1) / 2f + outward * (depth / 2f), new Vector3(width, depth, dir.magnitude + 0.05f), mat, Quaternion.LookRotation(dir, outward));
                }
            }
        }

        private static void KitWalls(DungeonLayout.Room room, MeshKit.Batcher b)
        {
            switch (theme.Kit)
            {
                case ThemeKit.Drowned: TideLine(room, b); break;
                case ThemeKit.Ossuary: CharnelBand(room, b); break;
                case ThemeKit.Throne: RoyalDado(room, b); break;
                case ThemeKit.Cathedral: PlinthCourse(room, b); break;
                case ThemeKit.Abyss: AbyssSkirt(room); break;
            }
        }

        private static void Ceiling(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            switch (theme.Kit)
            {
                case ThemeKit.Ossuary: OssuaryCeiling(room, b, lights, rng); return;
                case ThemeKit.Throne: ThroneCeiling(room, lights, rng); return;
                case ThemeKit.Cathedral: CathedralCeiling(room, b, rng); return;
                case ThemeKit.Abyss: AbyssCeiling(room, lights, rng); return;
            }
            var c = room.Center;
            float w = room.Size.x, d = room.Size.y, h = room.Height;
            bool alongX = w < d;
            float span = alongX ? d : w, across = alongX ? w : d;
            float step = theme.Hell ? 4.6f : DrownedTheme ? 4.2f : 4f;
            bool nave = room == hallNave;
            float walls = nave ? DungeonLayout.AisleHeight : 0f;
            var ribs = nave ? HallPiers(span / 2f) : new System.Collections.Generic.List<float>();
            if (!nave) for (float t = 3f - span / 2f; t < span / 2f - 1f; t += step) ribs.Add(t);
            foreach (float t in ribs)
            {
                var pos = c + Vector3.up * (h - 0.3f) + (alongX ? new Vector3(0f, 0f, t) : new Vector3(t, 0f, 0f));
                if (room == liftRoom && Mathf.Abs(alongX ? pos.z - liftHole.z : pos.x - liftHole.x) < LiftHoleHalf + 0.4f) continue;
                var axis = alongX ? Vector3.right : Vector3.forward;
                if (DrownedTheme && !(WallFree(room, SideFacing(axis), t, 0.5f, walls, h) && WallFree(room, SideFacing(-axis), t, 0.5f, walls, h))) continue;
                if (theme.Hell) RockRib(soft, pos + Vector3.up * 0.05f, axis, across, rng);
                else if (DrownedTheme) VaultRib(b, lights, new Vector3(pos.x, c.y, pos.z), axis, across, h, walls, rng);
                else b.AddBox(pos, alongX ? new Vector3(w, 0.5f, 0.4f) : new Vector3(0.4f, 0.5f, d), Mat.Wood);
            }
            if (theme.Hell) Stalactites(room, soft, lights, rng);
        }

        private static void RockRib(MeshKit.Batcher b, Vector3 centre, Vector3 axis, float across, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            int pieces = Mathf.Max(3, Mathf.RoundToInt(across / 1.6f));
            float piece = across / pieces;
            for (int i = 0; i < pieces; i++)
            {
                float t = -across / 2f + (i + 0.5f) * piece;
                float sag = (1f - Mathf.Abs(t) / (across / 2f)) * 0.35f;
                var size = new Vector3(piece * 1.15f, 0.55f + R() * 0.45f + sag, 0.7f + R() * 0.4f);
                b.AddBox(centre + axis * t + Vector3.down * (size.y / 2f - 0.15f), new Vector3(size.z, size.y, size.x), Mat.Basalt, Quaternion.LookRotation(axis) * Quaternion.Euler((R() - 0.5f) * 10f, (R() - 0.5f) * 8f, (R() - 0.5f) * 14f));
                if (R() < 0.45f)
                {
                    float len = 0.5f + R() * 1.1f;
                    b.Add(MeshKit.Cylinder(0.03f, 0.18f + R() * 0.12f, len, 6), Mat.Basalt, Matrix4x4.TRS(centre + axis * (t + (R() - 0.5f) * piece * 0.6f) + Vector3.down * (size.y - 0.1f + len), Quaternion.Euler(0f, R() * 60f, 0f), Vector3.one));
                }
            }
        }

        private static void Stalactites(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            int count = Mathf.RoundToInt(room.Size.x * room.Size.y / 40f);
            for (int i = 0; i < count; i++)
            {
                var at = room.Center + new Vector3((R() - 0.5f) * room.Size.x * 0.9f, 0f, (R() - 0.5f) * room.Size.y * 0.9f);
                if (room == liftRoom && Vector3.Distance(new Vector3(at.x, 0f, at.z), new Vector3(liftHole.x, 0f, liftHole.z)) < LiftHoleHalf + 1f) continue;
                float len = 0.6f + R() * Mathf.Min(2.4f, room.Height * 0.3f);
                float r = 0.16f + R() * 0.3f;
                b.Add(MeshKit.Cylinder(0.02f, r, len, 6), Mat.Basalt, Matrix4x4.TRS(at + Vector3.up * (room.Height - len + 0.05f), Quaternion.Euler((R() - 0.5f) * 8f, R() * 60f, (R() - 0.5f) * 8f), Vector3.one));
                if (R() < 0.4f) b.Add(MeshKit.Cylinder(0.01f, r * 0.55f, len * 0.6f, 6), Mat.Basalt, Matrix4x4.TRS(at + new Vector3(r, 0f, r * 0.5f) + Vector3.up * (room.Height - len * 0.6f + 0.05f), Quaternion.Euler(0f, R() * 60f, 0f), Vector3.one));
            }
            var root = new GameObject("CeilingFissures").transform;
            root.SetParent(lights, false);
            for (int i = 0; i < 2 + rng.Next(2); i++)
            {
                var p = room.Center + new Vector3((R() - 0.5f) * room.Size.x * 0.7f, room.Height - 0.012f, (R() - 0.5f) * room.Size.y * 0.7f);
                float heading = R() * 360f;
                for (int s = 0; s < 5; s++)
                {
                    heading += (R() - 0.5f) * 70f;
                    float len = 0.6f + R() * 0.9f;
                    var dir = Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
                    var seg = MeshKit.Part(root, "Fissure", MeshKit.Box(new Vector3(0.06f, 0.01f, len)), Mat.Glow, p + dir * len / 2f, new Vector3(0f, heading, 0f));
                    ArtLibrary.Tint(seg.GetComponent<Renderer>(), LavaBody);
                    ArtLibrary.SetGlow(seg.GetComponent<Renderer>(), LavaHeat * 1.4f);
                    seg.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    p += dir * len;
                }
            }
            MeshKit.MergeParts(root);
        }

        private static void VaultRib(MeshKit.Batcher b, Transform lights, Vector3 floor, Vector3 axis, float across, float h, float footing, System.Random rng)
        {
            float half = across / 2f;
            float rise = Mathf.Min(half * 0.55f, h * 0.35f);
            float spring = h - rise - 0.15f;
            const int segs = 8;
            var normal = Vector3.Cross(axis, Vector3.up);
            Vector3 Point(int i)
            {
                float a = Mathf.PI * i / segs;
                return floor + axis * (-Mathf.Cos(a) * (half - 0.05f)) + Vector3.up * (spring + Mathf.Sin(a) * rise);
            }
            for (int i = 0; i < segs; i++)
            {
                var p0 = Point(i);
                var p1 = Point(i + 1);
                var mid = (p0 + p1) / 2f;
                var dir = p1 - p0;
                soft.AddBox(mid, new Vector3(0.5f, 0.42f, dir.magnitude + 0.08f), Mat.StoneWall, Quaternion.LookRotation(dir, normal));
            }
            foreach (float s in new[] { -1f, 1f })
            {
                var foot = floor + axis * s * (half - 0.25f);
                b.AddBox(foot + Vector3.up * (footing + spring) / 2f, new Vector3(0.5f, spring - footing, 0.5f), Mat.StoneWall);
                b.AddBox(foot + Vector3.up * (spring - 0.15f), new Vector3(0.66f, 0.3f, 0.66f), Mat.StoneWall);
                b.AddBox(foot + Vector3.up * (footing + theme.WaterDepth + 0.25f), new Vector3(0.6f, 0.5f, 0.6f), Mat.StoneWall, SeaDark * 0.7f);
            }
            if (rng.NextDouble() < 0.6) Seaweed(lights, Point(segs / 2) + Vector3.down * 0.2f, rng);
        }

        private static void ThemedBay(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, Vector3 foot, Vector3 inward, int index)
        {
            var rng = new System.Random(room.DecorSeed * 31 + index * 7 + 3);
            switch (theme.Kit)
            {
                case ThemeKit.Ossuary: OssuaryBay(room, b, lights, foot, inward, index, rng); return;
                case ThemeKit.Throne: ThroneBay(room, b, lights, foot, inward, index, rng); return;
                case ThemeKit.Cathedral: CathedralBay(room, b, foot, inward, index, rng); return;
                case ThemeKit.Abyss: AbyssBay(room, b, foot, inward, index, rng); return;
            }
            if (theme.Hell)
            {
                if (index % 3 == 1) LavaSeep(room, b, lights, foot, inward, rng);
                else BasaltCluster(room, b, foot, inward, rng);
            }
            else if (index % 2 == 0) SeaAlcove(room, b, lights, foot, inward, rng, true);
            else SeaAlcove(room, b, lights, foot, inward, rng, false);
        }

        private static void BasaltCluster(DungeonLayout.Room room, MeshKit.Batcher b, Vector3 foot, Vector3 inward, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var tangent = Vector3.Cross(Vector3.up, inward);
            int n = 3 + rng.Next(3);
            for (int i = 0; i < n; i++)
            {
                float r = 0.24f + R() * 0.16f;
                float hgt = i == 0 ? room.Height : Mathf.Lerp(1.2f, room.Height * 0.85f, R());
                var at = foot + tangent * ((i - (n - 1) / 2f) * 0.42f + (R() - 0.5f) * 0.12f) + inward * (0.12f + R() * 0.3f);
                b.Add(MeshKit.Cylinder(r, r * 0.97f, hgt, 6), Mat.Basalt, Matrix4x4.TRS(at, Quaternion.Euler(0f, R() * 60f, 0f), Vector3.one));
                if (hgt < room.Height - 0.3f) b.Add(MeshKit.Cylinder(r * 0.97f, r * 0.6f, 0.12f, 6), Mat.Basalt, Matrix4x4.TRS(at + Vector3.up * hgt, Quaternion.Euler(0f, R() * 60f, 0f), Vector3.one));
            }
        }

        private static void LavaSeep(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, Vector3 foot, Vector3 inward, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var tangent = Vector3.Cross(Vector3.up, inward);
            var root = new GameObject("LavaSeep").transform;
            root.SetParent(lights, false);
            float top = Mathf.Min(room.Height - 0.4f, 4.2f);
            var p = foot + inward * 0.02f + Vector3.up * top;
            while (p.y > 0.2f)
            {
                float len = 0.4f + R() * 0.5f;
                var next = p + Vector3.down * len + tangent * ((R() - 0.5f) * 0.35f);
                var dir = next - p;
                var seg = MeshKit.Part(root, "Seep", MeshKit.Box(new Vector3(0.1f + R() * 0.06f, dir.magnitude + 0.04f, 0.04f)), Mat.Glow, (p + next) / 2f, Quaternion.LookRotation(inward, dir.normalized).eulerAngles);
                ArtLibrary.Tint(seg.GetComponent<Renderer>(), LavaBody);
                ArtLibrary.SetGlow(seg.GetComponent<Renderer>(), LavaHeat * 1.6f);
                p = next;
            }
            var pool = MeshKit.Part(root, "SeepPool", MeshKit.Cylinder(0.75f, 0.7f, 0.03f, 12), Mat.Glow, new Vector3(foot.x, 0.01f, foot.z) + inward * 0.55f, Vector3.zero, new Vector3(1f, 1f, 0.6f));
            pool.transform.rotation = Quaternion.LookRotation(inward);
            ArtLibrary.Tint(pool.GetComponent<Renderer>(), LavaBody);
            ArtLibrary.SetGlow(pool.GetComponent<Renderer>(), LavaHeat * 1.8f);
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            MeshKit.MergeParts(root);
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI;
                var rim = foot + inward * (0.55f + Mathf.Sin(a) * 0.55f) + tangent * Mathf.Cos(a) * 0.85f;
                b.AddBox(rim + Vector3.up * 0.08f, new Vector3(0.32f, 0.18f + R() * 0.1f, 0.26f), Mat.Basalt, Quaternion.Euler(R() * 10f, R() * 90f, R() * 10f));
            }
            var glow = new GameObject("SeepLight").AddComponent<Light>();
            glow.transform.SetParent(lights, false);
            glow.transform.position = foot + inward * 0.8f + Vector3.up * 0.6f;
            glow.type = LightType.Point;
            glow.color = Hellfire;
            glow.range = 4.5f;
            glow.intensity = 1.3f;
            glow.shadows = LightShadows.None;
        }

        private static void SeaAlcove(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, Vector3 foot, Vector3 inward, System.Random rng, bool coral)
        {
            float R() => (float)rng.NextDouble();
            var tangent = Vector3.Cross(Vector3.up, inward);
            float hw = 0.75f, top = Mathf.Min(room.Height - 0.8f, 3.4f);
            float spring = top - hw;
            var face = foot + inward * 0.12f;
            var rot = Quaternion.LookRotation(inward);
            foreach (float s in new[] { -1f, 1f })
                b.AddBox(face + tangent * s * (hw + 0.14f) + Vector3.up * spring / 2f, new Vector3(0.28f, spring, 0.3f), Mat.StoneWall, rot);
            const int segs = 6;
            for (int i = 0; i < segs; i++)
            {
                float a0 = Mathf.PI * i / segs, a1 = Mathf.PI * (i + 1) / segs;
                var p0 = face + tangent * Mathf.Cos(a0) * (hw + 0.14f) + Vector3.up * (spring + Mathf.Sin(a0) * (hw + 0.14f));
                var p1 = face + tangent * Mathf.Cos(a1) * (hw + 0.14f) + Vector3.up * (spring + Mathf.Sin(a1) * (hw + 0.14f));
                b.AddBox((p0 + p1) / 2f, new Vector3(0.3f, 0.28f, (p1 - p0).magnitude + 0.06f), Mat.StoneWall, Quaternion.LookRotation(p1 - p0, inward));
            }
            b.AddBox(foot + inward * 0.03f + Vector3.up * top / 2f, new Vector3(hw * 2f, top, 0.03f), Mat.Dark, rot);
            b.AddBox(face + Vector3.up * 0.35f, new Vector3(hw * 2f + 0.5f, 0.7f, 0.5f), Mat.StoneWall, rot);
            if (coral)
            {
                for (int i = 0; i < 5 + rng.Next(4); i++)
                {
                    var at = face + inward * (0.1f + R() * 0.2f) + tangent * ((R() - 0.5f) * hw * 1.6f) + Vector3.up * 0.7f;
                    float len = 0.25f + R() * 0.55f;
                    soft.Add(MeshKit.Cylinder(0.06f + R() * 0.05f, 0.015f, len, 5), Mat.Bone + "#" + ColorUtility.ToHtmlStringRGB(R() < 0.5f ? Coral : CoralPale),
                        Matrix4x4.TRS(at, Quaternion.Euler((R() - 0.5f) * 50f, R() * 360f, (R() - 0.5f) * 50f), Vector3.one));
                }
                for (int i = 0; i < 3; i++)
                    soft.Add(MeshKit.Ball(0.1f + R() * 0.08f, 6, 4), Mat.Bone + "#" + ColorUtility.ToHtmlStringRGB(CoralPale), Matrix4x4.TRS(face + tangent * ((R() - 0.5f) * hw) + Vector3.up * 0.75f + inward * 0.15f, Quaternion.identity, new Vector3(1f, 0.7f, 1f)));
            }
            else
            {
                var urnAt = face + inward * 0.12f + Vector3.up * 0.7f;
                b.Add(MeshKit.Cylinder(0.22f, 0.3f, 0.5f, 10), Mat.Marble + "#" + ColorUtility.ToHtmlStringRGB(new Color(0.55f, 0.62f, 0.58f)), Matrix4x4.TRS(urnAt, Quaternion.identity, Vector3.one));
                b.Add(MeshKit.Cylinder(0.3f, 0.14f, 0.4f, 10), Mat.Marble + "#" + ColorUtility.ToHtmlStringRGB(new Color(0.55f, 0.62f, 0.58f)), Matrix4x4.TRS(urnAt + Vector3.up * 0.5f, Quaternion.identity, Vector3.one));
                b.Add(MeshKit.Ball(0.17f, 8, 6), Mat.Marble + "#" + ColorUtility.ToHtmlStringRGB(new Color(0.5f, 0.58f, 0.55f)), Matrix4x4.TRS(urnAt + Vector3.up * 1.05f, Quaternion.identity, Vector3.one));
                Seaweed(lights, face + Vector3.up * (top - 0.1f) + inward * 0.1f, rng);
            }
        }

        private static void TideLine(DungeonLayout.Room room, MeshKit.Batcher b)
        {
            float band = theme.WaterDepth + 0.9f;
            for (int side = 0; side < 4; side++)
            {
                if (room.Balconies.Contains(side)) continue;
                bool alongX = side == 0 || side == 2;
                float len = alongX ? room.Size.x : room.Size.y;
                var dir = DungeonLayout.Dir[side];
                var outward = new Vector3(dir.x, 0f, dir.y);
                float off = (alongX ? room.Size.y : room.Size.x) / 2f - 0.02f;
                var tangent = alongX ? Vector3.right : Vector3.forward;
                var gaps = new System.Collections.Generic.List<(float a, float b)>();
                if (room.Doors[side]) gaps.Add((-DungeonLayout.CorridorWidth / 2f, DungeonLayout.CorridorWidth / 2f));
                var hole = room.HoleOn(side);
                if (hole != null) gaps.Add((hole.Along - WallHole.Width / 2f, hole.Along + WallHole.Width / 2f));
                foreach (var op in room.Openings) if (op.Side == side) gaps.Add((op.Along - DungeonLayout.CorridorWidth / 2f, op.Along + DungeonLayout.CorridorWidth / 2f));
                gaps.Sort((p, q) => p.a.CompareTo(q.a));
                float cursor = -len / 2f;
                foreach (var g in gaps)
                {
                    TideRun(b, room.Center + outward * off, tangent, alongX, cursor, g.a, band);
                    cursor = Mathf.Max(cursor, g.b);
                }
                TideRun(b, room.Center + outward * off, tangent, alongX, cursor, len / 2f, band);
            }
        }

        private static void TideRun(MeshKit.Batcher b, Vector3 wall, Vector3 tangent, bool alongX, float from, float to, float band)
        {
            float len = to - from;
            if (len < 0.2f) return;
            var mid = wall + tangent * ((from + to) / 2f);
            Vector3 S(float l, float h, float t) => alongX ? new Vector3(l, h, t) : new Vector3(t, h, l);
            b.AddBox(mid + Vector3.up * band / 2f, S(len, band, 0.04f), Mat.StoneWall, SeaDark * 0.55f);
            b.AddBox(mid + Vector3.up * (band + 0.04f), S(len, 0.08f, 0.06f), Mat.Cloth, Algae);
            b.AddBox(mid + Vector3.up * (band + 0.6f), S(len, 0.03f, 0.03f), Mat.StoneWall, SeaDark * 0.8f);
        }

        private static void ThemedDoorTrim(Vector3 wallCenter, Vector2 dir, bool alongX, MeshKit.Batcher b, float roomHeight)
        {
            float door = DungeonLayout.CorridorWidth, ch = DungeonLayout.CorridorHeight;
            var normal = new Vector3(dir.x, 0f, dir.y);
            var inward = -normal * (WallThickness / 2f + 0.2f);
            var tangent = alongX ? Vector3.right : Vector3.forward;
            var face = Quaternion.LookRotation(-normal);
            var rng = new System.Random(Mathf.RoundToInt(wallCenter.x * 13f + wallCenter.z * 7f));
            float R() => (float)rng.NextDouble();
            var front = wallCenter - normal * (WallThickness / 2f);
            switch (theme.Kit)
            {
                case ThemeKit.Ossuary: OssuaryDoor(front, normal, tangent, roomHeight, b, rng); return;
                case ThemeKit.Throne: ThroneDoor(front, normal, tangent, roomHeight, b, rng); return;
                case ThemeKit.Cathedral: CathedralDoor(front, normal, tangent, roomHeight, b); return;
                case ThemeKit.Abyss: AbyssDoor(front, normal, tangent, roomHeight, b, rng); return;
            }
            if (theme.Hell)
            {
                foreach (float s in new[] { -1f, 1f })
                {
                    var jamb = wallCenter + inward + tangent * s * (door / 2f + 0.35f);
                    b.AddBox(jamb + Vector3.up * (ch + 0.4f) / 2f, new Vector3(0.75f, ch + 0.4f, 0.55f), Mat.Basalt, face * Quaternion.Euler(0f, 0f, s * 2f));
                    for (int k = 0; k < 3; k++)
                        b.Add(MeshKit.Cylinder(0.08f, 0.005f, 0.55f + R() * 0.3f, 5), Mat.Steel + "#" + ColorUtility.ToHtmlStringRGB(new Color(0.25f, 0.2f, 0.2f)),
                            Matrix4x4.TRS(jamb + Vector3.up * (1.2f + k * 1.1f) - normal * 0.3f, Quaternion.LookRotation(Vector3.up, -normal) * Quaternion.Euler(-90f + s * 25f, 0f, 0f), Vector3.one));
                    var horn = wallCenter + inward * 1.1f + tangent * s * 0.55f + Vector3.up * (ch + 0.75f);
                    b.Add(MeshKit.Cylinder(0.16f, 0.02f, 1.1f, 6), Mat.Bone, Matrix4x4.TRS(horn, Quaternion.LookRotation(-normal) * Quaternion.Euler(-60f, 0f, -s * 55f), Vector3.one));
                }
                b.AddBox(wallCenter + inward + Vector3.up * (ch + 0.45f), new Vector3(door + 1.9f, 0.9f, 0.6f), Mat.Basalt, face * Quaternion.Euler(0f, 0f, (R() - 0.5f) * 3f));
                var skull = wallCenter + inward * 1.35f + Vector3.up * (ch + 0.55f);
                b.Add(MeshKit.Ball(0.3f, 8, 6), Mat.Bone, Matrix4x4.TRS(skull, Quaternion.identity, new Vector3(1f, 0.9f, 0.95f)));
                b.AddBox(skull + Vector3.down * 0.2f - normal * 0.08f, new Vector3(0.36f, 0.18f, 0.3f), Mat.Bone, face);
                foreach (float s in new[] { -1f, 1f }) b.AddBox(skull - normal * 0.25f + tangent * s * 0.11f + Vector3.up * 0.02f, new Vector3(0.1f, 0.1f, 0.05f), Mat.Dark, face);
                return;
            }
            const int segs = 9;
            float radius = door / 2f + 0.3f, springY = ch + 0.55f - radius;
            foreach (float s in new[] { -1f, 1f })
            {
                var jamb = wallCenter + inward + tangent * s * (door / 2f + 0.3f);
                b.AddBox(jamb + Vector3.up * springY / 2f, new Vector3(0.6f, springY, 0.5f), Mat.StoneWall, face);
                b.AddBox(jamb + Vector3.up * (springY + 0.1f), new Vector3(0.76f, 0.24f, 0.62f), Mat.StoneWall, face);
                b.AddBox(jamb - tangent * s * 0.33f - normal * 0.05f + Vector3.up * springY / 2f, new Vector3(0.08f, springY, 0.18f), Mat.Steel, Rust, face);
            }
            for (int i = 0; i < segs; i++)
            {
                float a0 = Mathf.PI * i / segs, a1 = Mathf.PI * (i + 1) / segs;
                var p0 = wallCenter + inward + tangent * Mathf.Cos(a0) * radius + Vector3.up * (springY + Mathf.Sin(a0) * radius);
                var p1 = wallCenter + inward + tangent * Mathf.Cos(a1) * radius + Vector3.up * (springY + Mathf.Sin(a1) * radius);
                b.AddBox((p0 + p1) / 2f, new Vector3(0.5f, 0.5f, (p1 - p0).magnitude + 0.08f), Mat.StoneWall, Quaternion.LookRotation(p1 - p0, -normal));
            }
            b.AddBox(wallCenter + inward * 1.1f + Vector3.up * (springY + radius + 0.05f), new Vector3(0.42f, 0.6f, 0.3f), Mat.StoneWall, SeaDark, face);
            b.AddBox(wallCenter + inward * 1.25f + Vector3.up * (ch + 0.02f), new Vector3(door + 0.2f, 0.14f, 0.1f), Mat.Steel, Rust, face);
            var tooth = MeshKit.Cylinder(0.006f, 0.034f, 0.22f, 6);
            string rust = Mat.Steel + "#" + ColorUtility.ToHtmlStringRGB(Rust);
            for (int k = 0; k < 6; k++)
                b.Add(tooth, rust, Matrix4x4.TRS(wallCenter + inward * 1.25f + tangent * ((k + 0.5f) / 6f - 0.5f) * door + Vector3.up * (ch - 0.25f), face, Vector3.one));
        }

        private static void ThemedCorridorRibs(Vector3 p, Vector3 axis, Vector3 side, float w, float h, MeshKit.Batcher dressing, Transform lights, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            switch (theme.Kit)
            {
                case ThemeKit.Ossuary: OssuaryRib(p, axis, side, w, h, dressing, rng); return;
                case ThemeKit.Throne: ThroneRib(p, axis, side, w, h, dressing, rng); return;
                case ThemeKit.Cathedral: CathedralRib(p, side, w, h, dressing, rng); return;
                case ThemeKit.Abyss: AbyssRib(p, axis, side, w, h, dressing, rng); return;
            }
            if (theme.Hell)
            {
                foreach (float s in new[] { -1f, 1f })
                {
                    var foot = p + side * s * (w / 2f - 0.2f);
                    dressing.AddBox(foot + Vector3.up * h * 0.45f, new Vector3(0.5f, h * 0.9f, 0.45f), Mat.Basalt, Quaternion.LookRotation(axis) * Quaternion.Euler(0f, 0f, s * (6f + R() * 6f)));
                }
                RockRib(soft, p + Vector3.up * (h - 0.25f), side, w, rng);
                return;
            }
            float half = w / 2f - 0.1f, rise = 0.9f, spring = h - rise - 0.05f;
            foreach (float s in new[] { -1f, 1f }) dressing.AddBox(p + side * s * half + Vector3.up * spring / 2f, new Vector3(0.36f, spring, 0.36f), Mat.StoneWall);
            const int segs = 6;
            for (int i = 0; i < segs; i++)
            {
                float a0 = Mathf.PI * i / segs, a1 = Mathf.PI * (i + 1) / segs;
                var p0 = p - side * Mathf.Cos(a0) * half + Vector3.up * (spring + Mathf.Sin(a0) * rise);
                var p1 = p - side * Mathf.Cos(a1) * half + Vector3.up * (spring + Mathf.Sin(a1) * rise);
                soft.AddBox((p0 + p1) / 2f, new Vector3(0.36f, 0.34f, (p1 - p0).magnitude + 0.06f), Mat.StoneWall, Quaternion.LookRotation(p1 - p0, axis));
            }
            if (R() < 0.5f) Seaweed(lights, p + Vector3.up * (h - 0.1f), rng);
        }

        private static void ThemedCorridorClutter(Vector3 foot, Vector3 axis, Vector3 side, float s, float h, MeshKit.Batcher dressing, Transform lights, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            switch (theme.Kit)
            {
                case ThemeKit.Ossuary: OssuaryClutter(foot, axis, side, s, h, dressing, lights, rng); return;
                case ThemeKit.Throne: ThroneClutter(foot, axis, side, s, h, dressing, lights, rng); return;
                case ThemeKit.Cathedral: CathedralClutter(foot, axis, side, s, h, dressing, lights, rng); return;
                case ThemeKit.Abyss: AbyssClutter(foot, axis, side, s, dressing, rng); return;
            }
            if (theme.Hell)
            {
                switch (rng.Next(4))
                {
                    case 0: Props.BonePile(dressing, foot, rng); break;
                    case 1: HangChain(dressing, foot - side * s * 0.4f + Vector3.up * h, 1.2f + R() * 1.6f, rng); break;
                    case 2:
                        soft.Add(MeshKit.Cylinder(0.7f + R() * 0.4f, 0.4f, 0.12f, 9), Mat.Rubble + "#" + ColorUtility.ToHtmlStringRGB(Ash), Matrix4x4.TRS(foot, Quaternion.Euler(0f, R() * 60f, 0f), new Vector3(1f, 1f, 0.7f)));
                        break;
                    default: FloorCrack(lights, foot - side * s * 0.4f, R() * 360f, rng); break;
                }
                return;
            }
            switch (rng.Next(4))
            {
                case 0:
                    for (int i = 0; i < 4; i++)
                        soft.Add(MeshKit.Ball(0.35f + R() * 0.35f, 7, 4), Mat.Rubble + "#" + ColorUtility.ToHtmlStringRGB(Sand), Matrix4x4.TRS(foot + new Vector3((R() - 0.5f) * 0.8f, 0f, (R() - 0.5f) * 0.8f), Quaternion.identity, new Vector3(1.4f, 0.35f, 1f)));
                    break;
                case 1:
                    for (int i = 0; i < 6; i++)
                        soft.Add(MeshKit.Ball(0.07f, 5, 3), Mat.Bone + "#" + ColorUtility.ToHtmlStringRGB(CoralPale), Matrix4x4.TRS(foot + new Vector3((R() - 0.5f) * 0.9f, 0.02f, (R() - 0.5f) * 0.9f), Quaternion.Euler(0f, R() * 360f, 0f), new Vector3(1.2f, 0.4f, 0.9f)));
                    break;
                case 2: Seaweed(lights, foot - side * s * 0.3f + Vector3.up * (h - 0.05f), rng); break;
                default: Props.Crate(dressing, foot, 0.6f + R() * 0.3f, R() * 90f); break;
            }
        }

        private static void ThemedFloor(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            if (room.Feature == RoomFeature.Lavafield || DungeonLayout.PitFloor(room.Feature)) return;
            switch (theme.Kit)
            {
                case ThemeKit.Ossuary: OssuaryFloor(room, b, lights, rng); return;
                case ThemeKit.Throne: ThroneFloor(room, b, lights, rng); return;
                case ThemeKit.Cathedral: CathedralFloor(room, rng); return;
                case ThemeKit.Abyss: AbyssFloor(room, rng); return;
            }
            if (theme.Hell)
            {
                for (int i = 0; i < 3 + rng.Next(3); i++)
                {
                    var at = room.Center + new Vector3((R() - 0.5f) * room.Size.x * 0.8f, 0.01f, (R() - 0.5f) * room.Size.y * 0.8f);
                    if (DungeonLayout.InLowArea(room, at) || room.RaisedAt(at) > 0.05f) continue;
                    soft.Add(MeshKit.Cylinder(0.9f + R() * 1.2f, 0.6f, 0.05f, 10), Mat.Rubble + "#" + ColorUtility.ToHtmlStringRGB(Ash), Matrix4x4.TRS(at, Quaternion.Euler(0f, R() * 60f, 0f), new Vector3(1f, 1f, 0.5f + R() * 0.5f)));
                }
                for (int side = 0; side < 4; side++)
                {
                    var d = DungeonLayout.Dir[side];
                    var outward = new Vector3(d.x, 0f, d.y);
                    bool alongX = side == 0 || side == 2;
                    float len = alongX ? room.Size.x : room.Size.y, half = (alongX ? room.Size.y : room.Size.x) / 2f;
                    var tangent = alongX ? Vector3.right : Vector3.forward;
                    for (int k = 0; k < 2; k++)
                    {
                        float t = (R() - 0.5f) * len * 0.85f;
                        if (room.Doors[side] && Mathf.Abs(t) < DungeonLayout.CorridorWidth) continue;
                        var hole = room.HoleOn(side);
                        if (hole != null && Mathf.Abs(t - hole.Along) < WallHole.Width) continue;
                        var at = room.Center + outward * (half - 0.5f) + tangent * t;
                        if (room.RaisedAt(at) > 0.05f || DungeonLayout.InLowArea(room, at) || OnRamp(room, at, RubblePass + BoulderFoot)) continue;
                        if (!Occupancy.Free(at, BoulderFoot, Occupancy.Rule.Spots | Occupancy.Rule.Hubs)) continue;
                        Occupancy.Add(at, BoulderFoot, Occupancy.Hold.Prop);
                        for (int n = 0; n < 3; n++)
                        {
                            float r = 0.35f + R() * 0.45f;
                            b.Add(MeshKit.Ball(r, 7, 5), Mat.Basalt, Matrix4x4.TRS(at + tangent * ((R() - 0.5f) * 1.4f) - outward * R() * 0.5f + Vector3.up * r * 0.35f, Quaternion.Euler(R() * 40f, R() * 360f, R() * 40f), new Vector3(1.2f, 0.75f + R() * 0.4f, 1f)));
                        }
                    }
                }
                return;
            }
            for (int side = 0; side < 4; side++)
            {
                var d = DungeonLayout.Dir[side];
                var outward = new Vector3(d.x, 0f, d.y);
                bool alongX = side == 0 || side == 2;
                float len = alongX ? room.Size.x : room.Size.y, half = (alongX ? room.Size.y : room.Size.x) / 2f;
                var tangent = alongX ? Vector3.right : Vector3.forward;
                for (int k = 0; k < 2; k++)
                {
                    float t = (R() - 0.5f) * len * 0.8f;
                    if (room.Doors[side] && Mathf.Abs(t) < DungeonLayout.CorridorWidth) continue;
                    var at = room.Center + outward * (half - 0.7f) + tangent * t;
                    if (room.RaisedAt(at) > 0.05f || DungeonLayout.InLowArea(room, at)) continue;
                    soft.Add(MeshKit.Ball(1f, 8, 4), Mat.Rubble + "#" + ColorUtility.ToHtmlStringRGB(Sand), Matrix4x4.TRS(at, Quaternion.LookRotation(tangent), new Vector3(1.6f + R(), 0.28f, 0.8f)));
                }
            }
        }

        private static void WaterSpout(MeshKit.Batcher b, Transform lights, Vector3 spout, Vector3 inward, float width)
        {
            b.Add(MeshKit.Cylinder(width * 0.6f, width * 0.6f, 0.5f, 8), Mat.StoneWall, Matrix4x4.TRS(spout, Quaternion.LookRotation(Vector3.up, inward) * Quaternion.Euler(90f, 0f, 0f), Vector3.one));
            float fallHeight = spout.y - theme.WaterDepth;
            var fall = MeshKit.Part(lights, "Spill", MeshKit.Box(new Vector3(width, fallHeight, 0.12f)), Mat.Water, spout + inward * 0.45f + Vector3.down * fallHeight / 2f, Quaternion.LookRotation(inward).eulerAngles);
            fall.AddComponent<WaterFlow>().Falling = true;
            ArtLibrary.Tint(fall.GetComponent<Renderer>(), new Color(0.35f, 0.55f, 0.6f, 0.6f));
            fall.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var foam = MeshKit.Part(lights, "Foam", MeshKit.Cylinder(width * 1.4f, width * 1.8f, 0.04f, 12), Mat.Water, new Vector3(spout.x, theme.WaterDepth + 0.02f, spout.z) + inward * 0.5f);
            ArtLibrary.Tint(foam.GetComponent<Renderer>(), new Color(0.75f, 0.85f, 0.85f, 0.5f));
            foam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foam.AddComponent<WaterFlow>();
        }

        private static void ThemedArena(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, Vector3 back, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var c = room.Center;
            var across = Vector3.Cross(Vector3.up, back);
            float depth = Mathf.Abs(back.x) > 0.5f ? room.Size.x : room.Size.y, width = Mathf.Abs(back.x) > 0.5f ? room.Size.y : room.Size.x;
            var wall = c + back * (depth / 2f - 0.05f);
            switch (theme.Kit)
            {
                case ThemeKit.Ossuary: OssuaryArena(room, b, lights, back, across, wall, width, rng); return;
                case ThemeKit.Throne: ThroneArena(room, b, lights, back, across, wall, width, rng); return;
                case ThemeKit.Cathedral: CathedralArena(room, b, lights, back, across, wall, width, rng); return;
                case ThemeKit.Abyss: AbyssArena(room, b, lights, back, across, wall, rng); return;
            }
            if (theme.Hell)
            {
                var skull = wall - back * 0.9f + Vector3.up * Mathf.Min(room.Height * 0.45f, 4.2f);
                var bone = Mat.Bone + "#" + ColorUtility.ToHtmlStringRGB(new Color(0.42f, 0.36f, 0.32f));
                b.Add(MeshKit.Ball(1.7f, 12, 9), bone, Matrix4x4.TRS(skull, Quaternion.LookRotation(-back), new Vector3(1f, 0.95f, 0.8f)));
                b.AddBox(skull + Vector3.down * 1.35f - back * 0.35f, new Vector3(1.7f, 0.9f, 1.2f), bone, Quaternion.LookRotation(-back));
                for (int t = 0; t < 6; t++) b.AddBox(skull + Vector3.down * 1.75f - back * 0.85f + across * ((t - 2.5f) * 0.26f), new Vector3(0.18f, 0.32f, 0.16f), bone, Quaternion.LookRotation(-back));
                var eyes = new GameObject("SkullEyes").transform;
                eyes.SetParent(lights, false);
                foreach (float s in new[] { -1f, 1f })
                {
                    var socket = skull - back * 1.15f + across * s * 0.6f + Vector3.up * 0.2f;
                    b.Add(MeshKit.Ball(0.42f, 8, 6), Mat.Dark, Matrix4x4.TRS(socket + back * 0.1f, Quaternion.identity, new Vector3(1f, 0.8f, 0.5f)));
                    var ember = MeshKit.Part(eyes, "Eye", MeshKit.Ball(0.18f, 8, 6), Mat.Glow, socket - back * 0.05f);
                    ArtLibrary.SetGlow(ember.GetComponent<Renderer>(), Hellfire * 2f);
                    var hornRoot = skull + across * s * 1.35f + Vector3.up * 0.9f;
                    var outward = (across * s + Vector3.up * 0.8f).normalized;
                    b.Add(MeshKit.Cylinder(0.42f, 0.2f, 1.6f, 8), bone, Matrix4x4.TRS(hornRoot, Quaternion.FromToRotation(Vector3.up, outward), Vector3.one));
                    var bend = hornRoot + outward * 1.55f;
                    b.Add(MeshKit.Cylinder(0.21f, 0.02f, 1.4f, 8), bone, Matrix4x4.TRS(bend, Quaternion.FromToRotation(Vector3.up, (Vector3.up * 1.2f - across * s * 0.3f).normalized), Vector3.one));
                }
                MeshKit.MergeParts(eyes);
                var skullLight = new GameObject("SkullLight").AddComponent<Light>();
                skullLight.transform.SetParent(lights, false);
                skullLight.transform.position = skull - back * 3f + Vector3.down * 2.2f;
                skullLight.type = LightType.Point;
                skullLight.color = Hellfire;
                skullLight.range = 7f;
                skullLight.intensity = 1.6f;
                skullLight.shadows = LightShadows.None;
                for (int side = 0; side < 4; side++)
                {
                    var d = DungeonLayout.Dir[side];
                    var outward = new Vector3(d.x, 0f, d.y);
                    bool alongX = side == 0 || side == 2;
                    float len = (alongX ? room.Size.x : room.Size.y) - 2.6f, half = (alongX ? room.Size.y : room.Size.x) / 2f;
                    var tangent = alongX ? Vector3.right : Vector3.forward;
                    var root = new GameObject("LavaChannel").transform;
                    root.SetParent(lights, false);
                    foreach (var (from, to) in room.Doors[side] ? new[] { (-len / 2f, -DungeonLayout.CorridorWidth / 2f - 0.6f), (DungeonLayout.CorridorWidth / 2f + 0.6f, len / 2f) } : new[] { (-len / 2f, len / 2f) })
                    {
                        float run = to - from;
                        if (run < 0.5f) continue;
                        var mid = c + outward * (half - 1.3f) + tangent * ((from + to) / 2f) + Vector3.up * 0.015f;
                        var strip = MeshKit.Part(root, "Channel", MeshKit.Box(alongX ? new Vector3(run, 0.02f, 0.7f) : new Vector3(0.7f, 0.02f, run)), Mat.Glow, mid);
                        ArtLibrary.Tint(strip.GetComponent<Renderer>(), LavaBody);
                        ArtLibrary.SetGlow(strip.GetComponent<Renderer>(), LavaHeat * 1.15f);
                        foreach (float k in new[] { -0.45f, 0.45f })
                            soft.AddBox(mid + outward * k + Vector3.up * 0.08f, alongX ? new Vector3(run, 0.18f, 0.24f) : new Vector3(0.24f, 0.18f, run), Mat.Basalt);
                        for (float q = from + 0.4f; q < to - 0.4f; q += 0.7f + R() * 1.1f)
                        {
                            float plate = 0.3f + R() * 0.5f;
                            soft.AddBox(c + outward * (half - 1.3f + (R() - 0.5f) * 0.2f) + tangent * q + Vector3.up * 0.035f, alongX ? new Vector3(plate, 0.03f, 0.5f) : new Vector3(0.5f, 0.03f, plate), Mat.Rubble + "#" + ColorUtility.ToHtmlStringRGB(Basalt), Quaternion.Euler(0f, R() * 30f - 15f, 0f));
                        }
                    }
                    foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    MeshKit.MergeParts(root);
                }
                for (int i = 0; i < 3; i++)
                {
                    var top = c + new Vector3((R() - 0.5f) * room.Size.x * 0.6f, room.Height, (R() - 0.5f) * room.Size.y * 0.6f);
                    if (room == liftRoom && Vector3.Distance(new Vector3(top.x, 0f, top.z), new Vector3(liftHole.x, 0f, liftHole.z)) < LiftHoleHalf + 1.5f) continue;
                    float drop = 2.2f + R() * 1.6f;
                    HangChain(soft, top, drop, rng);
                    Cage(soft, top + Vector3.down * (drop + 1.6f), rng);
                }
                return;
            }
            var statueTint = Mat.Marble + "#" + ColorUtility.ToHtmlStringRGB(new Color(0.48f, 0.58f, 0.55f));
            var corner = wall - back * 3.2f + across * (width / 2f - 3.4f);
            b.Add(MeshKit.Ball(1.5f, 12, 9), statueTint, Matrix4x4.TRS(corner + Vector3.up * 1.1f, Quaternion.LookRotation(-back) * Quaternion.Euler(0f, 0f, 78f), new Vector3(0.85f, 1.05f, 0.9f)));
            b.AddBox(corner + Vector3.up * 0.55f - back * 1.2f + across * 0.2f, new Vector3(0.35f, 0.55f, 0.4f), statueTint, Quaternion.LookRotation(-back) * Quaternion.Euler(0f, 0f, 78f));
            var crownGold = Mat.Gold + "#" + ColorUtility.ToHtmlStringRGB(new Color(0.45f, 0.5f, 0.32f));
            var crownTilt = Quaternion.LookRotation(-back) * Quaternion.Euler(0f, 0f, 18f);
            var crown = Matrix4x4.TRS(corner - across * 2.1f + Vector3.up * 0.3f, crownTilt, Vector3.one);
            b.Add(MeshKit.Lathe("fallenCrown", new[] { new Vector2(0.95f, 0f), new Vector2(1.05f, 0f), new Vector2(1.05f, 0.42f), new Vector2(0.95f, 0.42f), new Vector2(0.95f, 0f) }, 16), crownGold, crown);
            for (int k = 0; k < 7; k++)
            {
                float a = k / 7f * Mathf.PI * 2f;
                b.AddBox(crown.MultiplyPoint3x4(new Vector3(Mathf.Cos(a), 0.6f, Mathf.Sin(a))), new Vector3(0.18f, 0.4f, 0.18f), crownGold, crownTilt * Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f));
            }
            var hand = wall - back * 3.5f - across * (width / 2f - 3.6f);
            b.AddBox(hand + Vector3.up * 0.4f, new Vector3(1.6f, 0.8f, 1.2f), statueTint, Quaternion.Euler(0f, 30f, 0f));
            for (int f = 0; f < 4; f++) b.AddBox(hand + Vector3.up * (0.9f + f * 0.05f) + Quaternion.Euler(0f, 30f, 0f) * new Vector3((f - 1.5f) * 0.38f, 0f, 0.55f), new Vector3(0.3f, 0.3f, 1.3f), statueTint, Quaternion.Euler(-35f + f * 8f, 30f, 0f));
            b.Add(MeshKit.Cylinder(0.9f, 0.9f, 1.6f, 12), statueTint, Matrix4x4.TRS(wall - back * 1.6f + across * (width / 2f - 7f) + Vector3.up * 0.9f, Quaternion.LookRotation(across) * Quaternion.Euler(90f, 0f, 0f), Vector3.one));
            foreach (float s in new[] { -1f, 1f }) WaterSpout(b, lights, wall + across * s * (width * 0.22f) + Vector3.up * Mathf.Min(room.Height - 1.2f, 5f), -back, 1f);
            for (int i = 0; i < 4; i++)
            {
                var top = c + new Vector3((R() - 0.5f) * room.Size.x * 0.65f, room.Height, (R() - 0.5f) * room.Size.y * 0.65f);
                if (room == liftRoom && Vector3.Distance(new Vector3(top.x, 0f, top.z), new Vector3(liftHole.x, 0f, liftHole.z)) < LiftHoleHalf + 1.5f) continue;
                float drop = 2f + R() * 2f;
                HangChain(soft, top, drop, rng);
                var lamp = MeshKit.Part(lights, "SeaLamp", MeshKit.Ball(0.22f, 8, 6), Mat.Glow, top + Vector3.down * (drop + 0.25f));
                ArtLibrary.SetGlow(lamp.GetComponent<Renderer>(), new Color(0.25f, 0.8f, 0.7f) * 0.9f);
                soft.Add(MeshKit.Cylinder(0.28f, 0.12f, 0.2f, 8), Mat.Steel + "#" + ColorUtility.ToHtmlStringRGB(Rust), Matrix4x4.TRS(top + Vector3.down * (drop + 0.05f), Quaternion.identity, Vector3.one));
            }
        }

        private static void Cage(MeshKit.Batcher b, Vector3 bottom, System.Random rng)
        {
            const int bars = 8;
            float r = 0.55f, h = 1.6f;
            var iron = Mat.Steel + "#" + ColorUtility.ToHtmlStringRGB(new Color(0.22f, 0.19f, 0.18f));
            for (int i = 0; i < bars; i++)
            {
                float a = i / (float)bars * Mathf.PI * 2f;
                b.AddBox(bottom + new Vector3(Mathf.Cos(a) * r, h / 2f, Mathf.Sin(a) * r), new Vector3(0.05f, h, 0.05f), iron);
            }
            b.Add(MeshKit.Cylinder(r + 0.06f, r + 0.06f, 0.08f, 12), iron, Matrix4x4.TRS(bottom, Quaternion.identity, Vector3.one));
            b.Add(MeshKit.Cylinder(r + 0.06f, 0.1f, 0.35f, 12), iron, Matrix4x4.TRS(bottom + Vector3.up * h, Quaternion.identity, Vector3.one));
            if (rng.NextDouble() < 0.6) Props.BonePile(b, bottom + Vector3.up * 0.08f, rng);
        }
    }
}
