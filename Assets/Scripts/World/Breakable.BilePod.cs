using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class Breakable
    {
        public const float PodHealth = 45f, PodTierHealth = 12f, PodPartyHealth = 0.3f, PodHatch = 1.3f, PodLife = 9f, PodPoison = 3f;
        private static readonly Color PodHide = new Color(0.36f, 0.42f, 0.16f), PodRoot = new Color(0.2f, 0.16f, 0.1f);
        private static readonly List<PatternShot> Spray = new List<PatternShot>();

        private readonly List<Renderer> podPores = new List<Renderer>();
        private Transform podSac;
        private float podBornAt, nextSpray;
        private int sprayStep;

        public ulong PodBearer { get; set; }
        public float PodDamage { get; set; }
        public float PodPoisonDps { get; set; }
        public int SprayVolleys => sprayStep;

        private static float PodMax(int players, float tier) => (PodHealth + PodTierHealth * tier) * (1f + PodPartyHealth * (players - 1));

        private void SetUpBilePod()
        {
            podBornAt = Time.time;
            nextSpray = Time.time + PodHatch;
            gameObject.AddComponent<HitWobble>();
            if (!TryGetComponent<CapsuleCollider>(out var cap)) return;
            cap.radius = 0.5f;
            cap.height = 1.5f;
            cap.center = new Vector3(0f, 0.75f, 0f);
            health.InvalidateBody();
        }

        private void TickBilePod()
        {
            float age = Time.time - podBornAt;
            if (podSac != null)
            {
                float swell = Mathf.SmoothStep(0.35f, 1f, age / PodHatch), beat = Mathf.Sin(Time.time * 9f) * 0.05f;
                podSac.localScale = new Vector3(swell + beat, swell - beat, swell + beat);
            }
            foreach (var pore in podPores) ArtLibrary.SetGlow(pore, Arrows.HostileRed * Mathf.Lerp(0.3f, 1.6f, age / PodHatch));
            if (!IsServer || broken) return;
            if (age >= PodLife)
            {
                broken = true;
                PodBurstRpc();
                NetworkObject.Despawn();
                return;
            }
            if (Time.time < nextSpray) return;
            nextSpray += BulletPatterns.SpiralInterval;
            BulletPatterns.Spiral(transform.position, transform.eulerAngles.y, sprayStep, Spray);
            foreach (var shot in Spray)
            {
                var from = shot.Direction * 3f;
                Arrows.ServerFireShot(shot, PodDamage, PodBearer, victim =>
                {
                    if (victim.Tag("Bile pod").ServerDamage(PodDamage, victim.Center - from, PodBearer) > 0f && victim.TryGetComponent<PlayerDebuffs>(out var deb)) deb.ServerPoison(PodPoison, PodPoisonDps);
                });
            }
            SprayRpc((ushort)sprayStep++);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SprayRpc(ushort step)
        {
            BulletPatterns.Spiral(transform.position, transform.eulerAngles.y, step, Spray);
            foreach (var shot in Spray) Arrows.ShowShot(shot, ProjectileKind.Bile);
            if (step % 2 == 0) Sfx.Play(Sound.Slime, transform.position + Vector3.up, 0.45f, 1.5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void PodBurstRpc()
        {
            Sfx.Play(Sound.Splash, transform.position + Vector3.up, 0.9f, 0.6f);
            Vfx.Embers(transform.position + Vector3.up * 0.8f, 18, new Color(0.45f, 0.85f, 0.2f), 4f, 0.07f, 0.8f);
        }

        private void BuildBilePod()
        {
            var art = MeshKit.Pivot(transform, "PodArt", Vector3.zero);
            var roots = MeshKit.Pivot(art, "Roots", Vector3.zero);
            for (int i = 0; i < 6; i++)
            {
                var turn = Quaternion.Euler(0f, i * 60f + 12f, 0f);
                BeastKit.Put(roots, "Root", BeastKit.Claw(0.95f + i % 3 * 0.16f, 0.1f, 75f), Mat.Leather, PodRoot, turn * new Vector3(0f, 0.2f, 0.2f), new Vector3(48f, i * 60f + 12f, 0f));
            }
            MeshKit.MergeParts(roots);
            podSac = MeshKit.Pivot(art, "Sac", Vector3.up * 0.25f);
            var skin = MeshKit.Pivot(podSac, "Skin", Vector3.zero);
            BeastKit.Put(skin, "Bulb", BeastKit.Blob("bilePodBulb", new Vector3(0.46f, 0.6f, 0.46f), 14, 10, Swell), Mat.Skin, PodHide, Vector3.up * 0.55f);
            for (int i = 0; i < 6; i++)
                BeastKit.Put(skin, "Vein", Vein(i), Mat.Leather, PodRoot * 1.5f, Vector3.up * 0.55f, new Vector3(0f, i * 60f + 30f, 0f));
            for (int i = 0; i < 9; i++)
            {
                var at = Quaternion.Euler(-35f + i * 53f % 70f, i * 137f, 0f) * Vector3.forward;
                BeastKit.Put(skin, "Boil", BeastKit.Ball(0.05f + i % 3 * 0.018f, 8, 6), Mat.Skin, PodHide * 1.5f, Vector3.up * 0.55f + Vector3.Scale(at, new Vector3(0.46f, 0.6f, 0.46f)));
            }
            for (int i = 0; i < 5; i++)
                BeastKit.Put(skin, "Lip", BeastKit.Claw(0.42f, 0.09f, -60f), Mat.Leather, PodRoot * 1.8f, Vector3.up * 1.08f + Quaternion.Euler(0f, i * 72f, 0f) * Vector3.forward * 0.1f, new Vector3(-55f, i * 72f, 0f));
            MeshKit.MergeParts(skin);
            podPores.Clear();
            for (int i = 0; i < BulletPatterns.SpiralArms; i++)
            {
                var turn = Quaternion.Euler(0f, i * 360f / BulletPatterns.SpiralArms, 0f);
                podPores.Add(BeastKit.Lit(podSac, "Pore", BeastKit.Egg(new Vector3(0.12f, 0.15f, 0.07f), 8, 6), Arrows.HostileRed * 0.3f, turn * new Vector3(0f, 0.65f, 0.45f), new Vector3(0f, turn.eulerAngles.y, 0f)));
            }
        }

        private static Mesh Vein(int seed)
        {
            const int steps = 9;
            var points = new Vector3[steps];
            var radii = new float[steps];
            for (int i = 0; i < steps; i++)
            {
                float up = Mathf.Lerp(-70f, 72f, i / (steps - 1f)) * Mathf.Deg2Rad, sway = Mathf.Sin(i * 1.4f + seed) * 0.12f;
                points[i] = new Vector3(Mathf.Sin(sway) * Mathf.Cos(up) * 0.48f, Mathf.Sin(up) * 0.61f, Mathf.Cos(sway) * Mathf.Cos(up) * 0.48f);
                radii[i] = Mathf.Lerp(0.045f, 0.016f, i / (steps - 1f));
            }
            return BeastKit.Tube("bilePodVein" + seed, points, radii, 5);
        }

        private static Vector3 Swell(Vector3 p)
        {
            float ridge = 1f + 0.09f * Mathf.Cos(Mathf.Atan2(p.x, p.z) * 5f) * (1f - Mathf.Abs(p.y) / 0.6f);
            return new Vector3(p.x * ridge, p.y, p.z * ridge);
        }
    }
}
