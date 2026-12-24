using Deepbound.Classes;
using UnityEngine;

namespace Deepbound.Progression
{
    public partial class PlayerProgress
    {
        private static bool AutoForge => !World.DungeonDirector.TestMode;
        private const float AutoForgeEvery = 0.5f;
        private float nextAutoForge;

        public int PendingChoices
        {
            get
            {
                int n = 0;
                if (WeaponLevel.Value >= WeaponPaths.PathLevel && WeaponPath.Value == 0) n++;
                if (OpenEdgeSlot >= 0) n++;
                if (RankReady(AbilitySlot.Q)) n++;
                if (RankReady(AbilitySlot.E)) n++;
                if (UltRank.Value < UltimateRanks.MaxRank && Sigils.Value >= UltimateRanks.SigilCost(UltRank.Value)) n++;
                return n;
            }
        }

        public bool WeaponChoicePending => (WeaponLevel.Value >= WeaponPaths.PathLevel && WeaponPath.Value == 0) || OpenEdgeSlot >= 0;

        private bool RankReady(AbilitySlot slot)
        {
            int rank = Rank(slot);
            return BoughtRank(slot) < AbilityRanks.MaxRank && rank < AbilityRanks.MaxRank && Sigils.Value >= AbilityRanks.SigilCost(rank);
        }

        private void ServerAutoForgeTick()
        {
            if (!AutoForge || Time.time < nextAutoForge || !World.DungeonDirector.InLobby || World.DungeonDirector.Instance == null) return;
            nextAutoForge = Time.time + AutoForgeEvery;
            ServerAutoForge();
        }

        public bool ServerAutoForge()
        {
            if (!IsServer) return false;
            int level0 = WeaponLevel.Value, hones0 = Hones.Value;
            while (CannotTemperReason() == null && ServerUpgradeWeapon()) { }
            while (CannotHoneReason() == null && ServerHone()) { }
            if (WeaponLevel.Value == level0 && Hones.Value == hones0) return false;
            var anvil = World.Anvil.Reach(transform.position);
            if (anvil != null) anvil.ForgeFxRpc(WeaponLevel.Value);
            return true;
        }
    }
}
