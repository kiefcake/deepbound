using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static class PondBuilder
    {
        public const float RadiusX = 5.4f, RadiusZ = 4.2f, LawnX = 7.4f, LawnZ = 5.8f, DockWidth = 1.9f, DeckTop = 0.2f, FenceScale = 1.1f, FenceHeight = 2.5f, RailHeight = 1.8f;
        private const int FenceSegments = 48, Rocks = 60;
        private const float GapDegrees = 13f;

        private static readonly Color Reed = new Color(0.3f, 0.36f, 0.15f), Moss = new Color(0.16f, 0.3f, 0.12f), Silt = new Color(0.05f, 0.075f, 0.08f), Grass = new Color(0.21f, 0.34f, 0.14f);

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
                uvs[i + 1] = new Vector2(verts[i + 1].x * RadiusX, verts[i + 1].z * RadiusZ) * 0.16f;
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
            return Lobby.PondSpot + new Vector3(Mathf.Cos(a) * RadiusX * scale, 0f, Mathf.Sin(a) * RadiusZ * scale);
        }

        private static bool InDockGap(float degrees, float margin) => Mathf.Abs(Mathf.DeltaAngle(degrees, 180f)) < margin;

        private static string Tinted(string material, Color c) => material + "#" + ColorUtility.ToHtmlStringRGB(c);

        public static void Build(Transform root)
        {
            var pond = new GameObject("Pond").transform;
            pond.SetParent(root, false);
            var decor = new MeshKit.Batcher();
            var rng = new System.Random(41);
            float R(float lo, float hi) => lo + (float)rng.NextDouble() * (hi - lo);
            var c = Lobby.PondSpot;

            var bed = MeshKit.Part(pond, "PondBed", MeshKit.Cylinder(1f, 1f, 0.02f, 40), Mat.Dark, c + Vector3.up * 0.03f, default, new Vector3(RadiusX * 1.03f, 1f, RadiusZ * 1.03f));
            ArtLibrary.Tint(bed.GetComponent<Renderer>(), Silt);
            var water = MeshKit.Part(pond, "PondWater", WaterSurface(), Mat.Water, c + Vector3.up * Lobby.PondSurface, default, new Vector3(RadiusX, 1f, RadiusZ));
            water.GetComponent<Renderer>().sharedMaterial = CalmWater();

            BuildLawn(pond, c);
            BuildBank(decor, c, R);
            BuildReeds(decor, c, R);
            BuildLilies(decor, c, R);
            BuildDock(pond, decor);
            BuildLanterns(pond, decor);
            BuildWillow(decor, c, R);
            BuildBench(decor);
            BuildPlants(decor, c, R);
            BuildSolids(pond);

            var moon = new GameObject("PondLight").AddComponent<Light>();
            moon.transform.SetParent(pond, false);
            moon.transform.position = c + Vector3.up * 2.8f;
            moon.type = LightType.Point;
            moon.color = new Color(0.55f, 0.75f, 1f);
            moon.range = 22f;
            moon.intensity = 2.3f;
            moon.shadows = LightShadows.None;

            decor.Build(pond, "PondDecor", collide: false);
            pond.gameObject.AddComponent<CampPond>().Build(c, RadiusX, RadiusZ, Lobby.PondSurface, rng.Next());
        }

        private static void BuildLawn(Transform pond, Vector3 c)
        {
            var rng = new System.Random(88);
            var lawn = MeshKit.Part(pond, "PondLawn", LawnMesh(c, LawnX, LawnZ, 0.09f, rng, 56), Mat.Cloth, Vector3.up * 0.012f);
            ArtLibrary.Tint(lawn.GetComponent<Renderer>(), Grass);
            for (int k = 0; k < 4; k++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                var at = c + new Vector3(Mathf.Cos(a) * LawnX * 0.7f, 0f, Mathf.Sin(a) * LawnZ * 0.7f);
                var patch = MeshKit.Part(pond, "PondMoss" + k, LawnMesh(at, 1.2f + (float)rng.NextDouble() * 1.2f, 1f + (float)rng.NextDouble(), 0.2f, rng, 20), Mat.Cloth, Vector3.up * 0.02f);
                ArtLibrary.Tint(patch.GetComponent<Renderer>(), Color.Lerp(new Color(0.1f, 0.2f, 0.08f), new Color(0.2f, 0.32f, 0.12f), (float)rng.NextDouble()));
            }
        }

        private static Mesh LawnMesh(Vector3 centre, float radiusX, float radiusZ, float wobble, System.Random rng, int rim)
        {
            var verts = new Vector3[rim + 1];
            var uvs = new Vector2[rim + 1];
            var tris = new int[rim * 3];
            float phaseA = (float)rng.NextDouble() * 6.28f, phaseB = (float)rng.NextDouble() * 6.28f;
            for (int i = 0; i < rim; i++)
            {
                float a = i * Mathf.PI * 2f / rim;
                float w = 1f + wobble * Mathf.Sin(a * 3f + phaseA) + wobble * 0.6f * Mathf.Sin(a * 5f + phaseB);
                verts[i + 1] = new Vector3(Mathf.Cos(a) * radiusX * w, 0f, Mathf.Sin(a) * radiusZ * w);
                uvs[i + 1] = new Vector2(verts[i + 1].x, verts[i + 1].z) * 0.5f;
                tris[i * 3] = 0;
                tris[i * 3 + 1] = (i + 1) % rim + 1;
                tris[i * 3 + 2] = i + 1;
            }
            for (int i = 0; i < verts.Length; i++) verts[i] += centre;
            var mesh = new Mesh { name = "pondLawn", vertices = verts, uv = uvs, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void BuildBank(MeshKit.Batcher d, Vector3 c, System.Func<float, float, float> r)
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
                d.Add(stone, Tinted(Mat.StoneWall, tint), Matrix4x4.TRS(at + Vector3.up * (h * 0.3f), rot, new Vector3(w, h, depth)));
                if (i % 3 == 0) d.Add(stone, Tinted(Mat.Cloth, Moss), Matrix4x4.TRS(at + Vector3.up * (h * 0.62f), rot, new Vector3(w * 0.7f, h * 0.35f, depth * 0.7f)));
            }
            foreach (var (deg, scale, size) in new[] { (58f, 1.14f, 1.25f), (312f, 1.12f, 1.1f), (12f, 1.13f, 0.95f), (96f, 1.12f, 0.8f), (150f, 1.13f, 1f), (222f, 1.12f, 1.15f), (268f, 1.13f, 0.9f) })
            {
                var at = Ring(deg, scale);
                d.Add(stone, Tinted(Mat.StoneWall, new Color(0.5f, 0.49f, 0.47f)), Matrix4x4.TRS(at + Vector3.up * (0.3f * size), Quaternion.Euler(r(-4f, 4f), r(0f, 360f), r(-6f, 6f)), new Vector3(1.4f, 0.9f, 1.1f) * size));
                d.Add(stone, Tinted(Mat.Cloth, Moss), Matrix4x4.TRS(at + Vector3.up * (0.62f * size), Quaternion.Euler(0f, r(0f, 360f), 0f), new Vector3(0.9f, 0.3f, 0.7f) * size));
            }
            foreach (var (dx, dz) in new[] { (2.2f, 2.1f), (3.5f, 1.1f), (4.3f, -0.3f), (4.7f, -1.9f), (1.4f, -2.6f) })
            {
                var at = c + new Vector3(dx, Lobby.PondSurface, dz);
                d.Add(stone, Tinted(Mat.StoneWall, new Color(0.45f, 0.45f, 0.44f)), Matrix4x4.TRS(at + Vector3.up * 0.02f, Quaternion.Euler(0f, r(0f, 360f), 0f), new Vector3(0.7f, 0.14f, 0.6f)));
            }
        }

        private static void BuildReeds(MeshKit.Batcher d, Vector3 c, System.Func<float, float, float> r)
        {
            var stalk = MeshKit.Cylinder(0.014f, 0.006f, 1f, 4);
            var head = MeshKit.Cylinder(0.035f, 0.03f, 0.2f, 6);
            var blade = Tinted(Mat.Cloth, Reed);
            var cattail = Tinted(Mat.Wood, new Color(0.22f, 0.13f, 0.08f));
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

        private static void BuildLilies(MeshKit.Batcher d, Vector3 c, System.Func<float, float, float> r)
        {
            var pad = MeshKit.Cylinder(1f, 1f, 0.012f, 12);
            var flower = MeshKit.Ball(0.5f, 6, 4);
            int placed = 0;
            for (int i = 0; i < 160 && placed < 26; i++)
            {
                float a = r(0f, Mathf.PI * 2f), k = Mathf.Sqrt(r(0.05f, 0.72f));
                var at = c + new Vector3(Mathf.Cos(a) * RadiusX * k, Lobby.PondSurface + 0.006f, Mathf.Sin(a) * RadiusZ * k);
                if (ClearOfPlay(at, c) == false) continue;
                float size = r(0.2f, 0.4f);
                var tint = Color.Lerp(Moss, new Color(0.22f, 0.4f, 0.16f), r(0f, 1f));
                d.Add(pad, Tinted(Mat.Cloth, tint), Matrix4x4.TRS(at, Quaternion.Euler(0f, r(0f, 360f), 0f), new Vector3(size, 1f, size * r(0.85f, 1f))));
                if (placed % 4 == 1 || placed % 7 == 3)
                {
                    d.Add(flower, Tinted(Mat.Cloth, new Color(0.95f, 0.78f, 0.84f)), Matrix4x4.TRS(at + Vector3.up * 0.04f, Quaternion.identity, new Vector3(0.14f, 0.1f, 0.14f)));
                    d.Add(flower, Tinted(Mat.Cloth, new Color(1f, 0.92f, 0.5f)), Matrix4x4.TRS(at + Vector3.up * 0.06f, Quaternion.identity, new Vector3(0.05f, 0.05f, 0.05f)));
                }
                placed++;
            }
        }

        private static bool ClearOfPlay(Vector3 at, Vector3 c)
        {
            if (at.x < Lobby.DockSpot.x + 0.6f && Mathf.Abs(at.z - c.z) < 1.4f) return false;
            for (int slot = 0; slot < 4; slot++)
                if ((Lobby.FloatSpot(slot) - at).sqrMagnitude < 2f * 2f) return false;
            return true;
        }

        private static void BuildDock(Transform pond, MeshKit.Batcher d)
        {
            float startX = Lobby.PondSpot.x - RadiusX - 1.6f, headX = Lobby.DockSpot.x;
            float length = headX - startX, midX = (startX + headX) * 0.5f;
            float z = Lobby.PondSpot.z, y = Lobby.PondSpot.y, top = y + DeckTop;
            var woods = new[] { new Color(0.4f, 0.3f, 0.2f), new Color(0.34f, 0.26f, 0.18f), new Color(0.46f, 0.36f, 0.25f) };

            int planks = Mathf.FloorToInt(length / 0.3f);
            for (int i = 0; i < planks; i++)
                d.AddBox(new Vector3(startX + 0.15f + i * 0.3f, top - 0.03f, z + ((i * 7) % 5 - 2) * 0.006f), new Vector3(0.27f, 0.06f, DockWidth), Mat.Wood, woods[i % 3]);
            foreach (float side in new[] { -1f, 1f })
            {
                d.AddBox(new Vector3(midX, top - 0.13f, z + side * (DockWidth * 0.5f - 0.1f)), new Vector3(length, 0.12f, 0.12f), Mat.Wood, new Color(0.28f, 0.2f, 0.13f));
                d.AddBox(new Vector3(midX, top - 0.28f, z + side * (DockWidth * 0.5f - 0.1f)), new Vector3(length, 0.06f, 0.1f), Mat.Wood, new Color(0.2f, 0.15f, 0.1f));
            }
            var pile = MeshKit.Cylinder(0.1f, 0.085f, 1f, 8);
            var rope = Tinted(Mat.Leather, new Color(0.55f, 0.46f, 0.3f));
            float prevX = float.NaN;
            for (float x = startX + 0.6f; x <= headX + 0.01f; x += 1.45f)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    float h = DeckTop + 0.65f;
                    d.Add(pile, Tinted(Mat.Wood, new Color(0.24f, 0.17f, 0.11f)), Matrix4x4.TRS(new Vector3(x, y - 0.15f, z + side * (DockWidth * 0.5f + 0.02f)), Quaternion.identity, new Vector3(1f, h, 1f)));
                    d.Add(MeshKit.Cylinder(0.11f, 0.11f, 0.05f, 8), Tinted(Mat.Wood, new Color(0.3f, 0.22f, 0.14f)), Matrix4x4.Translate(new Vector3(x, y + DeckTop + 0.5f, z + side * (DockWidth * 0.5f + 0.02f))));
                    if (!float.IsNaN(prevX))
                    {
                        float span = x - prevX;
                        d.AddBox(new Vector3((x + prevX) * 0.5f, top + 0.38f, z + side * (DockWidth * 0.5f + 0.02f)), new Vector3(span, 0.035f, 0.035f), rope, Quaternion.Euler(0f, 0f, -2f));
                    }
                }
                prevX = x;
            }

            var lampBase = new Vector3(headX - 0.1f, top, z + DockWidth * 0.5f - 0.05f);
            d.AddBox(lampBase + Vector3.up * 1.05f, new Vector3(0.1f, 2.1f, 0.1f), Mat.Wood, new Color(0.22f, 0.16f, 0.1f));
            d.AddBox(lampBase + new Vector3(0.18f, 2.0f, 0f), new Vector3(0.4f, 0.06f, 0.06f), Mat.Wood, new Color(0.22f, 0.16f, 0.1f));
            var lanternAt = lampBase + new Vector3(0.34f, 1.82f, 0f);
            d.AddBox(lanternAt + Vector3.up * 0.2f, new Vector3(0.2f, 0.04f, 0.2f), Mat.Steel);
            d.AddBox(lanternAt + Vector3.down * 0.17f, new Vector3(0.18f, 0.03f, 0.18f), Mat.Steel);
            var pane = MeshKit.Part(pond, "PondLantern", MeshKit.Box(new Vector3(0.14f, 0.28f, 0.14f)), Mat.Glow, lanternAt);
            pane.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ArtLibrary.SetGlow(pane.GetComponent<Renderer>(), new Color(1f, 0.6f, 0.25f) * 0.55f);
            var glow = new GameObject("PondLanternLight").AddComponent<Light>();
            glow.transform.SetParent(pond, false);
            glow.transform.position = lanternAt + Vector3.down * 0.05f;
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.7f, 0.38f);
            glow.range = 8f;
            glow.intensity = 1.7f;
            glow.shadows = LightShadows.None;

            var bucket = new Vector3(headX - 0.55f, top, z - DockWidth * 0.5f + 0.35f);
            d.Add(MeshKit.Cylinder(0.2f, 0.16f, 0.32f, 10), Tinted(Mat.Wood, new Color(0.32f, 0.22f, 0.14f)), Matrix4x4.Translate(bucket));
            d.Add(MeshKit.Cylinder(0.17f, 0.17f, 0.02f, 10), Tinted(Mat.Water, new Color(0.14f, 0.34f, 0.4f)), Matrix4x4.Translate(bucket + Vector3.up * 0.27f));
            d.AddBox(bucket + new Vector3(0f, 0.2f, -0.25f), new Vector3(0.05f, 0.05f, 0.25f), Mat.Steel);
            var crate = new Vector3(headX - 1.7f, top, z - DockWidth * 0.5f + 0.4f);
            d.AddBox(crate + Vector3.up * 0.17f, new Vector3(0.6f, 0.34f, 0.42f), Mat.Wood, new Color(0.36f, 0.26f, 0.17f), Quaternion.Euler(0f, 8f, 0f));
            d.AddBox(crate + new Vector3(0.05f, 0.36f, 0f), new Vector3(0.5f, 0.04f, 0.34f), Mat.Cloth, new Color(0.5f, 0.42f, 0.3f), Quaternion.Euler(0f, 8f, 0f));
            foreach (var (lean, yaw) in new[] { (14f, 6f), (20f, -4f) })
                d.AddBox(lampBase + new Vector3(-0.38f, 0.95f, (yaw > 0f ? 0.12f : -0.1f)), new Vector3(0.025f, 1.9f, 0.025f), Mat.Wood, new Color(0.34f, 0.24f, 0.15f), Quaternion.Euler(yaw, 0f, lean));
        }

        private static readonly Vector2 WillowAt = new Vector2(4.4f, 3.6f), BenchAt = new Vector2(-1.2f, 5.3f);

        private static void BuildWillow(MeshKit.Batcher d, Vector3 c, System.Func<float, float, float> r)
        {
            var root = c + new Vector3(WillowAt.x, 0f, WillowAt.y);
            var toPond = c - root;
            toPond.y = 0f;
            toPond.Normalize();
            var lean = Quaternion.FromToRotation(Vector3.up, (toPond * 0.42f + Vector3.up).normalized);
            var bark = Tinted(Mat.Wood, new Color(0.22f, 0.17f, 0.12f));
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
                d.Add(ball, Tinted(Mat.Cloth, tint), Matrix4x4.TRS(at, Quaternion.Euler(0f, r(0f, 360f), 0f), new Vector3(r(2.2f, 3f), r(1.1f, 1.5f), r(2.2f, 3f))));
            }
            var strand = MeshKit.Cylinder(0.024f, 0.006f, 1f, 4);
            for (int k = 0; k < 70; k++)
            {
                float a = r(0f, 6.28f), rho = Mathf.Sqrt(r(0.1f, 1f)) * 2.4f;
                var from = crown + new Vector3(Mathf.Cos(a) * rho, -0.35f - rho * 0.12f, Mathf.Sin(a) * rho * 0.9f);
                float bottom = c.y + r(1.7f, 2.6f);
                float len = from.y - bottom;
                if (len < 0.8f) continue;
                var tint = Color.Lerp(new Color(0.22f, 0.38f, 0.14f), new Color(0.34f, 0.5f, 0.2f), r(0f, 1f));
                var rot = Quaternion.Euler(r(-5f, 5f), 0f, r(-5f, 5f));
                d.Add(strand, Tinted(Mat.Cloth, tint), Matrix4x4.TRS(from - Vector3.up * len, rot, new Vector3(1f, len, 1f)));
            }
        }

        private static void BuildLanterns(Transform pond, MeshKit.Batcher d)
        {
            foreach (var off in new[] { new Vector2(-6.4f, 3f), new Vector2(2f, -5f), new Vector2(-3f, 5f), new Vector2(6.4f, -1.6f) })
            {
                var at = Lobby.PondSpot + new Vector3(off.x, 0f, off.y);
                d.Add(MeshKit.Cylinder(0.16f, 0.12f, 1.2f, 8), Tinted(Mat.StoneWall, new Color(0.6f, 0.58f, 0.54f)), Matrix4x4.Translate(at));
                d.AddBox(at + Vector3.up * 1.28f, new Vector3(0.3f, 0.06f, 0.3f), Mat.StoneWall);
                var pane = MeshKit.Part(pond, "GardenLantern", MeshKit.Box(new Vector3(0.18f, 0.24f, 0.18f)), Mat.Glow, at + Vector3.up * 1.43f);
                pane.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ArtLibrary.SetGlow(pane.GetComponent<Renderer>(), new Color(1f, 0.62f, 0.28f) * 0.55f);
                d.AddBox(at + Vector3.up * 1.6f, new Vector3(0.28f, 0.05f, 0.28f), Mat.StoneWall);
                var glow = new GameObject("GardenLanternLight").AddComponent<Light>();
                glow.transform.SetParent(pond, false);
                glow.transform.position = at + Vector3.up * 1.4f;
                glow.type = LightType.Point;
                glow.color = new Color(1f, 0.7f, 0.4f);
                glow.range = 8f;
                glow.intensity = 1.5f;
                glow.shadows = LightShadows.None;
            }
        }

        private static void BuildBench(MeshKit.Batcher d)
        {
            var at = Lobby.PondSpot + new Vector3(BenchAt.x, 0f, BenchAt.y);
            var wood = new Color(0.36f, 0.27f, 0.19f);
            d.AddBox(at + Vector3.up * 0.46f, new Vector3(1.8f, 0.07f, 0.5f), Mat.Wood, wood);
            d.AddBox(at + new Vector3(0f, 0.9f, 0.23f), new Vector3(1.8f, 0.4f, 0.06f), Mat.Wood, wood * 0.9f);
            d.AddBox(at + new Vector3(0f, 0.62f, 0.23f), new Vector3(1.8f, 0.2f, 0.05f), Mat.Wood, wood * 0.85f);
            foreach (float sx in new[] { -0.8f, 0.8f })
            {
                d.AddBox(at + new Vector3(sx, 0.22f, -0.15f), new Vector3(0.08f, 0.44f, 0.08f), Mat.Wood, wood * 0.7f);
                d.AddBox(at + new Vector3(sx, 0.4f, 0.23f), new Vector3(0.08f, 0.8f, 0.08f), Mat.Wood, wood * 0.7f);
                d.AddBox(at + new Vector3(sx, 0.56f, 0.05f), new Vector3(0.07f, 0.07f, 0.5f), Mat.Wood, wood * 0.7f);
            }
        }

        private static bool Blocked(Vector3 at, Vector3 c)
        {
            var d = at - c;
            float ex = d.x / (RadiusX * 1.22f), ez = d.z / (RadiusZ * 1.22f);
            if (ex * ex + ez * ez < 1f) return true;
            if (d.x < -0.5f && Mathf.Abs(d.z) < 1.7f) return true;
            if ((new Vector2(d.x, d.z) - WillowAt).sqrMagnitude < 1.3f * 1.3f) return true;
            if (Mathf.Abs(d.x - BenchAt.x) < 1.4f && Mathf.Abs(d.z - BenchAt.y) < 0.9f) return true;
            return false;
        }

        private static Vector3 LawnPoint(System.Func<float, float, float> r, float scale)
        {
            float a = r(0f, 6.28f), k = Mathf.Sqrt(r(0.05f, 1f)) * scale;
            return Lobby.PondSpot + new Vector3(Mathf.Cos(a) * LawnX * k, 0f, Mathf.Sin(a) * LawnZ * k);
        }

        private static void BuildPlants(MeshKit.Batcher d, Vector3 c, System.Func<float, float, float> r)
        {
            var tuft = MeshKit.Cylinder(0.026f, 0.002f, 1f, 4);
            for (int i = 0; i < 280; i++)
            {
                var at = LawnPoint(r, 0.86f);
                if (Blocked(at, c)) continue;
                float h = r(0.16f, 0.34f);
                var tint = Color.Lerp(new Color(0.18f, 0.32f, 0.1f), new Color(0.32f, 0.44f, 0.16f), r(0f, 1f));
                d.Add(tuft, Tinted(Mat.Cloth, tint), Matrix4x4.TRS(at, Quaternion.Euler(r(-14f, 14f), r(0f, 360f), r(-14f, 14f)), new Vector3(1f, h, 1f)));
            }
            var stem = MeshKit.Cylinder(0.008f, 0.006f, 1f, 4);
            var head = MeshKit.Ball(0.5f, 6, 4);
            var colours = new[] { new Color(0.95f, 0.94f, 0.88f), new Color(0.7f, 0.58f, 0.92f), new Color(0.96f, 0.62f, 0.72f), new Color(0.96f, 0.84f, 0.32f) };
            int patches = 0;
            for (int i = 0; i < 120 && patches < 30; i++)
            {
                var at = LawnPoint(r, 0.8f);
                if (Blocked(at, c)) continue;
                var flower = colours[patches % colours.Length];
                int n = 4 + (int)r(0f, 4f);
                for (int k = 0; k < n; k++)
                {
                    var p = at + new Vector3(r(-0.45f, 0.45f), 0f, r(-0.45f, 0.45f));
                    float h = r(0.22f, 0.46f);
                    var rot = Quaternion.Euler(r(-8f, 8f), 0f, r(-8f, 8f));
                    d.Add(stem, Tinted(Mat.Cloth, new Color(0.22f, 0.36f, 0.14f)), Matrix4x4.TRS(p, rot, new Vector3(1f, h, 1f)));
                    float hs = r(0.07f, 0.11f);
                    d.Add(head, Tinted(Mat.Cloth, flower), Matrix4x4.TRS(p + rot * Vector3.up * h, Quaternion.identity, new Vector3(hs, hs * 0.7f, hs)));
                }
                patches++;
            }
            var frond = MeshKit.Box(new Vector3(0.07f, 0.012f, 0.6f));
            int ferns = 0;
            for (int i = 0; i < 100 && ferns < 16; i++)
            {
                float deg = r(0f, 360f);
                if (InDockGap(deg, 26f)) continue;
                var at = Ring(deg, r(1.22f, 1.4f));
                if (Blocked(at, c) && (at - c).sqrMagnitude < 4f) continue;
                for (int k = 0; k < 7; k++)
                {
                    var rot = Quaternion.Euler(0f, k * 51f + r(-12f, 12f), 0f) * Quaternion.Euler(-34f, 0f, 0f);
                    d.Add(frond, Tinted(Mat.Cloth, Color.Lerp(new Color(0.12f, 0.28f, 0.1f), new Color(0.22f, 0.4f, 0.14f), r(0f, 1f))), Matrix4x4.TRS(at + Vector3.up * 0.14f + rot * Vector3.forward * 0.26f, rot, Vector3.one));
                }
                ferns++;
            }
        }

        private static void BuildSolids(Transform pond)
        {
            var solid = new GameObject("PondSolid").transform;
            solid.SetParent(pond, false);
            var c = Lobby.PondSpot;
            float startX = c.x - RadiusX - 1.6f, headX = Lobby.DockSpot.x, z = c.z;
            Box(solid, "Deck", new Vector3((startX + headX) * 0.5f, c.y + DeckTop - 0.15f, z), new Vector3(headX - startX, 0.3f, DockWidth));

            float railStart = c.x - RadiusX * FenceScale - 0.1f;
            foreach (float side in new[] { -1f, 1f })
                Box(solid, "DockRail", new Vector3((railStart + headX) * 0.5f, c.y + DeckTop + RailHeight * 0.5f, z + side * (DockWidth * 0.5f + 0.05f)), new Vector3(headX - railStart, RailHeight, 0.12f));
            Box(solid, "DockEnd", new Vector3(headX + 0.08f, c.y + DeckTop + RailHeight * 0.5f, z), new Vector3(0.12f, RailHeight, DockWidth + 0.3f));

            Box(solid, "Bench", c + new Vector3(BenchAt.x, 0.5f, BenchAt.y), new Vector3(1.8f, 1f, 0.7f));
            Box(solid, "WillowTrunk", c + new Vector3(WillowAt.x, 1.5f, WillowAt.y), new Vector3(0.9f, 3f, 0.9f));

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
                wall.rotation = Quaternion.LookRotation(Vector3.Cross(along, Vector3.up).normalized);
            }
        }

        private static Transform Box(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.AddComponent<BoxCollider>().size = size;
            return go.transform;
        }
    }
}
