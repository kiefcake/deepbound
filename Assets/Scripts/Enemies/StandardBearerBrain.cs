using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.Enemies
{
    public class StandardBearerBrain : EnemyBrain
    {
        [SerializeField] private float plantWindup = 1.1f, replantDelay = 12f;
        public const float PlantRange = 15f, BehindAllies = 2.4f, PlantDriveAt = 0.55f;

        private float nextPlant, plantAt = -1f;
        private Vector3 plantSpot;
        private Breakable banner;

        public bool BannerStands => banner != null && banner.IsSpawned;
        public Breakable Banner => banner;
        public int Planted { get; private set; }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            nextPlant = Time.time + 2f;
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            if (BannerStands || plantAt > 0f || Time.time < nextPlant || target == null || distanceToTarget > PlantRange) return false;
            BeginPlant();
            return true;
        }

        private void BeginPlant()
        {
            var spot = transform.position + transform.forward * 1.4f;
            plantSpot = NavMesh.SamplePosition(spot, out var hit, 2f, NavMesh.AllAreas) ? hit.position : transform.position;
            plantAt = Time.time + plantWindup;
            busyUntil = plantAt + 0.9f;
            agent.isStopped = true;
            PlayActionRpc(RigAction.Plant, plantWindup / PlantDriveAt);
            TellSpecial(plantWindup);
            PlantWarnRpc(plantSpot, plantWindup);
        }

        public void ServerDebugPlant() => BeginPlant();

        protected override Vector3 ChaseDestination(float distanceToTarget)
        {
            if (!BannerStands) return base.ChaseDestination(distanceToTarget);
            var at = banner.transform.position;
            var foe = target.transform.position;
            Vector3 spot = at;
            float bestGap = float.MaxValue;
            foreach (var ally in All)
            {
                if (ally == null || ally == this || ally.IsDead || ally is BossBrain) continue;
                var p = ally.transform.position;
                if ((p - at).sqrMagnitude > Breakable.BannerRadius * Breakable.BannerRadius) continue;
                float gap = (p - foe).sqrMagnitude;
                if (gap >= bestGap) continue;
                bestGap = gap;
                var away = p - foe;
                away.y = 0f;
                spot = p + away.normalized * BehindAllies;
            }
            var off = spot - at;
            off.y = 0f;
            float reach = Breakable.BannerRadius - 1f;
            if (off.magnitude > reach) spot = at + off.normalized * reach;
            return NavMesh.SamplePosition(spot, out var hit, 2f, NavMesh.AllAreas) ? hit.position : at;
        }

        protected override void Update()
        {
            if (HeldByStun()) return;
            if (IsServer && !IsDead)
            {
                if (plantAt > 0f && Time.time >= plantAt) Plant();
                else if (banner != null && !banner.IsSpawned)
                {
                    banner = null;
                    nextPlant = Time.time + replantDelay;
                }
            }
            base.Update();
        }

        private void Plant()
        {
            plantAt = -1f;
            var director = DungeonDirector.Instance;
            if (director == null) return;
            banner = director.ServerSpawnWarBanner(plantSpot, this);
            if (banner != null) Planted++;
            PlantedRpc(plantSpot);
        }

        public override void ServerStun(float seconds)
        {
            if (plantAt > 0f) { plantAt = -1f; CancelRpc(); }
            base.ServerStun(seconds);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void PlantWarnRpc(Vector3 at, float seconds)
        {
            Telegraph.ShowSafe(at, Breakable.BannerRadius, seconds, this);
            Sfx.Play(Sound.WarCry, transform.position + Vector3.up * 1.6f, 0.6f, 1.1f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CancelRpc() => Telegraph.Cancel(this);

        [Rpc(SendTo.ClientsAndHost)]
        private void PlantedRpc(Vector3 at)
        {
            Sfx.Play(Sound.Slam, at, 0.8f, 0.9f);
            Vfx.Ring(at + Vector3.up * 0.05f, Breakable.BannerRadius, Breakable.BannerGold, 0.6f);
            Vfx.Smoke(at, 3, 0.6f, 1.2f);
        }
    }
}
