using System.Collections.Generic;
using System.Linq;
using Deepbound.Combat;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Loot
{
    public enum Relic : byte
    {
        VampiricFang = 0,
        ThunderSigil = 1,
        BerserkersBrand = 2,
        BoneWard = 3,
        PhoenixFeather = 4,
        GildedSkull = 5,
        FrostCharm = 6,
        EchoStone = 7,
        GhostLantern = 8,
        ThornedMail = 9,
        HeartOfTheDeep = 10,
        BloodPact = 11,
        ExecutionersCoin = 12,
        WraithChain = 13,
        WarlordsHorn = 14,
        WintersTooth = 15,
        IronPsalter = 16,
        LongShadow = 17,
        PilgrimsPurse = 18,
        RootbreakerCharm = 19,
        TallymansLedger = 20,
        LamplightersOil = 21,
        ChoristersBell = 22,

        BannerOfTheFallen = 23,
        SharedVow = 24,
        RallyingBell = 25,
        WhettedFang = 26,

        ConvergentStar = 27,
        PlagueCenser = 28,
        CinderCrown = 29,

        DuelistsRibbon = 30,
        HoundsCollar = 31,
        BlackCandle = 32,
        SaintsVial = 33,
        Stormglass = 34,
        MisersTooth = 35,

        QuickdrawTassel = 36,
        WellspringCup = 37,
        DancersTether = 38,
        LifelineRope = 39,
        HangmansHook = 40,
        RegicidePin = 41,
        TrophyHook = 42,
        BombersBandolier = 43,
        MagpiesRing = 44,
        BondLocket = 45,
        GamblersBones = 46,
        HourglassOfRuin = 47,
        DominoSkull = 48,
        WispLantern = 49,
        MartyrsThorns = 50,
        LodestoneHeart = 51,
    }

    public enum RelicRarity : byte { Common, Uncommon, Rare, Epic, Mythic }

    public static partial class Relics
    {
        public static readonly int Count = System.Enum.GetValues(typeof(Relic)).Length;

        public const int MaxCarried = 8, MaxTier = 2;
        public const float DropRate = 0.75f;

        public static Relic IdOf(int packed) => (Relic)((packed & 31) | ((packed >> 2) & 32));
        public static int TierOf(int packed) => (packed >> 5) & 3;
        public static byte Pack(Relic r, int tier) => (byte)(((int)r & 31) | (((int)r & 32) << 2) | (Mathf.Clamp(tier, 0, MaxTier) << 5));

        public const float DuelistDamage = 0.25f, DuelistGap = 5f, HoundDamage = 0.35f, HoundAbove = 0.8f, CandleShave = 0.6f, VialShield = 0.15f, VialSeconds = 6f,
            StormglassDamage = 18f, StormglassRadius = 3f, MiserPerGold = 40f, MiserMax = 0.2f;
        public static float Power(int tier) => 1f + TierStep * Mathf.Clamp(tier, 0, MaxTier);

        public const float TierStep = 0.35f;
        public static int TierPercent(int tier) => Mathf.RoundToInt(TierStep * 100f * Mathf.Clamp(tier, 0, MaxTier));
        public static string TierName(int tier) => tier >= 2 ? " III" : tier == 1 ? " II" : "";

        public static bool Scales(Relic r) => r != Relic.LamplightersOil && !MythicRelics.IsMythic(r);

        public static bool PartyOnly(Relic r) => r == Relic.SharedVow || r == Relic.RallyingBell || r == Relic.ConvergentStar || r == Relic.LifelineRope || r == Relic.BondLocket;

        public static RelicRarity Rarity(Relic r)
        {
            if (MythicRelics.IsMythic(r)) return RelicRarity.Mythic;
            switch (r)
            {
                case Relic.WellspringCup:
                case Relic.DancersTether:
                case Relic.MagpiesRing: return RelicRarity.Uncommon;
                case Relic.LifelineRope:
                case Relic.HangmansHook:
                case Relic.RegicidePin: return RelicRarity.Rare;
                case Relic.TrophyHook:
                case Relic.BondLocket: return RelicRarity.Epic;
                default: return RelicRarity.Common;
            }
        }

        public static string RarityName(RelicRarity r) => r == RelicRarity.Mythic ? "Mythic" : r == RelicRarity.Epic ? "Epic" : r == RelicRarity.Rare ? "Rare" : r == RelicRarity.Uncommon ? "Uncommon" : "Common";

        public static float Weight(Relic r)
        {
            switch (Rarity(r))
            {
                case RelicRarity.Uncommon: return 0.6f;
                case RelicRarity.Rare: return 0.35f;
                case RelicRarity.Epic: return 0.2f;
                case RelicRarity.Mythic: return 0.07f;
                default: return 1f;
            }
        }

        private static bool Rolls(Relic r, bool solo, float roll) => (!solo || !PartyOnly(r)) && !NotRandom(r) && roll < Weight(r);

        public static string Name(Relic r)
        {
            switch (r)
            {
                case Relic.VampiricFang: return "Vampiric Fang";
                case Relic.ThunderSigil: return "Thunder Idol";
                case Relic.BerserkersBrand: return "Berserker's Brand";
                case Relic.BoneWard: return "Bone Ward";
                case Relic.PhoenixFeather: return "Phoenix Feather";
                case Relic.GildedSkull: return "Gilded Skull";
                case Relic.FrostCharm: return "Frost Shard";
                case Relic.EchoStone: return "Echo Stone";
                case Relic.GhostLantern: return "Ghost Lantern";
                case Relic.ThornedMail: return "Briar Crown";
                case Relic.HeartOfTheDeep: return "Heart of the Deep";
                case Relic.BloodPact: return "Blood Pact";
                case Relic.ExecutionersCoin: return "Executioner's Coin";
                case Relic.WraithChain: return "Wraith Chain";
                case Relic.WarlordsHorn: return "Warlord's Horn";
                case Relic.WintersTooth: return "Winter's Tooth";
                case Relic.IronPsalter: return "Iron Psalter";
                case Relic.LongShadow: return "Long Shadow";
                case Relic.PilgrimsPurse: return "Pilgrim's Purse";
                case Relic.RootbreakerCharm: return "Rootbreaker Knot";
                case Relic.TallymansLedger: return "Tallyman's Ledger";
                case Relic.LamplightersOil: return "Lamplighter's Oil";
                case Relic.ChoristersBell: return "Chorister's Bell";
                case Relic.BannerOfTheFallen: return "Banner of the Fallen";
                case Relic.SharedVow: return "Shared Vow";
                case Relic.RallyingBell: return "Rallying Bell";
                case Relic.WhettedFang: return "Whetted Fang";
                case Relic.ConvergentStar: return "Convergent Star";
                case Relic.PlagueCenser: return "Plague Censer";
                case Relic.CinderCrown: return "Cinder Crown";
                case Relic.DuelistsRibbon: return "Duelist's Ribbon";
                case Relic.HoundsCollar: return "Hound's Collar";
                case Relic.BlackCandle: return "Black Candle";
                case Relic.SaintsVial: return "Saint's Vial";
                case Relic.Stormglass: return "Stormglass";
                case Relic.MisersTooth: return "Miser's Tooth";
                case Relic.QuickdrawTassel: return "Quickdraw Tassel";
                case Relic.WellspringCup: return "Wellspring Cup";
                case Relic.DancersTether: return "Dancer's Tether";
                case Relic.LifelineRope: return "Lifeline Rope";
                case Relic.HangmansHook: return "Hangman's Hook";
                case Relic.RegicidePin: return "Regicide Pin";
                case Relic.TrophyHook: return "Trophy Hook";
                case Relic.BombersBandolier: return "Bomber's Bandolier";
                case Relic.MagpiesRing: return "Magpie's Ring";
                case Relic.BondLocket: return "Bond Locket";
                case Relic.GamblersBones: return "Gambler's Bones";
                case Relic.HourglassOfRuin: return "Hourglass of Ruin";
                case Relic.DominoSkull: return "Domino Skull";
                case Relic.WispLantern: return "Wisp Lantern";
                case Relic.MartyrsThorns: return "Martyr's Thorns";
                case Relic.LodestoneHeart: return "Lodestone Heart";
                default: return r.ToString();
            }
        }

        public static string Describe(Relic r)
        {
            switch (r)
            {
                case Relic.VampiricFang: return "Heal for 6% of all damage you deal.";
                case Relic.ThunderSigil: return "Every 6th direct hit (one sooner per tier) calls lightning that chains to 2 more enemies.";
                case Relic.BerserkersBrand: return "+40% damage while below half health.";
                case Relic.BoneWard: return "Blocks one hit completely every 12 seconds (sooner per tier).";
                case Relic.PhoenixFeather: return "Once per floor, rise again the moment you go down.";
                case Relic.GildedSkull: return "+25% gold from everything you pick up (+10% more per tier). Only the Bone Hoarder carries one.";
                case Relic.FrostCharm: return "+5% critical chance, and your critical hits chill.";
                case Relic.EchoStone: return "Ability cooldowns 20% shorter, and your ultimate charges 20% faster.";
                case Relic.GhostLantern: return "+12% move speed, and dodge recovers twice as fast.";
                case Relic.ThornedMail: return "Melee attackers take 40% of their damage back.";
                case Relic.HeartOfTheDeep: return "+25% maximum health.";
                case Relic.BloodPact: return "+30% damage, but -25% maximum health.";
                case Relic.ExecutionersCoin: return "+50% damage to enemies below 30% health.";
                case Relic.WraithChain: return "Your kills burst in a ghostly nova that hurts enemies within 4 m.";
                case Relic.WarlordsHorn: return "Your ultimate charges 50% faster, and casting it heals allies within 12 m by 25%.";
                case Relic.WintersTooth: return "+25% damage to chilled enemies.";
                case Relic.IronPsalter: return "You cannot be maddened, curses last half as long, and blows from 5 m or more hurt 15% less.";
                case Relic.LongShadow: return "Shots fly 15% further and keep their full bite to the end; melee reaches a little further too.";
                case Relic.PilgrimsPurse: return "Camp prices 15% lower, and every 10 gold you spend there comes back as an ember.";
                case Relic.RootbreakerCharm: return "+50% damage while rooted or held; frost roots let go twice as fast and an Entling loses its grip after 3 s.";
                case Relic.TallymansLedger: return "+20% gold (+10% per tier), and the far bell and the Tallyman come three minutes later for your party.";
                case Relic.LamplightersOil: return "You can fight while carrying anything: the hand torch, a reliquary or a soul skull.";
                case Relic.ChoristersBell: return "Each room cleared mends you 12%.";
                case Relic.BannerOfTheFallen: return "You and allies within 8 m deal 8% more damage.";
                case Relic.SharedVow: return "Your Health Potions also mend the nearest ally within 12 m for half as much.";
                case Relic.RallyingBell: return "Whenever someone near you gets back up, everyone within 15 m gains +20% speed and +15% damage for 5 s.";
                case Relic.WhettedFang: return "+10% critical chance, and your critical hits deal x2 instead of x1.75.";
                case Relic.ConvergentStar: return "Convergences you take part in have a 50% larger radius and stun 50% longer.";
                case Relic.PlagueCenser: return "Your hits on Blighted enemies restore 0.6% of your health.";
                case Relic.CinderCrown: return "Enemies you kill leave a burning patch for 4 s that scorches and damages enemies inside it.";
                case Relic.DuelistsRibbon: return "+25% damage to an enemy with no other enemy within 5 m of it.";
                case Relic.HoundsCollar: return "+35% damage to enemies above 80% health.";
                case Relic.BlackCandle: return "Each kill takes 0.6 s off your ability cooldowns.";
                case Relic.SaintsVial: return "Health Potions also shield you for 15% of your max health for 6 s.";
                case Relic.Stormglass: return "Dodging releases a shock that damages enemies within 3 m.";
                case Relic.MisersTooth: return "+1% damage for every 40 gold you carry (up to +20%).";
                case Relic.QuickdrawTassel: return "Your first strike within 3 s of swapping weapons deals 50% more damage.";
                case Relic.WellspringCup: return "Kills restore 3% mana. Mana draughts you drink restore 30% mana to allies within 12 m.";
                case Relic.DancersTether: return "Dodging shields you and the nearest ally within 10 m for 10% of their health for 3 s. Dodge recovers 25% slower.";
                case Relic.LifelineRope: return "You revive allies 35% faster, and you both gain a 12% shield for 6 s.";
                case Relic.HangmansHook: return "Enemies holding a player take 35% more damage from you. A broken grip stuns the grabber for 1.5 s.";
                case Relic.RegicidePin: return "+30% damage to room cores. Felling one heals you and allies within 16 m by 12%.";
                case Relic.TrophyHook: return "Every second elite or champion you kill drops a Health Potion.";
                case Relic.BombersBandolier: return "Thrown jars, urns and crates hit 60% harder and stun twice as long. Caltrops hit 60% harder.";
                case Relic.MagpiesRing: return "The first curio charge and the first key you spend each floor are not used up.";
                case Relic.BondLocket: return "Take 12% less damage while an ally is within 8 m. Allies within 8 m of you take 6% less.";
                case Relic.GamblersBones: return "Every hit deals between 20% and 250% of its damage. Most land low; the high ones ring out.";
                case Relic.HourglassOfRuin: return "You deal 60% more damage and take 60% more damage.";
                case Relic.DominoSkull: return "Enemies you kill burst for 20% of their maximum health within 3.5 m. Bursts set off more bursts. Bosses are immune.";
                case Relic.WispLantern: return "A wisp circles you and strikes the nearest enemy within 12 m every 2 s. Everything else you do deals 10% less.";
                case Relic.MartyrsThorns: return "When you lose health, enemies within 6 m take three times as much. You take 20% more damage.";
                case Relic.LodestoneHeart: return "Every 6 s your next hit drags enemies within 8 m to its target and stuns them for 0.8 s. Bosses resist.";
                default: return "";
            }
        }

        public static Color GemColor(Relic r)
        {
            switch (r)
            {
                case Relic.VampiricFang: return new Color(0.85f, 0.1f, 0.15f);
                case Relic.ThunderSigil: return new Color(0.6f, 0.75f, 1f);
                case Relic.BerserkersBrand: return new Color(1f, 0.35f, 0.1f);
                case Relic.BoneWard: return new Color(0.92f, 0.88f, 0.75f);
                case Relic.PhoenixFeather: return new Color(1f, 0.6f, 0.15f);
                case Relic.GildedSkull: return new Color(1f, 0.82f, 0.3f);
                case Relic.FrostCharm: return new Color(0.5f, 0.9f, 1f);
                case Relic.EchoStone: return new Color(0.65f, 0.4f, 1f);
                case Relic.GhostLantern: return new Color(0.5f, 1f, 0.8f);
                case Relic.ThornedMail: return new Color(0.4f, 0.65f, 0.3f);
                case Relic.HeartOfTheDeep: return new Color(0.2f, 0.5f, 0.9f);
                case Relic.BloodPact: return new Color(0.5f, 0f, 0.1f);
                case Relic.ExecutionersCoin: return new Color(0.75f, 0.7f, 0.6f);
                case Relic.WraithChain: return new Color(0.55f, 0.75f, 1f);
                case Relic.WarlordsHorn: return new Color(0.85f, 0.45f, 0.2f);
                case Relic.WintersTooth: return new Color(0.75f, 0.95f, 1f);
                case Relic.IronPsalter: return new Color(0.7f, 0.7f, 0.75f);
                case Relic.LongShadow: return new Color(0.35f, 0.3f, 0.5f);
                case Relic.PilgrimsPurse: return new Color(0.75f, 0.55f, 0.3f);
                case Relic.RootbreakerCharm: return new Color(0.5f, 0.75f, 0.3f);
                case Relic.TallymansLedger: return new Color(0.62f, 1f, 0.7f);
                case Relic.LamplightersOil: return new Color(1f, 0.7f, 0.35f);
                case Relic.ChoristersBell: return new Color(1f, 0.85f, 0.45f);
                case Relic.BannerOfTheFallen: return new Color(0.85f, 0.25f, 0.2f);
                case Relic.SharedVow: return new Color(0.7f, 0.9f, 1f);
                case Relic.RallyingBell: return new Color(0.85f, 0.65f, 0.35f);
                case Relic.WhettedFang: return new Color(0.88f, 0.9f, 0.95f);
                case Relic.ConvergentStar: return new Color(1f, 0.95f, 0.75f);
                case Relic.PlagueCenser: return new Color(0.55f, 0.85f, 0.3f);
                case Relic.CinderCrown: return new Color(1f, 0.5f, 0.18f);
                case Relic.DuelistsRibbon: return new Color(0.9f, 0.2f, 0.35f);
                case Relic.HoundsCollar: return new Color(0.7f, 0.5f, 0.3f);
                case Relic.BlackCandle: return new Color(0.45f, 0.35f, 0.75f);
                case Relic.SaintsVial: return new Color(0.95f, 0.95f, 0.8f);
                case Relic.Stormglass: return new Color(0.4f, 0.85f, 1f);
                case Relic.MisersTooth: return new Color(0.95f, 0.75f, 0.25f);
                case Relic.QuickdrawTassel: return new Color(0.9f, 0.3f, 0.3f);
                case Relic.WellspringCup: return new Color(0.3f, 0.55f, 1f);
                case Relic.DancersTether: return new Color(0.75f, 0.9f, 1f);
                case Relic.LifelineRope: return new Color(0.9f, 0.75f, 0.45f);
                case Relic.HangmansHook: return new Color(0.7f, 0.25f, 0.25f);
                case Relic.RegicidePin: return new Color(0.8f, 0.55f, 1f);
                case Relic.TrophyHook: return new Color(0.95f, 0.55f, 0.3f);
                case Relic.BombersBandolier: return new Color(1f, 0.6f, 0.2f);
                case Relic.MagpiesRing: return new Color(0.55f, 0.7f, 0.95f);
                case Relic.BondLocket: return new Color(1f, 0.5f, 0.65f);
                case Relic.GamblersBones: return new Color(1f, 0.78f, 0.25f);
                case Relic.HourglassOfRuin: return new Color(0.9f, 0.2f, 0.35f);
                case Relic.DominoSkull: return new Color(0.92f, 0.9f, 0.8f);
                case Relic.WispLantern: return new Color(0.45f, 0.85f, 1f);
                case Relic.MartyrsThorns: return new Color(0.75f, 0.12f, 0.12f);
                case Relic.LodestoneHeart: return new Color(0.6f, 0.45f, 1f);
                default: return Color.white;
            }
        }

        public static bool NotRandom(Relic r) => r == Relic.GildedSkull || (r == Relic.CinderCrown && World.DungeonDirector.TestMode);
        public const float HoarderSkullChance = 0.35f;

        public static Relic Random()
        {
            bool solo = Player.PlayerLife.All.Count <= 1;
            for (int i = 0; i < 40; i++)
            {
                var r = (Relic)UnityEngine.Random.Range(0, Count);
                if (Rolls(r, solo, UnityEngine.Random.value)) return r;
            }
            return Relic.HeartOfTheDeep;
        }

        public static Relic FromSeed(System.Random rng)
        {
            bool solo = Player.PlayerLife.All.Count <= 1;
            for (int i = 0; i < 40; i++)
            {
                var r = (Relic)rng.Next(Count);
                if (Rolls(r, solo, (float)rng.NextDouble())) return r;
            }
            return Relic.HeartOfTheDeep;
        }

        public enum Synergy { DeepWinter, Bloodbound, StormCaller, Reaper, Undying, WarBand, ColdSteel, LastLight, RebornInFlame }

        public static readonly (Synergy kind, Relic a, Relic b, string name, string text)[] Synergies =
        {
            (Synergy.DeepWinter, Relic.FrostCharm, Relic.WintersTooth, "Deep Winter", "chilled enemies take a further 20% from you"),
            (Synergy.Bloodbound, Relic.VampiricFang, Relic.BloodPact, "Bloodbound", "your lifesteal rises to 12%"),
            (Synergy.StormCaller, Relic.ThunderSigil, Relic.EchoStone, "Storm Caller", "lightning strikes every 3rd hit"),
            (Synergy.Reaper, Relic.ExecutionersCoin, Relic.BerserkersBrand, "Reaper", "the execution threshold rises to 45%"),
            (Synergy.Undying, Relic.PhoenixFeather, Relic.HeartOfTheDeep, "Undying", "the Phoenix raises you at full health"),
            (Synergy.WarBand, Relic.BannerOfTheFallen, Relic.RallyingBell, "War Band", "your banner reaches 12 m and lifts everyone 12%"),
            (Synergy.ColdSteel, Relic.FrostCharm, Relic.WhettedFang, "Cold Steel", "a crit on a chilled enemy shatters the chill for x1.4 more"),
            (Synergy.LastLight, Relic.ConvergentStar, Relic.RallyingBell, "Last Light", "a Convergence revives downed allies inside it at 40% health"),
            (Synergy.RebornInFlame, Relic.CinderCrown, Relic.PhoenixFeather, "Reborn in Flame", "standing in your own burning patches restores 1.5% health every half second"),
        };

        public static int CompletesSynergy(PlayerProgress p, Relic r)
        {
            if (p == null || p.HasRelic(r) || p.RelicCount >= MaxCarried) return -1;
            for (int i = 0; i < Synergies.Length; i++)
            {
                var s = Synergies[i];
                if ((s.a == r && p.HasRelic(s.b)) || (s.b == r && p.HasRelic(s.a))) return i;
            }
            return -1;
        }

        public static bool Has(PlayerProgress p, Synergy s)
        {
            foreach (var x in Synergies) if (x.kind == s) return p.HasRelic(x.a) && p.HasRelic(x.b);
            return false;
        }

        private static bool hooked;
        private static readonly Dictionary<ulong, int> HitCounters = new Dictionary<ulong, int>();
        private static readonly Dictionary<ulong, float> LastLightning = new Dictionary<ulong, float>();
        public const float LightningGap = 0.6f;

        public static void EnsureServerHooks()
        {
            if (hooked) return;
            hooked = true;
            Health.ServerAnyDamaged += OnServerAnyDamaged;
            MythicRelics.EnsureServerHooks();
        }

        private static bool resolvingProc;

        public static void ResetRun() { HitCounters.Clear(); LastLightning.Clear(); RelicProcs.ResetRun(); MythicRelics.ResetRun(); }

        private static void OnServerAnyDamaged(Health target, float dealt, ulong attackerId)
        {
            bool tick = Health.InTick;
            if (target.Team == Team.Players && target.TryGetComponent<PlayerProgress>(out var victim)) victim.ServerCreditTaken(dealt);
            if (target.Team != Team.Enemies) return;

            if (resolvingProc)
            {
                var n = NetworkManager.Singleton;
                if (n != null && n.SpawnManager.SpawnedObjects.TryGetValue(attackerId, out var o) && o.TryGetComponent<PlayerProgress>(out var pp))
                    pp.ServerCreditDamage(dealt, !target.IsAlive);
                return;
            }
            var net = NetworkManager.Singleton;
            if (net == null || !net.SpawnManager.SpawnedObjects.TryGetValue(attackerId, out var obj)) return;
            if (!obj.TryGetComponent<PlayerProgress>(out var p)) return;
            p.ServerCreditDamage(dealt, !target.IsAlive);
            if (!target.IsAlive) RelicProcs.OnKill(p, target);

            if (p.HasRelic(Relic.VampiricFang) && obj.TryGetComponent<Health>(out var fangHp) && fangHp.Fraction < 1f)
            {
                fangHp.HealedBy(attackerId).ServerHeal(dealt * (Has(p, Synergy.Bloodbound) ? 0.12f : 0.06f) * p.RelicPower(Relic.VampiricFang));
                p.ServerRelicFired(Relic.VampiricFang);
            }

            if (!target.IsAlive && p.HasRelic(Relic.WraithChain))
            {
                resolvingProc = true;
                try
                {
                    var at = target.transform.position;
                    foreach (var foe in CombatQuery.Circle(at, 4f, Team.Enemies))
                        foe.Tag("Wraith Chain").ServerDamage(22f * p.RelicPower(Relic.WraithChain) * p.AttackMultiplier, at, attackerId);
                    p.WraithNovaFxRpc(at);
                    p.ServerRelicFired(Relic.WraithChain);
                }
                finally { resolvingProc = false; }
            }

            if (!target.IsAlive && p.HasRelic(Relic.BlackCandle))
            {
                p.ShaveCooldownsRpc(CandleShave * p.RelicPower(Relic.BlackCandle));
                p.ServerRelicFired(Relic.BlackCandle);
            }

            if (!tick && p.HasRelic(Relic.ThunderSigil) && (!LastLightning.TryGetValue(attackerId, out var lastBolt) || Time.time - lastBolt >= LightningGap))
            {
                HitCounters.TryGetValue(attackerId, out int hits);
                hits++;
                if (hits >= Mathf.Max(3, (Has(p, Synergy.StormCaller) ? 3 : 6) - p.RelicTier(Relic.ThunderSigil)))
                {
                    hits = 0;
                    LastLightning[attackerId] = Time.time;
                    p.ServerRelicFired(Relic.ThunderSigil);
                    resolvingProc = true;
                    try { Lightning(target, p, attackerId); }
                    finally { resolvingProc = false; }
                }
                HitCounters[attackerId] = hits;
            }
        }

        public static void ServerChainLightning(Health first, PlayerProgress caster)
        {
            if (resolvingProc) return;
            resolvingProc = true;
            try { Lightning(first, caster, caster.NetworkObjectId); }
            finally { resolvingProc = false; }
        }

        private static void Lightning(Health first, PlayerProgress caster, ulong attackerId)
        {
            float dmg = 30f * caster.AttackMultiplier;
            var struck = new List<Health> { first };
            var from = first;
            for (int i = 0; i < 2; i++)
            {
                Health next = null;
                float best = 7f;
                foreach (var h in Health.All)
                {
                    if (h == null || h.Team != Team.Enemies || !h.IsAlive || struck.Contains(h)) continue;
                    float d = Vector3.Distance(h.Center, from.Center);
                    if (d < best) { best = d; next = h; }
                }
                if (next == null) break;
                struck.Add(next);
                from = next;
            }

            var points = new Vector3[struck.Count];
            for (int i = 0; i < struck.Count; i++)
            {
                points[i] = struck[i].Center;
                struck[i].Tag("Thunder Idol").ServerDamage(i == 0 ? dmg : dmg * 0.6f, struck[i].Center + Vector3.up, attackerId);
            }
            caster.LightningFxRpc(points);
        }
    }
}
