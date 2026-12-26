using System.Collections.Generic;
using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        private static readonly MeshKit.Batcher fine = new MeshKit.Batcher();
        private static Transform fineParent;
        private static readonly Dictionary<string, Mesh> composed = new Dictionary<string, Mesh>();
        private static readonly List<Mesh> transientMeshes = new List<Mesh>();
        private static readonly Dictionary<(Color body, Color heat), List<CombineInstance>> glows = new Dictionary<(Color, Color), List<CombineInstance>>();
        private static readonly string Wax = Tinted(Mat.Bone, new Color(0.93f, 0.87f, 0.72f));

        private static void FlushFine()
        {
            if (fineParent == null) return;
            fine.Build(fineParent, "DecorFine", collide: false, KitTint, shadows: false);
            foreach (var pair in glows)
            {
                var mesh = new Mesh { name = "KitGlow", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.CombineMeshes(pair.Value.ToArray(), true, true);
                mesh.RecalculateBounds();
                var go = new GameObject("KitGlow");
                go.transform.SetParent(fineParent, false);
                go.isStatic = true;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = ArtLibrary.Get(Mat.Glow);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                ArtLibrary.Tint(r, pair.Key.body);
                ArtLibrary.SetGlow(r, pair.Key.heat);
                go.AddComponent<MergedMesh>().Mesh = mesh;
            }
            glows.Clear();
        }

        private static void Glow(Mesh mesh, Matrix4x4 m, Color body, Color heat)
        {
            if (!glows.TryGetValue((body, heat), out var list)) glows[(body, heat)] = list = new List<CombineInstance>();
            list.Add(new CombineInstance { mesh = mesh, transform = m });
        }

        private static void ReleaseTransientMeshes()
        {
            foreach (var m in transientMeshes) if (m != null) Object.Destroy(m);
            transientMeshes.Clear();
        }

        private static string Tinted(string mat, Color c) => mat + "#" + ColorUtility.ToHtmlStringRGB(c);

        private static float Snap(float v) => v < 0.2f ? Mathf.Max(0.01f, Mathf.Round(v * 100f) / 100f) : Mathf.Round(v * 20f) / 20f;

        private static Vector3 Snap(Vector3 v) => new Vector3(Snap(v.x), Snap(v.y), Snap(v.z));

        private static void Block(MeshKit.Batcher b, Vector3 at, Vector3 size, string mat, Quaternion rot) => b.AddBox(at, Snap(size), mat, rot);

        private static void Lump(MeshKit.Batcher b, Vector3 at, Vector3 size, string mat, Quaternion rot) =>
            b.Add(MeshKit.Ball(1f, 7, 5), mat, Matrix4x4.TRS(at, rot, size * 0.5f));

        private static Mesh Compose(string key, params (Mesh mesh, Vector3 pos, Vector3 euler, Vector3 scale)[] parts)
        {
            if (composed.TryGetValue(key, out var mesh) && mesh != null) return mesh;
            var combine = new CombineInstance[parts.Length];
            for (int i = 0; i < parts.Length; i++)
                combine[i] = new CombineInstance { mesh = parts[i].mesh, transform = Matrix4x4.TRS(parts[i].pos, Quaternion.Euler(parts[i].euler), parts[i].scale) };
            mesh = new Mesh { name = key };
            mesh.CombineMeshes(combine, true, true);
            mesh.RecalculateBounds();
            composed[key] = mesh;
            return mesh;
        }

        private static Mesh SkullMesh(int detail)
        {
            switch (detail)
            {
                case 0:
                    return Compose("skullTiny",
                        (MeshKit.Ball(0.36f, 6, 4), new Vector3(0f, 0.62f, -0.06f), Vector3.zero, new Vector3(0.82f, 0.8f, 1f)),
                        (MeshKit.Box(new Vector3(0.4f, 0.4f, 0.26f)), new Vector3(0f, 0.3f, 0.18f), Vector3.zero, Vector3.one));
                case 1:
                    return Compose("skullPlain",
                        (MeshKit.Ball(0.36f, 7, 5), new Vector3(0f, 0.62f, -0.06f), Vector3.zero, new Vector3(0.82f, 0.8f, 1f)),
                        (MeshKit.Box(new Vector3(0.4f, 0.3f, 0.26f)), new Vector3(0f, 0.34f, 0.18f), Vector3.zero, Vector3.one),
                        (MeshKit.Box(new Vector3(0.32f, 0.12f, 0.24f)), new Vector3(0f, 0.13f, 0.16f), Vector3.zero, Vector3.one));
                default:
                    return Compose("skullRich",
                        (MeshKit.Ball(0.36f, 10, 7), new Vector3(0f, 0.62f, -0.06f), Vector3.zero, new Vector3(0.82f, 0.8f, 1f)),
                        (MeshKit.Box(new Vector3(0.42f, 0.26f, 0.24f)), new Vector3(0f, 0.36f, 0.19f), Vector3.zero, Vector3.one),
                        (MeshKit.Box(new Vector3(0.12f, 0.1f, 0.2f)), new Vector3(0.22f, 0.42f, 0.13f), new Vector3(0f, 14f, 0f), Vector3.one),
                        (MeshKit.Box(new Vector3(0.12f, 0.1f, 0.2f)), new Vector3(-0.22f, 0.42f, 0.13f), new Vector3(0f, -14f, 0f), Vector3.one),
                        (MeshKit.Box(new Vector3(0.34f, 0.11f, 0.24f)), new Vector3(0f, 0.12f, 0.17f), new Vector3(-6f, 0f, 0f), Vector3.one),
                        (MeshKit.Box(new Vector3(0.06f, 0.24f, 0.1f)), new Vector3(0.16f, 0.21f, 0.02f), Vector3.zero, Vector3.one),
                        (MeshKit.Box(new Vector3(0.06f, 0.24f, 0.1f)), new Vector3(-0.16f, 0.21f, 0.02f), Vector3.zero, Vector3.one),
                        (MeshKit.Box(new Vector3(0.3f, 0.07f, 0.05f)), new Vector3(0f, 0.21f, 0.3f), Vector3.zero, Vector3.one));
            }
        }

        private static Mesh SkullHoles(int detail) => detail == 0
            ? Compose("skullTinyHoles",
                (MeshKit.Box(new Vector3(0.12f, 0.1f, 0.06f)), new Vector3(0.11f, 0.47f, 0.31f), Vector3.zero, Vector3.one),
                (MeshKit.Box(new Vector3(0.12f, 0.1f, 0.06f)), new Vector3(-0.11f, 0.47f, 0.31f), Vector3.zero, Vector3.one))
            : Compose("skullHoles",
                (MeshKit.Ball(0.085f, 6, 4), new Vector3(0.12f, 0.5f, 0.29f), Vector3.zero, new Vector3(1f, 0.9f, 0.62f)),
                (MeshKit.Ball(0.085f, 6, 4), new Vector3(-0.12f, 0.5f, 0.29f), Vector3.zero, new Vector3(1f, 0.9f, 0.62f)),
                (MeshKit.Box(new Vector3(0.07f, 0.1f, 0.05f)), new Vector3(0f, 0.37f, 0.31f), Vector3.zero, Vector3.one));

        private static void Skull(MeshKit.Batcher b, string bone, Vector3 at, Quaternion rot, float size, int detail = 1)
        {
            var m = Matrix4x4.TRS(at, rot, Vector3.one * size);
            b.Add(SkullMesh(detail), bone, m);
            b.Add(SkullHoles(detail), Mat.Dark, m);
        }

        private static Mesh FemurMesh => Compose("femur",
            (MeshKit.Cylinder(0.045f, 0.038f, 0.82f, 6), new Vector3(0f, 0.09f, 0f), Vector3.zero, Vector3.one),
            (MeshKit.Ball(0.08f, 6, 4), new Vector3(0.035f, 0.07f, 0f), Vector3.zero, Vector3.one),
            (MeshKit.Ball(0.07f, 6, 4), new Vector3(-0.05f, 0.06f, 0f), Vector3.zero, Vector3.one),
            (MeshKit.Ball(0.085f, 6, 4), new Vector3(-0.02f, 0.96f, 0f), Vector3.zero, Vector3.one),
            (MeshKit.Box(new Vector3(0.07f, 0.12f, 0.06f)), new Vector3(0.05f, 0.88f, 0f), new Vector3(0f, 0f, -28f), Vector3.one));

        private static Mesh LinkBoneMesh => Compose("linkBone",
            (MeshKit.Cylinder(0.2f, 0.17f, 0.8f, 5), new Vector3(0f, 0.1f, 0f), Vector3.zero, Vector3.one),
            (MeshKit.Ball(0.26f, 5, 3), new Vector3(0f, 0.08f, 0f), Vector3.zero, Vector3.one),
            (MeshKit.Ball(0.24f, 5, 3), new Vector3(0f, 0.92f, 0f), Vector3.zero, Vector3.one));

        private static void Femur(MeshKit.Batcher b, string bone, Vector3 from, Vector3 to, float roll = 0f)
        {
            var dir = to - from;
            float len = dir.magnitude;
            if (len < 0.01f) return;
            b.Add(FemurMesh, bone, Matrix4x4.TRS(from, Quaternion.FromToRotation(Vector3.up, dir / len) * Quaternion.Euler(0f, roll, 0f), Vector3.one * (len / 1.04f)));
        }

        private static void LinkBone(MeshKit.Batcher b, string bone, Vector3 from, Vector3 to)
        {
            var dir = to - from;
            float len = dir.magnitude;
            if (len < 0.01f) return;
            b.Add(LinkBoneMesh, bone, Matrix4x4.TRS(from, Quaternion.FromToRotation(Vector3.up, dir / len), Vector3.one * len));
        }

        private static Mesh CandleFlame => MeshKit.Lathe("kitFlame", new[] { new Vector2(0f, 0f), new Vector2(0.45f, 0.3f), new Vector2(0.38f, 0.75f), new Vector2(0f, 1.5f) }, 6);

        private static Mesh KitCandle => MeshKit.Lathe("kitCandle", new[]
        {
            new Vector2(0f, 0f), new Vector2(1.2f, 0f), new Vector2(1.12f, 0.08f), new Vector2(1.02f, 0.2f), new Vector2(1f, 0.7f), new Vector2(1.1f, 0.86f),
            new Vector2(1.04f, 0.97f), new Vector2(0.8f, 1f), new Vector2(0.45f, 0.94f), new Vector2(0f, 0.92f),
        }, 8, false);

        private static Mesh KitWaxPool => PropKit.Puddle(1f, 3, 1f, 12);

        private static void Candle(MeshKit.Batcher b, Vector3 at, float height, float radius = 0.035f)
        {
            b.Add(KitCandle, Wax, Matrix4x4.TRS(at, Quaternion.Euler(0f, at.x * 97f + at.z * 61f, 0f), new Vector3(radius, height, radius)));
            b.Add(KitWaxPool, Wax, Matrix4x4.TRS(at, Quaternion.Euler(0f, at.x * 53f, 0f), new Vector3(radius * 2.1f, 0.012f, radius * 2.1f)));
            b.Add(CandleFlame, Mat.Flame, Matrix4x4.TRS(at + Vector3.up * (height + 0.005f), Quaternion.identity, Vector3.one * radius * 1.5f));
        }

        private static void Festoon(MeshKit.Batcher b, string bone, Vector3 from, Vector3 to, float sag, System.Random rng, float skullSize = 0.15f)
        {
            float len = Vector3.Distance(from, to);
            int n = Mathf.Max(4, Mathf.RoundToInt(len / 0.24f));
            var flat = to - from;
            flat.y = 0f;
            var facing = flat.sqrMagnitude > 0.001f ? Vector3.Cross(Vector3.up, flat.normalized) : Vector3.forward;
            Vector3 At(int i)
            {
                float t = i / (float)n;
                return Vector3.Lerp(from, to, t) + Vector3.down * (sag * 4f * t * (1f - t));
            }
            for (int i = 0; i < n; i++) LinkBone(b, bone, At(i), At(i + 1));
            for (int i = 2; i < n - 1; i += 3)
            {
                var p = At(i);
                var look = (facing * (i % 2 == 0 ? 1f : -1f) + Vector3.down * 0.55f).normalized;
                Skull(b, bone, p + Vector3.down * (skullSize * 0.95f), Quaternion.LookRotation(look) * Quaternion.Euler(0f, 0f, (float)(rng.NextDouble() - 0.5) * 16f), skullSize, 0);
            }
        }

        private static void RibAlong(MeshKit.Batcher b, System.Func<float, Vector3> curve, int segs, Vector3 sideways, float width, float depth, string mat, System.Func<Vector3, bool> skip = null)
        {
            for (int i = 0; i < segs; i++)
            {
                var p0 = curve(i / (float)segs);
                var p1 = curve((i + 1) / (float)segs);
                var dir = p1 - p0;
                float len = dir.magnitude;
                if (len < 0.005f || skip != null && skip((p0 + p1) / 2f)) continue;
                var up = Vector3.Cross(dir, sideways).normalized;
                if (up.y < 0f) up = -up;
                Block(b, (p0 + p1) / 2f - up * (depth / 2f - 0.03f), new Vector3(width, depth, len + 0.05f), mat, Quaternion.LookRotation(dir, up));
            }
        }

        private static void WallFrame(DungeonLayout.Room room, int side, out Vector3 face, out Vector3 tangent, out Vector3 outward)
        {
            var d = DungeonLayout.Dir[side];
            outward = new Vector3(d.x, 0f, d.y);
            bool alongX = side == 0 || side == 2;
            tangent = alongX ? Vector3.right : Vector3.forward;
            face = room.Center + outward * ((alongX ? room.Size.y : room.Size.x) / 2f);
        }

        private static Vector3 Span(Vector3 tangent, float along, float height, float deep) =>
            Mathf.Abs(tangent.x) > 0.5f ? new Vector3(along, height, deep) : new Vector3(deep, height, along);

        private static bool PlainWalls(RoomFeature f)
        {
            switch (f)
            {
                case RoomFeature.Chasm: case RoomFeature.Sinkhole: case RoomFeature.Undercroft: case RoomFeature.Descent: case RoomFeature.Stairwell:
                case RoomFeature.Lavafield: case RoomFeature.Terrace: case RoomFeature.Ziggurat: case RoomFeature.Undervault: case RoomFeature.Ruin: case RoomFeature.Rampart:
                    return false;
                default:
                    return true;
            }
        }

        private static bool Vaulted(DungeonLayout.Room room)
        {
            switch (room.Feature)
            {
                case RoomFeature.Stairwell: case RoomFeature.Descent: case RoomFeature.Undervault: case RoomFeature.Ruin: case RoomFeature.Rampart:
                    return false;
            }
            return room.Height >= 4.8f;
        }

        private static float SpringFloor(DungeonLayout.Room room)
        {
            float low = DungeonLayout.CorridorHeight + 0.2f;
            if (room.Balconies.Count > 0) low = Mathf.Max(low, DungeonLayout.BalconyHeight + 2.4f);
            foreach (var (_, top) in room.Decks) low = Mathf.Max(low, top + 2.4f);
            foreach (var (_, top) in room.Raised) low = Mathf.Max(low, top + 2.4f);
            return low;
        }

        private static void AlongWalls(DungeonLayout.Room room, float yLow, float yHigh, System.Action<Vector3, Vector3, Vector3, float> run, float margin = 0f, float doorTop = DungeonLayout.CorridorHeight)
        {
            for (int side = 0; side < 4; side++)
            {
                if (room.Balconies.Contains(side)) continue;
                WallFrame(room, side, out var face, out var tangent, out var outward);
                foreach (var (a, e) in WallRuns(room, side, yLow, yHigh, margin, doorTop))
                    if (e - a > 0.3f) run(face + tangent * ((a + e) / 2f), tangent, outward, e - a);
            }
        }

        private static void CorridorWalls(Vector3 mid, Vector3 axis, Vector3 side, float length, float w, MeshKit.Batcher dressing)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                var face = mid + side * s * (w / 2f);
                var outward = side * s;
                switch (theme.Kit)
                {
                    case ThemeKit.Ossuary: CharnelRun(dressing, face, axis, outward, length); break;
                    case ThemeKit.Throne: DadoRun(dressing, face, axis, outward, length); break;
                    case ThemeKit.Cathedral: PlinthRun(dressing, face, axis, outward, length); break;
                    case ThemeKit.Abyss: SkirtRun(face, axis, outward, length); break;
                }
            }
        }

        private static bool FloorSpot(DungeonLayout.Room room, System.Random rng, float edge, out Vector3 at, float keepMiddle = 0f)
        {
            for (int tries = 0; tries < 12; tries++)
            {
                var p = room.Center + new Vector3(((float)rng.NextDouble() - 0.5f) * (room.Size.x - edge * 2f), 0f, ((float)rng.NextDouble() - 0.5f) * (room.Size.y - edge * 2f));
                if (!ClearFloor(room, p, 0f)) continue;
                if (keepMiddle > 0f && new Vector2(p.x - room.Center.x, p.z - room.Center.z).magnitude < keepMiddle) continue;
                at = p;
                return true;
            }
            at = room.Center;
            return false;
        }

        private static bool ClearFloor(DungeonLayout.Room room, Vector3 p, float pad)
        {
            if (DungeonLayout.InLowArea(room, p) || room.RaisedAt(p) > 0.05f || OnDeckOrRamp(room, p, pad)) return false;
            if (DungeonLayout.PitFloor(room.Feature) && room.Hollow.Contains(new Vector2(p.x, p.z))) return false;
            if (NearLift(room, p, 1f) || ByDoor(room, p, 3f) || DungeonLayout.Blocked(room, p, pad + 0.3f)) return false;
            foreach (var f in room.FeatureSpots) if (Vector3.Distance(f, p) < 1.6f + pad) return false;
            return Mathf.Abs(p.x - room.Center.x) < room.Size.x / 2f - pad && Mathf.Abs(p.z - room.Center.z) < room.Size.y / 2f - pad;
        }

        private static bool OnDeckOrRamp(DungeonLayout.Room room, Vector3 p, float pad)
        {
            var flat = new Vector2(p.x, p.z);
            foreach (var (r, _) in room.Decks)
                if (flat.x > r.xMin - pad && flat.x < r.xMax + pad && flat.y > r.yMin - pad && flat.y < r.yMax + pad) return true;
            return OnRamp(room, p, pad);
        }

        private static bool OnRamp(DungeonLayout.Room room, Vector3 p, float pad)
        {
            var flat = new Vector2(p.x, p.z);
            foreach (var (low, high, w) in room.Ramps)
            {
                var a = new Vector2(low.x, low.z);
                var ab = new Vector2(high.x, high.z) - a;
                float t = ab.sqrMagnitude > 0.001f ? Mathf.Clamp01(Vector2.Dot(flat - a, ab) / ab.sqrMagnitude) : 0f;
                if (Vector2.Distance(flat, a + ab * t) < w / 2f + pad) return true;
            }
            return false;
        }

        private static bool RectOpen(DungeonLayout.Room room, Vector3 centre, float hx, float hz, float pad)
        {
            foreach (var s in shaftHoles)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(s.x - centre.x) - hx), dz = Mathf.Max(0f, Mathf.Abs(s.z - centre.z) - hz);
                if (dx * dx + dz * dz < Sq(s.y + pad)) return true;
            }
            return room == liftRoom && Mathf.Abs(liftHole.x - centre.x) < hx + LiftHoleHalf + pad && Mathf.Abs(liftHole.z - centre.z) < hz + LiftHoleHalf + pad;
        }

        private static bool InLiftShaft(DungeonLayout.Room room, Vector3 p, float pad) =>
            room == liftRoom && Mathf.Abs(p.x - liftHole.x) < LiftHoleHalf + pad && Mathf.Abs(p.z - liftHole.z) < LiftHoleHalf + pad;

        private static bool ByDoor(DungeonLayout.Room room, Vector3 p, float reach)
        {
            for (int side = 0; side < 4; side++)
            {
                WallFrame(room, side, out var face, out var tangent, out _);
                if (room.Doors[side] && Vector3.Distance(face, p) < reach + DungeonLayout.CorridorWidth / 2f) return true;
                foreach (var op in room.Openings)
                    if (op.Side == side && op.Y < 0.5f && Vector3.Distance(face + tangent * op.Along, p) < reach + DungeonLayout.CorridorWidth / 2f) return true;
                var hole = room.HoleOn(side);
                if (hole != null && Vector3.Distance(face + tangent * hole.Along, p) < reach) return true;
            }
            return false;
        }

        private static void GlowLine(Vector3 from, Vector3 to, float width, Vector3 normal, Color body, Color heat)
        {
            var dir = to - from;
            float len = dir.magnitude;
            if (len < 0.01f) return;
            Glow(MeshKit.Box(Vector3.one), Matrix4x4.TRS((from + to) / 2f, Quaternion.LookRotation(dir, normal), new Vector3(width, 0.015f, len + width * 0.5f)), body, heat);
        }

        private static Vector3 Crack(Vector3 start, Vector3 heading, Vector3 normal, int steps, float stepLen, float width, Color body, Color heat, System.Random rng, float wander = 60f)
        {
            var p = start;
            var dir = Vector3.ProjectOnPlane(heading, normal).normalized;
            for (int s = 0; s < steps; s++)
            {
                dir = Quaternion.AngleAxis(((float)rng.NextDouble() - 0.5f) * wander, normal) * dir;
                float len = stepLen * (0.6f + (float)rng.NextDouble() * 0.8f);
                var next = p + dir * len;
                GlowLine(p, next, width * (1f - s / (float)(steps + 1) * 0.6f), normal, body, heat);
                p = next;
            }
            return p;
        }

        private static GameObject DriftStone(Transform lights, Vector3 at, Vector3 size, string mat, float bob, float spin, System.Random rng)
        {
            int hash = mat.IndexOf('#');
            string baseMat = hash >= 0 ? mat.Substring(0, hash) : mat;
            var go = MeshKit.Part(lights, "Drift", MeshKit.Ball(1f, 6, 4), baseMat, at, new Vector3((float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 360f, 0f), size * 0.5f);
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var tint = hash >= 0 && ColorUtility.TryParseHtmlString(mat.Substring(hash), out var own) ? own : KitTint(baseMat);
            if (tint != Color.white) ArtLibrary.Tint(r, tint);
            var d = go.AddComponent<Drift>();
            d.Bob = bob;
            d.Spin = spin;
            d.Period = 5f + (float)rng.NextDouble() * 5f;
            return go;
        }
    }
}
