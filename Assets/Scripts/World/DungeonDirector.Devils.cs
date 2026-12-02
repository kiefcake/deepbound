using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        [SerializeField] private NetworkObject impPrefab, fiendPrefab, sundererPrefab, tormentorPrefab;

        public const float MoltenLavaShare = 0.12f, MoltenLavaEvery = 0.4f;

        public static bool MoltenNow => Layout != null && !InLobby && DungeonLayout.Molten(Layout.Depth);

        public static bool InMoltenLava(Vector3 at) => MoltenNow && DungeonLayout.InLavaPool(Layout.RoomAt(at, 0f), at) && !OnCrust(at);

        public static bool LocalInLava
        {
            get
            {
                var me = NetworkPlayer.Local;
                if (me == null || Layout == null || InLobby) return false;
                var at = me.transform.position;
                return InMoltenLava(at) || (InPit && InLava(at));
            }
        }

        private float nextMoltenTick;

        private void TickMoltenLava()
        {
            if (!MoltenNow || Time.time < nextMoltenTick) return;
            nextMoltenTick = Time.time + MoltenLavaEvery;
            foreach (var p in PlayerLife.All)
            {
                if (p == null || !p.Targetable || !InMoltenLava(p.transform.position)) continue;
                p.Health.Unavoidable().ServerDamage(p.Health.Max.Value * MoltenLavaShare, p.transform.position + Vector3.down, ulong.MaxValue);
                LavaBurnRpc(p.transform.position);
            }
        }

        private NetworkObject PickDevil(ref bool hasBrute, ref bool hasNecro, out int pack)
        {
            pack = 1;
            float roll = Random.value;
            if (roll < 0.16f && sundererPrefab != null && !hasBrute) { hasBrute = true; return sundererPrefab; }
            if (roll < 0.32f && tormentorPrefab != null && !hasNecro) { hasNecro = true; return tormentorPrefab; }
            if (roll < 0.64f && impPrefab != null) { pack = Random.value < 0.4f ? 2 : 1; return impPrefab; }
            if (fiendPrefab != null) { pack = Random.value < 0.35f ? 2 : 1; return fiendPrefab; }
            return skeletonPrefab;
        }

        private NetworkObject PickStrayDevil(int act, float tier, ref bool hasBrute, ref bool hasNecro)
        {
            if (act < 2) return null;
            float sunder = sundererPrefab != null && !hasBrute ? 0.025f + 0.008f * tier : 0f;
            float torment = tormentorPrefab != null && !hasNecro ? 0.025f + 0.008f * tier : 0f;
            float roll = Random.value;
            if (roll < sunder) { hasBrute = true; return sundererPrefab; }
            if (roll < sunder + torment) { hasNecro = true; return tormentorPrefab; }
            return null;
        }
    }
}
