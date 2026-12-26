using System.Collections;
using System.Linq;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Player;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private const int OmenShotDepth = 1, OmenShotSeed = 51017;

        // The same room on the same seed under every omen, so the signs are judged against the plain floor.
        private IEnumerator OmenShots(string dir, NetworkPlayer local, FirstPersonMotor motor, DungeonDirector dd)
        {
            local.GetComponent<PlayerLife>().VeiledUntil = Time.time + 900f;
            foreach (var omen in DungeonDirector.Omens)
            {
                // A floor with the same seed and depth is not rebuilt, so the camp comes between.
                dd.ServerDebugCamp();
                yield return new WaitForSeconds(2f);
                dd.OmenValue.Value = (byte)omen;
                var stone = FindFirstObjectByType<OmenStone>();
                if (stone != null)
                {
                    foreach (var (view, away, pitch) in new[] { ("stone", 2.6f, -2f), ("stone_close", 1.25f, 0f) })
                    {
                        motor.Teleport(stone.transform.position + stone.transform.forward * away + stone.transform.right * away * 0.25f + Vector3.up * 0.1f,
                            Quaternion.LookRotation(-stone.transform.forward - stone.transform.right * 0.25f));
                        motor.SetPitch(pitch);
                        yield return new WaitForSeconds(1f);
                        yield return Shot(dir, "M_" + omen + "_" + view);
                    }
                }
                yield return SpaceFloor(dd, OmenShotDepth, OmenShotSeed);
                string tag = "M_" + omen + "_";
                var hoardAt = DungeonDirector.HoardSpots(DungeonDirector.Layout).FirstOrDefault();
                var room = DungeonDirector.Layout.RoomAt(hoardAt);
                if (room == null)
                {
                    Debug.Log("[Gallery] omens: no combat room on seed " + OmenShotSeed);
                    yield break;
                }
                // The other rooms keep their foes: an empty floor counts as cleared and the omen's rules rest.
                foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)) if (e.IsSpawned && DungeonDirector.Layout.RoomAt(e.transform.position) == room) e.NetworkObject.Despawn();

                OmenFace(motor, hoardAt, 6f, 6f);
                yield return new WaitForSeconds(1.5f);
                yield return Shot(dir, tag + "room");

                if (omen == Omen.Avarice)
                {
                    OmenFace(motor, hoardAt, 2.4f, 34f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, tag + "hoard");
                }
                if (omen == Omen.GlassBones || omen == Omen.Famine)
                {
                    var cluster = GameObject.Find(omen == Omen.Famine ? "HuskClump" : "GlassCluster");
                    if (cluster != null)
                    {
                        OmenFace(motor, cluster.transform.position, 2.6f, 22f);
                        yield return new WaitForSeconds(0.8f);
                        yield return Shot(dir, tag + "corner");
                    }
                }
                if (omen == Omen.BloodMoon || omen == Omen.GlassBones)
                {
                    var foe = dd.ServerDebugSpawn("skeleton", hoardAt, false, true);
                    yield return new WaitForSeconds(0.5f);
                    if (foe == null) continue;
                    var at = foe.transform.position;
                    OmenFace(motor, at, 4f, 24f);
                    yield return new WaitForSeconds(0.5f);
                    foe.GetComponent<Health>().ServerDamage(1e6f, local.transform.position, local.NetworkObjectId);
                    if (omen == Omen.GlassBones)
                    {
                        yield return new WaitForSeconds(DungeonDirector.ShardDelay + 0.12f);
                        yield return Shot(dir, tag + "shatter");
                        continue;
                    }
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, tag + "pool_fresh");
                    yield return new WaitForSeconds(DungeonDirector.BloodRiseDelay - 1.8f);
                    yield return Shot(dir, tag + "pool_ripe");
                    yield return new WaitForSeconds(1.6f);
                    yield return Shot(dir, tag + "risen");
                }
                if (omen == Omen.Famine)
                {
                    yield return new WaitForSeconds(DungeonDirector.FamineGrace);
                    motor.SetPitch(0f);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, tag + "starving");
                }
            }
            dd.OmenValue.Value = (byte)Omen.None;
        }

        private static void OmenFace(FirstPersonMotor motor, Vector3 target, float away, float pitch)
        {
            // Corner signs stand just off the walkable floor.
            if (UnityEngine.AI.NavMesh.SamplePosition(target, out var ground, 2.5f, UnityEngine.AI.NavMesh.AllAreas)) target = ground.position;
            var best = target;
            float bestReach = 0f;
            for (int i = 0; i < 16; i++)
            {
                var dir = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward;
                float reach = UnityEngine.AI.NavMesh.Raycast(target, target + dir * away, out var edge, UnityEngine.AI.NavMesh.AllAreas) ? edge.distance : away;
                if (reach <= bestReach) continue;
                bestReach = reach;
                best = target + dir * reach;
            }
            motor.Teleport(best + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(target - best)));
            motor.SetPitch(pitch);
        }
    }
}
