using Deepbound.Classes;
using Deepbound.Core;
using UnityEngine;

namespace Deepbound.Progression
{
    public static class Cosmetics
    {
        public enum Kind { Cloak, Aura, Heraldry, Pattern, WeaponGlow, Title, Pet, Regalia, Trinket }

        public struct Item
        {
            public string Name;
            public Color Cloak, Trim;
            public int Cost;
            public int NeedsBoss;
            public Motif Motif;
            public bool Glows, Gilded, Merch;
            public int Gold;
            public ClassId? ForClass;
            public Feats.Feat? NeedsFeat;
        }

        public static readonly Item[] Dyes =
        {
            new Item { Name = "Class Colours", Cost = 0, NeedsBoss = -1 },
            new Item { Name = "Ashen Grey", Cloak = new Color(0.58f, 0.57f, 0.55f), Trim = new Color(0.92f, 0.92f, 0.95f), Cost = 40, NeedsBoss = -1 },
            new Item { Name = "Blood Crimson", Cloak = new Color(0.78f, 0.08f, 0.1f), Trim = new Color(1f, 0.78f, 0.3f), Cost = 60, NeedsBoss = -1 },
            new Item { Name = "Midnight", Cloak = new Color(0.14f, 0.24f, 0.62f), Trim = new Color(0.82f, 0.87f, 1f), Cost = 80, NeedsBoss = -1 },
            new Item { Name = "Royal Violet", Cloak = new Color(0.52f, 0.18f, 0.78f), Trim = new Color(1f, 0.8f, 0.3f), Cost = 100, NeedsBoss = -1 },
            new Item { Name = "Bone White", Cloak = new Color(0.97f, 0.94f, 0.84f), Trim = new Color(0.8f, 0.1f, 0.1f), Cost = 120, NeedsBoss = -1 },
            new Item { Name = "Raven Black", Cloak = new Color(0.13f, 0.13f, 0.17f), Trim = new Color(0.95f, 0.14f, 0.16f), Cost = 150, NeedsBoss = -1 },
            new Item { Name = "Guardian's Ember", Cloak = new Color(0.82f, 0.32f, 0.08f), Trim = new Color(1f, 0.72f, 0.25f), Cost = 120, NeedsBoss = 0 },
            new Item { Name = "Drowned Teal", Cloak = new Color(0.06f, 0.55f, 0.52f), Trim = new Color(0.55f, 1f, 0.88f), Cost = 160, NeedsBoss = 1 },
            new Item { Name = "Hollow Gold", Cloak = new Color(0.92f, 0.68f, 0.16f), Trim = new Color(0.5f, 0.8f, 1f), Cost = 220, NeedsBoss = 2 },
            new Item { Name = "Cardinal's Scarlet", Cloak = new Color(0.95f, 0.07f, 0.09f), Trim = new Color(1f, 0.9f, 0.5f), Cost = 300, NeedsBoss = 3 },
            new Item { Name = "Plague Green", Cloak = new Color(0.36f, 0.66f, 0.14f), Trim = new Color(0.95f, 0.92f, 0.78f), Cost = 120, NeedsBoss = -1 },
            new Item { Name = "Frost Blue", Cloak = new Color(0.45f, 0.72f, 1f), Trim = new Color(0.95f, 0.97f, 1f), Cost = 140, NeedsBoss = -1 },
            new Item { Name = "Grave Rose", Cloak = new Color(0.92f, 0.42f, 0.6f), Trim = new Color(0.98f, 0.95f, 0.88f), Cost = 140, NeedsBoss = -1 },
            new Item { Name = "Candle Yellow", Cloak = new Color(1f, 0.84f, 0.3f), Trim = new Color(0.45f, 0.12f, 0.08f), Cost = 160, NeedsBoss = -1 },

            new Item { Name = "Moss and Iron", Cloak = new Color(0.3f, 0.42f, 0.22f), Trim = new Color(0.62f, 0.64f, 0.68f), Cost = 120, NeedsBoss = -1 },
            new Item { Name = "Gravedust", Cloak = new Color(0.62f, 0.55f, 0.44f), Trim = new Color(0.3f, 0.22f, 0.16f), Cost = 100, NeedsBoss = -1 },
            new Item { Name = "Wine Dark", Cloak = new Color(0.42f, 0.06f, 0.18f), Trim = new Color(0.95f, 0.8f, 0.55f), Cost = 140, NeedsBoss = -1 },
            new Item { Name = "Penitent Sackcloth", Cloak = new Color(0.66f, 0.56f, 0.4f), Trim = new Color(0.55f, 0.08f, 0.06f), Cost = 80, NeedsBoss = -1 },
            new Item { Name = "Witchlight", Cloak = new Color(0.18f, 0.7f, 0.4f), Trim = new Color(0.75f, 0.3f, 0.95f), Cost = 180, NeedsBoss = 1 },
            new Item { Name = "Black and Gold", Cloak = new Color(0.1f, 0.09f, 0.08f), Trim = new Color(1f, 0.8f, 0.3f), Cost = 260, NeedsBoss = 2 },
            new Item { Name = "Dawnshroud", Cloak = new Color(1f, 0.9f, 0.72f), Trim = new Color(0.95f, 0.55f, 0.2f), Cost = 360, NeedsBoss = 4 },
        };

