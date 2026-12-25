using Deepbound.Combat;
using Deepbound.Loot;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Progression
{
    public partial class PlayerProgress
    {
        private const float BondCueGap = 1.5f;

        private float swapStrikeUntil, bondCueReadyAt;
        private bool magpieCurioSpent;

        public void ServerOnWeaponSwap()
        {
            if (!IsServer || !HasRelic(Relic.QuickdrawTassel)) return;
            swapStrikeUntil = Time.time + RelicProcs.SwapWindow;
            RelicBurstFxRpc((byte)Relic.QuickdrawTassel, transform.position + Vector3.up * 0.9f, 1f);
        }

        public bool ServerConsumeSwapStrike()
        {
            if (Time.time > swapStrikeUntil) return false;
            swapStrikeUntil = 0f;
            return true;
        }

        public void ServerOnDodgeRelics()
        {
            if (!HasRelic(Relic.DancersTether)) return;
            float amount = RelicProcs.TetherShield * RelicPower(Relic.DancersTether);
            health.ServerShield(health.Max.Value * amount, RelicProcs.TetherSeconds);
            Health ally = null;
            float best = RelicProcs.TetherRange;
            foreach (var pl in PlayerLife.All)
            {
                if (pl == null || pl.gameObject == gameObject || pl.Downed.Value) continue;
                float d = Vector3.Distance(pl.transform.position, transform.position);
                if (d < best) { best = d; ally = pl.Health; }
            }
            if (ally != null)
            {
                ally.ServerShield(ally.Max.Value * amount, RelicProcs.TetherSeconds);
                RelicLinkFxRpc((byte)Relic.DancersTether, transform.position + Vector3.up, ally.transform.position + Vector3.up);
            }
            RelicBurstFxRpc((byte)Relic.DancersTether, transform.position, 1.2f);
            ServerRelicFired(Relic.DancersTether);
        }

        public bool ServerMagpieSpareCurio()
        {
            if (!IsServer || !HasRelic(Relic.MagpiesRing) || magpieCurioSpent) return false;
            magpieCurioSpent = true;
            MagpieFired();
            return true;
        }

        public bool ServerMagpieRefill(Flasks pouch)
        {
            if (!IsServer || !HasRelic(Relic.MagpiesRing) || pouch.CurioHeld == Curio.None) return false;
            int full = Curios.Charges(pouch.CurioHeld);
            if (pouch.CurioCharges.Value >= full) return false;
            pouch.CurioCharges.Value = (byte)full;
            MagpieFired();
            return true;
        }

        private void MagpieFired()
        {
            RelicBurstFxRpc((byte)Relic.MagpiesRing, transform.position + Vector3.up * 1.1f, 0.8f);
            ServerRelicFired(Relic.MagpiesRing);
        }

        public void ServerResetFloorRelics() => magpieCurioSpent = false;

        public void ServerBondCue(PlayerProgress other)
        {
            if (Time.time < bondCueReadyAt) return;
            bondCueReadyAt = Time.time + BondCueGap;
            RelicLinkFxRpc((byte)Relic.BondLocket, transform.position + Vector3.up * 1.2f, other.transform.position + Vector3.up * 1.2f);
            if (HasRelic(Relic.BondLocket)) ServerRelicFired(Relic.BondLocket);
            else other.ServerRelicFired(Relic.BondLocket);
        }

        [Rpc(SendTo.Owner)]
        public void RestoreManaRpc(float fraction)
        {
            if (!TryGetComponent<NetworkPlayer>(out var np) || np.ActiveKit == null) return;
            np.ActiveKit.RestoreResource(fraction);
            Art.Vfx.Embers(transform.position + Vector3.up * 1.2f, 6, Relics.GemColor(Relic.WellspringCup), 2.5f, 0.04f, 0.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        public void RelicBurstFxRpc(byte relic, Vector3 at, float radius)
        {
            var c = Relics.GemColor((Relic)relic);
            if (TryGetComponent<Player.NetworkPlayer>(out var charmed)) charmed.RelicGesture();
            Art.Vfx.Ring(at, radius, c, 0.35f);
            Art.Vfx.Embers(at + Vector3.up * 0.3f, 8, c, 3f, 0.04f, 0.5f);
            Art.Sfx.Play(Art.Sound.Relic, at, 0.45f, 1.3f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RelicLinkFxRpc(byte relic, Vector3 from, Vector3 to)
        {
            var c = Relics.GemColor((Relic)relic);
            if (TryGetComponent<Player.NetworkPlayer>(out var charmed)) charmed.RelicGesture();
            for (int i = 0; i <= 4; i++) Art.Vfx.Embers(Vector3.Lerp(from, to, i / 4f), 2, c, 0.6f, 0.05f, 0.5f);
            Art.Vfx.Ring(to - Vector3.up, 0.9f, c, 0.35f);
        }
    }
}
