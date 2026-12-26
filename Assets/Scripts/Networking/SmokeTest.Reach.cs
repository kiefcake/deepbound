using System.Collections;
using System.Collections.Generic;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Player;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private const int PackSize = 3;
        private const float PackSeconds = 8f, PackElbowRoom = 0.6f, PackApart = 7f;

        // A stunned skeleton stands in for the second player: foes hold a taunt on any living target.
        private IEnumerator CheckPacksHoldTwoTargets(NetworkPlayer local)
        {
            yield return TakeOpenGround(local, "packs hold two targets", PackApart + 3f);
            var hp = local.GetComponent<Health>();
            var dd = DungeonDirector.Instance;
            string report = "";
            bool ok = true;
            foreach (string kind in new[] { "skeleton", "slime" })
            {
                var you = local.transform.position;
                var ahead = Flat3(local.transform.forward);
                var decoy = dd.ServerDebugSpawn("skeleton", OpenSpot(you, ahead, PackApart), false, true);
                if (decoy == null) { Log("packs hold two targets", "no stand-in", false); yield break; }
                var other = decoy.GetComponent<Health>();
                decoy.ServerStun(PackSeconds + 4f);
                var packs = new[] { new List<EnemyBrain>(), new List<EnemyBrain>() };
                var targets = new[] { hp, other };
                for (int i = 0; i < PackSize * 2; i++)
                {
                    var abreast = Vector3.Cross(Vector3.up, ahead) * (i - PackSize + 0.5f) * 0.8f;
                    var foe = dd.ServerDebugSpawn(kind, OpenSpot(you, (ahead * PackApart * 0.5f + abreast).normalized, PackApart * 0.5f), false);
                    if (foe == null) { Log("packs hold two targets", "no " + kind, false); yield break; }
                    packs[i % 2].Add(foe);
                    foe.ServerTaunt(targets[i % 2], PackSeconds + 4f);
                }

                var room = new[] { -1f, -1f };
                for (float t = 0f; t < PackSeconds && (room[0] < PackElbowRoom || room[1] < PackElbowRoom); t += Time.deltaTime)
                {
                    hp.ServerSetFraction(1f);
                    yield return null;
                    for (int k = 0; k < 2; k++) room[k] = Mathf.Max(room[k], ElbowRoom(packs[k], targets[k].transform.position));
                }
                ok &= room[0] >= PackElbowRoom && room[1] >= PackElbowRoom;
                report += kind + "s: closest pair " + room[0].ToString("F2") + " m at you, " + room[1].ToString("F2") + " m at the other; ";
                ClearBystanders(you, 30f);
                yield return new WaitForSeconds(0.3f);
                ClearBystanders(you, 30f);
            }
            ClearPlayerState(local);
            Log("packs hold two targets", report + "at least " + PackElbowRoom.ToString("F1") + " m, -1 is a foe out of reach", ok);
        }

        private static float ElbowRoom(List<EnemyBrain> pack, Vector3 centre)
        {
            float closest = float.MaxValue;
            for (int i = 0; i < pack.Count; i++)
            {
                if (pack[i] == null || pack[i].IsDead) return -1f;
                var at = pack[i].transform.position;
                if (Vector3.ProjectOnPlane(at - centre, Vector3.up).magnitude > pack[i].Reach + EnemyBrain.TurnRing) return -1f;
                for (int j = 0; j < i; j++) closest = Mathf.Min(closest, Vector3.Distance(at, pack[j].transform.position));
            }
            return closest;
        }

        private IEnumerator CheckStillPlayerReached(NetworkPlayer local)
        {
            var you = local.transform.position;
            ClearBystanders(you, 30f);
            ClearPlayerState(local);
            var hp = local.GetComponent<Health>();
            var foe = DungeonDirector.Instance.ServerDebugSpawn("skeleton", OpenSpot(you, Flat3(local.transform.forward), 5f), false);
            if (foe == null) { Log("still player reached", "no skeleton", false); yield break; }

            float nearest = float.MaxValue, took = 0f;
            bool swung = false;
            for (; took < 10f && !swung; took += Time.deltaTime)
            {
                foe.ServerDebugNoLunge();
                hp.ServerSetFraction(1f);
                yield return null;
                nearest = Mathf.Min(nearest, Vector3.Distance(foe.transform.position, local.transform.position));
                swung = foe.Swinging;
            }
            Log("still player reached", "swung " + swung + " after " + took.ToString("F1") + " s, nearest " + nearest.ToString("F2") + " m, reach " + foe.Reach.ToString("F2") + " m, " + foe.TacticState, swung);
            foe.GetComponent<Health>().ServerDamage(1e6f, foe.transform.position);
        }
    }
}
