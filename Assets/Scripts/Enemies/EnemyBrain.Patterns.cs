using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public partial class EnemyBrain
    {
        public const float PatternRecovery = 0.7f, PatternCrowd = 14f, PatternTellFloor = 0.85f;

        private static readonly List<PatternShot> Volley = new List<PatternShot>();

        private PatternLane lane;
        private Health patternQuarry;
        private int patternStep;
        private float patternAt, patternReadyAt = -1f;
        private PatternCrown crown;

        public BulletPattern ActivePattern => lane.Pattern;
        public PatternLane ActiveLane => lane;
        public int PatternVolleys { get; private set; }
        public int PatternHits { get; private set; }
        public int PatternLocks { get; private set; }

        private bool PatternTelling => lane.Pattern != BulletPattern.None && patternStep == 0;

        protected bool TryPattern(BulletPattern pattern, float distance)
        {
            if (patternReadyAt < 0f) patternReadyAt = Time.time + Random.Range(1.5f, 3.5f);
            var spec = BulletPatterns.Spec(pattern);
            if (Time.time < patternReadyAt || target == null || distance < spec.MinRange || distance > spec.MaxRange) return false;
            if (Mathf.Abs(target.transform.position.y - transform.position.y) > spec.MaxRise || PatternsNear(target) >= (Difficulty.Party >= 3 ? 2 : 1)) return false;
            if (!CombatQuery.ClearLine(transform.position + Vector3.up * BulletPatterns.ChestHeight, target)) return false;
            return ServerBeginPattern(pattern, target);
        }

        public void ServerReadyPattern() => patternReadyAt = Time.time;

        private int PatternsNear(Health who)
        {
            int busy = 0;
            foreach (var e in All)
                if (e != null && e.lane.Pattern != BulletPattern.None && (e.transform.position - who.transform.position).sqrMagnitude < PatternCrowd * PatternCrowd) busy++;
            return busy;
        }

        public bool ServerBeginPattern(BulletPattern pattern, Health quarry)
        {
            if (!IsServer || IsDead) return false;
            var laid = BulletPatterns.Lay(pattern, transform.position, quarry);
            if (!BulletPatterns.Fits(laid, quarry)) return false;
            var spec = BulletPatterns.Spec(pattern);
            float tell = spec.Tell * Mathf.Max(PatternTellFloor, Difficulty.Tell(depthForLoot));
            lane = laid;
            patternQuarry = quarry;
            patternStep = 0;
            patternAt = Time.time + tell;
            busyUntil = patternAt + BulletPatterns.Length(pattern) + PatternRecovery;
            patternReadyAt = busyUntil + spec.Cooldown * Random.Range(0.9f, 1.15f);
            attacking = false;
            transform.rotation = Quaternion.Euler(0f, lane.Yaw, 0f);
            PlayActionRpc(spec.TellPose, tell);
            TellSpecial(tell);
            PatternTellRpc(lane, tell);
            return true;
        }

        private bool TickPattern()
        {
            if (lane.Pattern == BulletPattern.None) return false;
            agent.isStopped = true;
            if (!PlayerLife.CanTarget(patternQuarry)) { ServerCancelPattern(); return false; }
            if (Time.time < patternAt) return true;
            var spec = BulletPatterns.Spec(lane.Pattern);
            if (patternStep == 0) PlayActionRpc(spec.FirePose, Mathf.Max(0.5f, BulletPatterns.Length(lane.Pattern)));
            if (BulletPatterns.Locks(lane.Pattern, patternStep))
            {
                lane.Forward = (patternQuarry.Center - BulletPatterns.NeedleOrigin(lane, patternStep / 2)).normalized;
                TurnToward(patternQuarry.transform.position, 1f);
                PatternLocks++;
                PatternLockRpc(lane, (byte)patternStep);
            }
            else ServerLoose(spec);
            patternAt = Time.time + BulletPatterns.After(lane.Pattern, patternStep);
            if (++patternStep >= spec.Steps) lane = default;
            return true;
        }

        private void ServerLoose(PatternSpec spec)
        {
            BulletPatterns.Shots(lane, patternStep, Volley);
            var struck = new HashSet<Health>();
            foreach (var shot in Volley)
            {
                var from = shot.Direction * 3f;
                Arrows.ServerFireShot(shot, damage * spec.Share, NetworkObjectId, victim =>
                {
                    // Neighbouring shots of one volley can both touch a body: only the first one counts.
                    if (!struck.Add(victim) || victim.Tag(spec.Tag).ServerDamage(damage * spec.Share, victim.Center - from, NetworkObjectId) <= 0f) return;
                    PatternHits++;
                    OnPatternHit(victim);
                }, patternQuarry);
            }
            PatternVolleys++;
            PatternVolleyRpc(lane, (byte)patternStep);
        }

        protected virtual void OnPatternHit(Health victim) { }

        private void ServerCancelPattern()
        {
            if (lane.Pattern == BulletPattern.None) return;
            lane = default;
            busyUntil = Time.time;
            PatternCancelRpc();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void PatternTellRpc(PatternLane told, float seconds)
        {
            var spec = BulletPatterns.Spec(told.Pattern);
            if (crown == null) crown = gameObject.AddComponent<PatternCrown>();
            BulletPatterns.Preview(told, Volley);
            crown.Raise(spec.Shot, Volley, seconds, told.Pattern == BulletPattern.Seekers || told.Pattern == BulletPattern.Needles ? BulletPatterns.Length(told.Pattern) + 0.5f : 0.5f);
            Sfx.Play(spec.TellSound, transform.position + Vector3.up * 1.5f, 1f, 0.7f);
            var side = Quaternion.Euler(0f, told.Yaw + 90f, 0f) * Vector3.forward;
            switch (told.Pattern)
            {
                case BulletPattern.Gate:
                    Telegraph.ShowLine(BulletPatterns.GapCentre(told, 0), told.Forward, spec.Range * 0.7f, BulletPatterns.GateGap * BulletPatterns.GateSpacing, seconds + 0.6f, this, Telegraph.Safe, keep: true);
                    break;
                case BulletPattern.Hollow:
                    Telegraph.ShowRing(told.At, BulletPatterns.HollowSafe, BulletPatterns.HollowRadius + spec.Range * 0.6f, seconds, this);
                    break;
                case BulletPattern.Skim:
                    Telegraph.ShowLine(told.At + side * (((told.Lo + told.Hi) * 0.5f - (BulletPatterns.SkimSlots - 1) * 0.5f) * BulletPatterns.SkimSpacing), told.Forward, spec.Range,
                        (told.Hi - told.Lo + 1) * BulletPatterns.SkimSpacing, seconds, this);
                    break;
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void PatternLockRpc(PatternLane told, byte step)
        {
            var origin = BulletPatterns.NeedleOrigin(told, step / 2);
            Telegraph.ShowLine(new Vector3(origin.x, told.At.y, origin.z), told.Forward, BulletPatterns.NeedleLine, BulletPatterns.NeedleWidth, BulletPatterns.NeedleLock, this);
            if (crown != null) crown.PointNext(told.Forward);
            Sfx.Play(Sound.Unsheathe, origin, 0.5f, 1.5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void PatternVolleyRpc(PatternLane told, byte step)
        {
            var spec = BulletPatterns.Spec(told.Pattern);
            Health quarry = null;
            if (spec.Turn > 0f && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(told.Quarry, out var obj)) obj.TryGetComponent(out quarry);
            BulletPatterns.Shots(told, step, Volley);
            if (crown != null) crown.Spend(Volley.Count);
            foreach (var shot in Volley) Arrows.ShowShot(shot, spec.Shot, quarry);
            Sfx.Play(spec.FireSound, transform.position + Vector3.up * 1.2f, 0.7f, 1.1f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void PatternCancelRpc()
        {
            if (crown != null) crown.Drop();
            Telegraph.Cancel(this);
        }
    }
}
