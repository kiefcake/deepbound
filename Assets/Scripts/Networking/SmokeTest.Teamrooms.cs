using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Loot;
using Deepbound.Player;
using Deepbound.Progression;
using Deepbound.World;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private static Vector3 TeamFloor(Vector3 at) => UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 2f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : at;

        private static void TeamStun(List<EnemyBrain> foes)
        {
            if (foes == null) return;
            foreach (var b in foes) if (b != null && b.IsSpawned && !b.IsDead) b.ServerStun(30f);
        }

        private static void TeamClear(List<EnemyBrain> foes)
        {
            if (foes == null) return;
            foreach (var b in foes.ToList()) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
        }

        private IEnumerator TeamroomChecks(NetworkPlayer local, DungeonDirector dd, PlayerProgress prog)
        {
            var home = local.transform.position;
            var present = new HashSet<EnemyBrain>(EnemyBrain.All);
            var health = local.GetComponent<Health>();
            int players = Mathf.Max(1, NetworkManager.Singleton.ConnectedClientsIds.Count);

            {
                var dir = OpenLane(home, local.transform.forward, 18f);
                var foe = dd.ServerDebugSpawn("skeleton", TeamFloor(home + dir * 13f), false, true);
                var path = foe != null ? foe.transform.position : home + dir * 13f;
                var from = path - dir * 5f;
                var to = path + dir * 5f;
                var cart = dd.ServerDebugShrine(SideShrine.Kind.OreCart, from);
                cart.RollEnd.Value = to;
                if (foe != null) foe.ServerDebugHold(-dir, 10f);
                yield return new WaitForSeconds(0.3f);
                var fh = foe != null ? foe.GetComponent<Health>() : null;
                float before = fh != null ? fh.Current.Value : 0f;
                if (fh != null) cart.ServerDebugWatchRoll(fh);
                cart.ServerDebugUse(prog);
                yield return new WaitForSeconds(SideShrine.RollSeconds + 0.6f);
                bool crushed = fh != null && (!fh.IsAlive || fh.Current.Value < before);
                bool rolled = cart.RollStart.Value >= 0;
                Log("ore cart crush", "the cart rolled " + rolled + " and crushed the cartFoe in its path " + crushed + (crushed ? "" : " (" + cart.RollReport + ")"), rolled && crushed);
                if (foe != null && foe.IsSpawned) foe.NetworkObject.Despawn();
                cart.NetworkObject.Despawn();
            }

            {
                var fwd = OpenLane(home, local.transform.forward, 10f);
                var deck = TeamFloor(home + fwd * 5f);
                var winch = deck + fwd * DungeonLayout.LiftWinchBack;
                var alcove = deck + Vector3.down * DungeonLayout.LiftDrop;
                ClearBystanders(deck, 30f);
                var crank = dd.ServerDebugLift(winch, deck, alcove);
                var deckShrine = SideShrine.All.FirstOrDefault(s => s != null && s.Group.Value == 9990 && s.Type.Value == SideShrine.Kind.LiftDeck);
                local.RescueRpc(deck - fwd * 0.4f + Vector3.up * 0.15f);
                yield return new WaitForSeconds(0.5f);
                health.ServerSetFraction(1f);
                crank.ServerDebugUse(prog);
                yield return new WaitForSeconds(0.4f);
                bool turning = crank.Cranking && crank.CrankFraction > 0f;
                yield return new WaitForSeconds(SideShrine.WinchSeconds * 0.3f);
                var foes = dd.LiftFoes(9990);
                TeamStun(foes);
                bool firstWave = dd.LiftWavesRaised(9990) == 1;
                health.Unavoidable().ServerDamage(3f, local.transform.position);
                yield return new WaitForSeconds(0.2f);
                float held = crank.Wound.Value;
                bool broke = !crank.Cranking && held > DungeonDirector.LiftWaveMarks[0];
                yield return new WaitForSeconds(0.6f);
                bool pawl = Mathf.Approximately(crank.Wound.Value, held) && !dd.LiftDescended(9990);
                int restarts = 0;
                var stops = new System.Text.StringBuilder();
                for (float t = 0f; t < SideShrine.WinchSeconds * 6f && !dd.LiftDescended(9990); t += 0.1f)
                {
                    if (!crank.Cranking && !crank.Spent.Value)
                    {
                        if (restarts > 0) stops.Append(" ").Append(crank.CrankFraction.ToString("F2")).Append(" by ").Append(Health.NameOf(health.LastHitFrom));
                        foreach (var b in foes) if (b != null && b.IsSpawned && !b.IsDead) b.GetComponent<Health>().ServerDamage(1000000f, b.transform.position);
                        health.ServerSetFraction(1f);
                        crank.ServerDebugUse(prog);
                        restarts++;
                    }
                    yield return new WaitForSeconds(0.1f);
                }
                string broken = " (" + restarts + " cranks" + (stops.Length > 0 ? ", stopped at" + stops : "") + ")";
                yield return new WaitForSeconds(0.25f);
                bool rode = dd.LiftDescended(9990) && local.transform.position.y < deck.y - DungeonLayout.LiftDrop / 2f;
                bool waves = dd.LiftWavesRaised(9990) == DungeonDirector.LiftWaveMarks.Length;
                bool open = deckShrine != null && deckShrine.TryGetComponent<BoxCollider>(out var deckBody) && !deckBody.enabled;
                bool loot = FindObjectsByType<Chest>(FindObjectsSortMode.None).Any(c => new Vector2(c.transform.position.x - alcove.x, c.transform.position.z - alcove.z).magnitude < 4f && c.transform.position.y < deck.y - 6f);
                Log("ossuary lift", "crank runs " + turning + (turning ? "" : " (last hit by " + Health.NameOf(health.LastHitFrom) + " at " + health.LastHurtTime.ToString("F1") + ", now " + Time.time.ToString("F1") + ")") + ", first wave at the first mark " + firstWave + ", a hit stops it at " + held.ToString("F2") + " " + broke + " and the pawl holds " + pawl + ", a lone cranker finishes and rides down " + rode + broken + ", " + dd.LiftWavesRaised(9990) + " waves " + waves + ", deck walkable " + open + ", loot waits in the alcove " + loot,
                    turning && firstWave && broke && pawl && rode && waves && open && loot);
                TeamClear(foes);
                foreach (var s in SideShrine.All.Where(s => s != null && s.Group.Value == 9990 && (s.Type.Value == SideShrine.Kind.Winch || s.Type.Value == SideShrine.Kind.LiftDeck)).ToList()) s.NetworkObject.Despawn();
                foreach (var c in FindObjectsByType<Chest>(FindObjectsSortMode.None).Where(c => c.transform.position.y < deck.y - 6f && new Vector2(c.transform.position.x - alcove.x, c.transform.position.z - alcove.z).magnitude < DungeonLayout.LiftAlcove).ToList()) c.NetworkObject.Despawn();
                foreach (var h in FindObjectsByType<CellarHatch>(FindObjectsSortMode.None).Where(h => h.transform.position.y < deck.y - 6f && new Vector2(h.transform.position.x - alcove.x, h.transform.position.z - alcove.z).magnitude < DungeonLayout.LiftAlcove).ToList()) h.NetworkObject.Despawn();
                local.RescueRpc(home + Vector3.up * 0.3f);
                yield return new WaitForSeconds(0.3f);
                health.ServerSetFraction(1f);
            }

            {
                var wf = OpenLane(home, local.transform.forward, 10f);
                var wr = Vector3.Cross(Vector3.up, wf);
                var bellAt = TeamFloor(home + wf * 8f);
                var doorSpots = new List<Vector3> { bellAt - wr * 7f, bellAt + wr * 7f };
                var bell = dd.ServerDebugWard(bellAt, bellAt + wr * 2.2f, doorSpots);
                var sleeper = dd.ServerDebugSpawn("skeleton", bellAt + wf * 2.5f, false, true);
                yield return new WaitForSeconds(0.4f);
                bell.GetComponent<Health>().ServerDamage(5f, bellAt + wf * 2f);
                yield return new WaitForSeconds(0.3f);
                bool stunned = sleeper != null && sleeper.IsStunned;
                bool ropeSpent = SideShrine.All.Any(s => s != null && s.Type.Value == SideShrine.Kind.WardRope && s.Group.Value == 9989 && s.Spent.Value);
                int dropsBefore = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length;
                yield return new WaitForSeconds(DungeonDirector.WardDelay + 0.8f);
                var wave = dd.WardWaveFoes(9989);
                TeamStun(wave);
                bool answered = wave != null && wave.Count >= 2 && wave.Any(b => b != null && doorSpots.Any(d => Vector3.Distance(b.transform.position, d) < 6f));
                yield return new WaitForSeconds(2f);
                bool unpaid = !dd.WardPaid(9989);
                if (wave != null) foreach (var b in wave) if (b != null && b.IsSpawned) b.GetComponent<Health>().ServerDamage(1000000f, b.transform.position);
                yield return new WaitForSeconds(1.2f);
                bool paid = dd.WardPaid(9989) && FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length >= dropsBefore + 5;
                Log("bell of warding", "a hit rings it and stuns the room " + stunned + ", rope spent " + ropeSpent + ", the doorways answer " + answered + ", unpaid while the wave stands " + unpaid + ", a cleared wave pays " + paid,
                    stunned && ropeSpent && answered && unpaid && paid);
                TeamClear(wave);
                if (sleeper != null && sleeper.IsSpawned) sleeper.NetworkObject.Despawn();
                foreach (var s in SideShrine.All.Where(s => s != null && s.Group.Value == 9989).ToList()) s.NetworkObject.Despawn();
                if (bell != null && bell.IsSpawned) bell.NetworkObject.Despawn();
            }

            {
                var sf = local.transform.forward;
                prog.MapRevealed.Value = false;
                var pool = dd.ServerDebugScry(local.transform.position + sf * 2f);
                yield return new WaitForSeconds(0.3f);
                pool.ServerDebugUse(prog);
                yield return new WaitForSeconds(0.4f);
                var risen = dd.ScryAmbushers(9988);
                bool charted = prog.MapRevealed.Value && dd.Scried.Value;
                bool ambush = risen != null && risen.Count >= 1 && risen[0] != null && risen[0].Elite.Value && risen[0].Entrance.Value == (byte)EnemyBrain.EntranceKind.Floor;
                Log("scrying pool", "the floor is charted " + charted + ", an elite rises from the water " + ambush + ", the pool is spent " + pool.Spent.Value, charted && ambush && pool.Spent.Value);
                prog.MapRevealed.Value = false;
                dd.Scried.Value = false;
                TeamClear(risen);
                pool.NetworkObject.Despawn();
            }

            {
                const int group = 9986;
                var vf = OpenLane(home, local.transform.forward, 14f);
                var vr = Vector3.Cross(Vector3.up, vf);
                var coffer = TeamFloor(home + vf * 7f);
                dd.SpawnVault(group, coffer, coffer - vr * 4f, coffer + vr * 4f, coffer - vf * 3f, new List<Vector3> { coffer + vf * 4f });
                yield return new WaitForSeconds(0.3f);
                var plates = SideShrine.All.Where(s => s != null && s.Group.Value == group && s.Type.Value == SideShrine.Kind.VaultPlate).ToList();
                bool plateClear = plates.Count == 2 && plates.All(p => p.TryGetComponent<BoxCollider>(out var body) && !body.enabled);
                bool watchedNear = dd.VaultOccupied(group, coffer, SideShrine.VaultNear);
                bool idleFar = !dd.VaultOccupied(group, coffer + Vector3.right * 400f, SideShrine.VaultNear);
                int budget = DungeonDirector.VaultTrickleBudget(players);
                for (int i = 0; i < budget + 3; i++)
                {
                    var b = dd.ServerVaultTrickle(group);
                    if (b != null) b.NetworkObject.Despawn();
                    yield return null;
                }
                int trickled = dd.VaultTrickled(group);
                Log("vault trickle budget", "plates stand clear " + plateClear + ", trickles while watched " + watchedNear + " and not when the room is empty " + idleFar + ", " + trickled + " of a budget of " + budget + " came",
                    plateClear && watchedNear && idleFar && trickled == budget);
                TeamClear(dd.VaultFoes(group));
                foreach (var s in SideShrine.All.Where(s => s != null && s.IsSpawned && s.Group.Value == group).ToList()) s.NetworkObject.Despawn();
            }
            foreach (var b in EnemyBrain.All.ToList()) if (b != null && b.IsSpawned && !present.Contains(b)) b.NetworkObject.Despawn();
            health.ServerSetFraction(1f);
            local.RescueRpc(home + Vector3.up * 0.3f);
            yield return new WaitForSeconds(0.3f);
        }
    }
}