        public static readonly Item[] Auras =
        {
            new Item { Name = "No Aura", Cost = 0, NeedsBoss = -1 },
            new Item { Name = "Cinders", Cloak = new Color(1f, 0.5f, 0.15f), Cost = 90, NeedsBoss = -1 },
            new Item { Name = "Grave Mist", Cloak = new Color(0.6f, 1f, 0.6f), Cost = 120, NeedsBoss = -1 },
            new Item { Name = "Frostbreath", Cloak = new Color(0.6f, 0.9f, 1f), Cost = 140, NeedsBoss = 1 },
            new Item { Name = "Hollow Starlight", Cloak = new Color(0.75f, 0.65f, 1f), Cost = 200, NeedsBoss = 2 },
            new Item { Name = "Last Rites", Cloak = new Color(1f, 0.86f, 0.45f), Cost = 280, NeedsBoss = 3 },
            new Item { Name = "Ashfall", Cloak = new Color(0.72f, 0.7f, 0.68f), Cost = 80, NeedsBoss = -1 },
            new Item { Name = "Blood Moon", Cloak = new Color(1f, 0.15f, 0.12f), Cost = 140, NeedsBoss = -1 },
            new Item { Name = "Moth Dust", Cloak = new Color(0.95f, 0.85f, 0.6f), Cost = 120, NeedsBoss = -1 },
            new Item { Name = "Witch Fire", Cloak = new Color(0.35f, 1f, 0.75f), Cost = 180, NeedsBoss = 0 },
            new Item { Name = "Void Motes", Cloak = new Color(0.55f, 0.25f, 1f), Cost = 240, NeedsBoss = 2 },
            new Item { Name = "The Unsung's Dawn", Cloak = new Color(1f, 0.95f, 0.75f), Cost = 400, NeedsBoss = 4 },
        };

        public static readonly Item[] Heraldries =
        {
            new Item { Name = "Party Colour", Cost = 0, NeedsBoss = -1 },
            new Item { Name = "Oxblood", Cloak = new Color(0.8f, 0.12f, 0.12f), Cost = 40, NeedsBoss = -1 },
            new Item { Name = "Forest Green", Cloak = new Color(0.22f, 0.66f, 0.28f), Cost = 40, NeedsBoss = -1 },
            new Item { Name = "Azure", Cloak = new Color(0.25f, 0.52f, 1f), Cost = 40, NeedsBoss = -1 },
            new Item { Name = "Saffron", Cloak = new Color(1f, 0.76f, 0.2f), Cost = 60, NeedsBoss = -1 },
            new Item { Name = "Plum", Cloak = new Color(0.68f, 0.26f, 0.74f), Cost = 60, NeedsBoss = -1 },
            new Item { Name = "Ivory", Cloak = new Color(0.98f, 0.95f, 0.86f), Cost = 80, NeedsBoss = -1 },
            new Item { Name = "Charcoal", Cloak = new Color(0.32f, 0.32f, 0.36f), Cost = 80, NeedsBoss = -1 },
            new Item { Name = "Teal", Cloak = new Color(0.12f, 0.76f, 0.72f), Cost = 80, NeedsBoss = -1 },
            new Item { Name = "Rose", Cloak = new Color(1f, 0.5f, 0.66f), Cost = 100, NeedsBoss = -1 },
            new Item { Name = "Ember Orange", Cloak = new Color(1f, 0.5f, 0.12f), Cost = 120, NeedsBoss = 0 },
            new Item { Name = "Sea Glass", Cloak = new Color(0.55f, 0.97f, 0.86f), Cost = 160, NeedsBoss = 1 },
            new Item { Name = "Royal Gold", Cloak = new Color(1f, 0.82f, 0.3f), Cost = 220, NeedsBoss = 2 },
            new Item { Name = "Cathedral Purple", Cloak = new Color(0.55f, 0.24f, 0.95f), Cost = 300, NeedsBoss = 3 },
            new Item { Name = "Bone", Cloak = new Color(0.93f, 0.89f, 0.76f), Cost = 100, NeedsBoss = -1 },
            new Item { Name = "Lime", Cloak = new Color(0.62f, 0.92f, 0.2f), Cost = 100, NeedsBoss = -1 },
            new Item { Name = "Rust", Cloak = new Color(0.72f, 0.32f, 0.14f), Cost = 60, NeedsBoss = -1 },
            new Item { Name = "Slate Blue", Cloak = new Color(0.36f, 0.46f, 0.62f), Cost = 60, NeedsBoss = -1 },
            new Item { Name = "Bruise", Cloak = new Color(0.4f, 0.2f, 0.45f), Cost = 80, NeedsBoss = -1 },
            new Item { Name = "Witch Green", Cloak = new Color(0.3f, 0.95f, 0.55f), Cost = 120, NeedsBoss = 0 },
            new Item { Name = "Bloodgold", Cloak = new Color(0.9f, 0.3f, 0.12f), Cost = 260, NeedsBoss = 3 },
        };

