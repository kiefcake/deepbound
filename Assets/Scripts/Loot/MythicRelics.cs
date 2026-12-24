using System.Collections.Generic;
using Deepbound.Classes;
using Deepbound.Combat;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Loot
{
    public static class MythicRelics
    {
        public const float GambleLow = 0.2f, GambleSpan = 2.3f, GambleCurve = 1.6f, GambleLoud = 1.8f;
        public const float RuinDealt = 1.6f, RuinTaken = 1.6f;
        public const float DominoShare = 0.2f, DominoRadius = 3.5f;
        public const int DominoDepth = 6;
        public const float WispEvery = 2f, WispReach = 12f, WispDamage = 18f, WispPenalty = 0.9f;
        public const float ThornsReturn = 3f, ThornsRadius = 6f, ThornsTaken = 1.2f;
        public const float LodestoneEvery = 6f, LodestoneReach = 8f, LodestoneStun = 0.8f;

        public static bool IsMythic(Relic r) => r >= Relic.GamblersBones && r <= Relic.LodestoneHeart;

        private static bool hooked, wispStriking;
        private static int dominoDepth;
        private static readonly Dictionary<ulong, float> lodestoneReady = new Dictionary<ulong, float>();
        private static readonly Dictionary<ulong, int> thunderHits = new Dictionary<ulong, int>();
        private static readonly Dictionary<ulong, (int stacks, float until)> hunger = new Dictionary<ulong, (int, float)>();
        private static bool splitting;
        public const int ThunderEvery = 4, HungerMax = 5;
        public const float HungerStep = 0.1f, HungerSeconds = 4f, SplitShare = 0.5f, SplitReach = 6f;

        public static void EnsureServerHooks()
        {
            if (hooked) return;
            hooked = true;
            Health.ServerAnyDamaged += OnServerAnyDamaged;
        }

        public static void ResetRun() { lodestoneReady.Clear(); thunderHits.Clear(); hunger.Clear(); }

        private static WeaponMark Mark(PlayerProgress p) => Weapons.MarkOf(p.EquippedItem.Value);

        public static int Hunger(PlayerProgress p) => hunger.TryGetValue(p.NetworkObjectId, out var h) && Time.time < h.until ? h.stacks : 0;

        public static float Outgoing(Health target, PlayerProgress p)
        {
            float m = 1f;
            if (p.HasRelic(Relic.HourglassOfRuin)) m *= RuinDealt;
            if (Mark(p) == WeaponMark.Ravenous) m *= 1f + HungerStep * Hunger(p);
            if (p.HasRelic(Relic.WispLantern) && !wispStriking) m *= WispPenalty;
            if (p.HasRelic(Relic.GamblersBones) && !Health.InTick)
            {
                float roll = World.DungeonDirector.TestMode ? 0.5f : Random.value;
                float g = GambleLow + GambleSpan * Mathf.Pow(roll, GambleCurve);
                m *= g;
                if (g >= GambleLoud) p.GambleFxRpc(target.Center, g);
            }
            return m;
        }

        public static float Taken(PlayerProgress p)
        {
            float m = 1f;
            if (p.HasRelic(Relic.HourglassOfRuin)) m *= RuinTaken;
            if (p.HasRelic(Relic.MartyrsThorns)) m *= ThornsTaken;
            return m;
        }

        private static PlayerProgress Player(ulong id)
        {
            var net = NetworkManager.Singleton;
            if (net == null || id == ulong.MaxValue || !net.SpawnManager.SpawnedObjects.TryGetValue(id, out var obj)) return null;
            return obj.TryGetComponent<PlayerProgress>(out var p) ? p : null;
        }

        private static void OnServerAnyDamaged(Health target, float dealt, ulong attackerId)
        {
            if (dealt <= 0f) return;
            if (target.Team == Team.Players)
            {
                if (target.TryGetComponent<PlayerProgress>(out var martyr) && martyr.HasRelic(Relic.MartyrsThorns)) Thorns(martyr, dealt);
                return;
            }
            if (target.Team != Team.Enemies) return;
            var p = Player(attackerId);
            if (p == null) return;
            var mark = Mark(p);
            if (!target.IsAlive)
            {
                if (p.HasRelic(Relic.DominoSkull) && !AbilityKit.IsBoss(target)) Domino(p, target);
                if (mark == WeaponMark.Ravenous) Feed(p, target);
                return;
            }
            if (!Health.InTick && mark == WeaponMark.Thundering)
            {
                thunderHits.TryGetValue(p.NetworkObjectId, out int hits);
                if (++hits >= ThunderEvery) { hits = 0; Relics.ServerChainLightning(target, p); }
                thunderHits[p.NetworkObjectId] = hits;
            }
            if (!Health.InTick && mark == WeaponMark.Splitting && !splitting) Split(p, target, dealt);
            if (!Health.InTick && p.HasRelic(Relic.LodestoneHeart) && !AbilityKit.IsBoss(target)
                && (!lodestoneReady.TryGetValue(p.NetworkObjectId, out var ready) || Time.time >= ready))
                Lodestone(p, target);
        }

        private static void Feed(PlayerProgress p, Health dead)
        {
            int stacks = Mathf.Min(HungerMax, Hunger(p) + 1);
            hunger[p.NetworkObjectId] = (stacks, Time.time + HungerSeconds);
            p.HungerFxRpc(dead.Center, stacks);
        }

        private static void Split(PlayerProgress p, Health target, float dealt)
        {
            var other = AbilityKit.Nearest(target.transform.position, SplitReach, new[] { target });
            if (other == null) return;
            splitting = true;
            try { other.Tag("Splitting").ServerDamage(dealt * SplitShare, target.Center, p.NetworkObjectId); }
            finally { splitting = false; }
            p.SplitFxRpc(target.Center, other.Center);
        }

        private static void Domino(PlayerProgress p, Health dead)
        {
            if (dominoDepth >= DominoDepth) return;
            dominoDepth++;
            try
            {
                var at = dead.transform.position;
                float damage = dead.Max.Value * DominoShare;
                p.DominoFxRpc(at + Vector3.up * 0.8f, dominoDepth);
                foreach (var foe in CombatQuery.Circle(at, DominoRadius, Team.Enemies))
                    if (foe != dead && foe.IsAlive) foe.Tag("Domino Skull").ServerDamage(damage, at, p.NetworkObjectId);
                p.ServerRelicFired(Relic.DominoSkull);
            }
            finally { dominoDepth--; }
        }

        private static void Lodestone(PlayerProgress p, Health target)
        {
            lodestoneReady[p.NetworkObjectId] = Time.time + LodestoneEvery;
            var at = target.transform.position;
            var pulled = new List<Vector3>();
            foreach (var foe in CombatQuery.Circle(at, LodestoneReach, Team.Enemies))
            {
                if (foe == target || AbilityKit.IsBoss(foe)) continue;
                AbilityKit.PullTo(foe, at, 1.2f);
                AbilityKit.Stun(foe, LodestoneStun);
                pulled.Add(foe.Center);
            }
            if (pulled.Count == 0) return;
            p.LodestoneFxRpc(target.Center, pulled.ToArray());
            p.ServerRelicFired(Relic.LodestoneHeart);
        }

        private static void Thorns(PlayerProgress p, float lost)
        {
            var at = p.transform.position;
            bool any = false;
            foreach (var foe in CombatQuery.Circle(at, ThornsRadius, Team.Enemies))
            {
                foe.Tag("Martyr's Thorns").ServerDamage(lost * ThornsReturn, at, p.NetworkObjectId);
                any = true;
            }
            if (!any) return;
            p.ThornsFxRpc(at);
            p.ServerRelicFired(Relic.MartyrsThorns);
        }

        public static void ServerWisp(PlayerProgress p)
        {
            var at = p.transform.position + Vector3.up * 1.6f;
            var foe = AbilityKit.Nearest(p.transform.position, WispReach);
            if (foe == null) return;
            wispStriking = true;
            try { foe.Tag("Wisp Lantern").ServerDamage(WispDamage * p.AttackMultiplier, at, p.NetworkObjectId); }
            finally { wispStriking = false; }
            p.WispFxRpc(foe.Center);
            p.ServerRelicFired(Relic.WispLantern);
        }
    }
}
