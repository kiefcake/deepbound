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
        private IEnumerator StalkerChecks(NetworkPlayer local, DungeonDirector dd)
        {
            var home = local.transform.position;
            var fwd = OpenLane(home, local.transform.forward, 18f);
            var life = local.GetComponent<PlayerLife>();
            var deb = local.GetComponent<PlayerDebuffs>();
            EnemyBrain.SeizeInTests = true;
            EnemyBrain.ForceIsolated = life.Health;
            life.Health.ServerHeal(1e6f);

            var hunter = dd.ServerDebugStalker(home + fwd * 12f);
            if (hunter == null) Log("stalker hunts", "no stalker", false);
            else
            {
                bool seized = false;
                for (float t = 0f; t < 16f && !seized; t += 0.1f)
                {
                    life.Health.ServerHeal(1e6f);
                    yield return new WaitForSeconds(0.1f);
                    seized = hunter.Seizing;
                }
                bool preyed = hunter.Prey == life.Health;
                bool held = deb.Seized && deb.Dragged;
                var hunterHealth = hunter.GetComponent<Health>();
                for (int h = 0; h < 3; h++) hunterHealth.ServerDamage(1f, hunter.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(0.2f);
                bool freed = !deb.Seized && !hunter.Seizing;
                Log("stalker hunts", "targets the isolated player " + preyed + ", seized and dragged " + (seized && held) + ", hits freed " + freed + " (seizures " + hunter.Seizures + ")", preyed && seized && held && freed);
                if (hunter.IsSpawned) hunter.NetworkObject.Despawn();
                local.RescueRpc(home);
                life.Health.ServerHeal(1e6f);
                yield return new WaitForSeconds(0.3f);
            }

            var wounded = dd.ServerDebugStalker(home + fwd * 12f);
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
                var back = dd.ServerDebugStalker(home + fwd * 12f);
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
