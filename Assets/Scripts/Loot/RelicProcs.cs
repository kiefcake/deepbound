using System.Collections.Generic;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Player;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Loot
{
    public static class RelicProcs
    {
        public const float SwapWindow = 3f, SwapBonus = 0.5f, ManaPerKill = 0.03f, ManaShare = 0.3f, ManaShareRange = 12f,
            TetherShield = 0.1f, TetherSeconds = 3f, TetherRange = 10f, TetherSlow = 1.25f,
            LifelineRate = 0.35f, LifelineShield = 0.12f, LifelineSeconds = 6f,
            HookBonus = 0.35f, HookStun = 1.5f, HookReach = 12f, CoreBonus = 0.3f, CoreHeal = 0.12f, CoreReach = 16f,
            ThrownBonus = 0.6f, BondSelf = 0.12f, BondAlly = 0.06f, BondRange = 8f;

        public const int TrophyEvery = 2;

        public static readonly Relic[] Chronicled =
        {
            Relic.QuickdrawTassel, Relic.WellspringCup, Relic.DancersTether, Relic.LifelineRope, Relic.HangmansHook,
            Relic.RegicidePin, Relic.TrophyHook, Relic.BombersBandolier, Relic.MagpiesRing, Relic.BondLocket,
            Relic.GamblersBones, Relic.HourglassOfRuin, Relic.DominoSkull, Relic.WispLantern, Relic.MartyrsThorns, Relic.LodestoneHeart,
        };

        private static readonly Dictionary<ulong, int> EliteKills = new Dictionary<ulong, int>();

        public static void ResetRun() => EliteKills.Clear();

        public static PlayerProgress Owner(ulong id)
        {
            var net = NetworkManager.Singleton;
            if (net == null || id == ulong.MaxValue || !net.SpawnManager.SpawnedObjects.TryGetValue(id, out var obj)) return null;
            return obj.TryGetComponent<PlayerProgress>(out var p) ? p : null;
        }

        public static void OnKill(PlayerProgress p, Health target)
        {
            if (p.HasRelic(Relic.WellspringCup))
            {
                p.RestoreManaRpc(ManaPerKill * p.RelicPower(Relic.WellspringCup));
                p.ServerRelicFired(Relic.WellspringCup);
            }
            if (!target.TryGetComponent<EnemyBrain>(out var brain)) return;
            if (p.HasRelic(Relic.RegicidePin) && brain.IsCore) FellCore(p, target.transform.position);
            if (p.HasRelic(Relic.TrophyHook) && !(brain is BossBrain) && (brain.Elite.Value || brain.IsChampion) && TrophyDue(p.NetworkObjectId))
            {
                World.DungeonDirector.Instance?.ServerDropLoot(target.transform.position + Vector3.up * 0.6f, LootKind.PotionHP, 1);
                p.RelicBurstFxRpc((byte)Relic.TrophyHook, target.transform.position, 1.4f);
                p.ServerRelicFired(Relic.TrophyHook);
            }
        }

        public static bool TrophyDue(ulong owner)
        {
            EliteKills.TryGetValue(owner, out int n);
            n++;
            bool due = n >= TrophyEvery;
            EliteKills[owner] = due ? 0 : n;
            return due;
        }

        public static int FellCore(PlayerProgress p, Vector3 at)
        {
            int mended = 0;
            float power = p.RelicPower(Relic.RegicidePin);
            foreach (var pl in PlayerLife.All)
            {
                if (pl == null || pl.Downed.Value || !pl.Health.IsAlive || (pl.transform.position - at).sqrMagnitude > CoreReach * CoreReach) continue;
                pl.Health.HealedBy(p.NetworkObjectId).ServerHeal(pl.Health.Max.Value * CoreHeal * power);
                mended++;
            }
            p.RelicBurstFxRpc((byte)Relic.RegicidePin, at, CoreReach * 0.4f);
            p.ServerRelicFired(Relic.RegicidePin);
            return mended;
        }

        public static bool HoldsPlayer(Health target)
        {
            foreach (var pl in PlayerLife.All)
                if (pl != null && pl.TryGetComponent<PlayerDebuffs>(out var d) && d.SeizedBy.Value == target.NetworkObjectId) return true;
            return false;
        }

        public static bool StunGrabber(PlayerDebuffs victim, ulong holderId)
        {
            var net = NetworkManager.Singleton;
            if (net == null || !net.SpawnManager.SpawnedObjects.TryGetValue(holderId, out var holder) || !holder.TryGetComponent<ICrowdControl>(out var cc)) return false;
            PlayerProgress best = null;
            foreach (var pl in PlayerLife.All)
            {
                if (pl == null || !pl.TryGetComponent<PlayerProgress>(out var pp) || !pp.HasRelic(Relic.HangmansHook)) continue;
                if ((pl.transform.position - holder.transform.position).sqrMagnitude > HookReach * HookReach) continue;
                if (best == null || pp.RelicPower(Relic.HangmansHook) > best.RelicPower(Relic.HangmansHook)) best = pp;
            }
            if (best == null) return false;
            cc.ServerStun(HookStun * best.RelicPower(Relic.HangmansHook));
            best.RelicBurstFxRpc((byte)Relic.HangmansHook, holder.transform.position, 1.6f);
            best.ServerRelicFired(Relic.HangmansHook);
            return true;
        }

        public static int PotionMana(PlayerProgress drinker)
        {
            if (drinker == null || !drinker.HasRelic(Relic.WellspringCup)) return 0;
            float share = ManaShare * drinker.RelicPower(Relic.WellspringCup);
            int filled = 0;
            foreach (var pl in PlayerLife.All)
            {
                if (pl == null || pl.Downed.Value || !pl.TryGetComponent<PlayerProgress>(out var ally)) continue;
                if ((pl.transform.position - drinker.transform.position).sqrMagnitude > ManaShareRange * ManaShareRange) continue;
                ally.RestoreManaRpc(share);
                filled++;
            }
            drinker.RelicBurstFxRpc((byte)Relic.WellspringCup, drinker.transform.position, ManaShareRange * 0.25f);
            drinker.ServerRelicFired(Relic.WellspringCup);
            return filled;
        }

        public static void NoteThrown(ulong thrower, Vector3 at)
        {
            var p = Owner(thrower);
            if (p == null || !p.HasRelic(Relic.BombersBandolier)) return;
            p.RelicBurstFxRpc((byte)Relic.BombersBandolier, at, 1.5f);
            p.ServerRelicFired(Relic.BombersBandolier);
        }

        public static float ReviveRate(PlayerProgress reviver) => reviver != null && reviver.HasRelic(Relic.LifelineRope) ? 1f + LifelineRate * reviver.RelicPower(Relic.LifelineRope) : 1f;

        public static void OnRevived(PlayerProgress reviver, PlayerLife revived)
        {
            if (reviver == null || !reviver.HasRelic(Relic.LifelineRope)) return;
            float power = reviver.RelicPower(Relic.LifelineRope);
            if (reviver.TryGetComponent<Health>(out var own)) own.ServerShield(own.Max.Value * LifelineShield * power, LifelineSeconds);
            revived.Health.ServerShield(revived.Health.Max.Value * LifelineShield * power, LifelineSeconds);
            reviver.RelicBurstFxRpc((byte)Relic.LifelineRope, revived.transform.position, 1.8f);
            reviver.ServerRelicFired(Relic.LifelineRope);
        }

        public static float ThrownScale(PlayerProgress p) => p != null && p.HasRelic(Relic.BombersBandolier) ? 1f + ThrownBonus * p.RelicPower(Relic.BombersBandolier) : 1f;

        public static float BondFactor(float selfPower, float allyPower, float distance)
        {
            if (distance > BondRange) return 1f;
            if (selfPower > 0f) return 1f - BondSelf * selfPower;
            return allyPower > 0f ? 1f - BondAlly * allyPower : 1f;
        }

        public static float BondTaken(PlayerProgress me)
        {
            float best = 1f;
            foreach (var pl in PlayerLife.All)
            {
                if (pl == null || pl.gameObject == me.gameObject || pl.Downed.Value || !pl.TryGetComponent<PlayerProgress>(out var other)) continue;
                float factor = BondFactor(me.RelicPower(Relic.BondLocket), other.RelicPower(Relic.BondLocket), Vector3.Distance(pl.transform.position, me.transform.position));
                if (factor >= best) continue;
                best = factor;
                me.ServerBondCue(other);
            }
            return best;
        }
    }
}
