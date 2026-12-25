using Deepbound.Loot;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        [SerializeField] private NetworkObject triptychPrefab;

        private const float TriptychRadius = 0.62f, TriptychHeight = 0.9f;

        public NetworkObject LootPrefab => lootPrefab;

        public Triptych ServerOfferRelics(Vector3 at, Vector3? from = null, bool settle = true, Vector3? face = null)
        {
            if (!IsServer) return null;
            if (triptychPrefab == null)
            {
                ServerDropLoot(at, LootKind.Relic, (int)Relics.Random(), from, settle);
                return null;
            }
            var place = settle ? Occupancy.Claim(DropSpots.Settle(from ?? at, at), TriptychRadius, null, TriptychHeight) : at;
            if (!settle) Occupancy.Add(place, TriptychRadius);
            var obj = Instantiate(triptychPrefab, place, Facing(place, face));
            var triptych = obj.GetComponent<Triptych>();
            triptych.ServerRoll();
            obj.Spawn(destroyWithScene: true);
            return triptych;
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