        public static readonly Item[] Patterns =
        {
            new Item { Name = "Plain Cloak", Cost = 0, NeedsBoss = -1 },
            new Item { Name = "Death's Head", Cloak = new Color(0.96f, 0.93f, 0.84f), Trim = new Color(0.05f, 0.04f, 0.04f), Motif = Motif.Skull, Cost = 60, NeedsBoss = -1 },
            new Item { Name = "Skull and Crossbones", Cloak = new Color(0.96f, 0.93f, 0.84f), Trim = new Color(0.05f, 0.04f, 0.04f), Motif = Motif.Crossbones, Cost = 80, NeedsBoss = -1 },
            new Item { Name = "Bone Print", Cloak = new Color(0.95f, 0.92f, 0.82f), Trim = new Color(0.05f, 0.04f, 0.04f), Motif = Motif.BonePrint, Cost = 80, NeedsBoss = -1 },
            new Item { Name = "Ribcage", Cloak = new Color(0.95f, 0.92f, 0.82f), Trim = new Color(0.05f, 0.04f, 0.04f), Motif = Motif.Ribcage, Cost = 100, NeedsBoss = -1 },
            new Item { Name = "Skull Hem", Cloak = new Color(0.96f, 0.93f, 0.84f), Trim = new Color(0.05f, 0.04f, 0.04f), Motif = Motif.SkullHem, Cost = 100, NeedsBoss = -1 },
            new Item { Name = "Grave Glow", Cloak = new Color(0.45f, 1f, 0.5f), Trim = new Color(0.02f, 0.06f, 0.03f), Motif = Motif.Skull, Glows = true, Cost = 140, NeedsBoss = 0 },
            new Item { Name = "Gilded Jolly Roger", Cloak = new Color(1f, 0.82f, 0.36f), Trim = new Color(0.08f, 0.05f, 0.02f), Motif = Motif.Crossbones, Gilded = true, Cost = 220, NeedsBoss = 2 },
            new Item { Name = "Abyssal Spine", Cloak = new Color(0.72f, 0.45f, 1f), Trim = new Color(0.04f, 0.02f, 0.06f), Motif = Motif.Ribcage, Glows = true, Cost = 300, NeedsBoss = 3 },
            new Item { Name = "Black Bone Print", Cloak = new Color(0.08f, 0.08f, 0.1f), Trim = new Color(0.85f, 0.1f, 0.1f), Motif = Motif.BonePrint, Cost = 100, NeedsBoss = -1 },
            new Item { Name = "Ember Skull", Cloak = new Color(1f, 0.55f, 0.2f), Trim = new Color(0.1f, 0.03f, 0.01f), Motif = Motif.Skull, Glows = true, Cost = 180, NeedsBoss = 1 },

            new Item { Name = "Death's-Head Moth", Cloak = new Color(0.9f, 0.82f, 0.62f), Trim = new Color(0.08f, 0.05f, 0.04f), Motif = Motif.Moth, Cost = 100, NeedsBoss = -1 },
            new Item { Name = "Ghost Moth", Cloak = new Color(0.8f, 0.92f, 1f), Trim = new Color(0.04f, 0.06f, 0.12f), Motif = Motif.Moth, Glows = true, Cost = 200, NeedsBoss = 1 },
            new Item { Name = "Gallows Raven", Cloak = new Color(0.86f, 0.84f, 0.8f), Trim = new Color(0.75f, 0.1f, 0.08f), Motif = Motif.Raven, Cost = 100, NeedsBoss = -1 },
            new Item { Name = "Golden Raven", Cloak = new Color(1f, 0.82f, 0.36f), Trim = new Color(0.08f, 0.05f, 0.02f), Motif = Motif.Raven, Gilded = true, Cost = 240, NeedsBoss = 2 },
            new Item { Name = "The Watching Eye", Cloak = new Color(0.95f, 0.92f, 0.84f), Trim = new Color(0.12f, 0.06f, 0.04f), Motif = Motif.Eye, Cost = 120, NeedsBoss = -1 },
            new Item { Name = "Abyssal Gaze", Cloak = new Color(0.4f, 1f, 0.9f), Trim = new Color(0.02f, 0.05f, 0.05f), Motif = Motif.Eye, Glows = true, Cost = 320, NeedsBoss = 4 },
            new Item { Name = "Crowned Skull", Cloak = new Color(0.96f, 0.93f, 0.84f), Trim = new Color(0.05f, 0.04f, 0.04f), Motif = Motif.CrownedSkull, Cost = 140, NeedsBoss = -1 },
            new Item { Name = "Hollow King's Seal", Cloak = new Color(1f, 0.82f, 0.36f), Trim = new Color(0.08f, 0.05f, 0.02f), Motif = Motif.CrownedSkull, Gilded = true, Cost = 260, NeedsBoss = 2 },
        };

