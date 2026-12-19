using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.Enemies
{
    public class GhoulBrain : EnemyBrain
    {
        [SerializeField] private float pounceRangeMin = 3.5f, pounceRangeMax = 7.5f;
        [SerializeField] private float pounceWindup = 0.45f, pounceSpeed = 15f, pounceCooldown = 5f;

        private bool pouncing, windingPounce;
        private float pounceAt, pounceTravelled, pounceLength, nextPounce;
        private Vector3 pounceDir;
        private bool pounceHit;

        public const float DragSeconds = 7f, DragPace = 0.62f, DragGap = 1.2f, DragPull = 5.5f, DragBiteShare = 0.35f, DragBreakGap = 6f;
        private float dragStart, nextPull, nextBite;
        private Vector3 dragGoal;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            nextPounce = Time.time + Random.Range(1f, 3f);
        }

        protected override void Update()
        {
            if (HeldByStun()) return;
            if (IsServer && !IsDead && agent.enabled)
            {
                if (windingPounce)
                {
                    agent.isStopped = true;
                    if (Time.time >= pounceAt)
                    {
                        windingPounce = false;
                        pouncing = true;
                        pounceTravelled = 0f;
                        pounceHit = false;
                        PlayActionRpc(RigAction.Bash, 0.4f);
                    }
                    return;
                }
                if (pouncing)
                {
                    StepPounce();
                    return;
                }
                if (seizing != null && TickDrag()) return;
            }
            base.Update();
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            if (Time.time < nextPounce || distanceToTarget < pounceRangeMin || distanceToTarget > pounceRangeMax) return false;
            if (!CombatQuery.ClearLine(transform.position + Vector3.up, target)) return false;

            pounceDir = target.transform.position - transform.position;
            pounceDir.y = 0f;
            pounceLength = pounceDir.magnitude + 0.5f;
            pounceDir.Normalize();
            transform.rotation = Quaternion.LookRotation(pounceDir);

            windingPounce = true;
            pounceAt = Time.time + pounceWindup;
            nextPounce = Time.time + pounceCooldown;
            PlayActionRpc(RigAction.Windup, pounceWindup);
            TellSpecial(pounceWindup);
            HissRpc();

            PounceLaneRpc(transform.position, pounceDir, pounceLength + 1.3f, pounceWindup);
            return true;
        }

        private void StepPounce()
        {
            float step = pounceSpeed * Time.deltaTime;
            var before = transform.position;
            agent.Move(pounceDir * step);
            float moved = Vector3.Distance(before, transform.position);
            pounceTravelled += moved;

            if (!pounceHit)
            {
                foreach (var victim in CombatQuery.Circle(transform.position, 1.3f, Team.Players))
                {
                    victim.ServerDamage(damage * 1.2f, transform.position - pounceDir, NetworkObjectId);
                    pounceHit = true;
                    TryGrab(victim);
                    break;
                }
            }

            if (pounceTravelled >= pounceLength || moved < step * 0.3f || pounceHit)
            {
                pouncing = false;

                busyUntil = Time.time + (pounceHit ? 0.5f : 1.1f);
            }
        }

        public bool ServerDebugGrab(Health victim)
        {
            ResetGrabCooldown();
            target = victim;
            TryGrab(victim);
            return Seizing;
        }

        private void TryGrab(Health victim)
        {
            if (!victim.TryGetComponent<PlayerLife>(out var life) || !(IsIsolated(life) || IsRearmost(life, transform.position))) return;
            if (!BeginSeize(victim, PlayerDebuffs.SeizeDrag)) return;
            dragStart = Time.time;
            nextPull = nextBite = Time.time + 0.4f;
            dragGoal = DragDestination(life);
            GrabRpc();
        }

        private Vector3 DragDestination(PlayerLife victim)
        {
            var away = Vector3.zero;
            foreach (var other in PlayerLife.All)
                if (other != null && other != victim && other.Targetable) away += victim.transform.position - other.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude < 1f) away = transform.position - victim.transform.position;
            away.y = 0f;
            away = away.sqrMagnitude < 0.01f ? -transform.forward : away.normalized;
            foreach (float reach in new[] { 16f, 11f, 7f })
                for (int i = 0; i < 5; i++)
                {
                    var dir = Quaternion.Euler(0f, (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 35f, 0f) * away;
                    if (NavMesh.SamplePosition(transform.position + dir * reach, out var hit, 2f, NavMesh.AllAreas) && !NavMesh.Raycast(transform.position, hit.position, out _, NavMesh.AllAreas)) return hit.position;
                }
            return transform.position + away * 4f;
        }

        private bool TickDrag()
        {
            if (!SeizeHolds()) return false;
            var to = transform.position - seizing.transform.position;
            to.y = 0f;
            float gap = to.magnitude;
            if (Time.time - dragStart > DragSeconds || FlatDistance(dragGoal) < 1.5f || gap > DragBreakGap) { EndSeize(); return false; }
            agent.isStopped = false;
            agent.speed = moveSpeed * DragPace;
            if (Time.time >= repathAt) { repathAt = Time.time + 0.3f; agent.SetDestination(dragGoal); }
            if (Time.time >= nextPull)
            {
                nextPull = Time.time + 0.1f;
                if (gap > DragGap && seizing.TryGetComponent<KnockbackReceiver>(out var kb)) kb.KnockbackRpc(to / gap * DragPull);
            }
            if (Time.time >= nextBite)
            {
                nextBite = Time.time + 1f;
                if (seizing.TryGetComponent<Health>(out var bitten)) bitten.ServerDamage(damage * DragBiteShare, transform.position, NetworkObjectId);
                PlayActionRpc(RigAction.Swing, 0.3f);
            }
            return true;
        }

        [Unity.Netcode.Rpc(Unity.Netcode.SendTo.ClientsAndHost)]
        private void GrabRpc() => Sfx.Play(Sound.Growl, transform.position + Vector3.up, 1f, 1.4f);

        protected override void InterruptWindup(float stagger)
        {
            if (windingPounce) CancelLaneRpc();
            windingPounce = false;
            base.InterruptWindup(stagger);
        }

        public override void ServerStun(float seconds)
        {
            if (windingPounce) CancelLaneRpc();
            windingPounce = false;
            pouncing = false;
            base.ServerStun(seconds);
        }

        [Unity.Netcode.Rpc(Unity.Netcode.SendTo.ClientsAndHost)]
        private void PounceLaneRpc(Vector3 from, Vector3 dir, float length, float seconds) => Telegraph.ShowLine(from, dir, length, 2.6f, seconds, this);

        [Unity.Netcode.Rpc(Unity.Netcode.SendTo.ClientsAndHost)]
        private void CancelLaneRpc() => Telegraph.Cancel(this);

        [Unity.Netcode.Rpc(Unity.Netcode.SendTo.ClientsAndHost)]
        private void HissRpc() => Sfx.Play(Sound.Whisper, transform.position + Vector3.up, 0.9f, 1.5f);
    }
}
