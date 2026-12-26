using System.Collections;
using Deepbound.Player;
using Deepbound.World;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private const float GroundStep = 2f, GroundFan = 20f, GroundBody = 0.4f;

        // Checks place foes and props ahead of the player, so on a random floor they first need clear floor ahead.
        private static IEnumerator TakeOpenGround(NetworkPlayer local, string check, float want)
        {
            var from = local.transform.position;
            ClearStrays(from, 30f, null);
            var room = DungeonDirector.Layout?.RoomAt(from);
            Vector3 best = from, bestDir = local.transform.forward;
            float bestScore = -1f, bestReach = 0f;
            for (int x = -4; x <= 4; x++)
            for (int z = -4; z <= 4; z++)
            {
                var spot = from + new Vector3(x, 0f, z) * GroundStep;
                if (!NavMesh.SamplePosition(spot, out var on, 0.5f, NavMesh.AllAreas) || DungeonDirector.Layout?.RoomAt(on.position) != room) continue;
                if (NavMesh.Raycast(from, on.position, out _, NavMesh.AllAreas) && Vector3.Distance(from, on.position) > GroundStep * 0.5f) continue;
                if (Occupied(local, on.position)) continue;
                for (int i = 0; i < 16; i++)
                {
                    var dir = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward;
                    float reach = ClearReach(local, on.position, dir, want);
                    float score = reach + 0.25f * (ClearReach(local, on.position, Quaternion.Euler(0f, GroundFan, 0f) * dir, want) + ClearReach(local, on.position, Quaternion.Euler(0f, -GroundFan, 0f) * dir, want));
                    if (score <= bestScore) continue;
                    bestScore = score;
                    bestReach = reach;
                    best = on.position;
                    bestDir = dir;
                }
            }
            local.GetComponent<FirstPersonMotor>().Teleport(best + Vector3.up * 0.1f, Quaternion.LookRotation(bestDir));
            yield return new WaitForSeconds(0.3f);
            ClearStrays(best, 30f, null);
            ClearPlayerState(local);
            Debug.Log("[Smoke] ground for " + check + ": " + bestReach.ToString("F1") + " of " + want.ToString("F0") + " m clear, moved " + Vector3.Distance(from, best).ToString("F1") + " m in " + (room != null ? room.Kind + "/" + room.Feature : "corridor"));
        }

        // A sphere cast ignores what it starts inside, and the navmesh does not know props spawned after the bake.
        private static bool Occupied(NetworkPlayer local, Vector3 at)
        {
            foreach (var c in Physics.OverlapCapsule(at + Vector3.up * (GroundBody + 0.2f), at + Vector3.up * 1.7f, GroundBody, ~0, QueryTriggerInteraction.Ignore))
                if (!c.transform.IsChildOf(local.transform)) return true;
            return false;
        }

        private static float ClearReach(NetworkPlayer local, Vector3 from, Vector3 dir, float want)
        {
            float reach = NavMesh.Raycast(from, from + dir * want, out var edge, NavMesh.AllAreas) ? edge.distance : want;
            if (Physics.SphereCast(from + Vector3.up * 1.2f, GroundBody, dir, out var hit, reach, ~0, QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(local.transform)) reach = hit.distance;
            return reach;
        }
    }
}
