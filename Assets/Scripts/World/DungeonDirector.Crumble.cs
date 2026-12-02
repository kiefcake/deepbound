using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        [SerializeField] private NetworkObject crumblePrefab;

        private CrumbleFloor SpawnCrumble(DungeonLayout.Room room)
        {
            var obj = Instantiate(crumblePrefab, Vector3.zero, Quaternion.identity);
            var floor = obj.GetComponent<CrumbleFloor>();
            floor.RoomId.Value = room.Id;
            obj.Spawn(destroyWithScene: true);
            return floor;
        }

        public CrumbleFloor ServerDebugCrumble(DungeonLayout.Room room) => IsServer && crumblePrefab != null ? SpawnCrumble(room) : null;
    }
}
