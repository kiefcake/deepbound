using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        public const int DescentDeepChestAct = 2;

        private void SpawnDescentChests(DungeonLayout.Room room, int depth)
        {
            int count = Act(depth) >= DescentDeepChestAct ? 3 : 2;
            var (bottom, _) = room.Tiers[room.Tiers.Count - 1];
            var middle = new Vector3(bottom.center.x, 0f, bottom.center.y);
            for (int i = 0; i < count; i++)
            {
                var at = room.FeatureSpots[i];
                var face = middle - at;
                face.y = 0f;
                var rot = face.sqrMagnitude > 0.01f ? Quaternion.LookRotation(face) : Quaternion.identity;
                var chest = Spawn(chestPrefab, DropSpots.ClearForChest(at, rot, room), rot);
                chest.GetComponent<Chest>().SetLootPrefab(lootPrefab);
                spawned.Add(chest);
            }
        }
    }
}
