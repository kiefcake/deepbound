using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Loot
{
    public static class GearEffects
    {
        private static bool hooked;
        private const float RitualWardShare = 0.5f;

        public static void EnsureServerHooks()
        {
            if (hooked) return;
            hooked = true;
            Health.ServerOutgoingMultiplier = OutgoingMultiplier;
            Health.ServerAnyDamaged += OnServerAnyDamaged;
        }

        private static PlayerProgress Attacker(ulong attackerId)
        {
            var net = NetworkManager.Singleton;
            if (net == null || attackerId == ulong.MaxValue || !net.SpawnManager.SpawnedObjects.TryGetValue(attackerId, out var obj)) return null;
            return obj.TryGetComponent<PlayerProgress>(out var p) ? p : null;
        }

        private static float OutgoingMultiplier(Health target, ulong attackerId)
        {
            if (target.Team != Team.Enemies) return 1f;
            var p = Attacker(attackerId);
            if (p == null) return 1f;
            if (MythicRelics.Splitting) return World.DungeonDirector.InRitualWard(target.transform.position) ? RitualWardShare : 1f;
            float m = Classes.Combos.ServerMultiplier(target, p) * Edges.OutgoingMultiplier(target, p);
            if (p.Wears(GearId.HuntersTooth) && target.TryGetComponent<EnemyBrain>(out var brain) && (brain.Elite.Value || brain is BossBrain || brain.IsChampion))
            {
                m *= 1.15f;

                if (p.ToothMarked.Add(target.NetworkObjectId)) target.ServerMark(4f);
            }

            float banner = 0f;
            foreach (var pl in Player.PlayerLife.All)
            {
                if (pl == null || !pl.TryGetComponent<PlayerProgress>(out var bp) || !bp.HasRelic(Relic.BannerOfTheFallen)) continue;
                bool band = Relics.Has(bp, Relics.Synergy.WarBand);
                float reach = band ? 12f : 8f;
                if ((pl.transform.position - p.transform.position).sqrMagnitude < reach * reach)
                    banner = Mathf.Max(banner, bp.RelicPower(Relic.BannerOfTheFallen) * (band ? 1.5f : 1f));
            }
            if (banner > 0f) m *= 1f + 0.08f * banner;

            if (!Health.InTick && p.ServerConsumeDodgeStrike()) m *= 1.6f;
            if (!Health.InTick && p.ServerConsumePerfectStrike()) m *= PlayerProgress.PerfectStrikeMultiplier;
            if (p.Blessed(Blessing.Wrath)) m *= 1.15f;
            if (p.HasRelic(Relic.ExecutionersCoin) && target.Fraction < (Relics.Has(p, Relics.Synergy.Reaper) ? 0.45f : 0.3f))
            {
                m *= 1f + 0.5f * p.RelicPower(Relic.ExecutionersCoin);
                p.ServerRelicFired(Relic.ExecutionersCoin);
            }
            if (p.HasRelic(Relic.WintersTooth) && target.Chilled.Value)
            {
                m *= 1f + 0.25f * p.RelicPower(Relic.WintersTooth) + (Relics.Has(p, Relics.Synergy.DeepWinter) ? 0.25f : 0f);
                p.ServerRelicFired(Relic.WintersTooth);
            }
            if (p.HasRelic(Relic.HoundsCollar) && target.Fraction > Relics.HoundAbove)
            {
                m *= 1f + Relics.HoundDamage * p.RelicPower(Relic.HoundsCollar);
                p.ServerRelicFired(Relic.HoundsCollar);
            }
            if (p.HasRelic(Relic.DuelistsRibbon) && Isolated(target))
            {
                m *= 1f + Relics.DuelistDamage * p.RelicPower(Relic.DuelistsRibbon);
                p.ServerRelicFired(Relic.DuelistsRibbon);
            }
            if (p.HasRelic(Relic.MisersTooth)) m *= 1f + MiserBonus(p);
            if (!Health.InTick && p.HasRelic(Relic.QuickdrawTassel) && p.ServerConsumeSwapStrike())
            {
                m *= 1f + RelicProcs.SwapBonus * p.RelicPower(Relic.QuickdrawTassel);
                p.RelicBurstFxRpc((byte)Relic.QuickdrawTassel, target.Center, 1f);
                p.ServerRelicFired(Relic.QuickdrawTassel);
            }
            if (p.HasRelic(Relic.HangmansHook) && RelicProcs.HoldsPlayer(target))
            {
                m *= 1f + RelicProcs.HookBonus * p.RelicPower(Relic.HangmansHook);
                if (p.ServerRelicFired(Relic.HangmansHook)) p.RelicBurstFxRpc((byte)Relic.HangmansHook, target.Center, 1.2f);
            }
            if (p.HasRelic(Relic.RegicidePin) && target.TryGetComponent<EnemyBrain>(out var core) && core.IsCore)
            {
                m *= 1f + RelicProcs.CoreBonus * p.RelicPower(Relic.RegicidePin);
                if (p.ServerRelicFired(Relic.RegicidePin)) p.RelicBurstFxRpc((byte)Relic.RegicidePin, target.Center, 1.4f);
            }
            m *= Player.Ultimates.OutgoingMultiplier(p) * MythicRelics.Outgoing(target, p);
            if (p.TryGetComponent<Player.Emotes>(out var em) && em.Brothers) m *= 1.1f;
            if (Player.Teamwork.InLastStand(p.GetComponent<Player.PlayerLife>())) m *= Player.Teamwork.LastStandDamage;
            if (p.TryGetComponent<Player.PlayerDebuffs>(out var curse))
            {
                m *= curse.DamageMultiplier;
                if (curse.Rooted && p.HasRelic(Relic.RootbreakerCharm))
                {
                    m *= 1f + 0.5f * p.RelicPower(Relic.RootbreakerCharm);
                    p.ServerRelicFired(Relic.RootbreakerCharm);
                }
            }

            if (!World.DungeonDirector.TestMode && Random.value < CritChance(p))
            {
                m *= p.HasRelic(Relic.WhettedFang) ? 2f + 0.25f * p.RelicTier(Relic.WhettedFang) : 1.75f;
                p.ServerRelicFired(Relic.WhettedFang);

                if (Relics.Has(p, Relics.Synergy.ColdSteel) && target.ServerConsumeChill())
                {
                    m *= 1.4f;
                    Classes.Combos.Popup(target, Classes.ComboKind.Shatter, p);
                }
                else if (p.HasRelic(Relic.FrostCharm))
                {
                    target.ServerChill(3f);
                    p.ServerRelicFired(Relic.FrostCharm);
                }
                p.CritFxRpc(target.Center + Vector3.up * 0.4f);
            }
            if (World.DungeonDirector.InRitualWard(target.transform.position)) m *= RitualWardShare;
            return m;
        }

        public static float MiserBonus(PlayerProgress p) => Mathf.Min(Relics.MiserMax, p.Gold.Value / Relics.MiserPerGold * 0.01f) * p.RelicPower(Relic.MisersTooth);

        public static bool Isolated(Health target)
        {
            foreach (var h in Health.All)
                if (h != null && h != target && h.Team == Team.Enemies && h.IsAlive && (h.transform.position - target.transform.position).sqrMagnitude < Relics.DuelistGap * Relics.DuelistGap) return false;
            return true;
        }

        public static float CritChance(PlayerProgress p) => 0.05f + p.BuildCritBonus + p.Value(Core.StatType.DEX) / 650f
            + (p.WeaponLevel.Value >= World.Anvil.MasterworkLevel ? World.Anvil.MasterworkCrit : 0f)
            + 0.1f * p.RelicPower(Relic.WhettedFang) + 0.05f * p.RelicPower(Relic.FrostCharm);

        public static void ResetRun() { batonHits.Clear(); phylacteryHits.Clear(); }

        private static readonly System.Collections.Generic.Dictionary<ulong, int> batonHits = new System.Collections.Generic.Dictionary<ulong, int>();
        private static bool boneBursting;
        private static readonly System.Collections.Generic.Dictionary<ulong, int> phylacteryHits = new System.Collections.Generic.Dictionary<ulong, int>();

        private static void OnServerAnyDamaged(Health target, float dealt, ulong attackerId)
        {
            if (target.Team != Team.Enemies) return;
            var p = Attacker(attackerId);
            if (p == null) return;
            if (target.IsAlive)
            {
                if (p.Wears(GearId.WitchboneFetish) && p.ServerConsumeFetish()) target.ServerMark(4f);

                if (p.Wears(GearId.ChoirmastersBaton))
                {
                    batonHits.TryGetValue(attackerId, out int b);
                    if (++b >= 10)
                    {
                        b = 0;
                        foreach (var pl in Player.PlayerLife.All)
                            if (pl != null && !pl.Downed.Value && (pl.transform.position - p.transform.position).sqrMagnitude < 64f)
                                pl.Health.HealedBy(p.NetworkObjectId).ServerHeal(pl.Health.Max.Value * 0.05f);
                        p.BatonFxRpc();
                    }
                    batonHits[attackerId] = b;
                }

                if (p.Wears(GearId.LichPhylactery))
                {
                    phylacteryHits.TryGetValue(attackerId, out int n);
                    if (++n >= 4) { n = 0; target.ServerChill(3f); }
                    phylacteryHits[attackerId] = n;
                }
                return;
            }
            if (p.HasEdge(Edge.Momentum)) p.ServerMomentumUntil = Time.time + Edges.MomentumSeconds;
            if (p.HasEdge(Edge.Lifeblood)) p.GetComponent<Health>().HealedBy(p.NetworkObjectId).ServerHeal(p.GetComponent<Health>().Max.Value * Edges.LifebloodHeal);
            if (p.Wears(GearId.CrackedHourglass)) p.ShaveCooldownsRpc(1f);
            if (p.Wears(GearId.Bloodstone)) p.GetComponent<Health>().HealedBy(p.NetworkObjectId).ServerHeal(p.GetComponent<Health>().Max.Value * 0.04f);
            if (p.Wears(GearId.CardinalVestments)) p.ServerJudgement(target.transform.position);

            if (p.Wears(GearId.MarrowgutsRib) && !boneBursting)
            {
                boneBursting = true;
                var at = target.transform.position;
                foreach (var foe in CombatQuery.Circle(at, 3f, Team.Enemies))
                    if (foe != target) foe.Tag("GearEffects").ServerDamage(22f * p.AttackMultiplier, at, p.NetworkObjectId);
                boneBursting = false;
                p.BoneBurstFxRpc(at);
            }

            if (p.HasRelic(Relic.CinderCrown) && !CinderCrown.Ticking) CinderCrown.ServerDrop(p, target.transform.position);
            if (p.Wears(GearId.EmberLocket) && Random.value < 0.3f && World.DungeonDirector.Instance != null)
                World.DungeonDirector.Instance.ServerDropEmbers(target.transform.position, 2);
        }
    }
}
