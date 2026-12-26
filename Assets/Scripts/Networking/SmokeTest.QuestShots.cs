using System.Collections;
using System.Linq;
using Deepbound.Enemies;
using Deepbound.Player;
using Deepbound.Progression;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private const int QuestShotDepth = 1, QuestShotCarrySeed = 51017, QuestShotFightSeed = 51018;

        private IEnumerator QuestShots(string dir, NetworkPlayer local, FirstPersonMotor motor, DungeonDirector dd)
        {
            var prog = local.GetComponent<PlayerProgress>();
            local.GetComponent<PlayerLife>().VeiledUntil = Time.time + 900f;
            bool photo = UI.GameHud.PhotoMode;

            yield return QuestShotFloor(dd, QuestShotCarrySeed, DungeonDirector.QuestGivers.Select(who => (Contract.Cargo, who)).ToArray());
            var room = DungeonDirector.Layout.Rooms.Where(r => r.Kind == RoomKind.Combat && !r.Under).OrderByDescending(r => r.Size.x * r.Size.y).First();
            foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)) if (e.IsSpawned && DungeonDirector.Layout.RoomAt(e.transform.position) == room) e.NetworkObject.Despawn();
            var camGo = new GameObject("QuestShotCam");
            var cam = camGo.AddComponent<Camera>();
            cam.CopyFrom(local.Camera);
            cam.depth = local.Camera.depth + 5f;
            camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            camGo.SetActive(false);
            foreach (var who in DungeonDirector.QuestGivers)
            {
                var cargo = QuestCargo.Of(who);
                if (cargo == null) { Debug.Log("[Gallery] quest object missing: " + who); continue; }
                prog.ClassId.Value = (Classes.ClassId)(System.Array.IndexOf(DungeonDirector.QuestGivers.ToArray(), who) % System.Enum.GetValues(typeof(Classes.ClassId)).Length);
                cargo.ServerDrop(room.Center);
                yield return null;
                OmenFace(motor, room.Center, 3.2f, 12f);
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "Q_" + who + "_lying");
                cargo.ServerDebugCarry(prog);
                motor.SetPitch(4f);
                yield return new WaitForSeconds(0.5f);
                yield return Shot(dir, "Q_" + who + "_carried_eye");
                yield return QuestShotBody(dir, cam, local, who.ToString());
                cargo.NetworkObject.Despawn();
            }
            prog.ClassId.Value = Classes.ClassId.Knight;
            foreach (var load in dd.ServerDebugLoads(room.Center).Append(dd.ServerDebugBreakable(Breakable.Kind.PowderBarrel, room.Center).GetComponent<Carryable>()))
            {
                if (load is SoulSkull skull) skull.Soul.Value = ulong.MaxValue - 1;
                load.ServerDebugCarry(prog);
                yield return new WaitForSeconds(0.3f);
                yield return QuestShotBody(dir, cam, local, load.GetType().Name);
                load.NetworkObject.Despawn();
            }
            Destroy(camGo);

            var torch = dd.ServerDebugTorch(room.Center);
            torch.ServerDebugCarry(prog);
            var wall = new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back, new Vector3(1f, 0f, 0.3f), new Vector3(-1f, 0f, 0.3f) }
                .Select(way => Physics.Raycast(room.Center + Vector3.up * 2.4f, way, out var hit, 60f, ~0, QueryTriggerInteraction.Ignore) ? hit : default).FirstOrDefault(h => h.collider != null);
            if (wall.collider == null) Debug.Log("[Gallery] no wall found for the torch");
            else
                foreach (float away in new[] { 2.5f, 1.2f, 0.6f })
                {
                    motor.Teleport(OnFloor(wall.point + wall.normal * away + Vector3.down * 2.3f), Quaternion.LookRotation(-wall.normal));
                    motor.SetPitch(0f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "Q_torch_wall_" + Mathf.RoundToInt(away * 100f) + "cm");
                }
            torch.NetworkObject.Despawn();

            yield return QuestShotFloor(dd, QuestShotFightSeed, (Contract.Cargo, FolkId.Hobb), (Contract.Mark, FolkId.Brann));
            UI.GameHud.PhotoMode = false;
            var map = local.GetComponent<UI.Minimap>();
            var hammer = QuestCargo.Of(FolkId.Hobb);
            yield return QuestShotMap(dir, map, "Q_map_at_start");

            var arena = DungeonDirector.Layout.BossRoom;
            int side = System.Array.FindIndex(arena.Doors, d => d);
            var way = new Vector3(DungeonLayout.Dir[side].x, 0f, DungeonLayout.Dir[side].y);
            float half = (side % 2 == 0 ? arena.Size.y : arena.Size.x) / 2f;
            var outside = OnFloor(arena.Center + way * (half + 4f));
            var inside = OnFloor(arena.Center + way * (half - 2f));
            motor.Teleport(inside, Quaternion.LookRotation(-way));
            motor.SetPitch(0f);
            yield return new WaitForSeconds(7f);
            motor.Teleport(outside, Quaternion.LookRotation(-way));
            hammer.ServerDebugCarry(prog);
            yield return new WaitForSeconds(0.5f);
            yield return Shot(dir, "Q_fight_at_the_door");
            yield return QuestShotMap(dir, map, "Q_map_carrying");
            motor.Teleport(inside, Quaternion.LookRotation(-way));
            yield return new WaitForSeconds(0.25f);
            yield return Shot(dir, "Q_fight_delivered");
            Debug.Log("[Gallery] quest delivered in the arena: " + (dd.Quests[0].Status == DungeonDirector.ContractStatus.Fulfilled) + ", boss awake " + (BossBrain.Active != null && !BossBrain.Active.Dormant));
            UI.GameHud.PhotoMode = photo;
            dd.ServerDebugClearQuests();
        }

        private static IEnumerator QuestShotBody(string dir, Camera cam, NetworkPlayer local, string name)
        {
            NetworkPlayer.DebugShowSelf = true;
            cam.gameObject.SetActive(true);
            foreach (var (tag, yaw) in new[] { ("front", 25f), ("left", -80f), ("back", 200f) })
            {
                var body = local.transform;
                cam.transform.position = body.position + Quaternion.Euler(0f, yaw, 0f) * body.forward * 2f + Vector3.up * 1.7f;
                cam.transform.LookAt(body.position + Vector3.up * 1.15f);
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "Q_" + name + "_carried_" + tag);
            }
            cam.gameObject.SetActive(false);
            NetworkPlayer.DebugShowSelf = false;
        }

        private static Vector3 OnFloor(Vector3 p) => (UnityEngine.AI.NavMesh.SamplePosition(p, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : p) + Vector3.up * 0.1f;

        private static IEnumerator QuestShotMap(string dir, UI.Minimap map, string name)
        {
            map.Large = true;
            yield return new WaitForSeconds(0.3f);
            yield return Shot(dir, name);
            map.Large = false;
            yield return null;
        }

        private static IEnumerator QuestShotFloor(DungeonDirector dd, int seed, params (Contract Kind, FolkId Who)[] quests)
        {
            dd.ServerDebugClearQuests();
            foreach (var (kind, who) in quests)
                dd.Quests.Add(new QuestSlot { Kind = (byte)kind, Giver = (byte)who, State = (byte)DungeonDirector.ContractStatus.Taken, Room = QuestSlot.NoRoom });
            yield return SpaceFloor(dd, QuestShotDepth, seed);
            yield return new WaitForSeconds(2f);
        }
    }
}
