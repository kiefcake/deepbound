using Deepbound.Classes;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Progression
{
    public partial class PlayerProgress
    {
        public const byte HeirloomNone = 0, HeirloomStowed = 1, HeirloomDrawnState = 2;
        public const float HeirloomSwapSeconds = 0.6f;

        public readonly NetworkVariable<byte> HeirloomState = new NetworkVariable<byte>();

        public bool HasHeirloom => HeirloomState.Value != HeirloomNone;
        public bool HeirloomDrawn => HeirloomState.Value == HeirloomDrawnState;

        private float nextHeirloomSwap;
        private FirstPersonMotor heirloomMotor;
        private PlayerLife heirloomLife;

        private void Update()
        {
            if (!IsOwner || !HasHeirloom || !UI.Binds.Down(UI.Bind.Heirloom) || Time.time < nextHeirloomSwap) return;
            if (heirloomMotor == null) TryGetComponent(out heirloomMotor);
            if (heirloomLife == null) TryGetComponent(out heirloomLife);
            if (heirloomMotor == null || !heirloomMotor.ActionsReady || heirloomLife == null || !heirloomLife.CanAct) return;
            nextHeirloomSwap = Time.time + HeirloomSwapSeconds;
            SwapHeirloomRpc();
        }

        [Rpc(SendTo.Server)]
        private void SwapHeirloomRpc()
        {
            if (!HasHeirloom) return;
            HeirloomState.Value = HeirloomDrawn ? HeirloomStowed : HeirloomDrawnState;
        }

        public bool ServerGiveHeirloom()
        {
            if (!IsServer || HasHeirloom || !Heirlooms.Has(ClassId.Value)) return false;
            HeirloomState.Value = HeirloomDrawnState;
            return true;
        }
    }
}