        public enum Motif { None, Skull, Crossbones, BonePrint, Ribcage, SkullHem, Moth, Raven, Eye, CrownedSkull }

        public static readonly Item[] WeaponGlows =
        {
            new Item { Name = "No Glow", Cost = 0, NeedsBoss = -1 },
            new Item { Name = "Ember Edge", Cloak = new Color(1f, 0.5f, 0.15f), Cost = 80, NeedsBoss = -1 },
            new Item { Name = "Frostfire", Cloak = new Color(0.5f, 0.85f, 1f), Cost = 100, NeedsBoss = -1 },
            new Item { Name = "Grave Green", Cloak = new Color(0.45f, 1f, 0.45f), Cost = 100, NeedsBoss = -1 },
            new Item { Name = "Bloodletter", Cloak = new Color(1f, 0.12f, 0.1f), Cost = 140, NeedsBoss = -1 },
            new Item { Name = "Void", Cloak = new Color(0.62f, 0.32f, 1f), Cost = 160, NeedsBoss = 1 },
            new Item { Name = "Kingsgold", Cloak = new Color(1f, 0.82f, 0.35f), Cost = 220, NeedsBoss = 2 },
            new Item { Name = "Hymnlight", Cloak = new Color(1f, 0.97f, 0.85f), Cost = 260, NeedsBoss = 3 },
            new Item { Name = "Abyssal", Cloak = new Color(0.35f, 1f, 0.9f), Cost = 320, NeedsBoss = 4 },
            new Item { Name = "Witchfire", Cloak = new Color(0.3f, 1f, 0.65f), Cost = 120, NeedsBoss = -1 },
            new Item { Name = "Rosewater", Cloak = new Color(1f, 0.5f, 0.7f), Cost = 120, NeedsBoss = -1 },
            new Item { Name = "Cold Iron", Cloak = new Color(0.7f, 0.78f, 0.9f), Cost = 100, NeedsBoss = -1 },
            new Item { Name = "Tide Light", Cloak = new Color(0.2f, 0.7f, 1f), Cost = 180, NeedsBoss = 1 },
            new Item { Name = "Cardinal's Wrath", Cloak = new Color(1f, 0.3f, 0.15f), Cost = 260, NeedsBoss = 3 },
        };

        public static readonly Item[] Titles =
        {
            new Item { Name = "No Title", Cost = 0, NeedsBoss = -1 },
            new Item { Name = "the Delver", Cost = 30, NeedsBoss = -1 },
            new Item { Name = "the Grim", Cost = 60, NeedsBoss = -1 },
            new Item { Name = "Bonebreaker", Cost = 80, NeedsBoss = -1 },
            new Item { Name = "the Unlit", Cost = 100, NeedsBoss = -1 },
            new Item { Name = "Lantern-Bearer", Cost = 120, NeedsBoss = -1 },
            new Item { Name = "Gravebane", Cost = 120, NeedsBoss = 0 },
            new Item { Name = "Tidebreaker", Cost = 150, NeedsBoss = 1 },
            new Item { Name = "Kingslayer", Cost = 200, NeedsBoss = 2 },
            new Item { Name = "Hymnbreaker", Cost = 250, NeedsBoss = 3 },
            new Item { Name = "Who Silenced the Unsung", Cost = 400, NeedsBoss = 4 },
            new Item { Name = "the Candle-Keeper", Cost = 60, NeedsBoss = -1 },
            new Item { Name = "Oathbreaker", Cost = 90, NeedsBoss = -1 },
            new Item { Name = "the Twice-Buried", Cost = 110, NeedsBoss = -1 },
            new Item { Name = "Friend of Rats", Cost = 50, NeedsBoss = -1 },
            new Item { Name = "Gorm's Better", Cost = 120, NeedsBoss = -1 },
            new Item { Name = "the Unbowed", Cost = 140, NeedsBoss = 0 },
            new Item { Name = "Drowned and Returned", Cost = 170, NeedsBoss = 1 },
            new Item { Name = "Crownless", Cost = 220, NeedsBoss = 2 },
            new Item { Name = "Last of the Choir", Cost = 270, NeedsBoss = 3 },
            new Item { Name = "the Maidenless", Cost = 40, NeedsBoss = -1 },
        };

