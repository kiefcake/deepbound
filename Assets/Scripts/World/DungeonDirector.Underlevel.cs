using Deepbound.Loot;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        public const int UndervaultChests = 2;

        [SerializeField] private NetworkObject wardStonePrefab;

        private void SpawnWardStone(DungeonLayout.Room room)
        {
            var spot = room.FeatureSpots[0];
            var face = room.Center - spot;
            face.y = 0f;
            Spawn(wardStonePrefab, spot, Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? face : Vector3.forward));
        }

        private void SpawnAnnexChest(DungeonLayout.Room room)
        {
            var at = room.FeatureSpots[0];
            var face = room.Center - at;
            face.y = 0f;
            var rot = Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? face : Vector3.forward);
            var chest = Spawn(chestPrefab, DropSpots.ClearForChest(at, rot, room), rot);
            chest.GetComponent<Chest>().SetLootPrefab(lootPrefab);
            spawned.Add(chest);
        }

        public void ServerWardsKindled()
        {
            var hub = Layout?.Undervault;
            if (hub == null || chestPrefab == null) return;
            for (int i = 0; i < UndervaultChests && i < hub.FeatureSpots.Count; i++)
            {
                var at = hub.FeatureSpots[i * 2 % hub.FeatureSpots.Count];
                var face = hub.Center - at;
                face.y = 0f;
                var rot = Quaternion.LookRotation(face);
                var chest = Spawn(chestPrefab, DropSpots.ClearForChest(at, rot, hub), rot);
                chest.GetComponent<Chest>().SetLootPrefab(lootPrefab);
                spawned.Add(chest);
            }
            var relicAt = hub.FeatureSpots.Count > 1 ? hub.FeatureSpots[1] : hub.Center;
            ServerDropLoot(relicAt + Vector3.up * 0.4f, LootKind.Relic, (int)Relics.Random(), settle: false);
            ServerDropLoot((hub.FeatureSpots.Count > 3 ? hub.FeatureSpots[3] : hub.Center) + Vector3.up * 0.4f, LootKind.Sigil, 1, settle: false);
            WardsKindledRpc(hub.Center);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void WardsKindledRpc(Vector3 at)
        {
            Art.Sfx.Play(Art.Sound.Toll, at + Vector3.up * 3f, 1f, 0.8f);
            Art.Vfx.Flash(at + Vector3.up * 3f, WardStone.WardFire, 5f, 20f, 0.8f);
            UI.GameHud.ShowTitleCard("THE UNDERVAULT OPENS", "Four wards burn below", WardStone.WardFire);
        }
    }
}
