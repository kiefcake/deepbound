using System.Collections;
using System.Linq;
using Deepbound.Enemies;
using Deepbound.Player;
using Deepbound.Progression;
using Deepbound.World;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private static readonly RoomFeature[][] RoomShotSets =
        {
            new[] { RoomFeature.Ritual, RoomFeature.Pyre, RoomFeature.Proving, RoomFeature.Mirror, RoomFeature.Armoury },
            new[] { RoomFeature.Lightless, RoomFeature.Terrace, RoomFeature.Armoury, RoomFeature.Mirror, RoomFeature.Proving },
            new[] { RoomFeature.Rampart, RoomFeature.Ritual, RoomFeature.Mirror, RoomFeature.Armoury, RoomFeature.Proving },
            new[] { RoomFeature.SunkenCourt, RoomFeature.Cistern, RoomFeature.Pendulums, RoomFeature.Treasury, RoomFeature.Crucible, RoomFeature.Beggar },
            new[] { RoomFeature.Gallery, RoomFeature.Mezzanine, RoomFeature.Sinkhole, RoomFeature.Crucible, RoomFeature.Beggar, RoomFeature.Treasury },
        };

        private IEnumerator RoomShots(string dir, FirstPersonMotor motor, DungeonDirector dd)
        {
            var cl = System.Environment.GetCommandLineArgs();
            int da = System.Array.IndexOf(cl, "-roomdepths");
            var depths = (da >= 0 && da + 1 < cl.Length ? cl[da + 1] : "1,4,6").Split(',').Select(int.Parse).ToArray();
            int ra = System.Array.IndexOf(cl, "-rooms");
            var wanted = ra >= 0 && ra + 1 < cl.Length ? cl[ra + 1].Split(',').Select(System.Enum.Parse<RoomFeature>).ToHashSet()
                : RoomShotSets.SelectMany(s => s).Concat(new[] { RoomFeature.GreatHall, RoomFeature.Crypt, RoomFeature.Chasm, RoomFeature.Draught }).ToHashSet();
            int sa = System.Array.IndexOf(cl, "-hollowfloor");
            if (sa >= 0 && sa + 2 < cl.Length)
            {
                int depth = int.Parse(cl[sa + 1]);
                DungeonDirector.ForcedSeed = int.Parse(cl[sa + 2]);
                dd.ServerDebugStartFloor(depth);
                DungeonDirector.ForcedSeed = 0;
                yield return new WaitForSeconds(4f);
                Debug.Log("[Gallery] forced floor " + (depth + 1) + " seed " + DungeonDirector.Layout.Seed + ", ruins " + DungeonDirector.Layout.Rooms.Count(r => r.Feature == RoomFeature.Ruin));
                LogHollows(depth);
            }
            foreach (int depth in depths)
            {
                var shot = new System.Collections.Generic.HashSet<RoomFeature>();
                foreach (var set in RoomShotSets)
                {
                    if (shot.Count > 0 && !set.Any(f => wanted.Contains(f) && !shot.Contains(f))) continue;
                    DungeonLayout.ForceFeatures = set;
                    dd.ServerDebugStartFloor(depth);
                    yield return new WaitForSeconds(4f);
                    DungeonLayout.ForceFeatures = null;
                    LogHollows(depth);
                    foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                        if (foe != null && foe.IsSpawned && !(foe is BossBrain)) foe.ServerStun(300f);
                    foreach (var room in DungeonDirector.Layout.Rooms)
                        if (wanted.Contains(room.Feature) && shot.Add(room.Feature)) yield return RoomViews(dir, motor, room, "d" + depth + "_" + room.Feature);
                }
            }
        }

        private static void LogHollows(int depth)
        {
            int solids = 0;
            var walkable = new System.Collections.Generic.List<string>();
            foreach (var room in DungeonDirector.Layout.Rooms)
                foreach (var m in DungeonLayout.Hollows(room))
                {
                    solids++;
                    if (NavMesh.SamplePosition(m.At + Vector3.up * (room.Center.y + 0.2f), out var hit, 0.5f, NavMesh.AllAreas) && m.Holds(hit.position, -0.1f))
                        walkable.Add(room.Feature + " room " + room.Id + " at " + hit.position.ToString("F1"));
                }
            Debug.Log("[Gallery] hollows floor " + (depth + 1) + ": " + solids + " solids, " + walkable.Count + " with floor inside" + (walkable.Count > 0 ? ": " + string.Join(", ", walkable) : ""));
        }

        private IEnumerator RoomViews(string dir, FirstPersonMotor motor, DungeonLayout.Room room, string tag)
        {
            int bankSide = -1;
            if (room.Feature == RoomFeature.Terrace)
            {
                var bank = room.Raised[0].r.center - new Vector2(room.Center.x, room.Center.z);
                bankSide = System.Array.FindIndex(DungeonLayout.Dir, s => Vector2.Dot(bank, s) > bank.magnitude * 0.9f);
            }
            int door = bankSide >= 0 && room.Doors[(bankSide + 2) % 4] ? (bankSide + 2) % 4 : System.Array.IndexOf(room.Doors, true);
            var d = DungeonLayout.Dir[door];
            var inward = -new Vector3(d.x, 0f, d.y);
            var across = new Vector3(inward.z, 0f, -inward.x);
            float deep = (d.x != 0 ? room.Size.x : room.Size.y) / 2f, wide = (d.x != 0 ? room.Size.y : room.Size.x) / 2f;
            var views = new (string name, Vector3 at, Vector3 look, float pitch)[]
            {
                ("a_door", room.Center - inward * (deep + 0.6f), room.Center, 0f),
                ("b_side", room.Center - inward * (deep * 0.35f) + across * (wide * 0.62f), room.Center + inward * (deep * 0.4f) - across * (wide * 0.3f), -4f),
                ("c_back", room.Center + inward * (deep * 0.72f) - across * (wide * 0.3f), room.Center - inward * deep + across * (wide * 0.2f), 4f),
                ("d_up", room.Center - inward * (deep * 0.6f) + across * 1.5f, room.Center + inward * deep, -28f),
            };
            if (room.Raised.Count > 0)
            {
                var low = room.Raised[0].r.center;
                var top = room.Raised[Mathf.Min(room.Raised.Count, DungeonLayout.TerraceTiers) - 1].r.center;
                var bank = new Vector3((low.x + top.x) / 2f, 0f, (low.y + top.y) / 2f);
                var toBank = Vector3.Normalize(bank - room.Center);
                var beside = new Vector3(toBank.z, 0f, -toBank.x);
                views[1] = ("b_bank", room.Center - toBank * 8f + beside * 5f, bank, 2f);
                views[3] = ("d_top", new Vector3(top.x, 0f, top.y), room.Center - toBank * 6f, 14f);
            }
            if (room.Feature == RoomFeature.Pendulums)
            {
                var run = DungeonLayout.PendulumsAlongX(room) ? Vector3.right : Vector3.forward;
                views[1] = ("b_lane", room.Center - run * (Vector3.Dot(run, new Vector3(room.Size.x, 0f, room.Size.y)) * 0.4f) + new Vector3(run.z, 0f, run.x) * 1.6f, room.Center + run * 6f, 0f);
            }
            var torch = room.Feature == RoomFeature.Lightless ? DungeonDirector.Instance.ServerDebugTorch(room.FeatureSpots[0]) : null;
            if (torch != null) torch.ServerDebugCarry(motor.GetComponent<PlayerProgress>());
            foreach (var (name, at, look, pitch) in views)
            {
                var eye = NavMesh.SamplePosition(at + Vector3.up * (room.RaisedAt(at) + 0.2f), out var hit, 4f, NavMesh.AllAreas) ? hit.position : at;
                motor.Teleport(eye + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(look - eye)));
                motor.SetPitch(pitch);
                yield return new WaitForSeconds(0.9f);
                if (name == "a_door")
                    foreach (var block in Physics.SphereCastAll(motor.transform.position + Vector3.up * 1.2f, 0.4f, inward, 5f, ~0, QueryTriggerInteraction.Ignore))
                        Debug.Log("[Gallery] in the way " + tag + ": " + block.collider.transform.root.name + "/" + block.collider.name + " " + block.distance.ToString("F1") + " m, size " + block.collider.bounds.size.ToString("F1"));
                yield return Shot(dir, tag + "_" + name);
            }
            if (torch != null) torch.NetworkObject.Despawn();
        }
    }
}
