using Deepbound.Art;
using Deepbound.Enemies;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Player
{
    public partial class PlayerDebuffs
    {
        public const byte SeizeDrag = 1, SeizePin = 2;
        public const float DragMash = 0.09f, PinMash = 0.05f, PinPartyMash = 0.02f, SeizerHitBreak = 0.34f, RescueRate = 0.5f;
        public const float SeizeLimit = 10f, RescueRange = 2.6f, MashInterval = 0.07f;

        public readonly NetworkVariable<ulong> SeizedBy = new NetworkVariable<ulong>(ulong.MaxValue);
        public readonly NetworkVariable<byte> SeizeKind = new NetworkVariable<byte>();
        public readonly NetworkVariable<float> SeizeStrain = new NetworkVariable<float>();

        private float seizedAt, lastMash, lastRescue, strain;

        public bool Seized => SeizedBy.Value != ulong.MaxValue;
        public bool PinnedDown => Seized && SeizeKind.Value == SeizePin;
        public bool Dragged => Seized && SeizeKind.Value == SeizeDrag;
        public int SeizesBroken { get; private set; }
        public int SeizesRescued { get; private set; }

        public bool AllyCanFree
        {
            get
            {
                foreach (var p in PlayerLife.All)
                    if (p != null && p != life && p.Targetable) return true;
                return false;
            }
        }

        public static PlayerDebuffs PinnedNear(Vector3 from, PlayerLife exclude)
        {
            PlayerDebuffs best = null;
            float bestDist = RescueRange;
            foreach (var p in PlayerLife.All)
            {
                if (p == null || p == exclude || !p.TryGetComponent<PlayerDebuffs>(out var d) || !d.Seized) continue;
                float dist = Vector3.Distance(p.transform.position, from);
                if (dist <= bestDist) { best = d; bestDist = dist; }
            }
            return best;
        }

        public bool ServerSeize(ulong by, byte kind)
        {
            if (!IsServer || Seized || life.Downed.Value || Warded || Unshakable) return false;
            strain = 0f;
            SeizeStrain.Value = 0f;
            seizedAt = Time.time;
            SeizeKind.Value = kind;
            SeizedBy.Value = by;
            return true;
        }

        public void ServerReleaseSeize(ulong by)
        {
            if (IsServer && SeizedBy.Value == by) EndSeize();
        }

        public void ServerSeizerHurt(float dealt, ulong by)
        {
            if (!IsServer || !Seized || dealt <= 0f) return;
            if (by != NetworkObjectId) lastRescue = Time.time;
            AddStrain(SeizerHitBreak);
        }

        private void EndSeize()
        {
            strain = 0f;
            SeizeStrain.Value = 0f;
            SeizeKind.Value = 0;
            SeizedBy.Value = ulong.MaxValue;
        }

        private void AddStrain(float amount)
        {
            strain += amount;
            if (strain >= 1f)
            {
                SeizesBroken++;
                bool ally = Time.time - lastRescue < 0.5f;
                if (ally) SeizesRescued++;
                SeizeBrokenRpc(transform.position + Vector3.up * 1.1f);
                Loot.RelicProcs.StunGrabber(this, SeizedBy.Value);
                EndSeize();
                return;
            }
            if (Mathf.Abs(strain - SeizeStrain.Value) > 0.04f) SeizeStrain.Value = strain;
        }

        private void ServerTickSeize()
        {
            if (!Seized) return;
            bool lost = life.Downed.Value || Time.time - seizedAt > SeizeLimit
                || !NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(SeizedBy.Value, out var holder)
                || !holder.TryGetComponent<EnemyBrain>(out var brain) || brain.IsDead || brain.IsStunned;
            if (lost) { EndSeize(); return; }
            if (Time.time - lastRescue < 0.35f) AddStrain(RescueRate * Time.deltaTime);
        }

        private void OwnerStruggle()
        {
            if (!Seized || !UI.Binds.Down(UI.Bind.Jump)) return;
            MashRpc();
            if (TryGetComponent<NetworkPlayer>(out var np)) np.StruggleMash();
        }

        [Rpc(SendTo.Server)]
        private void MashRpc()
        {
            if (Time.time - lastMash < MashInterval) return;
            lastMash = Time.time;
            ServerStruggle();
        }

        public void ServerStruggle()
        {
            if (IsServer && Seized) AddStrain(PinnedDown ? (AllyCanFree ? PinPartyMash : PinMash) : DragMash);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RescueRpc(NetworkObjectReference who)
        {
            if (!Seized || !who.TryGet(out var o) || !o.TryGetComponent<PlayerLife>(out var r) || r == life || r.Downed.Value) return;
            if (Vector3.Distance(r.transform.position, transform.position) > RescueRange + 0.5f) return;
            lastRescue = Time.time;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SeizeBrokenRpc(Vector3 at)
        {
            Sfx.Play(Sound.BoneBreak, at, 0.9f, 0.9f);
            Vfx.Embers(at, 10, new Color(0.7f, 0.65f, 0.6f), 3.5f, 0.05f, 0.5f);
        }

        private void ReleaseBond(ulong holderId)
        {
            if (TryGetComponent<NetworkPlayer>(out var self) && self.Rig != null) self.Rig.SetBond(BondKind.None, null);
            if (holderId != ulong.MaxValue && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(holderId, out var holder)
                && holder.TryGetComponent<EnemyBrain>(out var seizer) && seizer.Rig != null) seizer.Rig.SetBond(BondKind.None, null);
        }

        private void OnSeizeChanged(ulong previous, ulong now)
        {
            SeizeTether.Detach(transform);
            ReleaseBond(previous);
            if (now == ulong.MaxValue) return;
            if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(now, out var holder))
            {
                bool pin = SeizeKind.Value == SeizePin;
                SeizeTether.Attach(transform, holder.transform, pin);
                if (holder.TryGetComponent<EnemyBrain>(out var seizer) && seizer.Rig != null) seizer.Rig.SetBond(pin ? BondKind.Pinning : BondKind.Hauling, transform);
                if (TryGetComponent<NetworkPlayer>(out var self) && self.Rig != null) self.Rig.SetBond(pin ? BondKind.Pinned : BondKind.Dragged, holder.transform);
            }
            Sfx.Play(Sound.Growl, transform.position + Vector3.up, 0.9f, 0.6f);
            if (IsOwner) UI.GameHud.Feed(SeizeKind.Value == SeizePin ? "Pinned down" : "Seized", new Color(0.85f, 0.4f, 0.35f));
        }
    }
}
