using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Enemies;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class OilSlick : NetworkBehaviour
    {
        public static readonly List<OilSlick> All = new List<OilSlick>();
        private readonly List<OilSlick> spreadTo = new List<OilSlick>();
        private readonly List<Health> burning = new List<Health>();
        public const float Radius = 2.4f, BurnSeconds = 9f, Tick = 0.5f, SpreadDelay = 0.6f;

        public const float EnemyShare = 0.05f, PlayerShare = 0.045f;

        public readonly NetworkVariable<bool> Lit = new NetworkVariable<bool>();
        private float litAt = -100f, nextTick, spreadAt = -1f;
        private ulong litBy = ulong.MaxValue;
        private Transform pool, rim;
        private Light glow;
        private float nextFlame, nextTorchCheck;

        public bool Burning => Lit.Value;
        public bool Contains(Vector3 p, float slack = 0f)
        {
            var d = p - transform.position;
            return Mathf.Abs(d.y) < 1.6f && new Vector2(d.x, d.z).magnitude <= Radius + slack;
        }

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            BuildVisual();
            Lit.OnValueChanged += (_, on) => { if (on) LitFx(); };
            if (Lit.Value) LitFx();
        }

        public override void OnNetworkDespawn() { All.Remove(this); base.OnNetworkDespawn(); }
        public override void OnDestroy() { All.Remove(this); base.OnDestroy(); }

        public void ServerIgnite(ulong by)
        {
            if (!IsServer || Lit.Value) return;
            Lit.Value = true;
            litAt = Time.time;
            litBy = by;
            nextTick = Time.time + 0.2f;
            spreadAt = Time.time + SpreadDelay;
        }

        public static void ServerIgniteAt(Vector3 at, ulong by, float slack = 0f)
        {
            foreach (var s in All.ToArray())
                if (s != null && s.IsSpawned && !s.Lit.Value && s.Contains(at, slack)) s.ServerIgnite(by);
        }

        public static bool BurningAt(Vector3 at)
        {
            foreach (var s in All) if (s != null && s.Lit.Value && s.Contains(at)) return true;
            return false;
        }

        private void Update()
        {
            if (Lit.Value) LocalFire();
            if (IsServer && !Lit.Value && Time.time >= nextTorchCheck)
            {
                nextTorchCheck = Time.time + 0.25f;
                foreach (var c in Carryable.All)
                    if (c is HandTorch && c.Carried && Contains(c.transform.position - Vector3.up * 1.1f, 0.2f)) { ServerIgnite(c.Carrier.Value); break; }
            }
            if (!IsServer || !Lit.Value) return;
            if (Time.time - litAt > BurnSeconds) { EmberOutRpc(); NetworkObject.Despawn(); return; }
            if (spreadAt > 0f && Time.time >= spreadAt)
            {
                spreadAt = -1f;
                spreadTo.Clear();
                spreadTo.AddRange(All);
                foreach (var other in spreadTo)
                    if (other != null && other != this && !other.Lit.Value && Vector3.Distance(other.transform.position, transform.position) < Radius * 2f + 0.3f)
                        other.ServerIgnite(litBy);
            }
            if (Time.time < nextTick) return;
            nextTick = Time.time + Tick;
            float tier = DungeonDirector.Tier(DungeonDirector.Layout != null ? DungeonDirector.Layout.Depth : 0);
            burning.Clear();
            burning.AddRange(Health.All);
            foreach (var h in burning)
            {
                if (h == null || !h.IsAlive || !Contains(h.transform.position)) continue;
                if (h.Team == Team.Enemies)
                {
                    bool boss = h.TryGetComponent<BossBrain>(out _);
                    float dmg = Mathf.Max(8f + 5f * tier, h.Max.Value * EnemyShare * (boss ? 0.2f : 1f));
                    h.Tag("Burning oil").ServerDamage(dmg, transform.position, litBy);
                    h.ServerScorch(1.5f, litBy);
                }
                else if (h.Team == Team.Players)
                {
                    h.Tag("Burning oil").ServerDamage(h.Max.Value * PlayerShare + h.Defense * Health.DefenseWeight, transform.position);
                }
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void EmberOutRpc()
        {
            FxSprite.Scorch(transform.position + Vector3.up * 0.03f, Radius * 0.9f);
            Vfx.Smoke(transform.position + Vector3.up * 0.3f, 6, Radius * 0.6f, 2.5f);
        }

        private void BuildVisual()
        {
            int seed = (int)(NetworkObjectId % 97);
            pool = MeshKit.Part(transform, "Oil", PropKit.Puddle(Radius * 1.08f, seed, 0.014f, 32), Mat.Dark, Vector3.up * 0.012f, new Vector3(0f, seed * 37f, 0f)).transform;
            ArtLibrary.Tint(pool.GetComponent<Renderer>(), new Color(0.04f, 0.035f, 0.03f));
            pool.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var rng = new System.Random((int)(NetworkObjectId * 7919));
            var stain = new GameObject("Stains").transform;
            stain.SetParent(transform, false);
            for (int i = 0; i < 7; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = Radius * (0.95f + (float)rng.NextDouble() * 0.35f);
                PropKit.Put(stain, "Drop", PropKit.Puddle(0.08f + (float)rng.NextDouble() * 0.14f, seed + i, 0.008f, 14), Mat.Dark, new Color(0.05f, 0.04f, 0.035f), new Vector3(Mathf.Cos(a) * r, 0.01f, Mathf.Sin(a) * r), new Vector3(0f, i * 53f, 0f));
            }
            for (int i = 0; i < 5; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = (float)rng.NextDouble() * Radius * 0.6f;
                PropKit.Glow(stain, "Sheen", PropKit.Puddle(0.16f + (float)rng.NextDouble() * 0.2f, seed + 20 + i, 0.004f, 16), new Color(0.32f, 0.28f, 0.2f) * 0.14f,
                    new Vector3(Mathf.Cos(a) * r, 0.026f, Mathf.Sin(a) * r), new Vector3(0f, i * 71f, 0f), new Vector3(1f, 1f, 0.5f + (float)rng.NextDouble() * 0.4f));
            }
            MeshKit.MergeParts(stain);
            rim = MeshKit.Part(transform, "Rim", PropKit.Puddle(Radius * 1.16f, seed, 0.004f, 32), Mat.Glow, Vector3.up * 0.008f, new Vector3(0f, seed * 37f, 0f)).transform;
            ArtLibrary.SetGlow(rim.GetComponent<Renderer>(), new Color(1f, 0.45f, 0.1f) * 0.9f);
            rim.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rim.gameObject.SetActive(false);
        }

        private void LitFx()
        {
            if (rim != null) rim.gameObject.SetActive(true);
            if (pool != null) ArtLibrary.Tint(pool.GetComponent<Renderer>(), new Color(0.12f, 0.05f, 0.02f));
            if (glow == null)
            {
                glow = new GameObject("OilFire").AddComponent<Light>();
                glow.transform.SetParent(transform, false);
                glow.transform.localPosition = Vector3.up * 0.9f;
                glow.type = LightType.Point;
                glow.color = new Color(1f, 0.55f, 0.2f);
                glow.range = Radius * 3f;
                glow.shadows = LightShadows.None;
            }
            Sfx.Play(Sound.Fire, transform.position + Vector3.up * 0.5f, 1f, 0.8f);
            Vfx.Flash(transform.position + Vector3.up * 0.6f, new Color(1f, 0.55f, 0.2f), 4f, Radius * 3f, 0.4f);
        }

        private void LocalFire()
        {
            if (glow != null) glow.intensity = 2.2f + Mathf.PerlinNoise(Time.time * 6f, NetworkObjectId) * 1.4f;
            if (Application.isBatchMode || Time.time < nextFlame) return;
            var cam = ViewCamera.Current;
            if (cam == null || (cam.transform.position - transform.position).sqrMagnitude > 45f * 45f) return;
            nextFlame = Time.time + 0.07f;
            var off = Random.insideUnitCircle * Radius * 0.9f;
            var at = transform.position + new Vector3(off.x, 0.15f, off.y);
            FxSprite.Billboard(Random.value < 0.5f ? "fire_01" : "flame_03", at, Vector3.up * Random.Range(1.2f, 2.2f), Random.Range(0.5f, 0.8f),
                Random.Range(0.5f, 0.8f), Random.Range(0.9f, 1.4f), new Color(1f, 0.55f, 0.2f, 0.9f), Random.Range(-60f, 60f));
        }
    }
}
