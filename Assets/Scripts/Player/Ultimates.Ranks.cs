using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Classes;
using Deepbound.Combat;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;
using Fx = Deepbound.Progression.PlayerProgress.FxKind;
using R = Deepbound.Art.UltRankFx.Kind;

namespace Deepbound.Player
{
    public partial class Ultimates
    {
        public const float SecondWindHeal = 0.3f, ChargeRadius = 7f, LastStandHealth = 0.4f, MartyrDamage = 70f;
        public const float AshSeconds = 4f, AshTick = 0.5f, AshDamage = 7f, GlacialFreeze = 1.5f, RekindleCharge = 12f;
        public const float NoonScale = 1.5f, SearingBurn = 3f, AscensionShield = 0.25f, JudgementDamage = 45f;
        public const float FlurryShare = 0.4f, FanRadius = 4f, ExecuteBelow = 0.4f, ChainReach = 10f, ChainShare = 0.6f;
        public const float VenomDps = 10f, VenomSeconds = 5f, RendMark = 6f, ThirdWyrmDelay = 0.6f;
        public const float ChoirReach = 10f, ChoirSeconds = 10f, RaptureReach = 8f, AmenEcho = 1f, PenanceHeal = 0.2f;
        public const float PandemicReach = 10f, QuarantineStun = 2.5f, GraveRadius = 6f, GraveSeconds = 6f, GiftShield = 0.2f;
        public const float MaidenDps = 14f, GuiltReach = 9f, SentenceDelay = 2.5f, HangmanMark = 8f;

        private float RankAtt => progress.AttackMultiplier;

        [Rpc(SendTo.ClientsAndHost)]
        private void RankFxRpc(R kind, Vector3 a, Vector3 b, float r) => UltRankFx.Play(kind, a, b, r);

