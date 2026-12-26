using System.Collections;
using System.Collections.Generic;
using Deepbound.Classes;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Loot;
using Deepbound.Player;
using Deepbound.Progression;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private const float AuditFoeHealth = 1e4f;

        private static string Pct(float part, float whole) => (part / whole * 100f).ToString("F0") + "%";

        private IEnumerator RelicAuditChecks(NetworkPlayer local, DungeonDirector dd)
        {
            var p = local.GetComponent<PlayerProgress>();
            var hp = local.GetComponent<Health>();
            var life = local.GetComponent<PlayerLife>();
            if (life.Downed.Value) { life.ServerRevive(1f); yield return null; }
            void Clear() { foreach (var r in Relics.All) p.ServerDebugRemoveRelic(r); }
            var home = local.transform.position;
            var fwd = OpenLane(home, local.transform.forward, 14f);
            var side = Vector3.Cross(Vector3.up, fwd).normalized;
            var spawned = new List<EnemyBrain>();
            EnemyBrain Foe(Vector3 at, bool calm)
            {
                var b = dd.ServerDebugSpawn("skeleton", at, false, calm);
                if (b == null) return null;
                b.GetComponent<Health>().ServerSetMax(AuditFoeHealth, true);
                spawned.Add(b);
                return b;
            }

            Clear();
            var thorny = Foe(home + fwd * 2f, true);
            if (thorny == null) Log("martyr thorns no loop", "no foe spawned", false);
            else
            {
                var thornyHealth = thorny.GetComponent<Health>();
                p.ServerAddRelic(Relic.MartyrsThorns);
                p.ServerAddRelic(Relic.HourglassOfRuin);
                hp.ServerHeal(1e6f);
                int hurts = 0;
                System.Action<Health, float, ulong> count = (t, dealt, by) => { if (t == hp && dealt > 0f) hurts++; };
                System.Action<Health, float, ulong> reflect = (t, dealt, by) => { if (t == thornyHealth && dealt > 0f && by == local.NetworkObjectId) hp.ServerDamage(dealt * 0.2f, thorny.transform.position); };
                Health.ServerAnyDamaged += count;
                Health.ServerAnyDamaged += reflect;
                float before = thornyHealth.Current.Value;
                hp.ServerDamage(20f, thorny.transform.position, thorny.NetworkObjectId);
                Health.ServerAnyDamaged -= count;
                Health.ServerAnyDamaged -= reflect;
                float struck = before - thornyHealth.Current.Value;
                Clear();
                if (life.Downed.Value) life.ServerRevive(1f);
                hp.ServerHeal(1e6f);
                Log("martyr thorns no loop", "player hurt " + hurts + " times, reflecting foe took " + struck.ToString("F0"), hurts >= 1 && hurts <= 2 && struck > 0f);
                if (thorny.IsSpawned) thorny.NetworkObject.Despawn();
                spawned.Remove(thorny);
            }
            yield return null;

            Clear();
            var calm = Foe(home + fwd * 3f, true);
            var near = Foe(home + fwd * 6f, false);
            var neighbour = Foe(home + fwd * 6f + side * 1.5f, true);
            if (near == null || neighbour == null || calm == null) Log("relic procs indirect", "no foes spawned", false);
            else
            {
                yield return new WaitForSeconds(0.2f);
                var eye = local.transform.position + Vector3.up * 1.6f;
                var wispPick = MythicRelics.WispTarget(local.transform.position, eye);
                bool sighted = calm.HasTarget || (wispPick != calm.GetComponent<Health>() && wispPick != neighbour.GetComponent<Health>());

                p.ServerAddRelic(Relic.WispLantern);
                p.ServerAddRelic(Relic.DominoSkull);
                p.ServerAddRelic(Relic.MartyrsThorns);
                p.PerfectStrikeUntil = Time.time + PlayerProgress.PerfectStrikeSeconds;
                var direct = new List<string>();
                System.Action<Health, float, ulong> watch = (t, dealt, by) =>
                {
                    if (by == local.NetworkObjectId && t.Team == Team.Enemies && !Health.InTick) direct.Add(Health.InTagName);
                };
                Health.ServerAnyDamaged += watch;
                MythicRelics.ServerWisp(p);
                hp.ServerDamage(10f, near.transform.position);
                near.GetComponent<Health>().Ticking().ServerDamage(1e6f, near.transform.position, local.NetworkObjectId);
                Health.ServerAnyDamaged -= watch;
                bool strikeKept = p.ServerConsumePerfectStrike();
                float neighbourLost = AuditFoeHealth - neighbour.GetComponent<Health>().Current.Value;
                Clear();
                if (life.Downed.Value) life.ServerRevive(1f);
                hp.ServerHeal(1e6f);
                Log("relic procs indirect", "direct hits from procs [" + string.Join(", ", direct) + "], perfect strike kept " + strikeKept + ", domino hit the neighbour " + neighbourLost.ToString("F0") + ", wisp skips the unaware " + sighted,
                    direct.Count == 0 && strikeKept && neighbourLost > 0f && sighted);
            }
            foreach (var b in spawned) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
            spawned.Clear();
            yield return null;

            if (life.Downed.Value) { life.ServerRevive(1f); yield return null; }
            life.ServerDebugInvulnerable(8f);
            float max = hp.Max.Value;
            hp.Shield.Value = 0f;
            hp.ServerShield(max * 0.5f, 2f);
            hp.ServerShield(max * 0.1f, 0.5f);
            yield return new WaitForSeconds(1f);
            float strongHeld = hp.Shield.Value;
            yield return new WaitForSeconds(1.5f);
            float strongGone = hp.Shield.Value;

            hp.ServerShield(max * 0.5f, 0.5f);
            hp.ServerShield(max * 0.1f, 2f);
            yield return new WaitForSeconds(1f);
            float weakAfter = hp.Shield.Value;
            yield return new WaitForSeconds(1.5f);
            float weakGone = hp.Shield.Value;

            hp.ServerShield(max * 0.3f, 2f);
            hp.ServerShield(max * 0.5f, 0.5f);
            hp.Unavoidable().ServerDamage(max * 0.4f, hp.transform.position);
            float drained = hp.Shield.Value;
            yield return new WaitForSeconds(1f);
            float drainedAfter = hp.Shield.Value;
            hp.Shield.Value = 0f;
            life.ServerDebugInvulnerable(0f);
            bool strongOk = strongHeld >= max * 0.49f && strongGone <= 0f;
            bool weakOk = Mathf.Abs(weakAfter - max * 0.1f) < 0.5f && weakGone <= 0f;
            bool drainOk = drained > 0f && drained < max * 0.3f && drainedAfter > 0f && drainedAfter <= drained + 0.01f;
            Log("shield layers", "a weaker shorter shield leaves a stronger one " + Pct(strongHeld, max) + " at 1 s, " + Pct(strongGone, max) + " at 2.5 s " + strongOk
                + "; a weaker longer one takes over at " + Pct(weakAfter, max) + ", gone " + Pct(weakGone, max) + " " + weakOk
                + "; after a hit drains the strong one to " + Pct(drained, max) + " the 30% one holds " + Pct(drainedAfter, max) + " " + drainOk,
                strongOk && weakOk && drainOk);

            var pouch = local.GetComponent<Flasks>();
            Clear();
            p.ServerAddRelic(Relic.WellspringCup);
            pouch.ServerAdd(Flasks.Kind.Health, 1);
            pouch.ServerDebugDrink(Flasks.Kind.Health);
            yield return new WaitForSeconds(0.2f);
            bool cupPulse = p.RelicPulse(Relic.WellspringCup) > 0f;
            int filled = RelicProcs.PotionMana(p);
            Clear();
            Log("wellspring potion", "a Health Potion fires the cup " + cupPulse + ", mana restored to " + filled + " player(s)", cupPulse && filled >= 1);

            byte q0 = p.RankQ.Value, e0 = p.RankE.Value, u0 = p.UltRank.Value;
            int s0 = p.Sigils.Value;
            p.RankQ.Value = p.RankE.Value = (byte)AbilityRanks.MaxRank;
            p.UltRank.Value = 1;
            p.Sigils.Value = 1;
            bool blocked = !p.CanMeltSigil;
            p.UltRank.Value = (byte)UltimateRanks.MaxRank;
            bool allowed = p.CanMeltSigil;
            int wealth = p.SigilWealth - p.RankQ.Value - p.RankE.Value - p.Sigils.Value;
            p.RankQ.Value = q0; p.RankE.Value = e0; p.UltRank.Value = u0; p.Sigils.Value = s0;
            int spent = UltimateRanks.SigilCost(1) + UltimateRanks.SigilCost(2);
            Log("sigil melt waits for ultimate", "melt blocked below ultimate rank " + UltimateRanks.MaxRank + " " + blocked + ", allowed at it " + allowed + ", ultimate sigils counted " + wealth + "/" + spent,
                blocked && allowed && wealth == spent);

            Clear();
            p.ServerAddRelic(Relic.HourglassOfRuin);
            p.ServerAddRelic(Relic.HeartOfTheDeep);
            bool melted = p.ServerMeltRelic(out var gone, out _, out _);
            bool kept = p.HasRelic(Relic.HourglassOfRuin);
            Clear();
            p.ServerAddRelic(Relic.HourglassOfRuin);
            bool lone = !p.ServerMeltRelic(out _, out _, out _) && p.HasRelic(Relic.HourglassOfRuin);
            Clear();
            Log("crucible spares mythics", "melted " + Relics.Name(gone) + " " + melted + ", Hourglass kept " + kept + ", a lone mythic refused " + lone, melted && kept && gone == Relic.HeartOfTheDeep && lone);

            var mage = local.GetComponent<MageKit>();
            var target = Foe(home + fwd * 6f, true);
            if (mage == null || target == null) Log("brimming cast", "no mage kit or foe", false);
            else
            {
                yield return new WaitForSeconds(0.2f);
                var th = target.GetComponent<Health>();
                AbilityKit.Stun(th, 8f);
                var spot = target.transform.position;
                float gap = Mathf.Abs(Art.Vfx.Settle(spot).y - spot.y), reach = Vector3.Distance(spot, local.transform.position);
                float landWait = MageKit.MeteorDelay + 1.4f;
                float h0 = th.Current.Value;
                mage.ServerMeteor(spot, false);
                yield return new WaitForSeconds(landWait);
                float h1 = th.Current.Value;
                mage.ServerMeteor(spot, true);
                yield return new WaitForSeconds(landWait);
                float plainLost = h0 - h1, brimLost = h1 - th.Current.Value;
                Log("brimming cast", "same stunned foe: plain meteor " + plainLost.ToString("F0") + ", brimmed " + brimLost.ToString("F0") + " (foe " + reach.ToString("F1") + " m away, landing height gap " + gap.ToString("F1") + " m)",
                    plainLost > 0f && brimLost > plainLost * 1.1f);
            }
            foreach (var b in spawned) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
            hp.ServerHeal(1e6f);
        }
    }
}
