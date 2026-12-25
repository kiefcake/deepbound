using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class VigilCandle : Interactable
    {
        public static new readonly List<VigilCandle> All = new List<VigilCandle>();
        public const float SnuffRange = 1.6f, KeptRadius = 22f;
        public const int PerVigil = 4;

        public readonly NetworkVariable<byte> Vigil = new NetworkVariable<byte>();
        public readonly NetworkVariable<bool> Lit = new NetworkVariable<bool>();
        public readonly NetworkVariable<bool> Kept = new NetworkVariable<bool>();

        private Transform flame, ring;
        private Light glow;
        private float nextSnuffCheck;
        public override float Range => 2.2f;

        public override string Prompt(PlayerProgress who)
        {
            if (Lit.Value) return null;
            int lit = 0;
            foreach (var c in All) if (c != null && c.Vigil.Value == Vigil.Value && c.Lit.Value) lit++;
            return "Light the vigil candle  (" + lit + " / " + PerVigil + " burning - light them all for a blessing; the dead snuff them)";
        }

        protected override void ServerUse(PlayerProgress who) => ServerLight(who);

        public void ServerLight(PlayerProgress who)
        {
            if (Lit.Value) return;
            Lit.Value = true;
            LightFxRpc();
            int lit = 0;
            var vigil = new List<VigilCandle>();
            foreach (var c in All) if (c != null && c.Vigil.Value == Vigil.Value) { vigil.Add(c); if (c.Lit.Value) lit++; }
            if (lit < PerVigil || vigil.Count < PerVigil) return;

            foreach (var c in vigil) c.Kept.Value = true;
            var centre = Vector3.zero;
            foreach (var c in vigil) centre += c.transform.position;
            centre /= vigil.Count;
            foreach (var p in PlayerLife.All)
            {
                if (p == null || p.Downed.Value || Vector3.Distance(p.transform.position, centre) > KeptRadius) continue;
                p.Health.ServerHeal(p.Health.Max.Value * 0.25f);
                var prog = p.GetComponent<PlayerProgress>();
                if (prog.ActiveBlessing.Value == 0)
                {
                    var pick = new[] { Blessing.Wrath, Blessing.Bulwark, Blessing.Swiftness, Blessing.Vigor }[Random.Range(0, 4)];
                    prog.ServerBless(pick);
                }
                else DungeonDirector.Instance?.ServerDropEmbers(p.transform.position + Vector3.up * 0.5f, 10);
            }
            KeptRpc(centre);
        }

        private void Update()
        {
            if (flame != null && Lit.Value)
            {
                float f = 0.9f + Mathf.PerlinNoise(Time.time * 7f, NetworkObjectId * 0.37f) * 0.25f;
                flame.localScale = new Vector3(1f, f, 1f);
                if (glow != null) glow.intensity = 1.1f * f;
            }
            if (!IsServer || !Lit.Value || Kept.Value || Time.time < nextSnuffCheck) return;
            nextSnuffCheck = Time.time + 0.3f;
            foreach (var e in Enemies.EnemyBrain.All)
            {
                if (e == null || e.IsDead) continue;
                var d = e.transform.position - transform.position; d.y = 0f;
                if (d.magnitude > SnuffRange) continue;
                Lit.Value = false;
                SnuffRpc();
                break;
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void LightFxRpc()
        {
            Sfx.Play(Sound.Fire, transform.position + Vector3.up * 1.4f, 0.6f, 1.6f);
            Vfx.Flash(transform.position + Vector3.up * 1.5f, new Color(1f, 0.75f, 0.4f), 2f, 4f, 0.3f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SnuffRpc()
        {
            Vfx.Smoke(transform.position + Vector3.up * 1.5f, 2, 0.15f, 1.4f);
            Sfx.Play(Sound.Whisper, transform.position + Vector3.up * 1.4f, 0.8f, 0.9f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void KeptRpc(Vector3 centre)
        {
            var gold = new Color(1f, 0.85f, 0.5f);
            Sfx.Play(Sound.Toll, centre + Vector3.up * 2f, 0.8f, 1.5f);
            Sfx.Play(Sound.Revive, centre + Vector3.up, 0.8f, 1.2f);
            Vfx.Flash(centre + Vector3.up * 2f, gold, 5f, 14f, 0.6f);
            UI.GameHud.ShowTitleCard("THE VIGIL IS KEPT", "Mended, and blessed for this floor", gold);
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            All.Add(this);

            var iron = PropKit.DarkIron;
            for (int i = 0; i < 3; i++)
            {
                var q = Quaternion.Euler(0f, i * 120f, 0f);
                PropKit.Bar(transform, "Foot", q * new Vector3(0f, 0.16f, 0.03f), q * new Vector3(0f, 0.03f, 0.24f), 0.035f, Mat.Steel, iron);
                PropKit.Put(transform, "Toe", ItemKit.Torus(0.04f, 0.011f, 12, 5, 260f), Mat.Steel, iron * 1.1f, q * new Vector3(0f, 0.04f, 0.27f), (q * Quaternion.Euler(0f, 0f, 90f)).eulerAngles);
            }
            PropKit.Put(transform, "Stem", MeshKit.Lathe("vigilStem", new[]
            {
                new Vector2(0f, 0.12f), new Vector2(0.06f, 0.12f), new Vector2(0.07f, 0.17f), new Vector2(0.03f, 0.22f), new Vector2(0.022f, 0.45f), new Vector2(0.045f, 0.5f), new Vector2(0.045f, 0.54f),
                new Vector2(0.022f, 0.58f), new Vector2(0.02f, 0.9f), new Vector2(0.04f, 0.95f), new Vector2(0.026f, 1f), new Vector2(0.03f, 1.06f), new Vector2(0f, 1.06f),
            }, 10, false), Mat.Steel, iron * 1.15f, Vector3.zero);
            PropKit.Put(transform, "Pan", MeshKit.Lathe("vigilPan", new[] { new Vector2(0f, 1.04f), new Vector2(0.05f, 1.05f), new Vector2(0.15f, 1.1f), new Vector2(0.165f, 1.125f), new Vector2(0.15f, 1.12f), new Vector2(0f, 1.11f) }, 14, false),
                Mat.Steel, iron * 1.2f, Vector3.zero);
            PropKit.Put(transform, "Spill", ItemKit.Orb(1f, 12, 6), Mat.Cloth, PropKit.Wax * 0.95f, Vector3.up * 1.115f, Vector3.zero, new Vector3(0.12f, 0.012f, 0.11f));
            PropKit.Candle(transform, "Candle", Vector3.up * 1.12f, 0.33f, 0.068f, PropKit.Wax, 5);
            MeshKit.MergeParts(transform);
            flame = MeshKit.Pivot(transform, "FlamePivot", Vector3.up * 1.47f);
            PropKit.Glow(flame, "Flame", MeshKit.Lathe("vigilFlame", new[] { new Vector2(0f, 0f), new Vector2(0.03f, 0.025f), new Vector2(0.034f, 0.05f), new Vector2(0.016f, 0.1f), new Vector2(0f, 0.14f) }, 8, false), new Color(1f, 0.7f, 0.3f) * 2f, Vector3.zero);
            ring = MeshKit.Part(transform, "LitRing", MeshKit.Cylinder(0.55f, 0.55f, 0.006f, 16), Mat.Glow, Vector3.up * 0.01f).transform;
            ArtLibrary.SetGlow(ring.GetComponent<Renderer>(), new Color(1f, 0.75f, 0.35f) * 0.35f);
            ring.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glow = new GameObject("VigilLight").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = Vector3.up * 1.6f;
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.72f, 0.4f);
            glow.range = 4.5f;
            glow.shadows = LightShadows.None;
            Lit.OnValueChanged += (_, on) => Show(on);
            Kept.OnValueChanged += (_, on) => { if (on && ring != null) ArtLibrary.SetGlow(ring.GetComponent<Renderer>(), new Color(1f, 0.85f, 0.5f) * 0.8f); };
            Show(Lit.Value);
        }

        private void Show(bool on)
        {
            if (flame != null) flame.gameObject.SetActive(on);
            if (ring != null) ring.gameObject.SetActive(on);
            if (glow != null) glow.enabled = on;
        }

        public override void OnNetworkDespawn() { All.Remove(this); base.OnNetworkDespawn(); }
        public override void OnDestroy() { All.Remove(this); base.OnDestroy(); }
    }
}
