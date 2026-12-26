using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.Enemies
{
    public abstract partial class BossBrain
    {
        public enum DashStyle : byte { Charge, ShieldCharge, Blink, Leap }
        protected virtual DashStyle Dash => DashStyle.Charge;
        public DashStyle DashKind => Dash;

        public const float ShieldStopStagger = 0.3f, BlinkNovaDelay = 0.55f, BlinkNovaRadius = 3.4f, LeapRadius = 3.2f, LeapAir = 0.75f;
        public const float HugRange = 3.8f, RepulseRadius = 5.2f, RepulseTell = 1.5f, RepulseCooldown = 11f, CrushShare = 0.5f;
        public const float ReachRange = 12f, ReachTell = 1.25f, ReachWidth = 1.5f, ReachShare = 0.12f, ReachCooldownEarly = 13f, ReachCooldownLate = 18f, ReachFirst = 9f;
        public static readonly Color CrushTint = new Color(1f, 0.12f, 0.04f, 0.6f);

        protected virtual bool Crushes => true;
        protected virtual bool Pulls => true;
        protected virtual bool AutoDash => Hunts;
        protected virtual float HugLimit => 2.2f;

        public const float ScriptedDashGap = 0.5f, LeapHeight = 3.2f, LeapPunishShake = 14f;
        private bool scriptedDash;
        private int scriptedToken;
        private readonly System.Collections.Generic.HashSet<Health> scriptedHit = new System.Collections.Generic.HashSet<Health>();

        private float reachReadyAt = -1f, reachAt = -1f, reachLength;
        private ulong reachTarget;
        private Vector3 reachFrom, reachDir;
        public int ChainsThrown { get; private set; }

        private enum DashPhase { None, Tell, Moving, Nova }
        private DashPhase dashPhase;
        private float dashPhaseAt, dashLength, dashTravelled;
        private Vector3 dashDir, dashFrom, dashTo, dashMark;
        private readonly System.Collections.Generic.HashSet<Health> dashHit = new System.Collections.Generic.HashSet<Health>();
        private float hugSince = -1f, repulseReadyAt, repulseAt = -1f;

        public int ShieldStops { get; private set; }
        public int Repulses { get; private set; }

        public bool Dashing => dashPhase != DashPhase.None || scriptedDash;

        public override bool ServerBossDash()
        {
            if (target == null) target = PickTarget();
            if (target == null || !agent.enabled || !agent.isOnNavMesh || IsStunned || Dashing) return false;
            dashFrom = transform.position;
            dashDir = target.transform.position - transform.position;
            dashDir.y = 0f;
            if (dashDir.sqrMagnitude < 0.01f) return false;
            float dist = dashDir.magnitude;
            dashDir /= dist;
            transform.rotation = Quaternion.LookRotation(dashDir);
            agent.isStopped = true;
            attacking = false;
            dashHit.Clear();
            dashTravelled = 0f;
            float tell = Tell(BossDashTell);
            bossDashReadyAt = Time.time + BossDashCooldown;
            BossDashCount++;
            switch (Dash)
            {
                case DashStyle.Blink:
                {
                    var tp = target.GetComponent<PlayerLife>();
                    var behind = target.transform.position - target.transform.forward * 2.2f;
                    if (NavMesh.SamplePosition(behind, out var bh, 2.5f, NavMesh.AllAreas)) behind = bh.position;
                    dashTo = behind;
                    tell = Tell(0.65f) + OffscreenGrace(dashTo, target);
                    CircleTelegraphRpc(dashTo, BlinkNovaRadius, tell + BlinkNovaDelay, false);
                    BlinkTellRpc(transform.position, dashTo, tell);
                    break;
                }
                case DashStyle.Leap:
                {
                    var tp = target.GetComponent<PlayerLife>();
                    var land = tp != null ? PredictedFeet(tp, tell + LeapAir) : target.transform.position;
                    if (NavMesh.SamplePosition(land, out var lh, 3f, NavMesh.AllAreas)) land = lh.position;
                    dashMark = land;
                    dashTo = BesideMark(land);
                    tell = Tell(0.9f);
                    CircleTelegraphRpc(dashMark, LeapRadius, tell + LeapAir, false);
                    break;
                }
                default:
                    dashLength = Mathf.Clamp(dist - 1.2f, 3f, BossDashMax);
                    FreeLineTelegraphRpc(transform.position, dashDir, dashLength + 1.5f, 1.4f, tell);
                    break;
            }
            dashPhase = DashPhase.Tell;
            dashPhaseAt = Time.time + tell;
            busyUntil = Time.time + tell + 2.2f;
            PlayActionRpc(Dash == DashStyle.Leap ? RigAction.Leap : Dash == DashStyle.Blink ? RigAction.Vanish : RigAction.Windup, tell);
            BossDashRoarRpc(transform.position, (byte)Dash);
            return true;
        }

        public int BossDashCount { get; private set; }

        private void TickDash()
        {
            if (dashPhase == DashPhase.None) return;
            if (IsStunned || IsDead) { EndDash(); return; }
            if (dashPhase == DashPhase.Tell)
            {
                if (Time.time < dashPhaseAt) return;
                dashPhase = Dash == DashStyle.Blink ? DashPhase.Nova : DashPhase.Moving;
                dashPhaseAt = Time.time;
                if (Dash == DashStyle.Blink)
                {
                    agent.Warp(dashTo);
                    var face = target != null ? target.transform.position - dashTo : dashDir;
                    face.y = 0f;
                    if (face.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(face);
                    BlinkArriveRpc(dashTo);
                    PlayActionRpc(RigAction.HopBack, BlinkNovaDelay);
                    dashPhaseAt = Time.time + BlinkNovaDelay;
                }
                return;
            }
            if (dashPhase == DashPhase.Nova)
            {
                if (Time.time < dashPhaseAt) return;
                foreach (var v in CombatQuery.Circle(transform.position + Vector3.up * 0.9f, BlinkNovaRadius, Team.Players))
                {
                    v.ServerDamage(Hit(1.1f), transform.position, NetworkObjectId);
                    v.GetComponent<PlayerDebuffs>()?.ServerFrostbite(2.5f);
                }
                NovaFxRpc(transform.position);
                EndDash();
                return;
            }

            if (Dash == DashStyle.Leap)
            {
                float k = Mathf.Clamp01((Time.time - dashPhaseAt) / LeapAir);
                var p = Vector3.Lerp(dashFrom, dashTo, k);
                agent.Warp(new Vector3(p.x, Mathf.Lerp(dashFrom.y, dashTo.y, k), p.z));
                if (Rig != null) Rig.transform.localPosition = Vector3.up * Mathf.Sin(k * Mathf.PI) * 3.2f;
                LeapHeightRpcIfNeeded(k);
                if (k >= 1f)
                {
                    if (Rig != null) Rig.transform.localPosition = Vector3.zero;
                    foreach (var v in CombatQuery.Circle(dashMark + Vector3.up * 0.9f, LeapRadius, Team.Players))
                    {
                        v.ServerDamage(Hit(1.5f), dashMark, NetworkObjectId);
                        var away = v.transform.position - dashMark; away.y = 0f;
                        if (v.TryGetComponent<KnockbackReceiver>(out var kb)) kb.KnockbackRpc(away.normalized * 8f + Vector3.up * 3f);
                    }
                    LeapLandRpc(dashMark, LeapRadius);
                    EndDash();
                }
                return;
            }
            float step = BossDashSpeed * Time.deltaTime;
            var before = transform.position;
            agent.Move(dashDir * step);
            float moved = Vector3.Distance(before, transform.position);
            dashTravelled += moved;
            foreach (var victim in CombatQuery.Circle(transform.position + Vector3.up * 0.9f, 1.3f, Team.Players))
            {
                if (!dashHit.Add(victim)) continue;
                if (Dash == DashStyle.ShieldCharge && victim.TryGetComponent<KnightKit>(out var knight) && knight.ShieldRaised && Vector3.Dot(victim.transform.forward, -dashDir) > 0.35f)
                {
                    ShieldStops++;
                    ServerAddStagger(ShieldStopStagger);
                    ShieldStopRpc(victim.transform.position + Vector3.up * 1.2f);
                    EndDash();
                    return;
                }
                victim.ServerDamage(damage * 0.9f, transform.position - dashDir, NetworkObjectId);
                if (victim.TryGetComponent<KnockbackReceiver>(out var dashKb)) dashKb.KnockbackRpc(dashDir * 7f + Vector3.up * 2.5f);
            }
            if (moved < step * 0.3f || dashTravelled >= dashLength + 1f || (dashHit.Count > 0 && Dash == DashStyle.Charge))
            {
                PlayActionRpc(RigAction.Swing, 0.3f);
                EndDash();
            }
        }

        private int leapSent = -1;
        private void LeapHeightRpcIfNeeded(float k)
        {
            int step = Mathf.FloorToInt(k * 6f);
            if (step == leapSent) return;
            leapSent = step;
            LeapArcRpc(dashFrom, dashTo, LeapAir * (1f - k), k);
        }

        private void EndDash()
        {
            dashPhase = DashPhase.None;
            leapSent = -1;
            if (Rig != null && Dash == DashStyle.Leap) Rig.transform.localPosition = Vector3.zero;
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.isStopped = false;
            busyUntil = Mathf.Min(busyUntil, Time.time + 0.5f);
        }

        private void TickRepulse()
        {
            if (Dormant || Immune || InEntrance || IsStunned) { hugSince = -1f; return; }
            if (repulseAt > 0f)
            {
                if (Time.time < repulseAt) return;
                repulseAt = -1f;
                foreach (var v in CombatQuery.Circle(transform.position + Vector3.up * 0.9f, RepulseRadius, Team.Players))
                {
                    v.Unavoidable().Crushing().Tag(DisplayName + ": crushing blow").ServerDamage(v.Max.Value * CrushShare + v.Defense * Health.DefenseWeight, transform.position, NetworkObjectId);
                    var away = v.transform.position - transform.position; away.y = 0f;
                    if (v.TryGetComponent<KnockbackReceiver>(out var kb)) kb.KnockbackRpc(away.normalized * 11f + Vector3.up * 3.5f);
                }
                Repulses++;
                RepulseFxRpc(transform.position);
                return;
            }
            if (!Crushes || Punished || ComboRunning) { hugSince = -1f; return; }
            bool hugged = false;
            foreach (var p in PlayerLife.All)
                if (p != null && !p.Downed.Value && FlatDistance(p.transform.position) < HugRange) { hugged = true; break; }
            if (!hugged) { hugSince = -1f; return; }
            if (hugSince < 0f) hugSince = Time.time;
            if (Time.time - hugSince < HugLimit || Time.time < repulseReadyAt || Dashing || Casting) return;
            ServerRepulse();
        }

        public void ServerRepulse()
        {
            float tell = Tell(RepulseTell);
            repulseAt = Time.time + tell;
            repulseReadyAt = Time.time + RepulseCooldown;
            hugSince = -1f;
            TintedCircleRpc(transform.position, RepulseRadius, tell, CrushTint);
            PlayActionRpc(RigAction.Slam, tell + 0.2f);
            RepulseTellRpc(transform.position, tell);
        }

        private void TickReach()
        {
            if (Dormant || Immune || InEntrance || IsStunned || scaledDepth < 0) { reachAt = -1f; return; }
            if (reachAt > 0f)
            {
                if (Time.time < reachAt) return;
                reachAt = -1f;
                ResolveReach();
                return;
            }
            if (!Pulls || Punished || ComboRunning) return;
            if (reachReadyAt < 0f) { reachReadyAt = Time.time + ReachFirst; return; }
            if (Time.time < reachReadyAt || Dashing || Casting || repulseAt > 0f) return;
            PlayerLife far = null;
            float best = ReachRange;
            foreach (var p in PlayerLife.All)
            {
                if (p == null || !p.Targetable || !Reaches(p)) continue;
                float d = FlatDistance(p.transform.position);
                if (d > best && CombatQuery.ClearLine(transform.position + Vector3.up * 1.2f, p.Health)) { best = d; far = p; }
            }
            if (far == null) { reachReadyAt = Time.time + 2f; return; }
            ServerReach(far);
        }

        public void ServerReach(PlayerLife who)
        {
            float tell = Tell(ReachTell);
            reachReadyAt = Time.time + (scaledDepth <= 5 ? ReachCooldownEarly : ReachCooldownLate);
            reachAt = Time.time + tell;
            reachTarget = who.NetworkObjectId;
            reachFrom = transform.position + Vector3.up * 0.05f;
            var to = PredictedFeet(who, tell) - reachFrom;
            to.y = 0f;
            reachDir = to.sqrMagnitude > 0.1f ? to.normalized : transform.forward;
            reachLength = to.magnitude + 3f;
            FreeLineTelegraphRpc(reachFrom, reachDir, reachLength, ReachWidth, tell);
            PlayActionRpc(RigAction.Hurl, tell + 0.2f);
            ReachTellRpc(reachFrom, who.NetworkObjectId, tell);
        }

        private void ResolveReach()
        {
            ChainsThrown++;
            ReachFxRpc(reachFrom, reachDir, reachLength);
            foreach (var p in PlayerLife.All)
            {
                if (p == null || !p.Targetable || !Reaches(p)) continue;
                var rel = p.transform.position - reachFrom;
                rel.y = 0f;
                float along = Vector3.Dot(rel, reachDir);
                if (along < 0f || along > reachLength || (rel - reachDir * along).magnitude > ReachWidth * 0.5f + 0.35f || p.Evading) continue;
                p.Health.Unavoidable().Tag(DisplayName + ": chain").ServerDamage(p.Health.Max.Value * ReachShare + p.Health.Defense * Health.DefenseWeight, reachFrom + Vector3.up, NetworkObjectId);
                var home = transform.position + transform.forward * 2.4f - p.transform.position;
                home.y = 0f;
                float dist = home.magnitude;
                if (p.TryGetComponent<KnockbackReceiver>(out var kb)) kb.KnockbackRpc(home.normalized * Mathf.Clamp(dist * 1.7f, 9f, 30f) + Vector3.up * 6f);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ReachTellRpc(Vector3 at, ulong who, float seconds)
        {
            Sfx.Play(Sound.Chain, at + Vector3.up * 1.5f, 1f, 0.8f);
            var me = NetworkPlayer.Local;
            if (me != null && me.NetworkObjectId == who)
            {
                Sfx.Play2D(Sound.Chain, 0.9f);
                UI.GameHud.ShowCombo(me.transform.position + me.transform.forward * 2f + Vector3.up * 1.6f, "CHAIN! STEP ASIDE", new Color(1f, 0.4f, 0.3f));
            }
            UI.Tips.OfferNow("reach", "STAY FAR FROM A GUARDIAN and it throws a CHAIN along the red line: step out of the line or be dragged to its feet.");
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ReachFxRpc(Vector3 from, Vector3 dir, float length)
        {
            Sfx.Play(Sound.Chain, from + dir * (length * 0.5f) + Vector3.up, 1f, 1.1f);
            for (float d = 1f; d < length; d += 1.2f) Vfx.Embers(from + dir * d + Vector3.up * 0.9f, 2, new Color(0.7f, 0.7f, 0.75f), 1.5f, 0.05f, 0.35f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BossDashRoarRpc(Vector3 at, byte style)
        {
            Sfx.Play(style == (byte)DashStyle.Blink ? Sound.Frost : Sound.Roar, at + Vector3.up * 1.5f, 0.9f, style == (byte)DashStyle.Leap ? 0.85f : 1.1f);
            Vfx.Smoke(at, 3, 0.5f, 0.7f);
            if (style == (byte)DashStyle.ShieldCharge) UI.Tips.OfferNow("shieldcharge", "THE GRAVEWARDEN CHARGES SHIELD FIRST: get out of the line - or, as a Knight, meet it with your shield up and stop it dead.");
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BlinkTellRpc(Vector3 from, Vector3 to, float seconds)
        {
            Vfx.Ring(from + Vector3.up * 0.05f, 1.4f, new Color(0.5f, 0.8f, 1f), seconds);
            Vfx.Embers(to + Vector3.up * 0.6f, 14, new Color(0.6f, 0.85f, 1f), 1.5f, 0.06f, seconds);
            Sfx.Play(Sound.Whisper, to, 0.8f, 1.3f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BlinkArriveRpc(Vector3 at)
        {
            Vfx.Flash(at + Vector3.up * 1.2f, new Color(0.6f, 0.85f, 1f), 2f, 6f, 0.25f);
            Sfx.Play(Sound.Frost, at, 1f, 0.8f);
            UI.Tips.OfferNow("blink", "THE LICH BLINKS BEHIND YOU and a frost nova follows: when the cold gathers at your back, move.");
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void NovaFxRpc(Vector3 at)
        {
            Vfx.Ring(at + Vector3.up * 0.05f, BlinkNovaRadius, new Color(0.55f, 0.85f, 1f), 0.5f);
            Vfx.Embers(at + Vector3.up, 18, new Color(0.7f, 0.9f, 1f), 4f, 0.07f, 0.8f);
            Sfx.Play(Sound.Shatter, at, 1f, 0.9f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void LeapArcRpc(Vector3 from, Vector3 to, float left, float k)
        {
            if (IsServer || Rig == null) return;

            Rig.transform.localPosition = Vector3.up * Mathf.Sin(k * Mathf.PI) * 3.2f;
            if (left <= 0.05f) Rig.transform.localPosition = Vector3.zero;
        }

        protected bool DashTo(Vector3 to, float speed, float tell, float width, float dmg, RigAction pose = RigAction.Charge, float hop = 0f, System.Action then = null)
        {
            if (!IsServer || Dashing || IsDead || speed <= 0f || !agent.enabled || !agent.isOnNavMesh) return false;
            var from = transform.position;
            var dir = to - from;
            dir.y = 0f;
            float dist = dir.magnitude;
            if (dist < 0.5f) return false;
            dir /= dist;
            float wait = Tell(tell) + OffscreenGrace(from, target);
            float run = dist / speed;
            scriptedDash = true;
            attacking = false;
            agent.isStopped = true;
            transform.rotation = Quaternion.LookRotation(dir);
            castUntil = Time.time + wait + run;
            busyUntil = Mathf.Max(busyUntil, castUntil + ScriptedDashGap);
            FreeLineTelegraphRpc(from, dir, dist + 1f, width, wait);
            PlayHeldRpc(pose, wait, 0.5f, run);
            StartCoroutine(RunDash(++scriptedToken, dir, dist, speed, wait, width, Hit(dmg), hop, then));
            return true;
        }

        private System.Collections.IEnumerator RunDash(int token, Vector3 dir, float dist, float speed, float wait, float width, float dmg, float hop, System.Action then)
        {
            float go = Time.time + wait;
            while (Time.time < go)
            {
                yield return null;
                if (!ScriptedLive(token)) { EndScripted(token); yield break; }
            }
            if (hop > 0f) RootArcRpc(dist / speed, hop);
            scriptedHit.Clear();
            float travelled = 0f;
            while (travelled < dist)
            {
                float step = Mathf.Min(speed * Time.deltaTime, dist - travelled);
                var before = transform.position;
                agent.Move(dir * step);
                float moved = Vector3.Distance(before, transform.position);
                travelled += moved;
                foreach (var victim in CombatQuery.Circle(transform.position + Vector3.up * 0.9f, width * 0.5f + 0.4f, Team.Players))
                {
                    if (!scriptedHit.Add(victim)) continue;
                    victim.ServerDamage(dmg, transform.position - dir, NetworkObjectId);
                    if (victim.TryGetComponent<KnockbackReceiver>(out var kb)) kb.KnockbackRpc(dir * 7f + Vector3.up * 2.5f);
                }
                if (moved < step * 0.3f) break;
                yield return null;
                if (!ScriptedLive(token)) { EndScripted(token); yield break; }
            }
            EndScripted(token);
            then?.Invoke();
        }

        // The blow falls on the mark; the body lands short of it, so a leap at a player does not end inside their view.
        private Vector3 BesideMark(Vector3 mark) => Beside(mark, transform.position);

        protected Vector3 Beside(Vector3 mark, Vector3 from)
        {
            var back = from - mark;
            back.y = 0f;
            back = back.sqrMagnitude > 0.01f ? back.normalized : -transform.forward;
            var land = mark + back * attackRange * RoomShare;
            if (NavMesh.Raycast(mark, land, out var wall, NavMesh.AllAreas)) land = wall.position;
            return NavMesh.SamplePosition(land, out var floor, 1.5f, NavMesh.AllAreas) ? floor.position : mark;
        }

        protected bool LeapSlam(Vector3 at, float tell, float air, float radius, float dmg, float punish, System.Action then = null)
        {
            if (!IsServer || Dashing || IsDead || !agent.enabled || !agent.isOnNavMesh) return false;
            if (NavMesh.SamplePosition(at, out var hit, 3f, NavMesh.AllAreas)) at = hit.position;
            float wait = Tell(tell);
            air = Mathf.Max(0.1f, air);
            scriptedDash = true;
            attacking = false;
            agent.isStopped = true;
            var face = at - transform.position;
            face.y = 0f;
            if (face.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(face);
            castUntil = Time.time + wait + air;
            busyUntil = Mathf.Max(busyUntil, castUntil + ScriptedDashGap);
            CircleTelegraphRpc(at, radius, wait + air, false);
            PlayActionRpc(RigAction.JumpSlam, wait + air + 0.3f);
            StartCoroutine(RunLeap(++scriptedToken, at, wait, air, radius, Hit(dmg), punish, then));
            return true;
        }

        private System.Collections.IEnumerator RunLeap(int token, Vector3 at, float wait, float air, float radius, float dmg, float punish, System.Action then)
        {
            float go = Time.time + wait;
            while (Time.time < go)
            {
                yield return null;
                if (!ScriptedLive(token)) { EndScripted(token); yield break; }
            }
            var from = transform.position;
            var land = BesideMark(at);
            RootArcRpc(air, LeapHeight);
            float start = Time.time;
            while (true)
            {
                float k = Mathf.Clamp01((Time.time - start) / air);
                agent.Warp(Vector3.Lerp(from, land, k));
                if (k >= 1f) break;
                yield return null;
                if (IsDead || !IsSpawned) { EndScripted(token); yield break; }
            }
            foreach (var v in CombatQuery.Circle(at + Vector3.up * 0.9f, radius, Team.Players))
            {
                v.ServerDamage(dmg, at, NetworkObjectId);
                var away = v.transform.position - at;
                away.y = 0f;
                if (v.TryGetComponent<KnockbackReceiver>(out var kb)) kb.KnockbackRpc((away.sqrMagnitude > 0.01f ? away.normalized : transform.forward) * 8f + Vector3.up * 3f);
            }
            ImpactFxRpc(at, LeapPunishShake);
            LeapLandRpc(at, radius);
            if (token != scriptedToken) yield break;
            EndScripted(token);
            OpenPunish(punish);
            then?.Invoke();
        }

        private bool ScriptedLive(int token) => token == scriptedToken && IsSpawned && !IsDead && !IsStunned;

        private void AbortScripted()
        {
            if (!scriptedDash) return;
            EndScripted(scriptedToken);
            scriptedToken++;
        }

        private void EndScripted(int token)
        {
            if (token != scriptedToken || !scriptedDash) return;
            scriptedDash = false;
            castUntil = Mathf.Min(castUntil, Time.time);
            busyUntil = Mathf.Min(busyUntil, Time.time + ScriptedDashGap);
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.isStopped = false;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RootArcRpc(float seconds, float height) => StartCoroutine(RootArc(seconds, height));

        private System.Collections.IEnumerator RootArc(float seconds, float height)
        {
            float start = Time.time;
            while (Rig != null && Time.time - start < seconds)
            {
                Rig.transform.localPosition = Vector3.up * Mathf.Sin(Mathf.Clamp01((Time.time - start) / seconds) * Mathf.PI) * height;
                yield return null;
            }
            if (Rig != null) Rig.transform.localPosition = Vector3.zero;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void LeapLandRpc(Vector3 at, float radius)
        {
            if (Rig != null) Rig.transform.localPosition = Vector3.zero;
            Vfx.Ring(at + Vector3.up * 0.05f, radius, new Color(1f, 0.85f, 0.5f), 0.5f);
            Vfx.Smoke(at, 6, 1f, 1f);
            FxSprite.Scorch(at + Vector3.up * 0.02f, 1.8f);
            Sfx.Play(Sound.Slam, at, 1f, 0.75f);
            CameraShakeNear(at);
        }

        private static void CameraShakeNear(Vector3 at)
        {
            var me = NetworkPlayer.Local;
            if (me != null && (me.transform.position - at).sqrMagnitude < 15f * 15f) Sfx.Play2D(Sound.Slam, 0.3f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ShieldStopRpc(Vector3 at)
        {
            Sfx.Play(Sound.Block, at, 1f, 0.7f);
            Sfx.Play(Sound.Slam, at, 0.8f, 0.9f);
            Vfx.HitImpact(at, Vector3.up, 1f, new Color(1f, 0.85f, 0.5f));
            UI.GameHud.ShowCombo(at + Vector3.up * 0.6f, "SHIELD WALL!", new Color(1f, 0.85f, 0.45f));
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RepulseTellRpc(Vector3 at, float seconds)
        {
            Vfx.Embers(at + Vector3.up, 24, new Color(1f, 0.35f, 0.2f), 2f, 0.07f, seconds);
            Sfx.Play(Sound.Roar, at + Vector3.up * 1.5f, 1f, 0.7f);
            var me = NetworkPlayer.Local;
            if (me != null && FlatDistance(me.transform.position) < RepulseRadius + 1.5f)
            {
                Sfx.Play2D(Sound.Creak, 1f);
                UI.GameHud.ShowCombo(at + Vector3.up * (health != null ? health.CenterHeight * 2.4f : 3f), "CRUSHING BLOW - GET OUT", new Color(1f, 0.3f, 0.2f));
            }
            UI.Tips.OfferNow("repulse", "HUG A GUARDIAN TOO LONG and it raises a CRUSHING BLOW: a red ring fills round it, and anyone still inside loses half their health. Shields do not stop it. Leave the ring.");
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RepulseFxRpc(Vector3 at)
        {
            Vfx.Ring(at + Vector3.up * 0.05f, RepulseRadius, new Color(1f, 0.55f, 0.3f), 0.5f);
            Vfx.Smoke(at, 8, RepulseRadius * 0.5f, 0.9f);
            Sfx.Play(Sound.Slam, at, 1f, 0.65f);
        }
    }
}