        public static readonly Item[] Pets =
        {
            new Item { Name = "No Companion", Cost = 0, NeedsBoss = -1 },
            new Item { Name = "Gallows Raven", Cloak = new Color(0.1f, 0.1f, 0.12f), Cost = 80, NeedsBoss = -1 },
            new Item { Name = "Cellar Rat", Cloak = new Color(0.4f, 0.36f, 0.32f), Cost = 60, NeedsBoss = -1 },
            new Item { Name = "Bone Hound", Cloak = new Color(0.86f, 0.82f, 0.72f), Cost = 160, NeedsBoss = 0 },
            new Item { Name = "Castle Kitten", Cloak = new Color(0.45f, 0.4f, 0.36f), NeedsBoss = -1, NeedsFeat = Feats.Feat.PettedCat },
            new Item { Name = "Lantern Wisp", Cloak = new Color(0.6f, 0.85f, 1f), Cost = 220, NeedsBoss = 3 },
            new Item { Name = "Grave Bat", Cloak = new Color(0.2f, 0.16f, 0.18f), Cost = 100, NeedsBoss = -1 },
            new Item { Name = "Plague Toad", Cloak = new Color(0.4f, 0.52f, 0.22f), Cost = 90, NeedsBoss = -1 },
            new Item { Name = "Candle Imp", Cloak = new Color(0.55f, 0.3f, 0.22f), Cost = 180, NeedsBoss = 1 },
            new Item { Name = "Mourning Moth", Cloak = new Color(0.85f, 0.8f, 0.65f), Cost = 140, NeedsBoss = -1 },
            new Item { Name = "Ember Salamander", Cloak = new Color(0.95f, 0.45f, 0.15f), Cost = 170, NeedsBoss = 2 },
            new Item { Name = "Mimic Pup", Cloak = new Color(0.55f, 0.35f, 0.18f), NeedsBoss = -1, NeedsFeat = Feats.Feat.MimicSlain },
            new Item { Name = "Gargoyle Whelp", Cloak = new Color(0.5f, 0.49f, 0.47f), NeedsBoss = -1, NeedsFeat = Feats.Feat.GargoyleInStone },
            new Item { Name = "Jarred Homunculus", Cloak = new Color(1f, 0.68f, 0.32f), Cost = 180, NeedsBoss = 1 },
            new Item { Name = "Skull Crab", Cloak = new Color(0.72f, 0.26f, 0.14f), Cost = 140, NeedsBoss = 1 },
            new Item { Name = "Void Jelly", Cloak = new Color(0.55f, 0.32f, 1f), Cost = 240, NeedsBoss = 3 },
        };

        public static readonly Item[] Regalia =
        {
            new Item { Name = "No Regalia", NeedsBoss = -1 },
            new Item { Name = "Ravenhold Mantle", Cloak = new Color(0.55f, 0.08f, 0.08f), Trim = new Color(0.72f, 0.74f, 0.78f), NeedsBoss = -1, ForClass = ClassId.Knight },
            new Item { Name = "Kingsguard Mantle", Cloak = new Color(0.12f, 0.12f, 0.16f), Trim = new Color(1f, 0.8f, 0.35f), NeedsBoss = -1, Gilded = true, ForClass = ClassId.Knight },
            new Item { Name = "Frost Sigils", Cloak = new Color(0.45f, 0.8f, 1f), NeedsBoss = -1, Glows = true, ForClass = ClassId.Mage },
            new Item { Name = "Ember Sigils", Cloak = new Color(1f, 0.45f, 0.12f), NeedsBoss = -1, Glows = true, ForClass = ClassId.Mage },
            new Item { Name = "Halo of the Dawn", Cloak = new Color(1f, 0.85f, 0.45f), NeedsBoss = -1, Glows = true, ForClass = ClassId.Cleric },
            new Item { Name = "Silver Vigil Halo", Cloak = new Color(0.85f, 0.9f, 1f), NeedsBoss = -1, Glows = true, ForClass = ClassId.Cleric },
            new Item { Name = "Nightveil Scarf", Cloak = new Color(0.06f, 0.06f, 0.08f), Trim = new Color(0.35f, 0.35f, 0.4f), NeedsBoss = -1, ForClass = ClassId.Rogue },
            new Item { Name = "Cutthroat Scarf", Cloak = new Color(0.5f, 0.05f, 0.07f), Trim = new Color(0.15f, 0.02f, 0.03f), NeedsBoss = -1, ForClass = ClassId.Rogue },
            new Item { Name = "Raven Mantle", Cloak = new Color(0.08f, 0.08f, 0.1f), Trim = new Color(0.25f, 0.28f, 0.35f), NeedsBoss = -1, ForClass = ClassId.Ranger },
            new Item { Name = "Hawk Mantle", Cloak = new Color(0.55f, 0.38f, 0.2f), Trim = new Color(0.92f, 0.86f, 0.72f), NeedsBoss = -1, ForClass = ClassId.Ranger },
            new Item { Name = "Crown of Thorns", Cloak = new Color(0.32f, 0.3f, 0.28f), Trim = new Color(0.4f, 0.38f, 0.36f), NeedsBoss = -1, ForClass = ClassId.Flagellant },
            new Item { Name = "Bleeding Crown", Cloak = new Color(0.45f, 0.04f, 0.04f), Trim = new Color(0.9f, 0.1f, 0.08f), NeedsBoss = -1, Glows = true, ForClass = ClassId.Flagellant },
            new Item { Name = "Brass Censer", Cloak = new Color(0.75f, 0.55f, 0.25f), Trim = new Color(0.6f, 0.9f, 0.35f), NeedsBoss = -1, ForClass = ClassId.PlagueDoctor },
            new Item { Name = "Bone Censer", Cloak = new Color(0.86f, 0.82f, 0.72f), Trim = new Color(0.75f, 0.4f, 1f), NeedsBoss = -1, ForClass = ClassId.PlagueDoctor },
        };

