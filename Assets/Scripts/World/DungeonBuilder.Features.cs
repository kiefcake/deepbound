using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        private static void Ramp(Vector3 low, Vector3 high, float width, MeshKit.Batcher b, MeshKit.Batcher dressing)
        {
            var run = high - low;
            float length = run.magnitude;
            var rot = Quaternion.LookRotation(run.normalized, Vector3.up);
            const float thick = 0.3f;
            var up = rot * Vector3.up;
            b.AddBox((low + high) / 2f - up * thick / 2f, new Vector3(width, thick, length), Mat.StoneWall, rot);
            int treads = Mathf.Max(2, Mathf.RoundToInt(Mathf.Abs(high.y - low.y) / 0.3f));
            for (int i = 0; i < treads; i++)
            {
                var p = Vector3.Lerp(low, high, (i + 0.5f) / treads);
                dressing.AddBox(p + up * 0.01f, new Vector3(width * 0.98f, 0.03f, 0.12f), Mat.Flagstone, rot);
            }

            var side = rot * Vector3.right;
            foreach (float s in new[] { -1f, 1f })
                dressing.AddBox((low + high) / 2f + side * s * (width / 2f + 0.12f) + up * 0.2f, new Vector3(0.22f, 0.5f, length), Mat.StoneWall, rot);
        }

        private static void BuildDeck(DungeonLayout.Room room, Rect r, float top, MeshKit.Batcher b, Transform lights)
        {
            const float th = DungeonLayout.DeckThickness;
            b.AddBox(new Vector3(r.center.x, top - th / 2f, r.center.y), new Vector3(r.width, th, r.height), Mat.Flagstone);
            var rb = room.Bounds;

            bool overPit = room.Feature == RoomFeature.Undercroft;
            float baseY = overPit ? -DungeonLayout.UndercroftDepth : 0f;
            var edges = new System.Collections.Generic.List<(Vector3 a, Vector3 e, Vector3 n)>();

            bool Open(Vector3 mid) => !overPit || room.Low.Contains(new Vector2(mid.x, mid.z));
            void Edge(Vector3 a, Vector3 e, Vector3 n) { if (Open((a + e) / 2f + n * 0.3f)) edges.Add((a, e, n)); }
            if (r.yMin > rb.yMin + 0.3f) Edge(new Vector3(r.xMin, 0f, r.yMin), new Vector3(r.xMax, 0f, r.yMin), Vector3.back);
            if (r.yMax < rb.yMax - 0.3f) Edge(new Vector3(r.xMin, 0f, r.yMax), new Vector3(r.xMax, 0f, r.yMax), Vector3.forward);
            if (r.xMin > rb.xMin + 0.3f) Edge(new Vector3(r.xMin, 0f, r.yMin), new Vector3(r.xMin, 0f, r.yMax), Vector3.left);
            if (r.xMax < rb.xMax - 0.3f) Edge(new Vector3(r.xMax, 0f, r.yMin), new Vector3(r.xMax, 0f, r.yMax), Vector3.right);

            bool Continues(Vector3 p)
            {
                foreach (var (r2, h2) in room.Decks)
                    if (r2 != r && Mathf.Abs(h2 - top) < 0.3f && r2.Contains(new Vector2(p.x, p.z))) return true;
                return false;
            }
            bool NearStair(Vector3 p)
            {
                foreach (var (lo, hi, w) in room.Ramps)
                    foreach (var end in new[] { lo, hi })
                        if (Mathf.Abs(end.y - top) < 0.3f && Vector2.Distance(new Vector2(p.x, p.z), new Vector2(end.x, end.z)) < w / 2f + 0.9f) return true;
                return false;
            }
            foreach (var (a, e, n) in edges)
            {
                float len = Vector3.Distance(a, e);
                var dir = (e - a).normalized;
                bool alongX = Mathf.Abs(dir.x) > 0.5f;
                int count = Mathf.Max(2, Mathf.RoundToInt(len / 4.5f) + 1);
                for (int i = 0; i < count; i++)
                {
                    var p = a + dir * Mathf.Lerp(0.5f, len - 0.5f, i / (float)(count - 1)) - n * 0.4f;

                    if (NearStair(p) || Continues(p + n * 0.8f)) continue;
                    if (!overPit && Mathf.Abs(alongX ? p.x - room.Center.x : p.z - room.Center.z) < CorridorClear) continue;
                    float ph = top - th - baseY;
                    b.AddBox(p + Vector3.up * (baseY + ph / 2f), new Vector3(0.6f, ph, 0.6f), Mat.StoneWall);
                }

                if (top >= 2.5f)
                    b.AddBox((a + e) / 2f + n * 0.06f + Vector3.up * (top - th - 0.09f), alongX ? new Vector3(len, 0.18f, 0.24f) : new Vector3(0.24f, 0.18f, len), Mat.Wood);
                bool posts = top < 1f;
                for (float t = 0.6f; t < len - 0.5f; t += posts ? 2.4f : 1.2f)
                {
                    var p = a + dir * t - n * 0.2f;
                    if (NearStair(p) || Continues(p + n * 0.6f)) continue;
                    if (posts) b.AddBox(p + Vector3.up * (top + 0.3f), new Vector3(0.3f, 0.6f, 0.3f), Mat.StoneWall);
                    else b.AddBox(p + Vector3.up * (top + 0.45f), alongX ? new Vector3(1.1f, 0.9f, 0.3f) : new Vector3(0.3f, 0.9f, 1.1f), Mat.StoneWall);
                }
            }

            var outDir = new Vector3(r.center.x - room.Center.x, 0f, r.center.y - room.Center.z);
            if (r.width * r.height >= 25f && outDir.sqrMagnitude > 1f)
            {
                outDir = Mathf.Abs(outDir.x) > Mathf.Abs(outDir.z) ? new Vector3(Mathf.Sign(outDir.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(outDir.z));
                float reach = (Mathf.Abs(outDir.x) > 0.5f ? r.width : r.height) / 2f - 0.8f;
                StandBrazier(lights, new Vector3(r.center.x, top, r.center.y) + outDir * reach, false);
            }

            if (top >= 2.5f)
            {
                bool joistsAlongX = r.width < r.height;
                float span = joistsAlongX ? r.width : r.height, run = joistsAlongX ? r.height : r.width;
                for (float s = 0.75f; s < run - 0.4f; s += 1.6f)
                {
                    var at = joistsAlongX ? new Vector3(r.center.x, top - th - 0.13f, r.yMin + s) : new Vector3(r.xMin + s, top - th - 0.13f, r.center.y);
                    b.AddBox(at, joistsAlongX ? new Vector3(span - 0.1f, 0.26f, 0.2f) : new Vector3(0.2f, 0.26f, span - 0.1f), Mat.Wood);
                }
                var under = new GameObject("UnderLedge").AddComponent<Light>();
                under.transform.SetParent(lights, false);
                under.transform.position = new Vector3(r.center.x, top - th - 0.9f, r.center.y);
                under.type = LightType.Point; under.color = theme.TorchColor; under.shadows = LightShadows.None;
                under.range = top >= 5f ? 11f : 8f; under.intensity = top >= 5f ? 1.6f : 1.1f;
            }
        }

        private const float CorridorClear = DungeonLayout.CorridorWidth / 2f + 0.6f;

        private static void BuildLowFloor(DungeonLayout.Room room, float depth, float rampLength, MeshKit.Batcher b, MeshKit.Batcher dressing, string lowMat, bool edgeRamps = true)
        {
            var c = room.Center;
            var low = room.Low;
            float fullW = room.Size.x + WallThickness * 2f, fullD = room.Size.y + WallThickness * 2f;
            float minX = c.x - fullW / 2f, maxX = c.x + fullW / 2f, minZ = c.z - fullD / 2f, maxZ = c.z + fullD / 2f;

            void Slab(float x0, float x1, float z0, float z1, float top, string mat)
            {
                if (x1 - x0 < 0.05f || z1 - z0 < 0.05f) return;
                b.AddBox(new Vector3((x0 + x1) / 2f, top - FloorThickness / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, FloorThickness, z1 - z0), mat);
            }

            Slab(minX, maxX, minZ, low.yMin, 0f, Mat.Flagstone);
            Slab(minX, maxX, low.yMax, maxZ, 0f, Mat.Flagstone);
            Slab(minX, low.xMin, low.yMin, low.yMax, 0f, Mat.Flagstone);
            Slab(low.xMax, maxX, low.yMin, low.yMax, 0f, Mat.Flagstone);
            Slab(low.xMin, low.xMax, low.yMin, low.yMax, -depth, lowMat);

            b.AddBox(new Vector3(low.center.x, -depth / 2f, low.yMin + 0.2f), new Vector3(low.width, depth, 0.4f), Mat.StoneWall);
            b.AddBox(new Vector3(low.center.x, -depth / 2f, low.yMax - 0.2f), new Vector3(low.width, depth, 0.4f), Mat.StoneWall);
            b.AddBox(new Vector3(low.xMin + 0.2f, -depth / 2f, low.center.y), new Vector3(0.4f, depth, low.height), Mat.StoneWall);
            b.AddBox(new Vector3(low.xMax - 0.2f, -depth / 2f, low.center.y), new Vector3(0.4f, depth, low.height), Mat.StoneWall);

            if (edgeRamps)
            {
                dressing.AddBox(new Vector3(low.center.x, 0.06f, low.yMin + 0.2f), new Vector3(low.width, 0.12f, 0.5f), Mat.StoneWall);
                dressing.AddBox(new Vector3(low.center.x, 0.06f, low.yMax - 0.2f), new Vector3(low.width, 0.12f, 0.5f), Mat.StoneWall);
                dressing.AddBox(new Vector3(low.xMin + 0.2f, 0.06f, low.center.y), new Vector3(0.5f, 0.12f, low.height), Mat.StoneWall);
                dressing.AddBox(new Vector3(low.xMax - 0.2f, 0.06f, low.center.y), new Vector3(0.5f, 0.12f, low.height), Mat.StoneWall);
            }

            if (edgeRamps) foreach (var (edge, inward) in new[]
            {
                (new Vector3(low.center.x, 0f, low.yMax - 0.4f), Vector3.back),
                (new Vector3(low.center.x, 0f, low.yMin + 0.4f), Vector3.forward),
                (new Vector3(low.xMax - 0.4f, 0f, low.center.y), Vector3.left),
                (new Vector3(low.xMin + 0.4f, 0f, low.center.y), Vector3.right),
            })
            {
                Ramp(edge + inward * rampLength + Vector3.down * depth, edge, 3f, b, dressing);
            }
        }

        private static void LightShaft(Transform lights, Vector3 floor, float height, float radius, Color color, MeshKit.Batcher b)
        {
            var root = new GameObject("LightShaft").transform;
            root.SetParent(lights, false);
            root.position = floor;

            foreach (float k in new[] { 1f, 0.72f, 0.45f })
            {
                var haze = MeshKit.Part(root, "Haze", MeshKit.Lathe("shaftUnit", new[]
                {
                    new Vector2(1f, 0f), new Vector2(0.92f, 0.5f), new Vector2(0.6f, 1f),
                }, 16, false), Mat.Smoke, Vector3.zero, Vector3.zero, new Vector3(radius * k, height, radius * k)).GetComponent<Renderer>();
                ArtLibrary.Tint(haze, new Color(color.r, color.g, color.b, 0.011f));
                haze.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            float gw = radius * 1.2f, gd = radius * 0.8f, top = height - 0.02f;
            var crack = MeshKit.Part(root, "Crack", MeshKit.Box(new Vector3(gw, 0.04f, gd)), Mat.Glow, Vector3.up * (top + 0.03f), new Vector3(0f, 25f, 0f));
            ArtLibrary.SetGlow(crack.GetComponent<Renderer>(), color * 0.32f);
            var grate = new GameObject("Grate").transform;
            grate.SetParent(root, false);
            grate.localPosition = Vector3.up * top;
            grate.localRotation = Quaternion.Euler(0f, 25f, 0f);
            const float bar = 0.07f;

            MeshKit.Part(grate, "Frame", MeshKit.Box(new Vector3(gw + 0.2f, 0.09f, 0.12f)), Mat.Dark, new Vector3(0f, 0f, gd * 0.5f + 0.04f));
            MeshKit.Part(grate, "Frame", MeshKit.Box(new Vector3(gw + 0.2f, 0.09f, 0.12f)), Mat.Dark, new Vector3(0f, 0f, -gd * 0.5f - 0.04f));
            MeshKit.Part(grate, "Frame", MeshKit.Box(new Vector3(0.12f, 0.09f, gd + 0.2f)), Mat.Dark, new Vector3(gw * 0.5f + 0.04f, 0f, 0f));
            MeshKit.Part(grate, "Frame", MeshKit.Box(new Vector3(0.12f, 0.09f, gd + 0.2f)), Mat.Dark, new Vector3(-gw * 0.5f - 0.04f, 0f, 0f));
            for (int i = 1; i <= 3; i++) MeshKit.Part(grate, "Bar", MeshKit.Box(new Vector3(bar, 0.06f, gd)), Mat.Dark, new Vector3(-gw * 0.5f + gw * i / 4f, -0.01f, 0f));
            for (int i = 1; i <= 2; i++) MeshKit.Part(grate, "Bar", MeshKit.Box(new Vector3(gw, 0.06f, bar)), Mat.Dark, new Vector3(0f, -0.02f, -gd * 0.5f + gd * i / 3f));
            foreach (var r in grate.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            MeshKit.MergeParts(grate);
            b.AddBox(floor + new Vector3(radius * 0.5f, 0.12f, -radius * 0.3f), new Vector3(0.5f, 0.24f, 0.4f), Mat.Rubble, Quaternion.Euler(0f, 30f, 8f));
            b.AddBox(floor + new Vector3(-radius * 0.4f, 0.08f, radius * 0.45f), new Vector3(0.35f, 0.16f, 0.3f), Mat.Rubble, Quaternion.Euler(0f, -20f, -6f));

            var spot = new GameObject("ShaftLight").AddComponent<Light>();
            spot.transform.SetParent(root, false);
            spot.transform.localPosition = Vector3.up * (height - 0.1f);
            spot.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            spot.type = LightType.Spot;
            spot.spotAngle = Mathf.Clamp(2f * Mathf.Atan(radius * 1.4f / height) * Mathf.Rad2Deg, 15f, 70f);
            spot.innerSpotAngle = spot.spotAngle * 0.5f;
            spot.range = height + 3f;
            spot.intensity = 6f;
            spot.color = color;
            spot.shadows = LightShadows.None;

            root.gameObject.AddComponent<ShaftMotes>().Init(radius, height, color);
        }

        private static void PlaceLightShafts(DungeonLayout.Room room, Transform lights, MeshKit.Batcher b, System.Random rng)
        {
            if (room.Size.x < 14f || room.Size.y < 14f) return;
            int count = room.Kind == RoomKind.Boss ? 2 : room.Size.x * room.Size.y > 500f ? 2 : 1;
            for (int i = 0; i < count; i++)
            {
                float sx = (i == 0 ? 1f : -1f) * (rng.NextDouble() < 0.5 ? 1f : -1f);
                var p = room.Center + new Vector3(sx * room.Size.x * (0.18f + (float)rng.NextDouble() * 0.12f), 0f, (float)(rng.NextDouble() - 0.5) * room.Size.y * 0.5f);
                if (DungeonLayout.PitFloor(room.Feature) && room.Hollow.Contains(new Vector2(p.x, p.z))) continue;
                float floorY = DungeonLayout.InLowArea(room, p) ? -(room.Feature == RoomFeature.SunkenCourt ? DungeonLayout.SunkenDepth : DungeonLayout.CisternDepth) : 0f;
                float radius = 1.3f + (float)rng.NextDouble() * 0.7f;
                shaftHoles.Add(new Vector3(p.x, radius, p.z));
                LightShaft(lights, new Vector3(p.x, floorY, p.z), room.Height - floorY, radius, theme.ShaftColor, b);
            }
        }

        private static void DressGallery(DungeonLayout.Room room, MeshKit.Batcher b, MeshKit.Batcher dressing, Transform lights, System.Random rng)
        {
            var c = room.Center;
            float h = DungeonLayout.BalconyHeight, deep = DungeonLayout.BalconyDepth;
            const float maxRamp = 6.5f, minRamp = 4.6f, rampW = 2.2f, landing = 2.2f, frontRamp = 5.2f;
            foreach (int side in room.Balconies)
            {
                var d = DungeonLayout.Dir[side];
                var outward = new Vector3(d.x, 0f, d.y);
                bool alongX = side == 0 || side == 2;
                var along = alongX ? Vector3.right : Vector3.forward;
                float wallLen = alongX ? room.Size.x : room.Size.y;
                float half = (alongX ? room.Size.y : room.Size.x) / 2f;
                var wallLine = c + outward * half;

                var gaps = new System.Collections.Generic.List<(float c, float half)>();
                if (room.Doors[side]) gaps.Add((0f, DungeonLayout.CorridorWidth / 2f + 0.9f));
                var hole = room.HoleOn(side);
                if (hole != null) gaps.Add((hole.Along, WallHole.Width / 2f + 0.9f));
                gaps.Sort((p, q) => p.c.CompareTo(q.c));
                var segments = new System.Collections.Generic.List<(float a, float b)>();
                float cursor = -wallLen / 2f;
                foreach (var (gc, gh) in gaps)
                {
                    if (gc - gh > cursor) segments.Add((cursor, gc - gh));
                    cursor = Mathf.Max(cursor, gc + gh);
                }
                if (cursor < wallLen / 2f) segments.Add((cursor, wallLen / 2f));

                foreach (var (s0, s1) in segments)
                {
                    float len = s1 - s0;
                    if (len < 4f) continue;
                    float mid = (s0 + s1) / 2f;

                    var deckCenter = wallLine - outward * (deep / 2f) + along * mid;
                    b.AddBox(deckCenter + Vector3.up * (h - 0.15f), alongX ? new Vector3(len, 0.3f, deep) : new Vector3(deep, 0.3f, len), Mat.Wood);
                    dressing.AddBox(deckCenter + Vector3.up * (h - 0.42f) - outward * (deep / 2f - 0.15f), alongX ? new Vector3(len, 0.24f, 0.3f) : new Vector3(0.3f, 0.24f, len), Mat.StoneWall);

                    int posts = Mathf.Max(2, Mathf.RoundToInt(len / 4.5f));
                    for (int i = 0; i <= posts; i++)
                    {
                        var p = wallLine - outward * (deep - 0.35f) + along * Mathf.Lerp(s0 + 0.4f, s1 - 0.4f, i / (float)posts);
                        b.AddBox(p + Vector3.up * (h - 0.3f) / 2f, new Vector3(0.4f, h - 0.3f, 0.4f), Mat.Wood);
                    }

                    float rampLen = Mathf.Min(maxRamp, len - landing - 1.5f);
                    bool stairsAtEnd = rampLen >= minRamp;
                    float stairTop = s1 - landing;
                    if (stairsAtEnd)
                    {
                        var strip = wallLine - outward * (deep + rampW / 2f);
                        var lowEnd = strip + along * (stairTop - rampLen);
                        var highEnd = strip + along * stairTop + Vector3.up * h;
                        Ramp(lowEnd, highEnd, rampW, b, dressing);
                        b.AddBox(strip + along * (stairTop + landing / 2f) + Vector3.up * (h - 0.15f), alongX ? new Vector3(landing, 0.3f, rampW) : new Vector3(rampW, 0.3f, landing), Mat.Wood);
                        b.AddBox(strip + along * (stairTop + landing / 2f) + Vector3.up * (h - 0.3f) / 2f, new Vector3(0.4f, h - 0.3f, 0.4f), Mat.Wood);
                    }

                    float railEnd = stairsAtEnd ? stairTop : s1;
                    var railLine = wallLine - outward * (deep - 0.08f);
                    if (stairsAtEnd) Rail(s0, railEnd);
                    else
                    {
                        var front = wallLine - outward * deep + along * mid;
                        Ramp(front - outward * frontRamp, front + Vector3.up * h, rampW, b, dressing);
                        Rail(s0, mid - rampW / 2f - 0.15f);
                        Rail(mid + rampW / 2f + 0.15f, s1);
                    }

                    void Rail(float r0, float r1)
                    {
                        if (r1 - r0 <= 0.5f) return;
                        dressing.AddBox(railLine + along * ((r0 + r1) / 2f) + Vector3.up * (h + 0.5f), alongX ? new Vector3(r1 - r0, 0.08f, 0.12f) : new Vector3(0.12f, 0.08f, r1 - r0), Mat.Wood);
                        for (float t = r0 + 0.3f; t < r1; t += 1.1f)
                            dressing.AddBox(railLine + along * t + Vector3.up * (h + 0.25f), new Vector3(0.08f, 0.5f, 0.08f), Mat.Wood);
                    }

                    for (float t = s0 + 3f; t < s1 - 2f; t += 7f)
                        Props.Candles(lights, wallLine - outward * 0.7f + along * t + Vector3.up * h, theme.TorchColor);
                }
            }

            bool tableAlongX = room.Size.x >= room.Size.y;
            var tableSize = tableAlongX ? new Vector3(room.Size.x * 0.35f, 0.12f, 1.4f) : new Vector3(1.4f, 0.12f, room.Size.y * 0.35f);
            dressing.AddBox(c + Vector3.up * 0.85f, tableSize, Mat.Wood);
            foreach (float s in new[] { -0.4f, 0.4f })
            {
                var leg = tableAlongX ? new Vector3(s * room.Size.x * 0.4f, 0.4f, 0f) : new Vector3(0f, 0.4f, s * room.Size.y * 0.4f);
                dressing.AddBox(c + leg, tableAlongX ? new Vector3(0.2f, 0.8f, 1.1f) : new Vector3(1.1f, 0.8f, 0.2f), Mat.Wood);
            }
            Props.Chandelier(lights, b, c + Vector3.up * (room.Height - 2.5f), 2.5f, theme.TorchColor);
        }

        private static void DressSunken(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            var low = room.Low;
            float y = -DungeonLayout.SunkenDepth;
            var mid = new Vector3(low.center.x, y, low.center.y);

            b.AddBox(mid + Vector3.up * 0.3f, new Vector3(2.4f, 0.6f, 2.4f), Mat.StoneWall);
            b.Add(MeshKit.Lathe("obelisk", new[] { new Vector2(0.7f, 0f), new Vector2(0.55f, 3.2f), new Vector2(0.3f, 4f), new Vector2(0f, 4.4f) }, 4),
                Mat.StoneWall, Matrix4x4.TRS(mid + Vector3.up * 0.6f, Quaternion.Euler(0f, 45f, 0f), Vector3.one));
            var rune = MeshKit.Part(lights, "ObeliskRune", MeshKit.Box(new Vector3(0.08f, 1.6f, 0.08f)), Mat.Glow, mid + new Vector3(0f, 2.4f, 0.5f));
            ArtLibrary.SetGlow(rune.GetComponent<Renderer>(), theme.BrazierColor * 1.2f);

            foreach (var (sx, sz) in new[] { (1f, 1f), (-1f, -1f) })
                Props.Brazier(lights, new Vector3(low.center.x + sx * (low.width / 2f - 1.6f), y, low.center.y + sz * (low.height / 2f - 1.6f)), theme.BrazierColor, true);
            for (int i = 0; i < 4; i++)
                Props.BonePile(b, new Vector3(Mathf.Lerp(low.xMin + 2f, low.xMax - 2f, (float)rng.NextDouble()), y, Mathf.Lerp(low.yMin + 2f, low.yMax - 2f, (float)rng.NextDouble())), rng);

            for (float t = 0.12f; t < 1f; t += 0.12f)
            {
                if (Mathf.Abs(t - 0.5f) < 0.1f) continue;
                foreach (var p in new[]
                {
                    new Vector3(Mathf.Lerp(low.xMin, low.xMax, t), 0f, low.yMin + 0.2f), new Vector3(Mathf.Lerp(low.xMin, low.xMax, t), 0f, low.yMax - 0.2f),
                    new Vector3(low.xMin + 0.2f, 0f, Mathf.Lerp(low.yMin, low.yMax, t)), new Vector3(low.xMax - 0.2f, 0f, Mathf.Lerp(low.yMin, low.yMax, t)),
                })
                    b.Add(MeshKit.Lathe("baluster", new[] { new Vector2(0.14f, 0f), new Vector2(0.09f, 0.3f), new Vector2(0.13f, 0.6f), new Vector2(0.1f, 0.85f), new Vector2(0.16f, 0.9f) }, 6), Mat.StoneWall, Matrix4x4.Translate(p));
            }
            DressRoomCorners(room, b, rng);
        }

        private static void DressCistern(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, Transform root, System.Random rng)
        {
            var low = room.Low;
            float depth = DungeonLayout.CisternDepth;
            foreach (var spot in room.FeatureSpots)
            {
                float s = 1.8f + (float)rng.NextDouble() * 0.8f;
                b.AddBox(new Vector3(spot.x, (-depth + 0.15f) / 2f, spot.z), new Vector3(s, depth + 0.15f, s), Mat.StoneWall, Quaternion.Euler(0f, rng.Next(0, 45), 0f));
            }

            for (int i = 0; i < 3; i++)
            {
                var p = new Vector3(Mathf.Lerp(low.xMin + 2f, low.xMax - 2f, (float)rng.NextDouble()), -depth, Mathf.Lerp(low.yMin + 2f, low.yMax - 2f, (float)rng.NextDouble()));
                b.Add(MeshKit.Cylinder(0.5f, 0.5f, 1.6f + (float)rng.NextDouble() * 2.5f, 8), Mat.StoneWall, Matrix4x4.Translate(p));
            }

            var water = MeshKit.Part(root, "CisternWater", MeshKit.Box(new Vector3(low.width, 0.01f, low.height)), Mat.Water, new Vector3(low.center.x, -0.08f, low.center.y));
            water.AddComponent<WaterFlow>();
            ArtLibrary.Tint(water.GetComponent<Renderer>(), new Color(0.1f, 0.22f, 0.24f, 0.85f));
            water.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            foreach (var (sx, sz) in new[] { (0.3f, 0.3f), (-0.3f, -0.3f) })
            {
                var l = new GameObject("CisternGlow").AddComponent<Light>();
                l.transform.SetParent(lights, false);
                l.transform.position = new Vector3(low.center.x + sx * low.width, -0.3f, low.center.y + sz * low.height);
                l.type = LightType.Point;
                l.color = new Color(0.25f, 0.8f, 0.75f);
                l.range = 9f;
                l.intensity = 2.2f;
                l.shadows = LightShadows.None;
            }
            for (int side = 0; side < 4; side++)
            {
                if (room.Doors[side] || room.HoleOn(side) != null) continue;
                var d = DungeonLayout.Dir[side];
                var outward = new Vector3(d.x, 0f, d.y);
                float half = (side == 0 || side == 2 ? room.Size.y : room.Size.x) / 2f;
                var spout = room.Center + outward * (half - 0.3f) + Vector3.up * 2.4f;
                b.Add(MeshKit.Cylinder(0.28f, 0.28f, 0.6f, 8), Mat.StoneWall, Matrix4x4.TRS(spout, Quaternion.LookRotation(Vector3.up, -outward) * Quaternion.Euler(90f, 0f, 0f), Vector3.one));
                var fall = MeshKit.Part(root, "Spill", MeshKit.Box(new Vector3(0.35f, 2.4f, 0.12f)), Mat.Water, spout - outward * 0.9f + Vector3.down * 1.2f, Quaternion.LookRotation(outward).eulerAngles);
                fall.AddComponent<WaterFlow>().Falling = true;
                ArtLibrary.Tint(fall.GetComponent<Renderer>(), new Color(0.35f, 0.55f, 0.6f, 0.6f));
                fall.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            DressRoomCorners(room, b, rng);
        }

        private static void DressPendulums(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, Transform root)
        {
            bool alongX = DungeonLayout.PendulumsAlongX(room);
            for (int i = 0; i < room.FeatureSpots.Count; i++)
            {
                var spot = room.FeatureSpots[i];

                var beamSize = alongX ? new Vector3(0.6f, 0.6f, room.Size.y) : new Vector3(room.Size.x, 0.6f, 0.6f);
                b.AddBox(new Vector3(spot.x, room.Height - 0.5f, spot.z), beamSize, Mat.Wood);
                Pendulum.Build(root, room, i);

                var across = alongX ? Vector3.forward : Vector3.right;
                float half = (alongX ? room.Size.y : room.Size.x) / 2f - 0.6f;
                foreach (float s in new[] { -1f, 1f })
                    Props.WallTorch(lights, new Vector3(spot.x, 0f, spot.z) + across * s * half + Vector3.up * 2.4f, -across * s, false, new Color(1f, 0.35f, 0.2f));
            }

            foreach (var spot in room.FeatureSpots)
            {
                var size = alongX ? new Vector3(0.25f, 0.02f, room.Size.y * 0.55f) : new Vector3(room.Size.x * 0.55f, 0.02f, 0.25f);
                b.AddBox(new Vector3(spot.x, 0.01f, spot.z), size, Mat.Dark);
            }
        }

        private static readonly Color[] BookColours =
        {
            new Color(0.66f, 0.17f, 0.12f), new Color(0.22f, 0.4f, 0.22f), new Color(0.22f, 0.27f, 0.55f),
            new Color(0.58f, 0.38f, 0.2f), new Color(0.2f, 0.17f, 0.16f), new Color(0.72f, 0.6f, 0.38f),
        };

        private static void DressLibrary(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            float shelfH = Mathf.Min(room.Height - 2.5f, 5.2f);
            foreach (var r in DungeonLayout.LibraryShelves(room))
            {
                var c = new Vector3(r.center.x, 0f, r.center.y);
                var size = new Vector3(r.width, shelfH, r.height);
                bool longX = r.width > r.height;

                b.AddBox(c + Vector3.up * shelfH / 2f, new Vector3(size.x * (longX ? 1f : 0.35f), shelfH, size.z * (longX ? 0.35f : 1f)), Mat.Wood);
                for (float y = 0.4f; y < shelfH - 0.3f; y += 0.85f)
                {
                    b.AddBox(c + Vector3.up * y, new Vector3(size.x + (longX ? 0f : 0.05f), 0.06f, size.z + (longX ? 0.05f : 0f)), Mat.Wood);
                    foreach (float face in new[] { -1f, 1f })
                    {
                        var off = longX ? new Vector3(0f, 0f, face * 0.22f) : new Vector3(face * 0.22f, 0f, 0f);
                        float run = longX ? size.x - 0.2f : size.z - 0.2f;

                        float u = -run / 2f;
                        while (u < run / 2f - 0.25f)
                        {
                            if (rng.NextDouble() < 0.07) { u += 0.25f + (float)rng.NextDouble() * 0.3f; continue; }
                            float bw = 0.09f + (float)rng.NextDouble() * 0.1f, bh = 0.46f + (float)rng.NextDouble() * 0.28f;
                            bool lean = rng.NextDouble() < 0.05;
                            var at = c + off + Vector3.up * (y + 0.03f + bh / 2f) + (longX ? new Vector3(u + bw / 2f, 0f, 0f) : new Vector3(0f, 0f, u + bw / 2f));
                            var tilt = lean ? Quaternion.Euler(longX ? 0f : 14f, 0f, longX ? -14f : 0f) : Quaternion.identity;
                            b.AddBox(at, longX ? new Vector3(bw, bh, 0.22f) : new Vector3(0.22f, bh, bw), Mat.Leather, BookColours[rng.Next(BookColours.Length)], tilt);
                            u += bw + 0.01f + (lean ? 0.08f : 0f);
                        }
                    }
                }
                foreach (float end in new[] { -0.5f, 0.5f })
                    b.AddBox(c + Vector3.up * shelfH / 2f + (longX ? new Vector3(end * size.x, 0f, 0f) : new Vector3(0f, 0f, end * size.z)), longX ? new Vector3(0.1f, shelfH + 0.1f, 0.75f) : new Vector3(0.75f, shelfH + 0.1f, 0.1f), Mat.Wood);
                if (rng.NextDouble() < 0.35)
                {
                    var face = longX ? new Vector3(0f, 0f, 0.55f) : new Vector3(0.55f, 0f, 0f);
                    b.AddBox(c + face + Vector3.up * shelfH * 0.45f, new Vector3(0.5f, shelfH * 0.9f, 0.05f), Mat.Wood, Quaternion.Euler(longX ? -12f : 0f, longX ? 0f : 90f, longX ? 0f : 12f));
                }
            }

            bool ax = room.Size.x >= room.Size.y;
            float len = ax ? room.Size.x : room.Size.y;
            for (float t = -len / 2f + 6f; t <= len / 2f - 6f; t += 7f)
            {
                if (Mathf.Abs(t) < DungeonLayout.CorridorWidth / 2f + 1.8f) continue;
                var at = room.Center + (ax ? new Vector3(t, 0f, 0f) : new Vector3(0f, 0f, t));
                ReadingTable(b, at, ax, (float)rng.NextDouble() * 40f - 20f);
                Props.Candles(lights, at + Vector3.up * 0.6f + (ax ? new Vector3(0.38f, 0f, 0.2f) : new Vector3(0.2f, 0f, 0.38f)), theme.TorchColor);
            }
            for (int i = 0; i < 14; i++)
            {
                var p = room.Center + new Vector3(((float)rng.NextDouble() - 0.5f) * (room.Size.x - 4f), 0.012f, ((float)rng.NextDouble() - 0.5f) * (room.Size.y - 4f));
                b.AddBox(p, new Vector3(0.22f, 0.01f, 0.3f), Mat.Bone, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
            }
            for (int i = 0; i < 6; i++)
            {
                var p = room.Center + new Vector3(((float)rng.NextDouble() - 0.5f) * (room.Size.x - 6f), room.Height * 0.62f + (float)rng.NextDouble(), ((float)rng.NextDouble() - 0.5f) * (room.Size.y - 6f));
                Props.AddFlame(lights, p, 0.6f, theme.TorchColor, i % 2 == 0 ? 0.9f : 0f, 6f, false);
            }
        }

        private static void DressPyre(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            PyreFire.Build(lights, room);

            b.AddBox(room.Center + Vector3.up * 0.011f, new Vector3(PyreFire.EruptRadius * 1.6f, 0.01f, PyreFire.EruptRadius * 1.6f), Mat.Dark, Quaternion.Euler(0f, 45f, 0f));
            b.AddBox(room.Center + Vector3.up * 0.012f, new Vector3(PyreFire.EruptRadius * 1.6f, 0.01f, PyreFire.EruptRadius * 1.6f), Mat.Dark);
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90f + 45f) * Mathf.Deg2Rad;
                var at = room.Center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (Mathf.Min(room.Size.x, room.Size.y) / 2f - 2.2f);
                b.AddBox(at + Vector3.up * 1.8f, new Vector3(0.18f, 3.6f, 0.18f), Mat.Wood);
                b.AddBox(at + new Vector3(0f, 3.5f, 0f) + (room.Center - at).normalized * 0.4f, new Vector3(0.9f, 0.14f, 0.14f), Mat.Wood, Quaternion.LookRotation(room.Center - at) * Quaternion.Euler(0f, 90f, 0f));
                b.AddBox(at + new Vector3(0f, 2.6f, 0f) + (room.Center - at).normalized * 0.8f, new Vector3(0.5f, 1.1f, 0.5f), Mat.Steel);
                Props.Brazier(lights, at + (room.Center - at).normalized * 1.6f, theme.TorchColor, false);
            }
        }

        private static void DressGauntlet(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            SpikeGauntlet.Build(lights, room);

            bool ax = SpikeGauntlet.AlongX(room);
            float wid = ax ? room.Size.y : room.Size.x;
            for (int i = 0; i < SpikeGauntlet.Rows(room); i += 2)
            {
                var c = SpikeGauntlet.RowCenter(room, i);
                foreach (float s in new[] { -0.3f, 0.3f })
                {
                    var at = c + (ax ? new Vector3(0f, 0f, s * wid) : new Vector3(s * wid, 0f, 0f));
                    b.AddBox(at + Vector3.up * (room.Height - 1.4f), new Vector3(0.05f, 2.8f, 0.05f), Mat.Steel);
                    b.AddBox(at + Vector3.up * (room.Height - 2.9f), new Vector3(0.22f, 0.22f, 0.22f), Mat.Steel, Quaternion.Euler(45f, 45f, 0f));
                }
            }
            for (int i = 0; i < 8; i++)
            {
                var p = room.Center + new Vector3(((float)rng.NextDouble() - 0.5f) * (room.Size.x - 3f), 0.06f, ((float)rng.NextDouble() - 0.5f) * (room.Size.y - 3f));
                b.AddBox(p, new Vector3(0.6f + (float)rng.NextDouble() * 0.6f, 0.012f, 0.5f), Mat.Dark, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
            }
        }

        private static void DressRuin(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            foreach (var (rr, top) in room.Raised)
            {
                var c = new Vector3(rr.center.x, 0f, rr.center.y);
                for (int i = 0; i < 3; i++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                    var p = c + new Vector3(Mathf.Cos(a) * (rr.width / 2f + 0.35f), 0f, Mathf.Sin(a) * (rr.height / 2f + 0.35f));
                    float s = 0.25f + (float)rng.NextDouble() * 0.3f;
                    var turn = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 18f);
                    if (!RubbleLeavesPass(room, rr, p, s * 0.7f)) continue;
                    b.AddBox(p + Vector3.up * s * 0.4f, new Vector3(s * 1.4f, s * 0.8f, s), Mat.Rubble, turn);
                }

                if (top > 2.5f) StandBrazier(lights, c + Vector3.up * top - new Vector3(rr.width * 0.2f, 0f, 0f), false);
                if (top > 2.5f) b.AddBox(c + Vector3.up * (top + 0.35f) + new Vector3(rr.width * 0.2f, 0f, 0f), new Vector3(rr.width * 0.4f, 0.7f, Mathf.Min(rr.height, 0.8f)), Mat.StoneWall);
            }
            DressRoom(room, b, lights, rng, pillars: false);
        }

        private const float RubblePass = 1.3f;

        private static bool RubbleLeavesPass(DungeonLayout.Room room, Rect own, Vector3 p, float reach)
        {
            float clear = reach + RubblePass;
            if (!room.Contains(p, -clear) || OnDeckOrRamp(room, p, clear)) return false;
            var flat = new Vector2(p.x, p.z);
            foreach (var (other, _) in room.Raised)
            {
                if (other == own) continue;
                var nearest = new Vector2(Mathf.Clamp(flat.x, other.xMin, other.xMax), Mathf.Clamp(flat.y, other.yMin, other.yMax));
                if ((nearest - flat).sqrMagnitude < clear * clear) return false;
            }
            return true;
        }

        private static void DressRampart(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            foreach (var (rr, top) in room.Raised)
            {
                bool longX = rr.width >= rr.height;
                float len = longX ? rr.width : rr.height, wid = longX ? rr.height : rr.width;
                var c = new Vector3(rr.center.x, top, rr.center.y);
                var along = longX ? Vector3.right : Vector3.forward;
                var side = longX ? Vector3.forward : Vector3.right;
                for (float t = -len / 2f + 0.5f; t < len / 2f - 0.3f; t += 1.8f)
                    foreach (float s in new[] { -1f, 1f })
                    {
                        var p = c + along * t + side * (s * (wid / 2f - 0.18f));
                        if (room.Ramps.Exists(rp => Vector2.Distance(new Vector2(rp.high.x, rp.high.z), new Vector2(p.x, p.z)) < 1.7f)) continue;
                        b.AddBox(p + Vector3.up * 0.3f, longX ? new Vector3(0.8f, 0.6f, 0.3f) : new Vector3(0.3f, 0.6f, 0.8f), Mat.StoneWall);
                    }
            }

            foreach (var (rr, top) in room.Raised)
            {
                var c = new Vector3(rr.center.x, top, rr.center.y);
                var toGate = new Vector3(room.Center.x - c.x, 0f, room.Center.z - c.z);
                toGate = rr.width >= rr.height ? new Vector3(Mathf.Sign(toGate.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(toGate.z));
                Props.Brazier(lights, c + toGate * (Mathf.Max(rr.width, rr.height) / 2f - 0.8f), theme.TorchColor, false);
            }
            DressRoom(room, b, lights, rng, pillars: false);
        }

        private static void DressTerrace(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            foreach (var (rr, top) in room.Raised)
            {
                var c = new Vector3(rr.center.x, top, rr.center.y);
                bool longX = rr.width >= rr.height;
                float len = longX ? rr.width : rr.height;
                var frontDir = (room.Center - new Vector3(rr.center.x, 0f, rr.center.y));
                frontDir = longX ? new Vector3(0f, 0f, Mathf.Sign(frontDir.z)) : new Vector3(Mathf.Sign(frontDir.x), 0f, 0f);
                var front = c + frontDir * ((longX ? rr.height : rr.width) / 2f - 0.2f);
                var along = longX ? Vector3.right : Vector3.forward;
                for (float t = -len / 2f + 0.6f; t < len / 2f - 0.6f; t += 1.2f)
                {
                    var p = front + along * t;
                    bool atRamp = room.Ramps.Exists(rp => Vector3.Distance(new Vector3(rp.high.x, 0f, rp.high.z), new Vector3(p.x, 0f, p.z)) < 1.8f);
                    if (atRamp) continue;
                    b.AddBox(p + Vector3.up * 0.45f, longX ? new Vector3(1.1f, 0.9f, 0.4f) : new Vector3(0.4f, 0.9f, 1.1f), Mat.StoneWall);
                    if (rng.NextDouble() < 0.35) b.AddBox(p + Vector3.up * 1.0f, longX ? new Vector3(0.5f, 0.2f, 0.45f) : new Vector3(0.45f, 0.2f, 0.5f), Mat.StoneWall);
                }
                foreach (float s in new[] { -1f, 1f }) Props.Brazier(lights, front - frontDir * 0.9f + along * (s * (len / 2f - 1.2f)), theme.TorchColor, false);

                for (float t = -len / 2f + 3f; t < len / 2f - 2f; t += 6f)
                    b.AddBox(c - frontDir * ((longX ? rr.height : rr.width) / 2f - 0.15f) + along * t + Vector3.up * 2.6f, longX ? new Vector3(1.1f, 2.4f, 0.05f) : new Vector3(0.05f, 2.4f, 1.1f), Mat.Cloth);
            }
            DressRoom(room, b, lights, rng);
        }

        private static void DressZiggurat(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            if (room.FeatureSpots.Count > 0) StandBrazier(lights, room.FeatureSpots[0], true);
            for (int i = 0; i < room.Raised.Count; i++)
            {
                var (rr, top) = room.Raised[i];
                for (int k = 0; k < 4; k++)
                {
                    float a = (k * 90f + 45f) * Mathf.Deg2Rad;
                    var p = new Vector3(rr.center.x, top, rr.center.y) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (rr.width * 0.5f - 0.6f) * 1.41f * 0.7f;
                    if (rng.NextDouble() < 0.5) b.AddBox(p + Vector3.up * 0.12f, new Vector3(0.5f, 0.24f, 0.3f), Mat.Bone, Quaternion.Euler(0f, (float)rng.NextDouble() * 180f, 0f));
                }
            }
            var baseR = room.Raised.Count > 0 ? room.Raised[0].r : new Rect(room.Center.x, room.Center.z, 1f, 1f);
            foreach (var (sx, sz) in new[] { (1f, 1f), (-1f, 1f), (1f, -1f), (-1f, -1f) })
                StandBrazier(lights, new Vector3(baseR.center.x + sx * (baseR.width / 2f + 1.6f), 0f, baseR.center.y + sz * (baseR.height / 2f + 1.6f)), false);
        }

        private static void DressPanoply(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights)
        {
            if (room.FeatureSpots.Count == 0) return;
            var s = room.FeatureSpots[0];
            var face = room.Center - s; face.y = 0f;
            var rot = Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? face.normalized : Vector3.forward);
            var right = rot * Vector3.right;
            b.AddBox(s + Vector3.up * 0.15f, new Vector3(2.4f, 0.3f, 2.4f), Mat.StoneWall, rot);
            b.AddBox(s + Vector3.up * 0.32f, new Vector3(2f, 0.04f, 2f), Mat.Cloth, new Color(0.25f, 0.12f, 0.3f), rot);

            b.AddBox(s + Vector3.up * 1.2f, new Vector3(0.1f, 1.8f, 0.1f), Mat.Wood, rot);
            b.AddBox(s + Vector3.up * 1.85f, new Vector3(0.9f, 0.08f, 0.08f), Mat.Wood, rot);
            b.AddBox(s + Vector3.up * 1.55f + rot * Vector3.forward * 0.08f, new Vector3(0.62f, 0.62f, 0.22f), Mat.Steel, new Color(0.55f, 0.55f, 0.6f), rot);
            foreach (float k in new[] { -1f, 1f })
                b.AddBox(s + Vector3.up * 1.8f + right * k * 0.38f, new Vector3(0.26f, 0.12f, 0.3f), Mat.Steel, new Color(0.5f, 0.5f, 0.55f), rot * Quaternion.Euler(0f, 0f, k * -18f));
            b.Add(MeshKit.Ball(0.17f, 10, 8), Mat.Steel, Matrix4x4.TRS(s + Vector3.up * 2.12f, rot, new Vector3(1f, 1.15f, 1.1f)));

            foreach (float k in new[] { -1f, 1f })
                for (int w = 0; w < 3; w++)
                    b.AddBox(s + right * k * (1.8f + w * 0.3f) + Vector3.up * 1f, new Vector3(0.06f, 2f, 0.06f), Mat.Steel, rot * Quaternion.Euler(0f, 0f, k * 8f));

            var l = new GameObject("PanoplyLight").AddComponent<Light>();
            l.transform.SetParent(lights, false);
            l.transform.position = s + Vector3.up * 4f;
            l.type = LightType.Point;
            l.color = new Color(0.78f, 0.74f, 1f);
            l.range = 6.5f;
            l.intensity = 2.2f;
            l.shadows = LightShadows.None;
        }

        private static void DressSpecial(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            var c = room.Center;
            var mood = room.Feature == RoomFeature.Treasury ? new Color(1f, 0.85f, 0.5f)
                : room.Feature == RoomFeature.Mirror ? new Color(0.6f, 0.35f, 1f)
                : room.Feature == RoomFeature.Oath ? new Color(0.55f, 0.75f, 1f)
                : room.Feature == RoomFeature.Statues ? new Color(1f, 0.8f, 0.45f)
                : room.Feature == RoomFeature.Chimes ? new Color(0.6f, 0.85f, 1f)
                : room.Feature == RoomFeature.Mirrors ? new Color(1f, 0.9f, 0.65f)
                : room.Feature == RoomFeature.Scales ? new Color(1f, 0.72f, 0.42f)
                : room.Feature == RoomFeature.Draught ? new Color(0.75f, 0.55f, 1f)
                : room.Feature == RoomFeature.Proving ? new Color(1f, 0.6f, 0.3f)
                : room.Feature == RoomFeature.Armoury ? new Color(1f, 0.7f, 0.4f)
                : room.Feature == RoomFeature.Crucible ? new Color(1f, 0.5f, 0.2f)
                : room.Feature == RoomFeature.Panoply ? new Color(0.75f, 0.7f, 1f) : theme.TorchColor;

            int entry = 0;
            for (int s = 0; s < 4; s++) if (room.Doors[s]) entry = s;
            bool alongX = entry == 1 || entry == 3;

            if (room.Feature != RoomFeature.Statues && room.Feature != RoomFeature.Chimes && room.Feature != RoomFeature.Mirrors && room.Feature != RoomFeature.Scales)
            b.AddBox(c + Vector3.up * 0.012f, alongX ? new Vector3(room.Size.x - 2f, 0.02f, 2.2f) : new Vector3(2.2f, 0.02f, room.Size.y - 2f), Mat.Cloth);
            Props.Candelabra(lights, b, c + new Vector3(2.8f, 0f, 2.8f), mood);
            Props.Candelabra(lights, b, c + new Vector3(-2.8f, 0f, -2.8f), mood);
            if (room.Feature == RoomFeature.Armoury)
            {
                for (int k = 0; k < 6; k++)
                {
                    float t = -room.Size.x / 2f + 2f + k * (room.Size.x - 4f) / 5f;
                    var foot = new Vector3(c.x + t, 0f, c.z + room.Size.y / 2f - 0.45f);
                    if (!LeanArm(b, foot, k))
                        b.AddBox(new Vector3(c.x + t, 1f, c.z + room.Size.y / 2f - 0.3f), new Vector3(0.08f, 2f, 0.1f), Mat.Steel, Quaternion.Euler(0f, 0f, (k % 2 == 0 ? 6f : -6f)));
                }
            }
            if (room.Feature == RoomFeature.Treasury)
            {
                var hoard = c + new Vector3(-room.Size.x / 2f + 1.4f, 0f, room.Size.y / 2f - 1.4f);
                var dresser = c + new Vector3(room.Size.x / 2f - 0.5f, 0f, room.Size.y / 2f - 2f);
                if (TakeModel("treasure_chest", 0.75f, hoard, 135f)) b.AddModel("treasure_chest", 0.75f, hoard, 135f);
                if (TakeModel("GothicCommode_01", 0.95f, dresser, -90f) && b.AddModel("GothicCommode_01", 0.95f, dresser, -90f))
                    b.AddModel("marble_bust_01", 0.5f, dresser + Vector3.up * 0.95f, -90f);
            }
            if (room.Feature == RoomFeature.Treasury)
                for (int k = 0; k < 10; k++)
                    b.AddBox(c + new Vector3(((float)rng.NextDouble() - 0.5f) * (room.Size.x - 3f), 0.03f, ((float)rng.NextDouble() - 0.5f) * (room.Size.y - 3f)), new Vector3(0.12f, 0.03f, 0.12f), Mat.Gold);
        }

        private static void DressRitual(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            var c = room.Center;
            var violet = new Color(0.7f, 0.3f, 1f);
            float r = Mathf.Min(room.Size.x, room.Size.y) * 0.3f;

            foreach (float k in new[] { 1f, 0.55f })
            {
                var ring = MeshKit.Part(lights, "RitualRing", MeshKit.Lathe("ritualRing", new[] { new Vector2(0.97f, 0f), new Vector2(1f, 0.01f), new Vector2(0.97f, 0.02f) }, 48, false),
                    Mat.Glow, c + Vector3.up * 0.02f, Vector3.zero, new Vector3(r * k + 1f, 1f, r * k + 1f));
                ArtLibrary.SetGlow(ring.GetComponent<Renderer>(), violet * 0.9f);
                ring.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (var spot in room.FeatureSpots)
            {
                var to = spot - c;
                var spoke = MeshKit.Part(lights, "RitualSpoke", MeshKit.Box(new Vector3(0.08f, 0.01f, to.magnitude)), Mat.Glow, c + to / 2f + Vector3.up * 0.02f, Quaternion.LookRotation(to).eulerAngles);
                ArtLibrary.SetGlow(spoke.GetComponent<Renderer>(), violet * 0.7f);
                Props.Candles(lights, spot + Quaternion.Euler(0f, 90f, 0f) * to.normalized * 1.4f, new Color(0.8f, 0.5f, 1f));
            }

            b.AddBox(c + Vector3.up * 0.5f, new Vector3(1.8f, 1f, 1.1f), Mat.Dark);
            b.Add(MeshKit.Ball(0.18f, 8, 6), Mat.Bone, Matrix4x4.Translate(c + Vector3.up * 1.15f));
            var glow = new GameObject("RitualGlow").AddComponent<Light>();
            glow.transform.SetParent(lights, false);
            glow.transform.position = c + Vector3.up * 1.6f;
            glow.type = LightType.Point;
            glow.color = violet;
            glow.range = r * 2.2f;
            glow.intensity = 3f;
            glow.shadows = LightShadows.Soft;
            DressRoomCorners(room, b, rng);
        }

        public static readonly System.Collections.Generic.List<(Vector3 at, int kind)> Furnished = new System.Collections.Generic.List<(Vector3, int)>();

        private static bool CornerFurniture(MeshKit.Batcher b, Vector3 c, float hx, float hz, float sx, float sz, Vector3 p, int kind, System.Random rng)
        {
            bool placed = CornerFurnitureInner(b, c, hx, hz, sx, sz, p, kind, rng);
            if (placed) Furnished.Add((p, kind));
            return placed;
        }

        private const float BrazierFoot = 0.7f;

        private static void StandBrazier(Transform lights, Vector3 floor, bool shadows)
        {
            Occupancy.Add(floor, BrazierFoot);
            Props.Brazier(lights, floor, theme.TorchColor, shadows);
        }

        private const float TableHeight = 0.78f, TableWall = 0.08f, StoolHeight = 0.48f, BooksHeight = 0.22f, GobletsHeight = 0.2f, PlateHeight = 0.04f;
        private const float ItemGap = 0.06f, TableEdge = 0.05f, StatueHeight = 2.2f, RockHeight = 0.25f, RockSide = 0.25f;

        // Arms of an armoury's back wall, in order: shield, hammer, sword, shield, mace, sword. The wall is on +Z.
        public static bool LeanArm(MeshKit.Batcher b, Vector3 foot, int k)
        {
            string slug = k % 3 == 1 ? (k == 1 ? "ornate_war_hammer" : "ornate_medieval_mace") : k % 3 == 2 ? "antique_estoc" : "kite_shield";
            float h = slug == "kite_shield" ? 1.05f : slug == "antique_estoc" ? 1.15f : 0.95f;
            var lean = Quaternion.Euler(0f, 180f + (k % 2 == 0 ? 8f : -8f), 0f) * Quaternion.Euler(-12f, 0f, 0f);
            return b.AddModel(slug, h, Matrix4x4.TRS(foot, lean, Vector3.one));
        }

        // A library's free-standing table. At 0.16 m high the row of books is 1.4 m long: it ends on the table and leaves the middle to the loose page.
        public static void ReadingTable(MeshKit.Batcher b, Vector3 at, bool alongX, float pageYaw)
        {
            float yaw = alongX ? 0f : 90f;
            if (b.AddModel("WoodenTable_01", 0.6f, at, yaw))
                b.AddModel("decorative_book_set_01", 0.16f, at + Vector3.up * 0.6f + (alongX ? new Vector3(-0.23f, 0f, -0.2f) : new Vector3(-0.2f, 0f, -0.23f)), yaw);
            else
            {
                b.AddBox(at + Vector3.up * 0.55f, new Vector3(1.1f, 0.08f, 0.7f), Mat.Wood, Quaternion.Euler(0f, yaw, 0f));
                b.AddBox(at + Vector3.up * 0.27f, new Vector3(0.12f, 0.55f, 0.12f), Mat.Wood);
            }
            b.AddBox(at + Vector3.up * 0.62f + (alongX ? Vector3.forward : Vector3.right) * 0.11f, new Vector3(0.4f, 0.05f, 0.3f), Mat.Bone, Quaternion.Euler(0f, pageYaw, 0f));
        }

        private static float ModelReach(string slug, float height)
        {
            var size = ModelKit.Footprint(slug, height);
            return size.magnitude / 2f;
        }

        private static bool CornerTable(MeshKit.Batcher b, Vector3 c, float hx, float hz, float sx, float sz, bool wallX, float yaw)
        {
            var size = ModelKit.Footprint("WoodenTable_01", TableHeight);
            if (size.x <= 0f) return false;
            bool longX = size.x >= size.y;
            float length = Mathf.Max(size.x, size.y), depth = Mathf.Min(size.x, size.y);
            float tableYaw = wallX == longX ? 90f : 0f;
            var at = wallX ? c + new Vector3(sx * (hx - depth / 2f - TableWall), 0f, sz * (hz - length / 2f - TableWall))
                           : c + new Vector3(sx * (hx - length / 2f - TableWall), 0f, sz * (hz - depth / 2f - TableWall));
            var outward = wallX ? new Vector3(-sx, 0f, 0f) : new Vector3(0f, 0f, -sz);
            var along = wallX ? new Vector3(0f, 0f, -sz) : new Vector3(-sx, 0f, 0f);
            var stool = StoolAt(at, outward, depth);
            if (!Model("WoodenTable_01", TableHeight, at, tableYaw, out var table) || !Model("wooden_stool_02", StoolHeight, stool, yaw, out var seat)
                || !Occupancy.Take(PieceRule, table, seat)) return false;
            LayTable(b, at, tableYaw, outward, along, yaw);
            return true;
        }

        private static Vector3 StoolAt(Vector3 table, Vector3 outward, float depth) => table + outward * (depth / 2f + ModelReach("wooden_stool_02", StoolHeight) + ItemGap);

        // The book model's spines are on its +z side, so they turn to face outward. Books stand along the wall side; the goblets need the free half in front of them.
        public static void LayTable(MeshKit.Batcher b, Vector3 at, float tableYaw, Vector3 outward, Vector3 along, float yaw)
        {
            var size = ModelKit.Footprint("WoodenTable_01", TableHeight);
            bool longX = size.x >= size.y;
            float length = Mathf.Max(size.x, size.y), depth = Mathf.Min(size.x, size.y);
            PutModel(b, "WoodenTable_01", TableHeight, at, tableYaw);
            PutModel(b, "wooden_stool_02", StoolHeight, StoolAt(at, outward, depth), yaw);

            var top = at + Vector3.up * TableHeight;
            var bookSize = ModelKit.Footprint("decorative_book_set_01", BooksHeight);
            float bookAlong = (longX ? bookSize.x : bookSize.y) / 2f, plateReach = ModelReach("carved_wooden_plate", PlateHeight), gobletReach = ModelReach("brass_goblets", GobletsHeight);
            float bookAt = length / 2f - TableEdge - bookAlong, plateAt = -(length / 2f - TableEdge - plateReach);
            float bookAcross = (longX ? bookSize.y : bookSize.x) / 2f;
            bool books = bookAlong > 0f && bookAt > 0f && (bookAcross + TableEdge) * 2f <= depth;
            if (books) PutModel(b, "decorative_book_set_01", BooksHeight, top + along * bookAt - outward * (depth / 2f - TableEdge - bookAcross), Mathf.Atan2(outward.x, outward.z) * Mathf.Rad2Deg);
            float bookInner = books ? bookAt - bookAlong - ItemGap : length / 2f;
            if (plateReach * 2f > depth || plateAt + plateReach > bookInner) return;
            PutModel(b, "carved_wooden_plate", PlateHeight, top + along * plateAt, yaw);
            float front = depth - TableEdge * 2f - (books ? bookAcross * 2f + ItemGap : 0f);
            if (gobletReach * 2f <= front) PutModel(b, "brass_goblets", GobletsHeight, top + outward * (depth / 2f - TableEdge - gobletReach) + along * (plateAt + plateReach + ItemGap + gobletReach), yaw);
        }

        private static void PutModel(MeshKit.Batcher b, string slug, float height, Vector3 floor, float yaw)
        {
            if (!(ModelBudgets.All.ContainsKey(slug) ? ModelLod.Add(b, slug, height, floor, yaw) : b.AddModel(slug, height, floor, yaw))) return;
            if (Recording) RecordModel(slug, height, floor, yaw);
        }

        private static bool CornerFurnitureInner(MeshKit.Batcher b, Vector3 c, float hx, float hz, float sx, float sz, Vector3 p, int kind, System.Random rng)
        {
            float yaw = rng.Next(360);
            float inward = Mathf.Atan2(-sx, -sz) * Mathf.Rad2Deg;
            bool wallX = rng.Next(2) == 0;
            var againstWall = wallX ? c + new Vector3(sx * (hx - 0.45f), 0f, sz * (hz - 1.6f)) : c + new Vector3(sx * (hx - 1.6f), 0f, sz * (hz - 0.45f));
            float wallFacing = wallX ? (sx > 0 ? -90f : 90f) : (sz > 0 ? 180f : 0f);
            if (kind == 4) return CornerTable(b, c, hx, hz, sx, sz, wallX, yaw);
            if (kind == 5) return TakeModel("GothicCabinet_01", 1.9f, againstWall, wallFacing) && b.AddModel("GothicCabinet_01", 1.9f, againstWall, wallFacing);
            if (kind == 7 && TakeModel("GothicCommode_01", 0.95f, againstWall, wallFacing) && b.AddModel("GothicCommode_01", 0.95f, againstWall, wallFacing))
            {
                b.AddModel("brass_candleholders", 0.32f, againstWall + Vector3.up * 0.95f, wallFacing);
                if (Recording)
                {
                    RecordModel("GothicCommode_01", 0.95f, againstWall, wallFacing);
                    RecordModel("brass_candleholders", 0.32f, againstWall + Vector3.up * 0.95f, wallFacing);
                }
                return true;
            }
            if (kind == 6 && TakeModel("gothic_statue", StatueHeight, p, inward) && ModelLod.Add(b, "gothic_statue", StatueHeight, Matrix4x4.TRS(p, Quaternion.Euler(0f, inward, 0f), Vector3.one)))
            {
                var plinth = ModelKit.Footprint("gothic_statue", StatueHeight);
                var rocks = p + Quaternion.Euler(0f, inward, 0f) * new Vector3(plinth.x * RockSide, 0f, plinth.y / 2f + ModelReach("rock_moss_set_01", RockHeight) + ItemGap);
                ModelLod.Add(b, "rock_moss_set_01", RockHeight, rocks, yaw);
                if (Recording)
                {
                    RecordModel("gothic_statue", StatueHeight, p, inward);
                    RecordModel("rock_moss_set_01", RockHeight, rocks, yaw);
                }
                return true;
            }
            return false;
        }

        private static void DressRoomCorners(DungeonLayout.Room room, MeshKit.Batcher b, System.Random rng)
        {
            var c = room.Center;
            float hx = room.Size.x / 2f, hz = room.Size.y / 2f;
            for (int corner = 0; corner < 4; corner++)
            {
                if (rng.NextDouble() < 0.45) continue;
                float sx = (corner & 1) == 0 ? -1f : 1f, sz = (corner & 2) == 0 ? -1f : 1f;
                var p = c + new Vector3(sx * (hx - 1.3f), 0f, sz * (hz - 1.3f));

                float yaw = rng.Next(360);
                int kind = rng.Next(8);
                if (kind >= 4 && CornerFurniture(b, c, hx, hz, sx, sz, p, kind, rng)) continue;
                if (kind >= 4) kind = rng.Next(4);
                if (!Occupancy.Take(Square(p, CornerHalf, 1.1f, "Corner"), PieceRule)) continue;

                if (kind == 1 && theme.WaterDepth > 0f && ModelLod.Add(b, "rock_moss_set_01", 0.55f, p, yaw)) continue;
                if (kind == 2 && b.AddModel("wooden_bucket_01", 0.45f, p + new Vector3(-sx * 0.95f, 0f, 0.1f * sz), yaw)
                    && b.AddModel("wicker_basket_02", 0.4f, p + new Vector3(0.1f * sx, 0f, -sz * 0.95f), yaw + 40f))
                    Props.Crate(b, p, 0.8f, yaw);
                else if (kind == 3 && b.AddModel("planter_pot_clay", 0.7f, p, yaw)
                    && b.AddModel("ceramic_vase_02", 0.9f, p + new Vector3(-sx * 0.75f, 0f, 0.15f * sz), yaw + 70f))
                    b.AddModel("ceramic_vase_04", 0.55f, p + new Vector3(0.2f * sx, 0f, -sz * 0.7f), yaw + 130f);
                else if (kind == 1) Props.Rubble(b, p, rng);
                else { Props.Barrel(b, p); Props.Barrel(b, p + new Vector3(-sx * 0.9f, 0f, 0f)); }
            }
        }
    }
}
