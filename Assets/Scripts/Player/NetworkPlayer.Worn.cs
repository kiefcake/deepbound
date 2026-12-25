using Deepbound.Art;
using Deepbound.Loot;
using UnityEngine.Rendering;

namespace Deepbound.Player
{
    public partial class NetworkPlayer
    {
        private readonly WornLoadout wornLoadout = new WornLoadout();
        private Flasks pouchRef;
        private bool wornDirty;

        private Flasks Pouch => pouchRef != null ? pouchRef : (pouchRef = GetComponent<Flasks>());

        public WornCensus WornNow => WornItems.Census(Rig);

        private void HookWorn()
        {
            progress.RelicsChanged += MarkWorn;
            if (Pouch == null) return;
            Pouch.CurioSlot.OnValueChanged += MarkWorn;
            Pouch.Keys.OnValueChanged += MarkWorn;
        }

        private void UnhookWorn()
        {
            progress.RelicsChanged -= MarkWorn;
            if (Pouch == null) return;
            Pouch.CurioSlot.OnValueChanged -= MarkWorn;
            Pouch.Keys.OnValueChanged -= MarkWorn;
        }

        public static ShadowCastingMode WornShadows(bool owner, bool shown) => !owner ? ShadowCastingMode.Off : shown ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;

        private void MarkWorn() => wornDirty = true;

        private void MarkWorn(byte before, byte now) => wornDirty = true;

        private void DressWorn()
        {
            wornDirty = false;
            if (Rig == null) return;
            wornLoadout.RelicCount = 0;
            for (int i = 0; i < progress.RelicCount; i++) wornLoadout.Add(progress.RelicAt(i));
            wornLoadout.Curio = Pouch != null ? Pouch.CurioHeld : Curio.None;
            wornLoadout.Keys = Pouch != null ? Pouch.Keys.Value : (byte)0;
            wornLoadout.Trinket = TrinketCos.Value;
            WornItems.Dress(Rig, wornLoadout, WornShadows(IsOwner, selfShown && selfShownRig == Rig));
        }
    }
}
