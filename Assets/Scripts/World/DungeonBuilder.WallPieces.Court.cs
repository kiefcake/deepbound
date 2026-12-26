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
            var tone = s.Rng.NextDouble() < 0.5 ? Hue.Velvet : AzureHue;
            string gilt = Tinted(Mat.Gold, Hue.Gilt), cloth = Tinted(Mat.Cloth, tone), shade = Tinted(Mat.Cloth, tone * 0.6f), border = Tinted(Mat.Cloth, new Color(0.7f, 0.55f, 0.25f)), thread = Tinted(Mat.Cloth, new Color(0.86f, 0.68f, 0.3f));
            float top = Mathf.Min(3.2f, s.Ceiling - 0.4f), h = top - 0.75f;
            const float width = 1.8f, z0 = 0.1f;
            float Fold(float u, float v) => Mathf.Sin(u * Mathf.PI * 7f) * 0.022f * (0.6f + (1f - v) * 0.4f) + Mathf.Pow(1f - v, 4f) * 0.03f;
            Vector3 At(float u, float v, float lift) => new Vector3((u - 0.5f) * width, top - h + v * h, z0 + Fold(u, v) + lift);
            string key = "tap" + h.ToString("F2");
            Mesh Patch(string name, float u0, float u1, float v0, float v1, float lift, int nu, int nv) =>
                PropKit.Surface(key + name, (u, v) => At(Mathf.Lerp(u0, u1, u), Mathf.Lerp(v0, v1, v), lift), nu, nv, false);
            s.Put(Patch("cloth", 0f, 1f, 0f, 1f, 0f, 28, 4), cloth, Vector3.zero, Vector3.zero, Vector3.one);
            float bandV = 0.1f / h, edgeU = 0.05f;
            s.Put(Patch("hem", 0f, 1f, bandV * 0.5f, bandV * 1.5f, 0.004f, 28, 1), border, Vector3.zero, Vector3.zero, Vector3.one);
            s.Put(Patch("head", 0f, 1f, 1f - bandV * 1.6f, 1f - bandV * 0.6f, 0.004f, 28, 1), border, Vector3.zero, Vector3.zero, Vector3.one);
            s.Put(Patch("edgeL", edgeU, edgeU * 2f, bandV * 1.5f, 1f - bandV * 1.6f, 0.004f, 1, 4), border, Vector3.zero, Vector3.zero, Vector3.one);
            s.Put(Patch("edgeR", 1f - edgeU * 2f, 1f - edgeU, bandV * 1.5f, 1f - bandV * 1.6f, 0.004f, 1, 4), border, Vector3.zero, Vector3.zero, Vector3.one);
            for (int k = 0; k < 14; k++)
            {
                float u = (k + 0.5f) / 14f;
                s.Put(PropKit.Shard(0.018f, 0.12f, 5, 0.4f), border, At(u, 0f, 0.002f) + Vector3.up * 0.005f, new Vector3(180f, 0f, 0f), Vector3.one);
            }
            for (int k = 0; k < 7; k++)
            {
                float u = (k + 0.5f) / 7f;
                var loop = At(u, 1f, 0f);
                s.Put(ItemKit.Torus(0.05f, 0.012f, 10, 3), border, new Vector3(loop.x, top + 0.04f, z0), new Vector3(0f, 0f, 90f), Vector3.one);
            }
            s.Rod(gilt, new Vector3(-0.98f, top + 0.06f, z0), new Vector3(0.98f, top + 0.06f, z0), 0.025f, 8);
            var finial = MeshKit.Lathe("tapFinial", new[] { new Vector2(0f, 0f), new Vector2(0.035f, 0.01f), new Vector2(0.05f, 0.05f), new Vector2(0.03f, 0.09f), new Vector2(0.012f, 0.11f), new Vector2(0.02f, 0.13f), new Vector2(0f, 0.16f) }, 10);
            foreach (float side in new[] { -1f, 1f })
            {
                s.Put(finial, gilt, new Vector3(side * 0.98f, top + 0.06f, z0), new Vector3(0f, 0f, -side * 90f), Vector3.one);
                s.Put(PropKit.Bevel(new Vector3(0.05f, 0.14f, 0.12f), 0.01f), Tinted(Mat.Steel, new Color(0.25f, 0.24f, 0.24f)), new Vector3(side * 0.9f, top + 0.06f, 0.05f), Vector3.zero, Vector3.one);
            }
            const float grow = 1.6f, cv = 0.55f;
            Mesh Charge(string name, System.Func<float, float, Vector2> shape, float lift, int nu, int nv) =>
                PropKit.Surface(key + name, (a, b) => { var o = shape(a, b) * grow; return At(0.5f + o.x / width, cv + o.y / h, lift); }, nu, nv, false);
            Vector2 Rect(float a, float b, float x0, float x1, float y0, float y1) => new Vector2(Mathf.Lerp(x0, x1, a), Mathf.Lerp(y0, y1, b));
            s.Put(Charge("towerBody", (a, b) => new Vector2(Mathf.Lerp(-0.15f, 0.15f, a) * Mathf.Lerp(1f, 0.8f, b), Mathf.Lerp(-0.3f, 0.1f, b)), 0.016f, 12, 6), thread, Vector3.zero, Vector3.zero, Vector3.one);
            s.Put(Charge("towerBand", (a, b) => Rect(a, b, -0.15f, 0.15f, 0.09f, 0.13f), 0.02f, 12, 1), gilt, Vector3.zero, Vector3.zero, Vector3.one);
            for (int m = -1; m <= 1; m++)
            {
                float mx = m * 0.1f;
                s.Put(Charge("towerMerlon" + m, (a, b) => Rect(a, b, mx - 0.035f, mx + 0.035f, 0.13f, 0.2f), 0.022f, 4, 2), gilt, Vector3.zero, Vector3.zero, Vector3.one);
            }
            s.Put(Charge("towerDoor", (a, b) => Rect(a, b, -0.05f, 0.05f, -0.3f, -0.2f), 0.022f, 4, 2), shade, Vector3.zero, Vector3.zero, Vector3.one);
            s.Put(Charge("towerArch", (a, b) => new Vector2(Mathf.Cos((1f - a) * Mathf.PI), Mathf.Sin((1f - a) * Mathf.PI)) * 0.05f * b + new Vector2(0f, -0.2f), 0.022f, 6, 1), shade, Vector3.zero, Vector3.zero, Vector3.one);
            foreach (float x in new[] { -0.06f, 0.06f })
                s.Put(Charge("towerSlit" + x, (a, b) => Rect(a, b, x - 0.0125f, x + 0.0125f, -0.055f, 0.015f), 0.022f, 1, 2), shade, Vector3.zero, Vector3.zero, Vector3.one);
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
            string steel = Tinted(Mat.Steel, new Color(0.62f, 0.62f, 0.64f)), dark = Tinted(Mat.Steel, new Color(0.3f, 0.3f, 0.32f)), gilt = Tinted(Mat.Gold, Hue.Gilt);
            string red = Tinted(Mat.Cloth, Hue.Velvet), blue = Tinted(Mat.Cloth, AzureHue), leather = Tinted(Mat.Leather, new Color(0.3f, 0.18f, 0.1f));
            var c = new Vector3(0f, 1.85f, 0.2f);
            var blade = MeshKit.Lathe("armsBlade", new[] { new Vector2(0f, 0f), new Vector2(0.032f, 0.01f), new Vector2(0.028f, 0.9f), new Vector2(0.02f, 1.12f), new Vector2(0f, 1.24f) }, 4);
            var wrap = ItemKit.Torus(0.024f, 0.006f, 8, 3);
            foreach (float side in new[] { -1f, 1f })
            {
                var hilt = c + new Vector3(side * 0.62f, -0.62f, -0.1f);
                var tip = c + new Vector3(-side * 0.62f, 0.72f, -0.1f);
                var dir = (tip - hilt).normalized;
                var q = Quaternion.LookRotation(Vector3.forward, dir);
                var guard = hilt + dir * 0.2f;
                s.Put(blade, steel, guard, q, new Vector3(1f, 1f, 0.3f));
                s.Put(MeshKit.Box(new Vector3(0.012f, 0.7f, 0.004f)), dark, guard + dir * 0.4f + Vector3.forward * 0.009f, q, Vector3.one);
                s.Put(PropKit.Bevel(new Vector3(0.26f, 0.034f, 0.04f), 0.008f), gilt, guard, q, Vector3.one);
                var across = q * Vector3.right;
                foreach (float e in new[] { -1f, 1f })
                    s.Put(PropKit.Stud(0.024f, 0.035f, 0.3f), gilt, guard + across * e * 0.13f, q * Quaternion.Euler(0f, 0f, -e * 90f), Vector3.one);
                s.Rod(leather, hilt - dir * 0.02f, guard, 0.02f, 8);
                for (int k = 0; k < 4; k++) s.Put(wrap, leather, hilt + dir * (0.02f + k * 0.045f), q * Quaternion.Euler(14f, 0f, 0f), Vector3.one);
                s.Put(MeshKit.Lathe("armsPommel", new[] { new Vector2(0f, -0.04f), new Vector2(0.03f, -0.036f), new Vector2(0.045f, -0.01f), new Vector2(0.04f, 0.02f), new Vector2(0.016f, 0.035f), new Vector2(0f, 0.04f) }, 10), gilt, hilt - dir * 0.06f, q, new Vector3(1f, 1f, 0.6f));
            }

            Vector3 Face(float u, float v)
            {
                float half = v < 0.45f ? 0.38f : 0.38f * Mathf.Cos((v - 0.45f) / 0.55f * Mathf.PI * 0.5f);
                float x = (u - 0.5f) * 2f * Mathf.Max(half, 0.004f);
                return new Vector3(x, 0.45f - v * 1.0f, -x * x * 0.55f);
            }
            Mesh Patch(string key, float u0, float u1, float v0, float v1, float lift) =>
                PropKit.Surface("armsShield" + key, (u, v) => Face(Mathf.Lerp(u0, u1, u), Mathf.Lerp(v1, v0, v)) + Vector3.forward * lift, 5, 7, false);
            s.Put(Patch("tl", 0f, 0.5f, 0f, 0.45f, 0f), red, c, Vector3.zero, Vector3.one);
            s.Put(Patch("tr", 0.5f, 1f, 0f, 0.45f, 0f), blue, c, Vector3.zero, Vector3.one);
            s.Put(Patch("bl", 0f, 0.5f, 0.45f, 1f, 0f), blue, c, Vector3.zero, Vector3.one);
            s.Put(Patch("br", 0.5f, 1f, 0.45f, 1f, 0f), red, c, Vector3.zero, Vector3.one);
            s.Put(Patch("pale", 0.465f, 0.535f, 0f, 1f, 0.006f), gilt, c, Vector3.zero, Vector3.one);
            s.Put(Patch("fess", 0f, 1f, 0.415f, 0.485f, 0.006f), gilt, c, Vector3.zero, Vector3.one);
            const int rim = 18;
            for (int k = 0; k < rim; k++)
            {
                Vector3 Edge(int i)
                {
                    float t = i / (float)rim;
                    if (t < 0.25f) return Face(t * 4f, 0f);
                    if (t < 0.625f) return Face(1f, (t - 0.25f) / 0.375f);
                    return Face(0f, 1f - (t - 0.625f) / 0.375f);
                }
                s.Rod(gilt, c + Edge(k) + Vector3.back * 0.012f, c + Edge(k + 1) + Vector3.back * 0.012f, 0.018f, 5);
            }
            s.Put(MeshKit.Lathe("armsBoss", new[] { new Vector2(0.09f, 0f), new Vector2(0.07f, 0.03f), new Vector2(0.04f, 0.055f), new Vector2(0f, 0.06f) }, 12), gilt, c + new Vector3(0f, 0f, 0.004f), new Vector3(90f, 0f, 0f), Vector3.one);
            foreach (var p in new[] { new Vector2(-0.19f, 0.25f), new Vector2(0.19f, -0.22f) })
                s.Put(PropKit.Stud(0.05f, 0.012f, 0.6f), gilt, c + Face(0.5f + p.x / 0.76f, 0.45f - p.y) + Vector3.forward * 0.004f, new Vector3(90f, 45f, 0f), Vector3.one);

            var helmAt = c + new Vector3(0f, 0.5f, -0.04f);
            var helm = MeshKit.Lathe("wallHelm", new[] { new Vector2(0f, 0.3f), new Vector2(0.12f, 0.29f), new Vector2(0.16f, 0.22f), new Vector2(0.17f, 0.05f), new Vector2(0.15f, 0f) }, 12);
            s.Put(helm, steel, helmAt, Vector3.zero, Vector3.one);
            s.Put(ItemKit.Torus(0.165f, 0.012f, 16, 3), dark, helmAt + Vector3.up * 0.02f, Vector3.zero, Vector3.one);
            foreach (float y in new[] { 0.17f, 0.2f })
                s.Put(PropKit.Arc(0f, 0.172f, 48f, 132f, 0.014f, 6), Mat.Dark, helmAt + Vector3.up * y, new Vector3(0f, 0f, 90f), Vector3.one);
            s.Put(PropKit.Arc(0.16f, 0.176f, 80f, 100f, 0.16f, 2), steel, helmAt + Vector3.up * 0.1f, new Vector3(0f, 0f, 90f), Vector3.one);
            for (int k = 0; k < 5; k++)
                s.Put(MeshKit.Box(new Vector3(0.012f, 0.014f, 0.01f)), Mat.Dark, helmAt + new Vector3(-0.06f + k * 0.03f, 0.09f, 0.168f), Vector3.zero, Vector3.one);
            foreach (float side in new[] { -1f, 1f })
                s.Put(PropKit.Frond(0.5f, 0.2f, side > 0f ? 4 : 7), red, helmAt + new Vector3(side * 0.12f, 0.22f, -0.05f), new Vector3(0f, 0f, 180f + side * 38f), Vector3.one);
            s.Put(PropKit.Stud(0.05f, 0.06f, 0.6f), gilt, helmAt + Vector3.up * 0.29f, Vector3.zero, Vector3.one);
            for (int k = 0; k < 3; k++)
                s.Put(PropKit.Tongue(0.34f - k * 0.05f, 0.05f, 0.7f), Tinted(Mat.Cloth, Hue.Velvet * (1.3f + k * 0.2f)), helmAt + new Vector3((k - 1) * 0.035f, 0.33f, -0.01f), new Vector3((k - 1) * 8f, 90f, 0f), Vector3.one);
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
            string worn = Tinted(Mat.Marble, new Color(0.78f, 0.74f, 0.66f)), gilt = Tinted(Mat.Gold, Hue.Gilt * 0.8f);
            s.Box(stone, 0f, 1.9f, 0.05f, 2.1f, 0.95f, 0.1f);
            s.Box(stone, 0f, 1.38f, 0.1f, 2.2f, 0.08f, 0.2f);
            s.Box(stone, 0f, 1.33f, 0.08f, 2.12f, 0.04f, 0.16f);
            s.Box(stone, 0f, 2.42f, 0.1f, 2.2f, 0.1f, 0.2f);
            s.Box(stone, 0f, 2.35f, 0.08f, 2.12f, 0.05f, 0.16f);
            for (int i = 0; i < 18; i++) s.Box(stone, -1.02f + i * 0.12f, 2.505f, 0.15f, 0.06f, 0.06f, 0.06f);
            foreach (float x in new[] { -1.02f, -0.34f, 0.34f, 1.02f })
            {
                s.Box(stone, x, 1.88f, 0.12f, 0.07f, 0.86f, 0.05f);
                s.Put(MeshKit.Lathe("stationShaft", new[] { new Vector2(0.03f, 0f), new Vector2(0.024f, 0.04f), new Vector2(0.022f, 0.7f), new Vector2(0.03f, 0.74f) }, 8), worn, new Vector3(x, 1.46f, 0.165f), Vector3.zero, Vector3.one);
            }
            var robe = MeshKit.Lathe("stationRobe", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.085f, 0f), new Vector2(0.08f, 0.04f), new Vector2(0.065f, 0.16f), new Vector2(0.05f, 0.26f), new Vector2(0.055f, 0.3f), new Vector2(0.03f, 0.34f), new Vector2(0f, 0.345f),
            }, 8);
            var head = MeshKit.Ball(0.042f, 8, 6);
            void Figure(Vector3 foot, float lean, float scale, bool halo)
            {
                s.Put(robe, carve, foot, new Vector3(0f, 0f, lean), new Vector3(scale, scale, scale * 0.55f));
                var neck = foot + Quaternion.Euler(0f, 0f, lean) * Vector3.up * 0.35f * scale;
                s.Put(head, carve, neck + Vector3.up * 0.035f * scale, Vector3.zero, new Vector3(0.9f, 1.05f, 0.8f) * scale);
                if (halo) Disc(s, gilt, neck + new Vector3(0f, 0.045f * scale, -0.02f), 0.065f * scale, 0.008f);
                for (int k = 0; k < 3; k++)
                    s.Box(worn, foot.x + (k - 1) * 0.03f * scale, foot.y + 0.09f * scale, foot.z + 0.03f, 0.008f, 0.16f * scale, 0.01f, 0f, 0f, lean + (k - 1) * 4f);
            }
            for (int k = 0; k < 3; k++)
            {
                float x = -0.68f + k * 0.68f;
                s.Box(recess, x, 1.8f, 0.101f, 0.54f, 0.5f, 0.01f);
                Disc(s, recess, new Vector3(x, 2.05f, 0.095f), 0.27f, 0.01f, 1f, 0.75f);
                float w = 0.56f, r = w * 0.62f, off = w * 0.12f;
                float apex = Mathf.Atan2(off, Mathf.Sqrt(r * r - off * off)) * Mathf.Rad2Deg;
                s.Put(PropKit.Arc(r - 0.04f, r, -90f, -apex, 0.05f, 6), stone, new Vector3(x + off, 2.02f, 0.125f), new Vector3(0f, 90f, 0f), Vector3.one);
                s.Put(PropKit.Arc(r - 0.04f, r, apex, 90f, 0.05f, 6), stone, new Vector3(x - off, 2.02f, 0.125f), new Vector3(0f, 90f, 0f), Vector3.one);
                s.Box(stone, x, 1.55f, 0.13f, 0.6f, 0.05f, 0.06f);
                var ground = new Vector3(x, 1.575f, 0.12f);
                switch (k)
                {
                    case 0:
                        Figure(ground + new Vector3(-0.1f, 0f, 0f), 0f, 1f, true);
                        Figure(ground + new Vector3(0.1f, 0f, 0f), 6f, 0.72f, false);
                        s.Rod(carve, ground + new Vector3(-0.06f, 0.26f, 0.03f), ground + new Vector3(0.06f, 0.2f, 0.04f), 0.014f, 5);
                        break;
                    case 1:
                        Figure(ground + new Vector3(-0.04f, 0f, 0f), -14f, 0.95f, true);
                        s.Rod(carve, ground + new Vector3(-0.2f, 0.02f, 0.05f), ground + new Vector3(0.18f, 0.44f, 0.05f), 0.016f, 5);
                        s.Rod(carve, ground + new Vector3(0.0f, 0.36f, 0.055f), ground + new Vector3(0.2f, 0.22f, 0.055f), 0.016f, 5);
                        Figure(ground + new Vector3(0.18f, 0f, 0f), 4f, 0.8f, false);
                        break;
                    default:
                        s.Box(carve, x, 1.63f, 0.14f, 0.34f, 0.11f, 0.06f);
                        s.Box(worn, x, 1.69f, 0.145f, 0.36f, 0.02f, 0.06f);
                        Figure(ground + new Vector3(-0.15f, 0.1f, 0f), 10f, 0.85f, false);
                        Figure(ground + new Vector3(0.15f, 0.1f, 0f), -10f, 0.85f, true);
                        s.Put(PropKit.Stud(0.02f, 0.06f, 0.2f), carve, ground + new Vector3(0f, 0.15f, 0.04f), Vector3.zero, Vector3.one);
                        break;
                }
                for (int n = 0; n <= k; n++) s.Box(gilt, x - 0.05f * k + n * 0.1f, 1.43f, 0.2f, 0.025f, 0.07f, 0.012f);
            }
            s.Put(MeshKit.Lathe("stationCorbel", new[] { new Vector2(0f, 0f), new Vector2(0.05f, 0.02f), new Vector2(0.09f, 0.12f), new Vector2(0.12f, 0.16f), new Vector2(0f, 0.16f) }, 8, true, 180f), stone, new Vector3(0f, 1.18f, 0.05f), new Vector3(0f, -90f, 0f), Vector3.one);
            s.Candle(new Vector3(0f, 1.34f, 0.15f), 0.1f, 0.022f);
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
