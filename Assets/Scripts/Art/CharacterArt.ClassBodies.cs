using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static readonly Vector2[] BodiceProfile = { new Vector2(0.1f, 0.62f), new Vector2(0.2f, 0.565f), new Vector2(0.245f, 0.43f), new Vector2(0.238f, 0.22f), new Vector2(0.218f, 0.02f) };
        private const float BodiceDepth = 0.82f;

        private static float BodiceRadius(float y)
        {
            for (int i = 1; i < BodiceProfile.Length; i++)
                if (y >= BodiceProfile[i].y)
                    return Mathf.Lerp(BodiceProfile[i].x, BodiceProfile[i - 1].x, Mathf.InverseLerp(BodiceProfile[i].y, BodiceProfile[i - 1].y, y));
            return BodiceProfile[BodiceProfile.Length - 1].x;
        }

        private static Vector3 OnBodice(float x, float y, float lift = 0.004f)
        {
            float r = BodiceRadius(y);
            float z = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(x / r, 2f))) * r * BodiceDepth;
            return new Vector3(x, y, z + lift);
        }

        private static void Bodice(Transform torso, string name, string mat, Color tint, int folds, float foldDepth, int seed)
        {
            var c = new Cloth { Profile = BodiceProfile, Centre = 0f, Arc = 360f, Folds = folds, FoldDepth = foldDepth, Tear = 0f, Seed = seed, DepthZ = BodiceDepth, Widen = 0.05f };
            Tinted(torso, name, ClothMesh("bodice" + BeastKit.K(folds, foldDepth, seed), c, 32, 6, 0.006f), mat, tint, Vector3.zero);
        }

        private static GameObject Girdle(Transform parent, string name, float y, Vector3 radii, float width, string mat, Color tint)
        {
            return Tinted(parent, name, BeastKit.Sweep("girdle" + BeastKit.K(y, radii.x, radii.z, width), BeastKit.Ellipse(new Vector3(0f, y, 0f), new Vector3(radii.x, 0f, 0f), new Vector3(0f, 0f, radii.z), 26), BeastKit.Fill(26, 0.008f), BeastKit.Fill(26, width), 4, Vector3.up, false, true), mat, tint, Vector3.zero);
        }

        private static void Buckle(Transform parent, Vector3 at, Color metal)
        {
            Tinted(parent, "Buckle", ItemKit.Torus(0.026f, 0.0055f, 14, 4), Mat.Gold, metal, at, new Vector3(90f, 0f, 0f), new Vector3(1.15f, 1f, 1f));
            Tinted(parent, "Buckle", BeastKit.Rod(at + new Vector3(0f, 0.024f, 0.004f), at + new Vector3(0f, -0.024f, 0.004f), 0.0035f, 0.0035f, 4), Mat.Gold, metal, Vector3.zero);
        }

        private static Renderer[] ShadowFace(Transform head, Vector3 face, float r, float eyeY, float eyeZ, float eyeX, Color glow)
        {
            Tinted(head, "Face", BeastKit.Blob("shadowFace" + BeastKit.K(r), new Vector3(r, r * 1.08f, r), 12, 9, p =>
            {
                if (p.z > 0f) { p.z += 0.02f * Mathf.Exp(-p.x * p.x * 900f) * Mathf.Clamp01(1f - Mathf.Abs(p.y + 0.01f) / 0.05f); p.x *= 1f - 0.12f * Mathf.Clamp01(-p.y / r); }
                return p;
            }), Mat.Dark, new Color(0.05f, 0.05f, 0.06f), face);
            var l = Lit(head, "EyeL", BeastKit.Egg(new Vector3(0.016f, 0.01f, 0.008f), 6, 4), glow, new Vector3(-eyeX, eyeY, eyeZ));
            var rr = Lit(head, "EyeR", BeastKit.Egg(new Vector3(0.016f, 0.01f, 0.008f), 6, 4), glow, new Vector3(eyeX, eyeY, eyeZ));
            return new[] { l.GetComponent<Renderer>(), rr.GetComponent<Renderer>() };
        }

        private static void Book(Transform parent, string name, Vector3 at, Vector3 euler, Vector3 size, Color cover, Color metal)
        {
            var book = MeshKit.Pivot(parent, name, at, euler);
            Tinted(book, name, BeastKit.Block(size, 0.008f), Mat.Leather, cover, Vector3.zero);
            Tinted(book, name, BeastKit.Block(new Vector3(size.x * 0.92f, size.y * 0.92f, size.z * 0.82f), 0.002f), Mat.Cloth, new Color(0.82f, 0.76f, 0.62f), new Vector3(0.006f, 0f, 0f));
            foreach (float s in BothSides)
            {
                Tinted(book, "BookCorner", BeastKit.Block(new Vector3(0.03f, 0.03f, size.z + 0.006f), 0.003f), Mat.Gold, metal, new Vector3(size.x * 0.5f - 0.012f, s * (size.y * 0.5f - 0.012f), 0f));
                Tinted(book, "BookBand", BeastKit.Block(new Vector3(0.008f, size.y * 0.18f, size.z + 0.004f), 0.002f), Mat.Leather, cover * 0.7f, new Vector3(-size.x * 0.5f, s * size.y * 0.25f, 0f));
            }
            Tinted(book, "BookClasp", BeastKit.Block(new Vector3(0.05f, 0.03f, 0.012f), 0.003f), Mat.Gold, metal, new Vector3(size.x * 0.5f, 0f, size.z * 0.3f));
            Tinted(book, "BookSigil", BeastKit.Extrude("bookSigil", new[] { new Vector2(0f, 0.04f), new Vector2(0.028f, 0f), new Vector2(0f, -0.04f), new Vector2(-0.028f, 0f) }, 0.004f, 0.001f), Mat.Gold, metal, new Vector3(0f, 0f, size.z * 0.5f + 0.002f));
        }

        private static (Renderer eyeL, Renderer eyeR, Renderer brow) MageBody(HumanoidRig rig, Color teamColor, Color robe)
        {
            var gilt = new Color(0.72f, 0.58f, 0.3f);
            RobeSkirt(rig.Hips, "Skirt", robe, 0.38f, 0.205f, 11, 0.025f, teamColor * 0.85f);
            rig.Torso = MeshKit.Pivot(rig.Hips, "Torso", Vector3.zero);
            var t = rig.Torso;
            Bodice(t, "Robe", Mat.Cloth, robe, 9, 0.01f, 3);
            foreach (float s in BothSides)
            {
                var edge = new Vector3[8];
                for (int k = 0; k < edge.Length; k++)
                {
                    float y = 0.58f - k * 0.08f;
                    edge[k] = OnBodice(s * Mathf.Lerp(0.05f, 0.075f, k / 7f), y, 0.006f);
                }
                Tinted(t, "RobeTrim", BeastKit.Sweep("mageOrphrey" + s, edge, BeastKit.Fill(8, 0.018f), BeastKit.Fill(8, 0.005f), 4, Vector3.forward), Mat.Cloth, teamColor * 0.85f, Vector3.zero);
                for (int k = 1; k < 7; k += 2)
                    Tinted(t, "RobeRune", BeastKit.Extrude("mageRune", new[] { new Vector2(0f, 0.012f), new Vector2(0.008f, 0f), new Vector2(0f, -0.012f), new Vector2(-0.008f, 0f) }, 0.003f, 0.001f), Mat.Gold, gilt, edge[k] + new Vector3(0f, 0f, 0.004f));
            }
            Girdle(t, "Sash", 0.08f, new Vector3(0.226f, 0f, 0.192f), 0.05f, Mat.Leather, new Color(0.26f, 0.18f, 0.12f));
            Buckle(t, new Vector3(0f, 0.08f, 0.2f), gilt);
            foreach (float s in BothSides)
            {
                var tail = BeastKit.Curve(6, new Vector3(s * 0.07f, 0.06f, 0.2f), new Vector3(s * 0.09f, -0.12f, 0.24f), new Vector3(s * 0.08f, -0.32f, 0.26f));
                Tinted(t, "SashTail", BeastKit.Sweep("mageSashTail" + s, tail, BeastKit.Taper(6, 0.026f, 0.02f), BeastKit.Fill(6, 0.004f), 4, Vector3.forward), Mat.Leather, new Color(0.24f, 0.16f, 0.11f), Vector3.zero);
                Tinted(t, "SashTail", BeastKit.Egg(new Vector3(0.012f, 0.016f, 0.008f), 6, 4), Mat.Gold, gilt, tail[5] + Vector3.down * 0.01f);
            }
            Brooch(t, OnBodice(0f, 0.53f, 0.012f), new Vector3(0f, 0.3f, 1f), new Color(0.55f, 0.75f, 1f) * 0.5f, gilt);
            Book(rig.Hips, "Tome", new Vector3(0.27f, -0.08f, 0.05f), new Vector3(0f, 70f, -10f), new Vector3(0.18f, 0.23f, 0.06f), new Color(0.3f, 0.12f, 0.14f), gilt);
            Tinted(rig.Hips, "TomeClasp", BeastKit.Sweep("mageTomeChain", BeastKit.Curve(6, new Vector3(0.2f, 0.06f, 0.1f), new Vector3(0.25f, 0.02f, 0.13f), new Vector3(0.27f, 0.04f, 0.09f)), BeastKit.Fill(6, 0.004f), BeastKit.Fill(6, 0.004f), 4), Mat.Gold, gilt, Vector3.zero);

            rig.Head = MeshKit.Pivot(t, "Head", new Vector3(0f, 0.62f, 0f));
            var eyes = ShadowFace(rig.Head, new Vector3(0f, 0.14f, 0.01f), 0.125f, 0.15f, 0.125f, 0.045f, new Color(0.55f, 0.75f, 1f));
            DeepHood(rig.Head, "Hood", robe * 0.8f, new Vector3(0.19f, 0.2f, 0.205f), new Vector3(0f, 0.15f, -0.02f), 44f, 7, 0.1f);
            Tinted(rig.Head, "HoodTrim", BeastKit.Sweep("mageHoodTrim", HoodRim(new Vector3(0.19f, 0.2f, 0.205f), 44f, new Vector3(0f, 0.15f, -0.02f)), BeastKit.Fill(12, 0.012f), BeastKit.Fill(12, 0.007f), 4), Mat.Cloth, teamColor * 0.85f, Vector3.zero);
            var brow = GothicKit.Circlet(rig.Head, 0.137f, 0.19f, new Color(0.55f, 0.75f, 1f));
            GothicKit.HighCollar(t, robe * 0.5f, 0.24f);
            var cloak = robe * 0.5f;
            cloak.a = 1f;
            GothicKit.Cloak(t, cloak, 1.35f, 0.28f, teamColor * 0.8f);
            return (eyes[0], eyes[1], brow);
        }

        private static Vector3[] HoodRim(Vector3 radii, float opening, Vector3 at)
        {
            var pts = new Vector3[12];
            for (int i = 0; i < pts.Length; i++)
            {
                float v = i / (pts.Length - 1f);
                float lat = Mathf.Lerp(-42f, 88f, v < 0.5f ? v * 2f : (1f - v) * 2f);
                float lon = v < 0.5f ? opening : 360f - opening;
                pts[i] = at + BeastKit.ShellPoint(radii, lat, lon) + new Vector3(0f, 0f, 0.022f * Mathf.Clamp01((v < 0.5f ? v : 1f - v) * 3.2f));
            }
            return pts;
        }

        private static (Renderer eyeL, Renderer eyeR) ClericBody(HumanoidRig rig, Color teamColor, Color white)
        {
            var gold = new Color(0.85f, 0.65f, 0.25f);
            RobeSkirt(rig.Hips, "Vestment", white, 0.36f, 0.205f, 21, 0.015f, gold);
            rig.Torso = MeshKit.Pivot(rig.Hips, "Torso", Vector3.zero);
            var t = rig.Torso;
            Bodice(t, "Robe", Mat.Cloth, white, 8, 0.009f, 5);
            ShoulderCape(t, "Mantle", white * 0.95f, 0.42f, 9, 23);
            foreach (float s in BothSides)
            {
                var band = new Vector3[10];
                for (int k = 0; k < band.Length; k++)
                {
                    float y = 0.6f - k * 0.1f;
                    band[k] = y > 0.03f ? OnBodice(s * 0.075f, y, 0.012f) : new Vector3(s * 0.075f, y, 0.22f + 0.04f * (0.03f - y));
                }
                Tinted(t, "Stole", BeastKit.Sweep("clericStole" + s, band, BeastKit.Fill(10, 0.032f), BeastKit.Fill(10, 0.004f), 4, Vector3.forward), Mat.Cloth, teamColor, Vector3.zero);
                Tinted(t, "Stole", BeastKit.Sweep("clericStoleEdge" + s, band, BeastKit.Fill(10, 0.036f), BeastKit.Fill(10, 0.0025f), 4, Vector3.forward), Mat.Gold, gold, new Vector3(0f, 0f, -0.001f));
                Tinted(t, "StoleCross", BeastKit.Extrude("clericCross", new[] { new Vector2(-0.006f, 0.03f), new Vector2(0.006f, 0.03f), new Vector2(0.006f, 0.008f), new Vector2(0.02f, 0.008f), new Vector2(0.02f, -0.004f), new Vector2(0.006f, -0.004f), new Vector2(0.006f, -0.03f), new Vector2(-0.006f, -0.03f), new Vector2(-0.006f, -0.004f), new Vector2(-0.02f, -0.004f), new Vector2(-0.02f, 0.008f), new Vector2(-0.006f, 0.008f) }, 0.003f, 0.001f), Mat.Gold, gold, band[8] + new Vector3(0f, 0f, 0.004f));
                for (int f = 0; f < 5; f++)
                    Tinted(t, "StoleFringe", BeastKit.Rod(band[9] + new Vector3((f - 2) * 0.006f, 0f, 0f), band[9] + new Vector3((f - 2) * 0.007f, -0.05f, 0.004f), 0.0025f, 0.0015f, 3), Mat.Gold, gold, Vector3.zero);
            }
            var sun = MeshKit.Pivot(t, "Sun", OnBodice(0f, 0.38f, 0.016f), new Vector3(-8f, 0f, 0f));
            var rays = new Vector2[24];
            for (int i = 0; i < rays.Length; i++)
            {
                float a = i * Mathf.PI * 2f / rays.Length;
                float r = i % 2 == 0 ? 0.06f : 0.034f;
                rays[i] = new Vector2(Mathf.Sin(a) * r, Mathf.Cos(a) * r);
            }
            Tinted(sun, "Sun", BeastKit.Extrude("clericSunRays", rays, 0.005f, 0.0015f), Mat.Gold, gold, Vector3.zero);
            Tinted(sun, "Sun", BeastKit.Blob("clericSunBoss", new Vector3(0.026f, 0.026f, 0.01f), 14, 5), Mat.Gold, gold * 1.1f, new Vector3(0f, 0f, 0.006f));
            Tinted(sun, "Sun", ItemKit.Torus(0.03f, 0.003f, 20, 4), Mat.Gold, gold * 0.85f, new Vector3(0f, 0f, 0.004f), new Vector3(90f, 0f, 0f));
            Girdle(t, "Cincture", 0.06f, new Vector3(0.222f, 0f, 0.19f), 0.016f, Mat.Cloth, new Color(0.75f, 0.68f, 0.5f));
            var cord = BeastKit.Curve(7, new Vector3(-0.09f, 0.05f, 0.19f), new Vector3(-0.11f, -0.15f, 0.23f), new Vector3(-0.1f, -0.38f, 0.25f));
            Tinted(t, "Cincture", BeastKit.Sweep("clericCord", cord, BeastKit.Fill(7, 0.008f), BeastKit.Fill(7, 0.008f), 5), Mat.Cloth, new Color(0.75f, 0.68f, 0.5f), Vector3.zero);
            Tinted(t, "Cincture", BeastKit.Egg(new Vector3(0.014f, 0.022f, 0.014f), 7, 5), Mat.Cloth, new Color(0.72f, 0.64f, 0.46f), cord[6]);
            var beads = new Vector3[11];
            for (int i = 0; i < beads.Length; i++)
            {
                float a = (200f + i * 14f) * Mathf.Deg2Rad;
                beads[i] = OnBodice(Mathf.Cos(a) * 0.15f, 0.47f + Mathf.Sin(a) * 0.22f, 0.012f);
                MeshKit.Part(t, "Bead" + i, BeastKit.Egg(new Vector3(0.011f, 0.011f, 0.011f), 6, 4), Mat.Wood, beads[i]);
            }
            Tinted(t, "Bead", BeastKit.Sweep("clericBeadCord", beads, BeastKit.Fill(11, 0.0025f), BeastKit.Fill(11, 0.0025f), 3), Mat.Cloth, new Color(0.3f, 0.24f, 0.18f), Vector3.zero);
            Book(rig.Hips, "Book", new Vector3(-0.25f, -0.06f, 0.05f), new Vector3(0f, -70f, 8f), new Vector3(0.16f, 0.21f, 0.06f), new Color(0.42f, 0.12f, 0.1f), gold);

            var censer = MeshKit.Pivot(rig.Hips, "Censer", new Vector3(0.26f, -0.04f, 0.07f));
            ItemKit.Chain(censer, "CenserChain", Vector3.zero, new Vector3(0f, -0.26f, 0f), 0.018f, gold * 0.9f);
            Tinted(censer, "Censer", MeshKit.Lathe("censerBowl", new[] { new Vector2(0.012f, -0.42f), new Vector2(0.045f, -0.415f), new Vector2(0.07f, -0.385f), new Vector2(0.074f, -0.35f), new Vector2(0.066f, -0.335f) }, 12), Mat.Gold, gold, Vector3.zero);
            Tinted(censer, "Censer", MeshKit.Lathe("censerLid", new[] { new Vector2(0.07f, -0.335f), new Vector2(0.058f, -0.3f), new Vector2(0.03f, -0.275f), new Vector2(0.01f, -0.262f), new Vector2(0f, -0.26f) }, 12), Mat.Gold, gold * 0.9f, Vector3.zero);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                Tinted(censer, "Censer", BeastKit.Egg(new Vector3(0.009f, 0.012f, 0.006f), 5, 3), Mat.Dark, new Color(0.08f, 0.05f, 0.03f), new Vector3(Mathf.Sin(a) * 0.058f, -0.31f, Mathf.Cos(a) * 0.058f), new Vector3(-40f, i * 60f, 0f));
            }
            var ember = Lit(censer, "CenserEmber", BeastKit.Blob("censerEmber", new Vector3(0.04f, 0.014f, 0.04f), 10, 4), new Color(1f, 0.6f, 0.25f) * 0.55f, new Vector3(0f, -0.335f, 0f));
            ember.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            rig.Head = MeshKit.Pivot(t, "Head", new Vector3(0f, 0.62f, 0f));
            var eyes = ShadowFace(rig.Head, new Vector3(0f, 0.14f, 0.01f), 0.125f, 0.15f, 0.12f, 0.045f, new Color(1f, 0.85f, 0.45f));
            DeepHood(rig.Head, "Cowl", white * 0.9f, new Vector3(0.175f, 0.18f, 0.19f), new Vector3(0f, 0.14f, -0.015f), 46f, 9, 0.03f);
            var mitre = MeshKit.Pivot(rig.Head, "Mitre", new Vector3(0f, 0.25f, 0f));
            foreach (float side in BothSides)
            {
                var plate = MeshKit.Pivot(mitre, side > 0 ? "MitreFront" : "MitreBack", new Vector3(0f, 0f, side * 0.035f), new Vector3(-side * 6f, side > 0 ? 0f : 180f, 0f));
                var outline = new[] { new Vector2(-0.13f, 0f), new Vector2(0.13f, 0f), new Vector2(0.12f, 0.16f), new Vector2(0.07f, 0.3f), new Vector2(0f, 0.38f), new Vector2(-0.07f, 0.3f), new Vector2(-0.12f, 0.16f) };
                Tinted(plate, "Mitre", BeastKit.Extrude("clericMitre", outline, 0.014f, 0.004f), Mat.Cloth, white, Vector3.zero);
                Tinted(plate, "MitreBand", BeastKit.Block(new Vector3(0.03f, 0.34f, 0.006f), 0.002f), Mat.Gold, gold, new Vector3(0f, 0.18f, 0.01f));
                Tinted(plate, "MitreBand", BeastKit.Sweep("clericMitreEdge", System.Array.ConvertAll(outline, o => new Vector3(o.x, o.y, 0.008f)), BeastKit.Fill(outline.Length, 0.006f), BeastKit.Fill(outline.Length, 0.006f), 4, null, false, true), Mat.Gold, gold, Vector3.zero);
                if (side > 0) Tinted(plate, "MitreCross", BeastKit.Extrude("clericCross", new[] { new Vector2(-0.006f, 0.03f), new Vector2(0.006f, 0.03f), new Vector2(0.006f, 0.008f), new Vector2(0.02f, 0.008f), new Vector2(0.02f, -0.004f), new Vector2(0.006f, -0.004f), new Vector2(0.006f, -0.03f), new Vector2(-0.006f, -0.03f), new Vector2(-0.006f, -0.004f), new Vector2(-0.02f, -0.004f), new Vector2(-0.02f, 0.008f), new Vector2(-0.006f, 0.008f) }, 0.003f, 0.001f), Mat.Gold, gold * 1.1f, new Vector3(0f, 0.2f, 0.016f));
            }
            Tinted(mitre, "MitreBand", BeastKit.Sweep("clericMitreRim", BeastKit.Ellipse(new Vector3(0f, 0.015f, 0f), new Vector3(0.135f, 0f, 0f), new Vector3(0f, 0f, 0.06f), 20), BeastKit.Fill(20, 0.007f), BeastKit.Fill(20, 0.022f), 4, Vector3.up, false, true), Mat.Gold, gold, Vector3.zero);
            foreach (float s in BothSides)
                Tinted(mitre, "MitreLappet", BeastKit.Sweep("clericLappet" + s, BeastKit.Curve(6, new Vector3(s * 0.05f, 0.01f, -0.06f), new Vector3(s * 0.07f, -0.12f, -0.12f), new Vector3(s * 0.08f, -0.3f, -0.15f)), BeastKit.Fill(6, 0.022f), BeastKit.Fill(6, 0.003f), 4, Vector3.back), Mat.Cloth, white * 0.92f, Vector3.zero);
            GothicKit.Cloak(t, white * 0.92f, 1.25f, 0.26f, gold);
            return (eyes[0], eyes[1]);
        }

        private static void JerkinSkirt(Transform hips, string name, Color tint, int seed)
        {
            var c = new Cloth
            {
                Profile = new[] { new Vector2(0.205f, 0.06f), new Vector2(0.214f, -0.06f), new Vector2(0.232f, -0.2f), new Vector2(0.245f, -0.27f) },
                Centre = 0f, Arc = 360f, Folds = 8, FoldDepth = 0.012f, Tear = 0.03f, Seed = seed, DepthZ = 0.84f, Widen = 0.04f,
            };
            Tinted(hips, name, ClothMesh("jerkinSkirt" + seed, c, 30, 4, 0.007f), Mat.Leather, tint, Vector3.zero);
            for (int k = 0; k < 5; k++)
                Tinted(hips, name + "Slit", BeastKit.Rod(ClothPoint(c, k / 5f, 0.25f), ClothPoint(c, k / 5f, 1f), 0.004f, 0.004f, 3), Mat.Leather, tint * 0.6f, Vector3.zero);
        }

        private static (Renderer eyeL, Renderer eyeR) RogueBody(HumanoidRig rig, Color teamColor, Color leather)
        {
            var steel = new Color(0.55f, 0.56f, 0.6f);
            var brass = new Color(0.55f, 0.45f, 0.28f);
            var strapCol = new Color(0.2f, 0.15f, 0.12f);
            rig.Torso = MeshKit.Pivot(rig.Hips, "Torso", Vector3.zero);
            var t = rig.Torso;
            Bodice(t, "Jerkin", Mat.Leather, leather, 6, 0.006f, 13);
            JerkinSkirt(rig.Hips, "JerkinSkirt", leather * 0.9f, 13);
            for (int k = 0; k < 6; k++)
            {
                float y = 0.52f - k * 0.075f;
                Tinted(t, "Lacing", BeastKit.Rod(OnBodice(-0.03f, y, 0.005f), OnBodice(0.03f, y - 0.06f, 0.005f), 0.0035f, 0.0035f, 3), Mat.Cloth, new Color(0.15f, 0.12f, 0.1f), Vector3.zero);
                Tinted(t, "Lacing", BeastKit.Rod(OnBodice(0.03f, y, 0.005f), OnBodice(-0.03f, y - 0.06f, 0.005f), 0.0035f, 0.0035f, 3), Mat.Cloth, new Color(0.15f, 0.12f, 0.1f), Vector3.zero);
                foreach (float s in BothSides) Tinted(t, "Lacing", BeastKit.Egg(new Vector3(0.006f, 0.006f, 0.004f), 5, 3), Mat.Gold, brass, OnBodice(s * 0.033f, y, 0.006f));
            }
            foreach (float s in BothSides)
            {
                var seam = new Vector3[7];
                for (int k = 0; k < seam.Length; k++) seam[k] = OnBodice(s * 0.15f, 0.55f - k * 0.085f, 0.003f);
                Tinted(t, "JerkinSeam", BeastKit.Sweep("rogueSeam" + s, seam, BeastKit.Fill(7, 0.005f), BeastKit.Fill(7, 0.005f), 3), Mat.Leather, leather * 0.65f, Vector3.zero);
            }

            var band = BeastKit.Ellipse(new Vector3(0f, 0.33f, 0f), new Vector3(0.245f, -0.22f, 0f), new Vector3(0f, 0f, 0.216f), 28);
            Tinted(t, "Bandolier", BeastKit.Sweep("rogueBandolier", band, BeastKit.Fill(28, 0.007f), BeastKit.Fill(28, 0.032f), 4, Vector3.Cross(new Vector3(0.245f, -0.22f, 0f), Vector3.forward).normalized, false, true), Mat.Leather, strapCol, Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                var at = band[5 + i * 2];
                var knife = MeshKit.Pivot(t, "Knife" + i, at + new Vector3(0f, 0f, 0.012f), new Vector3(0f, 0f, 48f));
                Tinted(knife, "Knife", BeastKit.Block(new Vector3(0.03f, 0.08f, 0.012f), 0.004f), Mat.Leather, strapCol * 1.3f, new Vector3(0f, -0.02f, 0f));
                Tinted(knife, "Knife", BeastKit.Rod(new Vector3(0f, 0.02f, 0f), new Vector3(0f, 0.075f, 0f), 0.0075f, 0.0065f, 6), Mat.Leather, new Color(0.12f, 0.1f, 0.09f), Vector3.zero);
                Tinted(knife, "Knife", BeastKit.Block(new Vector3(0.036f, 0.007f, 0.012f), 0.002f), Mat.Steel, steel, new Vector3(0f, 0.022f, 0f));
                Tinted(knife, "Knife", BeastKit.Egg(new Vector3(0.009f, 0.009f, 0.009f), 6, 4), Mat.Steel, steel, new Vector3(0f, 0.08f, 0f));
            }
            Buckle(t, band[2] + new Vector3(0f, 0f, 0.01f), brass);
            Girdle(rig.Hips, "Belt", 0.03f, new Vector3(0.212f, 0f, 0.182f), 0.04f, Mat.Leather, strapCol);
            Buckle(rig.Hips, new Vector3(0f, 0.03f, 0.19f), brass);
            foreach (var (x, size) in new[] { (0.17f, 0.055f), (-0.16f, 0.045f) })
            {
                var pouch = MeshKit.Pivot(rig.Hips, "Pouch", new Vector3(x, -0.02f, 0.14f), new Vector3(0f, x * 180f, 0f));
                Tinted(pouch, "Pouch", BeastKit.Block(new Vector3(size * 1.7f, size * 1.8f, size), 0.012f), Mat.Leather, leather * 0.8f, Vector3.zero);
                Tinted(pouch, "Pouch", BeastKit.Shell("roguePouchFlap", new Vector3(size * 0.9f, size * 0.5f, size * 0.62f), 0f, 90f, -90f, 90f, 0.004f, 8, 3, 0.6f), Mat.Leather, leather * 0.7f, new Vector3(0f, size * 0.72f, 0f));
                Tinted(pouch, "Pouch", BeastKit.Egg(new Vector3(0.006f, 0.006f, 0.004f), 5, 3), Mat.Gold, brass, new Vector3(0f, size * 0.5f, size * 0.55f));
            }
            var cloak = teamColor * 0.35f;
            cloak.a = 1f;
            GothicKit.Cloak(t, cloak, 0.85f, 0.12f, null, tattered: true);

            rig.Head = MeshKit.Pivot(t, "Head", new Vector3(0f, 0.6f, 0f));
            var eyes = ShadowFace(rig.Head, new Vector3(0f, 0.13f, 0.01f), 0.115f, 0.15f, 0.11f, 0.04f, new Color(0.75f, 0.55f, 1f));
            Tinted(rig.Head, "Mask", BeastKit.Shell("rogueMask", new Vector3(0.124f, 0.13f, 0.128f), -60f, 6f, -80f, 80f, 0.006f, 14, 5), Mat.Cloth, new Color(0.3f, 0.28f, 0.26f), new Vector3(0f, 0.13f, 0.012f));
            for (int f = 0; f < 3; f++)
                Tinted(rig.Head, "Mask", BeastKit.Sweep("rogueMaskFold" + f, BeastKit.Latitude(new Vector3(0.128f, 0.134f, 0.132f), -8f - f * 16f, -60f, 60f, 9, 0f), BeastKit.Fill(9, 0.004f), BeastKit.Fill(9, 0.004f), 3), Mat.Cloth, new Color(0.24f, 0.22f, 0.2f), new Vector3(0f, 0.13f, 0.012f));
            DeepHood(rig.Head, "Hood", teamColor * 0.55f, new Vector3(0.175f, 0.185f, 0.195f), new Vector3(0f, 0.14f, -0.02f), 40f, 17, 0.09f);
            return (eyes[0], eyes[1]);
        }

        private static (Renderer eyeL, Renderer eyeR) RangerBody(HumanoidRig rig, Color teamColor, Color green, Color leather)
        {
            var brass = new Color(0.55f, 0.45f, 0.28f);
            var strapCol = new Color(0.26f, 0.18f, 0.12f);
            rig.Torso = MeshKit.Pivot(rig.Hips, "Torso", Vector3.zero);
            var t = rig.Torso;
            Bodice(t, "Jerkin", Mat.Leather, leather, 7, 0.006f, 27);
            for (int k = 0; k < 6; k++)
            {
                float y = 0.5f - k * 0.08f;
                var row = new Vector3[11];
                for (int i = 0; i < row.Length; i++) row[i] = OnBodice(Mathf.Lerp(-0.2f, 0.2f, i / 10f) * BodiceRadius(y) / 0.24f, y, 0.003f);
                Tinted(t, "Quilting", BeastKit.Sweep("rangerQuilt" + k, row, BeastKit.Fill(11, 0.006f), BeastKit.Fill(11, 0.004f), 3), Mat.Leather, leather * 0.72f, Vector3.zero);
            }
            JerkinSkirt(rig.Hips, "JerkinSkirt", green * 0.9f, 27);
            var sash = BeastKit.Ellipse(new Vector3(0f, 0.32f, 0f), new Vector3(-0.245f, -0.2f, 0f), new Vector3(0f, 0f, 0.218f), 28);
            Tinted(t, "Sash", BeastKit.Sweep("rangerSash", sash, BeastKit.Fill(28, 0.008f), BeastKit.Fill(28, 0.05f), 4, Vector3.Cross(new Vector3(-0.245f, -0.2f, 0f), Vector3.forward).normalized, false, true), Mat.Cloth, teamColor, Vector3.zero);
            Girdle(rig.Hips, "Belt", 0.03f, new Vector3(0.212f, 0f, 0.182f), 0.036f, Mat.Leather, strapCol);
            Buckle(rig.Hips, new Vector3(0f, 0.03f, 0.19f), brass);
            var horn = MeshKit.Pivot(rig.Hips, "Horn", new Vector3(-0.2f, -0.03f, 0.1f), new Vector3(0f, -30f, 80f));
            Tinted(horn, "Horn", BeastKit.Horn(0.16f, 0.026f, 40f, 0f, 3, 6, 6), Mat.Bone, new Color(0.72f, 0.64f, 0.5f), Vector3.zero, new Vector3(180f, 0f, 0f));
            Tinted(horn, "Horn", ItemKit.Torus(0.024f, 0.004f, 12, 4), Mat.Gold, brass, Vector3.zero);

            var quiver = MeshKit.Pivot(t, "Quiver", new Vector3(0.12f, 0.25f, -0.2f), new Vector3(-15f, 0f, 20f));
            var tube = new[] { new Vector3(0f, -0.28f, 0f), new Vector3(0f, -0.1f, 0f), new Vector3(0f, 0.1f, 0f), new Vector3(0f, 0.28f, 0f) };
            Tinted(quiver, "Quiver", BeastKit.Sweep("rangerQuiver", tube, new[] { 0.06f, 0.066f, 0.072f, 0.076f }, new[] { 0.05f, 0.054f, 0.058f, 0.062f }, 10), Mat.Leather, leather * 0.8f, Vector3.zero);
            foreach (float y in new[] { -0.26f, 0.0f, 0.26f })
                Tinted(quiver, "Quiver", BeastKit.Sweep("rangerQuiverRing" + y, BeastKit.Ellipse(new Vector3(0f, y, 0f), new Vector3(0.068f + y * 0.03f, 0f, 0f), new Vector3(0f, 0f, 0.056f + y * 0.025f), 14), BeastKit.Fill(14, 0.008f), BeastKit.Fill(14, 0.012f), 4, Vector3.up, false, true), Mat.Leather, strapCol, Vector3.zero);
            for (int i = 0; i < 5; i++)
            {
                var at = new Vector3((i - 2) * 0.022f, 0.28f, ((i % 2) - 0.5f) * 0.03f);
                var arrow = MeshKit.Pivot(quiver, "Fletch" + i, at, new Vector3(((i % 2) - 0.5f) * 8f, i * 40f, (i - 2) * 4f));
                Tinted(arrow, "Shaft", BeastKit.Rod(Vector3.down * 0.05f, Vector3.up * 0.14f, 0.004f, 0.004f, 4), Mat.Wood, new Color(0.55f, 0.42f, 0.28f), Vector3.zero);
                for (int v = 0; v < 3; v++)
                    Tinted(arrow, "Fletch", BeastKit.Extrude("rangerFletch", new[] { new Vector2(0f, 0f), new Vector2(0.018f, 0.02f), new Vector2(0.016f, 0.08f), new Vector2(0f, 0.09f) }, 0.0015f, 0f), Mat.Cloth, v == 0 ? teamColor : new Color(0.82f, 0.78f, 0.7f), new Vector3(0f, 0.04f, 0f), new Vector3(0f, v * 120f, 0f));
                Tinted(arrow, "Shaft", BeastKit.Egg(new Vector3(0.006f, 0.008f, 0.006f), 5, 3), Mat.Wood, new Color(0.3f, 0.22f, 0.15f), Vector3.up * 0.14f);
            }
            var strap = new[] { new Vector3(0.2f, 0.56f, -0.08f), new Vector3(0.1f, 0.62f, 0.12f), new Vector3(-0.1f, 0.42f, 0.21f), new Vector3(-0.2f, 0.18f, 0.12f), new Vector3(-0.12f, 0.06f, -0.16f) };
            Tinted(t, "QuiverStrap", BeastKit.Sweep("rangerQuiverStrap", BeastKit.Curve(9, strap[0], strap[1], strap[2], strap[3], strap[4]), BeastKit.Fill(9, 0.024f), BeastKit.Fill(9, 0.006f), 4), Mat.Leather, strapCol, Vector3.zero);
            GothicKit.Cloak(t, green * 0.85f, 1.15f, 0.2f, null, tattered: true);

            rig.Head = MeshKit.Pivot(t, "Head", new Vector3(0f, 0.6f, 0f));
            var eyes = ShadowFace(rig.Head, new Vector3(0f, 0.13f, 0.01f), 0.115f, 0.15f, 0.11f, 0.04f, new Color(0.5f, 1f, 0.5f));
            DeepHood(rig.Head, "Hood", green, new Vector3(0.175f, 0.185f, 0.195f), new Vector3(0f, 0.14f, -0.02f), 42f, 31, 0.14f);
            Tinted(rig.Head, "Liripipe", BeastKit.Sweep("rangerLiripipe", BeastKit.Curve(8, new Vector3(0f, 0.3f, -0.14f), new Vector3(0.02f, 0.24f, -0.3f), new Vector3(0.05f, 0.02f, -0.3f), new Vector3(0.06f, -0.18f, -0.26f)), BeastKit.Taper(8, 0.04f, 0.012f), BeastKit.Taper(8, 0.03f, 0.01f), 6), Mat.Cloth, green * 0.92f, Vector3.zero);
            var feather = MeshKit.Pivot(rig.Head, "Feather", new Vector3(0.15f, 0.26f, -0.06f), new Vector3(-30f, 0f, -25f));
            Tinted(feather, "Feather", BeastKit.Extrude("rangerFeather", new[] { new Vector2(0f, 0f), new Vector2(0.022f, 0.06f), new Vector2(0.026f, 0.16f), new Vector2(0.012f, 0.24f), new Vector2(0f, 0.26f), new Vector2(-0.016f, 0.18f), new Vector2(-0.018f, 0.07f) }, 0.003f, 0.001f), Mat.Cloth, teamColor, Vector3.zero);
            Tinted(feather, "Feather", BeastKit.Rod(Vector3.down * 0.03f, Vector3.up * 0.25f, 0.003f, 0.0015f, 3), Mat.Bone, new Color(0.85f, 0.8f, 0.7f), Vector3.zero);
            return (eyes[0], eyes[1]);
        }

        private static void RangerBracers(HumanoidRig rig, Color leather)
        {
            foreach (var arm in new[] { rig.ArmR, rig.ArmL })
            {
                Tinted(arm, "Bracer", BeastKit.Sweep("rangerBracer", new[] { new Vector3(0f, -0.38f, 0f), new Vector3(0f, -0.46f, 0f), new Vector3(0f, -0.54f, 0f) }, new[] { 0.092f, 0.088f, 0.082f }, new[] { 0.088f, 0.084f, 0.078f }, 9), Mat.Leather, leather * 0.7f, Vector3.zero);
                for (int k = 0; k < 3; k++)
                    Tinted(arm, "Bracer", BeastKit.Rod(new Vector3(-0.016f, -0.4f - k * 0.05f, 0.09f), new Vector3(0.016f, -0.42f - k * 0.05f, 0.088f), 0.003f, 0.003f, 3), Mat.Cloth, new Color(0.16f, 0.12f, 0.1f), Vector3.zero);
            }
        }
    }
}
