using Deepbound.Classes;
using Deepbound.Loot;
using Unity.Netcode;

namespace Deepbound.Progression
{
    public partial class PlayerProgress
    {
        public readonly NetworkVariable<byte> UltRank = new NetworkVariable<byte>(1);
        public readonly NetworkVariable<byte> UltChoice = new NetworkVariable<byte>();

        public int UltPick(int tier) => tier < 1 || UltRank.Value < tier + 1 ? 0 : ((UltChoice.Value >> (tier - 1)) & 1) + 1;

        public bool UltA(int tier) => UltPick(tier) == 1;

        public bool UltB(int tier) => UltPick(tier) == 2;

        public bool CanMeltSigil => Sigils.Value > 0 && Rank(AbilitySlot.Q) >= AbilityRanks.MaxRank && Rank(AbilitySlot.E) >= AbilityRanks.MaxRank && UltRank.Value >= UltimateRanks.MaxRank;

        public float UltChargeRate => 1f + UltimateRanks.ChargePerRank * (UltRank.Value - 1);

        [Rpc(SendTo.Server)]
        public void EmpowerUltRpc(bool optionB) => ServerEmpowerUltimate(optionB);

        public bool ServerEmpowerUltimate(bool optionB)
        {
            if (!IsServer || !AtRunewright || UltRank.Value >= UltimateRanks.MaxRank) return false;
            int cost = UltimateRanks.SigilCost(UltRank.Value);
            if (Sigils.Value < cost) return false;
            Sigils.Value -= cost;
            int tier = UltRank.Value;
            UltRank.Value++;
            int bit = 1 << (tier - 1);
            UltChoice.Value = (byte)(optionB ? UltChoice.Value | bit : UltChoice.Value & ~bit);
            StonesFxRpc();
            UltEmpoweredRpc(UltRank.Value, (byte)tier, optionB);
            return true;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void UltEmpoweredRpc(byte rank, byte tier, bool optionB)
        {
            var opt = UltimateRanks.Get(ClassId.Value, tier, optionB);
            UI.GameHud.Feed(name + "'s " + Player.Ultimates.Name(ClassId.Value) + " reaches rank " + rank + ": " + opt.Name.ToUpperInvariant(), LootInfo.SigilColor);
        }
    }
}
