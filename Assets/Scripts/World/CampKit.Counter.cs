using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class CampKit
    {
        // wares shares the merchant's own space: the counter top is 0.89 m up and 0.9 m in front of him, buyers stand on +z.
        public static void SilasWares(Transform wares)
        {
            var put = Into(wares, "Ware");
            Vector3 Top(float along, float depth = 0f) => new Vector3(along, 0.89f, 0.9f + depth);
            var gold = new Color(0.86f, 0.66f, 0.34f);
            var red = PropKit.Emissive(new Color(0.85f, 0.08f, 0.08f), 1f);

            Draught(put, wares, Top(-0.66f, 0.02f), 1f, 14f, red);
            Draught(put, wares, Top(-0.43f, -0.05f), 0.86f, -30f, red);
            EmberBowl(put, wares, Top(-0.08f));
            SigilTablet(put, wares, Top(0.3f, -0.02f));

            var cushion = Top(0.62f, 0.02f);
            put(Loft("Cushion", new[] { new Row(0f, 0.085f, 0.075f), new Row(0.012f, 0.108f, 0.092f), new Row(0.03f, 0.108f, 0.092f), new Row(0.046f, 0.07f, 0.06f), new Row(0.05f, 0.02f, 0.018f) }, 24, 2, 0.55f), Mat.Cloth, new Color(0.3f, 0.08f, 0.14f), cushion, Quaternion.identity);
            Jewel(put, wares, cushion + new Vector3(0f, 0.058f, 0.006f), Quaternion.Euler(-68f, 0f, 0f), 0.036f, PropKit.Emissive(new Color(0.35f, 0.62f, 1f), 1.1f), gold);

            var rack = Top(0.95f);
            put(MeshKit.Lathe("campRackPost", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.075f, 0.002f), new Vector2(0.075f, 0.014f), new Vector2(0.03f, 0.026f), new Vector2(0.013f, 0.05f), new Vector2(0.012f, 0.2f), new Vector2(0.021f, 0.22f), new Vector2(0.012f, 0.24f), new Vector2(0.011f, 0.43f), new Vector2(0.02f, 0.45f), new Vector2(0.012f, 0.475f), new Vector2(0f, 0.482f),
            }, 14, false), Mat.Wood, Oak, rack, Quaternion.identity);
            put(MeshKit.Lathe("campRackBar", new[] { new Vector2(0f, -0.2f), new Vector2(0.015f, -0.194f), new Vector2(0.009f, -0.178f), new Vector2(0.009f, 0.178f), new Vector2(0.015f, 0.194f), new Vector2(0f, 0.2f) }, 12, false), Mat.Wood, Oak, rack + Vector3.up * 0.43f, Quaternion.Euler(0f, 0f, 90f));
            var gems = new[] { red, PropKit.Emissive(Loot.LootInfo.SigilColor, 1f), PropKit.Emissive(new Color(0.35f, 0.62f, 1f), 1.1f) };
            for (int i = 0; i < 3; i++)
            {
                var hang = rack + new Vector3(-0.13f + i * 0.13f, 0.42f, 0.012f);
                float drop = 0.13f + (i % 2) * 0.03f;
                foreach (float s in new[] { -1f, 1f })
                    Rod(put, hang + Vector3.right * s * 0.022f, hang + new Vector3(s * 0.004f, -drop, 0f), 0.0045f, Mat.Gold, gold);
                Jewel(put, wares, hang + Vector3.down * (drop + 0.026f), Quaternion.identity, 0.024f, gems[i], gold);
            }
            MeshKit.MergeParts(wares);
            // PropColliders skips the name Decor: one box round the merged goods would wall off the counter.
            foreach (Transform ware in wares) ware.name = "Decor";
        }

        private static void Jewel(Sink put, Transform wares, Vector3 at, Quaternion facing, float radius, Color glow, Color gold)
        {
            var ring = facing * Quaternion.Euler(90f, 0f, 0f);
            put(ItemKit.Torus(radius, radius * 0.2f, 24, 6), Mat.Gold, gold, at, ring);
            put(MeshKit.Cylinder(radius * 0.95f, radius * 0.95f, radius * 0.16f, 18), Mat.Gold, gold, at - facing * Vector3.forward * radius * 0.12f, ring);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                put(PropKit.Rivet(radius * 0.22f), Mat.Gold, gold, at + facing * new Vector3(Mathf.Cos(a) * radius * 1.12f, Mathf.Sin(a) * radius * 1.12f, radius * 0.08f), ring);
            }
            PropKit.Glow(wares, "Gem", ItemKit.Gem(radius * 0.72f, radius * 0.95f), glow, at + facing * Vector3.forward * radius * 0.1f, ring.eulerAngles);
        }

        private static void Draught(Sink put, Transform wares, Vector3 foot, float size, float yaw, Color liquid)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            string key = size.ToString("F2");
            PropKit.Glow(wares, "Liquid", MeshKit.Lathe("campDraught" + key, Scaled(size, (0f, 0.004f), (0.06f, 0.004f), (0.088f, 0.028f), (0.1f, 0.072f), (0.094f, 0.112f), (0.078f, 0.135f)), 24, false), liquid, foot);
            PropKit.Glow(wares, "Glass", MeshKit.Lathe("campDraughtGlass" + key, Scaled(size, (0.078f, 0.135f), (0.056f, 0.158f), (0.034f, 0.178f), (0.029f, 0.23f), (0.029f, 0.25f)), 24, false), liquid * 0.32f, foot);
            put(ItemKit.Torus(0.033f * size, 0.007f * size, 18, 6), Mat.Gold, new Color(0.86f, 0.66f, 0.34f), foot + Vector3.up * 0.25f * size, Quaternion.identity);
            put(MeshKit.Lathe("campCork" + key, Scaled(size, (0f, 0.24f), (0.024f, 0.24f), (0.028f, 0.285f), (0.024f, 0.292f), (0f, 0.293f)), 14, false), Mat.Wood, Oak, foot, turn);
            for (int i = 0; i < 3; i++) put(ItemKit.Torus(0.033f * size, 0.0045f * size, 18, 4), Mat.Leather, Rope, foot + Vector3.up * (0.186f + i * 0.008f) * size, Quaternion.Euler(i * 2f - 2f, 0f, 0f));
            // Two window glints keep the round glass from reading as a flat disc: emission alone carries no shading.
            var side = turn * Quaternion.Euler(0f, -24f, 0f);
            var glint = PropKit.Emissive(new Color(1f, 0.72f, 0.66f), 0.8f);
            PropKit.Glow(wares, "Glint", ItemKit.Orb(0.01f, 10, 6), glint, foot + side * new Vector3(0f, 0.102f, 0.0935f) * size, (side * Quaternion.Euler(-14f, 0f, 0f)).eulerAngles, new Vector3(0.7f, 2.2f, 0.35f) * size);
            var tag = turn * Quaternion.Euler(0f, 26f, 0f);
            put(PropKit.Arc(0.1f * size, 0.1025f * size, -24f, 24f, 0.036f * size, 8), Mat.Cloth, Burlap, foot + Vector3.up * 0.078f * size, tag * Quaternion.Euler(0f, 0f, 90f) * Quaternion.Euler(90f, 0f, 0f));
        }

        private static void EmberBowl(Sink put, Transform wares, Vector3 foot)
        {
            put(MeshKit.Lathe("campEmberBowl", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.075f, 0.002f), new Vector2(0.078f, 0.014f), new Vector2(0.066f, 0.022f), new Vector2(0.12f, 0.04f), new Vector2(0.162f, 0.078f), new Vector2(0.175f, 0.106f), new Vector2(0.168f, 0.112f), new Vector2(0.152f, 0.098f), new Vector2(0.11f, 0.06f), new Vector2(0f, 0.05f),
            }, 28, false), Mat.Wood, Oak, foot, Quaternion.identity);
            put(ItemKit.Torus(0.166f, 0.005f, 28, 5), Mat.Gold, new Color(0.86f, 0.66f, 0.34f), foot + Vector3.up * 0.084f, Quaternion.identity);
            var rng = new System.Random(5);
            for (int i = 0; i < 13; i++)
            {
                float a = i * 2.4f, r = 0.034f * Mathf.Sqrt(i);
                float size = 0.052f + (float)rng.NextDouble() * 0.016f;
                PropKit.Glow(wares, "BowlEmber", PropKit.Rock(i, 0.3f), PropKit.Emissive(Loot.LootInfo.EmberColor, i % 3 == 0 ? 1.3f : 0.55f),
                    foot + new Vector3(Mathf.Cos(a) * r, 0.108f - r * 0.24f, Mathf.Sin(a) * r), new Vector3(i * 67f, i * 131f, 0f), Vector3.one * size);
            }
        }

        private static void SigilTablet(Sink put, Transform wares, Vector3 foot)
        {
            var lean = Quaternion.Euler(-14f, 0f, 0f);
            var outline = new Vector2[16];
            outline[0] = new Vector2(-0.092f, 0f);
            outline[15] = new Vector2(0.092f, 0f);
            for (int i = 0; i < 14; i++)
            {
                float a = Mathf.PI * (1f - i / 13f);
                outline[i + 1] = new Vector2(Mathf.Cos(a) * 0.092f, 0.165f + Mathf.Sin(a) * 0.085f);
            }
            var slab = foot + new Vector3(0f, 0.022f, 0.01f);
            // Extrude runs along x; the quarter turn faces the slab to the buyer.
            put(PropKit.Extrude("campTablet", outline, 0.032f), Mat.Marble, Block, slab, lean * Quaternion.Euler(0f, 90f, 0f));
            put(PropKit.Bevel(new Vector3(0.23f, 0.024f, 0.09f), 0.007f), Mat.Wood, Oak, foot + new Vector3(0f, 0.012f, 0.005f), Quaternion.identity);
            foreach (float s in new[] { -1f, 1f })
                Rod(put, foot + new Vector3(s * 0.05f, 0.012f, -0.12f), foot + new Vector3(s * 0.028f, 0.19f, -0.055f), 0.014f, Mat.Wood, Oak);
            put(PropKit.Bevel(new Vector3(0.23f, 0.018f, 0.012f), 0.004f), Mat.Wood, Oak, foot + new Vector3(0f, 0.032f, 0.044f), Quaternion.identity);

            var glow = PropKit.Emissive(Loot.LootInfo.SigilColor, 1.4f);
            var face = lean * Quaternion.Euler(90f, 0f, 0f);
            Vector3 On(float x, float y) => slab + lean * new Vector3(x, y, 0.0165f);
            PropKit.Glow(wares, "Glyph", ItemKit.Torus(0.054f, 0.0032f, 28, 4), glow, On(0f, 0.15f), face.eulerAngles);
            PropKit.Glow(wares, "Glyph", ItemKit.Torus(0.018f, 0.0032f, 18, 4), glow, On(0f, 0.15f), face.eulerAngles);
            for (int i = 0; i < 4; i++)
            {
                var spoke = Quaternion.Euler(0f, 0f, i * 90f + 45f);
                var p = On(0f, 0.15f) + lean * (spoke * Vector3.up * 0.036f);
                PropKit.Glow(wares, "Glyph", PropKit.Bevel(new Vector3(0.0065f, 0.036f, 0.005f), 0.0015f), glow, p, (lean * spoke).eulerAngles);
            }
            foreach (float x in new[] { -0.03f, 0f, 0.03f })
                PropKit.Glow(wares, "Glyph", PropKit.Bevel(new Vector3(0.017f, 0.006f, 0.005f), 0.0015f), glow, On(x, 0.066f), lean.eulerAngles);
        }
    }
}
