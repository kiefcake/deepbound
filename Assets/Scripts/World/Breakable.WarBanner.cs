using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Enemies;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class Breakable
    {
        public const float BannerHealth = 80f, BannerTierHealth = 18f, BannerPartyHealth = 0.3f, BannerRadius = 7f, BannerBuffSeconds = 0.9f, BannerPulse = 0.4f, BannerStagger = 2f;
        public static readonly Color BannerGold = new Color(1f, 0.78f, 0.25f);

        private float nextBannerTick;
        private Renderer bannerRing;

        public StandardBearerBrain BannerBearer { get; set; }

        public bool IsWarBanner => Type.Value == Kind.WarBanner;

        private float BannerMax(int players, float tier) => (BannerHealth + BannerTierHealth * tier) * (1f + BannerPartyHealth * (players - 1));

        private void SetUpWarBanner()
        {
            if (TryGetComponent<CapsuleCollider>(out var cap))
            {
                cap.radius = 0.32f;
                cap.height = 3.4f;
                cap.center = new Vector3(0f, 1.7f, 0f);
                health.InvalidateBody();
            }
        }

        private void TickWarBanner()
        {
            if (bannerRing != null) ArtLibrary.SetGlow(bannerRing, BannerGold * (0.6f + 0.25f * Mathf.Sin(Time.time * 3f)));
            if (!IsServer || broken || Time.time < nextBannerTick) return;
            nextBannerTick = Time.time + BannerPulse;
            var at = transform.position;
            foreach (var e in EnemyBrain.All)
            {
                if (e == null || e.IsDead || !e.IsSpawned) continue;
                var d = e.transform.position - at;
                d.y = 0f;
                if (d.sqrMagnitude <= BannerRadius * BannerRadius) e.ServerBanner(BannerBuffSeconds);
            }
        }

        private void ServerBreakWarBanner()
        {
            if (BannerBearer != null && !BannerBearer.IsDead) BannerBearer.ServerStun(BannerStagger);
            BannerFallRpc();
            NetworkObject.Despawn();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BannerFallRpc()
        {
            var at = transform.position + Vector3.up * 1.8f;
            Sfx.Play(Sound.Shatter, at, 0.9f, 0.8f);
            Sfx.Play(Sound.Slam, transform.position, 0.6f, 1.1f);
            Vfx.Embers(at, 22, BannerGold, 5f, 0.06f, 0.9f);
            Vfx.Smoke(transform.position + Vector3.up * 0.4f, 3, 0.7f, 1.6f);
        }

        private void BuildWarBanner()
        {
            var art = MeshKit.Pivot(transform, "BannerArt", Vector3.zero);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f;
                var stone = MeshKit.Part(art, "Cairn", MeshKit.Box(new Vector3(0.34f, 0.26f, 0.3f)), Mat.StoneWall, Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.12f, 0.24f), new Vector3(0f, a, 0f));
                ArtLibrary.Tint(stone.GetComponent<Renderer>(), new Color(0.4f, 0.38f, 0.36f));
            }
            MeshKit.Part(art, "Pole", MeshKit.Cylinder(0.04f, 0.034f, 3.5f, 6), Mat.Wood, Vector3.zero);
            MeshKit.Part(art, "Spike", MeshKit.Lathe("warBannerSpike", new[] { new Vector2(0.06f, 0f), new Vector2(0.04f, 0.16f), new Vector2(0f, 0.4f) }, 4), Mat.Steel, new Vector3(0f, 3.5f, 0f));
            MeshKit.Part(art, "Crossbar", MeshKit.Box(new Vector3(1.3f, 0.06f, 0.06f)), Mat.Gold, new Vector3(0f, 3.2f, 0f));
            var red = new Color(0.52f, 0.08f, 0.1f);
            ArtLibrary.Tint(MeshKit.Part(art, "Cloth", MeshKit.Box(new Vector3(1.1f, 1.7f, 0.03f)), Mat.Cloth, new Vector3(0f, 2.3f, 0f)).GetComponent<Renderer>(), red);
            foreach (float side in new[] { -1f, 1f })
                ArtLibrary.Tint(MeshKit.Part(art, "Tail", MeshKit.Box(new Vector3(0.5f, 0.6f, 0.03f)), Mat.Cloth, new Vector3(side * 0.3f, 1.2f, 0f), new Vector3(0f, 0f, side * 10f)).GetComponent<Renderer>(), red * 0.85f);
            var sigil = MeshKit.Part(art, "Sigil", MeshKit.Box(new Vector3(0.34f, 0.5f, 0.04f)), Mat.Glow, new Vector3(0f, 2.35f, 0f));
            ArtLibrary.SetGlow(sigil.GetComponent<Renderer>(), BannerGold * 0.9f);
            bannerRing = MeshKit.Part(art, "BannerRing", MeshKit.Lathe("warBannerRing", new[] { new Vector2(0.97f, 0f), new Vector2(1f, 0.02f), new Vector2(0.97f, 0.04f) }, 44, false),
                Mat.Glow, Vector3.up * 0.06f, Vector3.zero, new Vector3(BannerRadius, 1f, BannerRadius)).GetComponent<Renderer>();
            bannerRing.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ArtLibrary.SetGlow(bannerRing, BannerGold * 0.7f);
        }
    }
}
