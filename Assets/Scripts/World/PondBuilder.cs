using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static class PondBuilder
    {
        private const float HalfLength = 5.4f, HalfWidth = 4.2f, LawnLength = 7.4f, LawnWidth = 5.8f;
        // As it lies in the camp, turned a quarter round by Lobby.PondTurn: what the map draws.
        public const float RadiusX = HalfWidth, RadiusZ = HalfLength, LawnX = LawnWidth, LawnZ = LawnLength;
        public const float DockHead = -0.8f, DockWidth = 1.9f, DeckTop = 0.2f, FenceScale = 1.1f, FenceHeight = 2.5f, RailHeight = 1.8f;
        private const int FenceSegments = 48, Rocks = 60;
        private const float GapDegrees = 13f, DockFoot = -HalfLength - 1.6f;

        private static readonly Color Reed = new Color(0.3f, 0.36f, 0.15f), Silt = new Color(0.05f, 0.075f, 0.08f);

        private static Mesh water;
        private static Material calm;

        private static Material CalmWater()
        {
            if (calm != null) return calm;
            calm = new Material(ArtLibrary.Get(Mat.Water)) { name = "PondWater" };
            calm.SetColor("_BaseColor", new Color(0.05f, 0.15f, 0.19f, 0.93f));
            calm.SetFloat("_BumpScale", 0.07f);
            calm.SetFloat("_DetailNormalMapScale", 0.1f);
            calm.SetFloat("_Smoothness", 0.45f);
            return calm;
        }

        private static Mesh WaterSurface()
        {
            if (water != null) return water;
            const int rim = 40;
            var verts = new Vector3[rim + 1];
            var uvs = new Vector2[rim + 1];
            var tris = new int[rim * 3];
            for (int i = 0; i < rim; i++)
            {
                float a = i * Mathf.PI * 2f / rim;
                verts[i + 1] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                uvs[i + 1] = new Vector2(verts[i + 1].x * HalfLength, verts[i + 1].z * HalfWidth) * 0.16f;
                tris[i * 3] = 0;
                tris[i * 3 + 1] = (i + 1) % rim + 1;
                tris[i * 3 + 2] = i + 1;
            }
            water = new Mesh { name = "pondWater", vertices = verts, uv = uvs, triangles = tris };
            water.RecalculateNormals();
            water.RecalculateBounds();
            return water;
        }

        private static Vector3 Ring(float degrees, float scale = 1f)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a) * HalfLength * scale, 0f, Mathf.Sin(a) * HalfWidth * scale);
        }

        private static bool InDockGap(float degrees, float margin) => Mathf.Abs(Mathf.DeltaAngle(degrees, 180f)) < margin;

        public static void Build(Transform root)
        {
            var pond = new GameObject("Pond").transform;
            pond.SetParent(root, false);
            pond.SetPositionAndRotation(Lobby.PondSpot, Lobby.PondTurn);
            var decor = new MeshKit.Batcher();
            var rng = new System.Random(41);
            float R(float lo, float hi) => lo + (float)rng.NextDouble() * (hi - lo);
            var bed = MeshKit.Part(pond, "PondBed", MeshKit.Cylinder(1f, 1f, 0.02f, 40), Mat.Dark, Vector3.up * 0.03f, default, new Vector3(HalfLength * 1.03f, 1f, HalfWidth * 1.03f));
            ArtLibrary.Tint(bed.GetComponent<Renderer>(), Silt);
            var water = MeshKit.Part(pond, "PondWater", WaterSurface(), Mat.Water, Vector3.up * Lobby.PondSurface, default, new Vector3(HalfLength, 1f, HalfWidth));
            water.GetComponent<Renderer>().sharedMaterial = CalmWater();

            BuildLawn(pond);
            BuildBank(decor, R);
            BuildReeds(decor, R);
            BuildLilies(decor, R);
            BuildDock(pond, decor);
            foreach (var (x, z) in new[] { (-6.4f, 3f), (2f, -5f), (-3f, 5f), (6.4f, -1.6f) }) CampGreen.GardenLantern(pond, decor, new Vector3(x, 0f, z));
            BuildWillow(decor, R);
            CampGreen.Bench(decor, new Vector3(BenchAt.x, 0f, BenchAt.y), Quaternion.identity);
            BuildPlants(decor, R);
            BuildSolids(pond);

            CampGreen.PointLight(pond, "PondLight", Vector3.up * 2.8f, new Color(0.55f, 0.75f, 1f), 22f, 2.3f);

            decor.Build(pond, "PondDecor", collide: false);
            pond.gameObject.AddComponent<CampPond>().Build(HalfLength, HalfWidth, Lobby.PondSurface, rng.Next());
        }

        private static void BuildLawn(Transform pond)
        {
            var rng = new System.Random(88);
            float R(float lo, float hi) => lo + (float)rng.NextDouble() * (hi - lo);
            CampGreen.Lawn(pond, "PondLawn", Vector3.up * 0.012f, LawnLength, LawnWidth, 0.09f, CampGreen.Grass, rng);
            for (int k = 0; k < 4; k++)
            {
                float a = R(0f, Mathf.PI * 2f);
                var at = new Vector3(Mathf.Cos(a) * LawnLength * 0.7f, 0.02f, Mathf.Sin(a) * LawnWidth * 0.7f);
                CampGreen.Lawn(pond, "PondMoss" + k, at, R(1.2f, 2.4f), R(1f, 2f), 0.2f, Color.Lerp(new Color(0.1f, 0.2f, 0.08f), new Color(0.2f, 0.32f, 0.12f), R(0f, 1f)), rng, 20);
            }
        }

        private static void BuildBank(MeshKit.Batcher d, System.Func<float, float, float> r)
        {
            var stone = MeshKit.Ball(0.5f, 8, 6);
            for (int i = 0; i < Rocks; i++)
            {
                float deg = i * 360f / Rocks;
                if (InDockGap(deg, GapDegrees - 4f)) continue;
                var at = Ring(deg, 1f + r(-0.03f, 0.06f));
                float w = r(0.5f, 0.95f), h = r(0.26f, 0.48f), depth = r(0.4f, 0.7f);
                var tint = Color.Lerp(new Color(0.5f, 0.49f, 0.47f), new Color(0.72f, 0.7f, 0.66f), r(0f, 1f));
                var rot = Quaternion.Euler(r(-5f, 5f), -deg - 90f + r(-25f, 25f), r(-6f, 6f));
                d.Add(stone, CampGreen.Tinted(Mat.StoneWall, tint), Matrix4x4.TRS(at + Vector3.up * (h * 0.3f), rot, new Vector3(w, h, depth)));
                if (i % 3 == 0) d.Add(stone, CampGreen.Tinted(Mat.Cloth, CampGreen.Moss), Matrix4x4.TRS(at + Vector3.up * (h * 0.62f), rot, new Vector3(w * 0.7f, h * 0.35f, depth * 0.7f)));
            }
            foreach (var (deg, scale, size) in new[] { (58f, 1.14f, 1.25f), (312f, 1.12f, 1.1f), (12f, 1.13f, 0.95f), (96f, 1.12f, 0.8f), (150f, 1.13f, 1f), (222f, 1.12f, 1.15f), (268f, 1.13f, 0.9f) })
            {
                var at = Ring(deg, scale);
                d.Add(stone, CampGreen.Tinted(Mat.StoneWall, new Color(0.5f, 0.49f, 0.47f)), Matrix4x4.TRS(at + Vector3.up * (0.3f * size), Quaternion.Euler(r(-4f, 4f), r(0f, 360f), r(-6f, 6f)), new Vector3(1.4f, 0.9f, 1.1f) * size));
                d.Add(stone, CampGreen.Tinted(Mat.Cloth, CampGreen.Moss), Matrix4x4.TRS(at + Vector3.up * (0.62f * size), Quaternion.Euler(0f, r(0f, 360f), 0f), new Vector3(0.9f, 0.3f, 0.7f) * size));
            }
            foreach (var (dx, dz) in new[] { (2.2f, 2.1f), (3.5f, 1.1f), (4.3f, -0.3f), (4.7f, -1.9f), (1.4f, -2.6f) })
            {
                var at = new Vector3(dx, Lobby.PondSurface, dz);
                d.Add(stone, CampGreen.Tinted(Mat.StoneWall, new Color(0.45f, 0.45f, 0.44f)), Matrix4x4.TRS(at + Vector3.up * 0.02f, Quaternion.Euler(0f, r(0f, 360f), 0f), new Vector3(0.7f, 0.14f, 0.6f)));
            }
        }

        private static void BuildReeds(MeshKit.Batcher d, System.Func<float, float, float> r)
        {
            var stalk = MeshKit.Cylinder(0.014f, 0.006f, 1f, 4);
            var head = MeshKit.Cylinder(0.035f, 0.03f, 0.2f, 6);
            var blade = CampGreen.Tinted(Mat.Cloth, Reed);
            var cattail = CampGreen.Tinted(Mat.Wood, new Color(0.22f, 0.13f, 0.08f));
            foreach (float deg in new[] { 14f, 38f, 62f, 84f, 112f, 134f, 150f, 214f, 238f, 262f, 286f, 310f, 334f, 352f })
            {
                var centre = Ring(deg, 1.04f);
                int count = 6 + (int)(r(0f, 5f));
                for (int k = 0; k < count; k++)
                {
                    var at = centre + new Vector3(r(-0.5f, 0.5f), 0f, r(-0.5f, 0.5f));
                    float h = r(1.1f, 2.1f);
                    var rot = Quaternion.Euler(r(-9f, 9f), 0f, r(-9f, 9f));
                    d.Add(stalk, blade, Matrix4x4.TRS(at, rot, new Vector3(1f, h, 1f)));
                    if (k % 3 == 0) d.Add(head, cattail, Matrix4x4.TRS(at + rot * Vector3.up * (h - 0.18f), rot, Vector3.one));
                }
            }
        }

        private static void BuildLilies(MeshKit.Batcher d, System.Func<float, float, float> r)
        {
            var pad = MeshKit.Cylinder(1f, 1f, 0.012f, 12);
            var flower = MeshKit.Ball(0.5f, 6, 4);
            int placed = 0;
            for (int i = 0; i < 160 && placed < 26; i++)
            {
                float a = r(0f, Mathf.PI * 2f), k = Mathf.Sqrt(r(0.05f, 0.72f));
                var at = new Vector3(Mathf.Cos(a) * HalfLength * k, Lobby.PondSurface + 0.006f, Mathf.Sin(a) * HalfWidth * k);
                if (!ClearOfPlay(at)) continue;
                float size = r(0.2f, 0.4f);
                var tint = Color.Lerp(CampGreen.Moss, new Color(0.22f, 0.4f, 0.16f), r(0f, 1f));
                d.Add(pad, CampGreen.Tinted(Mat.Cloth, tint), Matrix4x4.TRS(at, Quaternion.Euler(0f, r(0f, 360f), 0f), new Vector3(size, 1f, size * r(0.85f, 1f))));
                if (placed % 4 == 1 || placed % 7 == 3)
                {
                    d.Add(flower, CampGreen.Tinted(Mat.Cloth, new Color(0.95f, 0.78f, 0.84f)), Matrix4x4.TRS(at + Vector3.up * 0.04f, Quaternion.identity, new Vector3(0.14f, 0.1f, 0.14f)));
                    d.Add(flower, CampGreen.Tinted(Mat.Cloth, new Color(1f, 0.92f, 0.5f)), Matrix4x4.TRS(at + Vector3.up * 0.06f, Quaternion.identity, new Vector3(0.05f, 0.05f, 0.05f)));
                }
                placed++;
            }
        }

        private static bool ClearOfPlay(Vector3 at)
        {
            if (at.x < DockHead + 0.6f && Mathf.Abs(at.z) < 1.4f) return false;
            for (int slot = 0; slot < 4; slot++)
                if ((Lobby.FloatSpot(slot) - Lobby.PondPoint(at.x, at.y, at.z)).sqrMagnitude < 2f * 2f) return false;
            return true;
        }

        private static void BuildDock(Transform pond, MeshKit.Batcher d)
        {
            const float startX = DockFoot, headX = DockHead;
            float length = headX - startX, midX = (startX + headX) * 0.5f;
            const float top = DeckTop;
            var woods = new[] { new Color(0.4f, 0.3f, 0.2f), new Color(0.34f, 0.26f, 0.18f), new Color(0.46f, 0.36f, 0.25f) };

            int planks = Mathf.FloorToInt(length / 0.3f);
            for (int i = 0; i < planks; i++)
                d.AddBox(new Vector3(startX + 0.15f + i * 0.3f, top - 0.03f, ((i * 7) % 5 - 2) * 0.006f), new Vector3(0.27f, 0.06f, DockWidth), Mat.Wood, woods[i % 3]);
            foreach (float side in new[] { -1f, 1f })
            {
                d.AddBox(new Vector3(midX, top - 0.13f, side * (DockWidth * 0.5f - 0.1f)), new Vector3(length, 0.12f, 0.12f), Mat.Wood, new Color(0.28f, 0.2f, 0.13f));
                d.AddBox(new Vector3(midX, top - 0.28f, side * (DockWidth * 0.5f - 0.1f)), new Vector3(length, 0.06f, 0.1f), Mat.Wood, new Color(0.2f, 0.15f, 0.1f));
            }
            var pile = MeshKit.Cylinder(0.1f, 0.085f, 1f, 8);
            var rope = CampGreen.Tinted(Mat.Leather, new Color(0.55f, 0.46f, 0.3f));
            float prevX = float.NaN;
            for (float x = startX + 0.6f; x <= headX + 0.01f; x += 1.45f)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    float h = DeckTop + 0.65f;
                    d.Add(pile, CampGreen.Tinted(Mat.Wood, new Color(0.24f, 0.17f, 0.11f)), Matrix4x4.TRS(new Vector3(x, -0.15f, side * (DockWidth * 0.5f + 0.02f)), Quaternion.identity, new Vector3(1f, h, 1f)));
                    d.Add(MeshKit.Cylinder(0.11f, 0.11f, 0.05f, 8), CampGreen.Tinted(Mat.Wood, new Color(0.3f, 0.22f, 0.14f)), Matrix4x4.Translate(new Vector3(x, DeckTop + 0.5f, side * (DockWidth * 0.5f + 0.02f))));
                    if (!float.IsNaN(prevX))
                    {
                        float span = x - prevX;
                        d.AddBox(new Vector3((x + prevX) * 0.5f, top + 0.38f, side * (DockWidth * 0.5f + 0.02f)), new Vector3(span, 0.035f, 0.035f), rope, Quaternion.Euler(0f, 0f, -2f));
                    }
                }
                prevX = x;
            }

            var lampBase = new Vector3(headX - 0.1f, top, DockWidth * 0.5f - 0.05f);
            d.AddBox(lampBase + Vector3.up * 1.05f, new Vector3(0.1f, 2.1f, 0.1f), Mat.Wood, new Color(0.22f, 0.16f, 0.1f));
            d.AddBox(lampBase + new Vector3(0.18f, 2.0f, 0f), new Vector3(0.4f, 0.06f, 0.06f), Mat.Wood, new Color(0.22f, 0.16f, 0.1f));
            var lanternAt = lampBase + new Vector3(0.34f, 1.82f, 0f);
            CampKit.Lantern(CampKit.Into(d), lanternAt, 0.9f);
            CampKit.LanternGlass(pond, "PondLantern", lanternAt, 0.9f, new Color(1f, 0.6f, 0.25f) * 0.7f);
            CampGreen.PointLight(pond, "PondLanternLight", lanternAt + Vector3.down * 0.05f, new Color(1f, 0.7f, 0.38f), 8f, 1.7f);

            var bucket = new Vector3(headX - 0.55f, top, -DockWidth * 0.5f + 0.35f);
            CampKit.Bucket(CampKit.Into(d), bucket);
            var crate = new Vector3(headX - 1.7f, top, -DockWidth * 0.5f + 0.4f);
            Props.Crate(d, crate, 0.42f, 8f);
            // Footprints are kept in world space, and this crate was laid in the pond's.
            if (Props.Recording is { Count: > 0 } seen)
            {
                var print = seen[seen.Count - 1];
                print.At = pond.TransformPoint(print.At);
                print.Yaw += Lobby.PondTurn.eulerAngles.y;
                seen[seen.Count - 1] = print;
            }
            foreach (var (lean, yaw) in new[] { (14f, 6f), (20f, -4f) })
                d.AddBox(lampBase + new Vector3(-0.38f, 0.95f, (yaw > 0f ? 0.12f : -0.1f)), new Vector3(0.025f, 1.9f, 0.025f), Mat.Wood, new Color(0.34f, 0.24f, 0.15f), Quaternion.Euler(yaw, 0f, lean));
        }

        private static readonly Vector2 WillowAt = new Vector2(4.4f, 3.6f), BenchAt = new Vector2(-1.2f, 5.3f);

        private static void BuildWillow(MeshKit.Batcher d, System.Func<float, float, float> r)
        {
            var root = new Vector3(WillowAt.x, 0f, WillowAt.y);
            var toPond = -root;
            toPond.y = 0f;
            toPond.Normalize();
            var lean = Quaternion.FromToRotation(Vector3.up, (toPond * 0.42f + Vector3.up).normalized);
            var bark = CampGreen.Tinted(Mat.Wood, new Color(0.22f, 0.17f, 0.12f));
            d.Add(MeshKit.Cylinder(0.42f, 0.2f, 3.6f, 8), bark, Matrix4x4.TRS(root, lean, Vector3.one));
            d.Add(MeshKit.Cylinder(0.6f, 0.42f, 0.5f, 8), bark, Matrix4x4.TRS(root + Vector3.down * 0.05f, Quaternion.identity, Vector3.one));
            var top = root + lean * Vector3.up * 3.6f;
            for (int k = 0; k < 4; k++)
            {
                var out4 = Quaternion.Euler(0f, k * 90f + 20f, 0f) * toPond;
                var limb = Quaternion.FromToRotation(Vector3.up, (out4 + Vector3.up * 0.55f).normalized);
                d.Add(MeshKit.Cylinder(0.14f, 0.07f, 2.2f, 6), bark, Matrix4x4.TRS(top - Vector3.up * 0.25f, limb, Vector3.one));
            }
            var crown = top + toPond * 0.9f + Vector3.up * 1.2f;
            var ball = MeshKit.Ball(0.5f, 8, 6);
            for (int k = 0; k < 7; k++)
            {
                float a = k * 0.9f;
                var at = crown + new Vector3(Mathf.Cos(a), r(-0.1f, 0.3f), Mathf.Sin(a)) * (k == 0 ? 0f : r(1.1f, 1.9f));
                var tint = Color.Lerp(new Color(0.2f, 0.34f, 0.13f), new Color(0.3f, 0.45f, 0.18f), r(0f, 1f));
                d.Add(ball, CampGreen.Tinted(Mat.Cloth, tint), Matrix4x4.TRS(at, Quaternion.Euler(0f, r(0f, 360f), 0f), new Vector3(r(2.2f, 3f), r(1.1f, 1.5f), r(2.2f, 3f))));
            }
            var strand = MeshKit.Cylinder(0.024f, 0.006f, 1f, 4);
            for (int k = 0; k < 70; k++)
            {
                float a = r(0f, 6.28f), rho = Mathf.Sqrt(r(0.1f, 1f)) * 2.4f;
                var from = crown + new Vector3(Mathf.Cos(a) * rho, -0.35f - rho * 0.12f, Mathf.Sin(a) * rho * 0.9f);
                float bottom = r(1.7f, 2.6f);
                float len = from.y - bottom;
                if (len < 0.8f) continue;
                var tint = Color.Lerp(new Color(0.22f, 0.38f, 0.14f), new Color(0.34f, 0.5f, 0.2f), r(0f, 1f));
                var rot = Quaternion.Euler(r(-5f, 5f), 0f, r(-5f, 5f));
                d.Add(strand, CampGreen.Tinted(Mat.Cloth, tint), Matrix4x4.TRS(from - Vector3.up * len, rot, new Vector3(1f, len, 1f)));
            }
        }

        private static bool Blocked(Vector3 d)
        {
            float ex = d.x / (HalfLength * 1.22f), ez = d.z / (HalfWidth * 1.22f);
            if (ex * ex + ez * ez < 1f) return true;
            if (d.x < -0.5f && Mathf.Abs(d.z) < 1.7f) return true;
            if ((new Vector2(d.x, d.z) - WillowAt).sqrMagnitude < 1.3f * 1.3f) return true;
            if (Mathf.Abs(d.x - BenchAt.x) < 1.4f && Mathf.Abs(d.z - BenchAt.y) < 0.9f) return true;
            return false;
        }

        private static Vector3 LawnPoint(System.Func<float, float, float> r, float scale)
        {
            float a = r(0f, 6.28f), k = Mathf.Sqrt(r(0.05f, 1f)) * scale;
            return new Vector3(Mathf.Cos(a) * LawnLength * k, 0f, Mathf.Sin(a) * LawnWidth * k);
        }

        private static void BuildPlants(MeshKit.Batcher d, System.Func<float, float, float> r)
        {
            for (int i = 0; i < 280; i++)
            {
                var at = LawnPoint(r, 0.86f);
                if (!Blocked(at)) CampGreen.Tuft(d, at, r);
            }
            int patches = 0;
            for (int i = 0; i < 120 && patches < 30; i++)
            {
                var at = LawnPoint(r, 0.8f);
                if (!Blocked(at)) CampGreen.Flowers(d, at, patches++, r);
            }
            int ferns = 0;
            for (int i = 0; i < 100 && ferns < 16; i++)
            {
                float deg = r(0f, 360f);
                if (InDockGap(deg, 26f)) continue;
                CampGreen.Fern(d, Ring(deg, r(1.22f, 1.4f)), r);
                ferns++;
            }
        }

        private static void BuildSolids(Transform pond)
        {
            var solid = new GameObject("PondSolid").transform;
            solid.SetParent(pond, false);
            const float startX = DockFoot, headX = DockHead;
            Box(solid, "Deck", new Vector3((startX + headX) * 0.5f, DeckTop - 0.15f, 0f), new Vector3(headX - startX, 0.3f, DockWidth));

            const float railStart = -HalfLength * FenceScale - 0.1f;
            foreach (float side in new[] { -1f, 1f })
                Box(solid, "DockRail", new Vector3((railStart + headX) * 0.5f, DeckTop + RailHeight * 0.5f, side * (DockWidth * 0.5f + 0.05f)), new Vector3(headX - railStart, RailHeight, 0.12f));
            Box(solid, "DockEnd", new Vector3(headX + 0.08f, DeckTop + RailHeight * 0.5f, 0f), new Vector3(0.12f, RailHeight, DockWidth + 0.3f));

            Box(solid, "Bench", new Vector3(BenchAt.x, 0.5f, BenchAt.y), new Vector3(1.8f, 1f, 0.7f));
            Box(solid, "WillowTrunk", new Vector3(WillowAt.x, 1.5f, WillowAt.y), new Vector3(0.9f, 3f, 0.9f));

            for (int i = 0; i < FenceSegments; i++)
            {
                float deg = (i + 0.5f) * 360f / FenceSegments;
                if (InDockGap(deg, GapDegrees)) continue;
                float next = (i + 1.5f) * 360f / FenceSegments;
                var a = Ring(deg, FenceScale);
                var b = Ring(next, FenceScale);
                var mid = (a + b) * 0.5f;
                var along = b - a;
                var wall = Box(solid, "PondFence", mid + Vector3.up * (FenceHeight * 0.5f), new Vector3(along.magnitude + 0.1f, FenceHeight, 0.3f));
                wall.localRotation = Quaternion.LookRotation(Vector3.Cross(along, Vector3.up).normalized);
            }
        }

        private static Transform Box(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.AddComponent<BoxCollider>().size = size;
            return go.transform;
        }
    }
}
