using Deepbound.Art;
using Deepbound.Combat;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public class ArcherBrain : EnemyBrain
    {
        [Header("Archer")]
        [SerializeField] private float preferredRange = 10f;
        [SerializeField] private float panicRange = 5f;

        public const int ChargedEvery = 4;

        private float nextRetreat;
        private int shots;
        private bool charged;

        private float repositionUntil;
        private Vector3 repositionTo;

        protected override float SpeedScale => Time.time < repositionUntil ? 0.5f : 1f;

        private void PlanReposition()
        {
            if (target == null) return;
            var toTarget = target.transform.position - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;
            var side = Vector3.Cross(Vector3.up, toTarget.normalized) * (Random.value < 0.5f ? -1f : 1f);

            var step = side * Random.Range(2.5f, 4.5f) + toTarget.normalized * Mathf.Clamp(dist - preferredRange, -2f, 2f);
            var want = transform.position + step;
            if (UnityEngine.AI.NavMesh.SamplePosition(want, out var hit, 2f, UnityEngine.AI.NavMesh.AllAreas) &&
                UnityEngine.AI.NavMesh.Raycast(transform.position, hit.position, out _, UnityEngine.AI.NavMesh.AllAreas) == false)
            {
                repositionTo = hit.position;
                repositionUntil = Time.time + Random.Range(1.6f, 2.6f);
            }
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            if (Time.time < repositionUntil)
            {
                if ((transform.position - repositionTo).sqrMagnitude < 0.5f) repositionUntil = 0f;
                else
                {
                    agent.isStopped = false;
                    agent.stoppingDistance = 0.2f;
                    agent.SetDestination(repositionTo);
                    if (target != null)
                    {
                        var look = target.transform.position - transform.position;
                        look.y = 0f;
                        if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), Time.deltaTime * 6f);
                    }
                    return true;
                }
            }

            if (distanceToTarget < panicRange && Time.time >= nextRetreat)
            {
                nextRetreat = Time.time + 0.4f;
                var away = transform.position - target.transform.position;
                away.y = 0f;
                agent.isStopped = false;
                agent.SetDestination(transform.position + away.normalized * (preferredRange - distanceToTarget));
                return true;
            }

            if (distanceToTarget <= attackRange && !CombatQuery.ClearLine(transform.position + Vector3.up * 1.5f, target))
            {
                agent.isStopped = false;
                agent.stoppingDistance = 1f;
                if (Time.time >= repathAt)
                {
                    repathAt = Time.time + 0.3f;
                    agent.SetDestination(target.transform.position);
                }
                return true;
            }

            agent.stoppingDistance = preferredRange;
            return false;
        }

        protected override void BeginAttack()
        {
            base.BeginAttack();
            charged = ++shots % ChargedEvery == 0;
            if (charged)
            {
                strikeAt += ChargedShotWindup;
                busyUntil += ChargedShotWindup;
                TellChargedShot(strikeAt - Time.time);
            }
            PlayActionRpc(RigAction.Draw, Mathf.Max(0.1f, strikeAt - Time.time));
        }

        protected override void Strike()
        {
            if (target == null) return;
            var origin = transform.position + Vector3.up * 1.45f + transform.forward * 0.4f;
            var dir = AimDir(origin, Arrows.Speed);
            Arrows.ServerFire(origin, dir, charged ? CrushHit * ChargedShotShare : damage, Team.Players, NetworkObjectId);
            if (charged) { charged = false; ClearCrushTell(); HeavyHits++; }
            FireRpc(origin, dir);
            PlanReposition();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void FireRpc(Vector3 origin, Vector3 direction)
        {
            Arrows.SpawnVisual(origin, direction);
            Sfx.Play(Sound.Bow, origin, 0.8f);
            Rig?.Play(RigAction.None, 0.1f);
        }
    }
}
