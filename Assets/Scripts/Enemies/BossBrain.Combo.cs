using System.Collections;
using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public abstract partial class BossBrain
    {
        public enum HitShape : byte { Cone, Line, Circle, Donut }

        protected struct ComboStep
        {
            public RigAction Wind, Hit;
            public float Windup, Hold, HoldAt, Arc, Reach, Width, Inner, Ahead, Damage, Lunge, Knock, FarAt;
            public HitShape Shape;
            public bool Track;
            public ComboStep[] Far;
            public System.Action<Health> OnHit;
            public System.Action<Vector3, Vector3> OnRelease;
        }

        protected struct ComboString
        {
            public ComboStep[] Steps;
            public float Weight, MinRange, MaxRange, Recover, Punish, Cooldown;
            public RigAction RecoverPose;
        }

        public const float ApexPose = 0.6f, ApexLand = 0.15f, ComboGap = 0.12f, ComboLunge = 0.15f, LungeClearance = 0.6f, ComboTrack = 0.4f, ComboHoldAt = 0.85f, FastWindup = 0.45f, FastArc = 140f;
        public const float PokeChance = 0.3f, PokeAt = 0.4f;
        public const int PokeDepth = 4;

        protected readonly List<ComboString> Kit = new List<ComboString>();
        private float[] comboReadyAt = System.Array.Empty<float>();
        private int comboToken, lastCombo = -1;
        private bool comboRunning;

        protected bool ComboRunning => comboRunning;
        public int ComboStrings { get; private set; }
        public int QuickPokes { get; private set; }

        protected virtual void BuildKit(byte form) { }

        protected static ComboStep Cut(RigAction wind, RigAction hit, float windup, float arc, float reach, float dmg, float lunge = 0f, float hold = 0f) =>
            new ComboStep { Wind = wind, Hit = hit, Windup = windup, Shape = HitShape.Cone, Arc = arc, Reach = reach, Damage = dmg, Lunge = lunge, Hold = hold, HoldAt = ComboHoldAt };

        protected static ComboStep Lane(RigAction wind, RigAction hit, float windup, float length, float width, float dmg, float lunge = 0f, float hold = 0f) =>
            new ComboStep { Wind = wind, Hit = hit, Windup = windup, Shape = HitShape.Line, Reach = length, Width = width, Damage = dmg, Lunge = lunge, Hold = hold, HoldAt = ComboHoldAt };

        protected static ComboStep Area(RigAction wind, RigAction hit, float windup, float radius, float ahead, float dmg, float hold = 0f) =>
            new ComboStep { Wind = wind, Hit = hit, Windup = windup, Shape = HitShape.Circle, Reach = radius, Ahead = ahead, Damage = dmg, Hold = hold, HoldAt = ComboHoldAt };

        protected static ComboStep Ring(RigAction wind, RigAction hit, float windup, float inner, float outer, float dmg, float hold = 0f) =>
            new ComboStep { Wind = wind, Hit = hit, Windup = windup, Shape = HitShape.Donut, Inner = inner, Reach = outer, Damage = dmg, Hold = hold, HoldAt = ComboHoldAt };

        private void RebuildKit(byte form)
        {
            Kit.Clear();
            BuildKit(form);
            comboReadyAt = new float[Kit.Count];
            lastCombo = -1;
            ValidateKit();
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void ValidateKit()
        {
            foreach (var s in Kit)
            {
                if (s.Steps == null) continue;
                foreach (var st in s.Steps)
                {
                    ValidateStep(st);
                    if (st.Far != null) foreach (var far in st.Far) ValidateStep(far);
                }
            }
        }

        private void ValidateStep(ComboStep st)
        {
            if (Mathf.Max(MinWindup, Tell(st.Windup)) >= FastWindup || st.Shape == HitShape.Line || (st.Shape == HitShape.Cone && st.Arc <= FastArc)) return;
            Debug.LogError("[Boss] " + DisplayName + ": a " + st.Shape + " step with a " + st.Windup.ToString("F2") + " s windup breaks the fast-step rule");
        }

        protected bool StartCombo(in ComboString s)
        {
            if (!IsServer || IsDead || comboRunning || s.Steps == null || s.Steps.Length == 0) return false;
            comboRunning = true;
            StartCoroutine(RunCombo(s, ++comboToken));
            return true;
        }

        protected void AbortCombo()
        {
            AbortScripted();
            comboToken++;
            if (!comboRunning) return;
            comboRunning = false;
            attacking = false;
            busyUntil = Time.time;
            CancelTelegraphRpc();
            CancelConeRpc();
        }

        public bool ServerDebugCombo(int index)
        {
            if (!IsServer || index < 0 || index >= Kit.Count || comboRunning) return false;
            if (target == null) target = PickTarget();
            lastCombo = index;
            return StartCombo(Kit[index]);
        }

        private bool TryMeleeCombo(float dist) => PickCombo(dist, false);

        private bool TryRangedCombo(float dist) => PickCombo(dist, true);

        private bool Eligible(int i, float dist, bool ranged)
        {
            var s = Kit[i];
            if (s.Weight <= 0f || dist < s.MinRange || dist > s.MaxRange) return false;
            return ranged ? s.MinRange > attackRange && Time.time >= comboReadyAt[i] : s.MinRange <= attackRange;
        }

        private bool PickCombo(float dist, bool ranged)
        {
            if (!IsServer || Kit.Count == 0 || comboRunning) return false;
            if (comboReadyAt.Length != Kit.Count) System.Array.Resize(ref comboReadyAt, Kit.Count);
            float total = 0f;
            for (int i = 0; i < Kit.Count; i++) if (i != lastCombo && Eligible(i, dist, ranged)) total += Kit[i].Weight;
            int skip = lastCombo;
            if (total <= 0f)
            {
                if (lastCombo < 0 || lastCombo >= Kit.Count || !Eligible(lastCombo, dist, ranged)) return false;
                total = Kit[lastCombo].Weight;
                skip = -1;
            }
            float roll = Random.value * total;
            for (int i = 0; i < Kit.Count; i++)
            {
                if (i == skip || !Eligible(i, dist, ranged)) continue;
                roll -= Kit[i].Weight;
                if (roll > 0f) continue;
                lastCombo = i;
                comboReadyAt[i] = Time.time + Kit[i].Cooldown;
                return StartCombo(Kit[i]);
            }
            return false;
        }

        private bool ComboLive(int token) => token == comboToken && IsSpawned && !IsDead;

        private IEnumerator RunCombo(ComboString s, int token)
        {
            var steps = s.Steps;
            bool farTaken = false, opener = true;
            for (int i = 0; i < steps.Length; i++)
            {
                var st = steps[i];
                if (!farTaken && st.Far != null && st.Far.Length > 0 && target != null && FlatDistance(target.transform.position) > st.FarAt)
                {
                    steps = st.Far;
                    farTaken = true;
                    i = -1;
                    continue;
                }
                yield return RunStep(st, token, opener);
                if (!ComboLive(token)) yield break;
                opener = false;
            }
            ComboStrings++;
            busyUntil = Time.time;
            var pose = s.RecoverPose == RigAction.None ? RigAction.Recover : s.RecoverPose;
            if (s.Punish > 0f)
            {
                comboRunning = false;
                OpenPunish(s.Punish, pose == RigAction.Recover ? RigAction.Kneel : pose);
                yield break;
            }
            float rec = s.Recover * Pace;
            busyUntil = Time.time + rec;
            if (rec > 0f) PlayHeldRpc(pose, 0.4f, 0.5f, Mathf.Max(0f, rec - 0.4f));
            if (scaledDepth >= PokeDepth && rec > 0f && Random.value < PokeChance)
            {
                float at = Time.time + rec * PokeAt;
                while (Time.time < at)
                {
                    yield return null;
                    if (!ComboLive(token)) yield break;
                }
                PokeRpc();
                QuickPokes++;
                var poke = Random.value < 0.5f ? Cut(RigAction.Bash, RigAction.Bash, 0.5f, 90f, 3f, 0.7f) : Lane(RigAction.Thrust, RigAction.Thrust, 0.5f, 4f, 1.2f, 0.8f);
                yield return RunStep(poke, token, true);
                if (!ComboLive(token)) yield break;
                busyUntil = Time.time + rec * (1f - PokeAt);
            }
            comboRunning = false;
        }

        private void AimAtTarget()
        {
            if (target == null) target = PickTarget();
            if (target == null) return;
            var to = target.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.01f) return;
            strikeDir = to.normalized;
            transform.rotation = Quaternion.LookRotation(strikeDir);
        }

        // Bodies do not collide, so a lunge would otherwise end with the boss standing in the player's view.
        private float RoomToLunge(Vector3 dir)
        {
            if (target == null) return float.PositiveInfinity;
            var to = target.transform.position - transform.position;
            to.y = 0f;
            float along = Vector3.Dot(to, dir);
            if (along <= 0f) return float.PositiveInfinity;
            float clear = Mathf.Max(attackRange * RoomShare, health.BodyRadius + target.BodyRadius + LungeClearance);
            float aside = to.sqrMagnitude - along * along;
            return aside >= clear * clear ? float.PositiveInfinity : Mathf.Max(0f, along - Mathf.Sqrt(clear * clear - aside));
        }

        private IEnumerator RunStep(ComboStep st, int token, bool opener)
        {
            float windup = Mathf.Max(MinWindup, Tell(st.Windup) * Pace);
            if (opener)
            {
                AimAtTarget();
                windup += OffscreenGrace(transform.position, target);
            }
            float total = windup + st.Hold;
            attacking = true;
            strikeAt = float.PositiveInfinity;
            busyUntil = float.PositiveInfinity;
            if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
            ComboTelegraph(st, total);
            bool apex = st.Wind == st.Hit && !Mathf.Approximately(st.HoldAt, ComboHoldAt);
            if (apex) PlayHeldRpc(st.Hit, ApexPose, st.HoldAt, Mathf.Max(0f, total - ApexPose * (st.HoldAt + ApexLand)));
            else if (st.Wind == st.Hit) PlayHeldRpc(st.Hit, 0.35f, 0.08f, total);
            else PlayHeldRpc(st.Wind, windup, st.HoldAt, st.Hold);
            float release = Time.time + total;
            if (st.Track && !opener)
            {
                float trackUntil = Time.time + windup * ComboTrack;
                while (Time.time < trackUntil)
                {
                    yield return null;
                    if (!ComboLive(token)) yield break;
                    AimAtTarget();
                }
                ComboTelegraph(st, release - Time.time);
            }
            while (Time.time < release)
            {
                yield return null;
                if (!ComboLive(token)) yield break;
            }
            attacking = false;
            var origin = transform.position;
            var dir = strikeDir;
            if (!apex) PlayActionRpc(st.Hit, 0.35f);
            ResolveStep(st, origin, dir);
            st.OnRelease?.Invoke(origin, dir);
            if (st.Lunge > 0f)
            {
                float end = Time.time + ComboLunge;
                while (Time.time < end)
                {
                    float room = RoomToLunge(dir);
                    if (room <= 0f) break;
                    if (agent.enabled && agent.isOnNavMesh) agent.Move(dir * Mathf.Min(st.Lunge / ComboLunge * Time.deltaTime, room));
                    yield return null;
                    if (!ComboLive(token)) yield break;
                }
            }
            float gap = Time.time + ComboGap;
            while (Time.time < gap)
            {
                yield return null;
                if (!ComboLive(token)) yield break;
            }
        }

        private void ComboTelegraph(ComboStep st, float seconds)
        {
            var pos = transform.position;
            switch (st.Shape)
            {
                case HitShape.Line: LineTelegraphRpc(pos, strikeDir, st.Reach, st.Width, seconds); break;
                case HitShape.Circle: CircleTelegraphRpc(pos + strikeDir * st.Ahead, st.Reach, seconds, true); break;
                case HitShape.Donut: RingTelegraphRpc(pos + strikeDir * st.Ahead, st.Inner, st.Reach, seconds, true); break;
                default: ConeTelegraphRpc(pos, strikeDir, Mathf.Clamp(st.Arc, 10f, 360f), st.Reach, seconds); break;
            }
        }

        private void ResolveStep(ComboStep st, Vector3 origin, Vector3 dir)
        {
            var centre = origin + dir * st.Ahead;
            var victims = new List<Health>();
            switch (st.Shape)
            {
                case HitShape.Line:
                    var lift = Vector3.up * 0.9f;
                    foreach (var p in Standing())
                        if (Reaches(p) && p.Health.SegmentTouchesBody(origin + lift, origin + lift + dir * st.Reach, st.Width * 0.5f)) victims.Add(p.Health);
                    break;
                case HitShape.Circle:
                    victims = CombatQuery.Circle(centre + Vector3.up * 0.9f, st.Reach, Team.Players);
                    break;
                case HitShape.Donut:
                    foreach (var p in Standing())
                    {
                        if (!Reaches(p)) continue;
                        var d = p.transform.position - centre;
                        d.y = 0f;
                        float r = d.magnitude, body = p.Health.BodyRadius;
                        if (r >= st.Inner - body && r <= st.Reach + body) victims.Add(p.Health);
                    }
                    break;
                default:
                    victims = CombatQuery.Arc(origin, dir, st.Reach, st.Arc, Team.Players);
                    break;
            }
            foreach (var v in victims)
            {
                if (v == null || !v.IsAlive) continue;
                v.ServerDamage(Hit(st.Damage), origin + Vector3.up, NetworkObjectId);
                if (st.Knock > 0f)
                {
                    var away = v.transform.position - (st.Shape == HitShape.Cone || st.Shape == HitShape.Line ? origin : centre);
                    away.y = 0f;
                    KnockPlayer(v, (away.sqrMagnitude > 0.01f ? away.normalized : dir) * st.Knock + Vector3.up * st.Knock * 0.4f);
                }
                st.OnHit?.Invoke(v);
            }
            StrikeWakeRpc(st.Shape == HitShape.Cone || st.Shape == HitShape.Line ? origin : centre, dir, st.Shape == HitShape.Cone ? st.Arc : st.Shape == HitShape.Line ? 12f : 360f, st.Reach, st.Damage >= 1.3f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void PokeRpc() => Sfx.Play(Sound.Growl, transform.position + Vector3.up * 1.6f, 0.6f, 1.4f);
    }
}
