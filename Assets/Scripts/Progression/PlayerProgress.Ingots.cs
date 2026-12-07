using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Progression
{
    public partial class PlayerProgress
    {
        public const int MaxIngots = 9;
        public static readonly Color IngotColor = new Color(0.78f, 0.84f, 0.95f);

        public readonly NetworkVariable<byte> Ingots = new NetworkVariable<byte>();

        public void ServerAddIngots(int amount)
        {
            if (!IsServer || amount <= 0) return;
            Ingots.Value = (byte)Mathf.Min(MaxIngots, Ingots.Value + amount);
        }
    }
}
