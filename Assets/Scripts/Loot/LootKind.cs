using Deepbound.Core;
using UnityEngine;

namespace Deepbound.Loot
{
    public enum LootKind : byte
    {
        PotionHP = 0, PotionMP = 1, PotionATT = 2, PotionDEF = 3,
        PotionSPD = 4, PotionDEX = 5, PotionVIT = 6, PotionWIS = 7,
        Gold = 8,
        PotionAll = 9,
        Relic = 10,
        Embers = 11,
        Sigil = 12,
        Rune = 13,
        RareItem = 14,
        Bone = 15,
        Cloth = 16,
        Iron = 17,
        Heirloom = 18,
        Ingot = 19,
        Curio = 20,
        Key = 21,
    }

    public static class LootInfo
    {
        public static Color StatColor(StatType stat)
        {
            switch (stat)
            {
                case StatType.HP: return new Color(0.95f, 0.15f, 0.15f);
                case StatType.MP: return new Color(0.2f, 0.4f, 1f);
                case StatType.ATT: return new Color(0.7f, 0.2f, 0.95f);
                case StatType.DEF: return new Color(0.15f, 0.15f, 0.2f);
                case StatType.SPD: return new Color(0.2f, 0.95f, 0.4f);
                case StatType.DEX: return new Color(1f, 0.55f, 0.1f);
                case StatType.VIT: return new Color(0.95f, 0.35f, 0.6f);
                case StatType.WIS: return new Color(0.3f, 0.9f, 1f);
                default: return Color.white;
            }
        }

        public static readonly Color EmberColor = new Color(1f, 0.42f, 0.12f);
        public static readonly Color GoldColor = new Color(1f, 0.82f, 0.3f);
        public static readonly Color SigilColor = new Color(0.7f, 0.5f, 1f);

        public static string Name(LootKind kind)
        {
            if (kind == LootKind.Gold) return "Gold";
            if (kind == LootKind.Embers) return "Embers";
            if (kind == LootKind.Sigil) return "a Sigil";
            if (kind == LootKind.Rune) return "a rune";
            if (kind == LootKind.Relic) return "a relic";
            if (kind == LootKind.RareItem) return "a rare draught or tome";
            if (kind == LootKind.PotionHP) return "a Health Potion";
            if (kind == LootKind.Bone) return "bone";
            if (kind == LootKind.Cloth) return "cloth";
            if (kind == LootKind.Iron) return "iron scrap";
            if (kind == LootKind.Heirloom) return "an heirloom";
            if (kind == LootKind.Ingot) return "a Warden's Ingot";
            if (kind == LootKind.Curio) return "a curio";
            if (kind == LootKind.Key) return "a key";
            if (kind == LootKind.PotionMP) return "a " + Player.Flasks.FullName(Player.Flasks.Kind.Mana);
            return kind.ToString();
        }
    }
}
