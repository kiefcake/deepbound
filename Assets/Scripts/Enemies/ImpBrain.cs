using Deepbound.Art;
using Deepbound.Combat;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public class ImpBrain : EnemyBrain
    {
        public const float PreferredRange = 8f, BoltSpeed = 17f, BoltRange = 16f, HopCooldown = 3.5f, HopDistance = 4f, HopSeconds = 0.4f;
        private float nextHop;

        protected override float VisualScale => 0.72f;

        protected override RigAction RangedPose => RigAction.Hurl;

        public override bool WadesLava => true;

        protected override void DressRig(HumanoidRig rig) =>
            CharacterArt.Bedevil(rig, new CharacterArt.DevilLook { Horns = 0.8f, Wings = true, Tail = true, Eyes = new Color(1f, 0.75f, 0.2f) });

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            agent.stoppingDistance = PreferredRange;
            if (distanceToTarget > 4f) return TryPattern(BulletPattern.Skim, distanceToTarget);
            if (Time.time < nextHop) return false;
            nextHop = Time.time + HopCooldown;
            var away = transform.position - target.transform.position;
            away.y = 0f;
            var to = transform.position + Quaternion.Euler(0f, Random.Range(-40f, 40f), 0f) * away.normalized * HopDistance;
            if (!UnityEngine.AI.NavMesh.SamplePosition(to, out var hit, 1.5f, UnityEngine.AI.NavMesh.AllAreas)) return false;
            agent.Warp(hit.position);
            busyUntil = Time.time + 0.35f;
            HopRpc(transform.position);
            return true;
        }

        protected override void Strike()
        {
            if (target == null) return;
            var origin = transform.position + Vector3.up * 1.1f + transform.forward * 0.35f;
            var dir = AimDir(origin, BoltSpeed);
            Arrows.ServerFire(origin, dir, damage, Team.Players, NetworkObjectId, BoltSpeed, range: BoltRange);
            BoltRpc(origin, dir);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BoltRpc(Vector3 origin, Vector3 dir)
        {
            Arrows.SpawnVisual(origin, dir, ProjectileKind.Firebolt, BoltSpeed, BoltRange);
            Sfx.Play(Sound.Fire, origin, 0.5f, 1.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void HopRpc(Vector3 at)
        {
            Rig?.Play(RigAction.HopBack, HopSeconds);
            Vfx.Embers(at + Vector3.up * 0.4f, 8, CharacterArt.DevilEmber, 3f, 0.05f, 0.5f);
            Sfx.Play(Sound.Whisper, at, 0.5f, 1.9f);
        }
    }
}
