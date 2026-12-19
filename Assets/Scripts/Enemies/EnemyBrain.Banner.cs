using Unity.Netcode;

namespace Deepbound.Enemies
{
    public partial class EnemyBrain
    {
        public const float BannerDamage = 1.25f;

        private float bannerUntil;

        protected virtual float RageScale => 1f;

        public bool Bannered => IsServer ? UnityEngine.Time.time < bannerUntil : (FxFlags.Value & 8) != 0;

        public float DamageScale => (Bannered ? BannerDamage : 1f) * RageScale;

        public void ServerBanner(float seconds)
        {
            if (!IsServer || IsDead) return;
            bannerUntil = UnityEngine.Mathf.Max(bannerUntil, UnityEngine.Time.time + seconds);
        }

        public static float OutgoingScale(ulong attackerId)
        {
            var net = NetworkManager.Singleton;
            if (net == null || !net.SpawnManager.SpawnedObjects.TryGetValue(attackerId, out var obj)) return 1f;
            return obj.TryGetComponent<EnemyBrain>(out var brain) ? brain.DamageScale : 1f;
        }
    }
}
