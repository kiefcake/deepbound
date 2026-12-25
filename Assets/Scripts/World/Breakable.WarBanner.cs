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
            var stand = MeshKit.Pivot(art, "Stand", Vector3.zero);
            var stoneTone = new Color(0.4f, 0.38f, 0.36f);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 51.4f;
                PropKit.Put(stand, "Cairn", PropKit.Rock(i + 3), Mat.StoneWall, stoneTone * (0.85f + (i % 3) * 0.1f), Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.1f, 0.27f), new Vector3(0f, a, 0f), new Vector3(0.36f, 0.26f, 0.32f));
            }
            for (int i = 0; i < 3; i++)
                PropKit.Put(stand, "Cairn", PropKit.Rock(i + 9), Mat.StoneWall, stoneTone, Quaternion.Euler(0f, i * 120f + 30f, 0f) * new Vector3(0f, 0.3f, 0.14f), new Vector3(0f, i * 120f, 0f), new Vector3(0.26f, 0.2f, 0.24f));
            PropKit.Put(stand, "Pole", ItemKit.Tube(0.042f, 0.034f, 3.5f, 6), Mat.Wood, PropKit.DarkOak, Vector3.zero);
            foreach (float y in new[] { 0.45f, 1.35f, 3.05f }) PropKit.Put(stand, "PoleBand", ItemKit.Tube(0.05f, 0.05f, 0.06f, 8), Mat.Steel, PropKit.Iron, Vector3.up * y);
            PropKit.Put(stand, "Socket", ItemKit.Tube(0.055f, 0.045f, 0.18f, 8), Mat.Gold, PropKit.Brass, Vector3.up * 3.45f);
            PropKit.Put(stand, "Spike", MeshKit.Lathe("warBannerHead", new[] { new Vector2(0f, 0f), new Vector2(0.03f, 0f), new Vector2(0.075f, 0.12f), new Vector2(0.05f, 0.24f), new Vector2(0f, 0.46f) }, 4), Mat.Steel, PropKit.Iron * 1.4f, Vector3.up * 3.62f, new Vector3(0f, 45f, 0f), new Vector3(1f, 1f, 0.3f));
            foreach (float s in new[] { -1f, 1f })
                PropKit.Put(stand, "Lug", ItemKit.Thorn(0.025f, 0.16f), Mat.Steel, PropKit.Iron * 1.4f, new Vector3(s * 0.06f, 3.66f, 0f), new Vector3(0f, 0f, s * -70f));
            PropKit.Block(stand, "Crossbar", new Vector3(1.3f, 0.05f, 0.05f), Mat.Wood, PropKit.DarkOak, new Vector3(0f, 3.2f, 0f), default, 0.012f);
            foreach (float s in new[] { -1f, 1f })
            {
                PropKit.Put(stand, "BarCap", ItemKit.Orb(0.045f, 10, 6), Mat.Gold, PropKit.Brass, new Vector3(s * 0.67f, 3.2f, 0f));
                PropKit.Put(stand, "BarTip", ItemKit.Thorn(0.02f, 0.1f), Mat.Gold, PropKit.Brass, new Vector3(s * 0.7f, 3.2f, 0f), new Vector3(0f, 0f, s * -90f));
                PropKit.Links(stand, "Cord", new Vector3(s * 0.55f, 3.18f, 0f), new Vector3(s * 0.06f, 3.42f, 0f), 0.02f, PropKit.Brass * 0.8f);
            }
            MeshKit.MergeParts(stand);
            var red = new Color(0.52f, 0.08f, 0.1f);
            var cloth = MeshKit.Pivot(art, "Cloth", Vector3.zero);
            for (int k = 0; k < 6; k++)
            {
                float x = -0.46f + k * 0.184f, wave = Mathf.Sin(k * 1.3f) * 0.035f;
                PropKit.Put(cloth, "Fold", PropKit.Bevel(new Vector3(0.19f, 1.7f, 0.025f), 0.008f), Mat.Cloth, red * (k % 2 == 0 ? 1f : 0.86f), new Vector3(x, 2.3f, wave), new Vector3(0f, (k % 2 == 0 ? 14f : -14f), 0f));
            }
            for (int k = 0; k < 12; k++)
                PropKit.Put(cloth, "Loop", ItemKit.Torus(0.035f, 0.01f, 10, 4), Mat.Cloth, red * 0.8f, new Vector3(-0.5f + k * 0.0909f, 3.17f, 0f), new Vector3(0f, 90f, 0f));
            PropKit.Block(cloth, "Hem", new Vector3(1.14f, 0.07f, 0.04f), Mat.Gold, BannerGold * 0.7f, new Vector3(0f, 3.12f, 0f), default, 0.01f);
            PropKit.Block(cloth, "Hem", new Vector3(1.14f, 0.05f, 0.04f), Mat.Gold, BannerGold * 0.7f, new Vector3(0f, 1.47f, 0f), default, 0.01f);
            foreach (float s in new[] { -1f, 1f })
            {
                PropKit.Put(cloth, "Tail", PropKit.Extrude("bannerTail", new[] { new Vector2(-0.26f, 0.3f), new Vector2(0.26f, 0.3f), new Vector2(0.26f, -0.15f), new Vector2(0f, -0.38f), new Vector2(-0.26f, -0.15f) }, 0.025f), Mat.Cloth, red * 0.85f,
                    new Vector3(s * 0.29f, 1.15f, 0f), new Vector3(0f, 90f, s * 8f));
                PropKit.Put(cloth, "Tail", PropKit.Bevel(new Vector3(0.53f, 0.035f, 0.035f), 0.008f), Mat.Gold, BannerGold * 0.7f, new Vector3(s * 0.29f, 1.44f, 0f), new Vector3(0f, 0f, s * 8f));
                ItemKit.Tassel(cloth, "Tassel", new Vector3(s * 0.29f, 0.79f, 0f), 0.16f, BannerGold * 0.75f, BannerGold * 0.6f);
            }
            foreach (float z in new[] { -0.045f, 0.045f })
                PropKit.Put(cloth, "Border", ItemKit.Torus(0.27f, 0.014f, 24, 4), Mat.Gold, BannerGold * 0.75f, new Vector3(0f, 2.35f, z), new Vector3(90f, 0f, 0f), new Vector3(1f, 1f, 1.35f));
            MeshKit.MergeParts(cloth);
            foreach (float z in new[] { -0.05f, 0.05f })
            {
                var sigil = MeshKit.Part(art, "Sigil", PropKit.Extrude("bannerSigil", new[] { new Vector2(0f, 0.27f), new Vector2(0.17f, 0.1f), new Vector2(0.17f, -0.08f), new Vector2(0f, -0.27f), new Vector2(-0.17f, -0.08f), new Vector2(-0.17f, 0.1f) }, 0.02f),
                    Mat.Glow, new Vector3(0f, 2.35f, z), new Vector3(0f, 90f, 0f));
                ArtLibrary.SetGlow(sigil.GetComponent<Renderer>(), BannerGold * 0.9f);
            }
            bannerRing = MeshKit.Part(art, "BannerRing", MeshKit.Lathe("warBannerRing", new[] { new Vector2(0.97f, 0f), new Vector2(1f, 0.02f), new Vector2(0.97f, 0.04f) }, 44, false),
                Mat.Glow, Vector3.up * 0.06f, Vector3.zero, new Vector3(BannerRadius, 1f, BannerRadius)).GetComponent<Renderer>();
            bannerRing.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ArtLibrary.SetGlow(bannerRing, BannerGold * 0.7f);
        }
    }
}
