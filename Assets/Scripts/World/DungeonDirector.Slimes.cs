using Deepbound.Enemies;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        public const float SlimeSplitSpread = 0.9f;

        [SerializeField] private NetworkObject slimePrefab, lurkerPrefab;

        public void ServerSplitSlime(SlimeBrain parent)
        {
            if (slimePrefab == null || parent == null || !parent.CanSplit) return;
            byte next = (byte)(parent.Stage.Value + 1);
            bool inRoom = spawnRoom.TryGetValue(parent, out int roomId);
            var at = parent.transform.position;
            var side = Vector3.Cross(Vector3.up, parent.transform.forward).normalized;
            for (int i = 0; i < SlimeBrain.SplitCount; i++)
            {
                var dir = side * (i % 2 == 0 ? 1f : -1f);
                var spot = DropSpots.Stand(at, at + dir * SlimeSplitSpread, 0.25f, 0.6f);
                var obj = Spawn(slimePrefab, spot, Quaternion.LookRotation(parent.transform.forward));
                var child = obj.GetComponent<SlimeBrain>();
                child.NoLoot = true;
                child.ServerSetStage(next);
                child.ServerScale(parent.ScaledPlayers, parent.Depth);
                child.ServerAggroNearest();
                spawned.Add(obj);
                if (inRoom) spawnRoom[child] = roomId;
            }
        }
    }
}
