using Deepbound.Loot;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        [SerializeField] private NetworkObject triptychPrefab;

        private const float TriptychGap = 1.3f;

        public NetworkObject LootPrefab => lootPrefab;

        public Triptych ServerOfferRelics(Vector3 at, Vector3? from = null, bool settle = true, Vector3? face = null)
        {
            if (!IsServer) return null;
            if (triptychPrefab == null)
            {
                ServerDropLoot(at, LootKind.Relic, (int)Relics.Random(), from, settle);
                return null;
            }
            var place = at;
            if (settle)
            {
                place = DropSpots.Settle(from ?? at, at);
                place = DropSpots.ClearForChest(place, Facing(place, face));
                for (int k = 0; k < 8 && Crowded(place); k++)
                    place = DropSpots.Settle(at, at + Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * (1.4f + 0.4f * (k / 4)));
            }
            var obj = Instantiate(triptychPrefab, place, Facing(place, face));
            var triptych = obj.GetComponent<Triptych>();
            triptych.ServerRoll();
            obj.Spawn(destroyWithScene: true);
            return triptych;
        }

        private static bool Crowded(Vector3 at)
        {
            foreach (var i in Interactable.All)
                if (i is Triptych t && t.Open && (t.transform.position - at).sqrMagnitude < TriptychGap * TriptychGap) return true;
            return false;
        }

        private static Quaternion Facing(Vector3 at, Vector3? face)
        {
            var target = face;
            if (target == null)
            {
                float best = float.MaxValue;
                foreach (var life in PlayerLife.All)
                {
                    if (life == null) continue;
                    float d = (life.transform.position - at).sqrMagnitude;
                    if (d < best) { best = d; target = life.transform.position; }
                }
            }
            var to = (target ?? at + Vector3.forward) - at;
            to.y = 0f;
            return to.sqrMagnitude > 0.01f ? Quaternion.LookRotation(to) : Quaternion.identity;
        }
    }
}
