using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public partial class EnemyBrain
    {
        public const float SightHalfAngle = 62f, AlertHalfAngle = 110f, SenseRadius = 2.6f;
        public const float NoticeNear = 0.3f, NoticeFar = 1.2f, AlertNotice = 0.45f, KeenNotice = 0.75f;
        public const float SuspicionFade = 0.5f, SuspectSearch = 6f, SuspectChase = 0.3f, SuspectTurn = 140f, UnawareSuspicion = 0.5f;
        public const float AlertSeconds = 10f, CallRadius = 12f, CallDelay = 0.18f, CallPerMetre = 0.035f, CallJitter = 0.2f;
        public const float CorpseRadius = 9f, CorpseGlance = 1.2f, CorpseSearch = 5f, FalterSeconds = 0.6f;
        public const float GlanceMin = 2.5f, GlanceMax = 6f, GazeReach = 80f, NoticeTurn = 720f, NoticeTurnSeconds = 0.6f;
        public const float WoundedFrom = 0.45f, WoundedFull = 0.15f, WoundedPace = 0.85f, SuspectQuiet = 3f;

        public readonly NetworkVariable<EnemyGaze> GazeNow = new NetworkVariable<EnemyGaze>();

        private PlayerLife suspect;
        private Vector3 suspectSeenAt, sightAxis = Vector3.forward, glanceAt, callerAt;
        private float suspicion, lastScanAt = -1f, alertUntil, glanceUntil, falterUntil, nextGlance, noticedAt = -10f, calledAt, suspectToldAt = -10f;
        private sbyte glanceYaw;
        private Health called;
        private bool callPack;
        private ulong gazeId;
        private Health gazeHealth;
        private Transform gazeBody;

        public float Suspicion => suspicion;
        public bool Suspicious => suspect != null;
        public bool AwaitingCall => called != null;
        public int Suspected { get; private set; }
        public int Calls { get; private set; }
        public int CorpsesSeen { get; private set; }
        public int Falters { get; private set; }

        private bool UsesSenses => Searcher && !Disguised;
        private bool Alert => Investigating || Time.time < alertUntil || Time.time - health.LastHurtTime < AlertSeconds;

        public float Wounded => IsBoss || IsDead || health.Max.Value <= 0f ? 0f : Mathf.InverseLerp(WoundedFrom, WoundedFull, health.Fraction);

        public bool ServerSees(PlayerLife p, float distance)
        {
            if (!UsesSenses || distance <= RestSense) return true;
            var to = p.transform.position - transform.position;
            to.y = 0f;
            return Vector3.Angle(sightAxis, to) <= (Alert ? AlertHalfAngle : RestSight);
        }

        private bool Notices(PlayerLife seen, float distance, float dt)
        {
            if (!UsesSenses || distance <= RestSense || Time.time - health.LastHurtTime < 1f)
            {
                ClearSuspicion();
                return true;
            }
            if (suspect == null)
            {
                Suspected++;
                if (Time.time - suspectToldAt > SuspectQuiet) SuspectRpc();
                suspectToldAt = Time.time;
            }
            suspect = seen;
            suspectSeenAt = seen.transform.position;
            float need = Mathf.Lerp(NoticeNear, NoticeFar, Mathf.InverseLerp(SenseRadius, aggroRange, distance))
                * (Alert ? AlertNotice : 1f) * (Elite.Value || IsChampion ? KeenNotice : 1f) * (IsResting ? RestNotice : 1f);
            suspicion += dt / need;
            if (suspicion < 1f) return false;
            ClearSuspicion();
            return true;
        }

        private void LoseSuspect(float dt)
        {
            if (suspect == null) return;
            if (suspicion >= SuspectChase)
            {
                var at = suspectSeenAt;
                ClearSuspicion();
                Search(at, SuspectSearch);
                return;
            }
            suspicion -= dt * SuspicionFade;
            if (suspicion <= 0f) ClearSuspicion();
        }

        private void ClearSuspicion()
        {
            suspect = null;
            suspicion = 0f;
        }

        private void Search(Vector3 at, float seconds)
        {
            if (target != null || Lured) return;
            investigateAt = at;
            investigateUntil = Time.time + seconds;
        }

        private bool TickSuspicion()
        {
            if (suspect == null) return false;
            if (!PlayerLife.CanTarget(suspect.Health))
            {
                ClearSuspicion();
                return false;
            }
            agent.isStopped = true;
            if (!IsResting) TurnToward(suspect.transform.position, SuspectTurn);
            return true;
        }

        private void TurnToward(Vector3 at, float degreesPerSecond)
        {
            var look = at - transform.position;
            look.y = 0f;
            if (look.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(look), degreesPerSecond * Time.deltaTime);
        }

        public bool ServerCall(Health found, EnemyBrain by, float distance)
        {
            if (IsDead || target != null || called != null || found == null) return false;
            if (!UsesSenses)
            {
                target = found;
                return true;
            }
            called = found;
            callerAt = by.health.Center;
            calledAt = Time.time + CallDelay + distance * CallPerMetre + Random.Range(0f, CallJitter);
            ClearSuspicion();
            Calls++;
            return true;
        }

        private bool TickCall()
        {
            if (called == null) return false;
            if (target != null || !PlayerLife.CanTarget(called))
            {
                called = null;
                return false;
            }
            if (Time.time < calledAt)
            {
                agent.isStopped = true;
                return true;
            }
            target = called;
            called = null;
            alertUntil = Time.time + AlertSeconds;
            ServerAddThreat(target.NetworkObjectId, 1f);
            return false;
        }

        private void ServerWarnOfFall()
        {
            bool leader = Elite.Value || IsChampion;
            var at = health.Center;
            foreach (var e in All)
            {
                if (e == null || e == this || e.IsDead || !e.IsSpawned) continue;
                if ((e.transform.position - transform.position).sqrMagnitude > CorpseRadius * CorpseRadius) continue;
                e.ServerSawFall(at, leader);
            }
        }

        private void ServerSawFall(Vector3 at, bool leader)
        {
            if (!UsesSenses) return;
            var eye = transform.position + Vector3.up * 1.5f;
            if (Physics.Linecast(eye, at, out var hit, ~0, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<Health>() == null) return;
            CorpsesSeen++;
            glanceAt = at;
            glanceUntil = Time.time + CorpseGlance;
            alertUntil = Time.time + AlertSeconds;
            if (target == null)
            {
                if (!Investigating && called == null) Search(at, CorpseSearch);
                return;
            }
            if (!leader || attacking || lunging) return;
            Falters++;
            falterUntil = Time.time + FalterSeconds;
            busyUntil = Mathf.Max(busyUntil, falterUntil);
            PlayActionRpc(RigAction.Stagger, FalterSeconds);
        }

        private void ServerTickGaze()
        {
            var fwd = transform.forward;
            fwd.y = 0f;
            fwd = fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.forward;
            var g = new EnemyGaze();
            bool looking = true;
            var look = Vector3.zero;
            if (IsDead || Disguised || !IsBoss && !UsesSenses) looking = false;
            else if (Time.time < falterUntil) Point(ref g, glanceAt, out look);
            else if (target != null) Watch(ref g, target, out look);
            else if (called != null) Point(ref g, callerAt, out look);
            else if (suspect != null) Watch(ref g, suspect.Health, out look);
            else if (Time.time < glanceUntil) Point(ref g, glanceAt, out look);
            else if (Lured) Point(ref g, lureAt + Vector3.up, out look);
            else if (Investigating) Point(ref g, investigateAt + Vector3.up * 1.2f, out look);
            else
            {
                looking = false;
                if (Time.time >= nextGlance)
                {
                    nextGlance = Time.time + Random.Range(GlanceMin, GlanceMax);
                    int reach = IsResting ? Random.Range(5, 12) : Random.Range(12, 36);
                    glanceYaw = Random.value < 0.45f ? (sbyte)0 : (sbyte)(reach * (Random.value < 0.5f ? -1 : 1));
                }
                g.Yaw = glanceYaw;
            }
            if (looking)
            {
                var to = look - transform.position;
                to.y = 0f;
                float a = to.sqrMagnitude > 0.01f ? Mathf.Clamp(Vector3.SignedAngle(fwd, to, Vector3.up), -GazeReach, GazeReach) : 0f;
                sightAxis = Quaternion.Euler(0f, a, 0f) * fwd;
            }
            else sightAxis = Quaternion.Euler(0f, g.YawDegrees, 0f) * fwd;
            if (!GazeNow.Value.Equals(g)) GazeNow.Value = g;
        }

        private static void Watch(ref EnemyGaze g, Health who, out Vector3 look)
        {
            g.Mode = GazeMode.Watch;
            g.On = who.NetworkObjectId;
            look = who.transform.position;
        }

        private static void Point(ref EnemyGaze g, Vector3 at, out Vector3 look)
        {
            g.Mode = GazeMode.Point;
            g.At = at;
            look = at;
        }

        private void TickGazeVisual()
        {
            if (Rig == null) return;
            TickRestVisual();
            Rig.Wounded = Rig.LegL != null && Rig.LegR != null ? Wounded : 0f;
            var g = GazeNow.Value;
            if (IsDead || g.Mode == GazeMode.Ahead)
            {
                Rig.Gazing = false;
                Rig.GlanceYaw = IsDead ? 0f : g.YawDegrees;
                return;
            }
            if (g.Mode == GazeMode.Point)
            {
                Rig.Gazing = true;
                Rig.GazePoint = g.At;
                return;
            }
            if (g.On != gazeId)
            {
                gazeId = g.On;
                gazeBody = null;
                gazeHealth = null;
                if (NetworkManager != null && NetworkManager.SpawnManager != null && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(g.On, out var o) && o != null)
                {
                    gazeBody = o.transform;
                    o.TryGetComponent(out gazeHealth);
                }
            }
            Rig.Gazing = gazeBody != null;
            if (gazeBody != null) Rig.GazePoint = gazeHealth != null ? gazeHealth.Center + Vector3.up * 0.55f : gazeBody.position + Vector3.up * 1.5f;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SuspectRpc()
        {
            float top = Rig != null ? Rig.transform.lossyScale.y * 2.1f : 2.1f;
            UI.GameHud.ShowCombo(transform.position + Vector3.up * top, "?", new Color(0.78f, 0.76f, 0.7f));
            if (VoicePitch > 0f) Sfx.Play(Sound.Growl, transform.position + Vector3.up * 1.4f, 0.25f, VoicePitch * 0.85f);
            else Sfx.Play(Sound.Rattle, transform.position + Vector3.up * 1.4f, 0.22f, Random.Range(0.75f, 0.9f));
        }

        public void ServerDebugGlance(Vector3 at, float seconds)
        {
            glanceAt = at;
            glanceUntil = Time.time + seconds;
        }

        public void ServerDebugHold(Vector3 face, float seconds)
        {
            face.y = 0f;
            if (face.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(face);
            nextIdleStroll = Time.time + seconds;
            nextGlance = Time.time + seconds;
            glanceYaw = 0;
            glanceUntil = 0f;
            investigateUntil = 0f;
            alertUntil = 0f;
            ClearSuspicion();
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.ResetPath();
        }
    }
}
