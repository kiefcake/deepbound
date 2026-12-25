using System.Collections.Generic;

namespace Deepbound.Classes
{
    public static class UltimateRanks
    {
        public const int MaxRank = 3, Tiers = 2;

        public const float ChargePerRank = 0.15f;

        public static int SigilCost(int rank) => rank >= 2 ? 3 : 2;

        public static int SigilsSpent(int rank)
        {
            int spent = 0;
            for (int r = 1; r < rank && r < MaxRank; r++) spent += SigilCost(r);
            return spent;
        }

        public static AbilityRanks.Option Get(ClassId id, int tier, bool b)
        {
            if (!table.TryGetValue(id, out var list) || tier < 1 || tier > Tiers) return new AbilityRanks.Option("", "");
            return list[(tier - 1) * 2 + (b ? 1 : 0)];
        }

        private static AbilityRanks.Option O(string n, string t) => new AbilityRanks.Option(n, t);

        private static readonly Dictionary<ClassId, AbilityRanks.Option[]> table = new Dictionary<ClassId, AbilityRanks.Option[]>
        {
            { ClassId.Knight, new[] {
                O("Second Wind", "Allies inside the circle when the banner is planted heal 30% of their health."),
                O("Warlord's Charge", "Planting the banner hurls enemies within 7 m away from it and stuns them for 1 s."),
                O("Last Stand", "Downed allies inside the circle rise with 40% health when the banner is planted."),
                O("Martyr's Pole", "When the banner falls it explodes, damaging and stunning every enemy inside the circle."),
            } },
            { ClassId.Mage, new[] {
                O("Ashfall", "Each crater burns for 4 s, scorching enemies that stand in it."),
                O("Glacial Cataclysm", "The meteors are ice: enemies hit are frozen for 1.5 s and left chilled."),
                O("Seven Stars", "Two more meteors fall in the ring."),
                O("Rekindling", "Each enemy the Cataclysm kills returns 12% of your ultimate charge."),
            } },
            { ClassId.Cleric, new[] {
                O("High Noon", "The pillar is 50% wider."),
                O("Searing Dawn", "Enemies inside burn for triple damage, but allies inside heal half as much."),
                O("Ascension", "Allies inside when it lands gain a shield worth 25% of their health for 6 s."),
                O("Judgement Day", "Every second, a lance of light strikes the healthiest enemy inside for heavy damage."),
            } },
            { ClassId.Rogue, new[] {
                O("Shadow Flurry", "Two follow-up cuts land on the target for 40% damage each."),
                O("Fan of Shadows", "The strike bursts outward, hitting every other enemy within 4 m for half damage."),
                O("Execution", "Deals double damage to a target below 40% health."),
                O("Phantom Chain", "If the target dies, the strike leaps to the nearest enemy within 10 m, up to twice."),
            } },
            { ClassId.Ranger, new[] {
                O("Venom Wyrms", "Bitten enemies bleed for 5 s."),
                O("Rending Bite", "The first bite Marks each enemy for 6 s: it takes increased damage from the whole party."),
                O("Third Wyrm", "A third wyrm follows the first two along the same path."),
                O("Wyrm's Return", "At the end of their flight the wyrms turn and fly back to you, biting again."),
            } },
            { ClassId.Flagellant, new[] {
                O("Scourged Choir", "Allies within 10 m gain Bloodlust for 10 s."),
                O("Rapture", "Just before the Crash, enemies within 8 m are dragged in toward you."),
                O("Double Amen", "A second, wider Crash follows 1 s after the first."),
                O("Penance Shared", "The Crash heals allies within 10 m for 20% of their health."),
            } },
            { ClassId.PlagueDoctor, new[] {
                O("Pandemic", "The two nearest other enemies within 10 m are blighted at full stacks."),
                O("Quarantine", "Patient Zero is stunned for 2.5 s."),
                O("Mass Grave", "When Patient Zero dies it bursts, blighting every enemy within 6 m."),
                O("Physician's Gift", "Healed allies also gain a shield worth 20% of their health for 8 s."),
            } },
            { ClassId.Gaoler, new[] {
                O("Iron Maiden", "Enemies caught in the pit bleed for 5 s."),
                O("Gravity of Guilt", "Just before the pit opens, enemies within 9 m are dragged toward it."),
                O("Second Sentence", "The pit opens a second time 2.5 s later."),
                O("Hangman", "Enemies caught in the pit are Marked for 8 s: they take increased damage from the whole party."),
            } },
        };
    }
}
