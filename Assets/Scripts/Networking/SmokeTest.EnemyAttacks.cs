using System.Collections;
using System.Collections.Generic;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Player;
using Deepbound.Progression;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private const float WalkSpeed = 3f, JumpLaunch = 6.6f, JumpFall = 10f, PatternRange = 8f, PatternSides = 4f;

        // One pattern, played twice: standing still must hurt, and the intended answer at walking pace must not.
        private sealed class PatternTrial
        {
            public string Foe, Name, Answer;
            public BulletPattern Pattern;
            public System.Func<PlayerDebuffs, bool> Marked;
            public System.Func<PatternLane, float, Vector3, Vector3> Still, Play;
            public bool Cover;
            public float Range = PatternRange;
        }

        private static readonly PatternTrial[] PatternTrials =
        {
            new PatternTrial { Foe = "magus", Name = "gate", Answer = "walk with the gap", Pattern = BulletPattern.Gate, Marked = d => d.Drenched, Still = OutsideTheGap, Play = WalkTheGap },
            new PatternTrial { Foe = "wraith", Name = "hollow", Answer = "step inside the ring", Pattern = BulletPattern.Hollow, Range = 7f, Marked = d => true, Still = Stay, Play = (lane, t, from) => lane.At + (from - lane.At).normalized * 1.8f },
            new PatternTrial { Foe = "tormentor", Name = "seekers", Answer = "break line of sight", Pattern = BulletPattern.Seekers, Marked = d => d.Silenced, Still = Stay, Play = Stay, Cover = true },
            new PatternTrial { Foe = "hexer", Name = "needles", Answer = "sidestep the lock", Pattern = BulletPattern.Needles, Marked = d => d.Sundered, Still = Stay, Play = SidestepTheLock },
            new PatternTrial { Foe = "imp", Name = "skim", Answer = "jump each line", Pattern = BulletPattern.Skim, Marked = d => true, Still = Stay, Play = JumpTheLines },
        };

        private static Vector3 Stay(PatternLane lane, float sinceFirst, Vector3 from) => from;

        private static Vector3 LaneSide(PatternLane lane) => Quaternion.Euler(0f, lane.Yaw + 90f, 0f) * Vector3.forward;

        private static Vector3 OutsideTheGap(PatternLane lane, float sinceFirst, Vector3 from)
        {
            int gap = BulletPatterns.GapSlot(lane, 0), slot = gap - lane.Lo > lane.Hi - gap - BulletPatterns.GateGap ? lane.Lo : lane.Hi;
            return from + LaneSide(lane) * ((slot - (BulletPatterns.GateSlots - 1) * 0.5f) * BulletPatterns.GateSpacing);
        }

        private static Vector3 WalkTheGap(PatternLane lane, float sinceFirst, Vector3 from)
        {
            var spec = BulletPatterns.Spec(lane.Pattern);
            float passes = Flat3(from - lane.At).magnitude / spec.Speed + 0.15f;
            int row = Mathf.Clamp(Mathf.CeilToInt((sinceFirst - passes) / BulletPatterns.GateInterval), 0, spec.Steps - 1);
            return from + Vector3.Project(BulletPatterns.GapCentre(lane, row) - lane.At, LaneSide(lane));
        }

        private const float NeedleCycle = BulletPatterns.NeedleLock + BulletPatterns.NeedleRest;

        // Each step of a cast runs up to a frame late, so a plain clock drifts ahead and sidesteps before the line locks.
        private static float SinceFirstLock(int locks, float sinceLock) => locks == 0 ? -10f : (locks - 1) * NeedleCycle + Mathf.Min(sinceLock, NeedleCycle);

        private static Vector3 SidestepTheLock(PatternLane lane, float sinceFirst, Vector3 from)
        {
            int needle = Mathf.FloorToInt((sinceFirst - 0.05f) / NeedleCycle);
            return from + LaneSide(lane) * (needle >= 0 && needle % 2 == 0 ? 1.4f : 0f);
        }

        private static Vector3 JumpTheLines(PatternLane lane, float sinceFirst, Vector3 from)
        {
            float reach = (Flat3(from - lane.At).magnitude - 0.7f) / BulletPatterns.Spec(lane.Pattern).Speed;
            for (int line = 0; line < BulletPatterns.Spec(lane.Pattern).Steps; line++)
            {
                float air = sinceFirst - (reach + line * BulletPatterns.SkimInterval - JumpLaunch / JumpFall * 0.5f);
                if (air > 0f && air < JumpLaunch / JumpFall) return from + Vector3.up * (JumpLaunch * air - JumpFall * air * air);
            }
            return from;
        }

        private IEnumerator CheckBulletPatterns(NetworkPlayer you, string shots = null)
        {
            var stand = PatternGround(you, out var ahead, out float side);
            string ground = "clear " + side.ToString("F1") + " m to each side";
            foreach (var trial in PatternTrials)
            {
                var wrong = new PatternRun();
                yield return RunPattern(you, stand, ahead, trial, false, wrong, shots);
                var right = new PatternRun();
                yield return RunPattern(you, stand, ahead, trial, true, right, shots);
                Log("pattern " + trial.Name, "standing still: chosen by the foe " + wrong.Chosen + ", " + wrong.Hits + " hits, effect " + wrong.Marked + " (" + wrong.Why + "); " + trial.Answer + ": " + right.Volleys + " volleys, " + right.Hits + " hits (" + right.Why + "); " + ground,
                    wrong.Chosen && wrong.Hits > 0 && wrong.Marked && right.Hits == 0 && right.Volleys >= BulletPatterns.SpentVolleys(trial.Pattern));
            }
        }

        private sealed class PatternRun
        {
            public bool Chosen, Marked;
            public int Hits, Volleys;
            public string Why = "ran", Ended;
        }

        private IEnumerator RunPattern(NetworkPlayer you, Vector3 from, Vector3 ahead, PatternTrial trial, bool answer, PatternRun run, string shots)
        {
            var motor = you.GetComponent<FirstPersonMotor>();
            motor.Teleport(from, Quaternion.LookRotation(ahead));
            ClearStrays(from, 30f, null);
            yield return new WaitForSeconds(0.3f);
            var debuffs = you.GetComponent<PlayerDebuffs>();
            var health = you.GetComponent<Health>();
            you.GetComponent<PlayerProgress>().ServerDebugSpendBoneWard();
            ClearPlayerState(you);
            var foe = DungeonDirector.Instance.ServerDebugSpawn(trial.Foe, from + ahead * trial.Range, false);
            if (foe == null) { run.Why = "no " + trial.Foe; yield break; }
            if (answer) foe.ServerBeginPattern(trial.Pattern, health);
            else
            {
                foe.ServerReadyPattern();
                foe.ServerAddThreat(you.NetworkObjectId, 100f);
            }
            for (float wait = 0f; wait < 5f && foe.ActivePattern != trial.Pattern; wait += Time.deltaTime) yield return null;
            run.Chosen = foe.ActivePattern == trial.Pattern;
            if (!run.Chosen) run.Why = "never began: " + foe.ActivePattern + ", target " + foe.HasTarget + ", at " + Vector3.Distance(foe.transform.position, from).ToString("F1") + " m";
            var lane = foe.ActiveLane;
            GameObject cover = null;
            if (answer && trial.Cover)
            {
                cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cover.GetComponent<Renderer>().sharedMaterial = Art.ArtLibrary.Get(Art.Mat.StoneWall);
                cover.transform.SetPositionAndRotation(from + Flat3(lane.At - from).normalized * 1.5f + Vector3.up * 1.5f, Quaternion.Euler(0f, lane.Yaw, 0f));
                cover.transform.localScale = new Vector3(4f, 3f, 0.3f);
            }
            var spot = from;
            float began = Time.time, firstAt = -1f, lockedAt = -1f, shotAt = 0.8f;
            int locks = 0;
            float limit = 3f + BulletPatterns.Length(trial.Pattern) + PatternRange * 1.6f / BulletPatterns.Spec(trial.Pattern).Speed;
            for (int picture = 0; run.Chosen && Time.time - began < limit;)
            {
                if (run.Ended == null && foe.ActivePattern == BulletPattern.None)
                    run.Ended = foe.PatternVolleys >= BulletPatterns.SpentVolleys(trial.Pattern) ? "cast in full"
                        : "cast cut short after " + foe.PatternVolleys + " volleys, foe alive " + !foe.IsDead + " at " + (foe.GetComponent<Health>().Fraction * 100f).ToString("F0") + "% health, stunned " + foe.IsStunned;
                if (firstAt < 0f && foe.PatternVolleys > 0) firstAt = Time.time;
                if (foe.PatternLocks > locks) { locks = foe.PatternLocks; lockedAt = Time.time; }
                float since = trial.Pattern == BulletPattern.Needles ? SinceFirstLock(locks, Time.time - lockedAt) : firstAt < 0f ? -10f : Time.time - firstAt;
                var want = (answer ? trial.Play : trial.Still)(lane, since, from);
                spot = Vector3.MoveTowards(new Vector3(spot.x, 0f, spot.z), new Vector3(want.x, 0f, want.z), WalkSpeed * Time.deltaTime);
                spot.y = want.y;
                motor.Teleport(spot, Quaternion.LookRotation(Flat3(lane.At - from)));
                health.ServerSetFraction(1f);
                run.Marked |= foe.PatternHits > 0 && trial.Marked(debuffs);
                if (shots != null && answer != trial.Cover && Time.time - began >= shotAt)
                {
                    shotAt += 0.8f;
                    yield return Shot(shots, "B_" + trial.Name + "_" + picture++);
                }
                if (!answer && run.Marked && (shots == null || !trial.Cover)) break;
                yield return null;
            }
            run.Hits = foe.PatternHits;
            run.Volleys = foe.PatternVolleys;
            if (run.Chosen) run.Why = (run.Ended ?? "still casting") + ", " + Between(foe, you, lane.At + Vector3.up * BulletPatterns.ChestHeight) + ", last hit zeroed by " + health.LastZeroedBy;
            if (cover != null) Destroy(cover);
            Arrows.Clear();
            ClearPlayerState(you);
            motor.Teleport(from, you.transform.rotation);
            if (foe.IsSpawned) foe.NetworkObject.Despawn();
        }

        private IEnumerator CheckBilePod(NetworkPlayer you, string shots = null)
        {
            yield return TakeOpenGround(you, "pattern spiral", PatternRange);
            ClearPlayerState(you);
            var debuffs = you.GetComponent<PlayerDebuffs>();
            var health = you.GetComponent<Health>();
            var bearer = DungeonDirector.Instance.ServerDebugSpawn("plaguebearer", OpenSpot(you.transform.position, Flat3(you.transform.forward).normalized, 7f), false) as PlaguebearerBrain;
            if (bearer == null) { Log("pattern spiral", "no plaguebearer", false); yield break; }
            bool sown = bearer.ServerSowPod(health);
            for (float wait = 0f; wait < 3f && bearer.Pod == null; wait += Time.deltaTime) yield return null;
            if (shots != null) yield return PodPortrait(you, bearer.Pod, shots);
            var pod = bearer.Pod;
            if (pod == null) { Log("pattern spiral", "sow accepted " + sown + ", no pod grew", false); yield break; }
            var podHealth = pod.GetComponent<Health>();
            bearer.ServerStun(30f);
            bool poisoned = false;
            for (float t = 0f; t < Breakable.PodHatch + 5f && !poisoned; t += Time.deltaTime)
            {
                health.ServerSetFraction(1f);
                poisoned = debuffs.Poisoned;
                yield return null;
            }
            int sprayed = pod.SprayVolleys;
            if (shots != null) yield return Shot(shots, "B_spiral");
            podHealth.ServerDamage(podHealth.Max.Value + 1f, you.transform.position, you.NetworkObjectId);
            yield return new WaitForSeconds(BulletPatterns.SpiralInterval * 2f);
            bool gone = pod == null || !pod.IsSpawned;
            int left = Arrows.LiveFrom(bearer.NetworkObjectId);
            yield return new WaitForSeconds(BulletPatterns.SpiralRange / BulletPatterns.SpiralSpeed + 0.2f);
            int later = Arrows.LiveFrom(bearer.NetworkObjectId);
            Log("pattern spiral", "sprayed " + sprayed + " times, poisoned " + poisoned + "; broken: pod gone " + gone + ", shots in the air " + left + " then " + later, sown && sprayed > 0 && poisoned && gone && later == 0);
            ClearPlayerState(you);
            bearer.NetworkObject.Despawn();
        }

        private IEnumerator CheckCloseAttacks(NetworkPlayer you, string shots = null)
        {
            yield return TakeOpenGround(you, "close attacks", 8f);
            var motor = you.GetComponent<FirstPersonMotor>();
            var debuffs = you.GetComponent<PlayerDebuffs>();
            var health = you.GetComponent<Health>();
            var from = you.transform.position;
            var ahead = Flat3(you.transform.forward).normalized;

            ClearPlayerState(you);
            var bearer = DungeonDirector.Instance.ServerDebugSpawn("plaguebearer", OpenSpot(you.transform.position, ahead, 3f), false) as PlaguebearerBrain;
            bool rotted = false, behindSafe = false, stood = false;
            string retchWhy = "no plaguebearer";
            if (bearer != null)
            {
                you.GetComponent<PlayerProgress>().ServerDebugSpendBoneWard();
                // A pricked foe has a target to back away from, which is when it used to walk out of its own cone.
                float wits = EnemyBrain.ForceWits;
                EnemyBrain.ForceWits = 1f;
                bearer.ServerRetch(health);
                bearer.GetComponent<Health>().ServerDamage(1f, from, you.NetworkObjectId);
                var told = bearer.transform.position;
                yield return new WaitForSeconds(PlaguebearerBrain.RetchWindup * 0.7f);
                if (shots != null) yield return Shot(shots, "B_retch");
                yield return new WaitForSeconds(PlaguebearerBrain.RetchWindup * 0.3f + 0.2f);
                rotted = debuffs.Rotting && !debuffs.Poisoned;
                float strayed = bearer.RetchFrom.HasValue ? Vector3.Distance(told, bearer.RetchFrom.Value) : -1f;
                stood = bearer.HasTarget && strayed >= 0f && strayed < 0.3f;
                retchWhy = "strayed " + strayed.ToString("F1") + " m while telling, resolved " + bearer.Retches + ", rotted " + bearer.Rotted + ", poisoned " + debuffs.Poisoned + ", " + Between(bearer, you, bearer.transform.position + Vector3.up * PlaguebearerBrain.RetchHeight)
                    + ", from its feet " + Blocker(bearer.transform.position, health.Center) + ", last hit zeroed by " + health.LastZeroedBy;
                ClearPlayerState(you);
                // The second retch lands in the middle of a retreat, which has to end when the tell starts.
                for (float wait = 0f; wait < 2f && bearer.Kites == 0; wait += Time.deltaTime) yield return null;
                int before = bearer.Rotted;
                bearer.ServerRetch(health);
                told = bearer.transform.position;
                motor.Teleport(told - Flat3(from - told).normalized * 1.5f + Vector3.up * 0.1f, you.transform.rotation);
                yield return new WaitForSeconds(PlaguebearerBrain.RetchWindup + 0.2f);
                EnemyBrain.ForceWits = wits;
                float slid = bearer.RetchFrom.HasValue ? Vector3.Distance(told, bearer.RetchFrom.Value) : -1f;
                stood &= slid >= 0f && slid < 0.5f;
                behindSafe = bearer.Retches == 2 && bearer.Rotted == before;
                retchWhy += "; from behind: retreats " + bearer.Kites + ", strayed " + slid.ToString("F1") + " m, resolved " + (bearer.Retches - 1) + ", rotted " + (bearer.Rotted - before) + ", foe " + bearer.transform.position.ToString("F1") + ", player " + you.transform.position.ToString("F1");
                bearer.NetworkObject.Despawn();
            }
            Log("plaguebearer retch", "rotting in the cone " + rotted + ", untouched behind it " + behindSafe + ", held its ground " + stood + "; " + retchWhy, rotted && behindSafe && stood);

            motor.Teleport(from, Quaternion.LookRotation(ahead));
            ClearPlayerState(you);
            var hag = DungeonDirector.Instance.ServerDebugSpawn("hag", OpenSpot(you.transform.position, ahead, 6f), false) as WitheringHagBrain;
            bool stillSafe = false, rooted = false;
            string snareWhy = "no hag";
            if (hag != null)
            {
                hag.ServerSnare(hag.SnareCentre(from));
                yield return new WaitForSeconds(WitheringHagBrain.SnareWindup * 0.7f);
                if (shots != null) yield return Shot(shots, "B_snare");
                yield return new WaitForSeconds(WitheringHagBrain.SnareWindup * 0.3f + 0.2f);
                rooted = hag.Snared == 1 && debuffs.Rooted;
                snareWhy = "sprung " + hag.Snares + ", hag alive " + !hag.IsDead + " at " + (hag.GetComponent<Health>().Fraction * 100f).ToString("F0") + "% health, " + Between(hag, you, hag.transform.position + Vector3.up);
                if (shots != null) yield return Shot(shots, "B_snare_sprung");
                ClearPlayerState(you);
                var middle = hag.SnareCentre(from);
                hag.ServerSnare(middle);
                for (float t = 0f; t < WitheringHagBrain.SnareWindup + 0.2f; t += Time.deltaTime)
                {
                    motor.Teleport(Vector3.MoveTowards(from, middle, WalkSpeed * t), Quaternion.LookRotation(ahead));
                    yield return null;
                }
                stillSafe = hag.Snares == 2 && hag.Snared == 1 && !debuffs.Rooted;
                hag.NetworkObject.Despawn();
            }
            Log("hag briar snare", "stood still: rooted " + rooted + "; walked into the middle: safe " + stillSafe + "; " + snareWhy, stillSafe && rooted);

            motor.Teleport(from, Quaternion.LookRotation(ahead));
            ClearPlayerState(you);
            var wraith = DungeonDirector.Instance.ServerDebugSpawn("wraith", OpenSpot(you.transform.position, ahead, 7f), false) as WraithBrain;
            bool chilled = false;
            if (wraith != null)
            {
                wraith.ServerWail(from);
                for (float t = 0f; t < 2f && !chilled; t += Time.deltaTime) { chilled = debuffs.Frostbitten; yield return null; }
                wraith.NetworkObject.Despawn();
            }
            Log("wraith wail chills", "frostbitten " + chilled, chilled);
            ClearPlayerState(you);
        }

        private IEnumerator CheckDisableGap(NetworkPlayer you)
        {
            var debuffs = you.GetComponent<PlayerDebuffs>();
            ClearPlayerState(you);
            bool first = DisableGap.Silence(debuffs, 0.4f);
            bool during = DisableGap.Daze(debuffs, 0.4f);
            yield return new WaitForSeconds(0.6f);
            bool tooSoon = DisableGap.Daze(debuffs, 0.4f);
            yield return new WaitForSeconds(DisableGap.Seconds);
            bool later = DisableGap.Daze(debuffs, 0.4f);
            Log("disable gap", "silence " + first + ", daze during it " + during + ", just after " + tooSoon + ", after the gap " + later, first && !during && !tooSoon && later);
            ClearPlayerState(you);
        }

        private static string Blocker(Vector3 from, Vector3 to) =>
            !Physics.Linecast(from, to, out var hit, ~0, QueryTriggerInteraction.Ignore) || hit.collider.GetComponentInParent<Health>() != null ? "clear" : "blocked by " + hit.collider.name + " at " + hit.point.ToString("F1");

        private static string Between(EnemyBrain foe, NetworkPlayer you, Vector3 from) =>
            "foe " + foe.transform.position.ToString("F1") + ", player " + you.transform.position.ToString("F1") + ", line " + Blocker(from, you.GetComponent<Health>().Center);

        // Spikes, blades and pyres strike foes too: they break a tell or kill the caster in the middle of a check.
        private static bool OnTraps(Vector3 at)
        {
            var room = DungeonDirector.Layout?.RoomAt(at);
            return room != null && DungeonLayout.IsTrapRoom(room.Feature);
        }

        private IEnumerator CheckEnemyAttacks(NetworkPlayer you, string shots = null)
        {
            var home = you.transform.position;
            var facing = you.transform.rotation;
            var motor = you.GetComponent<FirstPersonMotor>();
            PatternGround(you, out _, out float side);
            if (OnTraps(home) || side < PatternSides)
            {
                motor.Teleport(WidestStand(you) + Vector3.up * 0.1f, facing);
                yield return new WaitForSeconds(0.5f);
            }
            yield return CheckDisableGap(you);
            yield return CheckCloseAttacks(you, shots);
            yield return CheckBilePod(you, shots);
            yield return CheckBulletPatterns(you, shots);
            motor.Teleport(home, facing);
        }

        private static IEnumerator PodPortrait(NetworkPlayer you, Breakable pod, string shots)
        {
            var home = you.transform.position;
            var look = you.transform.rotation;
            var side = Flat3(home - pod.transform.position).normalized * 1.9f;
            var motor = you.GetComponent<FirstPersonMotor>();
            motor.Teleport(pod.transform.position + side + Vector3.up * 0.1f, Quaternion.LookRotation(-side));
            motor.SetPitch(20f);
            yield return new WaitForSeconds(Breakable.PodHatch * 0.8f);
            yield return Shot(shots, "B_pod");
            motor.SetPitch(0f);
            motor.Teleport(home, look);
        }

        // Patterns are as wide as they are long: the plain "how far is clear ahead" search can pick a lane along a wall.
        private static Vector3 PatternGround(NetworkPlayer you, out Vector3 ahead, out float bestSide)
        {
            const float sides = PatternSides, length = PatternRange + 1f;
            var from = you.transform.position;
            var best = from;
            ahead = Flat3(you.transform.forward).normalized;
            float bestScore = -1f;
            bestSide = 0f;
            for (int x = -5; x <= 5; x++)
            for (int z = -5; z <= 5; z++)
            {
                if (!UnityEngine.AI.NavMesh.SamplePosition(from + new Vector3(x, 0f, z) * 2f, out var on, 0.5f, UnityEngine.AI.NavMesh.AllAreas) || Mathf.Abs(on.position.y - from.y) > 0.3f) continue;
                if (DungeonDirector.Layout?.RoomAt(on.position) != DungeonDirector.Layout?.RoomAt(from) || Occupied(you, on.position)) continue;
                for (int i = 0; i < 16; i++)
                {
                    var dir = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward;
                    float reach = ClearReach(you, on.position, dir, length);
                    if (reach + sides <= bestScore) continue;
                    var right = Quaternion.Euler(0f, 90f, 0f) * dir;
                    float side = sides;
                    foreach (float along in new[] { 0f, 0.2f, 0.4f, 0.6f, 0.8f, 1f })
                        foreach (float s in new[] { -1f, 1f })
                            side = Mathf.Min(side, ClearReach(you, on.position + dir * (reach * along * 0.9f), right * s, sides));
                    if (reach + side <= bestScore || !Level(on.position, on.position + dir * PatternRange)) continue;
                    bestScore = reach + side;
                    bestSide = side;
                    best = on.position;
                    ahead = dir;
                }
            }
            return best + Vector3.up * 0.1f;
        }

        private static bool Level(Vector3 a, Vector3 b) =>
            UnityEngine.AI.NavMesh.SamplePosition(b, out var on, 0.5f, UnityEngine.AI.NavMesh.AllAreas) && Mathf.Abs(on.position.y - a.y) < 0.15f
            && CombatQuery.ClearLine(a + Vector3.up * BulletPatterns.AnkleHeight, on.position + Vector3.up * BulletPatterns.AnkleHeight);

        private static Vector3 WidestStand(NetworkPlayer you)
        {
            var best = you.transform.position;
            float bestReach = -1f;
            foreach (var room in DungeonDirector.Layout.Rooms)
            {
                if (room.Kind != RoomKind.Combat || DungeonLayout.IsTrapRoom(room.Feature)) continue;
                foreach (var spot in room.EnemySpawns)
                {
                    if (!UnityEngine.AI.NavMesh.SamplePosition(spot, out var on, 0.5f, UnityEngine.AI.NavMesh.AllAreas) || Occupied(you, on.position)) continue;
                    float reach = 0f;
                    for (int i = 0; i < 8; i++) reach += ClearReach(you, on.position, Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward, PatternRange + 2f);
                    if (reach <= bestReach) continue;
                    bestReach = reach;
                    best = on.position;
                }
            }
            return best;
        }

        private IEnumerator EnemyAttackShots(string dir, NetworkPlayer you, DungeonDirector director)
        {
            // The gallery makes its player unhurtable; these attacks have to land to be judged.
            var health = you.GetComponent<Health>();
            var immunity = health.IncomingModifiers[0];
            health.IncomingModifiers.RemoveAt(0);
            director.ServerDebugStartFloor(0);
            yield return new WaitForSeconds(4f);
            foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                if (foe != null && foe.IsSpawned && !(foe is BossBrain)) foe.NetworkObject.Despawn();
            you.GetComponent<FirstPersonMotor>().Teleport(WidestStand(you) + Vector3.up * 0.1f, Quaternion.identity);
            yield return new WaitForSeconds(1f);
            CheckSpawnShares();
            yield return CheckEnemyAttacks(you, dir);
            health.IncomingModifiers.Insert(0, immunity);
        }
    }
}
