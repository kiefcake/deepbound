using UnityEngine;
using Deepbound.Core;

namespace Deepbound.Progression
{
    public static class Deeds
    {
        // Saved as bits. 18 and 20 were earned from bosses since removed: never reuse them.
        public enum Deed { Gravewarden = 0, TideLich = 1, HollowKing = 2, Cardinal = 3, Unsung = 4, SawAbyss = 5, FirstRun = 6, FirstGuardian = 7,
            KeptOath = 8, FoundCat = 9, RepelledTallyman = 10, OutranTallyman = 11, Torchbearer = 12, DailyFloor = 13,
            ThreeEdges = 14, FullyHoned = 15, RelicThree = 16, ExpeditionHome = 17,
            Choirmaster = 19, PitLord = 21, Reliquary = 22, Stalker = 23,
            MotherMarrow = 24, LanternFisher = 25, TwiceCrowned = 26, MotherVeyle = 27 }

        public static readonly (Deed deed, string name)[] Listed =
        {
            (Deed.MotherMarrow, "Mother Marrow"), (Deed.Gravewarden, "The Gravewarden"), (Deed.LanternFisher, "The Lantern Fisher"), (Deed.TideLich, "The Tide Lich"),
            (Deed.TwiceCrowned, "The Twice-Crowned"), (Deed.HollowKing, "The Hollow King"), (Deed.MotherVeyle, "Mother Veyle"), (Deed.Cardinal, "The Pale Cardinal"),
            (Deed.Choirmaster, "The Choirmaster"), (Deed.Unsung, "The Unsung"), (Deed.SawAbyss, "Saw the Abyss"), (Deed.KeptOath, "Kept an oath"), (Deed.FoundCat, "Found the cat below"),
            (Deed.Torchbearer, "Carried the light"), (Deed.RepelledTallyman, "Held back the Tallyman"), (Deed.OutranTallyman, "Outran the Tallyman"),
            (Deed.DailyFloor, "A daily descent"), (Deed.FirstRun, "A first descent"),
            (Deed.ThreeEdges, "Three edges forged"), (Deed.FullyHoned, "Honed to the limit"), (Deed.RelicThree, "A relic at its third tier"),
            (Deed.ExpeditionHome, "Brought the first expedition home"), (Deed.Stalker, "Ended the Stalker"),
        };

        public static int ListedDone { get { int n = 0; foreach (var (d, _) in Listed) if (Has(d)) n++; return n; } }

        public static void Earn(Deed d, string name)
        {
            if (Add(d) && !TestMode) UI.GameHud.Feed("DEED - " + name + "  (Hall of Records)", new Color(0.9f, 0.8f, 0.55f));
        }

        private const string BitsKey = "deepbound.deeds", WipesKey = "deepbound.wipes", WinsKey = "deepbound.wins";
        public static bool TestMode;
        private static int? bits, wipes, wins;

        private static int Bits { get => bits ??= Load(BitsKey); set { bits = value; Save(BitsKey, value); } }
        public static int Wipes { get => wipes ??= Load(WipesKey); private set { wipes = value; Save(WipesKey, value); } }
        public static int Wins { get => wins ??= Load(WinsKey); private set { wins = value; Save(WinsKey, value); } }

        public static bool Has(Deed d) => (Bits & (1 << (int)d)) != 0;

        public static bool Add(Deed d)
        {
            if (Has(d)) return false;
            Bits |= 1 << (int)d;
            return true;
        }

        public static void AddWipe() => Wipes++;
        public static void AddWin() => Wins++;

        public static int BossesFelled
        {
            get { int n = 0; for (int i = 0; i <= 4; i++) if (Has((Deed)i)) n++; return n; }
        }

        private static int Load(string key)
        {
            if (TestMode) return 0;
            try { return Prefs.GetInt(key, 0); } catch { return 0; }
        }

        private static void Save(string key, int value)
        {
            if (TestMode) return;
            Prefs.SetInt(key, value); Prefs.Save();
        }
    }
}
