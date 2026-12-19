using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.World;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public class AbyssalSplitterBrain : EnemyBrain
    {
        public const float SplitlingScale = 0.55f, SplitlingHealth = 0.3f, SplitlingDamage = 0.7f, SplitlingSpeed = 1.4f, MergeWindow = 6f, MergeDelay = 1.5f, MergeDistance = 1.5f, MergeHealth = 0.6f, SeekRange = 14f, SplitSpread = 1.1f, SpawnWobble = 0.9f;
        public static readonly Color VoidColor = new Color(0.72f, 0.3f, 1f);

        public readonly NetworkVariable<bool> Splitling = new NetworkVariable<bool>();
        public readonly NetworkVariable<ulong> PartnerId = new NetworkVariable<ulong>(ulong.MaxValue);

        private float mergeFrom, mergeUntil;
        private Transform tether;
        private Renderer tetherRenderer;

        public int ScaledPlayers => scaledPlayersBase;

        protected override float VisualScale => Splitling.Value ? SplitlingScale : 1f;

        public bool Merged { get; set; }

        public static bool SpawningSplitling;

        public void ServerPair(AbyssalSplitterBrain other)
        {
            PartnerId.Value = other.NetworkObjectId;
            mergeFrom = Time.time + MergeDelay;
            mergeUntil = Time.time + MergeWindow;
        }

        public bool MergeOpen => IsServer && Splitling.Value && Time.time >= mergeFrom && Time.time < mergeUntil && Partner != null;

        private AbyssalSplitterBrain Partner
        {
            get
            {
                if (PartnerId.Value == ulong.MaxValue || !NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(PartnerId.Value, out var obj)) return null;
                return obj.TryGetComponent<AbyssalSplitterBrain>(out var other) && !other.IsDead ? other : null;
            }
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer && SpawningSplitling) Splitling.Value = true;
            base.OnNetworkSpawn();
            Rig?.Play(RigAction.Wobble, SpawnWobble);
            if (!Splitling.Value) return;
            float k = SplitlingScale;
            if (TryGetComponent<CapsuleCollider>(out var capsule))
            {
                capsule.radius *= k;
                capsule.height *= k;
                capsule.center *= k;
            }
            health.CenterHeight *= k;
            health.InvalidateBody();
            if (!IsServer) return;
            maxHealth *= SplitlingHealth;
            damage *= SplitlingDamage;
            moveSpeed *= SplitlingSpeed;
            agent.speed = moveSpeed;
            agent.radius *= k;
            agent.height *= k;
            NoLoot = true;
        }

        protected override Vector3 ChaseDestination(float distanceToTarget)
        {
            if (MergeOpen)
            {
                var other = Partner;
                if (other != null && (other.transform.position - transform.position).sqrMagnitude < SeekRange * SeekRange) return other.transform.position;
            }
            return base.ChaseDestination(distanceToTarget);
        }

        protected override void Update()
        {
            if (IsServer && !IsDead && MergeOpen && TryMerge()) return;
            base.Update();
        }

        private bool TryMerge()
        {
            var other = Partner;
            if (other == null || other.IsDead || NetworkObjectId > other.NetworkObjectId) return false;
            if ((other.transform.position - transform.position).sqrMagnitude > MergeDistance * MergeDistance) return false;
            return DungeonDirector.Instance?.ServerMergeSplitlings(this, other) != null;
        }

        protected override void OnDied(Health h)
        {
            if (IsDead) return;
            if (IsServer && !Splitling.Value && !Merged) DungeonDirector.Instance?.ServerSplitSplitter(this);
            BurstRpc(transform.position, Splitling.Value ? SplitlingScale : 1f);
            base.OnDied(h);
        }

        private void LateUpdate()
        {
            var other = IsDead || !Splitling.Value || PartnerId.Value == ulong.MaxValue ? null : Partner;
            bool show = other != null && NetworkObjectId < other.NetworkObjectId && Vector3.Distance(transform.position, other.transform.position) < SeekRange;
            if (!show)
            {
                if (tether != null) tether.gameObject.SetActive(false);
                return;
            }
            if (tether == null)
            {
                tether = MeshKit.Part(null, "SplitTether", MeshKit.Box(new Vector3(0.05f, 0.05f, 1f)), Mat.Glow, Vector3.zero).transform;
                tetherRenderer = tether.GetComponent<Renderer>();
                tetherRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            tether.gameObject.SetActive(true);
            var a = transform.position + Vector3.up * 0.5f;
            var b = other.transform.position + Vector3.up * 0.5f;
            tether.position = (a + b) / 2f;
            tether.rotation = Quaternion.LookRotation(b - a);
            tether.localScale = new Vector3(1f, 1f, Vector3.Distance(a, b));
            ArtLibrary.SetGlow(tetherRenderer, VoidColor * (0.7f + 0.3f * Mathf.Sin(Time.time * 8f)));
        }

        public override void OnNetworkDespawn()
        {
            if (tether != null) Destroy(tether.gameObject);
            base.OnNetworkDespawn();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BurstRpc(Vector3 at, float k)
        {
            Sfx.Play(Sound.Slime, at + Vector3.up * 0.5f, 1f, Mathf.Lerp(0.6f, 0.45f, k));
            Vfx.Embers(at + Vector3.up * 0.8f * k, 16, VoidColor, 5f * k, 0.07f, 0.7f);
            Vfx.Ring(at + Vector3.up * 0.1f, 2.4f * k, VoidColor, 0.5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        public void MergeRpc(Vector3 at)
        {
            Sfx.Play(Sound.Summon, at, 0.9f, 0.7f);
            Vfx.Flash(at + Vector3.up * 0.8f, VoidColor, 4f, 6f, 0.4f);
            Vfx.Ring(at + Vector3.up * 0.1f, 3f, VoidColor, 0.5f);
        }
    }
}
