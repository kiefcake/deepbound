using Deepbound.Enemies;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        [SerializeField] private NetworkObject reliquaryBossPrefab;
        [SerializeField] private NetworkObject reliquaryGatePrefab;
        [SerializeField] private NetworkObject reliquaryCasePrefab;

        public const float ReliquaryChance = 0.12f;
        public const int ReliquaryMinDepth = 6, ReliquaryMaxDepth = 7;

        public static bool ForceReliquary;

        public NetworkObject ReliquaryCasePrefab => reliquaryCasePrefab;

        public static bool IsReliquarySeed(int seed) => seed < 0 && (seed & 1) == 0;

        public static bool InReliquary => InPit && IsReliquarySeed(Instance.Floor.Value.x);
        public static bool InCinderPit => InPit && !IsReliquarySeed(Instance.Floor.Value.x);

        private static int PitSeed(bool reliquary) => -(UnityEngine.Random.Range(1, 1 << 29) * 2 + (reliquary ? 0 : 1));

        private void MaybeSpawnReliquaryGate(DungeonLayout layout)
        {
            if (reliquaryGatePrefab == null || reliquaryBossPrefab == null || InPit || layout.Depth < ReliquaryMinDepth || layout.Depth > ReliquaryMaxDepth) return;
            if (!ForceReliquary && (TestMode || Practice.Value || DailyRun.Value || Random.value > ReliquaryChance)) return;
            var quiet = layout.Rooms.FindAll(r => QuietForRemains(layout, r, RoomKind.Side) && !IsAmbushRoom(r));
            if (quiet.Count == 0) quiet = layout.Rooms.FindAll(r => QuietForRemains(layout, r, RoomKind.Combat) && !IsAmbushRoom(r));
            if (quiet.Count == 0) return;
            var room = quiet[Random.Range(0, quiet.Count)];
            var at = Occupancy.Claim(UnityEngine.AI.NavMesh.SamplePosition(room.Center, out var h, 3f, UnityEngine.AI.NavMesh.AllAreas) ? h.position : room.Center, Occupancy.Radius(reliquaryGatePrefab), room, 2.5f, Occupancy.Rule.Fixed);
            Spawn(reliquaryGatePrefab, at, Quaternion.LookRotation(layout.Rooms[0].Center - room.Center));
            Debug.Log("[Director] a reliquary door stands in room " + room.Id);
        }

        public void ServerEnterReliquary(string who)
        {
            if (Phase.Value != RunPhase.Exploring || InPit || BossSealed) return;
            ReliquaryEntryRpc(who);
            StartCoroutine(AfterReliquaryEntry(Floor.Value.y));
        }

        private System.Collections.IEnumerator AfterReliquaryEntry(int depth)
        {
            yield return new WaitForSeconds(1.8f);
            StartFloor(depth, pit: true, reliquary: true);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ReliquaryEntryRpc(string who)
        {
            UI.GameHud.BeginFadeOut(1.7f);
            Art.Sfx.Play2D(Art.Sound.Toll, 0.9f);
            UI.GameHud.Feed(who + " opens the reliquary door. The saints are waiting.", new Color(1f, 0.85f, 0.45f));
        }

        public void ServerDebugReliquary() => StartFloor(Mathf.Clamp(Floor.Value.y, ReliquaryMinDepth, ReliquaryMaxDepth), pit: true, reliquary: true);
    }
}
