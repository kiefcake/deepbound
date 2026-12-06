using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        private static readonly Color MarbleHue = new Color(0.82f, 0.8f, 0.76f), LeafHue = new Color(0.22f, 0.34f, 0.18f), CanvasHue = new Color(0.16f, 0.13f, 0.1f),
            SkinHue = new Color(0.86f, 0.74f, 0.6f), AzureHue = new Color(0.12f, 0.16f, 0.4f);

        private static void WallTapestry(Spot s)
        {
            string gilt = Tinted(Mat.Gold, Hue.Gilt), cloth = Tinted(Mat.Cloth, s.Rng.NextDouble() < 0.5 ? Hue.Velvet : AzureHue), border = Tinted(Mat.Cloth, new Color(0.7f, 0.55f, 0.25f));
            float top = Mathf.Min(3.2f, s.Ceiling - 0.4f), h = top - 0.75f;
            s.Rod(gilt, new Vector3(-0.98f, top + 0.06f, 0.1f), new Vector3(0.98f, top + 0.06f, 0.1f), 0.025f);
            foreach (float x in new[] { -1.02f, 1.02f }) s.Put(MeshKit.Ball(0.05f, 8, 6), gilt, new Vector3(x, top + 0.06f, 0.1f), Vector3.zero, new Vector3(1.4f, 1f, 1f));
            const int cols = 8;
            for (int c = 0; c < cols; c++)
            {
                float u = (c + 0.5f) / cols, x = (u - 0.5f) * 1.8f, wave = Mathf.Sin(u * Mathf.PI * 3f) * 0.025f;
                s.Box(cloth, x, top - h / 2f, 0.1f + wave, 1.8f / cols + 0.01f, h, 0.015f, 0f, Mathf.Cos(u * Mathf.PI * 3f) * 8f, 0f);
                s.Box(border, x, top - 0.08f, 0.11f + wave, 1.8f / cols + 0.01f, 0.1f, 0.016f);
                s.Box(border, x, top - h + 0.08f, 0.11f + wave, 1.8f / cols + 0.01f, 0.1f, 0.016f);
                s.Box(border, x, top - h - 0.07f, 0.11f + wave, 0.03f, 0.16f, 0.02f);
            }
            foreach (float x in new[] { -0.84f, 0.84f }) s.Box(border, x, top - h / 2f, 0.12f, 0.08f, h - 0.1f, 0.016f);
            var c0 = new Vector3(0f, top - h * 0.48f, 0.125f);
            s.Box(gilt, c0.x, c0.y - 0.1f, c0.z, 0.34f, 0.42f, 0.01f);
            s.Box(gilt, c0.x, c0.y - 0.33f, c0.z, 0.24f, 0.08f, 0.01f, 0f, 0f, 45f);
            for (int k = -1; k <= 1; k++) s.Box(gilt, c0.x + k * 0.12f, c0.y + 0.22f + (k == 0 ? 0.05f : 0f), c0.z, 0.07f, 0.16f, 0.01f);
            s.Box(gilt, c0.x, c0.y + 0.14f, c0.z, 0.38f, 0.05f, 0.01f);
        }

        private static void WallPortrait(Spot s)
        {
            string gilt = Tinted(Mat.Gold, Hue.Gilt), canvas = Tinted(Mat.Cloth, CanvasHue);
            var c = new Vector3(0f, 1.85f, 0.06f);
            const float w = 1f, h = 1.3f, f = 0.12f;
            s.Box(canvas, c.x, c.y, c.z, w, h, 0.03f);
            s.Box(gilt, c.x, c.y + h / 2f + f / 2f, c.z + 0.02f, w + f * 2f, f, 0.08f);
            s.Box(gilt, c.x, c.y - h / 2f - f / 2f, c.z + 0.02f, w + f * 2f, f, 0.08f);
            foreach (float x in new[] { -1f, 1f }) s.Box(gilt, c.x + x * (w / 2f + f / 2f), c.y, c.z + 0.02f, f, h, 0.08f);
            foreach (float x in new[] { -1f, 1f })
                foreach (float y in new[] { -1f, 1f })
                    s.Put(MeshKit.Ball(0.07f, 8, 6), gilt, c + new Vector3(x * (w / 2f + f / 2f), y * (h / 2f + f / 2f), 0.07f), Vector3.zero, new Vector3(1f, 1f, 0.6f));
            s.Put(MeshKit.Ball(0.1f, 8, 6), gilt, c + new Vector3(0f, h / 2f + f + 0.06f, 0.05f), Vector3.zero, new Vector3(2.2f, 1f, 0.5f));
            float z = c.z + 0.02f;
            s.Box(Tinted(Mat.Cloth, new Color(0.08f, 0.06f, 0.05f)), c.x, c.y - 0.38f, z, 0.74f, 0.5f, 0.01f);
            s.Box(Tinted(Mat.Cloth, Hue.Velvet), c.x, c.y - 0.3f, z + 0.004f, 0.6f, 0.36f, 0.01f, 0f, 0f, 0f);
            Disc(s, Tinted(Mat.Cloth, new Color(0.92f, 0.9f, 0.84f)), new Vector3(c.x, c.y - 0.08f, z), 0.17f, 0.012f, 1f, 0.45f);
            Disc(s, Tinted(Mat.Cloth, SkinHue), new Vector3(c.x, c.y + 0.12f, z), 0.13f, 0.014f, 0.8f, 1.05f);
            s.Box(Tinted(Mat.Cloth, new Color(0.12f, 0.08f, 0.05f)), c.x, c.y + 0.27f, z + 0.01f, 0.24f, 0.08f, 0.01f);
            foreach (float x in new[] { -0.04f, 0.04f }) s.Box(Mat.Dark, c.x + x, c.y + 0.15f, z + 0.017f, 0.025f, 0.012f, 0.004f);
            s.Rod(Tinted(Mat.Steel, Hue.Iron), c + new Vector3(-0.3f, h / 2f + f, 0.02f), new Vector3(0f, c.y + h / 2f + 0.45f, 0.03f), 0.005f, 3);
            s.Rod(Tinted(Mat.Steel, Hue.Iron), c + new Vector3(0.3f, h / 2f + f, 0.02f), new Vector3(0f, c.y + h / 2f + 0.45f, 0.03f), 0.005f, 3);
            s.Box(gilt, 0f, c.y + h / 2f + 0.47f, 0.04f, 0.05f, 0.05f, 0.06f);
        }

        private static void WallMountedArms(Spot s)
        {
            string steel = Tinted(Mat.Steel, new Color(0.62f, 0.62f, 0.64f)), wood = Tinted(Mat.Wood, Hue.Ebony), gilt = Tinted(Mat.Gold, Hue.Gilt);
            var c = new Vector3(0f, 1.85f, 0.2f);
            foreach (float side in new[] { -1f, 1f })
            {
                var hilt = c + new Vector3(side * 0.62f, -0.62f, -0.08f);
                var tip = c + new Vector3(-side * 0.62f, 0.72f, -0.08f);
                var dir = (tip - hilt).normalized;
                s.Put(MeshKit.Box(new Vector3(0.06f, 1.5f, 0.012f)), steel, (hilt + dir * 0.2f + tip) * 0.5f, Quaternion.FromToRotation(Vector3.up, dir), Vector3.one);
                s.Put(MeshKit.Box(new Vector3(0.3f, 0.04f, 0.04f)), gilt, hilt + dir * 0.18f, Quaternion.FromToRotation(Vector3.up, dir), Vector3.one);
                s.Rod(wood, hilt - dir * 0.04f, hilt + dir * 0.16f, 0.022f);
                s.Put(MeshKit.Ball(0.04f, 8, 6), gilt, hilt - dir * 0.06f, Vector3.zero, Vector3.one);
            }
            const int rows = 9;
            string a = Tinted(Mat.Cloth, Hue.Velvet), b = Tinted(Mat.Cloth, AzureHue);
            for (int r = 0; r < rows; r++)
            {
                float v = (float)r / (rows - 1), w = 0.72f * (r < 5 ? 1f : Mathf.Cos((v - 0.5f) * Mathf.PI * 0.95f) * 1.05f), y = c.y + 0.4f - v * 0.9f;
                s.Box(r < 4 ? a : b, c.x - w / 4f, y, c.z, w / 2f + 0.005f, 0.105f, 0.05f);
                s.Box(r < 4 ? b : a, c.x + w / 4f, y, c.z, w / 2f + 0.005f, 0.105f, 0.05f);
            }
            s.Box(gilt, c.x, c.y + 0.45f, c.z + 0.01f, 0.76f, 0.04f, 0.06f);
            s.Box(gilt, c.x, c.y - 0.02f, c.z + 0.03f, 0.04f, 0.9f, 0.02f);
            s.Put(MeshKit.Ball(0.09f, 10, 6), gilt, c + new Vector3(0f, 0.02f, 0.03f), Vector3.zero, new Vector3(1f, 1f, 0.5f));
            var helm = MeshKit.Lathe("wallHelm", new[] { new Vector2(0f, 0.3f), new Vector2(0.12f, 0.29f), new Vector2(0.16f, 0.22f), new Vector2(0.17f, 0.05f), new Vector2(0.15f, 0f) }, 12);
            s.Put(helm, steel, c + new Vector3(0f, 0.5f, -0.02f), Vector3.zero, Vector3.one);
            s.Box(Mat.Dark, c.x, c.y + 0.68f, c.z + 0.135f, 0.22f, 0.025f, 0.01f);
            s.Box(Tinted(Mat.Cloth, Hue.Velvet), c.x, c.y + 0.9f, c.z - 0.06f, 0.04f, 0.18f, 0.22f, -20f, 0f, 0f);
        }

        private static void WallAntlers(Spot s)
        {
            string wood = Tinted(Mat.Wood, new Color(0.34f, 0.2f, 0.12f)), bone = Tinted(Mat.Bone, new Color(0.88f, 0.82f, 0.68f)), horn = Tinted(Mat.Bone, new Color(0.58f, 0.48f, 0.36f));
            var c = new Vector3(0f, 2.15f, 0f);
            Disc(s, wood, c, 0.3f, 0.06f, 0.8f, 1.15f);
            Disc(s, Tinted(Mat.Gold, Hue.Gilt), c + new Vector3(0f, 0f, 0.01f), 0.33f, 0.04f, 0.8f, 1.15f);
            var skull = MeshKit.Lathe("wallStagSkull", new[] { new Vector2(0f, 0f), new Vector2(0.05f, 0.02f), new Vector2(0.07f, 0.14f), new Vector2(0.11f, 0.3f), new Vector2(0.1f, 0.38f), new Vector2(0f, 0.42f) }, 8);
            s.Put(skull, bone, c + new Vector3(0f, -0.28f, 0.16f), new Vector3(-20f, 0f, 0f), new Vector3(1f, 1f, 0.8f));
            foreach (float x in new[] { -0.06f, 0.06f }) s.Box(Mat.Dark, c.x + x, c.y + 0.02f, c.z + 0.25f, 0.04f, 0.035f, 0.02f);
            foreach (float side in new[] { -1f, 1f })
            {
                var root = c + new Vector3(side * 0.08f, 0.12f, 0.17f);
                var dir = new Vector3(side * 0.6f, 0.75f, 0.2f).normalized;
                var at = root;
                for (int seg = 0; seg < 4; seg++)
                {
                    var next = at + dir * 0.22f;
                    s.Rod(horn, at, next, 0.028f - seg * 0.004f, 6);
                    var tineDir = (Vector3.up + new Vector3(-side * 0.15f, 0f, 0.25f)).normalized;
                    s.Rod(horn, next, next + tineDir * (0.16f + seg * 0.02f), 0.015f, 5);
                    at = next;
                    dir = Quaternion.Euler(0f, 0f, side * 16f) * dir;
                }
            }
        }

        private static void WallWeaponRack(Spot s)
        {
            string wood = Tinted(Mat.Wood, new Color(0.3f, 0.2f, 0.12f)), steel = Tinted(Mat.Steel, new Color(0.6f, 0.6f, 0.62f)), gilt = Tinted(Mat.Gold, Hue.Gilt);
            s.Box(wood, 0f, 0.08f, 0.35f, 1.7f, 0.16f, 0.4f);
            foreach (float x in new[] { -0.8f, 0.8f }) s.Box(wood, x, 1.15f, 0.12f, 0.1f, 2.2f, 0.1f);
            s.Box(wood, 0f, 2.2f, 0.18f, 1.7f, 0.08f, 0.22f);
            s.Box(wood, 0f, 0.9f, 0.22f, 1.7f, 0.06f, 0.22f);
            for (int k = 0; k < 5; k++) s.Box(Mat.Dark, -0.6f + k * 0.3f, 2.2f, 0.285f, 0.08f, 0.085f, 0.06f);
            float[] xs = { -0.6f, -0.3f, 0.3f, 0.6f };
            for (int k = 0; k < xs.Length; k++)
            {
                float x = xs[k];
                var foot = new Vector3(x, 0.17f, 0.36f);
                var top = new Vector3(x + s.R(-0.03f, 0.03f), 2.55f + k * 0.08f, 0.26f);
                s.Rod(wood, foot, top, 0.022f, 6);
                var dir = (top - foot).normalized;
                if (k == 0) s.Put(WallSpikeMesh(0.04f, 0.32f, 4), steel, top, Quaternion.FromToRotation(Vector3.up, dir), new Vector3(1f, 1f, 0.3f));
                else if (k == 1)
                {
                    s.Put(MeshKit.Box(new Vector3(0.3f, 0.2f, 0.012f)), steel, top - dir * 0.12f + new Vector3(0.12f, 0f, 0f), Quaternion.identity, Vector3.one);
                    s.Put(WallSpikeMesh(0.03f, 0.25f, 4), steel, top, Quaternion.FromToRotation(Vector3.up, dir), new Vector3(1f, 1f, 0.3f));
                }
                else if (k == 2)
                {
                    var blade = MeshKit.Lathe("wallGlaive", new[] { new Vector2(0.05f, 0f), new Vector2(0.07f, 0.2f), new Vector2(0.04f, 0.42f), new Vector2(0f, 0.5f) }, 4);
                    s.Put(blade, steel, top, Quaternion.FromToRotation(Vector3.up, dir), new Vector3(1f, 1f, 0.2f));
                }
                else
                {
                    s.Put(WallSpikeMesh(0.025f, 0.2f, 4), steel, top, Quaternion.FromToRotation(Vector3.up, dir), Vector3.one);
                    s.Put(MeshKit.Ball(0.05f, 8, 6), gilt, top - dir * 0.05f, Vector3.zero, Vector3.one);
                }
            }
            foreach (float x in new[] { -0.08f, 0.1f })
            {
                s.Put(MeshKit.Box(new Vector3(0.05f, 0.7f, 0.01f)), steel, new Vector3(x, 0.55f, 0.34f), Vector3.zero, Vector3.one);
                s.Box(gilt, x, 0.92f, 0.34f, 0.2f, 0.035f, 0.035f);
                s.Rod(Tinted(Mat.Leather, Hue.Rotwood), new Vector3(x, 0.94f, 0.34f), new Vector3(x, 1.14f, 0.34f), 0.018f);
            }
        }

        private static void WallMirror(Spot s)
        {
            string gilt = Tinted(Mat.Gold, Hue.Gilt), wood = Tinted(Mat.Wood, Hue.Ebony);
            var c = new Vector3(0f, 1.95f, 0.05f);
            Disc(s, Tinted(Mat.Steel, new Color(0.7f, 0.74f, 0.78f)), c, 0.4f, 0.02f, 1f, 1.45f);
            s.Put(RingMesh(0.42f, 0.04f, 18), gilt, c + new Vector3(0f, 0f, 0.03f), new Vector3(90f, 0f, 0f), new Vector3(1f, 1f, 1.45f));
            for (int k = 0; k < 14; k++)
            {
                float a = k * Mathf.PI * 2f / 14f;
                s.Put(MeshKit.Ball(0.035f, 6, 4), gilt, c + new Vector3(Mathf.Cos(a) * 0.47f, Mathf.Sin(a) * 0.47f * 1.45f, 0.05f), Vector3.zero, Vector3.one);
            }
            s.Box(gilt, 0f, c.y + 0.72f, 0.06f, 0.36f, 0.08f, 0.05f);
            for (int k = -1; k <= 1; k++) s.Put(WallSpikeMesh(0.03f, 0.14f, 4), gilt, new Vector3(k * 0.12f, c.y + 0.76f, 0.06f), new Vector3(0f, 0f, -k * 25f), Vector3.one);
            s.Box(wood, 0f, 0.82f, 0.2f, 1.1f, 0.06f, 0.38f);
            foreach (float x in new[] { -0.48f, 0.48f })
                s.Put(MeshKit.Lathe("wallConsoleLeg", new[] { new Vector2(0.03f, 0f), new Vector2(0.05f, 0.1f), new Vector2(0.03f, 0.4f), new Vector2(0.05f, 0.72f), new Vector2(0.04f, 0.79f) }, 6), wood, new Vector3(x, 0f, 0.3f), Vector3.zero, Vector3.one);
            s.Put(MeshKit.Lathe("wallCandlestick", new[] { new Vector2(0.06f, 0f), new Vector2(0.02f, 0.03f), new Vector2(0.015f, 0.2f), new Vector2(0.035f, 0.22f), new Vector2(0f, 0.23f) }, 8), gilt, new Vector3(0.32f, 0.85f, 0.22f), Vector3.zero, Vector3.one);
            s.Candle(new Vector3(0.32f, 1.08f, 0.22f), 0.12f, 0.02f);
        }

        private static void WallVotives(Spot s)
        {
            string iron = Tinted(Mat.Steel, new Color(0.18f, 0.17f, 0.17f));
            for (int tier = 0; tier < 3; tier++)
            {
                float y = 0.85f + tier * 0.3f, z = 0.42f - tier * 0.12f, w = 1.4f - tier * 0.3f;
                s.Box(iron, 0f, y, z, w, 0.03f, 0.16f);
                foreach (float x in new[] { -w / 2f, w / 2f }) s.Rod(iron, new Vector3(x, 0f, z), new Vector3(x, y, z), 0.015f, 4);
                int n = Mathf.RoundToInt(w / 0.13f);
                for (int k = 0; k < n; k++)
                {
                    if (s.Rng.NextDouble() < 0.18) continue;
                    float x = -w / 2f + 0.07f + k * (w - 0.14f) / Mathf.Max(1, n - 1);
                    s.Candle(new Vector3(x, y + 0.015f, z + s.R(-0.03f, 0.03f)), s.R(0.05f, 0.16f), 0.02f);
                }
            }
            s.Box(Tinted(Mat.Cloth, Dressing.Wax), 0f, 0.86f, 0.5f, 1.3f, 0.01f, 0.05f);
            s.Box(Tinted(Mat.Wood, Hue.Rotwood), 0.82f, 0.42f, 0.25f, 0.22f, 0.3f, 0.2f);
            s.Box(Mat.Dark, 0.82f, 0.575f, 0.25f, 0.12f, 0.01f, 0.02f);
        }

        private static void WallMemorial(Spot s)
        {
            string marble = Tinted(Mat.Marble, MarbleHue), dark = Tinted(Mat.Marble, new Color(0.24f, 0.22f, 0.22f)), leaf = Tinted(Mat.Cloth, LeafHue);
            s.Box(dark, 0f, 1.75f, 0.04f, 1.2f, 1.4f, 0.08f);
            s.Box(marble, 0f, 1.7f, 0.09f, 0.95f, 0.78f, 0.05f);
            for (int r = 0; r < 5; r++) s.Box(Mat.Dark, 0f, 1.95f - r * 0.12f, 0.117f, r == 0 ? 0.6f : s.R(0.4f, 0.75f), r == 0 ? 0.04f : 0.022f, 0.004f);
            s.Box(marble, 0f, 1.02f, 0.1f, 1.3f, 0.08f, 0.18f);
            s.Box(marble, 0f, 2.5f, 0.1f, 1.3f, 0.08f, 0.18f);
            var urn = MeshKit.Lathe("wallUrn", new[] { new Vector2(0.06f, 0f), new Vector2(0.04f, 0.04f), new Vector2(0.11f, 0.14f), new Vector2(0.08f, 0.26f), new Vector2(0.05f, 0.29f), new Vector2(0.07f, 0.31f), new Vector2(0f, 0.33f) }, 10);
            s.Put(urn, marble, new Vector3(0f, 2.54f, 0.1f), Vector3.zero, Vector3.one);
            s.Box(marble, 0f, 2.75f, 0.12f, 0.36f, 0.04f, 0.02f, 0f, 0f, -18f);
            foreach (float side in new[] { -1f, 1f })
            {
                s.SkullAt(new Vector3(side * 0.42f, 2.62f, 0.13f), -side * 12f, 0.55f);
                for (int k = 0; k < 4; k++)
                    s.Box(marble, side * (0.55f + k * 0.07f), 2.66f + k * 0.035f - k * k * 0.01f, 0.12f, 0.1f, 0.05f, 0.02f, 0f, 0f, side * (20f + k * 12f));
            }
            Ring(s, leaf, new Vector3(0f, 1.25f, 0.18f), 0.16f, 0.03f, new Vector3(90f, 0f, 0f));
            s.Box(Tinted(Mat.Cloth, Hue.Velvet), -0.06f, 1.05f, 0.2f, 0.04f, 0.2f, 0.01f, 0f, 0f, 12f);
            s.Box(Tinted(Mat.Cloth, Hue.Velvet), 0.06f, 1.05f, 0.2f, 0.04f, 0.2f, 0.01f, 0f, 0f, -12f);
        }

        private static void WallStations(Spot s)
        {
            string stone = Tinted(Mat.Ashlar, new Color(0.62f, 0.58f, 0.52f)), carve = Tinted(Mat.Marble, new Color(0.9f, 0.86f, 0.76f)), recess = Tinted(Mat.Marble, new Color(0.3f, 0.26f, 0.24f));
            s.Box(stone, 0f, 1.9f, 0.05f, 2.1f, 0.95f, 0.1f);
            s.Box(stone, 0f, 1.38f, 0.1f, 2.2f, 0.08f, 0.2f);
            s.Box(stone, 0f, 2.42f, 0.1f, 2.2f, 0.1f, 0.2f);
            var robe = MeshKit.Lathe("wallRobe", new[] { new Vector2(0.09f, 0f), new Vector2(0.07f, 0.2f), new Vector2(0.05f, 0.3f), new Vector2(0f, 0.32f) }, 6);
            for (int k = 0; k < 3; k++)
            {
                float x = -0.68f + k * 0.68f;
                s.Box(recess, x, 1.86f, 0.101f, 0.54f, 0.62f, 0.01f);
                Disc(s, recess, new Vector3(x, 2.17f, 0.095f), 0.27f, 0.01f, 1f, 0.5f);
                s.Box(stone, x, 1.86f, 0.12f, 0.6f, 0.04f, 0.04f);
                foreach (float e in new[] { -0.29f, 0.29f }) s.Box(stone, x + e, 1.86f, 0.12f, 0.04f, 0.66f, 0.04f);
                s.Put(robe, carve, new Vector3(x - 0.08f, 1.6f, 0.13f), Vector3.zero, new Vector3(1f, 1f, 0.5f));
                s.Put(MeshKit.Ball(0.045f, 8, 6), carve, new Vector3(x - 0.08f, 1.97f, 0.13f), Vector3.zero, Vector3.one);
                if (k == 1)
                {
                    s.Box(carve, x + 0.1f, 1.82f, 0.13f, 0.035f, 0.46f, 0.03f, 0f, 0f, -14f);
                    s.Box(carve, x + 0.07f, 1.95f, 0.13f, 0.22f, 0.035f, 0.03f, 0f, 0f, -14f);
                }
                else s.Put(robe, carve, new Vector3(x + 0.1f, 1.6f, 0.13f), new Vector3(0f, 0f, k == 0 ? 8f : -8f), new Vector3(0.9f, 0.8f, 0.5f));
                for (int n = 0; n <= k; n++) s.Box(carve, x - 0.05f * k + n * 0.1f, 1.48f, 0.15f, 0.03f, 0.08f, 0.02f);
            }
        }

        private static void WallCandelabrum(Spot s)
        {
            string iron = Tinted(Mat.Steel, new Color(0.16f, 0.15f, 0.15f));
            s.Box(iron, 0f, 1.9f, 0.02f, 0.16f, 0.5f, 0.04f);
            s.Rod(iron, new Vector3(0f, 1.82f, 0.04f), new Vector3(0f, 1.82f, 0.42f), 0.025f);
            s.Rod(iron, new Vector3(0f, 2.05f, 0.04f), new Vector3(0f, 1.82f, 0.32f), 0.015f);
            var hub = new Vector3(0f, 1.82f, 0.42f);
            for (int k = 0; k < 5; k++)
            {
                float a = (k - 2) * 0.42f, len = k == 2 ? 0f : 0.36f;
                var arm = hub + new Vector3(Mathf.Sin(a) * len, Mathf.Abs(k - 2) * -0.05f, Mathf.Cos(a) * len * 0.3f);
                var cup = arm + Vector3.up * (k == 2 ? 0.32f : 0.18f);
                if (len > 0f) s.Rod(iron, hub, arm, 0.014f, 5);
                s.Rod(iron, arm, cup, 0.014f, 5);
                s.Put(MeshKit.Cylinder(0.02f, 0.05f, 0.03f, 8), iron, cup, Vector3.zero, Vector3.one);
                s.Candle(cup + Vector3.up * 0.03f, s.R(0.12f, 0.2f), 0.022f);
            }
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? -1f : 1f;
                var a0 = new Vector3(side * 0.08f, 1.62f, 0.04f);
                Vector3 prev = a0;
                for (int i = 1; i <= 6; i++)
                {
                    float t = i / 6f * Mathf.PI * 1.4f;
                    var p = a0 + new Vector3(side * (0.12f * Mathf.Sin(t)), -0.1f * (1f - Mathf.Cos(t)), 0.02f);
                    s.Rod(iron, prev, p, 0.008f, 4);
                    prev = p;
                }
            }
        }

        private static void WallSaintNiche(Spot s)
        {
            string stone = Tinted(Mat.Ashlar, new Color(0.58f, 0.55f, 0.5f)), statue = Tinted(Mat.Marble, new Color(0.76f, 0.74f, 0.7f)), gilt = Tinted(Mat.Gold, Hue.Gilt);
            s.Box(Mat.Dark, 0f, 1.6f, 0.02f, 0.8f, 1.6f, 0.02f);
            Disc(s, Mat.Dark, new Vector3(0f, 2.4f, 0f), 0.4f, 0.03f, 1f, 0.7f);
            foreach (float x in new[] { -0.5f, 0.5f })
                for (int k = 0; k < 5; k++) s.Box(stone, x, 0.95f + k * 0.32f, 0.1f, 0.22f, 0.3f, 0.2f);
            for (int k = 0; k < 7; k++)
            {
                float a = Mathf.PI * k / 6f;
                s.Box(stone, Mathf.Cos(a) * 0.5f, 2.42f + Mathf.Sin(a) * 0.36f, 0.1f, 0.2f, 0.16f, 0.2f, 0f, 0f, a * Mathf.Rad2Deg - 90f);
            }
            s.Box(stone, 0f, 0.82f, 0.18f, 1.24f, 0.12f, 0.36f);
            var robe = MeshKit.Lathe("wallSaintRobe", new[] { new Vector2(0.2f, 0f), new Vector2(0.17f, 0.4f), new Vector2(0.14f, 0.8f), new Vector2(0.16f, 0.95f), new Vector2(0.08f, 1.05f), new Vector2(0f, 1.06f) }, 10);
            s.Put(robe, statue, new Vector3(0f, 0.88f, 0.16f), Vector3.zero, new Vector3(1f, 1f, 0.75f));
            s.Put(MeshKit.Ball(0.09f, 10, 8), statue, new Vector3(0f, 2.03f, 0.17f), new Vector3(10f, 0f, 0f), new Vector3(0.9f, 1.1f, 1f));
            Ring(s, gilt, new Vector3(0f, 2.08f, 0.08f), 0.16f, 0.014f, new Vector3(90f, 0f, 0f));
            foreach (float side in new[] { -1f, 1f })
                s.Rod(statue, new Vector3(side * 0.14f, 1.75f, 0.2f), new Vector3(side * 0.03f, 1.65f, 0.32f), 0.035f);
            s.Candle(new Vector3(-0.42f, 0.88f, 0.28f), 0.18f, 0.03f);
            s.Candle(new Vector3(0.42f, 0.88f, 0.28f), 0.14f, 0.03f);
            for (int k = 0; k < 4; k++) s.Put(MeshKit.Ball(0.03f, 6, 4), Tinted(Mat.Cloth, new Color(0.75f, 0.1f, 0.12f)), new Vector3(-0.15f + k * 0.1f, 0.91f, 0.32f), Vector3.zero, Vector3.one);
        }

        private static void WallRoseWindow(Spot s)
        {
            string stone = Tinted(Mat.Ashlar, new Color(0.6f, 0.57f, 0.52f));
            float y = Mathf.Min(2.4f, s.Ceiling - 1.1f);
            var c = new Vector3(0f, y, 0.03f);
            Disc(s, Mat.Dark, c - new Vector3(0f, 0f, 0.02f), 0.8f, 0.02f);
            Ring(s, stone, c + new Vector3(0f, 0f, 0.08f), 0.82f, 0.09f, new Vector3(90f, 0f, 0f));
            Ring(s, stone, c + new Vector3(0f, 0f, 0.08f), 0.26f, 0.04f, new Vector3(90f, 0f, 0f));
            Color[] panes = { new Color(0.8f, 0.12f, 0.1f), new Color(0.15f, 0.25f, 0.85f), new Color(0.95f, 0.7f, 0.2f), new Color(0.2f, 0.6f, 0.3f) };
            for (int k = 0; k < 12; k++)
            {
                float a = k * 30f * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                s.Put(MeshKit.Box(new Vector3(0.04f, 0.5f, 0.06f)), stone, c + dir * 0.53f + new Vector3(0f, 0f, 0.06f), Quaternion.FromToRotation(Vector3.up, dir), Vector3.one);
                float b = (k + 0.5f) * 30f * Mathf.Deg2Rad;
                var mid = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0f);
                Ring(s, stone, c + mid * 0.55f + new Vector3(0f, 0f, 0.05f), 0.11f, 0.02f, new Vector3(90f, 0f, 0f));
                GlowAt(s, DiscMesh(0.1f, 0.01f, 8), panes[k % panes.Length] * 0.45f, c + mid * 0.55f + new Vector3(0f, 0f, 0.01f), new Vector3(90f, 0f, 0f), Vector3.one);
            }
            GlowAt(s, DiscMesh(0.23f, 0.01f, 12), new Color(0.95f, 0.8f, 0.45f) * 0.5f, c + new Vector3(0f, 0f, 0.01f), new Vector3(90f, 0f, 0f), Vector3.one);
            s.Box(stone, 0f, y - 0.95f, 0.12f, 1.2f, 0.1f, 0.24f);
        }
    }
}
