namespace Deepbound.Enemies
{
    public enum EliteAffix : byte { None = 0, Warded = 1, Vampiric = 2, Volatile = 3, Frenzied = 7, Gravebound = 8, Hushing = 9, Concussive = 10, Soulbound = 11, Emberbound = 12 }

    public static class EliteAffixes
    {
        private static readonly EliteAffix[] Rollable =
        {
            EliteAffix.Warded, EliteAffix.Vampiric, EliteAffix.Volatile, EliteAffix.Frenzied,
            EliteAffix.Gravebound, EliteAffix.Hushing, EliteAffix.Concussive, EliteAffix.Emberbound,
        };

        public static EliteAffix Roll() => Rollable[UnityEngine.Random.Range(0, Rollable.Length)];

        public static string Tag(EliteAffix a)
        {
            switch (a)
            {
                case EliteAffix.Warded: return "WARDED";
                case EliteAffix.Vampiric: return "VAMPIRIC";
                case EliteAffix.Volatile: return "VOLATILE";
                case EliteAffix.Frenzied: return "FRENZIED";
                case EliteAffix.Gravebound: return "GRAVEBOUND";
                case EliteAffix.Hushing: return "HUSHING";
                case EliteAffix.Concussive: return "CONCUSSIVE";
                case EliteAffix.Soulbound: return "SOULBOUND";
                case EliteAffix.Emberbound: return "EMBERBOUND";
                default: return "";
            }
        }

        public static string Hex(EliteAffix a)
        {
            switch (a)
            {
                case EliteAffix.Warded: return "B9A8FF";
                case EliteAffix.Vampiric: return "E0405A";
                case EliteAffix.Volatile: return "FF8A2A";
                case EliteAffix.Frenzied: return "FF4A3A";
                case EliteAffix.Gravebound: return "A8B4A0";
                case EliteAffix.Hushing: return "C7C7FF";
                case EliteAffix.Concussive: return "F2D98C";
                case EliteAffix.Soulbound: return "C4D6FF";
                case EliteAffix.Emberbound: return "FF7A2A";
                default: return "FFFFFF";
            }
        }
    }
}
