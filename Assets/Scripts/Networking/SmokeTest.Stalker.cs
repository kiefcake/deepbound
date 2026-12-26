using System.Collections;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Player;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private static string StalkerApproach(StalkerBrain s, float closest, float lane, PlayerDebuffs deb)
        {
            var agent = s.GetComponent<UnityEngine.AI.NavMeshAgent>();
            return "closest " + closest.ToString("F1") + " m of reach " + s.GrabReach.ToString("F1") + ", lane " + lane.ToString("F1") + " m, path " + (agent != null ? agent.pathStatus.ToString() : "none") + ", lunges " + s.Lunges + ", target " + (s.Prey != null) + ", seized already " + deb.Seized;
        }

        private IEnumerator StalkerChecks(NetworkPlayer local, DungeonDirector dd)
        {
            var home = local.transform.position;
            var fwd = OpenLane(home, local.transform.forward, 18f);
            var life = local.GetComponent<PlayerLife>();
            var deb = local.GetComponent<PlayerDebuffs>();
            EnemyBrain.SeizeInTests = true;
            EnemyBrain.ForceIsolated = life.Health;
            life.Health.ServerHeal(1e6f);
            var spawnAt = LanePoint(home, fwd, 12f, out float lane);

            var hunter = dd.ServerDebugStalker(spawnAt);
            if (hunter == null) Log("stalker hunts", "no stalker", false);
            else
            {
                bool seized = false;
                float closest = float.MaxValue;
                for (float t = 0f; t < 16f && !seized; t += 0.1f)
                {
                    life.Health.ServerHeal(1e6f);
                    yield return new WaitForSeconds(0.1f);
                    seized = hunter.Seizing;
                    closest = Mathf.Min(closest, Vector3.Distance(Flat3(hunter.transform.position), Flat3(local.transform.position)));
                }
                string approach = StalkerApproach(hunter, closest, lane, deb);
                bool preyed = hunter.Prey == life.Health;
                bool held = deb.Seized && deb.Dragged;
                var hunterHealth = hunter.GetComponent<Health>();
                for (int h = 0; h < 3; h++) hunterHealth.ServerDamage(1f, hunter.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(0.2f);
                bool freed = !deb.Seized && !hunter.Seizing;
                Log("stalker hunts", "targets the isolated player " + preyed + ", seized and dragged " + (seized && held) + ", hits freed " + freed + " (seizures " + hunter.Seizures + ", " + approach + ")", preyed && seized && held && freed);
                if (hunter.IsSpawned) hunter.NetworkObject.Despawn();
                local.RescueRpc(home);
                life.Health.ServerHeal(1e6f);
                yield return new WaitForSeconds(0.3f);
            }

            var lunger = dd.ServerDebugStalker(spawnAt);
            if (lunger == null) Log("stalker grab tell", "no stalker", false);
            else
            {
                bool told = false, heldEarly = false;
                float closest = float.MaxValue;
                for (float t = 0f; t < 16f && !lunger.WindingGrab; t += 0.05f)
                {
                    life.Health.ServerHeal(1e6f);
                    yield return new WaitForSeconds(0.05f);
                    heldEarly |= lunger.Seizing;
                    closest = Mathf.Min(closest, Vector3.Distance(Flat3(lunger.transform.position), Flat3(local.transform.position)));
                }
                string approach = StalkerApproach(lunger, closest, lane, deb);
                told = lunger.WindingGrab && !lunger.Seizing && !heldEarly;
                int whiffs0 = lunger.Whiffs;
                life.ServerDebugInvulnerable(StalkerBrain.GrabWindup + 0.3f);
                yield return new WaitForSeconds(StalkerBrain.GrabWindup + 0.2f);
                bool dodged = lunger.Whiffs == whiffs0 + 1 && !deb.Seized;

                bool caught = false;
                for (float t = 0f; t < 16f && !caught; t += 0.1f)
                {
                    life.Health.ServerHeal(1e6f);
                    yield return new WaitForSeconds(0.1f);
                    caught = lunger.Seizing && deb.Seized;
                }
                bool warned = false, heldThrough = false;
                int mauls0 = lunger.Mauls;
                if (caught)
                {
                    life.Health.Shield.Value = 0f;
                    life.ServerDebugInvulnerable(0f);
                    lunger.ServerDebugBeginMaul();
                    warned = lunger.Mauling && deb.Seized && lunger.Mauls == mauls0;
                    yield return new WaitForSeconds(StalkerBrain.MaulWindup * 0.5f);
                    heldThrough = lunger.Mauling && deb.Seized && lunger.Mauls == mauls0;
                    yield return new WaitForSeconds(StalkerBrain.MaulWindup * 0.5f + 0.3f);
                }
                bool mauled = lunger.Mauls == mauls0 + 1 && lunger.LastMaul > 0f && !deb.Seized;
                Log("stalker grab tell", "winds up before it seizes " + told + " (" + approach + "), a dodge makes it whiff " + dodged + " (whiffs " + lunger.Whiffs + "), caught on a later lunge " + caught
                    + ", rears up before the maul " + (warned && heldThrough) + ", the maul lands " + mauled + " (" + lunger.LastMaul.ToString("F0") + ", mauls " + (lunger.Mauls - mauls0) + ", still held " + deb.Seized + ", shield " + life.Health.Shield.Value.ToString("F0") + ", hp " + life.Health.Current.Value.ToString("F0") + ")",
                    told && dodged && caught && warned && heldThrough && mauled);
                if (lunger.IsSpawned) lunger.NetworkObject.Despawn();
                local.RescueRpc(home);
                life.Health.ServerHeal(1e6f);
                yield return new WaitForSeconds(0.3f);
            }

            var wounded = dd.ServerDebugStalker(spawnAt);
            if (wounded == null) Log("stalker retreats", "no stalker", false);
            else
            {
                yield return new WaitForSeconds(0.3f);
                var woundedHealth = wounded.GetComponent<Health>();
                float step = woundedHealth.Max.Value * 0.08f + woundedHealth.Defense;
                for (int h = 0; h < 8 && !wounded.Retreating && woundedHealth.IsAlive; h++)
                {
                    woundedHealth.ServerDamage(step, wounded.transform.position, local.NetworkObjectId);
                    yield return new WaitForSeconds(0.1f);
                }
                bool retreating = wounded.Retreating && woundedHealth.IsAlive;
                float before = woundedHealth.Fraction;
                for (float t = 0f; t < 16f && wounded != null && wounded.IsSpawned; t += 0.1f)
                {
                    life.Health.ServerHeal(1e6f);
                    before = woundedHealth.Fraction;
                    yield return new WaitForSeconds(0.1f);
                }
                bool gone = wounded == null || !wounded.IsSpawned;
                bool kept = Mathf.Abs(dd.StalkerFraction - before) < 0.03f && dd.StalkerFraction < 0.85f;
                bool later = dd.StalkerNextAt > Time.time + DungeonDirector.StalkerReturnMin - 5f;
                var back = dd.ServerDebugStalker(spawnAt);
                yield return new WaitForSeconds(0.3f);
                bool returned = back != null && Mathf.Abs(back.GetComponent<Health>().Fraction - dd.StalkerFraction) < 0.03f;
                Log("stalker retreats", "retreats after " + (StalkerBrain.RetreatShare * 100f).ToString("F0") + "% damage " + retreating + ", withdrawn " + gone + ", keeps its wounds " + kept + " (" + before.ToString("F2") + " -> " + dd.StalkerFraction.ToString("F2") + "), returns later " + later + ", back at the same health " + returned,
                    retreating && gone && kept && later && returned);
                if (back != null && back.IsSpawned) back.NetworkObject.Despawn();
                local.RescueRpc(home);
            }
            EnemyBrain.ForceIsolated = null;
            life.Health.ServerHeal(1e6f);
        }
    }
}