        public static readonly Item[] Trinkets =
        {
            new Item { Name = "No Trinket", NeedsBoss = -1 },
            new Item { Name = "Reliquary Vial", Cloak = new Color(1f, 0.82f, 0.45f), Trim = new Color(0.88f, 0.84f, 0.72f), NeedsBoss = -1, NeedsFeat = Feats.Feat.ReliquaryDelivered },
            new Item { Name = "Skull Lantern", Cloak = new Color(0.88f, 0.84f, 0.72f), Trim = new Color(1f, 0.62f, 0.25f), Cost = 120, NeedsBoss = 0 },
            new Item { Name = "Gambler's Bones", Cloak = new Color(0.5f, 0.34f, 0.2f), Trim = new Color(0.88f, 0.84f, 0.72f), NeedsBoss = -1, NeedsFeat = Feats.Feat.Jackpot },
            new Item { Name = "Brass Hourglass", Cloak = new Color(0.62f, 0.44f, 0.24f), Trim = new Color(0.86f, 0.7f, 0.4f), Cost = 110, NeedsBoss = 1 },
            new Item { Name = "Grave Bell", Cloak = new Color(0.62f, 0.44f, 0.24f), Trim = new Color(0.42f, 0.3f, 0.2f), NeedsBoss = -1, NeedsFeat = Feats.Feat.HolyRepel },
            new Item { Name = "Gaoler's Keys", Cloak = new Color(0.32f, 0.31f, 0.33f), Trim = new Color(0.62f, 0.44f, 0.24f), Cost = 70, NeedsBoss = -1 },
            new Item { Name = "Chained Ledger", Cloak = new Color(0.36f, 0.04f, 0.05f), Trim = new Color(1f, 0.82f, 0.45f), NeedsBoss = -1, NeedsFeat = Feats.Feat.OutranTallyman },
            new Item { Name = "Pilgrim's Scallop", Cloak = new Color(0.94f, 0.86f, 0.72f), Trim = new Color(0.55f, 0.1f, 0.08f), NeedsBoss = -1, NeedsFeat = Feats.Feat.DailyFloor },
            new Item { Name = "Straw Poppet", Cloak = new Color(0.82f, 0.7f, 0.42f), Trim = new Color(0.77f, 0.08f, 0.1f), Cost = 70, NeedsBoss = -1 },
            new Item { Name = "Vial Bandolier", Cloak = new Color(0.2f, 0.13f, 0.09f), Trim = new Color(0.4f, 1f, 0.35f), Cost = 130, NeedsBoss = 1 },
            new Item { Name = "Rosary of Teeth", Cloak = new Color(0.88f, 0.84f, 0.72f), Trim = new Color(0.2f, 0.13f, 0.09f), Cost = 90, NeedsBoss = 0 },
            new Item { Name = "Fat Purse", Cloak = new Color(0.5f, 0.34f, 0.2f), Trim = new Color(1f, 0.82f, 0.45f), NeedsBoss = -1, NeedsFeat = Feats.Feat.HoarderSlain },
            new Item { Name = "Order Pennon", Cloak = new Color(0.55f, 0.06f, 0.07f), Trim = new Color(1f, 0.82f, 0.45f), NeedsBoss = -1, NeedsFeat = Feats.Feat.KeptOath },
            new Item { Name = "Lantern Pole", Cloak = new Color(0.24f, 0.17f, 0.12f), Trim = new Color(1f, 0.62f, 0.25f), Cost = 180, NeedsBoss = 2 },
            new Item { Name = "Bone Totem", Cloak = new Color(0.88f, 0.84f, 0.72f), Trim = new Color(0.4f, 0.34f, 0.26f), NeedsBoss = -1, NeedsFeat = Feats.Feat.FirstGuardianFelled },
            new Item { Name = "Scroll Case", Cloak = new Color(0.5f, 0.34f, 0.2f), Trim = new Color(1f, 0.82f, 0.45f), Cost = 100, NeedsBoss = -1 },
            new Item { Name = "Gravedigger's Spade", Cloak = new Color(0.45f, 0.36f, 0.28f), Trim = new Color(0.42f, 0.3f, 0.2f), Cost = 90, NeedsBoss = -1 },
            new Item { Name = "Shrine Bell", Cloak = new Color(0.62f, 0.44f, 0.24f), Trim = new Color(0.55f, 0.06f, 0.07f), Cost = 170, NeedsBoss = 3 },
            new Item { Name = "Ossuary Epaulette", Cloak = new Color(0.88f, 0.84f, 0.72f), Trim = new Color(0.2f, 0.13f, 0.09f), Cost = 150, NeedsBoss = 0 },
            new Item { Name = "Shoulder Shrine", Cloak = new Color(0.42f, 0.3f, 0.2f), Trim = new Color(1f, 0.62f, 0.25f), NeedsBoss = -1, NeedsFeat = Feats.Feat.ChaliceFilled },
            new Item { Name = "Raven Charm", Cloak = new Color(0.07f, 0.07f, 0.1f), Trim = new Color(0.88f, 0.84f, 0.72f), Cost = 80, NeedsBoss = -1 },
            new Item { Name = "Abyssal Eye", Cloak = new Color(0.12f, 0.08f, 0.16f), Trim = new Color(0.62f, 0.35f, 1f), NeedsBoss = -1, NeedsFeat = Feats.Feat.ReachedAbyss },
            new Item { Name = "Sunburst Medallion", Cloak = new Color(1f, 0.82f, 0.45f), Trim = new Color(1f, 0.92f, 0.7f), NeedsBoss = -1, NeedsFeat = Feats.Feat.CardinalFelled },
            new Item { Name = "Fang Necklace", Cloak = new Color(0.88f, 0.84f, 0.72f), Trim = new Color(0.55f, 0.06f, 0.07f), Cost = 70, NeedsBoss = -1 },
            new Item { Name = "Tallyman Doll", Cloak = new Color(0.13f, 0.15f, 0.13f), Trim = new Color(0.5f, 0.44f, 0.34f), NeedsBoss = -1, Merch = true, Gold = 60 },
            new Item { Name = "Tally Sticks", Cloak = new Color(0.42f, 0.3f, 0.2f), Trim = new Color(0.55f, 0.06f, 0.07f), NeedsBoss = -1, Merch = true, Gold = 45 },
            new Item { Name = "Ledger Lantern", Cloak = new Color(0.32f, 0.31f, 0.33f), Trim = new Color(0.45f, 1f, 0.55f), NeedsBoss = -1, Merch = true, Gold = 90 },
        };

