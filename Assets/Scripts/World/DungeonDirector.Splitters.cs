using Deepbound.Enemies;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        [SerializeField] private NetworkObject splitterPrefab;

        public void ServerSplitSplitter(AbyssalSplitterBrain parent)
        {
            if (splitterPrefab == null || parent == null || parent.Splitling.Value) return;
            bool inRoom = spawnRoom.TryGetValue(parent, out int roomId);
            var at = parent.transform.position;
            var side = Vector3.Cross(Vector3.up, parent.transform.forward).normalized;
            var pair = new AbyssalSplitterBrain[2];
            for (int i = 0; i < pair.Length; i++)
            {
                var spot = DropSpots.Stand(at, at + side * (i == 0 ? 1f : -1f) * AbyssalSplitterBrain.SplitSpread, 0.25f, 0.5f);
                var obj = Instantiate(splitterPrefab, spot, Quaternion.LookRotation(parent.transform.forward));
                var child = obj.GetComponent<AbyssalSplitterBrain>();
                AbyssalSplitterBrain.SpawningSplitling = true;
                try { obj.Spawn(destroyWithScene: true); }
                finally { AbyssalSplitterBrain.SpawningSplitling = false; }
                child.ServerScale(parent.ScaledPlayers, parent.Depth);
                child.ServerAggroNearest();
                spawned.Add(obj);
                if (inRoom) spawnRoom[child] = roomId;
                pair[i] = child;
            }
            pair[0].ServerPair(pair[1]);
            pair[1].ServerPair(pair[0]);
        }

        public AbyssalSplitterBrain ServerMergeSplitlings(AbyssalSplitterBrain a, AbyssalSplitterBrain b)
        {
            if (splitterPrefab == null || a == null || b == null) return null;
            bool inRoom = spawnRoom.TryGetValue(a, out int roomId);
            var at = (a.transform.position + b.transform.position) / 2f;
            int players = a.ScaledPlayers, depth = a.Depth;
            a.NetworkObject.Despawn();
            b.NetworkObject.Despawn();
            var obj = Instantiate(splitterPrefab, at, Quaternion.identity);
            obj.Spawn(destroyWithScene: true);
            var merged = obj.GetComponent<AbyssalSplitterBrain>();
            merged.NoLoot = true;
            merged.Merged = true;
            merged.MergeRpc(at);
            merged.ServerScale(players, depth);
            merged.GetComponent<Combat.Health>().ServerSetFraction(AbyssalSplitterBrain.MergeHealth);
            merged.ServerAggroNearest();
            spawned.Add(obj);
            if (inRoom) spawnRoom[merged] = roomId;
            return merged;
        }
    }
}
