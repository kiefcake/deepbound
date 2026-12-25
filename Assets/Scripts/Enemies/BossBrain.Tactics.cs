using System.Collections;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.Enemies
{
    public enum MoveStyle : byte { None, Strafe, Leap, Blink, Retreat }
    public enum RoleKind : byte { None, Spread, Soak, TetherNear, TetherFar, Intercept }
    public enum GimmickKind : byte { None, Quadrants, Lanes, ClosingWalls, TileSequence }

    public struct BossTactics
    {
        public MoveStyle Move;
        public float MoveEvery;
        public RoleKind Role;
        public string RoleName;
        public int RoleGate;
        public float RoleEvery, RoleRadius, RoleHit, AilmentSeconds, PoolSeconds;
        public int RoleCount;
        public Ailment RoleAilment;
        public GimmickKind Gimmick;
        public string GimmickName;
        public int GimmickGate;
        public float GimmickEvery, GimmickHit;
        public Ailment GimmickAilment;
        public Color Tint;
    }

    public abstract partial class BossBrain
    {
        protected virtual BossTactics Tactics => default;
        public BossTactics CurrentTactics => Tactics;

        public const float StrafeSpeed = 5.5f, StrafeMin = 3.5f, StrafeMax = 7f, RetreatMin = 8f, RetreatMax = 10.5f, GlideLimit = 2.2f;
        public const float MoveLeapTell = 0.9f, MoveLeapAir = 0.8f, MoveLeapRadius = 2.8f, MoveLeapHit = 0.8f, MoveLeapPunish = 0.6f;
        public const float MoveBlinkTell = 0.55f, MoveBlinkMin = 5.5f, MoveBlinkMax = 8f, TacticsGap = 2.5f;
        public const float EmpowerPerStack = 0.1f, EmpowerSeconds = 20f;
        public const int EmpowerMax = 3;

        private float nextMove = -1f, nextRole = -1f, nextGimmick = -1f, tacticsBusyUntil, empowerUntil;
        private int empowerStacks, clientEmpower;
        private bool empowerModifierAdded;
        private float clientEmpowerUntil, nextEmpowerFx;

        public int BossMoves { get; private set; }
        public float LastMoveDistance { get; private set; }
        public MoveStyle LastMove { get; private set; }
        public int EmpowerStacks => Time.time < empowerUntil ? empowerStacks : 0;
        public float EmpoweredTaken => 1f - EmpowerPerStack * EmpowerStacks;

        protected virtual bool HoldsGround => false;

        private bool TacticsFree => !HoldsGround && !ComboRunning && !attacking && !Casting && !Dashing && !Punished && !Broken.Value && !IsStunned;

        private float GateRamp => GateCount > 0 ? Mathf.Lerp(1f, 0.7f, gatesPassed / (float)GateCount) : 1f;

        private void TickTactics()
        {
            if (!empowerModifierAdded)
            {
                empowerModifierAdded = true;
                health.IncomingModifiers.Add((d, from) => d >= KillDamage ? d : d * EmpoweredTaken);
            }
            TickRoles();
            TickZones();
            if (Dormant || InEntrance || IsStunned) return;
            if (CurrentStance == Stance.Transition) { AbortTactics(); return; }
            if (Immune || Broken.Value || target == null || World.DungeonDirector.TestMode) return;
            var t = Tactics;
            float now = Time.time;
            if (nextMove < 0f)
            {
                nextMove = now + Mathf.Max(4f, t.MoveEvery * 0.6f);
                nextRole = now + Mathf.Max(8f, t.RoleEvery * 0.5f);
                nextGimmick = now + Mathf.Max(10f, t.GimmickEvery * 0.5f);
            }
            if (t.Move != MoveStyle.None && now >= nextMove && TacticsFree)
                nextMove = now + (Reposition(t.Move) ? t.MoveEvery * GateRamp / Cadence : 1.5f);
            if (now < tacticsBusyUntil || HoldsGround) return;
            if (t.Role != RoleKind.None && gatesPassed >= t.RoleGate && now >= nextRole && roleNow == RoleKind.None)
                nextRole = now + (BeginRole(t) ? t.RoleEvery * GateRamp / Cadence : 2f);
            else if (t.Gimmick != GimmickKind.None && gatesPassed >= t.GimmickGate && now >= nextGimmick && zones.Count == 0 && TacticsFree)
                nextGimmick = now + (BeginGimmick(t) ? t.GimmickEvery * GateRamp / Cadence : 2f);
        }

        private void AbortTactics()
        {
            EndRole();
            zones.Clear();
        }

        public string LastRepositionMiss { get; private set; } = "";

        public bool ServerDebugReposition(MoveStyle style)
        {
            if (target == null) target = PickTarget();
            if (target == null) { LastRepositionMiss = "no target"; return false; }
            return Reposition(style);
        }

        private bool Reposition(MoveStyle style)
        {
            if (!IsServer || target == null || Dashing || !agent.enabled || !agent.isOnNavMesh)
            {
                LastRepositionMiss = "blocked: target " + (target != null) + " dashing " + Dashing + " agent " + agent.enabled + " on navmesh " + agent.isOnNavMesh;
                return false;
            }
            var me = transform.position;
            var foe = target.transform.position;
            var off = me - foe;
            off.y = 0f;
            if (off.sqrMagnitude < 0.25f) off = -target.transform.forward;
            float side = Random.value < 0.5f ? -1f : 1f;
            bool ok;
            switch (style)
            {
                case MoveStyle.Leap:
                {
                    var land = foe + Quaternion.Euler(0f, side * Random.Range(20f, 60f), 0f) * off.normalized * Random.Range(1f, 2.5f);
                    ok = LeapSlam(InArena(land), MoveLeapTell, MoveLeapAir, MoveLeapRadius, MoveLeapHit, MoveLeapPunish);
                    break;
                }
                case MoveStyle.Blink:
                {
                    var to = me;
                    for (int tries = 0; tries < 6 && (to - me).sqrMagnitude <= 4f; tries++)
                        to = InArena(foe + Quaternion.Euler(0f, (tries % 2 == 0 ? side : -side) * Random.Range(70f, 160f), 0f) * off.normalized * Random.Range(MoveBlinkMin, MoveBlinkMax));
                    ok = (to - me).sqrMagnitude > 4f && StartMove(BlinkMove(++scriptedToken, to), MoveBlinkTell + 0.3f);
                    if (ok) BlinkOutRpc(me, to, Tactics.Tint, MoveBlinkTell);
                    break;
                }
                case MoveStyle.Retreat:
                {
                    var to = InArena(foe + Quaternion.Euler(0f, side * Random.Range(10f, 40f), 0f) * off.normalized * Random.Range(RetreatMin, RetreatMax));
                    ok = (to - me).sqrMagnitude > 4f && StartMove(Glide(++scriptedToken, to), GlideLimit);
                    break;
                }
                default:
                {
                    float dist = Mathf.Clamp(off.magnitude, StrafeMin, StrafeMax);
                    var to = InArena(foe + Quaternion.Euler(0f, side * Random.Range(55f, 95f), 0f) * off.normalized * dist);
                    ok = (to - me).sqrMagnitude > 2.25f && StartMove(Glide(++scriptedToken, to), GlideLimit);
                    if (!ok) LastRepositionMiss = "strafe spot " + Vector3.Distance(me, to).ToString("F1") + " m away (want " + dist.ToString("F1") + " m around the target)";
                    break;
                }
            }
            if (!ok)
            {
                if (style != MoveStyle.Strafe) LastRepositionMiss = style + " found no spot";
                return false;
            }
            LastRepositionMiss = "";
            BossMoves++;
            LastMove = style;
            return true;
        }

        private Vector3 InArena(Vector3 want)
        {
            if (ArenaBounds(out var centre, out var size) && size.x > 2f && size.y > 2f)
            {
                float hx = size.x / 2f - 1.5f, hz = size.y / 2f - 1.5f;
                want.x = Mathf.Clamp(want.x, centre.x - hx, centre.x + hx);
                want.z = Mathf.Clamp(want.z, centre.z - hz, centre.z + hz);
            }
            if (NavMesh.Raycast(transform.position, want, out var hit, NavMesh.AllAreas)) want = hit.position;
            return NavMesh.SamplePosition(want, out var on, 2f, NavMesh.AllAreas) ? on.position : transform.position;
        }

        private bool StartMove(IEnumerator run, float seconds)
        {
            scriptedDash = true;
            attacking = false;
            agent.isStopped = true;
            castUntil = Time.time + seconds;
            busyUntil = Mathf.Max(busyUntil, castUntil + ScriptedDashGap);
            StartCoroutine(run);
            return true;
        }

        private void FaceTargetNow()
        {
            if (target == null) return;
            var face = target.transform.position - transform.position;
            face.y = 0f;
            if (face.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(face);
        }

        private IEnumerator Glide(int token, Vector3 to)
        {
            var from = transform.position;
            float end = Time.time + GlideLimit;
            float speed = Mathf.Max(StrafeSpeed, moveSpeed * 1.6f);
            while (Time.time < end)
            {
                var left = to - transform.position;
                left.y = 0f;
                if (left.magnitude < 0.3f) break;
                float step = Mathf.Min(speed * Time.deltaTime, left.magnitude);
                var before = transform.position;
                agent.Move(left.normalized * step);
                FaceTargetNow();
                if (Vector3.Distance(before, transform.position) < step * 0.3f) break;
                yield return null;
                if (!ScriptedLive(token)) { EndScripted(token); yield break; }
            }
            LastMoveDistance = Vector3.Distance(from, transform.position);
            EndScripted(token);
        }

        private IEnumerator BlinkMove(int token, Vector3 to)
        {
            var from = transform.position;
            PlayActionRpc(RigAction.Vanish, MoveBlinkTell + 0.2f);
            float go = Time.time + MoveBlinkTell;
            while (Time.time < go)
            {
                yield return null;
                if (!ScriptedLive(token)) { EndScripted(token); yield break; }
            }
            agent.Warp(to);
            FaceTargetNow();
            BlinkInRpc(to, Tactics.Tint);
            LastMoveDistance = Vector3.Distance(from, to);
            EndScripted(token);
        }

        public void ServerDebugClearEmpower()
        {
            empowerStacks = 0;
            empowerUntil = 0f;
        }

        private void Empower()
        {
            empowerStacks = Mathf.Min(EmpowerMax, EmpowerStacks + 1);
            empowerUntil = Time.time + EmpowerSeconds;
            EmpowerRpc((byte)empowerStacks, EmpowerSeconds, Tactics.Tint);
        }

        private void TickTacticsFx()
        {
            TickRoleFx();
            if (clientEmpower <= 0 || Time.time >= clientEmpowerUntil || Time.time < nextEmpowerFx) return;
            nextEmpowerFx = Time.time + 0.25f / clientEmpower;
            var c = Tactics.Tint;
            Vfx.Mote(transform.position, (c.maxColorComponent > 0.01f ? c : new Color(1f, 0.4f, 0.2f)) * 1.2f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void EmpowerRpc(byte stacks, float seconds, Color tint)
        {
            clientEmpower = stacks;
            clientEmpowerUntil = Time.time + seconds;
            Vfx.Flash(transform.position + Vector3.up * 2f, tint, 4f, 8f, 0.5f);
            Vfx.Embers(transform.position + Vector3.up * 1.5f, 16 + 6 * stacks, tint, 3f, 0.07f, 1f);
            Sfx.Play(Sound.Roar, transform.position + Vector3.up * 2f, 0.8f, 1.2f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BlinkOutRpc(Vector3 from, Vector3 to, Color tint, float seconds)
        {
            var c = tint.maxColorComponent > 0.01f ? tint : new Color(0.6f, 0.4f, 1f);
            Vfx.Smoke(from, 4, 0.6f, seconds + 0.4f);
            Vfx.Embers(from + Vector3.up, 14, c, 2f, 0.06f, seconds);
            Vfx.Ring(to + Vector3.up * 0.05f, 1.2f, c, seconds);
            Vfx.Embers(to + Vector3.up * 0.4f, 10, c, 1.2f, 0.05f, seconds);
            Sfx.Play(Sound.Whisper, from + Vector3.up, 0.9f, 0.8f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BlinkInRpc(Vector3 at, Color tint)
        {
            var c = tint.maxColorComponent > 0.01f ? tint : new Color(0.6f, 0.4f, 1f);
            Vfx.Flash(at + Vector3.up * 1.2f, c, 2f, 6f, 0.3f);
            Vfx.Smoke(at, 3, 0.5f, 0.8f);
            Sfx.Play(Sound.Shade, at + Vector3.up, 0.8f, 1.1f);
        }
    }
}
