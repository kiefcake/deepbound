using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class WardStone : Interactable
    {
        public static new readonly List<WardStone> All = new List<WardStone>();
        public const int Count = 4;
        public const float GuardRadius = 9f;
        public const float ArtScale = 1.35f;
        public static readonly Color WardFire = new Color(0.45f, 0.8f, 1f);

        public readonly NetworkVariable<bool> Lit = new NetworkVariable<bool>();

        private Transform flame;
        private Renderer runes;
        private Light glow;

        public override float Range => 2.4f;

        public static int Burning
        {
            get
            {
                int n = 0;
                foreach (var w in All) if (w != null && w.Lit.Value) n++;
                return n;
            }
        }

        public override string Prompt(PlayerProgress who)
        {
            if (Lit.Value) return null;
            return Guarded() ? "The ward's guardians still stand" : "Kindle the ward  (" + Burning + " / " + Count + " burning)";
        }

        private bool Guarded()
        {
            foreach (var e in Enemies.EnemyBrain.All)
            {
                if (e == null || e.IsDead) continue;
                var d = e.transform.position - transform.position;
                if (Mathf.Abs(d.y) < 3f && new Vector2(d.x, d.z).magnitude < GuardRadius) return true;
            }
            return false;
        }

        protected override void ServerUse(PlayerProgress who)
        {
            if (Lit.Value || Guarded()) return;
            Lit.Value = true;
            KindleFxRpc(Burning);
            if (Burning >= Count) DungeonDirector.Instance?.ServerWardsKindled();
        }

        public void ServerDebugKindle()
        {
            if (!IsServer || Lit.Value) return;
            Lit.Value = true;
            if (Burning >= Count) DungeonDirector.Instance?.ServerWardsKindled();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void KindleFxRpc(int burning)
        {
            var top = transform.position + Vector3.up * 1.9f;
            Sfx.Play(Sound.Fire, top, 0.8f, 0.8f);
            Sfx.Play(Sound.Toll, top, 0.5f, 1.2f + 0.15f * burning);
            Vfx.Flash(top, WardFire, 3f, 6f, 0.35f);
            Vfx.Ring(transform.position + Vector3.up * 0.05f, 2.2f, WardFire, 0.7f);
            UI.GameHud.Feed("A ward kindles  (" + burning + " / " + Count + ")", WardFire);
        }

        private void Update()
        {
            if (flame == null || !Lit.Value) return;
            float f = 0.85f + Mathf.PerlinNoise(Time.time * 5f, NetworkObjectId * 0.31f) * 0.3f;
            flame.localScale = new Vector3(1f, f, 1f);
            if (glow != null) glow.intensity = 1.6f * f;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            All.Add(this);
            var art = MeshKit.Pivot(transform, "WardArt", Vector3.zero);
            art.localScale = Vector3.one * ArtScale;
            MeshKit.Part(art, "Plinth", MeshKit.Box(new Vector3(1.1f, 0.3f, 1.1f)), Mat.StoneWall, Vector3.up * 0.15f);
            MeshKit.Part(art, "Shaft", MeshKit.Lathe("wardShaft", new[]
            {
                new Vector2(0.38f, 0f), new Vector2(0.3f, 0.2f), new Vector2(0.26f, 1.3f), new Vector2(0.4f, 1.5f), new Vector2(0.42f, 1.62f), new Vector2(0f, 1.66f),
            }, 8), Mat.StoneWall, Vector3.up * 0.3f);
            var band = MeshKit.Part(art, "Runes", MeshKit.Cylinder(0.285f, 0.275f, 0.5f, 8), Mat.Glow, Vector3.up * 0.75f);
            runes = band.GetComponent<Renderer>();
            flame = MeshKit.Pivot(art, "WardFlame", Vector3.up * 1.96f);
            var fire = MeshKit.Part(flame, "Flame", MeshKit.Lathe("wardFlame", new[] { new Vector2(0f, 0f), new Vector2(0.2f, 0.12f), new Vector2(0.14f, 0.38f), new Vector2(0f, 0.62f) }, 8), Mat.Glow, Vector3.zero);
            ArtLibrary.SetGlow(fire.GetComponent<Renderer>(), WardFire * 1.6f);
            SpriteGlow.Attach(flame, "flare_01", Vector3.up * 0.25f, 1.4f, new Color(WardFire.r, WardFire.g, WardFire.b, 0.6f), 30f, 0.15f);
            glow = new GameObject("WardLight").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = Vector3.up * 2.2f * ArtScale;
            glow.type = LightType.Point;
            glow.color = WardFire;
            glow.range = 8f;
            glow.shadows = LightShadows.None;
            Lit.OnValueChanged += (_, on) => Show(on);
            Show(Lit.Value);
        }

        private void Show(bool on)
        {
            if (flame != null) flame.gameObject.SetActive(on);
            if (glow != null) glow.enabled = on;
            if (runes != null) ArtLibrary.SetGlow(runes, on ? WardFire * 0.9f : new Color(0.12f, 0.16f, 0.2f));
        }

        public override void OnNetworkDespawn() { All.Remove(this); base.OnNetworkDespawn(); }
        public override void OnDestroy() { All.Remove(this); base.OnDestroy(); }
    }
}
