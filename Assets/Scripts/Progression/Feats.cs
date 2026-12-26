using Deepbound.Combat;
using Deepbound.Core;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Progression
{
    public static class Feats
    {
        public enum Feat { ReliquaryDelivered = 0, Jackpot = 1, HolyRepel = 2, OutranTallyman = 3, DailyFloor = 4, KeptOath = 5,
            FirstGuardianFelled = 6, HoarderSlain = 7, ChaliceFilled = 8, ReachedAbyss = 9, CardinalFelled = 10, PettedCat = 11,
            MimicSlain = 12, GargoyleInStone = 13 }

        private const string Key = "deepbound.feats";
        private static int? bits;
        private static int testBits;

        private static int Bits
        {
            get => Deeds.TestMode ? testBits : bits ??= Prefs.GetInt(Key, 0);
            set
            {
                if (Deeds.TestMode) { testBits = value; return; }
                bits = value;
                Prefs.SetInt(Key, value);
                Prefs.Save();
            }
        }

        public static readonly int Count = System.Enum.GetValues(typeof(Feat)).Length;

        public static bool Has(Feat f) => (Bits & (1 << (int)f)) != 0;

        public static int Earned { get { int n = 0; for (int i = 0; i < Count; i++) if (Has((Feat)i)) n++; return n; } }

        public static string Describe(Feat f) => f switch
        {
            Feat.ReliquaryDelivered => "Carried the Reliquary home",
            Feat.Jackpot => "Spun the Jackpot",
            Feat.HolyRepel => "Drove off the Tallyman with Holy Water",
            Feat.OutranTallyman => "Outran the Tallyman",
            Feat.DailyFloor => "Finished a Daily Descent floor",
            Feat.KeptOath => "Kept an oath on the plates",
            Feat.FirstGuardianFelled => "Felled the guardian of an act's first floor",
            Feat.HoarderSlain => "Caught a Bone Hoarder",
            Feat.ChaliceFilled => "Filled a blood altar's chalice",
            Feat.ReachedAbyss => "Reached the Abyss",
            Feat.CardinalFelled => "Felled the Pale Cardinal",
            Feat.PettedCat => "Petted the cat below",
            Feat.MimicSlain => "Slew a mimic",
            _ => "Shattered a gargoyle still in stone",
        };

        public static void ResetTest() => testBits = 0;

        public static bool Earn(Feat f)
        {
            if (Has(f)) return false;
            Bits |= 1 << (int)f;
            if (!Deeds.TestMode && Cosmetics.Rewarding(f) is { } reward)
            {
                var gold = new Color(1f, 0.82f, 0.4f);
                UI.GameHud.ShowTitleCard("UNLOCKED: " + reward.name.ToUpperInvariant(), "A new " + (reward.kind == Cosmetics.Kind.Pet ? "companion" : "trinket") + " waits in the Wardrobe", gold);
                UI.GameHud.Feed("Unlocked " + reward.name + " (Wardrobe)", gold);
            }
            return true;
        }

        public static void ServerGrant(PlayerProgress who, Feat f)
        {
            if (who != null && who.IsSpawned && NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer) who.FeatRpc((byte)f);
        }

        public static void ServerGrant(ulong playerObjectId, Feat f)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsServer || nm.SpawnManager == null) return;
            if (nm.SpawnManager.SpawnedObjects.TryGetValue(playerObjectId, out var obj) && obj.TryGetComponent<PlayerProgress>(out var who)) ServerGrant(who, f);
        }

        public static void ServerGrantAll(Feat f)
        {
            foreach (var p in Player.PlayerLife.All)
                if (p != null && !p.Soul.Value && p.TryGetComponent<PlayerProgress>(out var who)) ServerGrant(who, f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Hook()
        {
            Health.AnyDied -= OnDied;
            Health.AnyDied += OnDied;
        }

        private static void OnDied(Health h)
        {
            if (h == null || h.LastHitFrom == ulong.MaxValue) return;
            Feat? f = h.TryGetComponent<Enemies.BossBrain>(out var b) && b.OpensAct ? Feat.FirstGuardianFelled
                : h.TryGetComponent<Enemies.CardinalBrain>(out _) ? Feat.CardinalFelled
                : h.TryGetComponent<Enemies.HoarderBrain>(out _) ? Feat.HoarderSlain
                : h.TryGetComponent<Enemies.MimicBrain>(out _) ? Feat.MimicSlain
                : h.TryGetComponent<Enemies.GargoyleBrain>(out var g) && !g.Woken.Value ? Feat.GargoyleInStone
                : null;
            if (f.HasValue) ServerGrant(h.LastHitFrom, f.Value);
        }
    }
}
