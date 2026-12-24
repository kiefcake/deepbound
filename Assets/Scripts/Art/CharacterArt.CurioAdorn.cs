using Deepbound.Loot;
using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static void Metal(Transform p, string name, Mesh mesh, string mat, Color tint, Vector3 at, Vector3 euler = default, Vector3? size = null) =>
            ArtLibrary.Tint(MeshKit.Part(p, name, mesh, mat, at, euler, size).GetComponent<Renderer>(), tint);

        private static void AdornCurio(Transform root, Curio curio, Color glow)
        {
            var gold = ItemKit.Gold;
            var dark = ItemKit.DarkGold;
            switch (curio)
            {
                case Curio.GraveLantern:
                    ItemKit.Filigree(root, "HoodLace", new Vector3(0f, 0.095f, 0f), Vector3.zero, 0.088f, 10, 0.003f, BlackIron * 1.8f);
                    ItemKit.Rivets(root, "FootRivet", new Vector3(0f, -0.098f, 0f), Vector3.up, 0.082f, 12, 0.004f, BlackIron * 2f);
                    for (int i = 0; i < 4; i++)
                    {
                        var dir = Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward;
                        Metal(root, "BarCap" + i, ItemKit.Orb(0.011f), Mat.Steel, BlackIron * 1.6f, dir * 0.07f + Vector3.up * 0.09f);
                        Metal(root, "BarFoot" + i, ItemKit.Orb(0.011f), Mat.Steel, BlackIron * 1.6f, dir * 0.07f + Vector3.down * 0.11f);
                    }
                    foreach (float side in new[] { -1f, 1f })
                        Metal(root, "WickEye", ItemKit.Orb(0.007f), Mat.Dark, Color.black, new Vector3(side * 0.011f, -0.08f, 0.027f));
                    break;
                case Curio.DrownedBell:
                    ItemKit.Engrave(root, "Shoulder", new Vector3(0f, 0.08f, 0f), Vector3.zero, 0.061f, 0.003f, Color.Lerp(Bronze, Verdigris, 0.3f), 16);
                    ItemKit.Engrave(root, "Waist", new Vector3(0f, -0.04f, 0f), Vector3.zero, 0.079f, 0.003f, Color.Lerp(Bronze, Verdigris, 0.3f), 20);
                    for (int i = 0; i < 6; i++)
                    {
                        var dir = Quaternion.Euler(0f, i * 60f + 15f, 0f) * Vector3.forward;
                        Metal(root, "Rust" + i, ItemKit.Cabochon(0.012f, 0.004f), Mat.Leather, new Color(0.45f, 0.25f, 0.12f), dir * 0.066f + Vector3.up * (0.02f + (i % 3) * 0.015f), Quaternion.FromToRotation(Vector3.up, dir).eulerAngles);
                    }
                    ItemKit.Chain(root, "Chain", new Vector3(0f, 0.18f, 0f), new Vector3(0f, 0.26f, 0f), 0.014f, BlackIron * 1.6f);
                    break;
                case Curio.SaintsFinger:
                    ItemKit.Filigree(root, "Lace", new Vector3(0f, -0.1f, 0f), Vector3.zero, 0.05f, 10, 0.0026f, gold);
                    ItemKit.Setting(root, "Gem", new Vector3(0f, -0.065f, 0.036f), new Vector3(-10f, 0f, 0f), 0.011f, glow, gold);
                    ItemKit.Rivets(root, "Pearls", new Vector3(0f, 0.008f, 0f), Vector3.up, 0.037f, 10, 0.0045f, new Color(0.95f, 0.93f, 0.88f));
                    break;
                case Curio.TallymansCoin:
                {
                    var coin = root.Find("Coin");
                    ItemKit.Rivets(coin, "Milling", Vector3.zero, Vector3.up, 0.113f, 32, 0.004f, new Color(0.6f, 0.55f, 0.42f));
                    foreach (float side in new[] { 1f, -1f })
                    {
                        ItemKit.Engrave(coin, "Legend" + side, new Vector3(0f, 0.0105f * side, 0f), Vector3.zero, 0.092f, 0.0018f, new Color(0.4f, 0.36f, 0.27f), 28);
                        Metal(coin, "EyeRim" + side, ItemKit.Torus(0.032f, 0.003f), Mat.Gold, new Color(0.7f, 0.62f, 0.45f), new Vector3(0f, 0.012f * side, 0.01f));
                    }
                    break;
                }
                case Curio.GraveWasps:
                    ItemKit.Filigree(root, "Neck", new Vector3(0f, 0.1f, 0f), Vector3.zero, 0.052f, 8, 0.0028f, BlackIron * 1.6f);
                    Metal(root, "Seal", ItemKit.Cabochon(0.03f, 0.012f), Mat.Leather, ItemKit.Oxblood, new Vector3(0f, 0.16f, 0f));
                    ItemKit.Tassel(root, "Tag", new Vector3(0.05f, 0.1f, 0.03f), 0.06f, new Color(0.6f, 0.5f, 0.3f), dark);
                    break;
                case Curio.MirrorShard:
                    ItemKit.Setting(root, "Gem", new Vector3(0f, -0.094f, 0.012f), Vector3.zero, 0.01f, glow, gold);
                    Metal(root, "Pommel", ItemKit.Orb(0.018f), Mat.Gold, gold, new Vector3(0f, -0.23f, -0.002f));
                    break;
                case Curio.ChalkOfPassage:
                {
                    var holder = root.Find("Holder");
                    ItemKit.Filigree(holder, "Lace", new Vector3(0f, -0.005f, 0f), Vector3.zero, 0.016f, 6, 0.0022f, dark);
                    ItemKit.Setting(holder, "Gem", new Vector3(0f, -0.04f, 0.015f), Vector3.zero, 0.007f, glow, gold);
                    break;
                }
            }
        }
    }
}
