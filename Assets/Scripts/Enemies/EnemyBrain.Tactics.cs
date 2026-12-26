using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.Enemies
{
    public partial class EnemyBrain
    {
        public const float KiteRange = 3.6f, KiteCooldown = 3.2f, KiteStep = 4.5f, KiteSeconds = 1.1f;
        public const float RepositionSeconds = 1.4f, DodgeCooldown = 3.5f, DodgeLook = 0.55f, DodgeSpeed = 11f;
        public const float RetreatBelow = 0.3f, RetreatSeconds = 3.5f, HealerReach = 18f, RevivePressure = 6f;
        public const float DangerSeconds = 1.4f, HesitateLimit = 2.5f, DangerStep = 4.5f;

        public static float ForceWits = -1f;

        public int Dodges { get; private set; }
        public int Kites { get; private set; }
        public int Repositions { get; private set; }
        public int DangerExits { get; private set; }
        public int Retreats { get; private set; }
        public int Hesitations { get; private set; }

        public string TacticState => $"target {(target != null ? target.name : "none")} plan {Mathf.Max(0f, tacticUntil - Time.time):F1}s stopped {(agent != null && agent.enabled && agent.isOnNavMesh ? agent.isStopped.ToString() : "off")} busy {Mathf.Max(0f, busyUntil - Time.time):F1}";

        protected virtual bool Ranged => !IsBoss && attackRange >= 6f;
        protected virtual bool Agile => !IsBoss && !Heavy && (visualKind == CharacterArt.SkeletonKind.Ghoul || visualKind == CharacterArt.SkeletonKind.Archer || Elite.Value);

        private bool Thinks => !IsBoss && visualKind != CharacterArt.SkeletonKind.Mourner && visualKind != CharacterArt.SkeletonKind.Mimic
            && visualKind != CharacterArt.SkeletonKind.Gargoyle && visualKind != CharacterArt.SkeletonKind.Slime && visualKind != CharacterArt.SkeletonKind.Entling;

        public float Wits => ForceWits >= 0f ? ForceWits : Mathf.Clamp01(0.35f + 0.07f * World.DungeonDirector.Tier(depthForLoot) + (Elite.Value ? 0.3f : 0f) + (IsChampion ? 0.2f : 0f));

        private float tacticUntil, nextKite, nextDodgeCheck, nextReposition, nextDangerCheck, hesitateSince;
        private int hesitateZone, braveZone;
        private float stopBefore;
        private bool retreated, kiting, planning;

        private bool TickTactics(float dist)
        {
            if (!Thinks) return false;
            if (Time.time < tacticUntil)
            {
                agent.isStopped = false;
                if (kiting) FaceTarget(0.2f);
                return true;
            }
            EndPlan();
            if (TryLeaveDanger()) return true;
            if (TryRetreatToHealer()) return true;
            if (Ranged && TryKite(dist)) return true;
            if (Ranged && dist <= attackRange + 1f && TryReposition()) return true;
            if (!Ranged && TryHesitate()) return true;
            return false;
        }

        private bool Planning => planning && Time.time < tacticUntil;

        private bool Roll(float chance, int salt)
        {
            uint h = (uint)(NetworkObjectId * 2654435761UL) ^ (uint)salt * 40503u ^ (uint)(Time.time * 3f);
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            return (h % 1000) < chance * 1000f;
        }

        private void Commit(Vector3 goal, float seconds)
        {
            if (!planning) stopBefore = agent.stoppingDistance;
            planning = true;
            tacticUntil = Time.time + seconds;
            agent.stoppingDistance = 0.3f;
            agent.isStopped = false;
            agent.SetDestination(goal);
        }

        private void EndPlan()
        {
            kiting = false;
            if (!planning) return;
            planning = false;
            agent.stoppingDistance = stopBefore;
        }

        private static bool Open(Vector3 p, out Vector3 onMesh)
        {
            onMesh = p;
            if (!NavMesh.SamplePosition(p, out var hit, 1.2f, NavMesh.AllAreas)) return false;
            onMesh = hit.position;
            return AiDanger.At(onMesh, null) == 0;
        }

        private void TryDodge()
        {
            if (!Agile || !Thinks || target == null || Time.time < nextDodgeCheck) return;
            nextDodgeCheck = Time.time + 0.1f;
            if (!Arrows.Incoming(health.Center, health.BodyRadius + 0.5f, DodgeLook, out var v)) return;
            nextDodgeCheck = Time.time + 0.8f;
            if (!Roll(Wits * 0.7f, 11)) return;
            nextDodgeCheck = Time.time + DodgeCooldown;
            var side = Vector3.Cross(Vector3.up, v).normalized;
            if (Roll(0.5f, 12)) side = -side;
            if (!Open(transform.position + side * 2f, out _)) side = -side;
            knockback += side * DodgeSpeed;
            Dodges++;
            DodgeRpc(transform.position);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void DodgeRpc(Vector3 at)
        {
            Vfx.Smoke(at + Vector3.up * 0.1f, 2, 0.35f, 0.9f);
            Sfx.Play(Sound.Swing, at + Vector3.up, 0.5f, 1.4f);
            Rig?.Play(RigAction.Stagger, 0.25f);
        }

        private bool TryLeaveDanger()
        {
            if (Time.time < nextDangerCheck) return false;
            nextDangerCheck = Time.time + 0.25f;
            int zone = AiDanger.At(transform.position, health);
            if (zone == 0 || zone == braveZone) return false;
            if (!Roll(Wits, zone)) { braveZone = zone; return false; }
            Vector3 away = target != null ? transform.position - target.transform.position : -transform.forward;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
            away.Normalize();
            for (int i = 0; i < 8; i++)
            {
                var dir = Quaternion.Euler(0f, (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 45f, 0f) * away;
                if (!Open(transform.position + dir * DangerStep, out var spot)) continue;
                Commit(spot, DangerSeconds);
                DangerExits++;
                return true;
            }
            return false;
        }

        private bool TryHesitate()
        {
            if (target == null) return false;
            var ahead = target.transform.position - transform.position;
            ahead.y = 0f;
            if (ahead.magnitude > 6f) return false;
            int zone = AiDanger.At(transform.position + ahead.normalized * Mathf.Min(1.6f, ahead.magnitude), null);
            if (zone == 0 || zone == braveZone) { hesitateZone = 0; return false; }
            if (hesitateZone != zone)
            {
                if (!Roll(Wits, zone)) { braveZone = zone; return false; }
                hesitateZone = zone;
                hesitateSince = Time.time;
                Hesitations++;
            }
            if (Time.time - hesitateSince > HesitateLimit) { braveZone = zone; hesitateZone = 0; return false; }
            agent.isStopped = true;
            FaceTarget(0.3f);
            return true;
        }

        private bool TryRetreatToHealer()
        {
            if (retreated || health.Fraction > RetreatBelow || IsChampion) return false;
            EnemyBrain healer = null;
            float best = HealerReach;
            foreach (var e in All)
            {
                if (e == null || e == this || e.IsDead || !(e is NecromancerBrain || e is ChoirAcolyteBrain)) continue;
                float d = FlatDistance(e.transform.position);
                if (d < best) { best = d; healer = e; }
            }
            if (healer == null) return false;
            retreated = true;
            var behind = healer.transform.position + (healer.transform.position - (target != null ? target.transform.position : transform.position)).normalized * 1.6f;
            if (!Open(behind, out var spot)) spot = healer.transform.position;
            Commit(spot, RetreatSeconds);
            Retreats++;
            return true;
        }

        private bool TryKite(float dist)
        {
            if (target == null || dist > KiteRange || Time.time < nextKite) return false;
            nextKite = Time.time + KiteCooldown;
            if (!Roll(0.4f + Wits * 0.5f, 31)) return false;
            var away = transform.position - target.transform.position;
            away.y = 0f;
            away.Normalize();
            for (int i = 0; i < 5; i++)
            {
                var dir = Quaternion.Euler(0f, (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 35f, 0f) * away;
                if (!Open(transform.position + dir * KiteStep, out var spot)) continue;
                Commit(spot, KiteSeconds);
                kiting = true;
                Kites++;
                return true;
            }
            return false;
        }

        private bool TryReposition()
        {
            if (target == null) return false;
            var eye = transform.position + Vector3.up * 1.5f;
            if (CombatQuery.ClearLine(eye, target)) return false;
            if (Time.time < nextReposition) { ChaseStraight(); return true; }
            nextReposition = Time.time + RepositionSeconds;
            var t = target.transform.position;
            float ring = Mathf.Clamp(FlatDistance(t), 5f, attackRange - 1f);
            Vector3 bestSpot = Vector3.zero;
            float bestCost = float.MaxValue;
            for (int i = 0; i < 10; i++)
            {
                var p = t + Quaternion.Euler(0f, i * 36f, 0f) * Vector3.forward * ring;
                if (!Open(p, out var spot)) continue;
                if (!CombatQuery.ClearLine(spot + Vector3.up * 1.5f, target)) continue;
                float cost = FlatDistance(spot);
                if (cost < bestCost) { bestCost = cost; bestSpot = spot; }
            }
            if (bestCost == float.MaxValue) { ChaseStraight(); return true; }
            Commit(bestSpot, RepositionSeconds);
            Repositions++;
            return true;
        }

        public float Reach => attackRange;

        public void ServerDebugNoLunge() => lungeReadyAt = float.PositiveInfinity;

        private void ChaseStraight()
        {
            agent.isStopped = false;
            if (Time.time >= repathAt) { repathAt = Time.time + 0.3f; agent.SetDestination(target.transform.position); }
        }

        private Vector3 SpreadSlot(Vector3 t, float radius)
        {
            int index = 0, count = 0;
            foreach (var e in All)
            {
                if (e == null || e.IsDead || e.target != target || !e.TakesTurns) continue;
                count++;
                if (e.NetworkObjectId < NetworkObjectId) index++;
            }
            if (count < 2)
            {
                var side = Vector3.ProjectOnPlane(transform.position - t, Vector3.up);
                return t + (side.sqrMagnitude > 0.01f ? side.normalized : Vector3.forward) * radius;
            }
            float yaw = target.transform.eulerAngles.y + 180f + index * 360f / count;
            return t + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * radius;
        }

        public const float RallyRadius = 12f, RallySeconds = 6f;
        private bool rallied;
        public int Rallies { get; private set; }

        private void MaybeRally()
        {
            if (rallied || IsBoss || !Elite.Value || health.Fraction > 0.5f || !Thinks) return;
            rallied = true;
            foreach (var e in All)
            {
                if (e == null || e == this || e.IsDead || e.IsBoss || FlatDistance(e.transform.position) > RallyRadius) continue;
                e.ServerEnrage(RallySeconds);
                Rallies++;
            }
            RallyRpc(transform.position);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RallyRpc(Vector3 at)
        {
            Sfx.Play(Sound.WarCry, at + Vector3.up * 1.5f, 1f, 0.8f);
            Vfx.Ring(at + Vector3.up * 0.05f, RallyRadius, new Color(1f, 0.3f, 0.15f), 0.6f);
            Rig?.Play(RigAction.Cast, 0.6f);
        }

        private void PressureRevivers(float dt)
        {
            if (!Thinks || target == null) return;
            foreach (var p in PlayerLife.All)
            {
                if (p == null) continue;
                var r = p.ActiveReviver;
                if (r != null && FlatDistance(r.transform.position) < leashRange * 0.5f) ServerAddThreat(r.NetworkObjectId, RevivePressure * dt);
            }
        }
    }
}
