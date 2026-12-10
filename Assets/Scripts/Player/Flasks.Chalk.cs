using System.Collections;
using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Loot;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.Player
{
    public partial class Flasks
    {
        private const float DoorMouth = 0.35f, DoorFloorGap = 1.2f, DoorTick = 0.1f, DoorSettle = 0.02f, DoorFloorReach = 6f, DoorSameFloor = 1.5f, WallSlope = 0.35f;
        private readonly Dictionary<int, Transform> chalkDoors = new Dictionary<int, Transform>();
        private int nextDoorId;

        private bool ServerDrawDoor(Vector3 aim)
        {
            var layout = World.DungeonDirector.Layout;
            var eye = transform.position + Vector3.up * 1.5f;
            var dir = aim - eye;
            if (layout == null || World.DungeonDirector.InLobby || dir.sqrMagnitude < 0.01f) return false;
            if (!Physics.Raycast(eye, dir.normalized, out var wall, Curios.ChalkReach, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (Mathf.Abs(wall.normal.y) > WallSlope || wall.collider.GetComponentInParent<Health>() != null || wall.collider.GetComponentInParent<World.Interactable>() != null) return false;
            var normal = new Vector3(wall.normal.x, 0f, wall.normal.z).normalized;
            if (!Physics.Raycast(wall.point + normal * DoorMouth + Vector3.up * 0.3f, Vector3.down, out var floor, DoorFloorReach, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (Mathf.Abs(floor.point.y - transform.position.y) > DoorSameFloor) return false;
            var foot = new Vector3(wall.point.x, floor.point.y, wall.point.z) + normal * DoorSettle;
            StartCoroutine(ServerChalkDoor(nextDoorId++, foot, normal, layout));
            return true;
        }

        private IEnumerator ServerChalkDoor(int id, Vector3 foot, Vector3 normal, World.DungeonLayout layout)
        {
            ChalkDoorRpc(id, foot, normal);
            yield return new WaitForSeconds(Curios.ChalkDraw);
            var mouth = foot + normal * DoorMouth;
            var passed = new HashSet<ulong>();
            float until = Time.time + Curios.ChalkSeconds;
            while (Time.time < until && World.DungeonDirector.Layout == layout)
            {
                bool waiting = false;
                foreach (var p in PlayerLife.All)
                {
                    if (p == null || p.Downed.Value || p.Soul.Value || passed.Contains(p.NetworkObjectId)) continue;
                    waiting = true;
                    var off = p.transform.position - mouth;
                    if (Mathf.Abs(off.y) > DoorFloorGap || new Vector2(off.x, off.z).magnitude > Curios.ChalkStep) continue;
                    passed.Add(p.NetworkObjectId);
                    var to = WaystoneSpot(layout, passed.Count - 1);
                    ChalkPassRpc(p.NetworkObjectId, mouth, to);
                    if (p.TryGetComponent<NetworkPlayer>(out var np)) np.RescueRpc(to);
                }
                if (!waiting) break;
                yield return new WaitForSeconds(DoorTick);
            }
            ChalkFadeRpc(id);
        }

        private static Vector3 WaystoneSpot(World.DungeonLayout layout, int index)
        {
            var stone = layout.WaystonePosition;
            var inward = layout.StartRoom.Center - stone;
            inward.y = 0f;
            inward = inward.sqrMagnitude > 0.01f ? inward.normalized : Vector3.forward;
            var at = stone + inward * 1.6f + Vector3.Cross(Vector3.up, inward) * ((index % 3) - 1) * 0.9f;
            if (NavMesh.SamplePosition(at, out var hit, 3f, NavMesh.AllAreas)) at = hit.position;
            return at + Vector3.up * 0.1f;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ChalkDoorRpc(int id, Vector3 foot, Vector3 normal)
        {
            var dd = World.DungeonDirector.Instance;
            var door = new GameObject("ChalkDoor").transform;
            door.SetParent(dd != null ? dd.LevelRoot : null, false);
            door.SetPositionAndRotation(foot, Quaternion.LookRotation(normal));
            var chalk = Curios.Color(Curio.ChalkOfPassage);
            CharacterArt.BuildChalkDoor(door, chalk);
            chalkDoors[id] = door;
            StartCoroutine(ChalkDrawFx(door, chalk));
            Sfx.Play(Sound.PageTurn, foot + Vector3.up * 1.2f, 0.8f, 0.7f);
            Sfx.Play(Sound.StepSoft, foot + Vector3.up, 0.6f, 1.6f);
            player.Act(RigAction.Cast, 0.6f);
        }

        private IEnumerator ChalkDrawFx(Transform door, Color chalk)
        {
            var strokes = door.Find("Strokes");
            var opening = door.Find("Opening");
            int n = strokes != null ? strokes.childCount : 0;
            for (int i = 0; i < n; i++) strokes.GetChild(i).localScale = new Vector3(1f, 0f, 1f);
            if (opening != null) opening.localScale = new Vector3(1f, 0f, 1f);
            for (float t = 0f; t < Curios.ChalkDraw; t += Time.deltaTime)
            {
                if (door == null) yield break;
                float k = t / Curios.ChalkDraw;
                for (int i = 0; i < n; i++) strokes.GetChild(i).localScale = new Vector3(1f, Mathf.Clamp01(k * n - i), 1f);
                if (opening != null) opening.localScale = new Vector3(1f, Mathf.SmoothStep(0f, 1f, k * 2f - 1f), 1f);
                yield return null;
            }
            if (door == null) yield break;
            for (int i = 0; i < n; i++) strokes.GetChild(i).localScale = Vector3.one;
            if (opening != null) opening.localScale = Vector3.one;
            Vfx.Embers(door.position + Vector3.up * 1.1f + door.forward * 0.1f, 16, chalk, 1.6f, 0.04f, 0.9f);
            while (door != null)
            {
                Vfx.Embers(door.position + Vector3.up * Random.Range(0.3f, 1.9f) + door.right * Random.Range(-0.45f, 0.45f) + door.forward * 0.08f, 2, chalk, 0.5f, 0.03f, 0.9f);
                yield return new WaitForSeconds(0.35f);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ChalkPassRpc(ulong who, Vector3 from, Vector3 to)
        {
            var chalk = Curios.Color(Curio.ChalkOfPassage);
            foreach (var at in new[] { from, to })
            {
                Vfx.Flash(at + Vector3.up, chalk, 2.2f, 4f, 0.25f);
                Vfx.Embers(at + Vector3.up, 18, chalk, 2.5f, 0.04f, 0.9f);
                Vfx.Ring(at + Vector3.up * 0.05f, 1.2f, chalk, 0.5f);
                Sfx.Play(Sound.Shade, at + Vector3.up, 0.7f, 1.3f);
            }
            if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(who, out var obj))
                UI.GameHud.Feed(obj.name + " steps through the chalk door", chalk);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ChalkFadeRpc(int id)
        {
            if (!chalkDoors.TryGetValue(id, out var door)) return;
            chalkDoors.Remove(id);
            if (door == null) return;
            var chalk = Curios.Color(Curio.ChalkOfPassage);
            Vfx.Embers(door.position + Vector3.up + door.forward * 0.1f, 24, chalk, 1.5f, 0.05f, 1.2f);
            Sfx.Play(Sound.StepSoft, door.position + Vector3.up, 0.5f, 0.8f);
            Destroy(door.gameObject);
        }

        public int OpenChalkDoors => chalkDoors.Count;

        private void ClearChalkDoors()
        {
            foreach (var door in chalkDoors.Values) if (door != null) Destroy(door.gameObject);
            chalkDoors.Clear();
        }
    }
}