        public static Item? RegaliaFor(ClassId cls, int i) => i > 0 && i < Regalia.Length && Regalia[i].ForClass == cls ? Regalia[i] : (Item?)null;

        public static Color? WeaponGlowColor(int i) => i > 0 && i < WeaponGlows.Length ? WeaponGlows[i].Cloak : (Color?)null;
        public static string TitleOf(int i) => i > 0 && i < Titles.Length ? Titles[i].Name : null;

        public static Item[] Of(Kind kind) => kind switch
        {
            Kind.Aura => Auras,
            Kind.Heraldry => Heraldries,
            Kind.Pattern => Patterns,
            Kind.WeaponGlow => WeaponGlows,
            Kind.Title => Titles,
            Kind.Pet => Pets,
            Kind.Regalia => Regalia,
            Kind.Trinket => Trinkets,
            _ => Dyes,
        };

        public static Item? PatternOf(int i) => i > 0 && i < Patterns.Length ? Patterns[i] : (Item?)null;

        public static Color? HeraldryColor(int i) => i > 0 && i < Heraldries.Length ? Heraldries[i].Cloak : (Color?)null;

        private const string KeyRenown = "db.renown", KeyBosses = "db.bosses", KeyLastRun = "db.lastRun", KeyRuns = "db.runs";

        private static string KeyOwned(Kind k) => k switch
        {
            Kind.Aura => "db.auras",
            Kind.Heraldry => "db.heraldries",
            Kind.Pattern => "db.patterns",
            Kind.WeaponGlow => "db.glows",
            Kind.Title => "db.titles",
            Kind.Pet => "db.pets",
            Kind.Regalia => "db.regalia",
            Kind.Trinket => "db.trinkets",
            _ => "db.dyes",
        };

        private static string KeyWorn(Kind k) => k switch
        {
            Kind.Aura => "db.aura",
            Kind.Heraldry => "db.heraldry",
            Kind.Pattern => "db.pattern",
            Kind.WeaponGlow => "db.glow",
            Kind.Title => "db.title",
            Kind.Pet => "db.pet",
            Kind.Regalia => "db.regaliaWorn",
            Kind.Trinket => "db.trinket",
            _ => "db.cloak",
        };

        public static bool TestMode;

        public static int Renown => TestMode ? 0 : Prefs.GetInt(KeyRenown, 0);
        public static int RunsFinished => Prefs.GetInt(KeyRuns, 0);
        private static int BossMask => Prefs.GetInt(KeyBosses, 0);

        public static int ActsBeaten => BossMask;

        public static int Worn(Kind kind)
        {
            if (TestMode) return 0;
            int i = Mathf.Clamp(Prefs.GetInt(KeyWorn(kind), 0), 0, Of(kind).Length - 1);
            return (Of(kind)[i].NeedsFeat.HasValue || Of(kind)[i].Merch) && !Owns(kind, i) ? 0 : i;
        }
        public static int Equipped => Worn(Kind.Cloak);

        public const bool AllFree = true;

        private const string KeyClassWins = "db.classWins";
        private static int testClassWins;

        public static int ClassWinMask => TestMode ? testClassWins : Prefs.GetInt(KeyClassWins, 0);

        public static bool WonAs(ClassId cls) => (ClassWinMask & (1 << (int)cls)) != 0;

