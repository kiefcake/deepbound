using Deepbound.Art;
using Deepbound.Loot;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public partial class EnemyBrain
    {
        public readonly NetworkVariable<byte> CarriedKey = new NetworkVariable<byte>();
        public KeyKind KeyHeld => (KeyKind)CarriedKey.Value;

        private const float JingleRange = 11f;
        private Transform keyVisual;
        private float nextJingle;

        public void ServerGiveKey(KeyKind kind) => CarriedKey.Value = (byte)kind;

        public void ServerDropKey()
        {
            if (!IsServer || CarriedKey.Value == 0) return;
            var kind = KeyHeld;
            CarriedKey.Value = 0;
            World.DungeonDirector.Instance?.ServerDropLoot(transform.position + Vector3.up * 0.6f + transform.right * 0.6f, LootKind.Key, (int)kind, transform.position);
        }

        private void WatchKey()
        {
            CarriedKey.OnValueChanged += (_, now) => ShowKey((KeyKind)now);
            ShowKey(KeyHeld);
        }

        private void ShowKey(KeyKind kind)
        {
            if (keyVisual != null) Destroy(keyVisual.gameObject);
            keyVisual = null;
            if (kind == KeyKind.None || Rig == null || Rig.Hips == null) return;
            keyVisual = MeshKit.Pivot(Rig.Hips, "BeltKey", new Vector3(0.21f, -0.06f, 0.1f), new Vector3(0f, 20f, 180f));
            CharacterArt.BuildKey(keyVisual, kind, 1.8f);
            SpriteGlow.Attach(keyVisual, "star_06", new Vector3(0f, 0.15f, 0f), 0.55f, Curios.KeyColor(kind), 60f, 0.6f);
        }

        private void TickKeyJingle()
        {
            if (keyVisual == null || IsDead || Time.time < nextJingle) return;
            nextJingle = Time.time + Random.Range(1.6f, 2.6f);
            var cam = ViewCamera.Current;
            if (cam != null && Vector3.Distance(cam.transform.position, transform.position) < JingleRange)
                Sfx.Play(Sound.Chain, keyVisual.position, 0.28f, 1.9f);
        }
    }
}
