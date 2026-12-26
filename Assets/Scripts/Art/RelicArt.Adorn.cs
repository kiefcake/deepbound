using Deepbound.Loot;
using UnityEngine;

namespace Deepbound.Art
{
    public static partial class RelicArt
    {
        private static readonly Vector3 Up = new Vector3(-90f, 0f, 0f), Flat = new Vector3(90f, 0f, 0f);

        private static void Adorn(Transform root, Relic relic, Color c)
        {
            var gold = ItemKit.Gold;
            var dark = ItemKit.DarkGold;
            var iron = ItemKit.BlackIron;
            switch (relic)
            {
                case Relic.VampiricFang:
                    ItemKit.Filigree(root, "CapLace", new Vector3(0f, 0.088f, 0f), Vector3.zero, 0.035f, 8, 0.0022f, gold);
                    ItemKit.Setting(root, "CapGem", new Vector3(0f, 0.116f, 0.033f), new Vector3(-12f, 0f, 0f), 0.009f, c, gold);
                    ItemKit.Rivets(root, "CapRivet", new Vector3(0f, 0.131f, 0f), Vector3.up, 0.028f, 8, 0.0028f, dark);
                    ItemKit.Chain(root, "Chain", new Vector3(0f, 0.17f, 0f), new Vector3(0f, 0.25f, 0f), 0.012f, gold);
                    break;
                case Relic.ThunderSigil:
                    Solid(root, "PlinthTrim", ItemKit.Slab(new Vector3(0.138f, 0.008f, 0.096f)), Mat.Gold, dark, new Vector3(0f, -0.112f, 0f));
                    Solid(root, "PlinthFoot", ItemKit.Slab(new Vector3(0.15f, 0.012f, 0.104f)), Mat.Marble, new Color(0.3f, 0.31f, 0.35f), new Vector3(0f, -0.15f, 0f));
                    ItemKit.Setting(root, "Heartstone", new Vector3(0f, -0.075f, 0.036f), Vector3.zero, 0.012f, c, gold);
                    for (int i = 0; i < 5; i++)
                        Solid(root, "CrownSpike" + i, ItemKit.Thorn(0.008f, 0.03f), Mat.Gold, gold, new Vector3(-0.04f + i * 0.02f, 0.085f, 0f), new Vector3(0f, 0f, (i - 2) * 14f));
                    for (int i = 0; i < 3; i++)
                        Lit(root, "PlinthRune" + i, ItemKit.Slab(new Vector3(0.016f, 0.012f, 0.004f)), c * 1.4f, new Vector3(-0.035f + i * 0.035f, -0.13f, 0.046f));
                    break;
                case Relic.BerserkersBrand:
                {
                    var brand = root.Find("Brand");
                    for (int i = 0; i < 4; i++) Solid(brand, "GripWrap" + i, ItemKit.Torus(0.021f, 0.0025f), Mat.Leather, new Color(0.35f, 0.2f, 0.12f), new Vector3(0f, 0.052f + i * 0.018f, 0f));
                    ItemKit.Filigree(brand, "Ferrule", new Vector3(0f, 0.046f, 0f), Vector3.zero, 0.02f, 6, 0.0025f, dark);
                    for (int i = 0; i < 5; i++)
                        Lit(brand, "Cinder" + i, ItemKit.Orb(0.004f), c * 2f, new Vector3(Mathf.Cos(i * 1.3f) * 0.05f, -0.12f + i * 0.012f, Mathf.Sin(i * 1.3f) * 0.03f));
                    break;
                }
                case Relic.BoneWard:
                {
                    var ward = root.Find("Ward");
                    ItemKit.Filigree(ward, "InnerLace", Vector3.zero, Vector3.zero, 0.056f, 8, 0.0025f, gold);
                    ItemKit.Rivets(ward, "FrameStud", Vector3.zero, Vector3.up, 0.085f, 8, 0.0045f, ItemKit.Ivory, Mathf.PI / 8f);
                    ItemKit.Tassel(root, "Tassel", new Vector3(0f, -0.1f, 0f), 0.08f, ItemKit.Oxblood, gold);
                    break;
                }
                case Relic.PhoenixFeather:
                {
                    var feather = root.Find("Feather");
                    ItemKit.Filigree(feather, "QuillCap", new Vector3(0f, 0.02f, 0f), Vector3.zero, 0.008f, 4, 0.0018f, gold);
                    Solid(feather, "Nib", ItemKit.Tube(0.008f, 0.006f, 0.03f, 10), Mat.Gold, gold, new Vector3(0f, -0.005f, 0f));
                    for (int i = 0; i < 7; i++)
                        Lit(feather, "Spark" + i, ItemKit.Orb(0.0035f), new Color(1f, 0.6f, 0.2f) * 2f, new Vector3((i % 2 == 0 ? 1f : -1f) * (0.04f + 0.01f * i), 0.12f + i * 0.025f, 0.01f));
                    break;
                }
                case Relic.GildedSkull:
                    for (int i = 0; i < 9; i++)
                    {
                        float a = (i * 40f) * Mathf.Deg2Rad;
                        var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        Solid(root, "CrownPoint" + i, ItemKit.Thorn(0.007f, i % 2 == 0 ? 0.032f : 0.022f), Mat.Gold, gold, dir * 0.066f + Vector3.up * 0.045f);
                    }
                    ItemKit.Setting(root, "BrowGem", new Vector3(0f, 0.05f, 0.068f), new Vector3(-20f, 0f, 0f), 0.011f, c, gold);
                    ItemKit.Engrave(root, "Circlet", new Vector3(0f, 0.034f, 0f), Vector3.zero, 0.071f, 0.0022f, dark, 16);
                    for (int i = 0; i < 6; i++)
                        Solid(root, "Tooth" + i, ItemKit.Slab(new Vector3(0.008f, 0.012f, 0.006f)), Mat.Bone, ItemKit.Ivory, new Vector3(-0.025f + i * 0.01f, -0.058f, 0.06f));
                    break;
                case Relic.FrostCharm:
                    ItemKit.Filigree(root, "Cage", new Vector3(0f, -0.115f, 0f), Vector3.zero, 0.062f, 10, 0.0028f, ItemKit.Silver);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 72f + 20f;
                        Lit(root, "Splinter" + i, Crystal, c * 0.9f, Quaternion.Euler(0f, a, 0f) * new Vector3(0.05f, -0.125f, 0f), new Vector3(0f, a, 38f), Vector3.one * 0.32f);
                    }
                    ItemKit.Rivets(root, "Rime", new Vector3(0f, -0.11f, 0f), Vector3.up, 0.062f, 10, 0.003f, Color.white);
                    break;
                case Relic.EchoStone:
                    ItemKit.Setting(root, "Eye", new Vector3(0f, 0.046f, 0f), Up, 0.013f, c, ItemKit.Silver);
                    ItemKit.Engrave(root, "Girdle", Vector3.zero, Vector3.zero, 0.074f, 0.0025f, ItemKit.Silver, 14);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60f * Mathf.Deg2Rad;
                        Lit(root, "Glyph" + i, ItemKit.Slab(new Vector3(0.012f, 0.003f, 0.004f)), c * 1.3f, new Vector3(Mathf.Cos(a) * 0.05f, 0.038f, Mathf.Sin(a) * 0.04f), new Vector3(0f, -i * 60f, 0f));
                    }
                    break;
                case Relic.GhostLantern:
                    ItemKit.Filigree(root, "CapLace", new Vector3(0f, 0.048f, 0f), Vector3.zero, 0.045f, 8, 0.0024f, ItemKit.DarkGold);
                    ItemKit.Rivets(root, "FootRivet", new Vector3(0f, -0.105f, 0f), Vector3.up, 0.048f, 10, 0.003f, gold);
                    ItemKit.Chain(root, "Hanger", new Vector3(0f, 0.13f, 0f), new Vector3(0f, 0.2f, 0f), 0.012f, dark);
                    ItemKit.Setting(root, "Finial", new Vector3(0f, 0.08f, 0f), Up, 0.009f, c, gold);
                    break;
                case Relic.ThornedMail:
                {
                    var crown = root.Find("Crown");
                    for (int i = 0; i < 12; i++)
                    {
                        float a = (i * 30f + 15f) * Mathf.Deg2Rad;
                        var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        Solid(crown, "Barb" + i, ItemKit.Thorn(0.005f, 0.028f), Mat.Bone, new Color(0.55f, 0.46f, 0.33f), dir * 0.084f + Vector3.up * 0.016f, Along((dir * 1.2f + Vector3.up * 0.4f).normalized));
                        if (i % 3 == 0) Lit(crown, "Blood" + i, ItemKit.Orb(0.004f), ItemKit.Oxblood * 3f, dir * 0.105f + Vector3.up * 0.024f, Vector3.zero, new Vector3(1f, 1.5f, 1f));
                    }
                    Solid(crown, "Binding", ItemKit.Torus(0.074f, 0.004f), Mat.Leather, new Color(0.3f, 0.2f, 0.12f), new Vector3(0f, 0.008f, 0f), new Vector3(0f, 20f, 0f));
                    ItemKit.Setting(crown, "Clasp", new Vector3(0f, 0.01f, 0.084f), Vector3.zero, 0.011f, c, ItemKit.Silver);
                    break;
                }
                case Relic.HeartOfTheDeep:
                    for (int i = 0; i < 4; i++)
                        Lit(root, "Vein" + i, ItemKit.Torus(0.06f, 0.0016f, 28, 6, 110f), c * 1.8f, new Vector3(0f, -0.01f, 0f), new Vector3(i * 40f - 50f, i * 70f, 80f));
                    ItemKit.Filigree(root, "Cage", new Vector3(0f, 0.045f, 0f), Vector3.zero, 0.04f, 6, 0.0026f, ItemKit.Silver);
                    for (int i = 0; i < 3; i++)
                        Solid(root, "Pearl" + i, ItemKit.Orb(0.007f), Mat.Marble, new Color(0.95f, 0.93f, 0.9f), Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0.05f, -0.05f, 0.02f));
                    break;
                case Relic.ExecutionersCoin:
                {
                    var coin = root.Find("Coin");
                    foreach (float side in new[] { -1f, 1f })
                        ItemKit.Engrave(coin, "Legend" + side, new Vector3(0f, side * 0.0095f, 0f), Vector3.zero, 0.083f, 0.0018f, new Color(0.5f, 0.48f, 0.44f), 24);
                    ItemKit.Rivets(coin, "Milling", Vector3.zero, Vector3.up, 0.103f, 28, 0.0035f, new Color(0.55f, 0.53f, 0.5f));
                    Solid(coin, "Loop", ItemKit.Torus(0.014f, 0.0035f), Mat.Steel, new Color(0.6f, 0.58f, 0.55f), new Vector3(0f, 0f, 0.112f), new Vector3(0f, 0f, 90f));
                    break;
                }
                case Relic.WarlordsHorn:
                {
                    var horn = root.Find("Horn");
                    ItemKit.Tassel(horn, "Tassel", new Vector3(0.025f, 0.06f, 0f), 0.07f, new Color(0.7f, 0.12f, 0.1f), gold);
                    Solid(horn, "Strap", ItemKit.Torus(0.11f, 0.004f, 36, 6, 150f), Mat.Leather, new Color(0.33f, 0.2f, 0.12f), new Vector3(0.09f, 0.08f, 0f), new Vector3(90f, 0f, 120f));
                    ItemKit.Filigree(horn, "MouthLace", new Vector3(0f, -0.012f, 0f), Vector3.zero, 0.013f, 6, 0.0018f, gold);
                    break;
                }
                case Relic.WintersTooth:
                    ItemKit.Filigree(root, "Cap", new Vector3(0f, 0.06f, 0f), Vector3.zero, 0.046f, 8, 0.0025f, ItemKit.Silver);
                    ItemKit.Chain(root, "Chain", new Vector3(0f, 0.17f, 0f), new Vector3(0f, 0.24f, 0f), 0.011f, ItemKit.Silver);
                    for (int i = 0; i < 8; i++)
                    {
                        var dir = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
                        Lit(root, "Frost" + i, ItemKit.Thorn(0.004f, 0.022f), c * 1.3f, dir * 0.03f + Vector3.down * (0.07f + 0.01f * (i % 3)), Along((dir + Vector3.down * 0.6f).normalized));
                    }
                    break;
                case Relic.ChoristersBell:
                    ItemKit.Engrave(root, "Waist", new Vector3(0f, -0.05f, 0f), Vector3.zero, 0.051f, 0.0022f, dark, 16);
                    ItemKit.Engrave(root, "Sound", new Vector3(0f, -0.085f, 0f), Vector3.zero, 0.063f, 0.0022f, dark, 20);
                    ItemKit.Filigree(root, "Collar", new Vector3(0f, 0.045f, 0f), Vector3.zero, 0.016f, 6, 0.002f, gold);
                    ItemKit.Tassel(root, "Ribbon", new Vector3(0f, 0.15f, 0f), 0.05f, new Color(0.25f, 0.3f, 0.75f), gold);
                    break;
                case Relic.BannerOfTheFallen:
                    for (int i = 0; i < 7; i++)
                        Solid(root, "Fringe" + i, ItemKit.Orb(0.004f), Mat.Gold, gold, new Vector3(-0.054f + i * 0.018f, -0.058f + Mathf.Abs(i - 3) * 0.006f, 0.011f));
                    foreach (float side in new[] { 0.002f, 0.128f })
                        ItemKit.Tassel(root, "BarTassel", new Vector3(side, 0.11f, 0.004f), 0.045f, ItemKit.Oxblood, gold);
                    for (int i = 0; i < 3; i++) Solid(root, "PoleBand" + i, ItemKit.Torus(0.008f, 0.0022f), Mat.Gold, dark, new Vector3(0f, -0.25f + i * 0.08f, 0f));
                    break;
                case Relic.SharedVow:
                {
                    var pair = root.Find("Vow");
                    ItemKit.Engrave(pair, "OathA", new Vector3(-0.03f, 0f, 0f), Flat, 0.055f, 0.0022f, dark, 18);
                    ItemKit.Engrave(pair, "OathB", new Vector3(0.03f, 0f, 0f), Vector3.zero, 0.055f, 0.0022f, ItemKit.Silver * 0.8f, 18);
                    ItemKit.Setting(pair, "VowGemA", new Vector3(-0.03f, 0.068f, 0f), Up, 0.011f, c, gold);
                    ItemKit.Setting(pair, "VowGemB", new Vector3(0.088f, 0f, 0f), new Vector3(0f, 90f, 0f), 0.011f, c, ItemKit.Silver);
                    break;
                }
                case Relic.WhettedFang:
                    Solid(root, "Whetstone", ItemKit.Slab(new Vector3(0.09f, 0.022f, 0.03f)), Mat.Marble, new Color(0.42f, 0.42f, 0.45f), new Vector3(-0.05f, -0.13f, 0.01f), new Vector3(0f, 20f, 6f));
                    ItemKit.Tassel(root.Find("Knife"), "Lanyard", new Vector3(0f, -0.165f, 0f), 0.045f, new Color(0.55f, 0.45f, 0.3f), dark);
                    break;
                case Relic.ConvergentStar:
                    Solid(root, "Orbit2", ItemKit.Torus(0.1f, 0.003f), Mat.Gold, dark, Vector3.zero, new Vector3(60f, 30f, 0f));
                    Solid(root, "Orbit3", ItemKit.Torus(0.07f, 0.0025f), Mat.Gold, gold, Vector3.zero, new Vector3(-50f, -40f, 0f));
                    ItemKit.Rivets(root, "OrbitStar", Vector3.zero, Vector3.forward, 0.085f, 8, 0.004f, gold, 0.2f);
                    break;
                case Relic.PlagueCenser:
                    ItemKit.Rivets(root, "Girdle", new Vector3(0f, -0.03f, 0f), Vector3.up, 0.061f, 14, 0.0035f, ItemKit.DarkGold);
                    ItemKit.Filigree(root, "LidLace", new Vector3(0f, 0.03f, 0f), Vector3.zero, 0.028f, 6, 0.0022f, ItemKit.DarkGold);
                    ItemKit.Chain(root, "Chain", new Vector3(0f, 0.058f, 0f), new Vector3(0f, 0.14f, 0f), 0.01f, iron * 1.4f);
                    break;
                case Relic.CinderCrown:
                {
                    var crown = root.Find("Crown");
                    ItemKit.Rivets(crown, "BandRivet", new Vector3(0f, 0.022f, 0f), Vector3.up, 0.075f, 12, 0.0035f, new Color(0.35f, 0.3f, 0.28f), 0.26f);
                    ItemKit.Setting(crown, "Heartfire", new Vector3(0f, 0.022f, 0.077f), Vector3.zero, 0.012f, c, new Color(0.3f, 0.27f, 0.25f));
                    break;
                }
                case Relic.HoundsCollar:
                {
                    var collar = root.Find("Collar");
                    Solid(collar, "DRing", ItemKit.Torus(0.016f, 0.003f, 24, 6, 200f), Mat.Steel, ItemKit.Silver, new Vector3(0f, 0f, 0.092f), new Vector3(0f, 90f, 0f));
                    ItemKit.Rivets(collar, "Rivet", Vector3.zero, Vector3.up, 0.08f, 16, 0.003f, ItemKit.Silver, 0.2f);
                    Solid(collar, "Prong", ItemKit.Slab(new Vector3(0.004f, 0.02f, 0.004f)), Mat.Steel, ItemKit.Silver, new Vector3(0f, 0f, -0.086f));
                    ItemKit.Engrave(root, "TagRim", new Vector3(0f, -0.1f, 0.033f), Flat, 0.02f, 0.0016f, dark, 10);
                    break;
                }
                case Relic.BlackCandle:
                    ItemKit.Filigree(root, "DishLace", new Vector3(0f, -0.086f, 0f), Vector3.zero, 0.055f, 10, 0.0025f, iron * 1.6f);
                    Solid(root, "Pool", ItemKit.Cabochon(0.04f, 0.01f), Mat.Dark, new Color(0.12f, 0.1f, 0.12f), new Vector3(0f, -0.087f, 0f));
                    for (int i = 0; i < 4; i++)
                        Solid(root, "Run" + i, ItemKit.Tube(0.005f, 0.003f, 0.05f + 0.01f * i, 8), Mat.Dark, new Color(0.14f, 0.11f, 0.14f), new Vector3(Mathf.Cos(i * 1.6f + 0.4f) * 0.027f, 0.0f - i * 0.012f, Mathf.Sin(i * 1.6f + 0.4f) * 0.027f), new Vector3(180f, 0f, 0f));
                    break;
                case Relic.MisersTooth:
                    ItemKit.Setting(root, "CapGem", new Vector3(0f, 0.04f, 0.022f), Vector3.zero, 0.008f, new Color(0.4f, 1f, 0.5f), gold);
                    ItemKit.Chain(root, "Chain", new Vector3(0f, 0.08f, 0f), new Vector3(0f, 0.15f, 0f), 0.01f, gold);
                    for (int i = 0; i < 4; i++)
                        Lit(root, "Stack" + i, ItemKit.Tube(0.017f, 0.017f, 0.004f, 12), c * 1.05f, new Vector3(0.05f, -0.13f + i * 0.005f, 0f), new Vector3(0f, i * 23f, 0f));
                    break;
                case Relic.WellspringCup:
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 120f;
                        var at = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.005f, 0.064f);
                        ItemKit.Setting(root, "BowlGem" + i, at, new Vector3(-10f, a, 0f), 0.008f, c, gold);
                    }
                    ItemKit.Engrave(root, "FootBand", new Vector3(0f, -0.116f, 0f), Vector3.zero, 0.046f, 0.002f, dark, 18);
                    ItemKit.Filigree(root, "Knop", new Vector3(0f, -0.08f, 0f), Vector3.zero, 0.02f, 6, 0.002f, dark);
                    break;
                case Relic.DancersTether:
                    ItemKit.Filigree(root, "CharmCage", new Vector3(0f, -0.15f, 0f), new Vector3(90f, 0f, 0f), 0.018f, 6, 0.0018f, gold);
                    ItemKit.Tassel(root, "RibbonEnd", new Vector3(0.056f, -0.145f, 0.02f), 0.04f, c * 0.8f, gold);
                    break;
                case Relic.LifelineRope:
                {
                    var coil = root.Find("Coil");
                    for (int i = 0; i < 3; i++) Solid(coil, "Whip" + i, ItemKit.Slab(new Vector3(0.024f, 0.09f, 0.02f)), Mat.Cloth, new Color(0.5f, 0.12f, 0.1f), Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0.075f, 0f, 0f), new Vector3(0f, i * 120f, 0f));
                    Solid(root, "Tag", ItemKit.Slab(new Vector3(0.03f, 0.022f, 0.004f)), Mat.Gold, gold, new Vector3(-0.07f, 0.05f, 0.025f));
                    break;
                }
                case Relic.RegicidePin:
                    ItemKit.Filigree(root, "BandLace", new Vector3(0f, 0.1f, 0f), Vector3.zero, 0.04f, 10, 0.0022f, dark);
                    ItemKit.Setting(root, "Gem", new Vector3(0f, 0.105f, 0.04f), Vector3.zero, 0.011f, c, gold);
                    break;
                case Relic.TrophyHook:
                    foreach (float sy in new[] { -1f, 1f })
                        Solid(root, "FrameH", ItemKit.Slab(new Vector3(0.17f, 0.012f, 0.026f)), Mat.Gold, dark, new Vector3(0f, -0.01f + sy * 0.1f, -0.024f));
                    foreach (float sx in new[] { -1f, 1f })
                        Solid(root, "FrameV", ItemKit.Slab(new Vector3(0.012f, 0.21f, 0.026f)), Mat.Gold, dark, new Vector3(sx * 0.08f, -0.01f, -0.024f));
                    Solid(root, "Nameplate", ItemKit.Slab(new Vector3(0.07f, 0.02f, 0.006f)), Mat.Gold, gold, new Vector3(0f, -0.075f, -0.012f));
                    ItemKit.Rivets(root, "Corner", new Vector3(0f, -0.01f, -0.01f), Vector3.forward, 0.11f, 4, 0.004f, gold, Mathf.PI / 4f);
                    break;
                case Relic.BombersBandolier:
                {
                    var strap = root.Find("Strap");
                    for (int i = 0; i < 3; i++)
                    {
                        float y = -0.09f + i * 0.075f;
                        Solid(strap, "FlaskCap" + i, ItemKit.Tube(0.013f, 0.01f, 0.01f, 10), Mat.Gold, dark, new Vector3(0f, y + 0.045f, 0.03f));
                        Solid(strap, "Band" + i, ItemKit.Torus(0.026f, 0.0022f), Mat.Steel, iron * 1.5f, new Vector3(0f, y, 0.03f));
                    }
                    Solid(strap, "Prong", ItemKit.Slab(new Vector3(0.004f, 0.024f, 0.006f)), Mat.Gold, gold, new Vector3(0f, 0.13f, 0.012f));
                    break;
                }
                case Relic.MagpiesRing:
                    ItemKit.Setting(root, "BandGem", new Vector3(0f, -0.105f, 0f), new Vector3(90f, 0f, 0f), 0.01f, new Color(0.4f, 0.8f, 1f), gold);
                    for (int i = 0; i < 4; i++)
                        Solid(root, "Primary" + i, ItemKit.Slab(new Vector3(0.008f, 0.004f, 0.04f)), Mat.Dark, new Color(0.08f, 0.1f, 0.18f), new Vector3(0.028f + i * 0.004f, 0.008f, -0.025f - i * 0.006f), new Vector3(0f, 18f + i * 6f, 0f));
                    Solid(root, "Perch", ItemKit.Tube(0.006f, 0.006f, 0.1f, 8), Mat.Wood, new Color(0.3f, 0.2f, 0.12f), new Vector3(-0.05f, -0.022f, 0f), new Vector3(0f, 0f, -90f));
                    break;
                case Relic.BondLocket:
                    foreach (float side in new[] { -1f, 1f })
                    {
                        var at = new Vector3(side * 0.058f, -0.03f, 0f);
                        ItemKit.Filigree(root, "Lace" + side, at + new Vector3(0f, 0f, 0.008f), Flat, 0.03f, 8, 0.0018f, dark);
                        Solid(root, "Hinge" + side, ItemKit.Tube(0.004f, 0.004f, 0.016f, 8), Mat.Gold, gold, at + new Vector3(-side * 0.04f, 0f, 0f));
                    }
                    ItemKit.Chain(root, "ChainL", new Vector3(-0.058f, 0.018f, 0f), new Vector3(-0.02f, 0.1f, 0f), 0.01f, gold);
                    ItemKit.Chain(root, "ChainR", new Vector3(0.058f, 0.018f, 0f), new Vector3(0.02f, 0.1f, 0f), 0.01f, gold);
                    break;
                case Relic.GamblersBones:
                    Solid(root, "Cup", ItemKit.Lathe("diceCup", new[] { new Vector2(0f, 0f), new Vector2(0.045f, 0f), new Vector2(0.05f, 0.09f), new Vector2(0.044f, 0.09f), new Vector2(0.04f, 0.008f), new Vector2(0f, 0.008f) }, 14), Mat.Leather, new Color(0.35f, 0.18f, 0.1f), new Vector3(-0.07f, -0.06f, -0.03f), new Vector3(0f, 0f, 75f));
                    ItemKit.Engrave(root, "CupBand", new Vector3(-0.07f, -0.06f, -0.03f), new Vector3(0f, 0f, 75f), 0.047f, 0.002f, gold, 12);
                    Lit(root, "Coin", ItemKit.Tube(0.018f, 0.018f, 0.004f, 12), gold * 1.1f, new Vector3(0.05f, -0.045f, 0.03f), new Vector3(10f, 0f, 0f));
                    break;
                case Relic.HourglassOfRuin:
                    foreach (float y in new[] { -0.1f, 0.1f })
                    {
                        ItemKit.Filigree(root, "CapLace" + y, new Vector3(0f, y, 0f), Vector3.zero, 0.072f, 9, 0.0025f, gold);
                        ItemKit.Rivets(root, "CapRivet" + y, new Vector3(0f, y + (y > 0 ? 0.01f : -0.01f), 0f), Vector3.up, 0.05f, 6, 0.004f, dark);
                    }
                    Lit(root, "Stream", ItemKit.Tube(0.0022f, 0.0022f, 0.07f, 6), c * 2f, new Vector3(0f, -0.035f, 0f));
                    break;
                case Relic.DominoSkull:
                    for (int i = 0; i < 5; i++)
                        Solid(root, "GoldTooth" + i, ItemKit.Slab(new Vector3(0.008f, 0.01f, 0.006f)), Mat.Gold, gold, new Vector3(-0.02f + i * 0.01f, -0.042f, 0.06f));
                    break;
                case Relic.WispLantern:
                    ItemKit.Filigree(root, "HoodLace", new Vector3(0f, 0.065f, 0f), Vector3.zero, 0.05f, 8, 0.0024f, ItemKit.Silver);
                    ItemKit.Rivets(root, "BaseRivet", new Vector3(0f, -0.069f, 0f), Vector3.up, 0.05f, 10, 0.0032f, ItemKit.Silver);
                    ItemKit.Chain(root, "Chain", new Vector3(0f, 0.12f, 0f), new Vector3(0f, 0.2f, 0f), 0.012f, ItemKit.Silver);
                    break;
                case Relic.MartyrsThorns:
                    ItemKit.Setting(root.Find("Crown"), "Nail", new Vector3(0f, 0.004f, 0.08f), Vector3.zero, 0.01f, c, iron * 1.8f);
                    break;
                case Relic.LodestoneHeart:
                    ItemKit.Engrave(root, "Band", new Vector3(0f, 0.01f, 0f), new Vector3(0f, 0f, 12f), 0.058f, 0.0028f, ItemKit.Silver, 16);
                    ItemKit.Setting(root, "Pole", new Vector3(0f, 0.085f, 0f), Up, 0.011f, c, ItemKit.Silver);
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i * 36f * Mathf.Deg2Rad;
                        var at = new Vector3(Mathf.Cos(a) * 0.1f, Mathf.Sin(a) * 0.1f, 0.01f);
                        Solid(root, "Filing" + i, ItemKit.Thorn(0.003f, 0.02f), Mat.Steel, iron * 1.8f, at, Along(-at.normalized));
                    }
                    break;
            }
        }
    }
}