        public static bool RecordClassWin(ClassId cls)
        {
            if (WonAs(cls)) return false;
            if (TestMode) testClassWins |= 1 << (int)cls;
            else
            {
                Prefs.SetInt(KeyClassWins, ClassWinMask | (1 << (int)cls));
                Prefs.Save();
            }
            return true;
        }

        public static void ResetTestWins() => testClassWins = 0;

        public static bool Owns(Kind kind, int i)
        {
            if (kind == Kind.Regalia) return Unlocked(kind, i);
            if (Of(kind)[i].NeedsFeat is Feats.Feat f) return Feats.Has(f);
            if (Of(kind)[i].Merch) return OwnedBit(kind, i);
            return AllFree || i == 0 || OwnedBit(kind, i);
        }

        private static int testMerch;

        private static bool OwnedBit(Kind kind, int i) => TestMode ? kind == Kind.Trinket && (testMerch & (1 << i)) != 0 : (Prefs.GetInt(KeyOwned(kind), 0) & (1 << i)) != 0;

        public static void Grant(Kind kind, int i)
        {
            if (TestMode)
            {
                if (kind == Kind.Trinket) testMerch |= 1 << i;
                return;
            }
            Prefs.SetInt(KeyOwned(kind), Prefs.GetInt(KeyOwned(kind), 0) | (1 << i));
            Prefs.Save();
        }

        public static void ResetTestMerch() => testMerch = 0;

        public static bool Hidden(Kind kind, int i) => Of(kind)[i].NeedsFeat is Feats.Feat f && !Feats.Has(f);

        public static (Kind kind, string name)? Rewarding(Feats.Feat f)
        {
            foreach (var kind in new[] { Kind.Pet, Kind.Trinket })
                foreach (var item in Of(kind))
                    if (item.NeedsFeat == f) return (kind, item.Name);
            return null;
        }
        public static bool BossFelled(int depth) => (BossMask & (1 << depth)) != 0;
        public static bool Unlocked(Kind kind, int i)
        {
            if (kind == Kind.Regalia) return i == 0 || (Regalia[i].ForClass is ClassId c && WonAs(c));
            if (Of(kind)[i].NeedsFeat is Feats.Feat f) return Feats.Has(f);
            if (Of(kind)[i].Merch) return true;
            return AllFree || Of(kind)[i].NeedsBoss < 0 || BossFelled(Of(kind)[i].NeedsBoss);
        }

        public static Item? Get(int dye) => dye > 0 && dye < Dyes.Length ? Dyes[dye] : (Item?)null;

        public static Color? AuraColor(int aura) => aura > 0 && aura < Auras.Length ? Auras[aura].Cloak : (Color?)null;

        public static bool Buy(Kind kind, int i)
        {
            var items = Of(kind);
            if (TestMode || items[i].Merch || Owns(kind, i) || !Unlocked(kind, i) || Renown < items[i].Cost) return false;
            Prefs.SetInt(KeyRenown, Renown - items[i].Cost);
            Prefs.SetInt(KeyOwned(kind), Prefs.GetInt(KeyOwned(kind), 0) | (1 << i));
            Prefs.Save();
            return true;
        }

        public static bool SpendRenown(int amount)
        {
            if (TestMode || amount < 0 || Renown < amount) return false;
            Prefs.SetInt(KeyRenown, Renown - amount);
            Prefs.Save();
            return true;
        }

        public static bool Wear(Kind kind, int i)
        {
            if (TestMode || !Owns(kind, i)) return false;
            Prefs.SetInt(KeyWorn(kind), i);
            Prefs.Save();
            return true;
        }

        public static int RenownFor(int bossesFelled, int kills, int combos, bool cleared, int difficulty)
        {
            float r = bossesFelled * 25 + kills / 4 + combos / 5 + (cleared ? 100 : 0);
            return Mathf.RoundToInt(r * (1f + 0.5f * Mathf.Max(0, difficulty)));
        }

        public const int GoldPerRenown = 100, TitheCap = 50;
        public static int TitheFor(int goldLeft) => Mathf.Clamp(goldLeft / GoldPerRenown, 0, TitheCap);

        public static int AwardRun(double runKey, int bossesFelled, int kills, int combos, bool cleared, int difficulty, float bonus = 1f, int goldLeft = 0)
        {
            if (TestMode) return -1;
            string key = runKey.ToString("F3");
            if (Prefs.GetString(KeyLastRun, "") == key) return -1;
            int earned = Mathf.RoundToInt(RenownFor(bossesFelled, kills, combos, cleared, difficulty) * bonus) + TitheFor(goldLeft);
            Prefs.SetString(KeyLastRun, key);
            Prefs.SetInt(KeyRenown, Renown + earned);
            Prefs.SetInt(KeyRuns, RunsFinished + 1);
            int mask = BossMask;
            for (int i = 0; i < bossesFelled; i++) mask |= 1 << i;
            Prefs.SetInt(KeyBosses, mask);
            Prefs.Save();
            return earned;
        }
    }
}