        [Rpc(SendTo.ClientsAndHost)]
        private void RendFxRpc(ulong id, Vector3 at)
        {
            if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var obj)) UltRankFx.Rending(obj.transform, at);
        }

        private void Fx1(R kind, Vector3 a, float r = 0f) => RankFxRpc(kind, a, a, r);

        private void ServerKnightRanks(Vector3 at)
        {
            if (progress.UltA(1))
                foreach (var ally in CombatQuery.Circle(at, BannerRadius, Team.Players))
                {
                    ally.HealedBy(NetworkObjectId).ServerHeal(ally.Max.Value * SecondWindHeal);
                    Fx1(R.SecondWind, ally.transform.position);
                }
            if (progress.UltB(1))
            {
                foreach (var foe in CombatQuery.Circle(at, ChargeRadius, Team.Enemies))
                {
                    var away = foe.transform.position - at; away.y = 0f;
                    if (!AbilityKit.IsBoss(foe)) AbilityKit.Push(foe, away.normalized * 9f + Vector3.up * 2f);
                    AbilityKit.Stun(foe, 1f);
                }
                Fx1(R.WarlordsCharge, at, ChargeRadius);
            }
            if (progress.UltA(2))
                foreach (var pl in PlayerLife.All)
                    if (pl != null && pl.Downed.Value && !pl.Soul.Value && Flat(pl.transform.position - at) <= BannerRadius) { pl.ServerRevive(LastStandHealth); Fx1(R.LastStand, pl.transform.position); }
            if (progress.UltB(2))
                AbilityKit.Later(this, BannerSeconds, () =>
                {
                    AbilityKit.Blast(at, BannerRadius, MartyrDamage * RankAtt, NetworkObjectId, "Martyr's Pole", h => AbilityKit.Stun(h, 1.5f));
                    Fx1(R.MartyrsPole, at, BannerRadius);
                });
        }

        private void ServerMageCrater(Vector3 at)
        {
            if (progress.UltA(1))
            {
                progress.AbilityCircleRpc(at, MageKit.MeteorRadius * 0.8f, AshSeconds, Fx.Fire);
                AbilityKit.Repeat(this, AshSeconds, AshTick, () =>
                {
                    foreach (var foe in CombatQuery.Circle(at, MageKit.MeteorRadius * 0.8f, Team.Enemies))
                        foe.Tag("Ashfall").Ticking().ServerDamage(AshDamage * RankAtt, at, NetworkObjectId);
                });
            }
            if (progress.UltB(1)) Fx1(R.Glacial, at, MageKit.MeteorRadius);
        }

        private void ServerMageHit(Health foe)
        {
            if (progress.UltB(1) && foe.IsAlive)
            {
                foe.ServerChill(4f);
                AbilityKit.Stun(foe, GlacialFreeze);
            }
            if (progress.UltB(2) && !foe.IsAlive)
            {
                Charge.Value = Mathf.Min(ChargeMax, Charge.Value + RekindleCharge);
                RankFxRpc(R.Rekindle, foe.Center, transform.position + Vector3.up * 1.4f, 0f);
            }
        }

        private float DawnScale => progress.ClassId.Value == ClassId.Cleric && progress.UltA(1) ? NoonScale : 1f;

        private void ServerClericRanks(Vector3 at, float radius)
        {
            if (progress.UltA(1)) Fx1(R.HighNoon, at, radius);
            if (progress.UltB(1)) Fx1(R.SearingDawn, at, radius);
            if (progress.UltA(2))
                foreach (var ally in CombatQuery.Circle(at, radius, Team.Players))
                {
                    ally.ServerShield(ally.Max.Value * AscensionShield, 6f);
                    Fx1(R.Ascension, ally.transform.position);
                }
            if (progress.UltB(2))
                AbilityKit.Repeat(this, DawnSeconds, 1f, () =>
                {
                    Health best = null;
                    foreach (var foe in CombatQuery.Circle(at, radius, Team.Enemies))
                        if (foe.Team == Team.Enemies && foe.IsAlive && (best == null || foe.Current.Value > best.Current.Value)) best = foe;
                    if (best == null) return;
                    best.Tag("Judgement Day").ServerDamage(JudgementDamage * RankAtt, best.transform.position + Vector3.up * 4f, NetworkObjectId);
                    Fx1(R.Judgement, best.transform.position);
                });
        }

        private float RogueStrike(Health target, float damage)
        {
            if (progress.UltA(2) && target.Current.Value < target.Max.Value * ExecuteBelow)
            {
                damage *= 2f;
                Fx1(R.Execution, target.Center);
            }
            return damage;
        }

        private void ServerRogueRanks(Health target, float damage)
        {
            var at = target.transform.position;
            if (progress.UltA(1))
                for (int i = 1; i <= 2; i++)
                    AbilityKit.Later(this, 0.25f * i, () =>
                    {
                        if (target == null || !target.IsAlive) return;
                        target.Tag("Shadow Flurry").ServerDamage(damage * FlurryShare, target.transform.position - target.transform.forward, NetworkObjectId);
                        Fx1(R.Flurry, target.Center);
                    });
            if (progress.UltB(1))
            {
                foreach (var foe in CombatQuery.Circle(at, FanRadius, Team.Enemies))
                    if (foe != target) foe.Tag("Fan of Shadows").ServerDamage(damage * 0.5f, at, NetworkObjectId);
                Fx1(R.FanOfShadows, at, FanRadius);
            }
            if (progress.UltB(2) && !target.IsAlive) StartCoroutine(PhantomChain(target, damage));
        }

        private System.Collections.IEnumerator PhantomChain(Health from, float damage)
        {
            var skip = new HashSet<Health> { from };
            var at = from.transform.position;
            for (int i = 0; i < 2; i++)
            {
                yield return new WaitForSeconds(0.3f);
                var next = AbilityKit.Nearest(at, ChainReach, skip);
                if (next == null) yield break;
                skip.Add(next);
                RankFxRpc(R.PhantomChain, at + Vector3.up, next.Center, 0f);
                next.Tag("Phantom Chain").ServerDamage(RogueStrike(next, damage * ChainShare), at, NetworkObjectId);
                StrikeFxRpc(next.Center);
                if (next.IsAlive) yield break;
                at = next.transform.position;
            }
        }

        private void ServerWyrmBite(Health h, bool first)
        {
            if (progress.UltA(1))
            {
                AbilityKit.Bleed(this, h, VenomDps * RankAtt, VenomSeconds, NetworkObjectId, "Venom Wyrms");
                if (first) Fx1(R.Venom, h.Center);
            }
            if (progress.UltB(1) && first)
            {
                h.ServerMark(RendMark);
                RendFxRpc(h.NetworkObjectId, h.Center);
            }
        }

        private void ServerFlagellantRanks()
        {
            if (progress.UltA(1))
            {
                double until = NetworkManager.ServerTime.Time + ChoirSeconds;
                foreach (var p in PlayerLife.All)
                    if (p != null && !p.Downed.Value && Vector3.Distance(p.transform.position, transform.position) <= ChoirReach && p.TryGetComponent<PlayerProgress>(out var pp))
                    {
                        pp.BloodlustEnds.Value = System.Math.Max(pp.BloodlustEnds.Value, until);
                        Fx1(R.Choir, p.transform.position);
                    }
            }
            float crash = FlagellantKit.LitanySeconds;
            if (progress.UltB(1))
                AbilityKit.Later(this, crash - 0.35f, () =>
                {
                    foreach (var foe in CombatQuery.Circle(transform.position, RaptureReach, Team.Enemies))
                    {
                        if (AbilityKit.IsBoss(foe)) continue;
                        AbilityKit.PullTo(foe, transform.position, 1.1f);
                        RankFxRpc(R.Rapture, transform.position + Vector3.up * 1.2f, foe.Center, 0f);
                    }
                });
            if (progress.UltA(2))
                AbilityKit.Later(this, crash + AmenEcho, () =>
                {
                    if (!health.IsAlive) return;
                    float dmg = FlagellantKit.SwingDamage * FlagellantKit.AmenMultiplier * RankAtt;
                    AbilityKit.Blast(transform.position, FlagellantKit.AmenRadius * 1.5f, dmg, NetworkObjectId, "Double Amen", h => AbilityKit.Stun(h, FlagellantKit.AmenStun));
                    Fx1(R.DoubleAmen, transform.position, FlagellantKit.AmenRadius * 1.5f);
                });
            if (progress.UltB(2))
                AbilityKit.Later(this, crash, () =>
                {
                    foreach (var ally in CombatQuery.Circle(transform.position, ChoirReach, Team.Players))
                    {
                        ally.HealedBy(NetworkObjectId).ServerHeal(ally.Max.Value * PenanceHeal);
                        Fx1(R.Penance, ally.transform.position);
                    }
                });
        }

        private void ServerPlagueRanks(Health zero)
        {
            if (progress.UltB(2))
                foreach (var ally in CombatQuery.Circle(transform.position, PlagueDoctorKit.ZeroHealRadius, Team.Players))
                {
                    ally.ServerShield(ally.Max.Value * GiftShield, 8f);
                    Fx1(R.Gift, ally.transform.position);
                }
            if (zero == null) return;
            if (progress.UltA(1))
            {
                int spread = 0;
                foreach (var foe in CombatQuery.Circle(zero.transform.position, PandemicReach, Team.Enemies))
                {
                    if (foe == zero || !foe.IsAlive || spread >= 2) continue;
                    foe.ServerBlight(PlagueDoctorKit.ZeroSeconds, PlagueDoctorKit.BlightDps * RankAtt, NetworkObjectId);
                    foe.ServerFesterFull();
                    RankFxRpc(R.Pandemic, zero.Center, foe.Center, 0f);
                    spread++;
                }
            }
            if (progress.UltB(1))
            {
                AbilityKit.Stun(zero, QuarantineStun);
                Fx1(R.Quarantine, zero.transform.position);
            }
            if (progress.UltA(2)) StartCoroutine(MassGrave(zero));
        }

        private System.Collections.IEnumerator MassGrave(Health zero)
        {
            float end = Time.time + PlagueDoctorKit.ZeroSeconds;
            var at = zero.transform.position;
            while (Time.time < end && zero != null && zero.IsAlive)
            {
                at = zero.transform.position;
                yield return new WaitForSeconds(0.25f);
            }
            if (zero != null && zero.IsAlive) yield break;
            foreach (var foe in CombatQuery.Circle(at, GraveRadius, Team.Enemies))
            {
                foe.ServerBlight(GraveSeconds, PlagueDoctorKit.BlightDps * RankAtt, NetworkObjectId);
                foe.ServerFesterFull();
            }
            Fx1(R.MassGrave, at, GraveRadius);
        }

        private void ServerGaolerRanks(Vector3 at)
        {
            float delay = GaolerKit.OublietteDelay;
            if (progress.UltB(1))
                AbilityKit.Later(this, delay - 0.35f, () =>
                {
                    foreach (var foe in CombatQuery.Circle(at, GuiltReach, Team.Enemies))
                    {
                        if (AbilityKit.IsBoss(foe)) continue;
                        AbilityKit.PullTo(foe, at, 1.1f);
                        RankFxRpc(R.Guilt, at, foe.transform.position, 0f);
                    }
                });
            if (progress.UltA(1) || progress.UltB(2))
                AbilityKit.Later(this, delay + 0.05f, () =>
                {
                    if (progress.UltA(1)) Fx1(R.IronMaiden, at, GaolerKit.OublietteRadius);
                    foreach (var foe in CombatQuery.Circle(at, GaolerKit.OublietteRadius, Team.Enemies))
                    {
                        if (progress.UltA(1)) AbilityKit.Bleed(this, foe, MaidenDps * RankAtt, 5f, NetworkObjectId, "Iron Maiden");
                        if (progress.UltB(2))
                        {
                            foe.ServerMark(HangmanMark);
                            Fx1(R.Hangman, foe.transform.position);
                        }
                    }
                });
            if (progress.UltA(2) && TryGetComponent<GaolerKit>(out var gaoler))
                AbilityKit.Later(this, SentenceDelay, () => gaoler.ServerOubliette(at));
        }
    }
}
