using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        private static void ArmourStand(Spot s)
        {
            string wood = Tinted(Mat.Wood, Hue.Ebony), plate = Tinted(Mat.Steel, new Color(0.62f, 0.62f, 0.66f)), dark = Tinted(Mat.Steel, new Color(0.3f, 0.3f, 0.33f));
            string gold = Tinted(Mat.Gold, Hue.Gilt * 0.75f);
            s.Box(wood, 0f, 0.05f, 0f, 0.7f, 0.1f, 0.7f);
            s.Rod(wood, new Vector3(0f, 0.1f, 0f), new Vector3(0f, 1.95f, 0f), 0.035f);
            var torso = MeshKit.Lathe("standTorso", new[]
            {
                new Vector2(0.2f, 0f), new Vector2(0.24f, 0.12f), new Vector2(0.21f, 0.3f), new Vector2(0.25f, 0.5f), new Vector2(0.27f, 0.62f), new Vector2(0.18f, 0.7f), new Vector2(0.07f, 0.72f),
            }, 14);
            s.Put(torso, plate, new Vector3(0f, 1.0f, 0f), Vector3.zero, new Vector3(1.15f, 1f, 0.75f));
            s.Box(gold, 0f, 1.52f, 0.17f, 0.04f, 0.42f, 0.04f, 8f, 0f, 0f);
            for (int i = 0; i < 4; i++)
                s.Put(MeshKit.Lathe("standTasset" + i, new[] { new Vector2(0.24f + i * 0.015f, 0f), new Vector2(0.255f + i * 0.015f, -0.09f) }, 14, false), plate, new Vector3(0f, 1.0f - i * 0.075f, 0f), Vector3.zero, new Vector3(1.15f, 1f, 0.78f));
            foreach (float side in new[] { -1f, 1f })
            {
                var sh = new Vector3(side * 0.33f, 1.66f, 0f);
                for (int k = 0; k < 3; k++)
                    s.Put(MeshKit.Ball(0.17f - k * 0.02f, 10, 6), k == 0 ? plate : dark, sh + new Vector3(side * k * 0.03f, -k * 0.08f, 0f), new Vector3(0f, 0f, side * -25f), new Vector3(1f, 0.55f, 1f));
                s.Put(MeshKit.Cylinder(0.075f, 0.065f, 0.5f, 10), plate, sh + new Vector3(side * 0.05f, -0.1f, 0f), new Vector3(0f, 0f, 180f + side * -8f), Vector3.one);
                s.Put(MeshKit.Ball(0.07f, 8, 6), dark, sh + new Vector3(side * 0.09f, -0.62f, 0.03f), Vector3.zero, new Vector3(1f, 1.2f, 1.1f));
                s.Put(MeshKit.Cylinder(0.08f, 0.065f, 0.55f, 10), plate, new Vector3(side * 0.12f, 0.12f, 0.02f), Vector3.zero, Vector3.one);
                s.Box(dark, side * 0.12f, 0.06f, 0.1f, 0.12f, 0.08f, 0.24f);
            }
            var helm = MeshKit.Lathe("standHelm", new[]
            {
                new Vector2(0.14f, 0f), new Vector2(0.15f, 0.1f), new Vector2(0.155f, 0.2f), new Vector2(0.13f, 0.3f), new Vector2(0.06f, 0.36f), new Vector2(0f, 0.37f),
            }, 14);
            s.Put(helm, plate, new Vector3(0f, 1.74f, 0f), Vector3.zero, Vector3.one);
            s.Box(Mat.Dark, 0f, 1.92f, 0.145f, 0.2f, 0.025f, 0.03f);
            for (int k = 0; k < 4; k++) s.Box(Mat.Dark, 0f, 1.84f - k * 0.035f, 0.15f, 0.12f, 0.012f, 0.02f);
            s.Box(gold, 0f, 2.0f, 0f, 0.03f, 0.3f, 0.34f);
            string plume = Tinted(Mat.Cloth, Hue.Velvet * 1.6f);
            for (int k = 0; k < 7; k++)
            {
                float a = k * 0.32f;
                s.Box(plume, 0f, 2.12f + Mathf.Sin(a) * 0.12f, -0.02f - k * 0.075f, 0.06f, 0.06f, 0.12f, -k * 14f, 0f, 0f);
            }
            var shield = new Vector3(-0.62f, 0.55f, 0.15f);
            var kite = MeshKit.Lathe("standKite", new[] { new Vector2(0f, -0.48f), new Vector2(0.2f, -0.2f), new Vector2(0.27f, 0.15f), new Vector2(0.25f, 0.3f), new Vector2(0f, 0.32f) }, 4);
            s.Put(kite, Tinted(Mat.Cloth, new Color(0.12f, 0.16f, 0.36f)), shield, new Vector3(-14f, 25f, 0f), new Vector3(1f, 1f, 0.12f));
            s.Put(kite, gold, shield + new Vector3(0.006f, 0f, 0.012f), new Vector3(-14f, 25f, 0f), new Vector3(0.45f, 0.55f, 0.13f));
            var pole = new Vector3(0.62f, 0f, -0.1f);
            s.Rod(wood, pole, pole + new Vector3(-0.12f, 2.6f, 0.05f), 0.025f);
            var head = pole + new Vector3(-0.12f, 2.35f, 0.05f);
            s.Box(Tinted(Mat.Steel, new Color(0.55f, 0.55f, 0.58f)), head.x + 0.08f, head.y, head.z, 0.2f, 0.26f, 0.02f, 0f, 0f, -3f);
            s.Put(MeshKit.Lathe("halberdSpike", new[] { new Vector2(0.025f, 0f), new Vector2(0f, 0.3f) }, 4), plate, head + Vector3.up * 0.2f, Vector3.zero, Vector3.one);
        }

        private static void BanquetTable(Spot s)
        {
            string wood = Tinted(Mat.Wood, new Color(0.36f, 0.22f, 0.13f)), cloth = Tinted(Mat.Cloth, new Color(0.82f, 0.78f, 0.68f)), gold = Tinted(Mat.Gold, Hue.Gilt * 0.7f);
            const float top = 0.82f, z = 0.35f;
            s.Box(wood, 0f, top, z, 2.8f, 0.07f, 0.95f);
            foreach (float x in new[] { -1.25f, 1.25f })
                foreach (float dz in new[] { -0.36f, 0.36f })
                    s.Put(MeshKit.Lathe("banquetLeg", new[] { new Vector2(0.05f, 0f), new Vector2(0.07f, 0.1f), new Vector2(0.04f, 0.3f), new Vector2(0.08f, 0.5f), new Vector2(0.045f, 0.7f), new Vector2(0.06f, 0.79f) }, 8), wood, new Vector3(x, 0f, z + dz), Vector3.zero, Vector3.one);
            s.Box(cloth, 0.2f, top + 0.04f, z, 2.2f, 0.012f, 1.0f);
            s.Box(cloth, 0.2f, top - 0.2f, z + 0.5f, 2.2f, 0.42f, 0.012f, 4f, 0f, 0f);
            s.Box(Tinted(Mat.Cloth, Hue.Velvet), 0.2f, top + 0.05f, z, 2.2f, 0.01f, 0.28f);
            var goblet = MeshKit.Lathe("banquetGoblet", new[] { new Vector2(0f, 0f), new Vector2(0.04f, 0f), new Vector2(0.01f, 0.02f), new Vector2(0.01f, 0.08f), new Vector2(0.035f, 0.1f), new Vector2(0.04f, 0.16f), new Vector2(0f, 0.14f) }, 8);
            for (int i = 0; i < 6; i++)
            {
                float x = -1.1f + i * 0.42f;
                bool fallen = i % 3 == 1;
                s.Put(goblet, gold, new Vector3(x, top + (fallen ? 0.08f : 0.045f), z + (i % 2 == 0 ? -0.25f : 0.25f)), fallen ? new Vector3(0f, s.R(0f, 360f), 90f) : Vector3.zero, Vector3.one);
                if (fallen) s.Box(Tinted(Mat.Cloth, new Color(0.35f, 0.04f, 0.06f)), x + 0.1f, top + 0.047f, z + (i % 2 == 0 ? -0.2f : 0.2f), 0.22f, 0.004f, 0.14f, 0f, s.R(0f, 90f), 0f);
            }
            var plate = MeshKit.Lathe("banquetPlate", new[] { new Vector2(0f, 0f), new Vector2(0.12f, 0f), new Vector2(0.18f, 0.03f), new Vector2(0f, 0.012f) }, 12);
            s.Put(plate, gold, new Vector3(0f, top + 0.045f, z), Vector3.zero, Vector3.one * 1.6f);
            s.Put(MeshKit.Ball(0.16f, 10, 6), Tinted(Mat.Leather, new Color(0.42f, 0.22f, 0.12f)), new Vector3(0f, top + 0.14f, z), new Vector3(0f, 20f, 0f), new Vector3(1.3f, 0.75f, 0.95f));
            s.Bone(new Vector3(-0.18f, top + 0.16f, z + 0.05f), new Vector3(-0.42f, top + 0.3f, z + 0.12f), 0.8f);
            s.Bone(new Vector3(0.15f, top + 0.14f, z - 0.05f), new Vector3(0.38f, top + 0.27f, z - 0.14f), 0.8f);
            for (int i = 0; i < 5; i++)
                s.Put(MeshKit.Ball(0.04f, 6, 4), Tinted(Mat.Leather, new Color(0.35f, 0.28f, 0.45f)), new Vector3(0.7f + s.R(-0.06f, 0.06f), top + 0.08f + (i == 4 ? 0.06f : 0f), z - 0.1f + s.R(-0.06f, 0.06f)), Vector3.zero, Vector3.one);
            s.Put(plate, gold, new Vector3(0.7f, top + 0.045f, z - 0.1f), Vector3.zero, Vector3.one);
            foreach (float x in new[] { -0.75f, 1.15f })
            {
                s.Put(MeshKit.Lathe("banquetStick", new[] { new Vector2(0.06f, 0f), new Vector2(0.015f, 0.04f), new Vector2(0.012f, 0.22f), new Vector2(0.04f, 0.25f), new Vector2(0.02f, 0.27f) }, 8), gold, new Vector3(x, top + 0.04f, z + 0.05f), Vector3.zero, Vector3.one);
                s.Candle(new Vector3(x, top + 0.31f, z + 0.05f), 0.16f, 0.018f);
            }
            var chair = new Vector3(0.95f, 0f, z + 1.05f);
            s.Box(wood, chair.x, 0.25f, chair.z, 0.5f, 0.05f, 0.5f, 0f, 30f, 82f);
            s.Box(wood, chair.x - 0.22f, 0.5f, chair.z + 0.2f, 0.05f, 0.95f, 0.45f, 0f, 30f, 82f);
            s.Box(Tinted(Mat.Cloth, Hue.Velvet), chair.x + 0.02f, 0.26f, chair.z, 0.4f, 0.04f, 0.4f, 0f, 30f, 82f);
            for (int i = 0; i < 4; i++)
                s.Rod(wood, chair + new Vector3(0.05f, 0.25f + (i % 2) * 0.4f, -0.2f + (i / 2) * 0.4f), chair + new Vector3(0.45f, 0.3f + (i % 2) * 0.4f, -0.2f + (i / 2) * 0.4f), 0.022f);
        }

        private static void SilentHarp(Spot s)
        {
            string gold = Tinted(Mat.Gold, Hue.Gilt * 0.8f), wood = Tinted(Mat.Wood, new Color(0.42f, 0.25f, 0.14f));
            s.Box(wood, 0f, 0.06f, 0.1f, 0.9f, 0.12f, 0.5f);
            var foot = new Vector3(0.35f, 0.12f, 0.1f);
            var pillarTop = new Vector3(0.35f, 2.05f, 0.1f);
            s.Put(MeshKit.Lathe("harpPillar", new[] { new Vector2(0.07f, 0f), new Vector2(0.05f, 0.15f), new Vector2(0.045f, 1.6f), new Vector2(0.07f, 1.72f), new Vector2(0.09f, 1.82f), new Vector2(0.05f, 1.93f) }, 10), gold, foot, Vector3.zero, Vector3.one);
            s.Put(MeshKit.Ball(0.09f, 8, 6), gold, pillarTop, Vector3.zero, Vector3.one);
            var box0 = new Vector3(-0.3f, 0.12f, 0.1f);
            var box1 = new Vector3(0.28f, 1.95f, 0.1f);
            var dir = (box1 - box0).normalized;
            s.Put(MeshKit.Lathe("harpSoundbox", new[] { new Vector2(0.03f, 0f), new Vector2(0.14f, 0.1f), new Vector2(0.11f, 1.2f), new Vector2(0.06f, 1.8f), new Vector2(0.02f, 1.9f) }, 8), wood, box0, Quaternion.FromToRotation(Vector3.up, dir), new Vector3(1f, (box1 - box0).magnitude / 1.9f, 0.7f));
            Vector3 Neck(float t) => new Vector3(Mathf.Lerp(0.3f, -0.22f, t), 2.05f + Mathf.Sin(t * Mathf.PI) * 0.18f - t * 0.75f + Mathf.Sin(t * Mathf.PI * 2f) * 0.06f, 0.1f);
            for (int i = 0; i < 12; i++) s.Rod(gold, Neck(i / 12f), Neck((i + 1) / 12f), 0.04f, 6);
            s.Put(MeshKit.Ball(0.07f, 8, 6), gold, Neck(1f), Vector3.zero, new Vector3(1f, 1.4f, 1f));
            string str = Tinted(Mat.Gold, new Color(0.95f, 0.9f, 0.75f));
            for (int i = 1; i < 15; i++)
            {
                float t = i / 15f;
                var top = Neck(t);
                var bottom = box0 + dir * ((top.x - box0.x) / dir.x);
                if (i % 5 == 3)
                {
                    s.Rod(str, top, top + Vector3.down * s.R(0.15f, 0.35f) + Vector3.forward * 0.04f, 0.003f, 3);
                    s.Rod(str, bottom, bottom + Vector3.up * s.R(0.1f, 0.25f) + Vector3.forward * 0.05f, 0.003f, 3);
                }
                else s.Rod(str, top, bottom, 0.003f, 3);
            }
            s.Box(Tinted(Mat.Cloth, Hue.Velvet), -0.45f, 0.22f, 0.55f, 0.42f, 0.05f, 0.42f);
            s.Box(wood, -0.45f, 0.1f, 0.55f, 0.36f, 0.18f, 0.36f);
            s.Box(Tinted(Mat.Cloth, new Color(0.85f, 0.8f, 0.66f)), -0.4f, 0.27f, 0.55f, 0.2f, 0.01f, 0.26f, 0f, 20f, 0f);
        }

        private static void CelestialGlobe(Spot s)
        {
            string wood = Tinted(Mat.Wood, new Color(0.3f, 0.18f, 0.1f)), brass = Tinted(Mat.Gold, new Color(0.72f, 0.55f, 0.3f)), gold = Tinted(Mat.Gold, Hue.Gilt);
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120f) * Mathf.Deg2Rad;
                var f = new Vector3(Mathf.Sin(a) * 0.42f, 0f, Mathf.Cos(a) * 0.42f + 0.1f);
                s.Rod(wood, f + Vector3.up * 0.05f, new Vector3(0f, 0.55f, 0.1f), 0.035f);
                s.Put(MeshKit.Ball(0.05f, 6, 4), brass, f + Vector3.up * 0.04f, Vector3.zero, new Vector3(1.3f, 0.8f, 1.3f));
            }
            s.Put(MeshKit.Lathe("globeStem", new[] { new Vector2(0.07f, 0f), new Vector2(0.04f, 0.1f), new Vector2(0.06f, 0.2f), new Vector2(0.035f, 0.35f), new Vector2(0.08f, 0.42f) }, 10), wood, new Vector3(0f, 0.5f, 0.1f), Vector3.zero, Vector3.one);
            var c = new Vector3(0f, 1.38f, 0.1f);
            s.Put(MeshKit.Lathe("globeHorizon", new[] { new Vector2(0.48f, -0.02f), new Vector2(0.56f, -0.02f), new Vector2(0.56f, 0.02f), new Vector2(0.48f, 0.02f) }, 24, false), wood, c, Vector3.zero, Vector3.one);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f * Mathf.Deg2Rad;
                s.Rod(wood, new Vector3(Mathf.Sin(a) * 0.52f, 0.92f, c.z + Mathf.Cos(a) * 0.52f), new Vector3(Mathf.Sin(a) * 0.52f, c.y, c.z + Mathf.Cos(a) * 0.52f), 0.02f);
            }
            var band = MeshKit.Lathe("globeBand", new[] { new Vector2(0.42f, -0.012f), new Vector2(0.44f, -0.012f), new Vector2(0.44f, 0.012f), new Vector2(0.42f, 0.012f) }, 28, false);
            var tilt = Quaternion.Euler(0f, 0f, 23f);
            s.Put(band, brass, c, tilt * Quaternion.Euler(90f, 0f, 0f), Vector3.one);
            s.Put(band, brass, c, tilt * Quaternion.Euler(90f, 90f, 0f), Vector3.one);
            s.Put(band, gold, c, tilt * Quaternion.Euler(0f, 0f, 0f), new Vector3(0.96f, 1f, 0.96f));
            s.Put(band, brass, c, tilt * Quaternion.Euler(-23f, 0f, 0f), new Vector3(0.9f, 1f, 0.9f));
            s.Put(band, brass, c, tilt * Quaternion.Euler(23f, 0f, 0f), new Vector3(0.9f, 1f, 0.9f));
            s.Put(band, gold, c, tilt * Quaternion.Euler(90f, 45f, 0f), new Vector3(1.08f, 1f, 1.08f));
            s.Rod(brass, c + tilt * Vector3.down * 0.6f, c + tilt * Vector3.up * 0.6f, 0.012f, 5);
            s.Put(MeshKit.Ball(0.14f, 12, 8), gold, c, Vector3.zero, Vector3.one);
            s.Glow(MeshKit.Ball(0.05f, 8, 6), new Color(1f, 0.82f, 0.45f) * 1.1f, c.x, c.y, c.z);
            var moon = c + tilt * Quaternion.Euler(0f, 40f, 0f) * new Vector3(0.43f, 0f, 0f);
            s.Put(MeshKit.Ball(0.045f, 8, 6), Tinted(Mat.Marble, new Color(0.82f, 0.82f, 0.86f)), moon, Vector3.zero, Vector3.one);
            s.Put(MeshKit.Ball(0.03f, 8, 6), Tinted(Mat.Leather, new Color(0.62f, 0.2f, 0.12f)), c + tilt * Quaternion.Euler(0f, 160f, 0f) * new Vector3(0.43f, 0f, 0f), Vector3.zero, Vector3.one);
        }

        private static void GildedBirdcage(Spot s)
        {
            string gold = Tinted(Mat.Gold, Hue.Gilt * 0.8f);
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120f + 60f) * Mathf.Deg2Rad;
                s.Rod(gold, new Vector3(Mathf.Sin(a) * 0.38f, 0.02f, 0.1f + Mathf.Cos(a) * 0.38f), new Vector3(0f, 0.35f, 0.1f), 0.02f, 5);
            }
            s.Put(MeshKit.Lathe("cageStem", new[] { new Vector2(0.04f, 0f), new Vector2(0.025f, 0.1f), new Vector2(0.03f, 0.7f), new Vector2(0.06f, 0.8f), new Vector2(0.03f, 0.9f), new Vector2(0.22f, 0.95f) }, 10), gold, new Vector3(0f, 0.3f, 0.1f), Vector3.zero, Vector3.one);
            var floor = new Vector3(0f, 1.26f, 0.1f);
            s.Put(MeshKit.Cylinder(0.36f, 0.36f, 0.05f, 16), gold, floor, Vector3.zero, Vector3.one);
            const int bars = 16;
            for (int i = 0; i < bars; i++)
            {
                float a = i * Mathf.PI * 2f / bars;
                if (i == 2 || i == 3) continue;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var prev = floor + dir * 0.35f;
                for (int k = 1; k <= 6; k++)
                {
                    float t = k / 6f;
                    float r = t < 0.55f ? 0.35f : 0.35f * Mathf.Cos((t - 0.55f) / 0.45f * Mathf.PI * 0.5f);
                    float y = t < 0.55f ? t / 0.55f * 0.5f : 0.5f + Mathf.Sin((t - 0.55f) / 0.45f * Mathf.PI * 0.5f) * 0.3f;
                    var next = floor + dir * r + Vector3.up * y;
                    s.Rod(gold, prev, next, 0.008f, 3);
                    prev = next;
                }
            }
            foreach (float y in new[] { 0.18f, 0.5f })
                s.Put(MeshKit.Lathe("cageHoop", new[] { new Vector2(0.34f, -0.01f), new Vector2(0.36f, -0.01f), new Vector2(0.36f, 0.01f), new Vector2(0.34f, 0.01f) }, 16, false), gold, floor + Vector3.up * y, Vector3.zero, Vector3.one);
            s.Put(MeshKit.Ball(0.05f, 8, 6), gold, floor + Vector3.up * 0.84f, Vector3.zero, Vector3.one);
            s.Put(MeshKit.Lathe("cageRing", new[] { new Vector2(0.05f, -0.008f), new Vector2(0.065f, -0.008f), new Vector2(0.065f, 0.008f), new Vector2(0.05f, 0.008f) }, 10, false), gold, floor + Vector3.up * 0.95f, new Vector3(90f, 0f, 0f), Vector3.one);
            float da = 2.5f * Mathf.PI * 2f / bars;
            var hinge = floor + new Vector3(Mathf.Cos(da - 0.2f), 0f, Mathf.Sin(da - 0.2f)) * 0.35f;
            s.Box(gold, hinge.x + 0.12f, hinge.y + 0.2f, hinge.z + 0.12f, 0.2f, 0.32f, 0.01f, 0f, -60f, 0f);
            s.Rod(gold, floor + new Vector3(-0.25f, 0.24f, 0f), floor + new Vector3(0.25f, 0.24f, 0f), 0.01f, 4);
            string bone = Tinted(Mat.Bone, Hue.OldBone);
            var bird = floor + new Vector3(0f, 0.3f, 0f);
            s.Put(MeshKit.Ball(0.04f, 6, 5), bone, bird + new Vector3(0f, 0.05f, 0.02f), Vector3.zero, new Vector3(0.9f, 1f, 1.1f));
            s.Put(MeshKit.Cylinder(0.012f, 0.001f, 0.06f, 4), bone, bird + new Vector3(0f, 0.06f, 0.06f), new Vector3(80f, 0f, 0f), Vector3.one);
            for (int r = 0; r < 4; r++) s.Box(bone, 0f, bird.y - 0.01f - r * 0.018f, bird.z - 0.01f, 0.05f - r * 0.005f, 0.006f, 0.05f);
            s.Box(bone, 0f, bird.y - 0.06f, bird.z - 0.07f, 0.04f, 0.004f, 0.08f, 20f, 0f, 0f);
            for (int i = 0; i < 5; i++) s.Box(Tinted(Mat.Cloth, new Color(0.25f, 0.22f, 0.2f)), s.R(-0.2f, 0.2f), floor.y + 0.055f, floor.z + s.R(-0.2f, 0.2f), 0.05f, 0.004f, 0.012f, 0f, s.R(0f, 180f), 0f);
        }

        private static void TapestryLoom(Spot s)
        {
            string wood = Tinted(Mat.Wood, new Color(0.4f, 0.26f, 0.15f));
            foreach (float x in new[] { -0.95f, 0.95f })
            {
                s.Box(wood, x, 1.15f, -0.1f, 0.1f, 2.3f, 0.1f);
                s.Box(wood, x, 0.05f, -0.1f, 0.12f, 0.1f, 0.7f);
            }
            s.Put(MeshKit.Cylinder(0.06f, 0.06f, 2.0f, 10), wood, new Vector3(-1f, 2.15f, -0.1f), new Vector3(0f, 0f, -90f), Vector3.one);
            s.Put(MeshKit.Cylinder(0.08f, 0.08f, 2.0f, 10), wood, new Vector3(-1f, 0.45f, -0.1f), new Vector3(0f, 0f, -90f), Vector3.one);
            s.Box(wood, 0f, 1.35f, -0.04f, 1.9f, 0.06f, 0.05f);
            var stripes = new[] { new Color(0.42f, 0.07f, 0.1f), new Color(0.75f, 0.55f, 0.22f), new Color(0.1f, 0.15f, 0.32f), new Color(0.42f, 0.07f, 0.1f), new Color(0.2f, 0.28f, 0.16f), new Color(0.75f, 0.55f, 0.22f) };
            for (int i = 0; i < stripes.Length; i++)
                s.Box(Tinted(Mat.Cloth, stripes[i]), 0f, 0.56f + i * 0.12f, -0.1f, 1.76f, 0.12f, 0.02f);
            for (int i = 0; i < 9; i++)
            {
                float x = -0.7f + i * 0.175f;
                s.Box(Tinted(Mat.Cloth, Hue.Gilt * 0.7f), x, 0.86f, -0.088f, 0.07f, 0.07f, 0.01f, 0f, 0f, 45f);
            }
            for (int i = 0; i < 30; i++)
            {
                float x = -0.87f + i * 0.06f;
                s.Rod(Tinted(Mat.Cloth, new Color(0.85f, 0.8f, 0.68f)), new Vector3(x, 1.28f, -0.1f), new Vector3(x, 2.1f, -0.1f), 0.003f, 3);
            }
            s.Box(wood, 0.1f, 1.3f, 0.0f, 0.38f, 0.03f, 0.07f);
            s.Put(MeshKit.Cylinder(0.025f, 0.025f, 0.24f, 8), Tinted(Mat.Cloth, stripes[2]), new Vector3(-0.02f, 1.3f, 0.0f), new Vector3(0f, 0f, -90f), Vector3.one);
            var stool = new Vector3(0.1f, 0f, 0.75f);
            s.Put(MeshKit.Cylinder(0.22f, 0.22f, 0.05f, 12), wood, stool + Vector3.up * 0.45f, Vector3.zero, Vector3.one);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                s.Rod(wood, stool + new Vector3(Mathf.Sin(a) * 0.22f, 0f, Mathf.Cos(a) * 0.22f), stool + new Vector3(Mathf.Sin(a) * 0.12f, 0.45f, Mathf.Cos(a) * 0.12f), 0.02f);
            }
            var rack = new Vector3(1.4f, 0f, 0.2f);
            s.Box(wood, rack.x, 0.5f, rack.z, 0.08f, 1f, 0.08f);
            for (int i = 0; i < 4; i++)
            {
                s.Rod(wood, rack + new Vector3(0f, 0.3f + i * 0.18f, 0f), rack + new Vector3(0f, 0.36f + i * 0.18f, 0.2f), 0.01f, 4);
                s.Put(MeshKit.Ball(0.06f, 8, 5), Tinted(Mat.Cloth, stripes[i]), rack + new Vector3(0f, 0.36f + i * 0.18f, 0.16f), new Vector3(90f, 0f, 0f), new Vector3(1f, 1.4f, 1f));
            }
            var ball = new Vector3(-0.6f, 0.07f, 0.55f);
            s.Put(MeshKit.Ball(0.07f, 8, 6), Tinted(Mat.Cloth, stripes[0]), ball, Vector3.zero, Vector3.one);
            s.Rod(Tinted(Mat.Cloth, stripes[0]), ball, new Vector3(-0.2f, 0.01f, 0.4f), 0.004f, 3);
            s.Rod(Tinted(Mat.Cloth, stripes[0]), new Vector3(-0.2f, 0.01f, 0.4f), new Vector3(-0.35f, 0.6f, -0.08f), 0.004f, 3);
        }

        private static void OrganPipes(Spot s)
        {
            string wood = Tinted(Mat.Wood, new Color(0.28f, 0.16f, 0.09f)), pipe = Tinted(Mat.Steel, new Color(0.72f, 0.7f, 0.66f)), gold = Tinted(Mat.Gold, Hue.Gilt * 0.7f);
            s.Box(wood, 0f, 0.5f, -0.35f, 2.4f, 1.0f, 0.5f);
            s.Box(wood, 0f, 1.03f, -0.35f, 2.5f, 0.06f, 0.56f);
            s.Box(wood, 0f, 2.1f, -0.55f, 2.5f, 2.1f, 0.12f);
            var heights = new[] { 1.1f, 1.35f, 1.6f, 1.9f, 2.2f, 2.5f, 2.2f, 1.9f, 1.6f, 1.35f, 1.1f };
            for (int i = 0; i < heights.Length; i++)
            {
                float x = -1.0f + i * 0.2f, h = heights[i];
                float r = 0.06f + h * 0.012f;
                s.Put(MeshKit.Cylinder(r, r, h, 10), pipe, new Vector3(x, 1.06f + 0.25f, -0.38f), Vector3.zero, Vector3.one);
                s.Put(MeshKit.Lathe("organFoot", new[] { new Vector2(0.01f, 0f), new Vector2(r, 0.25f) }, 10), pipe, new Vector3(x, 1.06f, -0.38f), Vector3.zero, Vector3.one);
                s.Box(Mat.Dark, x, 1.06f + 0.25f + 0.12f, -0.38f + r * 0.85f, r * 1.1f, 0.06f, 0.02f);
            }
            for (int i = 0; i < 9; i++)
            {
                float x = -0.9f + i * 0.225f, h = 0.7f + Mathf.Abs(i - 4) * -0.06f + 0.4f;
                s.Put(MeshKit.Cylinder(0.035f, 0.035f, h, 8), gold, new Vector3(x, 1.1f + 0.25f, -0.48f), Vector3.zero, Vector3.one);
            }
            foreach (float x in new[] { -1.25f, 1.25f })
            {
                s.Box(wood, x, 1.9f, -0.4f, 0.12f, 1.9f, 0.4f);
                s.Put(MeshKit.Lathe("organSpire", new[] { new Vector2(0.09f, 0f), new Vector2(0.05f, 0.3f), new Vector2(0f, 0.5f) }, 4), wood, new Vector3(x, 2.85f, -0.4f), new Vector3(0f, 45f, 0f), Vector3.one);
                s.Put(MeshKit.Ball(0.04f, 6, 4), gold, new Vector3(x, 3.36f, -0.4f), Vector3.zero, Vector3.one);
            }
            for (int i = 0; i < 5; i++)
            {
                float x = -0.8f + i * 0.4f;
                s.Put(MeshKit.Lathe("organArch", new[] { new Vector2(0f, 0f), new Vector2(0.18f, 0f), new Vector2(0.18f, 0.03f), new Vector2(0f, 0.03f) }, 10, true, 180f), gold, new Vector3(x, 3.05f, -0.5f), new Vector3(90f, 0f, 90f), Vector3.one);
            }
            s.Box(wood, 0f, 0.82f, 0.0f, 1.3f, 0.06f, 0.42f);
            for (int k = 0; k < 2; k++)
            {
                s.Box(Tinted(Mat.Bone, new Color(0.9f, 0.86f, 0.76f)), 0f, 0.87f + k * 0.07f, 0.1f - k * 0.08f, 1.1f, 0.025f, 0.12f);
                for (int i = 0; i < 16; i++)
                    if (i % 7 != 2 && i % 7 != 6) s.Box(Mat.Dark, -0.5f + i * 0.068f, 0.89f + k * 0.07f, 0.08f - k * 0.08f, 0.03f, 0.02f, 0.07f);
            }
            for (int i = 0; i < 6; i++)
                s.Put(MeshKit.Cylinder(0.02f, 0.025f, 0.05f, 8), Tinted(Mat.Bone, new Color(0.9f, 0.86f, 0.76f)), new Vector3(i < 3 ? -0.62f + i * 0.08f : 0.46f + (i - 3) * 0.08f, 0.95f, -0.08f), new Vector3(-90f, 0f, 0f), Vector3.one);
            s.Box(wood, 0f, 0.45f, 0.62f, 1.2f, 0.07f, 0.34f);
            foreach (float x in new[] { -0.5f, 0.5f }) s.Box(wood, x, 0.22f, 0.62f, 0.06f, 0.44f, 0.3f);
            for (int i = 0; i < 7; i++) s.Box(wood, -0.48f + i * 0.16f, 0.05f, 0.35f, 0.1f, 0.04f, 0.4f, 6f, 0f, 0f);
        }

        private static void Confessional(Spot s)
        {
            string wood = Tinted(Mat.Wood, new Color(0.26f, 0.15f, 0.08f)), dark = Tinted(Mat.Wood, new Color(0.15f, 0.08f, 0.05f)), pale = Tinted(Mat.Wood, new Color(0.34f, 0.21f, 0.12f));
            string gold = Tinted(Mat.Gold, Hue.Gilt * 0.6f), velvet = Tinted(Mat.Cloth, Hue.Velvet);
            const float front = 0.4f, roofY = 2.3f;
            s.Box(wood, 0f, 0.05f, -0.15f, 2.6f, 0.1f, 1.1f);
            s.Box(dark, 0f, 0.13f, -0.15f, 2.66f, 0.06f, 1.16f);
            foreach (float x in new[] { -1.25f, -0.42f, 0.42f, 1.25f })
            {
                s.Box(wood, x, 1.15f, -0.15f, 0.1f, 2.2f, 1.1f);
                s.Box(pale, x, 1.17f, front + 0.03f, 0.15f, 1.9f, 0.05f);
                s.Box(dark, x, 0.26f, front + 0.04f, 0.2f, 0.2f, 0.08f);
                s.Box(dark, x, 2.1f, front + 0.04f, 0.2f, 0.1f, 0.08f);
                s.Put(PropKit.Shard(0.07f, 0.5f, 4, 0.55f), wood, new Vector3(x, roofY + 0.06f, front), new Vector3(0f, 45f, 0f), Vector3.one);
                for (int k = 0; k < 3; k++)
                    foreach (float side in new[] { -1f, 1f })
                        s.Put(PropKit.Stud(0.018f, 0.04f), wood, new Vector3(x + side * (0.055f - k * 0.016f), roofY + 0.14f + k * 0.11f, front), new Vector3(0f, 0f, -side * 70f), Vector3.one);
                s.Put(PropKit.Stud(0.03f, 0.05f, 0.2f), gold, new Vector3(x, roofY + 0.54f, front), Vector3.zero, Vector3.one);
            }
            s.Box(wood, 0f, 1.15f, -0.68f, 2.6f, 2.2f, 0.06f);
            s.Box(wood, 0f, roofY, -0.15f, 2.7f, 0.12f, 1.2f);
            s.Box(dark, 0f, roofY - 0.13f, front + 0.04f, 2.62f, 0.14f, 0.05f);
            for (int i = 0; i < 22; i++) s.Box(pale, -1.26f + i * 0.12f, roofY - 0.08f, front + 0.08f, 0.05f, 0.05f, 0.04f);
            var gable = PropKit.Extrude("confessGable", new[] { new Vector2(-0.36f, 0f), new Vector2(0.36f, 0f), new Vector2(0f, 0.42f) }, 0.05f);
            var crocket = PropKit.Stud(0.016f, 0.035f);
            foreach (float x in new[] { -0.84f, 0f, 0.84f })
            {
                s.Put(gable, wood, new Vector3(x, roofY + 0.06f, front + 0.02f), new Vector3(0f, 90f, 0f), Vector3.one);
                s.Put(PropKit.Stud(0.06f, 0.012f, 0.9f), gold, new Vector3(x, roofY + 0.2f, front + 0.045f), new Vector3(90f, 45f, 0f), Vector3.one);
                for (int k = 1; k <= 3; k++)
                    foreach (float side in new[] { -1f, 1f })
                        s.Put(crocket, wood, new Vector3(x + side * (0.36f - k * 0.09f), roofY + 0.06f + k * 0.105f + 0.02f, front + 0.02f), new Vector3(0f, 0f, -side * 50f), Vector3.one);
                s.Put(PropKit.Shard(0.03f, 0.14f, 4), gold, new Vector3(x, roofY + 0.47f, front + 0.02f), new Vector3(0f, 45f, 0f), Vector3.one);
                BayArch(s, gold, x, 1.64f, 0.68f, front + 0.06f);
            }
            s.Box(wood, 0f, roofY + 0.7f, 0.0f, 0.06f, 0.5f, 0.06f);
            s.Box(wood, 0f, roofY + 0.8f, 0.0f, 0.3f, 0.06f, 0.06f);

            s.Box(dark, 0f, 1.12f, front - 0.02f, 0.78f, 2.0f, 0.04f);
            foreach (float x in new[] { -0.33f, 0.33f }) s.Box(wood, x, 1.12f, front + 0.01f, 0.1f, 2.0f, 0.04f);
            foreach (float y in new[] { 0.16f, 0.95f, 2.06f }) s.Box(wood, 0f, y, front + 0.01f, 0.56f, 0.1f, 0.04f);
            foreach (float x in new[] { -0.14f, 0.14f })
            {
                s.Box(wood, x, 0.555f, front + 0.005f, 0.2f, 0.66f, 0.03f);
                s.Box(pale, x, 0.555f, front + 0.02f, 0.12f, 0.52f, 0.02f);
            }
            s.Box(Mat.Dark, 0f, 1.5f, front - 0.01f, 0.5f, 1.0f, 0.02f);
            foreach (float k in new[] { -0.3f, -0.1f, 0.1f, 0.3f })
            {
                s.Rod(gold, new Vector3(k - 0.2f, 1.02f, front + 0.01f), new Vector3(k + 0.2f, 1.98f, front + 0.01f), 0.012f, 4);
                s.Rod(gold, new Vector3(k + 0.2f, 1.02f, front + 0.01f), new Vector3(k - 0.2f, 1.98f, front + 0.01f), 0.012f, 4);
            }
            s.Box(dark, 0f, 1.5f, front + 0.02f, 0.56f, 0.06f, 0.03f);
            s.Box(gold, 0.22f, 0.98f, front + 0.04f, 0.06f, 0.14f, 0.012f);
            s.Put(MeshKit.Cylinder(0.022f, 0.022f, 0.05f, 8), gold, new Vector3(0.22f, 0.94f, front + 0.04f), new Vector3(90f, 0f, 0f), Vector3.one);

            var curtain = PropKit.Surface("confessCurtain", (u, v) => new Vector3((u - 0.5f) * 0.7f, -v * 1.9f, Mathf.Sin(u * Mathf.PI * 9f) * 0.03f * (0.55f + v * 0.45f) + v * v * 0.04f), 18, 5, true);
            foreach (float x in new[] { -0.84f, 0.84f })
            {
                s.Put(curtain, velvet, new Vector3(x, 2.1f, front - 0.06f), Vector3.zero, Vector3.one);
                s.Rod(gold, new Vector3(x - 0.38f, 2.12f, front - 0.05f), new Vector3(x + 0.38f, 2.12f, front - 0.05f), 0.014f, 6);
                float tie = x > 0f ? x + 0.3f : x - 0.3f;
                s.Put(MeshKit.Ball(0.03f, 6, 4), gold, new Vector3(tie, 1.15f, front - 0.01f), Vector3.zero, Vector3.one);
                s.Put(PropKit.Shard(0.028f, 0.16f, 6, 0.5f), gold, new Vector3(tie, 1.14f, front - 0.01f), new Vector3(180f, 0f, 0f), Vector3.one);
                s.Box(wood, x, 0.4f, -0.35f, 0.7f, 0.06f, 0.4f);
            }

            s.Box(wood, 0f, 0.06f, 0.8f, 0.72f, 0.12f, 0.38f);
            s.Box(dark, 0f, 0.125f, 0.8f, 0.76f, 0.02f, 0.42f);
            s.Box(velvet, 0f, 0.18f, 0.78f, 0.6f, 0.08f, 0.3f);
            foreach (float x in new[] { -0.3f, 0.3f })
                foreach (float z in new[] { 0.64f, 0.92f })
                    s.Put(PropKit.Shard(0.015f, 0.07f, 4, 0.5f), gold, new Vector3(x, 0.17f, z), new Vector3(180f, 0f, 0f), Vector3.one);
        }

        private static void BayArch(Spot s, string mat, float x, float spring, float width, float z)
        {
            float r = width * 0.7f, offset = width * 0.2f;
            float apex = Mathf.Atan2(offset, Mathf.Sqrt(r * r - offset * offset)) * Mathf.Rad2Deg;
            var left = PropKit.Arc(r - 0.035f, r, -90f, -apex, 0.03f, 7);
            var right = PropKit.Arc(r - 0.035f, r, apex, 90f, 0.03f, 7);
            s.Put(left, mat, new Vector3(x + offset, spring, z), new Vector3(0f, 90f, 0f), Vector3.one);
            s.Put(right, mat, new Vector3(x - offset, spring, z), new Vector3(0f, 90f, 0f), Vector3.one);
            foreach (float side in new[] { -1f, 1f })
                s.Put(PropKit.Stud(0.022f, 0.03f), mat, new Vector3(x + side * width / 2f, spring - 0.01f, z), new Vector3(180f, 0f, 0f), Vector3.one);
        }

        private static void ReliquaryCabinet(Spot s)
        {
            string wood = Tinted(Mat.Wood, new Color(0.22f, 0.12f, 0.07f)), gold = Tinted(Mat.Gold, Hue.Gilt * 0.8f), jar = Tinted(Mat.Obsidian, new Color(0.35f, 0.4f, 0.42f)), lead = Tinted(Mat.Steel, new Color(0.18f, 0.17f, 0.16f));
            s.Box(wood, 0f, 1.2f, -0.45f, 1.4f, 2.4f, 0.06f);
            foreach (float x in new[] { -0.68f, 0.68f }) s.Box(wood, x, 1.2f, -0.2f, 0.08f, 2.4f, 0.55f);
            s.Box(wood, 0f, 0.12f, -0.2f, 1.44f, 0.24f, 0.58f);
            s.Box(wood, 0f, 2.42f, -0.2f, 1.5f, 0.08f, 0.62f);
            for (int k = 0; k < 3; k++)
            {
                s.Put(MeshKit.Lathe("reliqPinnacle", new[] { new Vector2(0.08f, 0f), new Vector2(0.05f, 0.3f), new Vector2(0f, 0.55f) }, 4), wood, new Vector3(-0.55f + k * 0.55f, 2.46f, -0.2f), new Vector3(0f, 45f, 0f), Vector3.one);
                s.Put(MeshKit.Ball(0.035f, 6, 4), gold, new Vector3(-0.55f + k * 0.55f, 3.02f, -0.2f), Vector3.zero, Vector3.one);
            }
            float[] shelves = { 0.75f, 1.35f, 1.95f };
            foreach (float y in shelves) s.Box(wood, 0f, y - 0.03f, -0.2f, 1.3f, 0.04f, 0.5f);
            s.SkullAt(new Vector3(-0.25f, shelves[2] + 0.12f, -0.2f), 0f, 1.25f);
            var crown = new Vector3(-0.25f, shelves[2] + 0.28f, -0.22f);
            s.Put(MeshKit.Lathe("reliqCrown", new[] { new Vector2(0.11f, 0f), new Vector2(0.115f, 0.05f) }, 10, false), gold, crown, Vector3.zero, Vector3.one);
            for (int i = 0; i < 6; i++) s.Put(MeshKit.Cylinder(0.018f, 0.002f, 0.06f, 4), gold, crown + Quaternion.Euler(0f, i * 60f, 0f) * new Vector3(0f, 0.05f, 0.11f), Vector3.zero, Vector3.one);
            var arm = MeshKit.Lathe("reliqArm", new[] { new Vector2(0.09f, 0f), new Vector2(0.06f, 0.05f), new Vector2(0.055f, 0.35f), new Vector2(0.065f, 0.4f), new Vector2(0.05f, 0.48f), new Vector2(0f, 0.52f) }, 10);
            s.Put(arm, gold, new Vector3(0.3f, shelves[2], -0.2f), Vector3.zero, Vector3.one);
            s.Glow(MeshKit.Ball(0.025f, 6, 4), new Color(1f, 0.3f, 0.25f) * 0.9f, 0.3f, shelves[2] + 0.22f, -0.14f);
            for (int i = 0; i < 3; i++)
            {
                float x = -0.4f + i * 0.4f;
                s.Box(gold, x, shelves[1] + 0.1f, -0.2f, 0.22f, 0.16f, 0.14f);
                s.Put(MeshKit.Lathe("reliqLid", new[] { new Vector2(0f, 0f), new Vector2(0.13f, 0f), new Vector2(0.11f, 0.05f), new Vector2(0f, 0.1f) }, 4), gold, new Vector3(x, shelves[1] + 0.18f, -0.2f), new Vector3(0f, 45f, 0f), new Vector3(1.2f, 1f, 0.8f));
                s.Glow(MeshKit.Ball(0.018f, 6, 4), (i == 1 ? new Color(0.3f, 0.5f, 1f) : new Color(0.3f, 1f, 0.5f)) * 0.8f, x, shelves[1] + 0.12f, -0.12f);
            }
            for (int i = 0; i < 4; i++)
                s.Bone(new Vector3(-0.5f + i * 0.28f, shelves[0] + 0.03f, -0.25f + (i % 2) * 0.1f), new Vector3(-0.3f + i * 0.28f, shelves[0] + 0.03f, -0.2f), 0.6f);
            s.Put(MeshKit.Ball(0.06f, 8, 6), jar, new Vector3(0.45f, shelves[0] + 0.07f, -0.2f), Vector3.zero, new Vector3(1f, 1.2f, 1f));
            s.Put(MeshKit.Cylinder(0.035f, 0.03f, 0.03f, 8), gold, new Vector3(0.45f, shelves[0] + 0.14f, -0.2f), Vector3.zero, Vector3.one);
            var stile = MeshKit.Box(new Vector3(0.04f, 2.1f, 0.03f));
            var rail = MeshKit.Box(new Vector3(0.66f, 0.04f, 0.03f));
            var came = MeshKit.Box(new Vector3(0.012f, 2.02f, 0.014f));
            var bar = MeshKit.Box(new Vector3(0.6f, 0.012f, 0.014f));
            void Door(Vector3 centre, float yaw)
            {
                var turn = Quaternion.Euler(0f, yaw, 0f);
                var across = turn * Vector3.right;
                foreach (float side in new[] { -0.31f, 0.31f }) s.Put(stile, wood, centre + across * side, turn, Vector3.one);
                foreach (float dy in new[] { -1.03f, 0f, 1.03f }) s.Put(rail, wood, centre + Vector3.up * dy, turn, Vector3.one);
                foreach (float side in new[] { -0.1f, 0.1f }) s.Put(came, lead, centre + across * side, turn, Vector3.one);
                for (int k = 1; k < 8; k++)
                    if (k != 4) s.Put(bar, lead, centre + Vector3.up * (-1.03f + k * 0.2575f), turn, Vector3.one);
            }
            Door(new Vector3(-0.33f, 1.25f, 0.08f), 0f);
            Door(new Vector3(0.5f, 1.25f, 0.35f), -70f);
        }

        private static void Pulpit(Spot s)
        {
            string stone = Tinted(Mat.Marble, new Color(0.62f, 0.6f, 0.57f)), wood = Tinted(Mat.Wood, new Color(0.3f, 0.18f, 0.1f)), gold = Tinted(Mat.Gold, Hue.Gilt * 0.7f);
            var c = new Vector3(0.3f, 0f, 0.05f);
            s.Put(MeshKit.Lathe("pulpitStem", new[] { new Vector2(0.38f, 0f), new Vector2(0.34f, 0.12f), new Vector2(0.18f, 0.25f), new Vector2(0.16f, 0.9f), new Vector2(0.42f, 1.15f), new Vector2(0.55f, 1.25f) }, 8), stone, c, new Vector3(0f, 22.5f, 0f), Vector3.one);
            var drum = MeshKit.Lathe("pulpitDrum", new[] { new Vector2(0f, 0f), new Vector2(0.58f, 0f), new Vector2(0.6f, 0.95f), new Vector2(0.66f, 1.02f), new Vector2(0.66f, 1.08f), new Vector2(0.56f, 1.08f), new Vector2(0.54f, 0.1f), new Vector2(0f, 0.1f) }, 8);
            s.Put(drum, wood, c + Vector3.up * 1.25f, new Vector3(0f, 22.5f, 0f), Vector3.one);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f;
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                if (Vector3.Dot(dir, Vector3.back) > 0.6f) continue;
                s.Put(MeshKit.Lathe("pulpitPanel", new[] { new Vector2(0f, 0f), new Vector2(0.14f, 0f), new Vector2(0.14f, 0.5f), new Vector2(0f, 0.62f) }, 4, true, 180f), gold, c + Vector3.up * 1.42f + dir * 0.6f, new Vector3(0f, a + 90f, 0f), new Vector3(1f, 1f, 0.05f));
            }
            s.Box(wood, c.x, 2.35f, c.z + 0.35f, 0.42f, 0.04f, 0.32f, -25f, 0f, 0f);
            s.Box(Tinted(Mat.Cloth, new Color(0.84f, 0.78f, 0.62f)), c.x, 2.38f, c.z + 0.35f, 0.38f, 0.02f, 0.26f, -25f, 0f, 0f);
            s.Box(Tinted(Mat.Cloth, Hue.Velvet), c.x, 2.18f, c.z + 0.62f, 0.36f, 0.4f, 0.02f, 4f, 0f, 0f);
            s.Box(wood, c.x, 2.4f, c.z - 0.62f, 0.12f, 2.0f, 0.1f);
            s.Put(MeshKit.Lathe("pulpitCanopy", new[] { new Vector2(0f, 0.32f), new Vector2(0.2f, 0.28f), new Vector2(0.62f, 0.08f), new Vector2(0.7f, 0f), new Vector2(0.66f, -0.06f), new Vector2(0f, -0.04f) }, 8), wood, c + new Vector3(0f, 3.4f, -0.05f), new Vector3(0f, 22.5f, 0f), Vector3.one);
            s.Put(MeshKit.Ball(0.06f, 8, 6), gold, c + new Vector3(0f, 3.78f, -0.05f), Vector3.zero, Vector3.one);
            s.Put(MeshKit.Box(new Vector3(0.03f, 0.24f, 0.03f)), gold, c + new Vector3(0f, 3.95f, -0.05f), Vector3.zero, Vector3.one);
            s.Put(MeshKit.Box(new Vector3(0.14f, 0.03f, 0.03f)), gold, c + new Vector3(0f, 4.0f, -0.05f), Vector3.zero, Vector3.one);
            for (int k = 0; k < 6; k++)
            {
                float y = 0.12f + k * 0.2f;
                s.Box(stone, c.x - 0.75f, (y + 0.04f) / 2f, c.z + 0.95f - k * 0.18f, 0.6f, y + 0.04f, 0.26f);
                s.Box(stone, c.x - 0.75f, y + 0.04f, c.z + 0.97f - k * 0.18f, 0.64f, 0.035f, 0.3f);
            }
            s.Rod(gold, new Vector3(c.x - 1.05f, 0.95f, c.z + 1.0f), new Vector3(c.x - 1.05f, 2.15f, c.z + 0.05f), 0.02f);
        }

        private static void BellFrame(Spot s)
        {
            string wood = Tinted(Mat.Wood, new Color(0.32f, 0.22f, 0.14f)), bronze = Tinted(Mat.Gold, new Color(0.55f, 0.4f, 0.22f)), iron = Tinted(Mat.Steel, Hue.Iron);
            foreach (float x in new[] { -0.95f, 0.95f })
            {
                s.Rod(wood, new Vector3(x, 0f, -0.45f), new Vector3(x, 2.6f, 0f), 0.08f);
                s.Rod(wood, new Vector3(x, 0f, 0.45f), new Vector3(x, 2.6f, 0f), 0.08f);
                s.Box(wood, x, 0.06f, 0f, 0.18f, 0.12f, 1.1f);
            }
            s.Box(wood, 0f, 2.62f, 0f, 2.2f, 0.18f, 0.18f);
            foreach (float x in new[] { -0.7f, 0.7f }) s.Rod(wood, new Vector3(x * 1.3f, 1.9f, 0f), new Vector3(x * 0.55f, 2.55f, 0f), 0.05f);
            var bell = MeshKit.Lathe("frameBell", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.16f, 0f), new Vector2(0.26f, -0.06f), new Vector2(0.31f, -0.25f), new Vector2(0.35f, -0.5f),
                new Vector2(0.44f, -0.72f), new Vector2(0.52f, -0.84f), new Vector2(0.55f, -0.9f), new Vector2(0.48f, -0.88f), new Vector2(0.4f, -0.74f),
                new Vector2(0.3f, -0.5f), new Vector2(0.26f, -0.22f), new Vector2(0f, -0.12f),
            }, 18);
            var top = new Vector3(0f, 2.36f, 0f);
            s.Put(bell, bronze, top, new Vector3(8f, 0f, 0f), Vector3.one);
            s.Box(wood, 0f, 2.42f, 0f, 0.3f, 0.16f, 0.34f);
            s.Rod(iron, top + new Vector3(0f, -0.15f, 0f), top + new Vector3(0f, -0.82f, 0.08f), 0.02f);
            s.Put(MeshKit.Ball(0.07f, 8, 6), iron, top + new Vector3(0f, -0.86f, 0.09f), Vector3.zero, Vector3.one);
            s.Put(MeshKit.Lathe("frameWheel", new[] { new Vector2(0.55f, -0.03f), new Vector2(0.6f, -0.03f), new Vector2(0.6f, 0.03f), new Vector2(0.55f, 0.03f) }, 18, false), wood, new Vector3(0.62f, 2.45f, 0f), new Vector3(0f, 0f, 90f), Vector3.one);
            for (int k = 0; k < 4; k++) s.Box(wood, 0.62f, 2.45f, 0f, 0.04f, 1.12f, 0.04f, k * 45f, 0f, 0f);
            string rope = Tinted(Mat.Cloth, new Color(0.62f, 0.52f, 0.36f));
            s.Rod(rope, new Vector3(0.62f, 1.87f, 0.02f), new Vector3(0.66f, 0.35f, 0.08f), 0.015f, 5);
            s.Put(MeshKit.Cylinder(0.04f, 0.04f, 0.3f, 8), Tinted(Mat.Cloth, Hue.Velvet), new Vector3(0.66f, 0.3f, 0.08f), Vector3.zero, Vector3.one);
            for (int i = 0; i < 6; i++)
                s.Put(MeshKit.Lathe("ropeCoil", new[] { new Vector2(0.15f, -0.02f), new Vector2(0.19f, -0.02f), new Vector2(0.19f, 0.02f), new Vector2(0.15f, 0.02f) }, 12, false), rope, new Vector3(0.95f + 0.3f, 0.02f + i * 0.03f, 0.55f), Vector3.zero, Vector3.one * (1f - i * 0.05f));
        }

        private static void BaptismalFont(Spot s)
        {
            string stone = Tinted(Mat.Marble, new Color(0.66f, 0.64f, 0.6f)), wood = Tinted(Mat.Wood, new Color(0.3f, 0.18f, 0.1f)), gold = Tinted(Mat.Gold, Hue.Gilt * 0.7f);
            var c = new Vector3(0f, 0f, 0.3f);
            s.Put(MeshKit.Lathe("fontStep", new[] { new Vector2(0f, 0.12f), new Vector2(0.85f, 0.12f), new Vector2(0.88f, 0f) }, 8), stone, c, new Vector3(0f, 22.5f, 0f), Vector3.one);
            s.Put(MeshKit.Lathe("fontStem", new[] { new Vector2(0.4f, 0f), new Vector2(0.3f, 0.12f), new Vector2(0.2f, 0.2f), new Vector2(0.18f, 0.55f), new Vector2(0.3f, 0.62f) }, 8), stone, c + Vector3.up * 0.12f, new Vector3(0f, 22.5f, 0f), Vector3.one);
            var bowl = MeshKit.Lathe("fontBowl", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.3f, 0f), new Vector2(0.55f, 0.12f), new Vector2(0.62f, 0.38f), new Vector2(0.66f, 0.42f), new Vector2(0.6f, 0.44f), new Vector2(0.55f, 0.3f), new Vector2(0f, 0.22f),
            }, 8);
            s.Put(bowl, stone, c + Vector3.up * 0.72f, new Vector3(0f, 22.5f, 0f), Vector3.one);
            s.Put(MeshKit.Cylinder(0.56f, 0.56f, 0.02f, 16), Tinted(Mat.Water, new Color(0.3f, 0.42f, 0.5f)), c + Vector3.up * 1.08f, Vector3.zero, Vector3.one);
            for (int i = 0; i < 8; i++)
            {
                float a = (i * 45f + 22.5f) * Mathf.Deg2Rad;
                s.Put(MeshKit.Lathe("fontRose", new[] { new Vector2(0f, 0f), new Vector2(0.06f, 0.01f), new Vector2(0f, 0.02f) }, 8), gold, c + new Vector3(Mathf.Sin(a) * 0.62f, 1.0f, Mathf.Cos(a) * 0.62f), new Vector3(90f, a * Mathf.Rad2Deg, 0f), Vector3.one);
            }
            var cover = c + Vector3.up * 1.42f;
            s.Put(MeshKit.Lathe("fontCover", new[] { new Vector2(0f, 0f), new Vector2(0.6f, 0f), new Vector2(0.62f, 0.12f), new Vector2(0.35f, 0.4f), new Vector2(0.22f, 0.8f), new Vector2(0.1f, 1.3f), new Vector2(0f, 1.6f) }, 8), wood, cover, new Vector3(0f, 22.5f, 0f), Vector3.one);
            for (int i = 0; i < 8; i++)
            {
                float a = (i * 45f + 22.5f) * Mathf.Deg2Rad;
                s.Put(MeshKit.Lathe("fontPinnacle", new[] { new Vector2(0.04f, 0f), new Vector2(0f, 0.28f) }, 4), gold, cover + new Vector3(Mathf.Sin(a) * 0.5f, 0.12f, Mathf.Cos(a) * 0.5f), Vector3.zero, Vector3.one);
            }
            s.Put(MeshKit.Ball(0.06f, 8, 6), gold, cover + Vector3.up * 1.64f, Vector3.zero, Vector3.one);
            FontCrane(s, c, cover + Vector3.up * 1.7f, wood, gold);
            s.Put(MeshKit.Lathe("fontEwer", new[] { new Vector2(0f, 0f), new Vector2(0.08f, 0f), new Vector2(0.1f, 0.1f), new Vector2(0.05f, 0.2f), new Vector2(0.06f, 0.26f) }, 10), gold, c + new Vector3(0.7f, 0.12f, 0.3f), Vector3.zero, Vector3.one);
        }

        private static void FontCrane(Spot s, Vector3 c, Vector3 hook, string wood, string gold)
        {
            string iron = Tinted(Mat.Steel, Hue.Iron), rope = Tinted(Mat.Cloth, new Color(0.55f, 0.45f, 0.32f));
            float top = Mathf.Min(hook.y + 0.75f, s.Ceiling - 0.2f);
            var foot = c + new Vector3(-0.74f, 0.12f, -0.36f);
            var flat = new Vector3(hook.x - foot.x, 0f, hook.z - foot.z).normalized;
            float yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            Vector3 Post(float y) => new Vector3(foot.x, y, foot.z);
            s.Put(MeshKit.Lathe("fontCranePost", new[] { new Vector2(0.13f, 0f), new Vector2(0.11f, 0.03f), new Vector2(0.075f, 0.07f), new Vector2(0.065f, 0.5f), new Vector2(0.06f, 1f) }, 8), wood, foot, new Vector3(0f, 22.5f, 0f), new Vector3(1f, top - foot.y, 1f));
            s.Put(MeshKit.Lathe("fontCraneCap", new[] { new Vector2(0f, 0f), new Vector2(0.09f, 0f), new Vector2(0.1f, 0.05f), new Vector2(0.06f, 0.1f), new Vector2(0.05f, 0.22f), new Vector2(0f, 0.3f) }, 8), gold, Post(top), new Vector3(0f, 22.5f, 0f), Vector3.one);
            float jib = top - 0.14f;
            var jibEnd = new Vector3(hook.x, jib, hook.z) + flat * 0.14f;
            s.Rod(wood, Post(jib) - flat * 0.06f, jibEnd, 0.055f, 8);
            s.Rod(wood, Post(top - 0.95f), Vector3.Lerp(Post(jib), jibEnd, 0.55f) + Vector3.down * 0.04f, 0.04f, 6);
            foreach (float h in new[] { top - 0.95f, jib })
                s.Put(RingMesh(0.07f, 0.014f, 10), iron, Post(h), Vector3.zero, Vector3.one);
            var wheel = new Vector3(hook.x, jib - 0.17f, hook.z);
            s.Put(RingMesh(0.08f, 0.018f, 12), iron, wheel, new Vector3(0f, yaw, 90f), Vector3.one);
            s.Line(iron, wheel, new Vector3(wheel.x, jib, wheel.z), 0.014f, 4);
            Chain(s, iron, wheel + Vector3.down * 0.08f, hook + Vector3.up * 0.02f, 0f, 0.06f);
            var cleat = Post(top - 1.25f) + flat * 0.08f;
            s.Line(rope, wheel + Vector3.up * 0.08f - flat * 0.02f, cleat + Vector3.up * 0.03f, 0.018f, 5);
            s.Put(MeshKit.Box(new Vector3(0.05f, 0.16f, 0.05f)), iron, cleat, new Vector3(0f, yaw, 0f), Vector3.one);
            for (int i = 0; i < 3; i++)
                s.Put(RingMesh(0.09f, 0.018f, 10), rope, Post(top - 1.32f - i * 0.03f), new Vector3(s.R(-4f, 4f), 0f, s.R(-4f, 4f)), Vector3.one);
        }
    }
}
