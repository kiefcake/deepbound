using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Deepbound.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.Enemies
{
    public class PlaguebearerBrain : EnemyBrain
    {
        public const float RetchRange = 4f, RetchReach = 4.6f, RetchArc = 80f, RetchWindup = 1f, RetchCooldown = 6f, RetchShare = 1.2f, RetchHeight = 1.2f, RotSeconds = 8f;
        public const float PodCooldown = 17f, PodWindup = 0.8f, PodMinRange = 4.5f, PodMaxRange = 12f, PodThrow = 3.2f, PodShare = 0.5f;

        [SerializeField] private float preferredRange = 8f, cloudRadius = 3.4f, cloudSeconds = 5f;
        [SerializeField] private NetworkObject podPrefab;
        private float nextTickAt, nextRetch, nextPod, retchAt = -1f, podAt = -1f;
        private Vector3 cloudAt, retchDir, podSpot;
        private float cloudUntil = -1f;

        public Breakable Pod { get; private set; }
        public int Retches { get; private set; }
        public Vector3? RetchFrom { get; private set; }
        public int Rotted { get; private set; }

        protected override RigAction RangedPose => RigAction.Retch;

        protected override float RangedRelease => 0.65f;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            nextPod = Time.time + 3f;
        }

        protected override void Strike()
        {
            if (target == null) return;
            var origin = transform.position + Vector3.up * 1.4f + transform.forward * 0.4f;
            var dir = AimDir(origin, 13f);
            float dmg = damage;
            Arrows.ServerFire(origin, dir, dmg, Team.Players, NetworkObjectId, 13f, hit =>
            {
                hit.ServerDamage(dmg, hit.Center - dir.normalized * 3f, NetworkObjectId);
                if (hit.TryGetComponent<PlayerDebuffs>(out var deb)) deb.ServerPoison(6f, 6f + 2f * depthForLoot);
            });
            SpitRpc(origin, dir);
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            agent.stoppingDistance = preferredRange;
            if (distanceToTarget < RetchRange && Time.time >= nextRetch)
            {
                ServerRetch(target);
                return true;
            }
            if (Time.time < nextPod || Pod != null || distanceToTarget < PodMinRange || distanceToTarget > PodMaxRange) return false;
            if (!CombatQuery.ClearLine(transform.position + Vector3.up * BulletPatterns.ChestHeight, target)) return false;
            return ServerSowPod(target);
        }

        public void ServerRetch(Health at)
        {
            nextRetch = Time.time + RetchCooldown;
            retchDir = at.transform.position - transform.position;
            retchDir.y = 0f;
            retchDir = retchDir.sqrMagnitude > 0.01f ? retchDir.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(retchDir);
            retchAt = Time.time + RetchWindup;
            busyUntil = retchAt + 0.8f;
            PlayActionRpc(RigAction.Retch, RetchWindup + 0.4f);
            TellSpecial(RetchWindup);
            RetchWarnRpc(transform.position, retchDir);
        }

        public bool ServerSowPod(Health at)
        {
            nextPod = Time.time + PodCooldown;
            var to = Vector3.MoveTowards(transform.position, at.transform.position, PodThrow);
            if (podPrefab == null || !NavMesh.SamplePosition(to, out var hit, 1.2f, NavMesh.AllAreas)) return false;
            podSpot = hit.position;
            podAt = Time.time + PodWindup;
            busyUntil = podAt + 0.7f;
            PlayActionRpc(RigAction.Retch, PodWindup + 0.4f);
            TellSpecial(PodWindup);
            return true;
        }

        private void SpawnPod()
        {
            var obj = Instantiate(podPrefab, podSpot, transform.rotation);
            Pod = obj.GetComponent<Breakable>();
            Pod.Type.Value = Breakable.Kind.BilePod;
            Pod.PodBearer = NetworkObjectId;
            Pod.PodDamage = damage * PodShare;
            Pod.PodPoisonDps = 3f + depthForLoot;
            obj.Spawn(destroyWithScene: true);
        }

        protected override void OnDied(Health h)
        {
            if (retchAt > 0f) CancelRetchRpc();
            retchAt = podAt = -1f;
            base.OnDied(h);
            cloudAt = transform.position;
            cloudUntil = Time.time + cloudSeconds;

            nextTickAt = Time.time + 0.5f;
            CloudRpc(cloudAt, cloudRadius, cloudSeconds);
        }

        protected override void Update()
        {
            if (HeldByStun()) return;
            if (IsServer && cloudUntil > 0f)
            {
                if (Time.time > cloudUntil) cloudUntil = -1f;
                else if (Time.time >= nextTickAt)
                {
                    nextTickAt = Time.time + 0.5f;
                    foreach (var p in CombatQuery.Circle(cloudAt, cloudRadius, Team.Players))
                        if (p.TryGetComponent<PlayerDebuffs>(out var deb)) deb.ServerPoison(3f, 8f + 2f * depthForLoot);
                }
            }
            if (IsServer && !IsDead)
            {
                if (retchAt > 0f && Time.time >= retchAt) ResolveRetch();
                if (podAt > 0f && Time.time >= podAt)
                {
                    podAt = -1f;
                    SpawnPod();
                }
            }
            base.Update();
        }

        private void ResolveRetch()
        {
            retchAt = -1f;
            Retches++;
            RetchFrom = transform.position;
            // Arc needs a clear line: one drawn from the feet runs along the floor and is stopped by it.
            foreach (var victim in CombatQuery.Arc(transform.position + Vector3.up * RetchHeight, retchDir, RetchReach, RetchArc, Team.Players))
                if (victim.Tag("Retch").ServerDamage(damage * RetchShare, transform.position + Vector3.up, NetworkObjectId) > 0f &&
                    victim.TryGetComponent<PlayerDebuffs>(out var deb) && deb.ServerAfflict(Ailment.Rotting, RotSeconds)) Rotted++;
            RetchRpc(transform.position, retchDir);
        }

        public override void ServerStun(float seconds)
        {
            if (retchAt > 0f) CancelRetchRpc();
            retchAt = podAt = -1f;
            base.ServerStun(seconds);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SpitRpc(Vector3 origin, Vector3 dir)
        {
            Arrows.SpawnVisual(origin, dir, ProjectileKind.Spit, 13f);
            Sfx.Play(Sound.Slime, origin, 0.8f, 1.1f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RetchWarnRpc(Vector3 at, Vector3 dir)
        {
            Telegraph.ShowCone(at, dir, RetchArc, RetchReach, RetchWindup, this);
            Sfx.Play(Sound.Slime, at + Vector3.up * 1.4f, 1f, 0.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CancelRetchRpc() => Telegraph.Cancel(this);

        [Rpc(SendTo.ClientsAndHost)]
        private void RetchRpc(Vector3 at, Vector3 dir)
        {
            var bile = new Color(0.45f, 0.5f, 0.18f);
            for (int i = 0; i < 9; i++)
            {
                var way = Quaternion.Euler(0f, Mathf.Lerp(-RetchArc, RetchArc, i / 8f) * 0.45f, 0f) * dir;
                Vfx.Embers(at + Vector3.up * 0.9f + way * (1.2f + i % 3 * 1.2f), 4, bile, 2.5f, 0.09f, 0.6f);
            }
            Sfx.Play(Sound.Splash, at + Vector3.up + dir, 1f, 0.7f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CloudRpc(Vector3 at, float radius, float seconds)
        {
            Telegraph.Show(at, radius, seconds, null, new Color(0.35f, 0.75f, 0.15f, 0.35f));
            Sfx.Play(Sound.Splash, at + Vector3.up, 1f, 0.5f);
            StartCoroutine(CloudFx(at, radius, seconds));
        }

        private System.Collections.IEnumerator CloudFx(Vector3 at, float radius, float seconds)
        {
            var c = new Color(0.45f, 0.85f, 0.2f);
            for (float t = 0f; t < seconds; t += 0.15f)
            {
                Vfx.Mote(at + new Vector3(Random.Range(-radius, radius), 0f, Random.Range(-radius, radius)) * 0.7f, c);
                yield return new WaitForSeconds(0.15f);
            }
        }
    }
}
