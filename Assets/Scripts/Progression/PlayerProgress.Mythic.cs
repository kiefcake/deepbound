using Deepbound.Art;
using Deepbound.Loot;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Progression
{
    public partial class PlayerProgress
    {
        private float nextWisp, nextWispMote, wispAngle;

        private void MythicTick()
        {
            if (!HasRelic(Relic.WispLantern)) return;
            if (IsServer && Time.time >= nextWisp)
            {
                nextWisp = Time.time + MythicRelics.WispEvery;
                if (TryGetComponent<Player.PlayerLife>(out var life) && life.CanAct) MythicRelics.ServerWisp(this);
            }
            wispAngle += Time.deltaTime * 2.4f;
            if (Time.time < nextWispMote) return;
            nextWispMote = Time.time + 0.05f;
            Vfx.Speck(WispAt, Relics.GemColor(Relic.WispLantern));
        }

        private Vector3 WispAt => transform.position + new Vector3(Mathf.Cos(wispAngle) * 0.9f, 1.75f + Mathf.Sin(wispAngle * 2.3f) * 0.15f, Mathf.Sin(wispAngle) * 0.9f);

        [Rpc(SendTo.ClientsAndHost)]
        public void WispFxRpc(Vector3 at)
        {
            var c = Relics.GemColor(Relic.WispLantern);
            var from = WispAt;
            AbilityFx.Streak(from, at, c, 0.5f, 0.3f);
            Vfx.Embers(at, 8, c, 3f, 0.05f, 0.5f);
            Vfx.Flash(at, c, 1.6f, 4f, 0.15f);
            Sfx.Play(Sound.Fire, at, 0.35f, 1.7f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        public void HungerFxRpc(Vector3 at, int stacks)
        {
            var c = Classes.Weapons.MarkColor(Classes.WeaponMark.Ravenous);
            AbilityFx.Streak(at, transform.position + Vector3.up * 1.2f, c, 0.3f + 0.1f * stacks, 0.35f);
            Vfx.Embers(transform.position + Vector3.up * 1.1f, 3 + stacks * 2, c, 2f, 0.05f, 0.6f);
            if (IsOwner) Sfx.Play(Sound.Heartbeat, transform.position, 0.25f + 0.08f * stacks, 0.9f + 0.06f * stacks);
        }

        [Rpc(SendTo.ClientsAndHost)]
        public void SplitFxRpc(Vector3 from, Vector3 to)
        {
            var c = Classes.Weapons.MarkColor(Classes.WeaponMark.Splitting);
            AbilityFx.Streak(from, to, c, 0.45f, 0.25f);
            ClassFx.RogueNick(to, 0.5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        public void GambleFxRpc(Vector3 at, float roll)
        {
            var c = Relics.GemColor(Relic.GamblersBones);
            UI.GameHud.ShowCombo(at + Vector3.up * 0.5f, "x" + roll.ToString("0.0"), c);
            Vfx.Embers(at, 10, c, 4f, 0.05f, 0.5f);
            Sfx.Play(Sound.Dice, at, 0.5f, 1.2f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        public void DominoFxRpc(Vector3 at, int depth)
        {
            var c = Relics.GemColor(Relic.DominoSkull);
            ClassFx.Shards(at, Vector3.up, 6, c, 6f, 0.09f);
            ClassFx.Shock(Vfx.Floor(at), MythicRelics.DominoRadius, c, 0.6f, 0.35f);
            Vfx.Flash(at, c, 2f, 5f, 0.2f);
            Sfx.Play(Sound.BoneBreak, at, 0.7f, 0.8f + 0.12f * depth);
        }

        [Rpc(SendTo.ClientsAndHost)]
        public void LodestoneFxRpc(Vector3 at, Vector3[] pulled)
        {
            var c = Relics.GemColor(Relic.LodestoneHeart);
            foreach (var p in pulled) ClassFx.Tether(p, at, c, 0.04f, 0.5f);
            Vfx.Ring(Vfx.Floor(at) + Vector3.up * 0.05f, MythicRelics.LodestoneReach * 0.5f, c, 0.5f);
            Sfx.Play(Sound.Chain, at, 0.7f, 0.7f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        public void ThornsFxRpc(Vector3 at)
        {
            var c = Relics.GemColor(Relic.MartyrsThorns);
            ClassFx.Cracks(at, MythicRelics.ThornsRadius * 0.6f, 9, c, 1.5f);
            Vfx.IceSpikes(at, MythicRelics.ThornsRadius * 0.5f, 10, c);
            Sfx.Play(Sound.Shatter, at, 0.6f, 0.7f);
        }
    }
}
