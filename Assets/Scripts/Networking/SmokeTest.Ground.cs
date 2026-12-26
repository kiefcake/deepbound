using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Deepbound.Player;
using Deepbound.World;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private const float GroundStep = 2f, GroundFan = 20f, GroundBody = 0.4f;

        private struct Ground
        {
            public Vector3 At, Dir;
            public float Reach, Score;
            public DungeonLayout.Room Room;
        }

        // Checks place foes and props ahead of the player, so on a random floor they first need clear floor ahead.
        private static IEnumerator TakeOpenGround(NetworkPlayer local, string check, float want)
        {
            var from = local.transform.position;
            ClearStrays(from, 30f, null);
            var best = new Ground { At = from, Dir = local.transform.forward, Score = -1f, Room = DungeonDirector.Layout?.RoomAt(from) };
            foreach (var origin in GroundOrigins(local, from))
            {
                ClearStrays(origin, 30f, null);
                SearchGround(local, origin, want, ref best);
                if (best.Reach >= want) break;
            }
            local.GetComponent<FirstPersonMotor>().Teleport(best.At + Vector3.up * 0.1f, Quaternion.LookRotation(best.Dir));
            yield return new WaitForSeconds(0.3f);
            ClearStrays(best.At, 30f, null);
            ClearPlayerState(local);
            Debug.Log("[Smoke] ground for " + check + ": " + best.Reach.ToString("F1") + " of " + want.ToString("F0") + " m clear, moved " + Vector3.Distance(from, best.At).ToString("F1") + " m in " + (best.Room != null ? best.Room.Kind + "/" + best.Room.Feature : "corridor"));
        }

        // Spike rows, pendulums and fires reach the whole of a trap room and would throw the foes and the player of any check.
        // An ambush would shut the gates on the check, send its waves and raise a chest.
        // A gallery or a ledge has no clear floor at all, so the start room and then the nearest fighting rooms stand in.
        private static IEnumerable<Vector3> GroundOrigins(NetworkPlayer local, Vector3 from)
        {
            var layout = DungeonDirector.Layout;
            var here = layout?.RoomAt(from);
            if (here == null || QuietRoom(here)) yield return from;
            if (layout == null) yield break;
            yield return layout.PlayerSpawnFor(local.OwnerClientId);
            foreach (var room in layout.Rooms.Where(r => r != here && r.Kind == RoomKind.Combat && QuietRoom(r)).OrderBy(r => (r.Center - from).sqrMagnitude))
                yield return room.Center;
        }

        private static bool QuietRoom(DungeonLayout.Room room) => !DungeonLayout.IsTrapRoom(room.Feature) && !DungeonDirector.Instance.AmbushWaits(room);

        private static void SearchGround(NetworkPlayer local, Vector3 from, float want, ref Ground best)
        {
            if (NavMesh.SamplePosition(from, out var entry, 1f, NavMesh.AllAreas)) from = entry.position;
            var layout = DungeonDirector.Layout;
            var room = layout?.RoomAt(from);
            for (int x = -4; x <= 4; x++)
            for (int z = -4; z <= 4; z++)
            {
                var spot = from + new Vector3(x, 0f, z) * GroundStep;
                if (!NavMesh.SamplePosition(spot, out var on, 0.5f, NavMesh.AllAreas) || layout?.RoomAt(on.position) != room) continue;
                if (NavMesh.Raycast(from, on.position, out _, NavMesh.AllAreas) && Vector3.Distance(from, on.position) > GroundStep * 0.5f) continue;
                if (Occupied(local, on.position)) continue;
                for (int i = 0; i < 16; i++)
                {
                    var dir = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward;
                    float reach = ClearReach(local, on.position, dir, want);
                    float score = reach + 0.25f * (ClearReach(local, on.position, Quaternion.Euler(0f, GroundFan, 0f) * dir, want) + ClearReach(local, on.position, Quaternion.Euler(0f, -GroundFan, 0f) * dir, want));
                    if (score <= best.Score || !LevelTo(on.position, dir, reach)) continue;
                    best = new Ground { At = on.position, Dir = dir, Reach = reach, Score = score, Room = room };
                }
            }
        }

        // Rings and low shots pass under a player who stands a step above the foe.
        private static bool LevelTo(Vector3 from, Vector3 dir, float reach)
        {
            for (float along = Mathf.Min(GroundStep, reach); along <= reach; along += GroundStep)
                if (!NavMesh.SamplePosition(from + dir * along, out var on, 0.5f, NavMesh.AllAreas) || Mathf.Abs(on.position.y - from.y) > 0.2f) return false;
            return true;
        }

        // A sphere cast ignores what it starts inside, and the navmesh does not know props spawned after the bake.
        private static bool Occupied(NetworkPlayer local, Vector3 at)
        {
            foreach (var c in Physics.OverlapCapsule(at + Vector3.up * (GroundBody + 0.2f), at + Vector3.up * 1.7f, GroundBody, ~0, QueryTriggerInteraction.Ignore))
                if (!c.transform.IsChildOf(local.transform)) return true;
            return false;
        }

        // Level floor with nothing standing on it: corners hold heaps of crates that a teleported player would land on.
        private static bool StandsClear(Vector3 at, float floorY)
        {
            const float slim = 0.3f;
            at.y = floorY;
            return Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, out var floor, 1f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(floor.point.y - floorY) < 0.2f
                && !Physics.CheckCapsule(at + Vector3.up * (slim + 0.25f), at + Vector3.up * 1.6f, slim, ~0, QueryTriggerInteraction.Ignore);
        }

        // A body's height, not a line at the chest: a chest or a brazier is low enough to pass under one and still stops a player.
        private static float ClearReach(NetworkPlayer local, Vector3 from, Vector3 dir, float want)
        {
            float reach = NavMesh.Raycast(from, from + dir * want, out var edge, NavMesh.AllAreas) ? edge.distance : want;
            if (Physics.CapsuleCast(from + Vector3.up * (GroundBody + 0.15f), from + Vector3.up * 1.5f, GroundBody, dir, out var hit, reach, ~0, QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(local.transform)) reach = hit.distance;
            return reach;
        }
    }
}
