using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        public const float StalkerChance = 0.4f, StalkerFirstSeconds = 90f, StalkerReturnMin = 45f, StalkerReturnMax = 75f, StalkerMinGap = 24f;
        public const int StalkerMinDepth = 1;

        public static bool ForceStalker;

        [SerializeField] private NetworkObject stalkerPrefab;

        private bool stalkerPlanned;
        private float stalkerAt, stalkerFraction = 1f;
        private StalkerBrain stalker;

        public StalkerBrain Stalker => stalker;
        public bool StalkerPlanned => stalkerPlanned;
        public float StalkerFraction => stalkerFraction;
        public float StalkerNextAt => stalkerAt;

        private void ResetStalker()
        {
            if (stalker != null && stalker.IsSpawned) stalker.NetworkObject.Despawn();
            stalker = null;
            stalkerFraction = 1f;
            stalkerAt = Time.time + StalkerFirstSeconds + Random.Range(-10f, 15f);
            stalkerPlanned = IsServer && stalkerPrefab != null && Floor.Value.y >= StalkerMinDepth && Floor.Value.x >= 0
                && (ForceStalker || (!TestMode && !Practice.Value && !DailyRun.Value && Random.value < StalkerChance));
        }

        private void TickStalker()
        {
            if (!stalkerPlanned || Layout == null) return;
            bool live = stalker != null && stalker.IsSpawned;
            if (bossSealed)
            {
                if (live) stalker.ServerLeave();
                else stalkerPlanned = false;
                return;
            }
            if (live || Time.time < stalkerAt || PlayerLife.All.Count == 0) return;
            SpawnStalker();
        }

        private float NearestPartyDistance(Vector3 at)
        {
            float nearest = float.MaxValue;
            foreach (var p in PlayerLife.All)
                if (p != null) nearest = Mathf.Min(nearest, Vector3.Distance(p.transform.position, at));
            return nearest;
        }

        private StalkerBrain SpawnStalker()
        {
            DungeonLayout.Room pick = null;
            float pickDistance = float.MaxValue;
            foreach (var room in Layout.Rooms)
            {
                if (room.Kind == RoomKind.Boss) continue;
                float near = NearestPartyDistance(room.Center);
                if (near >= StalkerMinGap && near < pickDistance) { pickDistance = near; pick = room; }
            }
            if (pick == null || !RandomWallPoint(pick, out var wall, out var outward))
            {
                stalkerAt = Time.time + 8f;
                return null;
            }
            var at = wall - outward * 1.1f;
            at.y = pick.Center.y + pick.RaisedAt(at);
            if (NavMesh.SamplePosition(at, out var hit, 1.5f, NavMesh.AllAreas)) at = hit.position;
            return PlaceStalker(at, wall, Quaternion.LookRotation(-outward), EnemyBrain.EntranceKind.Wall);
        }

        private StalkerBrain PlaceStalker(Vector3 at, Vector3 from, Quaternion rot, EnemyBrain.EntranceKind way)
        {
            var obj = Instantiate(stalkerPrefab, at, rot);
            var brain = obj.GetComponent<StalkerBrain>();
            if (way != EnemyBrain.EntranceKind.None) brain.PrepareEntrance(way, from);
            obj.Spawn(destroyWithScene: true);
            brain.ServerScale(Mathf.Max(1, NetworkManager.ConnectedClientsIds.Count), Layout != null ? Layout.Depth : 0);
            brain.GetComponent<Health>().ServerSetFraction(stalkerFraction);
            spawned.Add(obj);
            stalker = brain;
            return brain;
        }

        public void ServerStalkerLeft(float fraction)
        {
            stalkerFraction = Mathf.Clamp01(fraction);
            stalker = null;
            stalkerAt = Time.time + Random.Range(StalkerReturnMin, StalkerReturnMax);
        }

        public void ServerStalkerFell()
        {
            stalkerPlanned = false;
            stalker = null;
        }

        public StalkerBrain ServerDebugStalker(Vector3 at)
        {
            if (!IsServer || stalkerPrefab == null || (stalker != null && stalker.IsSpawned)) return null;
            if (NavMesh.SamplePosition(at, out var hit, 4f, NavMesh.AllAreas)) at = hit.position;
            return PlaceStalker(at, at, Quaternion.identity, EnemyBrain.EntranceKind.None);
        }
    }
}
