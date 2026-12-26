using System.Collections.Generic;
using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class Props
    {
        private static readonly Color FolkBoots = new Color(0.17f, 0.11f, 0.07f), FolkTrousers = new Color(0.2f, 0.17f, 0.14f);
        private static readonly Color FolkBrass = new Color(0.72f, 0.56f, 0.3f), FolkIron = new Color(0.42f, 0.42f, 0.45f);
        private const float SkullBack = 1.04f;
        private static readonly Vector3 FolkHeadAt = new Vector3(0f, 1.63f, 0.02f), FolkHeadR = new Vector3(0.118f, 0.14f, 0.13f);

        public static Transform Townsfolk(Transform parent, Vector3 floor, Vector3 lookAt, Folk folk)
        {
            var root = new GameObject(folk.ToString()).transform;
            root.SetParent(parent, false);
            root.position = floor;
            var facing = lookAt - floor;
            facing.y = 0f;
            if (facing.sqrMagnitude > 0.01f) root.rotation = Quaternion.LookRotation(facing);
            var skin = new Color(0.78f, 0.62f, 0.5f);
            Color coat = folk == Folk.Smith ? new Color(0.35f, 0.28f, 0.22f) : folk == Folk.Priest ? new Color(0.42f, 0.42f, 0.45f)
                : folk == Folk.Tailor ? new Color(0.42f, 0.14f, 0.4f) : folk == Folk.Sergeant ? new Color(0.38f, 0.22f, 0.16f)
                : folk == Folk.Runewright ? new Color(0.14f, 0.2f, 0.3f) : folk == Folk.Barkeep ? new Color(0.36f, 0.16f, 0.12f)
                : folk == Folk.Lutist ? new Color(0.2f, 0.32f, 0.2f) : folk == Folk.Fiddler ? new Color(0.45f, 0.32f, 0.12f)
                : folk == Folk.Drummer ? new Color(0.22f, 0.2f, 0.32f) : folk == Folk.Drinker ? new Color(0.3f, 0.26f, 0.2f) : new Color(0.12f, 0.12f, 0.16f);
            float bulk = folk == Folk.Smith || folk == Folk.Sergeant ? 1.2f : 1f;
            var hair = FolkHair(folk);
            FolkFigure(root, folk, coat, skin, hair, bulk);
            foreach (float s in new[] { -1f, 1f })
            {
                var (sh, el, wr) = FolkPose(folk, s, bulk);
                FolkArm(root, s, sh, el, wr, bulk, coat * 0.9f, skin, folk == Folk.Priest);
            }
            FolkGarb(root, folk, coat, hair, bulk);
            float neckY = 1.52f;
            if (folk == Folk.Priest)
            {
                const float kneel = 0.42f;
                foreach (Transform c in root) c.localPosition += Vector3.down * kneel;
                neckY -= kneel;
                FolkKneel(root, coat);
            }
            var idle = FolkIdle.Attach(root, neckY, "Head", "Eye", "Beard", "Tonsure", "Hair", "HairCap", "Brim", "Hat", "Kerchief", "Cap", "Feather",
                "EyeWhite", "Pupil", "Glint", "Cheek", "Brow", "Nose", "Mouth", "Ear", "Jaw", "Helm", "HelmBrim", "Moustache", "Circlet", "CircletStone");
            if (folk == Folk.Priest) { idle.RestPitch = 26f; idle.Prays = true; idle.PrayAt = root.TransformPoint(new Vector3(0f, 1.2f - 0.42f, 0.32f)); idle.IncenseAt = root.TransformPoint(new Vector3(0.55f, 0.25f, 0.3f)); }

            (idle.Who, idle.DisplayName, idle.Trade, idle.Work) = folk switch
            {
                Folk.Smith => ((FolkId?)FolkId.Hobb, "Hobb Ironside", "Smith", FolkIdle.WorkKind.Hammer),
                Folk.Priest => (FolkId.Aldric, "Brother Aldric", "Shrine", FolkIdle.WorkKind.None),
                Folk.Tailor => (FolkId.Vey, "Mistress Vey", "Tailor", FolkIdle.WorkKind.Sew),
                Folk.Driver => (FolkId.Corwin, "Corwin", "Carriage driver", FolkIdle.WorkKind.None),
                Folk.Sergeant => (FolkId.Brann, "Sergeant Brann", "Drillmaster", FolkIdle.WorkKind.Drill),
                Folk.Runewright => (FolkId.Ysolde, "Ysolde", "Runewright", FolkIdle.WorkKind.Trace),
                Folk.Barkeep => (FolkId.Marta, "Marta", "Alewife", FolkIdle.WorkKind.Wipe),
                Folk.Lutist => (null, "Pell", "Minstrel", FolkIdle.WorkKind.None),
                Folk.Fiddler => (null, "Old Garrow", "Minstrel", FolkIdle.WorkKind.None),
                Folk.Drummer => (null, "Tam", "Minstrel", FolkIdle.WorkKind.None),
                Folk.Drinker => (null, TavernRegular.Name, "Regular", FolkIdle.WorkKind.Drink),
                _ => (null, folk.ToString(), "", FolkIdle.WorkKind.None),
            };
            idle.TurnsBody = folk != Folk.Priest && folk != Folk.Driver && folk != Folk.Lutist && folk != Folk.Fiddler && folk != Folk.Drummer;
            if (idle.Work != FolkIdle.WorkKind.None)
            {
                idle.ArmR = GroupArm(root, 1f, bulk, "Haft", "HammerHead", "PracticeSword", "SwordGuard", "PalmRune", "Bracer", "Tankard");
                idle.ArmL = GroupArm(root, -1f, bulk, "PalmRune", "Bracer", "Pincushion");
                var striker = idle.ArmR.Find("HammerHead");
                // Merging deletes the hammer head itself, so the sparks fly from an empty pivot left in its place.
                if (striker != null) idle.Striker = MeshKit.Pivot(idle.ArmR, "Striker", striker.localPosition);
            }
            MeshKit.MergeParts(root);
            return root;
        }

        private static (Vector3 sh, Vector3 el, Vector3 wr) FolkPose(Folk folk, float s, float bulk)
        {
            bool right = s > 0f;
            switch (folk)
            {
                case Folk.Priest:
                    return (new Vector3(s * 0.27f, 1.3f, 0f), new Vector3(s * 0.22f, 1.02f, 0.17f), new Vector3(s * 0.035f, 1.14f, 0.28f));
                case Folk.Lutist:
                    return right ? (new Vector3(0.27f, 1.39f, 0f), new Vector3(0.33f, 1.12f, 0.1f), new Vector3(0.14f, 1.0f, 0.34f))
                        : (new Vector3(-0.27f, 1.39f, 0f), new Vector3(-0.36f, 1.13f, 0.12f), new Vector3(-0.2f, 1.36f, 0.26f));
                case Folk.Fiddler:
                    return right ? (new Vector3(0.27f, 1.39f, 0f), new Vector3(0.38f, 1.14f, 0.12f), new Vector3(0.31f, 1.37f, 0.31f))
                        : (new Vector3(-0.27f, 1.39f, 0f), new Vector3(-0.3f, 1.26f, 0.26f), new Vector3(-0.36f, 1.5f, 0.4f));
                case Folk.Drummer:
                    return right ? (new Vector3(0.27f, 1.39f, 0f), new Vector3(0.33f, 1.1f, 0.12f), new Vector3(0.31f, 1.03f, 0.37f))
                        : (new Vector3(-0.27f, 1.39f, 0f), new Vector3(-0.33f, 1.12f, 0.05f), new Vector3(-0.38f, 1.2f, 0.25f));
                default:
                    return (new Vector3(s * 0.27f * bulk, 1.39f, 0f), new Vector3(s * 0.31f * bulk, 1.07f, 0.02f), new Vector3(s * 0.31f * bulk, 0.83f, 0.08f));
            }
        }

        private static Color FolkHair(Folk folk) => folk == Folk.Priest ? new Color(0.62f, 0.62f, 0.6f) : folk == Folk.Runewright ? new Color(0.66f, 0.66f, 0.7f)
            : folk == Folk.Sergeant ? new Color(0.28f, 0.17f, 0.1f) : folk == Folk.Smith ? new Color(0.32f, 0.2f, 0.11f) : folk == Folk.Barkeep ? new Color(0.36f, 0.14f, 0.06f)
            : folk == Folk.Fiddler ? new Color(0.62f, 0.6f, 0.58f) : new Color(0.16f, 0.1f, 0.07f);

        private static Mesh Ring(string key, Vector3 centre, float rx, float rz, float thick, float tall, int n = 16) =>
            BeastKit.Sweep("folkRing" + key, BeastKit.Ellipse(centre, new Vector3(rx, 0f, 0f), new Vector3(0f, 0f, rz), n), BeastKit.Fill(n, thick), BeastKit.Fill(n, tall), 4, Vector3.up, false, true);

        private static Mesh HairCap(string key, float front, float back, float puff)
        {
            // Both meshes are faceted, so a thinner cap, or one without the skull's longer back, lets the scalp show through.
            var r = FolkHeadR + Vector3.one * (0.009f + puff);
            return BeastKit.Blob("folkHair" + key, r, 16, 12, p =>
            {
                if (p.z < 0f) p.z *= SkullBack;
                float a = Mathf.Abs(Mathf.Atan2(p.x, p.z)) / Mathf.PI;
                float line = Mathf.Lerp(front, back, Mathf.SmoothStep(0f, 1f, a));
                float tuck = Mathf.Clamp01((line - p.y) / 0.02f);
                p *= Mathf.Lerp(1f, 0.86f, tuck);
                p += p.normalized * 0.002f * (1f + Mathf.Sin(Mathf.Atan2(p.x, p.z) * 14f + p.y * 60f)) * (1f - tuck);
                return p;
            });
        }

        private static void FolkFigure(Transform root, Folk folk, Color coat, Color skin, Color hair, float bulk)
        {
            bool robed = folk == Folk.Priest || folk == Folk.Tailor || folk == Folk.Runewright || folk == Folk.Driver;
            string bk = BeastKit.K(bulk);
            if (robed)
            {
                var robe = new[] { new Vector2(0.222f * bulk, 0.96f), new Vector2(0.238f * bulk, 0.8f), new Vector2(0.28f * bulk, 0.35f), new Vector2(0.315f * bulk, 0.02f) };
                BeastKit.Put(root, "Body", BeastKit.Drape("folkRobe" + bk, robe, 0f, 360f, 11, 0.02f, 0f, 3, 0.85f, 0.008f, 36, 7), Mat.Cloth, coat * 0.92f, Vector3.zero);
                BeastKit.Put(root, "Hem", Ring("hem" + bk, new Vector3(0f, 0.035f, 0f), 0.318f * bulk, 0.318f * bulk * 0.85f, 0.012f, 0.025f, 24), Mat.Cloth, coat * 0.55f, Vector3.zero);
                foreach (float s in new[] { -1f, 1f })
                    BeastKit.Put(root, "Shoe", BeastKit.Blob("folkShoe", new Vector3(0.052f, 0.035f, 0.085f), 10, 6, p => { p.y = Mathf.Max(p.y, -0.022f); if (p.z > 0f) p.y -= 0.012f * p.z / 0.085f; return p; }), Mat.Leather, FolkBoots, new Vector3(s * 0.1f, 0.03f, 0.24f));
            }
            else
            {
                foreach (float s in new[] { -1f, 1f })
                {
                    float x = s * 0.11f * bulk;
                    BeastKit.Put(root, "Thigh", BeastKit.Sweep("folkThigh" + bk, BeastKit.Curve(6, new Vector3(0f, 0.92f, 0f), new Vector3(0f, 0.7f, 0.018f), new Vector3(0f, 0.5f, 0.01f)), new[] { 0.092f * bulk, 0.09f * bulk, 0.083f * bulk, 0.074f * bulk, 0.066f * bulk, 0.062f * bulk }, new[] { 0.088f * bulk, 0.086f * bulk, 0.08f * bulk, 0.071f * bulk, 0.063f * bulk, 0.059f * bulk }, 9), Mat.Cloth, FolkTrousers, new Vector3(x, 0f, 0f));
                    BeastKit.Put(root, "Thigh", BeastKit.Egg(new Vector3(0.05f, 0.045f, 0.04f), 8, 5), Mat.Cloth, FolkTrousers * 1.05f, new Vector3(x, 0.5f, 0.035f));
                    BeastKit.Put(root, "Shin", BeastKit.Sweep("folkShin", BeastKit.Curve(6, new Vector3(0f, 0.5f, 0.01f), new Vector3(0f, 0.36f, -0.012f), new Vector3(0f, 0.2f, 0f)), new[] { 0.06f, 0.066f, 0.064f, 0.057f, 0.05f, 0.048f }, new[] { 0.058f, 0.064f, 0.062f, 0.055f, 0.048f, 0.046f }, 8), Mat.Cloth, FolkTrousers * 0.9f, new Vector3(x, 0f, 0f));
                    BeastKit.Put(root, "Boot", BeastKit.Blob("folkBoot", new Vector3(0.064f, 0.075f, 0.13f), 12, 8, p =>
                    {
                        float f = Mathf.Clamp01(p.z / 0.13f);
                        p.y = Mathf.Max(p.y, -0.06f) - 0.04f * f * Mathf.Clamp01((p.y + 0.075f) / 0.15f);
                        p.x *= 1f - 0.2f * Mathf.Clamp01(-p.z / 0.13f);
                        return p;
                    }), Mat.Leather, FolkBoots, new Vector3(x, 0.072f, 0.04f));
                    BeastKit.Put(root, "Boot", BeastKit.Block(new Vector3(0.13f, 0.022f, 0.27f), 0.008f), Mat.Leather, FolkBoots * 0.6f, new Vector3(x, 0.011f, 0.045f));
                    BeastKit.Put(root, "BootCuff", BeastKit.Drape("folkBootCuff", new[] { new Vector2(0.074f, 0.27f), new Vector2(0.08f, 0.22f), new Vector2(0.07f, 0.14f) }, 0f, 360f, 6, 0.006f, 0f, 2, 1.02f, 0.006f, 18, 3), Mat.Leather, FolkBoots * 1.15f, new Vector3(x, 0f, 0f));
                }
                var tunic = new[] { new Vector2(0.235f * bulk, 0.97f), new Vector2(0.252f * bulk, 0.82f), new Vector2(0.272f * bulk, 0.64f) };
                BeastKit.Put(root, "Body", BeastKit.Drape("folkTunic" + bk, tunic, 0f, 360f, 9, 0.014f, 0f, 5, 0.85f, 0.008f, 32, 4), Mat.Cloth, coat * 0.95f, Vector3.zero);
            }

            bool woman = FolkWoman(folk);
            float[] ys = { 0.9f, 1.04f, 1.18f, 1.3f, 1.4f, 1.46f, 1.5f, 1.52f };
            float[] rx = { 0.226f, 0.24f, 0.262f, 0.27f, 0.262f, 0.22f, 0.12f, 0.06f };
            float[] rz = { 0.76f, 0.76f, 0.76f, 0.74f, 0.66f, 0.6f, 0.62f, 0.7f };
            float[] her = { 1f, 0.92f, 0.95f, 0.93f, 0.9f, 0.9f, 0.95f, 1f };
            var pts = new Vector3[ys.Length];
            var wx = new float[ys.Length];
            var wz = new float[ys.Length];
            for (int i = 0; i < ys.Length; i++)
            {
                pts[i] = new Vector3(0f, ys[i], i == 3 ? 0.012f : 0f);
                wx[i] = rx[i] * bulk * (woman ? her[i] : 1f);
                wz[i] = wx[i] * rz[i];
            }
            BeastKit.Put(root, "Torso", BeastKit.Sweep("folkTorso" + bk + (woman ? "w" : ""), pts, wx, wz, 16, Vector3.forward), Mat.Cloth, coat, Vector3.zero);
            if (folk != Folk.Priest && folk != Folk.Runewright)
            {
                float front = wz[2] - 0.004f;
                BeastKit.Put(root, "Placket", BeastKit.Sweep("folkPlacketTop" + bk + (woman ? "w" : ""), BeastKit.Curve(8, new Vector3(0f, 0.97f, wz[0] + 0.002f), new Vector3(0f, 1.2f, front + 0.008f), new Vector3(0f, 1.4f, wz[4] + 0.003f), new Vector3(0f, 1.475f, Mathf.Lerp(wz[5], wz[6], 0.4f) + 0.002f)), BeastKit.Taper(8, 0.022f, 0.017f), BeastKit.Taper(8, 0.004f, 0.003f), 4, Vector3.forward), Mat.Cloth, coat * 0.7f, Vector3.zero);
                for (int i = 0; i < 4; i++)
                {
                    float y = 1.02f + i * 0.11f;
                    float z = y < 1.18f ? Mathf.Lerp(wz[0], front + 0.008f, (y - 0.97f) / 0.23f) : Mathf.Lerp(front + 0.008f, wz[4] + 0.004f, (y - 1.2f) / 0.22f);
                    MeshKit.Part(root, "Button", BeastKit.Egg(new Vector3(0.01f, 0.01f, 0.006f), 7, 4), Mat.Gold, new Vector3(0f, y, z + 0.006f));
                }
            }
            BeastKit.Put(root, "Belt", Ring("belt" + bk, new Vector3(0f, 0.95f, 0f), 0.236f * bulk, 0.236f * bulk * 0.8f, 0.008f, 0.03f, 20), Mat.Leather, new Color(0.22f, 0.14f, 0.08f), Vector3.zero);
            BeastKit.Put(root, "Buckle", ItemKit.Torus(0.024f, 0.006f, 12, 4), Mat.Gold, FolkBrass, new Vector3(0f, 0.95f, 0.192f * bulk), new Vector3(90f, 0f, 0f), new Vector3(1.2f, 1f, 1f));
            BeastKit.Put(root, "Collar", BeastKit.Drape("folkCollar", new[] { new Vector2(0.068f, 1.548f), new Vector2(0.098f, 1.518f), new Vector2(0.13f, 1.497f) }, 0f, 360f, 8, 0.008f, 0f, 4, 0.9f, 0.007f, 22, 3), Mat.Cloth, coat * 0.7f, Vector3.zero);
            foreach (float s in new[] { -1f, 1f })
                BeastKit.Put(root, "Shoulder", BeastKit.Egg(new Vector3(0.068f, 0.064f, 0.072f) * bulk * (woman ? 0.88f : 1f), 10, 7), Mat.Cloth, coat * 0.95f, new Vector3(s * 0.252f * bulk * (woman ? 0.93f : 1f), 1.395f, 0f));
            BeastKit.Put(root, "NeckSkin", BeastKit.Sweep("folkNeck", new[] { new Vector3(0f, 1.47f, 0.005f), new Vector3(0f, 1.52f, 0.012f), new Vector3(0f, 1.57f, 0.02f) }, new[] { 0.058f, 0.052f, 0.05f }, new[] { 0.054f, 0.048f, 0.047f }, 9), Mat.Skin, skin * 0.95f, Vector3.zero);
            FolkHead(root, folk, skin, hair, woman);
        }

        private static bool FolkWoman(Folk folk) => folk == Folk.Tailor || folk == Folk.Runewright || folk == Folk.Barkeep;

        private static void FolkHead(Transform root, Folk folk, Color skin, Color hair, bool woman)
        {
            var c = FolkHeadAt;
            BeastKit.Put(root, "Head", BeastKit.Blob("folkHeadShape", FolkHeadR, 18, 14, p =>
            {
                float low = Mathf.Clamp01(-p.y / FolkHeadR.y);
                p.x *= 1f - 0.22f * low * low;
                if (p.z < 0f) p.z *= SkullBack;
                foreach (float ex in new[] { -0.042f, 0.042f })
                {
                    float d = new Vector2((p.x - ex) / 0.026f, (p.y - 0.025f) / 0.018f).magnitude;
                    if (p.z > 0.05f && d < 1f) p.z -= 0.012f * (1f - d * d);
                }
                return p;
            }), Mat.Skin, skin, c);
            BeastKit.Put(root, "Jaw", woman ? BeastKit.Blob("folkJawW", new Vector3(0.066f, 0.038f, 0.068f), 12, 7, p => { if (p.y < 0f) p.x *= 1f - 0.4f * -p.y / 0.038f; return p; }) : BeastKit.Blob("folkJaw", new Vector3(0.078f, 0.045f, 0.075f), 12, 7, p => { if (p.y < 0f) p.x *= 1f - 0.25f * -p.y / 0.045f; return p; }), Mat.Skin, skin * 0.98f, new Vector3(0f, woman ? 1.562f : 1.555f, woman ? 0.062f : 0.058f));
            BeastKit.Put(root, "Nose", BeastKit.Sweep("folkNoseBridge", BeastKit.Curve(5, new Vector3(0f, 1.665f, 0.136f), new Vector3(0f, 1.635f, 0.15f), new Vector3(0f, 1.606f, 0.158f)), new[] { 0.009f, 0.011f, 0.013f, 0.016f, 0.018f }, new[] { 0.008f, 0.011f, 0.013f, 0.014f, 0.014f }, 6), Mat.Skin, skin * 0.94f, Vector3.zero);
            foreach (float s in new[] { -1f, 1f })
                BeastKit.Put(root, "Nose", BeastKit.Egg(new Vector3(0.011f, 0.009f, 0.01f), 7, 4), Mat.Skin, skin * 0.92f, new Vector3(s * 0.014f, 1.603f, 0.15f));
            BeastKit.Put(root, "Mouth", BeastKit.Sweep("folkLipU", BeastKit.Curve(5, new Vector3(-0.027f, 1.566f, 0.13f), new Vector3(0f, 1.571f, 0.139f), new Vector3(0.027f, 1.566f, 0.13f)), new[] { 0.004f, 0.007f, 0.008f, 0.007f, 0.004f }, BeastKit.Fill(5, 0.0045f), 4, Vector3.up), Mat.Skin, Color.Lerp(skin, woman ? new Color(0.76f, 0.34f, 0.34f) : new Color(0.62f, 0.3f, 0.28f), woman ? 0.5f : 0.55f), Vector3.zero);
            BeastKit.Put(root, "Mouth", BeastKit.Sweep("folkLipL", BeastKit.Curve(5, new Vector3(-0.022f, 1.561f, 0.129f), new Vector3(0f, 1.556f, 0.137f), new Vector3(0.022f, 1.561f, 0.129f)), new[] { 0.004f, 0.007f, 0.009f, 0.007f, 0.004f }, BeastKit.Fill(5, 0.005f), 4, Vector3.up), Mat.Skin, Color.Lerp(skin, woman ? new Color(0.8f, 0.4f, 0.38f) : new Color(0.66f, 0.36f, 0.32f), 0.45f), Vector3.zero);
            foreach (float s in new[] { -1f, 1f })
            {
                float ex = s * 0.042f;
                BeastKit.Put(root, "Ear", BeastKit.Blob("folkEar" + s, new Vector3(0.012f, 0.032f, 0.022f), 8, 6, p => { if (p.x * s > 0f) p.x *= 0.5f; return p; }), Mat.Skin, skin * 0.93f, new Vector3(s * 0.116f, 1.622f, 0.004f), new Vector3(0f, s * 14f, 0f));
                BeastKit.Put(root, "EyeWhite", BeastKit.Egg(new Vector3(0.019f, 0.013f, 0.012f), 9, 6), Mat.Skin, new Color(0.93f, 0.9f, 0.85f), new Vector3(ex, 1.655f, 0.127f));
                BeastKit.Put(root, "Pupil", BeastKit.Egg(new Vector3(0.0092f, 0.0092f, 0.004f), 8, 4), Mat.Cloth, folk == Folk.Runewright ? new Color(0.35f, 0.55f, 0.75f) : new Color(0.22f, 0.15f, 0.09f), new Vector3(ex, 1.655f, 0.137f));
                BeastKit.Lit(root, "Glint", BeastKit.Egg(new Vector3(0.0028f, 0.0028f, 0.0015f), 4, 3), new Color(1f, 0.95f, 0.85f) * 0.6f, new Vector3(ex + 0.004f, 1.659f, 0.1405f));
                BeastKit.Put(root, "Eye", BeastKit.Sweep("folkLid" + s, BeastKit.Curve(5, new Vector3(ex - 0.021f, 1.656f, 0.127f), new Vector3(ex, 1.668f, 0.137f), new Vector3(ex + 0.021f, 1.656f, 0.127f)), new[] { 0.003f, 0.006f, 0.007f, 0.006f, 0.003f }, BeastKit.Fill(5, 0.0045f), 4, Vector3.up), Mat.Skin, skin * 0.9f, Vector3.zero);
                BeastKit.Put(root, "Cheek", BeastKit.Egg(new Vector3(0.026f, 0.018f, 0.014f), 7, 5), Mat.Skin, Color.Lerp(skin, new Color(0.8f, 0.42f, 0.38f), 0.3f), new Vector3(s * 0.068f, 1.612f, 0.112f));
                float bw = woman ? 0.6f : 1f;
                BeastKit.Put(root, "Brow", BeastKit.Sweep("folkBrow" + s + (woman ? "w" : ""), BeastKit.Curve(5, new Vector3(ex - s * 0.024f * bw, 1.68f, 0.131f), new Vector3(ex, 1.688f, 0.136f), new Vector3(ex + s * 0.026f, 1.682f, 0.124f)), new[] { 0.003f * bw, 0.006f * bw, 0.0065f * bw, 0.005f * bw, 0.002f }, BeastKit.Fill(5, 0.004f), 4, Vector3.forward), Mat.Cloth, hair * (woman ? 1f : 0.85f), Vector3.zero);
            }
        }

        private static void FolkArm(Transform root, float s, Vector3 sh, Vector3 el, Vector3 wr, float bulk, Color sleeve, Color skin, bool praying)
        {
            string k = BeastKit.K(sh.x, sh.y, sh.z, el.x, el.y, el.z, wr.x, wr.y, wr.z, bulk);
            BeastKit.Put(root, "UpperArm", BeastKit.Sweep("folkUpper" + k, BeastKit.Curve(5, sh, Vector3.Lerp(sh, el, 0.5f) + new Vector3(s * 0.008f, 0f, -0.006f), el), new[] { 0.066f * bulk, 0.064f * bulk, 0.06f * bulk, 0.055f * bulk, 0.052f * bulk }, new[] { 0.062f * bulk, 0.06f * bulk, 0.056f * bulk, 0.052f * bulk, 0.05f * bulk }, 9), Mat.Cloth, sleeve, Vector3.zero);
            BeastKit.Put(root, "UpperArm", BeastKit.Egg(new Vector3(0.054f, 0.05f, 0.052f) * bulk, 8, 6), Mat.Cloth, sleeve * 0.96f, el);
            BeastKit.Put(root, "Forearm", BeastKit.Sweep("folkFore" + k, BeastKit.Curve(5, el, Vector3.Lerp(el, wr, 0.45f) + new Vector3(0f, 0f, 0.008f), wr), new[] { 0.052f * bulk, 0.054f * bulk, 0.05f * bulk, 0.046f * bulk, 0.044f * bulk }, new[] { 0.05f * bulk, 0.052f * bulk, 0.048f * bulk, 0.044f * bulk, 0.042f * bulk }, 9), Mat.Cloth, sleeve * 0.94f, Vector3.zero);
            var axis = (wr - el).normalized;
            var cuffRot = Quaternion.FromToRotation(Vector3.up, axis).eulerAngles;
            BeastKit.Put(root, "Cuff", BeastKit.Drape("folkCuff" + BeastKit.K(bulk), new[] { new Vector2(0.05f * bulk, 0.035f), new Vector2(0.056f * bulk, 0f), new Vector2(0.052f * bulk, -0.025f) }, 0f, 360f, 5, 0.005f, 0f, 3, 1f, 0.006f, 16, 2), Mat.Cloth, sleeve * 0.65f, wr - axis * 0.03f, cuffRot);
            if (praying)
            {
                var palm = wr + new Vector3(-s * 0.017f, 0.06f, 0.02f);
                BeastKit.Put(root, "Hand", BeastKit.Blob("folkPrayPalm", new Vector3(0.012f, 0.045f, 0.033f), 9, 6), Mat.Skin, skin, palm, new Vector3(-10f, 0f, s * -6f));
                for (int f = 0; f < 4; f++)
                {
                    var b0 = new Vector3(-s * 0.002f, 0.035f, 0.022f - f * 0.014f);
                    BeastKit.Put(root, "Hand", BeastKit.Sweep("folkPrayFinger" + f + "_" + s, new[] { b0, b0 + new Vector3(0f, 0.025f - f * 0.002f, 0.004f), b0 + new Vector3(0f, 0.046f - f * 0.006f, 0.006f) }, new[] { 0.0075f, 0.0068f, 0.006f }, new[] { 0.0072f, 0.0065f, 0.0055f }, 5), Mat.Skin, skin * 0.98f, palm);
                }
                BeastKit.Put(root, "Thumb", BeastKit.Sweep("folkPrayThumb" + s, new[] { new Vector3(0f, -0.01f, 0.03f), new Vector3(0f, 0.012f, 0.044f), new Vector3(-s * 0.002f, 0.03f, 0.048f) }, new[] { 0.009f, 0.008f, 0.007f }, new[] { 0.009f, 0.008f, 0.007f }, 5), Mat.Skin, skin, palm);
                return;
            }
            var turn = Quaternion.FromToRotation(Vector3.down, axis);
            var hand = wr + turn * new Vector3(0f, -0.05f, 0.012f);
            var handEuler = turn.eulerAngles;
            BeastKit.Put(root, "Hand", BeastKit.Blob("folkPalm", new Vector3(0.022f, 0.04f, 0.034f), 9, 6, p => { p.x *= 1f - 0.2f * Mathf.Clamp01(p.y / 0.04f); return p; }), Mat.Skin, skin, hand, handEuler);
            for (int f = 0; f < 4; f++)
            {
                var b0 = new Vector3(s * 0.002f, -0.034f, 0.024f - f * 0.016f);
                var tip = b0 + new Vector3(-s * 0.012f, -0.038f + f * 0.003f, 0.012f);
                BeastKit.Put(root, "Hand", BeastKit.Sweep("folkFinger" + f + "_" + s, BeastKit.Curve(4, b0, b0 + new Vector3(0f, -0.024f, 0.002f), tip), new[] { 0.0085f, 0.0078f, 0.007f, 0.006f }, new[] { 0.0082f, 0.0075f, 0.0068f, 0.0058f }, 5), Mat.Skin, skin * 0.98f, hand, handEuler);
            }
            BeastKit.Put(root, "Thumb", BeastKit.Sweep("folkThumb" + s, BeastKit.Curve(4, new Vector3(-s * 0.016f, 0.012f, 0.026f), new Vector3(-s * 0.024f, -0.012f, 0.04f), new Vector3(-s * 0.018f, -0.034f, 0.046f)), new[] { 0.011f, 0.0095f, 0.0085f, 0.007f }, new[] { 0.0105f, 0.009f, 0.008f, 0.0065f }, 5), Mat.Skin, skin, hand, handEuler);
        }

        private static Transform GroupArm(Transform root, float side, float bulk, params string[] extra)
        {
            var pivot = new GameObject(side > 0f ? "ArmR" : "ArmL").transform;
            pivot.SetParent(root, false);
            pivot.localPosition = new Vector3(side * 0.27f * bulk, 1.39f, 0f);
            var names = new HashSet<string>(extra) { "UpperArm", "Forearm", "Cuff", "Hand", "Thumb" };
            var move = new List<Transform>();
            foreach (Transform c in root)
                if (c != pivot && names.Contains(c.name) && Mathf.Sign(c.localPosition.x + MeshCentreX(c)) == Mathf.Sign(side) && Mathf.Abs(c.localPosition.x + MeshCentreX(c)) > 0.05f) move.Add(c);
            foreach (var c in move) c.SetParent(pivot, true);
            return pivot;
        }

        private static float MeshCentreX(Transform t) => t.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null ? (t.localRotation * Vector3.Scale(mf.sharedMesh.bounds.center, t.localScale)).x : 0f;

        private static void FolkGarb(Transform root, Folk folk, Color coat, Color hair, float bulk)
        {
            var hand = new Vector3(0.31f * bulk, 0.78f, 0.1f);
            switch (folk)
            {
                case Folk.Smith:
                {
                    var hide = new Color(0.3f, 0.2f, 0.12f);
                    BeastKit.Put(root, "Apron", BeastKit.Drape("folkSmithApron", new[] { new Vector2(0.3f, 1.38f), new Vector2(0.36f, 1.2f), new Vector2(0.345f, 0.98f), new Vector2(0.36f, 0.7f), new Vector2(0.37f, 0.46f) }, 0f, 100f, 5, 0.014f, 0.03f, 7, 0.82f, 0.012f, 18, 6), Mat.Leather, hide, Vector3.zero);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        var strap = BeastKit.Curve(7, new Vector3(s * 0.11f, 1.34f, 0.27f), new Vector3(s * 0.15f, 1.5f, 0.11f), new Vector3(s * 0.14f, 1.46f, -0.17f), new Vector3(-s * 0.1f, 1.08f, -0.2f));
                        BeastKit.Put(root, "ApronStrap", BeastKit.Sweep("folkSmithStrap" + s, strap, BeastKit.Fill(7, 0.022f), BeastKit.Fill(7, 0.006f), 4), Mat.Leather, hide * 0.85f, Vector3.zero);
                        BeastKit.Put(root, "Bracer", BeastKit.Drape("folkSmithBracer", new[] { new Vector2(0.06f, 0.08f), new Vector2(0.066f, 0f), new Vector2(0.058f, -0.08f) }, 0f, 360f, 0, 0f, 0f, 0, 1f, 0.007f, 14, 3), Mat.Leather, new Color(0.24f, 0.15f, 0.09f), new Vector3(s * 0.31f * bulk, 0.9f, 0.065f), new Vector3(-14f, 0f, 0f));
                    }
                    BeastKit.Put(root, "Beard", BeastKit.Blob("folkSmithBeard", new Vector3(0.088f, 0.1f, 0.06f), 12, 8, p =>
                    {
                        p.y = Mathf.Min(p.y, 0.04f);
                        float a = Mathf.Atan2(p.x, p.z);
                        p.y -= 0.04f * Mathf.Clamp01(-p.y / 0.1f) * (1f + 0.35f * Mathf.Sin(a * 8f));
                        return p;
                    }), Mat.Cloth, new Color(0.35f, 0.22f, 0.12f), new Vector3(0f, 1.535f, 0.1f));
                    BeastKit.Put(root, "Moustache", BeastKit.Sweep("folkSmithTache", BeastKit.Curve(7, new Vector3(-0.045f, 1.565f, 0.125f), new Vector3(0f, 1.585f, 0.148f), new Vector3(0.045f, 1.565f, 0.125f)), new[] { 0.006f, 0.01f, 0.012f, 0.01f, 0.012f, 0.01f, 0.006f }, BeastKit.Fill(7, 0.008f), 4, Vector3.up), Mat.Cloth, new Color(0.33f, 0.2f, 0.11f), Vector3.zero);
                    BeastKit.Put(root, "Hair", HairCap("smith", 0.07f, -0.05f, 0f), Mat.Cloth, hair, FolkHeadAt);
                    BeastKit.Put(root, "Haft", BeastKit.Sweep("folkHaft", new[] { new Vector3(0f, 0f, -0.05f), new Vector3(0f, 0f, 0.2f), new Vector3(0f, 0f, 0.46f) }, new[] { 0.02f, 0.018f, 0.017f }, new[] { 0.02f, 0.018f, 0.017f }, 7), Mat.Wood, new Color(0.45f, 0.32f, 0.2f), hand + new Vector3(0f, 0.01f, 0f));
                    var headAt = hand + new Vector3(0f, 0.01f, 0.48f);
                    BeastKit.Put(root, "HammerHead", BeastKit.Block(new Vector3(0.16f, 0.075f, 0.075f), 0.012f), Mat.Steel, FolkIron, headAt);
                    foreach (float s in new[] { -1f, 1f })
                        BeastKit.Put(root, "HammerHead", BeastKit.Sweep("folkHammerFace", new[] { Vector3.zero, new Vector3(0.012f, 0f, 0f), new Vector3(0.02f, 0f, 0f) }, new[] { 0.042f, 0.044f, 0.04f }, new[] { 0.042f, 0.044f, 0.04f }, 8), Mat.Steel, FolkIron * 1.15f, headAt + new Vector3(s * 0.08f, 0f, 0f), new Vector3(0f, s > 0f ? 0f : 180f, 0f));
                    break;
                }
                case Folk.Priest:
                {
                    BeastKit.Put(root, "Tonsure", BeastKit.Blob("folkTonsure", FolkHeadR + Vector3.one * 0.007f, 18, 14, p =>
                    {
                        float a = Mathf.Abs(Mathf.Atan2(p.x, p.z)) / Mathf.PI;
                        float low = Mathf.Lerp(0.07f, -0.045f, Mathf.SmoothStep(0f, 1f, a));
                        float tuck = Mathf.Max(Mathf.Clamp01((low - p.y) / 0.014f), Mathf.Clamp01((p.y - 0.098f) / 0.012f));
                        p *= Mathf.Lerp(1f, 0.86f, tuck);
                        p += p.normalized * 0.003f * Mathf.Sin(Mathf.Atan2(p.x, p.z) * 16f + p.y * 70f) * (1f - tuck);
                        return p;
                    }), Mat.Cloth, hair, FolkHeadAt);
                    var gold = new Color(0.62f, 0.47f, 0.2f);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        var stole = BeastKit.Curve(7, new Vector3(s * 0.06f, 1.49f, -0.06f), new Vector3(s * 0.1f, 1.46f, 0.15f), new Vector3(s * 0.075f, 1.2f, 0.24f), new Vector3(s * 0.07f, 0.62f, 0.27f));
                        BeastKit.Put(root, "Stole", BeastKit.Sweep("folkStole" + s, stole, BeastKit.Fill(7, 0.025f), BeastKit.Fill(7, 0.0035f), 4, Vector3.forward), Mat.Cloth, gold, Vector3.zero);
                        BeastKit.Put(root, "Stole", BeastKit.Extrude("folkStoleCross", new[] { new Vector2(-0.006f, -0.02f), new Vector2(0.006f, -0.02f), new Vector2(0.006f, 0.006f), new Vector2(0.018f, 0.006f), new Vector2(0.018f, 0.016f), new Vector2(0.006f, 0.016f), new Vector2(0.006f, 0.028f), new Vector2(-0.006f, 0.028f), new Vector2(-0.006f, 0.016f), new Vector2(-0.018f, 0.016f), new Vector2(-0.018f, 0.006f), new Vector2(-0.006f, 0.006f) }, 0.003f, 0.001f), Mat.Cloth, new Color(0.45f, 0.08f, 0.1f), stole[5] + new Vector3(0f, 0f, 0.006f));
                        for (int k = 0; k < 4; k++)
                            BeastKit.Put(root, "Stole", BeastKit.Rod(new Vector3(s * 0.07f - 0.018f + k * 0.012f, 0.62f, 0.27f), new Vector3(s * 0.07f - 0.018f + k * 0.012f, 0.57f, 0.272f), 0.0026f, 0.0018f, 4), Mat.Cloth, gold * 0.85f, Vector3.zero);
                    }
                    BeastKit.Put(root, "Purse", BeastKit.Blob("folkPurse", new Vector3(0.06f, 0.075f, 0.05f), 10, 7, p => { if (p.y > 0.03f) { float k = (p.y - 0.03f) / 0.045f; p.x *= 1f - 0.6f * k; p.z *= 1f - 0.6f * k; } return p; }), Mat.Leather, new Color(0.45f, 0.3f, 0.15f), new Vector3(0.24f, 0.82f, 0.18f));
                    BeastKit.Put(root, "PurseTie", ItemKit.Torus(0.02f, 0.006f, 12, 4), Mat.Gold, FolkBrass, new Vector3(0.24f, 0.88f, 0.18f));
                    break;
                }
                case Folk.Sergeant:
                {
                    BeastKit.Put(root, "Helm", BeastKit.Shell("folkKettleHat", new Vector3(0.14f, 0.13f, 0.15f), 0f, 90f, -180f, 180f, 0.008f, 20, 6), Mat.Steel, FolkIron, FolkHeadAt + new Vector3(0f, 0.062f, -0.012f));
                    BeastKit.Put(root, "HelmBrim", BeastKit.Blob("folkKettleBrim", new Vector3(0.23f, 0.01f, 0.24f), 24, 4, p => { p.y -= 0.03f * (new Vector2(p.x, p.z).magnitude / 0.23f); return p; }), Mat.Steel, FolkIron * 0.9f, FolkHeadAt + new Vector3(0f, 0.062f, -0.012f));
                    BeastKit.Put(root, "HelmBrim", Ring("kettleRidge", FolkHeadAt + new Vector3(0f, 0.067f, -0.012f), 0.142f, 0.152f, 0.008f, 0.01f, 22), Mat.Steel, FolkIron * 1.2f, Vector3.zero);
                    BeastKit.Put(root, "Hair", HairCap("sergeant", 0.04f, -0.06f, 0f), Mat.Cloth, hair, FolkHeadAt);
                    BeastKit.Put(root, "Mail", BeastKit.Drape("folkAventail", new[] { new Vector2(0.085f, 1.57f), new Vector2(0.16f, 1.5f), new Vector2(0.3f, 1.45f), new Vector2(0.345f, 1.4f) }, 0f, 360f, 16, 0.006f, 0.015f, 9, 0.75f, 0.008f, 32, 4), Mat.Steel, FolkIron * 0.62f, Vector3.zero);
                    BeastKit.Put(root, "Moustache", BeastKit.Sweep("folkSergeantTache", BeastKit.Curve(7, new Vector3(-0.055f, 1.55f, 0.115f), new Vector3(-0.02f, 1.578f, 0.142f), new Vector3(0.02f, 1.578f, 0.142f), new Vector3(0.055f, 1.55f, 0.115f)), new[] { 0.004f, 0.009f, 0.012f, 0.013f, 0.012f, 0.009f, 0.004f }, BeastKit.Fill(7, 0.008f), 4, Vector3.up), Mat.Cloth, new Color(0.25f, 0.16f, 0.1f), Vector3.zero);
                    BeastKit.Put(root, "PracticeSword", BeastKit.Blade("folkWasterBlade", new[] { 0f, 0.6f, 0.72f }, new[] { 0.026f, 0.024f, 0.006f }, new[] { 0.011f, 0.01f, 0.006f }, 0.4f), Mat.Wood, new Color(0.52f, 0.38f, 0.22f), hand + new Vector3(0f, 0f, 0.13f), new Vector3(90f, 0f, 0f));
                    BeastKit.Put(root, "SwordGuard", BeastKit.Sweep("folkWasterGuard", new[] { new Vector3(-0.09f, 0f, 0f), Vector3.zero, new Vector3(0.09f, 0f, 0f) }, new[] { 0.014f, 0.018f, 0.014f }, new[] { 0.014f, 0.018f, 0.014f }, 6), Mat.Wood, new Color(0.4f, 0.28f, 0.16f), hand + new Vector3(0f, 0f, 0.12f));
                    BeastKit.Put(root, "SwordGuard", BeastKit.Rod(hand + new Vector3(0f, 0f, -0.06f), hand + new Vector3(0f, 0f, 0.11f), 0.016f, 0.016f, 6), Mat.Leather, new Color(0.28f, 0.18f, 0.1f), Vector3.zero);
                    var red = new Color(0.42f, 0.08f, 0.08f);
                    var c = new[] { new Vector2(0.25f * bulk, 1.38f), new Vector2(0.285f * bulk, 1.22f), new Vector2(0.27f * bulk, 0.95f), new Vector2(0.29f * bulk, 0.6f) };
                    foreach (float centre in new[] { 0f, 180f })
                    {
                        BeastKit.Put(root, "Tabard", BeastKit.Drape("folkTabard" + centre, c, centre, 66f, 3, 0.01f, 0.025f, 11, 0.82f, 0.007f, 12, 6), Mat.Cloth, red, Vector3.zero);
                        BeastKit.Put(root, "Tabard", BeastKit.Drape("folkTabardEdge" + centre, new[] { new Vector2(0.292f * bulk, 0.64f), new Vector2(0.296f * bulk, 0.6f) }, centre, 68f, 3, 0.01f, 0.025f, 11, 0.82f, 0.004f, 12, 2), Mat.Gold, new Color(0.7f, 0.55f, 0.28f), Vector3.zero);
                    }
                    foreach (float s in new[] { -1f, 1f })
                        BeastKit.Put(root, "Chevron", BeastKit.Sweep("folkChevron" + s, new[] { new Vector3(0f, 1.1f, 0.243f * bulk), new Vector3(s * 0.06f, 1.14f, 0.239f * bulk), new Vector3(s * 0.11f, 1.18f, 0.231f * bulk) }, BeastKit.Fill(3, 0.016f), BeastKit.Fill(3, 0.004f), 4, Vector3.forward), Mat.Cloth, new Color(0.85f, 0.8f, 0.7f), Vector3.zero);
                    break;
                }
                case Folk.Runewright:
                {
                    BeastKit.Put(root, "Hair", HairCap("ysolde", 0.085f, -0.12f, 0.008f), Mat.Cloth, hair, FolkHeadAt);
                    foreach (float s in new[] { -1f, 1f })
                        BeastKit.Put(root, "Hair", BeastKit.Sweep("folkYsoldeLock" + s, BeastKit.Curve(8, new Vector3(s * 0.095f, 1.71f, 0.07f), new Vector3(s * 0.15f, 1.62f, 0.05f), new Vector3(s * 0.12f, 1.52f, 0.1f), new Vector3(s * 0.14f, 1.42f, 0.15f)), new[] { 0.03f, 0.036f, 0.038f, 0.036f, 0.032f, 0.028f, 0.022f, 0.012f }, new[] { 0.018f, 0.022f, 0.022f, 0.02f, 0.018f, 0.015f, 0.011f, 0.006f }, 8, Vector3.right), Mat.Cloth, hair * 0.88f, Vector3.zero);
                    var braid = BeastKit.Curve(9, new Vector3(0f, 1.6f, -0.12f), new Vector3(0f, 1.45f, -0.16f), new Vector3(0.02f, 1.2f, -0.17f), new Vector3(0.01f, 1.0f, -0.165f));
                    for (int i = 0; i < 8; i++)
                        BeastKit.Put(root, "Braid", BeastKit.Egg(new Vector3(0.03f - i * 0.002f, 0.04f, 0.026f - i * 0.0015f), 8, 5), Mat.Cloth, hair * (i % 2 == 0 ? 1f : 0.92f), braid[i], new Vector3(0f, 0f, i % 2 == 0 ? 22f : -22f));
                    BeastKit.Put(root, "Braid", Ring("braidTie", braid[8], 0.016f, 0.014f, 0.005f, 0.008f, 10), Mat.Gold, FolkBrass, Vector3.zero);
                    BeastKit.Put(root, "Circlet", Ring("circlet", FolkHeadAt + new Vector3(0f, 0.075f, -0.004f), 0.128f, 0.138f, 0.005f, 0.008f, 24), Mat.Gold, FolkBrass, Vector3.zero);
                    BeastKit.Put(root, "Circlet", ItemKit.Torus(0.016f, 0.004f, 12, 4), Mat.Gold, FolkBrass, FolkHeadAt + new Vector3(0f, 0.078f, 0.135f), new Vector3(90f, 0f, 0f));
                    BeastKit.Lit(root, "CircletStone", ItemKit.Gem(0.012f, 0.012f, 8), new Color(0.4f, 0.8f, 1f) * 0.9f, FolkHeadAt + new Vector3(0f, 0.078f, 0.138f), new Vector3(90f, 0f, 0f));
                    var rune = new[] { new Vector2(0f, 0.018f), new Vector2(0.012f, 0f), new Vector2(0.004f, -0.004f), new Vector2(0.004f, -0.018f), new Vector2(-0.004f, -0.018f), new Vector2(-0.004f, -0.004f), new Vector2(-0.012f, 0f) };
                    foreach (float s in new[] { -1f, 1f })
                        BeastKit.Lit(root, "PalmRune", BeastKit.Extrude("folkPalmRune", rune, 0.002f, 0.0005f), new Color(0.45f, 0.85f, 1f) * 0.8f, new Vector3(s * 0.31f, 0.77f, 0.13f));
                    BeastKit.Put(root, "Sash", BeastKit.Sweep("folkRuneSash", BeastKit.Curve(7, new Vector3(-0.2f, 1.42f, 0.1f), new Vector3(-0.05f, 1.2f, 0.215f), new Vector3(0.12f, 0.98f, 0.2f), new Vector3(0.2f, 0.9f, 0.12f)), BeastKit.Fill(7, 0.035f), BeastKit.Fill(7, 0.004f), 4, Vector3.forward), Mat.Cloth, new Color(0.6f, 0.7f, 0.9f), Vector3.zero);
                    break;
                }
                case Folk.Barkeep:
                {
                    BeastKit.Put(root, "Hair", HairCap("marta", 0.06f, -0.1f, 0.01f), Mat.Cloth, hair, FolkHeadAt);
                    BeastKit.Put(root, "Hair", BeastKit.Blob("folkMartaBun", new Vector3(0.065f, 0.05f, 0.045f), 12, 8, p => p + p.normalized * 0.004f * Mathf.Sin(Mathf.Atan2(p.x, p.y) * 7f + p.z * 60f)), Mat.Cloth, hair, new Vector3(0f, 1.555f, -0.115f));
                    BeastKit.Put(root, "Kerchief", BeastKit.Shell("folkKerchief", FolkHeadR + Vector3.one * 0.022f, 20f, 90f, -180f, 180f, 0.006f, 20, 5), Mat.Cloth, new Color(0.6f, 0.15f, 0.12f), FolkHeadAt + new Vector3(0f, 0.012f, -0.012f), new Vector3(-12f, 0f, 0f));
                    foreach (float s in new[] { -1f, 1f })
                        BeastKit.Put(root, "Kerchief", BeastKit.Sweep("folkKerchiefTail" + s, BeastKit.Curve(4, new Vector3(0f, 1.67f, -0.15f), new Vector3(s * 0.03f, 1.62f, -0.17f), new Vector3(s * 0.05f, 1.56f, -0.16f)), BeastKit.Taper(4, 0.02f, 0.012f), BeastKit.Fill(4, 0.004f), 4, Vector3.forward), Mat.Cloth, new Color(0.56f, 0.13f, 0.1f), Vector3.zero);
                    BeastKit.Put(root, "Kerchief", BeastKit.Egg(new Vector3(0.024f, 0.02f, 0.018f), 7, 5), Mat.Cloth, new Color(0.5f, 0.12f, 0.1f), new Vector3(0f, 1.67f, -0.148f));
                    var linen = new Color(0.82f, 0.78f, 0.68f);
                    BeastKit.Put(root, "Apron", BeastKit.Drape("folkBarApron", new[] { new Vector2(0.27f, 0.97f), new Vector2(0.29f, 0.8f), new Vector2(0.31f, 0.48f) }, 0f, 116f, 6, 0.014f, 0f, 5, 0.85f, 0.007f, 18, 5), Mat.Cloth, linen, Vector3.zero);
                    BeastKit.Put(root, "Apron", BeastKit.Drape("folkBarBib", new[] { new Vector2(0.25f, 1.32f), new Vector2(0.24f, 1.12f), new Vector2(0.265f, 0.96f) }, 0f, 70f, 2, 0.006f, 0f, 6, 0.85f, 0.006f, 10, 4), Mat.Cloth, linen * 0.97f, Vector3.zero);
                    BeastKit.Put(root, "Towel", BeastKit.Drape("folkTowel", new[] { new Vector2(0.15f, 1.5f), new Vector2(0.27f, 1.43f), new Vector2(0.29f, 1.2f), new Vector2(0.28f, 1.08f) }, 75f, 46f, 3, 0.012f, 0.02f, 13, 0.9f, 0.006f, 10, 6), Mat.Cloth, new Color(0.75f, 0.72f, 0.62f), Vector3.zero);
                    break;
                }
                case Folk.Drinker:
                {
                    var felt = new Color(0.22f, 0.18f, 0.14f);
                    var hatAt = FolkHeadAt + new Vector3(0f, 0.085f, -0.012f);
                    BeastKit.Put(root, "Hat", BeastKit.Sweep("folkSlouchCrown", new[] { Vector3.zero, new Vector3(0.004f, 0.06f, 0f), new Vector3(0.012f, 0.11f, -0.01f) }, new[] { 0.135f, 0.125f, 0.09f }, new[] { 0.142f, 0.13f, 0.095f }, 14, Vector3.forward), Mat.Cloth, felt, hatAt, new Vector3(-5f, 0f, 4f));
                    BeastKit.Put(root, "Brim", BeastKit.Blob("folkSlouchBrim", new Vector3(0.22f, 0.01f, 0.23f), 22, 4, p => { float a = Mathf.Atan2(p.x, p.z); p.y += 0.025f * Mathf.Cos(a) * (new Vector2(p.x, p.z).magnitude / 0.22f) - 0.012f; return p; }), Mat.Cloth, felt * 0.88f, hatAt, new Vector3(-5f, 0f, 4f));
                    BeastKit.Put(root, "Hat", Ring("slouchBand", hatAt + new Vector3(0f, 0.015f, 0f), 0.137f, 0.144f, 0.004f, 0.012f, 18), Mat.Leather, new Color(0.14f, 0.1f, 0.07f), Vector3.zero, new Vector3(-5f, 0f, 4f));
                    BeastKit.Put(root, "Hair", HairCap("hollis", 0.03f, -0.07f, 0f), Mat.Cloth, new Color(0.42f, 0.4f, 0.37f), FolkHeadAt);
                    BeastKit.Put(root, "Beard", BeastKit.Blob("folkStubble", new Vector3(0.086f, 0.055f, 0.07f), 12, 7, p => { if (p.y > 0.01f) p *= 0.9f; return p; }), Mat.Cloth, new Color(0.5f, 0.48f, 0.45f), new Vector3(0f, 1.548f, 0.07f));
                    BeastKit.Put(root, "Patch", BeastKit.Extrude("folkCoatPatch", new[] { new Vector2(-0.055f, -0.05f), new Vector2(0.06f, -0.055f), new Vector2(0.055f, 0.05f), new Vector2(-0.05f, 0.058f) }, 0.006f, 0.002f), Mat.Cloth, new Color(0.38f, 0.3f, 0.18f), new Vector3(-0.1f, 1.12f, 0.19f), new Vector3(0f, -20f, 12f));
                    for (int i = 0; i < 6; i++)
                    {
                        float t = i / 5f;
                        var a = new Vector3(-0.155f + 0.11f * t, 1.065f + 0.11f * t, 0.188f);
                        BeastKit.Put(root, "Patch", BeastKit.Rod(a + new Vector3(0.006f, 0.006f, 0.006f), a + new Vector3(-0.006f, -0.006f, 0.006f), 0.002f, 0.002f, 3), Mat.Cloth, new Color(0.15f, 0.12f, 0.08f), Vector3.zero);
                    }
                    var mug = hand + new Vector3(0f, -0.07f, 0.07f);
                    BeastKit.Put(root, "Tankard", MeshKit.Lathe("folkTankard", new[] { new Vector2(0.001f, 0f), new Vector2(0.058f, 0f), new Vector2(0.06f, 0.012f), new Vector2(0.054f, 0.06f), new Vector2(0.056f, 0.12f), new Vector2(0.06f, 0.135f), new Vector2(0.05f, 0.13f), new Vector2(0.05f, 0.02f) }, 14), Mat.Steel, new Color(0.55f, 0.55f, 0.58f), mug);
                    BeastKit.Put(root, "Tankard", ItemKit.Torus(0.04f, 0.009f, 14, 5, 200f), Mat.Steel, new Color(0.5f, 0.5f, 0.54f), mug + new Vector3(0.055f, 0.07f, 0f), new Vector3(90f, 0f, 80f));
                    BeastKit.Put(root, "Tankard", BeastKit.Blob("folkFroth", new Vector3(0.052f, 0.014f, 0.052f), 12, 4, p => p + Vector3.up * 0.004f * Mathf.Sin(p.x * 120f) * Mathf.Sin(p.z * 110f)), Mat.Cloth, new Color(0.88f, 0.84f, 0.7f), mug + new Vector3(0f, 0.128f, 0f));
                    break;
                }
                case Folk.Lutist:
                {
                    var green = new Color(0.15f, 0.25f, 0.15f);
                    BeastKit.Put(root, "Hair", HairCap("pell", 0.05f, -0.09f, 0.006f), Mat.Cloth, hair, FolkHeadAt);
                    BeastKit.Put(root, "Cap", BeastKit.Blob("folkBeret", new Vector3(0.16f, 0.045f, 0.15f), 18, 7, p => { if (p.y < 0f) p.y *= 0.4f; return p; }), Mat.Cloth, green, FolkHeadAt + new Vector3(0.02f, 0.115f, -0.01f), new Vector3(-6f, 0f, -10f));
                    var plume = MeshKit.Pivot(root, "Feather", FolkHeadAt + new Vector3(0.1f, 0.15f, -0.05f), new Vector3(-20f, 0f, -25f));
                    BeastKit.Put(plume, "Feather", BeastKit.Extrude("folkPlume", new[] { new Vector2(0f, 0f), new Vector2(0.018f, 0.06f), new Vector2(0.02f, 0.16f), new Vector2(0.008f, 0.25f), new Vector2(-0.004f, 0.2f), new Vector2(-0.012f, 0.1f) }, 0.003f, 0.001f), Mat.Cloth, new Color(0.85f, 0.2f, 0.18f), Vector3.zero);
                    var lute = MeshKit.Pivot(root, "LuteBody", new Vector3(0.08f, 1.0f, 0.3f), new Vector3(0f, 0f, 35f));
                    var wood = new Color(0.55f, 0.33f, 0.15f);
                    BeastKit.Put(lute, "LuteBody", BeastKit.Blob("folkLuteBowl", new Vector3(0.18f, 0.23f, 0.11f), 16, 10, p =>
                    {
                        float t = (p.y + 0.23f) / 0.46f;
                        float w = Mathf.Lerp(1f, 0.55f, t * t);
                        p.x *= w;
                        if (p.z > 0f) p.z *= 0.12f;
                        p += new Vector3(0f, 0f, -0.004f * Mathf.Sin(Mathf.Atan2(p.x, -p.z) * 9f));
                        return p;
                    }), Mat.Wood, wood, Vector3.zero);
                    BeastKit.Put(lute, "LuteRose", ItemKit.Torus(0.035f, 0.005f, 16, 4), Mat.Wood, wood * 0.6f, new Vector3(0f, 0.04f, 0.016f), new Vector3(90f, 0f, 0f));
                    BeastKit.Put(lute, "LuteRose", BeastKit.Blob("folkLuteHole", new Vector3(0.03f, 0.03f, 0.003f), 12, 3), Mat.Dark, new Color(0.05f, 0.03f, 0.02f), new Vector3(0f, 0.04f, 0.014f));
                    BeastKit.Put(lute, "LuteNeck", BeastKit.Block(new Vector3(0.05f, 0.42f, 0.03f), 0.008f), Mat.Wood, wood * 0.75f, new Vector3(0f, 0.42f, 0f));
                    BeastKit.Put(lute, "LutePegbox", BeastKit.Block(new Vector3(0.05f, 0.14f, 0.028f), 0.006f), Mat.Wood, wood * 0.65f, new Vector3(0f, 0.66f, -0.04f), new Vector3(-55f, 0f, 0f));
                    for (int k = 0; k < 4; k++)
                        BeastKit.Put(lute, "LuteNeck", BeastKit.Rod(new Vector3(-0.012f + k * 0.008f, -0.1f, 0.018f), new Vector3(-0.012f + k * 0.008f, 0.62f, 0.018f), 0.0012f, 0.0012f, 3), Mat.Steel, new Color(0.85f, 0.82f, 0.7f), Vector3.zero);
                    BeastKit.Put(lute, "LuteBody", BeastKit.Block(new Vector3(0.07f, 0.012f, 0.012f), 0.002f), Mat.Wood, wood * 0.5f, new Vector3(0f, -0.1f, 0.016f));
                    break;
                }
                case Folk.Fiddler:
                {
                    BeastKit.Put(root, "Hair", HairCap("garrow", 0.11f, -0.08f, 0.014f), Mat.Cloth, hair, FolkHeadAt);
                    BeastKit.Put(root, "Beard", BeastKit.Blob("folkGarrowBeard", new Vector3(0.07f, 0.06f, 0.05f), 10, 7, p => { p.y = Mathf.Min(p.y, 0.025f); p.y -= 0.02f * Mathf.Clamp01(-p.y / 0.06f); return p; }), Mat.Cloth, hair * 0.95f, new Vector3(0f, 1.535f, 0.1f));
                    var neckDir = new Vector3(-0.7f, 0.2f, 0.68f).normalized;
                    var board = Vector3.ProjectOnPlane(new Vector3(0.35f, 0.92f, -0.15f), neckDir).normalized;
                    var fiddleTurn = Quaternion.LookRotation(board, neckDir);
                    var fiddleAt = new Vector3(-0.06f, 1.47f, 0.14f) + neckDir * 0.15f;
                    var fiddle = MeshKit.Pivot(root, "Fiddle", fiddleAt, fiddleTurn.eulerAngles);
                    var outline = new Vector2[20];
                    for (int i = 0; i < outline.Length; i++)
                    {
                        float a = i / 20f * Mathf.PI * 2f;
                        float y = Mathf.Cos(a) * 0.15f;
                        float waist = 1f - 0.35f * Mathf.Exp(-y * y / 0.0012f);
                        float lobe = y > 0f ? 0.075f : 0.09f;
                        outline[i] = new Vector2(Mathf.Sin(a) * lobe * waist, y);
                    }
                    var varnish = new Color(0.6f, 0.28f, 0.1f);
                    BeastKit.Put(fiddle, "Fiddle", BeastKit.Extrude("folkFiddle", outline, 0.05f, 0.012f), Mat.Wood, varnish, Vector3.zero);
                    foreach (float s in new[] { -1f, 1f })
                        BeastKit.Put(fiddle, "Fiddle", BeastKit.Sweep("folkFHole" + s, BeastKit.Curve(4, new Vector3(s * 0.03f, 0.03f, 0.026f), new Vector3(s * 0.036f, 0f, 0.026f), new Vector3(s * 0.03f, -0.03f, 0.026f)), BeastKit.Fill(4, 0.003f), BeastKit.Fill(4, 0.0015f), 3), Mat.Dark, new Color(0.04f, 0.02f, 0.01f), Vector3.zero);
                    BeastKit.Put(fiddle, "Fiddle", BeastKit.Block(new Vector3(0.05f, 0.008f, 0.02f), 0.002f), Mat.Wood, new Color(0.8f, 0.7f, 0.5f), new Vector3(0f, -0.01f, 0.034f));
                    BeastKit.Put(fiddle, "FiddleNeck", BeastKit.Block(new Vector3(0.024f, 0.2f, 0.022f), 0.004f), Mat.Wood, new Color(0.12f, 0.08f, 0.06f), new Vector3(0f, 0.24f, 0.01f));
                    BeastKit.Put(fiddle, "FiddleNeck", BeastKit.Horn(0.05f, 0.013f, -300f, 0f, 1, 5, 8), Mat.Wood, varnish * 0.8f, new Vector3(0f, 0.34f, 0.006f));
                    for (int k = 0; k < 4; k++)
                        BeastKit.Put(fiddle, "FiddleNeck", BeastKit.Rod(new Vector3(-0.007f + k * 0.0047f, -0.12f, 0.028f), new Vector3(-0.005f + k * 0.0033f, 0.33f, 0.022f), 0.0009f, 0.0009f, 3), Mat.Steel, new Color(0.8f, 0.8f, 0.75f), Vector3.zero);
                    var frog = new Vector3(0.3f, 1.41f, 0.34f);
                    var bowDir = (frog - (fiddleAt + fiddleTurn * new Vector3(0f, 0.05f, 0.04f))).normalized;
                    var bow = MeshKit.Pivot(root, "Bow", frog - bowDir * 0.28f, Quaternion.LookRotation(Vector3.ProjectOnPlane(-board, bowDir), bowDir).eulerAngles);
                    BeastKit.Put(bow, "Bow", BeastKit.Sweep("folkBowStick", BeastKit.Curve(5, new Vector3(0f, -0.3f, 0f), new Vector3(0f, 0f, -0.012f), new Vector3(0f, 0.3f, 0f)), BeastKit.Taper(5, 0.0045f, 0.006f), BeastKit.Taper(5, 0.0045f, 0.006f), 4), Mat.Wood, new Color(0.35f, 0.18f, 0.08f), Vector3.zero);
                    BeastKit.Put(bow, "Bow", BeastKit.Rod(new Vector3(0f, -0.28f, 0.012f), new Vector3(0f, 0.29f, 0.008f), 0.002f, 0.002f, 3), Mat.Cloth, new Color(0.9f, 0.88f, 0.82f), Vector3.zero);
                    BeastKit.Put(bow, "Bow", BeastKit.Block(new Vector3(0.012f, 0.03f, 0.022f), 0.003f), Mat.Wood, new Color(0.1f, 0.07f, 0.05f), new Vector3(0f, 0.28f, 0.006f));
                    break;
                }
                case Folk.Drummer:
                {
                    var leather = new Color(0.32f, 0.22f, 0.14f);
                    var hatAt = FolkHeadAt + new Vector3(0f, 0.09f, -0.01f);
                    BeastKit.Put(root, "Brim", BeastKit.Blob("folkDrumBrim", new Vector3(0.24f, 0.01f, 0.24f), 22, 4, p => { p.y += 0.02f * Mathf.Abs(p.x) / 0.24f; return p; }), Mat.Leather, leather, hatAt);
                    BeastKit.Put(root, "Hat", BeastKit.Sweep("folkDrumHat", new[] { Vector3.zero, new Vector3(0f, 0.08f, 0f), new Vector3(0f, 0.13f, 0f) }, new[] { 0.13f, 0.125f, 0.1f }, new[] { 0.14f, 0.13f, 0.105f }, 14, Vector3.forward), Mat.Leather, leather, hatAt);
                    BeastKit.Put(root, "Hair", HairCap("tam", 0.05f, -0.06f, 0.004f), Mat.Cloth, hair, FolkHeadAt);
                    var drum = MeshKit.Pivot(root, "DrumRim", new Vector3(-0.2f, 1.1f, 0.3f), new Vector3(80f, 0f, 20f));
                    BeastKit.Put(drum, "DrumRim", BeastKit.Sweep("folkDrumShell", new[] { new Vector3(0f, -0.04f, 0f), Vector3.zero, new Vector3(0f, 0.04f, 0f) }, new[] { 0.23f, 0.232f, 0.23f }, new[] { 0.23f, 0.232f, 0.23f }, 20, Vector3.forward, false), Mat.Wood, new Color(0.5f, 0.3f, 0.15f), Vector3.zero);
                    foreach (float y in new[] { -0.04f, 0.04f })
                        BeastKit.Put(drum, "DrumRim", Ring("drumHoop" + y, new Vector3(0f, y, 0f), 0.236f, 0.236f, 0.009f, 0.012f, 24), Mat.Wood, new Color(0.35f, 0.2f, 0.1f), Vector3.zero);
                    for (int i = 0; i < 10; i++)
                    {
                        float a0 = i * 36f * Mathf.Deg2Rad, a1 = (i * 36f + 18f) * Mathf.Deg2Rad;
                        BeastKit.Put(drum, "DrumRim", BeastKit.Rod(new Vector3(Mathf.Sin(a0) * 0.236f, -0.035f, Mathf.Cos(a0) * 0.236f), new Vector3(Mathf.Sin(a1) * 0.236f, 0.035f, Mathf.Cos(a1) * 0.236f), 0.0025f, 0.0025f, 3), Mat.Cloth, new Color(0.8f, 0.72f, 0.5f), Vector3.zero);
                    }
                    BeastKit.Put(drum, "DrumSkin", BeastKit.Blob("folkDrumHead", new Vector3(0.228f, 0.003f, 0.228f), 20, 3), Mat.Cloth, new Color(0.85f, 0.75f, 0.55f), new Vector3(0f, 0.042f, 0f));
                    var strap = BeastKit.Curve(7, new Vector3(-0.38f, 1.12f, 0.24f), new Vector3(-0.2f, 1.42f, 0.2f), new Vector3(0.12f, 1.5f, 0.08f), new Vector3(0.22f, 1.4f, -0.1f));
                    BeastKit.Put(root, "Strap", BeastKit.Sweep("folkDrumStrap", strap, BeastKit.Fill(7, 0.022f), BeastKit.Fill(7, 0.005f), 4), Mat.Leather, leather * 0.8f, Vector3.zero);
                    var grip = new Vector3(0.306f, 1.016f, 0.418f);
                    var swing = (new Vector3(-0.08f, 1.12f, 0.39f) - grip).normalized;
                    var beater = MeshKit.Pivot(root, "Beater", grip + swing * 0.12f, Quaternion.FromToRotation(Vector3.up, swing).eulerAngles);
                    BeastKit.Put(beater, "Beater", BeastKit.Rod(new Vector3(0f, -0.12f, 0f), new Vector3(0f, 0.24f, 0f), 0.009f, 0.007f, 6), Mat.Wood, new Color(0.55f, 0.4f, 0.24f), Vector3.zero);
                    BeastKit.Put(beater, "Beater", BeastKit.Egg(new Vector3(0.026f, 0.03f, 0.026f), 8, 6), Mat.Cloth, new Color(0.8f, 0.75f, 0.62f), new Vector3(0f, 0.26f, 0f));
                    break;
                }
                case Folk.Tailor:
                {
                    var dark = new Color(0.16f, 0.1f, 0.07f);
                    BeastKit.Put(root, "HairCap", HairCap("vey", 0.085f, -0.03f, 0.003f), Mat.Cloth, dark, FolkHeadAt);
                    BeastKit.Put(root, "Hair", BeastKit.Blob("folkBun", new Vector3(0.07f, 0.06f, 0.06f), 12, 8, p => p + p.normalized * 0.005f * Mathf.Sin(Mathf.Atan2(p.x, p.y) * 6f + p.z * 50f)), Mat.Cloth, dark, new Vector3(0f, 1.72f, -0.1f));
                    for (int k = 0; k < 2; k++)
                        BeastKit.Put(root, "Hair", BeastKit.Rod(new Vector3(-0.07f, 1.7f + k * 0.03f, -0.1f), new Vector3(0.07f, 1.74f + k * 0.03f, -0.12f), 0.003f, 0.003f, 4), Mat.Wood, new Color(0.5f, 0.36f, 0.2f), Vector3.zero);
                    BeastKit.Put(root, "Shawl", BeastKit.Drape("folkShawl", new[] { new Vector2(0.12f, 1.49f), new Vector2(0.2f, 1.46f), new Vector2(0.29f, 1.36f), new Vector2(0.31f, 1.2f) }, 180f, 300f, 10, 0.012f, 0.04f, 17, 0.84f, 0.007f, 32, 5), Mat.Cloth, new Color(0.34f, 0.37f, 0.3f), Vector3.zero);
                    for (int i = 0; i < 16; i++)
                    {
                        float a = (180f + (i / 15f - 0.5f) * 290f) * Mathf.Deg2Rad;
                        var at = new Vector3(Mathf.Sin(a) * 0.31f, 1.19f, Mathf.Cos(a) * 0.31f * 0.84f);
                        BeastKit.Put(root, "Shawl", BeastKit.Rod(at, at + Vector3.down * 0.045f, 0.003f, 0.0015f, 3), Mat.Cloth, new Color(0.28f, 0.31f, 0.25f), Vector3.zero);
                    }
                    BeastKit.Put(root, "Pincushion", BeastKit.Blob("folkPincushion", new Vector3(0.045f, 0.03f, 0.045f), 12, 6, p => p + p.normalized * 0.004f * Mathf.Cos(Mathf.Atan2(p.x, p.z) * 6f)), Mat.Cloth, new Color(0.65f, 0.1f, 0.12f), new Vector3(-0.31f, 0.86f, 0.1f));
                    for (int k = 0; k < 6; k++)
                    {
                        float a = k * 60f * Mathf.Deg2Rad;
                        var at = new Vector3(-0.31f + Mathf.Sin(a) * 0.02f, 0.88f, 0.1f + Mathf.Cos(a) * 0.02f);
                        BeastKit.Put(root, "Pincushion", BeastKit.Rod(at, at + new Vector3(Mathf.Sin(a) * 0.012f, 0.03f, Mathf.Cos(a) * 0.012f), 0.0012f, 0.0012f, 3), Mat.Steel, FolkIron * 1.4f, Vector3.zero);
                        BeastKit.Put(root, "Pincushion", BeastKit.Egg(new Vector3(0.004f, 0.004f, 0.004f), 4, 3), Mat.Cloth, k % 2 == 0 ? new Color(0.9f, 0.85f, 0.3f) : new Color(0.3f, 0.5f, 0.9f), at + new Vector3(Mathf.Sin(a) * 0.012f, 0.03f, Mathf.Cos(a) * 0.012f));
                    }
                    foreach (float s in new[] { -1f, 1f })
                        BeastKit.Put(root, "Tape", BeastKit.Sweep("folkTape" + s, BeastKit.Curve(6, new Vector3(s * 0.05f, 1.5f, -0.07f), new Vector3(s * 0.1f, 1.49f, 0.1f), new Vector3(s * 0.11f, 1.3f, 0.24f), new Vector3(s * 0.1f, s > 0f ? 0.98f : 1.08f, 0.215f)), BeastKit.Fill(6, 0.012f), BeastKit.Fill(6, 0.002f), 4, Vector3.forward), Mat.Cloth, new Color(0.9f, 0.82f, 0.4f), Vector3.zero);
                    break;
                }
                default:
                {
                    var black = new Color(0.08f, 0.08f, 0.1f);
                    var hatAt = FolkHeadAt + new Vector3(0f, 0.1f, -0.01f);
                    BeastKit.Put(root, "Brim", BeastKit.Blob("folkDriverBrim", new Vector3(0.2f, 0.01f, 0.21f), 22, 4, p => { p.y += 0.022f * (p.x * p.x) / 0.04f; return p; }), Mat.Cloth, black, hatAt);
                    BeastKit.Put(root, "Hat", BeastKit.Sweep("folkTopHat", new[] { Vector3.zero, new Vector3(0f, 0.12f, 0f), new Vector3(0f, 0.24f, 0f) }, new[] { 0.12f, 0.116f, 0.13f }, new[] { 0.128f, 0.124f, 0.138f }, 16, Vector3.forward), Mat.Cloth, black, hatAt);
                    BeastKit.Put(root, "Hat", Ring("topHatBand", hatAt + new Vector3(0f, 0.025f, 0f), 0.122f, 0.13f, 0.004f, 0.02f, 18), Mat.Cloth, new Color(0.3f, 0.08f, 0.06f), Vector3.zero);
                    BeastKit.Put(root, "Hair", HairCap("corwin", 0.05f, -0.07f, 0f), Mat.Cloth, new Color(0.2f, 0.16f, 0.12f), FolkHeadAt);
                    BeastKit.Put(root, "Whip", BeastKit.Sweep("folkWhip", BeastKit.Curve(9, hand + new Vector3(0f, 0.02f, 0.02f), hand + new Vector3(0.02f, 0.4f, 0.3f), hand + new Vector3(0.05f, 0.8f, 0.4f), hand + new Vector3(0.1f, 0.75f, 0.7f)), BeastKit.Taper(9, 0.011f, 0.003f), BeastKit.Taper(9, 0.011f, 0.003f), 5), Mat.Leather, new Color(0.25f, 0.16f, 0.1f), Vector3.zero);
                    BeastKit.Put(root, "Scarf", BeastKit.Drape("folkScarf", new[] { new Vector2(0.075f, 1.56f), new Vector2(0.11f, 1.5f), new Vector2(0.13f, 1.45f) }, 0f, 360f, 7, 0.01f, 0f, 19, 0.9f, 0.01f, 22, 3), Mat.Cloth, new Color(0.45f, 0.1f, 0.08f), Vector3.zero);
                    BeastKit.Put(root, "Scarf", BeastKit.Sweep("folkScarfTail", BeastKit.Curve(5, new Vector3(0.06f, 1.47f, 0.12f), new Vector3(0.09f, 1.36f, 0.2f), new Vector3(0.08f, 1.2f, 0.215f)), BeastKit.Taper(5, 0.04f, 0.035f), BeastKit.Fill(5, 0.006f), 4, Vector3.forward), Mat.Cloth, new Color(0.42f, 0.09f, 0.07f), Vector3.zero);
                    break;
                }
            }
        }

        private static void MerchantFigure(Transform root)
        {
            var green = new Color(0.2f, 0.3f, 0.18f);
            var moss = new Color(0.15f, 0.22f, 0.13f);
            var leather = new Color(0.42f, 0.29f, 0.17f);
            var skin = new Color(0.6f, 0.56f, 0.48f);
            BeastKit.Put(root, "Robe", BeastKit.Drape("silasRobe", new[] { new Vector2(0.2f, 1.36f), new Vector2(0.27f, 1.18f), new Vector2(0.31f, 0.8f), new Vector2(0.37f, 0.32f), new Vector2(0.42f, 0.02f) }, 0f, 360f, 12, 0.022f, 0.035f, 23, 0.86f, 0.01f, 40, 8), Mat.Cloth, green, Vector3.zero);
            BeastKit.Put(root, "Robe", BeastKit.Blob("silasShoulders", new Vector3(0.235f, 0.11f, 0.19f), 14, 8, p => { p.z += 0.03f * Mathf.Clamp01(p.y / 0.11f); return p; }), Mat.Cloth, green * 0.95f, new Vector3(0f, 1.33f, 0.01f));
            BeastKit.Put(root, "Robe", Ring("silasBelt", new Vector3(0f, 0.98f, 0f), 0.292f, 0.25f, 0.012f, 0.02f, 20), Mat.Cloth, new Color(0.38f, 0.3f, 0.18f), Vector3.zero);
            var knot = new Vector3(0.1f, 0.98f, 0.24f);
            BeastKit.Put(root, "Robe", BeastKit.Egg(new Vector3(0.026f, 0.022f, 0.02f), 7, 5), Mat.Cloth, new Color(0.36f, 0.28f, 0.17f), knot);
            foreach (float k in new[] { -1f, 1f })
                BeastKit.Put(root, "Robe", BeastKit.Sweep("silasCord" + k, BeastKit.Curve(5, knot, knot + new Vector3(0.02f * k, -0.12f, 0.02f), knot + new Vector3(0.035f * k, -0.3f, 0.012f)), BeastKit.Fill(5, 0.008f), BeastKit.Fill(5, 0.008f), 4), Mat.Cloth, new Color(0.36f, 0.28f, 0.17f), Vector3.zero);
            BeastKit.Put(root, "Mantle", BeastKit.Drape("silasMantle", new[] { new Vector2(0.13f, 1.47f), new Vector2(0.22f, 1.42f), new Vector2(0.3f, 1.3f), new Vector2(0.33f, 1.12f) }, 0f, 360f, 9, 0.016f, 0.05f, 31, 0.88f, 0.009f, 32, 5), Mat.Cloth, moss, Vector3.zero);

            var hoodAt = new Vector3(0f, 1.47f, 0.03f);
            var hoodTilt = new Vector3(14f, 0f, 0f);
            BeastKit.Put(root, "Hood", BeastKit.Shell("silasHood", new Vector3(0.165f, 0.2f, 0.19f), -35f, 90f, 34f, 326f, 0.012f, 24, 10), Mat.Cloth, moss * 0.92f, hoodAt, hoodTilt);
            var lip = BeastKit.Ellipse(new Vector3(0f, 0.02f, 0.16f), new Vector3(0.105f, 0f, -0.035f), new Vector3(0f, 0.15f, 0.02f), 18);
            BeastKit.Put(root, "Hood", BeastKit.Sweep("silasHoodLip", lip, BeastKit.Fill(18, 0.012f), BeastKit.Fill(18, 0.009f), 4, Vector3.forward, false, true), Mat.Cloth, moss * 0.75f, hoodAt, hoodTilt);
            BeastKit.Put(root, "Hood", BeastKit.Sweep("silasHoodPeak", BeastKit.Curve(5, new Vector3(0f, 0.17f, 0.06f), new Vector3(0f, 0.22f, -0.06f), new Vector3(0f, 0.16f, -0.2f), new Vector3(0f, 0.02f, -0.27f)), BeastKit.Taper(5, 0.06f, 0.012f), BeastKit.Taper(5, 0.05f, 0.01f), 8), Mat.Cloth, moss * 0.9f, hoodAt, hoodTilt);
            BeastKit.Put(root, "Face", BeastKit.Blob("silasShadow", new Vector3(0.115f, 0.135f, 0.1f), 12, 8), Mat.Dark, new Color(0.02f, 0.02f, 0.025f), new Vector3(0f, 1.46f, 0.07f));
            foreach (float s in new[] { -1f, 1f })
                BeastKit.Lit(root, s < 0f ? "EyeL" : "EyeR", BeastKit.Egg(new Vector3(0.012f, 0.0075f, 0.006f), 7, 4), new Color(1f, 0.82f, 0.32f) * 1.5f, new Vector3(s * 0.04f, 1.48f, 0.164f), new Vector3(0f, 0f, s * -8f));
            BeastKit.Put(root, "Beard", BeastKit.Blob("silasBeard", new Vector3(0.07f, 0.13f, 0.045f), 10, 8, p =>
            {
                float t = Mathf.Clamp01(-p.y / 0.13f);
                p.x *= 1f - 0.55f * t;
                p.z += 0.03f * t;
                p += new Vector3(p.x, 0f, p.z).normalized * 0.004f * Mathf.Sin(Mathf.Atan2(p.x, p.z) * 9f + p.y * 40f);
                return p;
            }), Mat.Cloth, new Color(0.66f, 0.64f, 0.6f), new Vector3(0f, 1.35f, 0.17f));

            var staffFoot = new Vector3(0.48f, 0f, 0.15f);
            var staff = BeastKit.Curve(12, staffFoot, new Vector3(0.5f, 0.7f, 0.14f), new Vector3(0.46f, 1.4f, 0.16f), new Vector3(0.49f, 2.0f, 0.15f));
            var staffR = new float[12];
            for (int i = 0; i < 12; i++) staffR[i] = Mathf.Lerp(0.028f, 0.022f, i / 11f) * (1f + 0.18f * Mathf.Pow(Mathf.Abs(Mathf.Sin(i * 1.9f)), 6f));
            BeastKit.Put(root, "Staff", BeastKit.Sweep("silasStaff", staff, staffR, staffR, 8), Mat.Wood, new Color(0.38f, 0.27f, 0.17f), Vector3.zero);
            var crook = BeastKit.Curve(8, new Vector3(0.49f, 1.98f, 0.15f), new Vector3(0.5f, 2.2f, 0.15f), new Vector3(0.75f, 2.26f, 0.15f), new Vector3(0.72f, 2.17f, 0.15f));
            BeastKit.Put(root, "Crook", BeastKit.Sweep("silasCrook", crook, BeastKit.Taper(8, 0.022f, 0.014f), BeastKit.Taper(8, 0.022f, 0.014f), 7), Mat.Wood, new Color(0.38f, 0.27f, 0.17f), Vector3.zero);
            BeastKit.Put(root, "Staff", Ring("silasFerrule", staffFoot + Vector3.up * 0.04f, 0.03f, 0.03f, 0.006f, 0.03f, 10), Mat.Steel, FolkIron, Vector3.zero);
            for (int w = 0; w < 4; w++)
                BeastKit.Put(root, "Staff", Ring("silasGrip" + w, staff[6] + new Vector3(0f, -0.08f + w * 0.04f, 0f), 0.026f, 0.026f, 0.006f, 0.014f, 10), Mat.Leather, leather * 0.7f, Vector3.zero);

            var lantern = MeshKit.Pivot(root, "Lantern", new Vector3(0.72f, 1.78f, 0.15f));
            var brass = new Color(0.55f, 0.42f, 0.24f);
            BeastKit.Put(lantern, "Cage", MeshKit.Lathe("silasLanternBase", new[] { new Vector2(0.001f, -0.07f), new Vector2(0.07f, -0.07f), new Vector2(0.075f, -0.05f), new Vector2(0.065f, -0.04f) }, 10), Mat.Steel, brass, Vector3.zero);
            BeastKit.Put(lantern, "Cage", MeshKit.Lathe("silasLanternCap", new[] { new Vector2(0.075f, 0.2f), new Vector2(0.07f, 0.22f), new Vector2(0.03f, 0.27f), new Vector2(0.012f, 0.29f), new Vector2(0.001f, 0.3f) }, 10), Mat.Steel, brass, Vector3.zero);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                var foot = new Vector3(Mathf.Sin(a) * 0.066f, -0.045f, Mathf.Cos(a) * 0.066f);
                BeastKit.Put(lantern, "Cage", BeastKit.Rod(foot, foot + new Vector3(Mathf.Sin(a) * 0.004f, 0.25f, Mathf.Cos(a) * 0.004f), 0.0045f, 0.0045f, 4), Mat.Steel, brass * 0.8f, Vector3.zero);
            }
            BeastKit.Put(lantern, "Cage", ItemKit.Torus(0.022f, 0.005f, 12, 4), Mat.Steel, brass, new Vector3(0f, 0.32f, 0f), new Vector3(0f, 0f, 90f));
            BeastKit.Put(lantern, "Cage", BeastKit.Rod(new Vector3(0f, 0.342f, 0f), new Vector3(0f, 0.39f, 0f), 0.003f, 0.003f, 4), Mat.Steel, FolkIron, Vector3.zero);
            AddFlame(lantern, new Vector3(0f, 0.04f, 0f), 0.45f, new Color(1f, 0.75f, 0.35f), 5f, 9f, true);

            var sleeve = green * 0.9f;
            FolkArm(root, 1f, new Vector3(0.24f, 1.32f, 0.02f), new Vector3(0.36f, 1.08f, 0.1f), new Vector3(0.45f, 1.16f, 0.17f), 1.1f, sleeve, skin, false);
            FolkArm(root, -1f, new Vector3(-0.24f, 1.32f, 0.02f), new Vector3(-0.3f, 1.06f, 0.18f), new Vector3(-0.2f, 0.99f, 0.42f), 1.1f, sleeve, skin, false);

            var pack = MeshKit.Pivot(root, "Pack", new Vector3(0f, 1.0f, -0.4f), new Vector3(-6f, 0f, 0f));
            BeastKit.Put(pack, "Sack", BeastKit.Blob("silasSack", new Vector3(0.23f, 0.28f, 0.15f), 16, 12, p =>
            {
                p += p.normalized * 0.012f * (Mathf.Sin(p.x * 31f) * Mathf.Sin(p.y * 23f + 1f) + 0.5f * Mathf.Sin(p.z * 40f));
                if (p.z > 0.05f) p.z = 0.05f + (p.z - 0.05f) * 0.4f;
                return p;
            }), Mat.Leather, leather, Vector3.zero);
            BeastKit.Put(pack, "Flap", BeastKit.Shell("silasFlap", new Vector3(0.235f, 0.12f, 0.16f), 20f, 90f, 100f, 260f, 0.01f, 14, 5), Mat.Leather, leather * 0.78f, new Vector3(0f, 0.19f, -0.01f));
            BeastKit.Put(pack, "Buckle", ItemKit.Torus(0.026f, 0.006f, 12, 4), Mat.Gold, FolkBrass, new Vector3(0f, 0.1f, -0.158f), new Vector3(90f, 0f, 0f));
            BeastKit.Put(pack, "Strap", BeastKit.Sweep("silasFlapStrap", BeastKit.Curve(5, new Vector3(0f, 0.27f, -0.12f), new Vector3(0f, 0.2f, -0.162f), new Vector3(0f, 0.08f, -0.158f)), BeastKit.Fill(5, 0.02f), BeastKit.Fill(5, 0.004f), 4, Vector3.forward), Mat.Leather, leather * 0.6f, Vector3.zero);
            BeastKit.Put(pack, "Pouch", BeastKit.Blob("silasPouch", new Vector3(0.065f, 0.095f, 0.075f), 10, 7, p => { if (p.y > 0.05f) { p.x *= 0.8f; p.z *= 0.8f; } return p; }), Mat.Leather, leather * 0.9f, new Vector3(0.24f, -0.08f, 0f));
            BeastKit.Put(pack, "Pouch", Ring("silasPouchTie", new Vector3(0.24f, -0.02f, 0f), 0.056f, 0.064f, 0.006f, 0.008f, 12), Mat.Leather, leather * 0.55f, Vector3.zero);
            BeastKit.Put(pack, "Pot", MeshKit.Lathe("silasPot", new[] { new Vector2(0.001f, 0f), new Vector2(0.06f, 0f), new Vector2(0.07f, 0.03f), new Vector2(0.072f, 0.08f), new Vector2(0.078f, 0.09f), new Vector2(0.066f, 0.09f), new Vector2(0.064f, 0.01f) }, 12), Mat.Steel, new Color(0.3f, 0.3f, 0.32f), new Vector3(-0.21f, -0.14f, 0.02f), new Vector3(0f, 0f, 90f));
            BeastKit.Put(pack, "Pot", ItemKit.Torus(0.05f, 0.004f, 12, 4, 180f), Mat.Steel, FolkIron, new Vector3(-0.3f, -0.14f, 0.02f), new Vector3(0f, 90f, 90f));
            BeastKit.Put(pack, "Rope", ItemKit.Torus(0.075f, 0.014f, 16, 5), Mat.Cloth, new Color(0.62f, 0.52f, 0.34f), new Vector3(0.17f, 0.12f, -0.1f), new Vector3(80f, 20f, 0f));
            BeastKit.Put(pack, "Rope", ItemKit.Torus(0.068f, 0.014f, 16, 5), Mat.Cloth, new Color(0.58f, 0.48f, 0.3f), new Vector3(0.175f, 0.115f, -0.12f), new Vector3(76f, 26f, 0f));
            var roll = new[] { new Vector3(-0.27f, 0.34f, 0f), new Vector3(0.27f, 0.34f, 0f) };
            BeastKit.Put(pack, "Roll", BeastKit.Sweep("silasRoll", roll, BeastKit.Fill(2, 0.1f), BeastKit.Fill(2, 0.1f), 14), Mat.Cloth, new Color(0.45f, 0.38f, 0.28f), Vector3.zero);
            var spiral = new Vector3[16];
            for (int i = 0; i < spiral.Length; i++)
            {
                float a = i / 15f * Mathf.PI * 3.6f, r = 0.012f + 0.082f * i / 15f;
                spiral[i] = new Vector3(0f, 0.34f + Mathf.Sin(a) * r, Mathf.Cos(a) * r);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                BeastKit.Put(pack, "Roll", BeastKit.Sweep("silasRollEnd", spiral, BeastKit.Fill(16, 0.006f), BeastKit.Fill(16, 0.006f), 4), Mat.Cloth, new Color(0.34f, 0.28f, 0.2f), new Vector3(s * 0.272f, 0f, 0f));
                BeastKit.Put(pack, "Tie", BeastKit.Sweep("silasRollTie", BeastKit.Ellipse(new Vector3(0f, 0.34f, 0f), new Vector3(0f, 0.104f, 0f), new Vector3(0f, 0f, 0.104f), 14), BeastKit.Fill(14, 0.004f), BeastKit.Fill(14, 0.014f), 4, Vector3.right, false, true), Mat.Leather, leather * 0.55f, new Vector3(s * 0.15f, 0f, 0f));
            }
            BeastKit.Put(pack, "Ladle", BeastKit.Rod(new Vector3(-0.2f, 0.1f, -0.14f), new Vector3(-0.23f, -0.12f, -0.15f), 0.006f, 0.005f, 5), Mat.Wood, new Color(0.5f, 0.36f, 0.22f), Vector3.zero);
            BeastKit.Put(pack, "Ladle", BeastKit.Shell("silasLadleBowl", new Vector3(0.03f, 0.03f, 0.03f), -90f, 0f, -180f, 180f, 0.004f, 10, 4), Mat.Wood, new Color(0.5f, 0.36f, 0.22f), new Vector3(-0.232f, -0.14f, -0.152f), new Vector3(180f, 0f, 0f));
            foreach (float s in new[] { -1f, 1f })
            {
                var strap = BeastKit.Curve(8, new Vector3(s * 0.12f, 1.28f, -0.29f), new Vector3(s * 0.15f, 1.5f, -0.08f), new Vector3(s * 0.17f, 1.42f, 0.2f), new Vector3(s * 0.13f, 1.12f, 0.27f));
                BeastKit.Put(root, "Strap", BeastKit.Sweep("silasStrap" + s, strap, BeastKit.Fill(8, 0.022f), BeastKit.Fill(8, 0.006f), 4, Vector3.forward), Mat.Leather, leather * 0.6f, Vector3.zero);
                BeastKit.Put(root, "Strap", ItemKit.Torus(0.018f, 0.004f, 10, 4), Mat.Gold, FolkBrass, strap[7] + new Vector3(0f, 0.01f, 0.006f), new Vector3(90f, 0f, 0f));
            }
            var silas = FolkIdle.Attach(root, 1.36f, "Hood", "Face", "EyeL", "EyeR", "Beard");
            silas.Who = FolkId.Silas;
            silas.DisplayName = "Silas Crane";
            silas.Trade = "Merchant";
            MeshKit.MergeParts(root);
        }

        private static void FolkKneel(Transform root, Color coat)
        {
            BeastKit.Put(root, "Hem", BeastKit.Blob("folkKneelHem", new Vector3(0.4f, 0.11f, 0.38f), 18, 6, p =>
            {
                float a = Mathf.Atan2(p.x, p.z);
                p += new Vector3(p.x, 0f, p.z).normalized * 0.012f * Mathf.Sin(a * 9f) * Mathf.Clamp01(-p.y / 0.11f + 0.5f);
                p.y = Mathf.Max(p.y, -0.06f);
                return p;
            }), Mat.Cloth, coat * 0.92f, new Vector3(0f, 0.15f, 0.02f));
            foreach (float s in new[] { -1f, 1f })
            {
                BeastKit.Put(root, "Shin", BeastKit.Sweep("folkKneelShin" + s, BeastKit.Curve(5, new Vector3(s * 0.12f, 0.13f, 0.04f), new Vector3(s * 0.125f, 0.11f, -0.2f), new Vector3(s * 0.13f, 0.1f, -0.42f)), new[] { 0.08f, 0.08f, 0.074f, 0.066f, 0.06f }, new[] { 0.07f, 0.07f, 0.066f, 0.06f, 0.055f }, 9), Mat.Cloth, coat * 0.85f, Vector3.zero);
                BeastKit.Put(root, "Sole", BeastKit.Blob("folkKneelSole", new Vector3(0.045f, 0.07f, 0.03f), 9, 6), Mat.Leather, new Color(0.22f, 0.15f, 0.1f), new Vector3(s * 0.13f, 0.09f, -0.47f), new Vector3(-12f, 0f, 0f));
            }
            var red = new Color(0.45f, 0.08f, 0.1f);
            BeastKit.Put(root, "Cushion", BeastKit.Blob("folkCushion", new Vector3(0.32f, 0.055f, 0.25f), 16, 6, p =>
            {
                float sq = Mathf.Max(Mathf.Abs(p.x) / 0.32f, Mathf.Abs(p.z) / 0.25f);
                p.x *= 1f + 0.18f * (1f - sq);
                p.z *= 1f + 0.18f * (1f - sq);
                return p;
            }), Mat.Cloth, red, new Vector3(0f, 0.05f, 0.02f));
            foreach (float cx in new[] { -0.3f, 0.3f })
                foreach (float cz in new[] { -0.22f, 0.26f })
                {
                    MeshKit.Part(root, "Tassel", BeastKit.Egg(new Vector3(0.012f, 0.012f, 0.012f), 6, 4), Mat.Gold, new Vector3(cx, 0.06f, cz));
                    MeshKit.Part(root, "Tassel", BeastKit.Rod(new Vector3(cx, 0.055f, cz), new Vector3(cx * 1.08f, 0.01f, cz * 1.08f), 0.01f, 0.004f, 5), Mat.Gold, Vector3.zero);
                }
            var censerAt = new Vector3(0.55f, 0f, 0.3f);
            MeshKit.Part(root, "CenserFoot", MeshKit.Lathe("folkCenserFoot", new[] { new Vector2(0.001f, 0f), new Vector2(0.065f, 0f), new Vector2(0.06f, 0.012f), new Vector2(0.025f, 0.03f), new Vector2(0.02f, 0.055f) }, 12), Mat.Gold, censerAt);
            MeshKit.Part(root, "Censer", MeshKit.Lathe("folkCenserBowl", new[] { new Vector2(0.02f, 0f), new Vector2(0.075f, 0.03f), new Vector2(0.09f, 0.08f), new Vector2(0.085f, 0.1f) }, 14), Mat.Gold, censerAt + Vector3.up * 0.05f);
            MeshKit.Part(root, "Censer", MeshKit.Lathe("folkCenserLid", new[] { new Vector2(0.088f, 0f), new Vector2(0.07f, 0.04f), new Vector2(0.035f, 0.075f), new Vector2(0.012f, 0.09f), new Vector2(0.001f, 0.1f) }, 14), Mat.Gold, censerAt + Vector3.up * 0.15f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                MeshKit.Part(root, "Censer", BeastKit.Egg(new Vector3(0.009f, 0.014f, 0.004f), 5, 3), Mat.Dark, censerAt + new Vector3(Mathf.Sin(a) * 0.068f, 0.19f, Mathf.Cos(a) * 0.068f), new Vector3(0f, i * 60f, 0f));
            }
            BeastKit.Lit(root, "Coals", BeastKit.Blob("folkCoals", new Vector3(0.05f, 0.015f, 0.05f), 9, 4, p => p + Vector3.up * 0.006f * Mathf.Sin(p.x * 120f + p.z * 90f)), new Color(1f, 0.5f, 0.2f) * 1.1f, censerAt + Vector3.up * 0.155f);
        }
    }
}
