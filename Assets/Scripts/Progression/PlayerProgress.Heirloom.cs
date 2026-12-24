using Deepbound.Classes;
using Deepbound.Loot;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Progression
{
    public partial class PlayerProgress
    {
        public readonly NetworkVariable<ulong> Rack = new NetworkVariable<ulong>();
        public readonly NetworkVariable<byte> EquipSlot = new NetworkVariable<byte>();
        public readonly NetworkVariable<ushort> EquippedItem = new NetworkVariable<ushort>();

        public int EquippedId => Weapons.IdOf(EquippedItem.Value);
        public int EquippedRarity => Weapons.RarityOf(EquippedItem.Value);
        public bool HeirloomDrawn => EquippedId != 0 && EquippedId == Weapons.HeirloomId(ClassId.Value);
        public bool AltWeaponDrawn => EquippedId != 0 && !HeirloomDrawn && Weapons.Fits(EquippedItem.Value, ClassId.Value);
        public bool ClassWeaponHeld => !HeirloomDrawn && !AltWeaponDrawn;
        public bool HasWeapon => Rack.Value != 0;
        public float WeaponRarityMultiplier => HeirloomDrawn || AltWeaponDrawn ? Weapons.RarityDamage(EquippedRarity) : 1f;

        public ushort RackAt(int i) => (ushort)((Rack.Value >> (16 * i)) & 0xFFFF);

        private float nextWeaponSwap, drawLockUntil, serverDrawUntil;
        private ushort seenEquipped;
        private FirstPersonMotor weaponMotor;
        private PlayerLife weaponLife;

        public bool Drawing => Time.time < drawLockUntil;

        private void Update()
        {
            if (IsServer) ServerAutoForgeTick();
            MythicTick();
            if (!IsOwner) return;
            if (seenEquipped != EquippedItem.Value)
            {
                seenEquipped = EquippedItem.Value;
                drawLockUntil = Time.time + Weapons.SwapSeconds;
            }
            UI.Binds.PrimarySuppressed = AltWeaponDrawn || Drawing;
            if (weaponMotor == null) TryGetComponent(out weaponMotor);
            if (weaponLife == null) TryGetComponent(out weaponLife);
            if (weaponMotor == null || weaponLife == null) return;
            bool ready = weaponMotor.ActionsReady && weaponLife.CanAct;
            if (ready && HasWeapon && UI.Binds.Down(UI.Bind.Heirloom) && Time.time >= nextWeaponSwap)
            {
                nextWeaponSwap = Time.time + Weapons.SwapSeconds;
                if (TryGetComponent<NetworkPlayer>(out var swapper)) swapper.ViewModelLower();
                CycleWeaponRpc();
            }
            if (ready) AltWeaponTick();
        }

        private void OnDisable()
        {
            if (IsOwner) UI.Binds.PrimarySuppressed = false;
        }

        public void RequestEquip(int slot)
        {
            if (Time.time < nextWeaponSwap) return;
            nextWeaponSwap = Time.time + Weapons.SwapSeconds;
            if (TryGetComponent<NetworkPlayer>(out var swapper)) swapper.ViewModelLower();
            EquipRpc((byte)slot);
        }

        [Rpc(SendTo.Server)]
        private void CycleWeaponRpc()
        {
            for (int step = 1; step <= Weapons.RackSize + 1; step++)
            {
                int s = (EquipSlot.Value + step) % (Weapons.RackSize + 1);
                if (s != 0 && RackAt(s - 1) == 0) continue;
                ServerEquip(s);
                return;
            }
        }

        [Rpc(SendTo.Server)]
        private void EquipRpc(byte slot) => ServerEquip(slot);

        public bool ServerEquip(int slot)
        {
            if (!IsServer || slot < 0 || slot > Weapons.RackSize || (slot > 0 && RackAt(slot - 1) == 0)) return false;
            EquipSlot.Value = (byte)slot;
            ServerRefreshEquipped();
            return true;
        }

        private void ServerRefreshEquipped()
        {
            ushort item = EquipSlot.Value == 0 ? (ushort)0 : RackAt(EquipSlot.Value - 1);
            if (item != 0 && !Weapons.Fits(item, ClassId.Value)) item = 0;
            bool swapped = EquippedItem.Value != item;
            if (swapped) serverDrawUntil = Time.time + Weapons.SwapSeconds * 0.8f;
            EquippedItem.Value = item;
            if (swapped) ServerOnWeaponSwap();
        }

        private void ServerSetRack(int i, ushort item)
        {
            ulong v = Rack.Value & ~(0xFFFFul << (16 * i));
            Rack.Value = v | ((ulong)item << (16 * i));
        }

        public bool ServerGiveWeapon(ushort item)
        {
            if (!IsServer || item == 0 || !Weapons.Fits(item, ClassId.Value)) return false;
            for (int i = 0; i < Weapons.RackSize; i++)
            {
                if (RackAt(i) != 0) continue;
                ServerSetRack(i, item);
                WeaponGainedRpc(item, RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp));
                return true;
            }
            return false;
        }

        public bool ServerGiveRolled(int depth) => ServerGiveWeapon(Weapons.Roll(ClassId.Value, depth));

        [Rpc(SendTo.SpecifiedInParams)]
        private void WeaponGainedRpc(ushort item, RpcParams p)
        {
            int id = Weapons.IdOf(item);
            var glow = Weapons.Glow(id);
            var mark = Weapons.MarkOf(item);
            if (mark != WeaponMark.None) glow = Weapons.MarkColor(mark);
            UI.GameHud.ShowTitleCard(mark != WeaponMark.None ? "MYTHIC WEAPON" : Weapons.RarityName(Weapons.RarityOf(item)).ToUpperInvariant() + " WEAPON", Weapons.Label(item), glow);
            UI.GameHud.Pickup("weapon" + item, 1, " " + Weapons.Label(item), glow, Weapons.Describe(id) + (mark != WeaponMark.None ? " " + Weapons.MarkDescribe(mark) : "") + " " + UI.Binds.Live(UI.Bind.Heirloom) + " cycles weapons.");
        }

        [Rpc(SendTo.Server)]
        public void DropWeaponRpc(byte slot) => ServerDropWeapon(slot);

        public LootDrop ServerDropWeapon(int slot)
        {
            var dd = World.DungeonDirector.Instance;
            if (!IsServer || dd == null || slot < 1 || slot > Weapons.RackSize) return null;
            ushort item = RackAt(slot - 1);
            if (item == 0) return null;
            ServerSetRack(slot - 1, 0);
            if (EquipSlot.Value == slot) EquipSlot.Value = 0;
            ServerRefreshEquipped();
            var at = transform.position + transform.forward * 1.1f + Vector3.up * 0.3f;
            var drop = dd.ServerDropLootGet(at, LootKind.Heirloom, item, transform.position, settle: true, fixedSum: true);
            if (drop != null) drop.SetDownBy = NetworkObjectId;
            return drop;
        }

        public void ServerResetWeapons()
        {
            Rack.Value = 0;
            EquipSlot.Value = 0;
            EquippedItem.Value = 0;
        }
    }
}
