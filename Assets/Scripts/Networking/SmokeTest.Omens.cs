using System.Collections;
using System.Linq;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Loot;
using Deepbound.Player;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private void CheckOmenChoices()
        {
            var omens = DungeonDirector.Omens;
            var o = Omen.None;
            int steps = 0;
            do { o = DungeonDirector.NextOmen(o); steps++; } while (o != Omen.None && steps < 10);
            bool described = omens.Where(x => x != Omen.None).All(x => DungeonDirector.OmenName(x) != "No Omen" && DungeonDirector.OmenText(x).Length > 0);
            bool distinct = omens.Select(DungeonDirector.OmenColor).Distinct().Count() == omens.Length;
            bool values = (byte)Omen.BloodMoon == 1 && (byte)Omen.Famine == 2 && (byte)Omen.GlassBones == 4 && (byte)Omen.Avarice == 7;
            Log("omen choices", omens.Length + " omens, the stone cycles back after " + steps + " turns, described " + described + ", colours distinct " + distinct + ", synced values kept " + values,
                omens.Length == 5 && steps == omens.Length && described && distinct && values);
        }

        private IEnumerator OmenFloorChecks(NetworkPlayer local)
        {
            var dd = DungeonDirector.Instance;
            var layout = DungeonDirector.Layout;
            var motor = local.GetComponent<FirstPersonMotor>();
            var life = local.GetComponent<PlayerLife>();
            var omen0 = dd.RunOmen;
            var spawn = layout.PlayerSpawnFor(local.OwnerClientId);
            motor.Teleport(spawn + Vector3.up * 0.1f, local.transform.rotation);
            yield return new WaitForSeconds(0.3f);
            yield return TakeOpenGround(local, "omens", 9f);
            var home = local.transform.position;
            var face = local.transform.rotation;
            var ahead = Flat3(face * Vector3.forward).normalized;
            if (ahead.sqrMagnitude < 0.5f) ahead = Vector3.forward;

            EnemyBrain Foe(Vector3 at) => dd.ServerDebugSpawn("skeleton", at, false, true);
            void Kill(EnemyBrain b) { if (b != null && !b.IsDead) b.GetComponent<Health>().ServerDamage(1e6f, local.transform.position, local.NetworkObjectId); }

            dd.ServerDebugOmen(Omen.BloodMoon);
            var first = Foe(home + ahead * 4f);
            yield return new WaitForSeconds(0.3f);
            var poolAt = first != null ? first.transform.position : home;
            Kill(first);
            yield return new WaitForSeconds(0.3f);
            int pools = dd.BloodPoolCount, shown = OmenWorld.PoolsShown;
            var purse = local.GetComponent<Progression.PlayerProgress>();
            int purse0 = purse.Gold.Value;
            motor.Teleport(poolAt + Vector3.up * 0.1f, face);
            yield return new WaitForSeconds(DungeonDirector.BloodDrainTime + 0.6f);
            int left = dd.BloodPoolCount, leftShown = OmenWorld.PoolsShown;
            int purse1 = purse.Gold.Value + FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Count(l => l.Kind.Value == LootKind.Gold && Vector3.Distance(l.transform.position, poolAt) < 3f);
            bool drained = left == 0 && leftShown == 0 && purse1 > purse0;

            motor.Teleport(home + Vector3.up * 0.1f, face);
            yield return new WaitForSeconds(0.2f);
            var second = Foe(home + ahead * 7f);
            yield return new WaitForSeconds(0.3f);
            var riseAt = second != null ? second.transform.position : home;
            Kill(second);
            yield return new WaitForSeconds(DungeonDirector.BloodRiseDelay + 0.6f);
            var risen = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).FirstOrDefault(b => !b.IsDead && Vector3.Distance(b.transform.position, riseAt) < 2.5f);
            Kill(risen);
            yield return new WaitForSeconds(0.3f);
            bool once = dd.BloodPoolCount == 0;
            Log("blood moon pools", "pool on a death " + pools + " (shown " + shown + "), drained underfoot " + drained + " (pools left " + left + ", shown " + leftShown + ", gold " + purse0 + " -> " + purse1 + "), left alone it rose " + (risen != null)
                + ", the risen leave no pool " + once + ", elites x" + DungeonDirector.OmenElites.ToString("F1"),
                pools == 1 && shown == 1 && drained && risen != null && once && DungeonDirector.OmenElites > 1f);

            dd.ServerDebugOmen(Omen.Famine);
            var hp = life.Health;
            hp.ServerSetFraction(0.9f);
            yield return new WaitForSeconds(DungeonDirector.FamineGrace + 1.5f);
            float starved = hp.Fraction;
            bool hungry = dd.IsStarving(local.OwnerClientId);
            float healed0 = hp.Current.Value;
            hp.ServerHeal(10f);
            float halved = hp.Current.Value - healed0;
            var meal = Foe(home + ahead * 3f);
            yield return new WaitForSeconds(0.3f);
            float fed0 = hp.Fraction;
            Kill(meal);
            yield return new WaitForSeconds(0.6f);
            float fed1 = hp.Fraction;
            bool sated = !dd.IsStarving(local.OwnerClientId);
            hp.ServerSetFraction(1f);
            Log("famine hunger", "after " + DungeonDirector.FamineGrace.ToString("F0") + " s without a kill: " + starved.ToString("F2") + " of 0.90, starving " + hungry + "; a 10 heal gave " + halved.ToString("F1")
                + "; a kill fed " + fed0.ToString("F2") + " -> " + fed1.ToString("F2") + ", sated " + sated + ", embers x" + DungeonDirector.OmenEmbers.ToString("F1"),
                starved < 0.9f && starved >= DungeonDirector.FamineFloor && hungry && halved > 4f && halved < 6f && fed1 - fed0 > DungeonDirector.FamineFeed * 0.8f && sated && DungeonDirector.OmenEmbers > 1f);

            dd.ServerDebugOmen(Omen.GlassBones);
            var glass = Foe(home + ahead * 4f);
            var neighbour = Foe(home + ahead * 4f + Vector3.Cross(Vector3.up, ahead) * 1.6f);
            yield return new WaitForSeconds(0.4f);
            var nh = neighbour != null ? neighbour.GetComponent<Health>() : null;
            float n0 = nh != null ? nh.Current.Value : 0f;
            Kill(glass);
            yield return new WaitForSeconds(DungeonDirector.ShardDelay + 0.4f);
            float n1 = nh != null ? nh.Current.Value : 0f;
            Log("glass bones shatter", "everyone hits x" + Health.OmenDamageScale.ToString("F1") + "; the neighbour took " + (n0 - n1).ToString("F0") + " of " + (nh != null ? nh.Max.Value.ToString("F0") : "?") + " from the shards, shards left " + dd.ShardsPending,
                Health.OmenDamageScale > 1f && nh != null && n1 < n0 && dd.ShardsPending == 0);
            Kill(neighbour);

            dd.ServerDebugOmen(Omen.Avarice);
            var hoards = dd.Hoards;
            var prog = local.GetComponent<Progression.PlayerProgress>();
            int gold0 = prog.Gold.Value;
            float tally0 = dd.TallyArriveAfter.Value;
            bool took = false;
            if (hoards.Count > 0)
            {
                motor.Teleport(hoards[0] + Vector3.up * 0.1f, face);
                yield return new WaitForSeconds(0.5f);
                took = dd.HoardTaken(0);
            }
            int gold1 = prog.Gold.Value;
            float tally1 = dd.TallyArriveAfter.Value;
            Log("avarice hoards", hoards.Count + " hoards, the first taken " + took + ", gold " + gold0 + " -> " + gold1 + ", the Tallyman due " + tally0.ToString("F0") + " -> " + tally1.ToString("F0") + " s, crowds x" + DungeonDirector.OmenCrowd.ToString("F2"),
                hoards.Count > 0 && took && gold1 > gold0 && tally1 < tally0 && DungeonDirector.OmenCrowd > 1f);

            dd.TallyArriveAfter.Value = tally0;
            dd.ServerDebugOmen(omen0);
            motor.Teleport(spawn + Vector3.up * 0.1f, face);
            yield return new WaitForSeconds(0.3f);
        }
    }
}
