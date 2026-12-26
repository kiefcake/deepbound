using System.Collections;
using System.Linq;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Loot;
using Deepbound.Progression;
using Deepbound.Player;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private void CheckEnemyOutlines()
        {
            var foes = DungeonDirector.Instance.AllEnemyPrefabs().Where(e => e != null && !e.Guardian).GroupBy(e => e.GetType()).Select(g => g.First()).ToList();
            var hues = foes.Select(e => (e.GetType().Name, c: Art.EnemyOutline.RoleOf(e))).ToList();
            var clashes = new System.Collections.Generic.List<string>();
            for (int i = 0; i < hues.Count; i++)
                for (int j = i + 1; j < hues.Count; j++)
                {
                    var d = hues[i].c - hues[j].c;
                    if (Mathf.Abs(d.r) + Mathf.Abs(d.g) + Mathf.Abs(d.b) < 0.08f) clashes.Add(hues[i].Name + "/" + hues[j].Name);
                }
            var unmapped = hues.Where(h => h.Name != "EnemyBrain" && h.c == Art.EnemyOutline.DefaultColor).Select(h => h.Name).ToList();
            var mat = Art.ArtLibrary.Get(Art.Mat.Outline);
            bool shader = mat != null && mat.shader != null && mat.shader.name == "Deepbound/Outline" && (mat.shader.isSupported || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null);
            Log("enemy outlines", $"{hues.Count} kinds, clashes [{string.Join(", ", clashes)}], unmapped [{string.Join(", ", unmapped)}], shader {shader}, hostile bolts red {Combat.Arrows.HostileColor(Combat.ProjectileKind.Frostbolt).r > 0.9f}",
                hues.Count >= 20 && clashes.Count == 0 && unmapped.Count == 0 && shader && Combat.Arrows.HostileColor(Combat.ProjectileKind.Frostbolt).r > 0.9f);
        }

        private void CheckEnemySizes()
        {
            int runts = 0, hulks = 0, n = 4000;
            float lo = 9f, hi = 0f;
            for (ulong id = 1; id <= (ulong)n; id++)
            {
                float s = Enemies.EnemyBrain.SizeFor(id, Art.CharacterArt.SkeletonKind.Warrior, false);
                if (s < 0.8f) runts++; else if (s > 1.3f) hulks++;
                lo = Mathf.Min(lo, s); hi = Mathf.Max(hi, s);
            }
            bool odd = Enemies.EnemyBrain.SizeFor(77, Art.CharacterArt.SkeletonKind.Mimic, false) == 1f && Enemies.EnemyBrain.SizeFor(77, Art.CharacterArt.SkeletonKind.Warrior, true) == 1f;
            Log("enemy sizes", runts + " runts, " + hulks + " hulks in " + n + ", sizes " + lo.ToString("0.00") + "-" + hi.ToString("0.00") + (odd ? "" : ", a boss or mimic was sized"),
                odd && runts > n * 0.04f && runts < n * 0.1f && hulks > n * 0.025f && hulks < n * 0.07f && lo >= 0.67f && hi <= 1.56f);
        }

        private static bool OnMesh(Vector3 at, float within, out Vector3 spot)
        {
            bool found = UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, within, UnityEngine.AI.NavMesh.AllAreas);
            spot = found ? hit.position : at;
            return found;
        }

        private static bool Walkable(Vector3 from, Vector3 to) => !UnityEngine.AI.NavMesh.Raycast(from, to, out _, UnityEngine.AI.NavMesh.AllAreas);

        private static System.Collections.Generic.IEnumerable<Vector3> SpotsAround(Vector3 centre, float first, float last, float step)
        {
            for (float reach = first; reach <= last; reach += step)
                for (int i = 0; i < 16; i++)
                    if (OnMesh(centre + Quaternion.Euler(0f, 22.5f * i, 0f) * Vector3.forward * reach, 0.5f, out var spot) && Walkable(centre, spot)) yield return spot;
        }

        private static bool SpotBetween(Vector3 a, Vector3 b, out Vector3 spot, out string why)
        {
            const float personal = 2f;
            spot = a;
            why = "a player stands off the walkable floor";
            if (!OnMesh(a, 2f, out var from) || !OnMesh(b, 2f, out var to)) return false;
            float best = float.MaxValue;
            foreach (var at in SpotsAround(from, personal, 10f, 1f))
            {
                float off = Vector3.Distance(at, to), far = Mathf.Max(off, Vector3.Distance(at, from));
                if (off < personal || far >= best || !Walkable(at, to)) continue;
                best = far;
                spot = at;
            }
            why = "no spot within 10 m of the friend walks straight to both players, who are " + Vector3.Distance(from, to).ToString("0.0") + " m apart";
            return best < float.MaxValue;
        }

        private static bool ThrowLane(Vector3 home, float length, out Vector3 stand, out Vector3 thrower)
        {
            stand = thrower = home;
            if (!OnMesh(home, 2f, out var start)) return false;
            foreach (var at in SpotsAround(start, 2f, 10f, 2f).Prepend(start))
                for (int i = 0; i < 16; i++)
                {
                    var dir = Quaternion.Euler(0f, 22.5f * i, 0f) * Vector3.forward;
                    if (!OnMesh(at + dir * length, 0.5f, out var end) || !Walkable(at, end)) continue;
                    if (Physics.Linecast(end + Vector3.up * 1.5f, at + Vector3.up, out var block, ~0, QueryTriggerInteraction.Ignore) && block.collider.GetComponentInParent<Health>() == null) continue;
                    stand = at;
                    thrower = end;
                    return true;
                }
            return false;
        }

        private IEnumerator CheckRage()
        {
            var others = PlayerLife.All.Where(pl => pl != null && pl.gameObject != local.gameObject).ToList();

            var rager = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(e => !e.IsDead && !e.IsChampion &&
                    (e.GetType() == typeof(EnemyBrain) || e is BruteBrain || e is ArcherBrain))
                .OrderBy(e => e.GetType() == typeof(EnemyBrain) ? 0 : e is BruteBrain ? 1 : 2).FirstOrDefault();
            if (rager == null || others.Count == 0) Log("rage", "no plain enemy (" + (rager != null) + ") or no second player (" + others.Count + ")", false);
            else
            {
                var friend = others[0];
                var trace = new System.Text.StringBuilder();
                System.Action<string> mark = stage => trace.Append(" [" + stage + ": hp " + friend.Health.Current.Value.ToString("0") + "/" + friend.Health.Max.Value.ToString("0") +
                    " down " + friend.Downed.Value + " soul " + friend.Soul.Value + " spawned " + friend.IsSpawned + " rage " + rager.ThreatOf(friend.NetworkObjectId).ToString("0") +
                    ", " + rager.GetType().Name + " at " + rager.transform.position.ToString("F1") + " on mesh " + rager.GetComponent<UnityEngine.AI.NavMeshAgent>().isOnNavMesh +
                    " resting " + rager.IsResting + " stunned " + rager.IsStunned + ", friend " + Vector3.Distance(rager.transform.position, friend.transform.position).ToString("0.0") + " m off at " + friend.transform.position.ToString("F1") + "]");
                mark("start");

                bool found = SpotBetween(friend.transform.position, local.transform.position, out var rageAt, out string noSpot);
                if (found) rager.ServerDebugPlace(rageAt);
                yield return null;
                mark("placed");
                if (!found || !rager.GetComponent<UnityEngine.AI.NavMeshAgent>().isOnNavMesh)
                {
                    Log("rage", "could not place the foe: " + (found ? "off the NavMesh at " + rageAt.ToString("F1") : noSpot) + trace, false);
                    yield break;
                }

                if (!rager.Elite.Value) rager.ServerMakeElite(EliteAffix.Swift);
                foreach (var pl in PlayerLife.All) if (pl != null) rager.ServerForget(pl.Health);
                rager.ServerAddThreat(friend.NetworkObjectId, 100f);
                mark("added");

                bool onFriend = false;
                for (int k = 0; k < 25 && !onFriend; k++) { yield return new WaitForSeconds(0.1f); onFriend = rager.CurrentTarget == friend.Health; }
                rager.ServerAddThreat(local.NetworkObjectId, rager.ThreatOf(friend.NetworkObjectId) - rager.ThreatOf(local.NetworkObjectId));
                yield return new WaitForSeconds(0.6f);
                bool held = rager.CurrentTarget == friend.Health;
                mark("held");
                rager.ServerAddThreat(local.NetworkObjectId, rager.ThreatOf(friend.NetworkObjectId) * 0.4f);
                bool pulled = false;
                for (int k = 0; k < 25 && !pulled; k++) { yield return new WaitForSeconds(0.1f); pulled = rager.CurrentTarget == local.GetComponent<Health>(); }
                float friendAfterPull = rager.ThreatOf(friend.NetworkObjectId);
                mark("pulled");
                yield return new WaitForSeconds(0.3f);
                float friendBefore = rager.ThreatOf(friend.NetworkObjectId);
                float before = rager.ThreatOf(local.NetworkObjectId);
                rager.GetComponent<Health>().ServerDamage(5f, local.transform.position, local.NetworkObjectId);
                bool hitsAnger = rager.ThreatOf(local.NetworkObjectId) > before;
                bool synced = false;
                for (int k = 0; k < 15 && !synced; k++)
                {
                    synced = rager.Rage.Value.Count >= 2 && rager.Rage.Value.Target == local.NetworkObjectId;
                    if (!synced) yield return new WaitForSeconds(0.1f);
                }
                Log("rage", "on first " + onFriend + ", held when level " + held + ", pulled at +40% " + pulled + ", hits anger " + hitsAnger + ", meter synced " + synced + (onFriend && held && pulled && hitsAnger && synced ? "" :
                    " (rows " + rager.Rage.Value.Count + ", target " + rager.Rage.Value.Target + " vs me " + local.NetworkObjectId + ", elite " + rager.Elite.Value +
                    ", friend " + friend.NetworkObjectId + " rage " + rager.ThreatOf(friend.NetworkObjectId).ToString("0") + " / me " + rager.ThreatOf(local.NetworkObjectId).ToString("0") +
                    ", friend before hit " + friendBefore.ToString("0") + ", after pull " + friendAfterPull.ToString("0") + ", friend alive " + friend.Health.IsAlive + " targetable " + PlayerLife.CanTarget(friend.Health) + ")" + trace), onFriend && held && pulled && hitsAnger && synced);
                rager.GetComponent<Health>().ServerDamage(1e6f, rager.transform.position);
                yield return new WaitForSeconds(0.2f);
            }
        }

        private IEnumerator CheckChampionSeal()
        {
            var champ = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).FirstOrDefault(e => e.IsChampion && !e.IsDead);
            if (champ != null)
            {
                int sealsBefore = DungeonDirector.Instance.SealCount;
                champ.GetComponent<Health>().ServerDamage(1e6f, champ.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(0.3f);
                Log("champion seal", "seals " + sealsBefore + " -> " + DungeonDirector.Instance.SealCount + " (bits " + DungeonDirector.Instance.Seals.Value + ")",
                    (DungeonDirector.Instance.Seals.Value & (1 << layout.Depth)) != 0);
            }
        }

        private IEnumerator CheckMourner()
        {
            var farRoom = layout.Rooms.Where(r => r.Kind == RoomKind.Combat).OrderBy(r => r.Feature == RoomFeature.None ? 0 : 1)
                .ThenByDescending(r => Vector3.Distance(r.Center, layout.StartRoom.Center)).FirstOrDefault();
            if (farRoom != null)
            {
                var lfm = local.GetComponent<FirstPersonMotor>();
                var stand = farRoom.Center + Vector3.up * 0.1f;

                bool longX = farRoom.Size.x > farRoom.Size.y;
                float reach = Mathf.Clamp((longX ? farRoom.Size.x : farRoom.Size.y) / 2f - 2.5f, 5.5f, 9f);
                var mAt = farRoom.Center + (longX ? Vector3.right : Vector3.forward) * reach;
                if (UnityEngine.AI.NavMesh.SamplePosition(mAt, out var mh, 3f, UnityEngine.AI.NavMesh.AllAreas)) mAt = mh.position;

                bool clearLine = false;
                foreach (var dirM in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back, new Vector3(1f, 0f, 1f).normalized, new Vector3(-1f, 0f, 1f).normalized, new Vector3(1f, 0f, -1f).normalized, new Vector3(-1f, 0f, -1f).normalized })
                foreach (float rf in new[] { 1f, 0.8f })
                {
                    if (clearLine) break;
                    var cand = farRoom.Center + dirM * reach * rf;
                    if (!UnityEngine.AI.NavMesh.SamplePosition(cand, out var ch2, 3f, UnityEngine.AI.NavMesh.AllAreas) || Vector3.Distance(Flat3(stand), Flat3(ch2.position)) < 5f) continue;
                    bool blockedM = false;
                    foreach (var hit in Physics.RaycastAll(stand + Vector3.up * 1.5f, (ch2.position + Vector3.up * 1.2f) - (stand + Vector3.up * 1.5f), Vector3.Distance(stand, ch2.position), ~0, QueryTriggerInteraction.Ignore))
                        if (hit.collider.GetComponentInParent<Health>() == null) { blockedM = true; break; }
                    if (!blockedM) { mAt = ch2.position; clearLine = true; }
                }
                lfm.Teleport(stand, Quaternion.LookRotation(mAt - stand));
                yield return new WaitForSeconds(0.3f);
                var mourner = clearLine ? DungeonDirector.Instance.ServerDebugSpawnMourner(mAt, stand - mAt) as MournerBrain : null;
                if (!clearLine) Log("mourner", "skipped: no clear line of sight in this room's layout", true);
                else if (mourner != null)
                {
                    mourner.ServerAggroNearest();

                    yield return new WaitForSeconds(0.3f);
                    var settled = mourner.transform.position;
                    int unseenTicks = 0;
                    for (float mw = 0f; mw < 1.2f; mw += 0.05f)
                    {
                        yield return new WaitForSeconds(0.05f);
                        if (!mourner.Seen.Value) unseenTicks++;
                    }
                    float watchedMove = Vector3.Distance(mourner.transform.position, settled);
                    bool frozen = mourner.Seen.Value;
                    var lookAway = stand - mAt; lookAway.y = 0f;
                    lfm.Teleport(stand, Quaternion.LookRotation(lookAway));
                    for (int k = 0; k < 30; k++) { local.GetComponent<Health>().ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    float unseenMove = Vector3.Distance(mourner.transform.position, mAt);
                    Log("mourner", "watched: seen " + frozen + " (unseen ticks " + unseenTicks + "), moved " + watchedMove.ToString("F2") + " m; unwatched moved " + unseenMove.ToString("F1") + " m (seen now " + mourner.Seen.Value +
                        ", agent " + (mourner.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled ? "on" : "off") + ", watchers " + string.Join(",", PlayerLife.All.Where(pl => pl != null).Select(pl => pl.name + "@" + Vector3.Distance(pl.transform.position, mourner.transform.position).ToString("F0"))) + ")",
                        frozen && watchedMove < 0.8f && unseenMove > 2f);
                    mourner.GetComponent<Health>().ServerDamage(1e6f, mourner.transform.position);
                }
                lfm.Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
                local.GetComponent<Health>().ServerSetFraction(1f);
                yield return new WaitForSeconds(0.2f);
            }
        }

        private void CheckNavmeshAgents()
        {
            int agentsOnMesh = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)
                .Count(e => !e.IsDead && e.GetComponent<UnityEngine.AI.NavMeshAgent>().isOnNavMesh);

            int living = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Count(e => !e.IsDead);
            Log("navmesh agents", agentsOnMesh + " / " + living, agentsOnMesh == living);
        }

        private IEnumerator CheckRestlessBones()
        {
            var plainSk = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).FirstOrDefault(e => e.GetType() == typeof(EnemyBrain) && !e.IsDead && !e.Elite.Value &&
                !layout.BossRoom.Contains(e.transform.position, 1f));
            if (plainSk != null)
            {
                int pilesBefore = DungeonDirector.Instance.DebugPileCount;
                plainSk.GetComponent<Health>().ServerDamage(1e6f, plainSk.transform.position + Vector3.forward, local.NetworkObjectId);
                yield return new WaitForSeconds(0.2f);
                Log("restless bones", "piles " + pilesBefore + " -> " + DungeonDirector.Instance.DebugPileCount, DungeonDirector.Instance.DebugPileCount > pilesBefore);
            }
        }

        private IEnumerator CheckRitual()
        {
            var ritual = layout.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Ritual);
            if (ritual != null)
            {
                bool wardOn = DungeonDirector.InRitualWard(ritual.Center);
                foreach (var br in FindObjectsByType<Breakable>(FindObjectsSortMode.None).Where(x => x.Type.Value == Breakable.Kind.RitualBrazier).ToArray())
                    br.GetComponent<Health>().ServerDamage(1e6f, br.transform.position + Vector3.up, local.NetworkObjectId);
                yield return new WaitForSeconds(0.4f);
                Log("ritual", "ward " + wardOn + " -> " + DungeonDirector.InRitualWard(ritual.Center), wardOn && !DungeonDirector.InRitualWard(ritual.Center));
            }
        }

        private IEnumerator CheckMimic()
        {
            var mimicChest = FindObjectsByType<Chest>(FindObjectsSortMode.None).FirstOrDefault(c => !c.Opened.Value && (DungeonDirector.Layout == null || !DungeonDirector.Layout.InCellar(c.transform.position)));
            if (mimicChest != null)
            {
                mimicChest.Mimic.Value = true;
                fm2.Teleport(mimicChest.transform.position + mimicChest.transform.forward * 1.6f + Vector3.up * 0.1f, Quaternion.LookRotation(-mimicChest.transform.forward));
                yield return new WaitForSeconds(0.3f);
                float hpM = local.GetComponent<Health>().Current.Value;
                mimicChest.UseRpc(local.NetworkObject);
                yield return new WaitForSeconds(0.3f);
                var mimicB = FindObjectsByType<MimicBrain>(FindObjectsSortMode.None).FirstOrDefault();
                Log("mimic", "sprung " + (mimicB != null) + ", chest gone " + (mimicChest == null || !mimicChest.IsSpawned) + ", bitten " + (local.GetComponent<Health>().Current.Value < hpM),
                    mimicB != null && (mimicChest == null || !mimicChest.IsSpawned));
                if (mimicB != null) mimicB.GetComponent<Health>().ServerDamage(1e6f, mimicB.transform.position + Vector3.forward, local.NetworkObjectId);
                local.GetComponent<Health>().ServerSetFraction(1f);
                yield return new WaitForSeconds(0.3f);
            }
        }

        private IEnumerator CheckOrbweaver()
        {
            foreach (var ld in FindObjectsByType<LootDrop>(FindObjectsSortMode.None))
                if (ld != null && ld.IsSpawned && Vector3.Distance(ld.transform.position, poor.transform.position) < 6f) ld.NetworkObject.Despawn();
            if (poor.IsSpawned) poor.NetworkObject.Despawn();

            if (beggar != null)
                foreach (var ld in FindObjectsByType<LootDrop>(FindObjectsSortMode.None))
                    if (ld != null && ld.IsSpawned && Vector3.Distance(ld.transform.position, beggar.transform.position) < 6f) ld.NetworkObject.Despawn();
            foreach (var x in new[] { ped, ped2, whet, mirror, beggar }) if (x != null && x.IsSpawned) x.NetworkObject.Despawn();

            var ow = dd.ServerDebugSpawn("orbweaver", local.transform.position + local.transform.forward * 9f, false) as OrbweaverBrain;
            if (ow != null)
            {
                yield return new WaitForSeconds(0.3f);
                ow.ServerConjure(local.transform.position);
                for (float t = 0f; t < 3.2f; t += 0.2f) { local.GetComponent<Health>().ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                Log("orbweaver", "orbs " + ow.OrbsAlive + ", volleys " + ow.VolleysFired, ow.VolleysFired > 0);
                bool first = UI.Bestiary.See(ow), again = UI.Bestiary.See(ow);
                Log("bestiary", "first sight new " + first + ", second sight new " + again + ", " + UI.Bestiary.SeenCount + " / " + UI.Bestiary.Entries.Length + " met", (first || UI.Bestiary.SeenCount > 0) && !again);
                ow.GetComponent<Health>().ServerDamage(1e6f, ow.transform.position);
                yield return new WaitForSeconds(0.2f);
                Log("orbweaver death pops its orbs", "orbs left " + ow.OrbsAlive, ow.OrbsAlive == 0);
            }
            else Log("orbweaver", "no prefab", false);
        }

        private IEnumerator CheckBonePiper()
        {
            var bp = dd.ServerDebugSpawn("piper", local.transform.position + local.transform.forward * 9f, false) as BonePiperBrain;
            if (bp != null)
            {
                var progG = local.GetComponent<PlayerProgress>();
                int grazes0 = progG.Grazes;
                yield return new WaitForSeconds(0.3f);
                int v0 = bp.VolleysFired;
                var songs = new System.Collections.Generic.List<string>();

                local.GetComponent<PlayerLife>().ServerDebugInvulnerable(20f);
                foreach (BonePiperBrain.Song sg in System.Enum.GetValues(typeof(BonePiperBrain.Song)))
                {
                    int before = bp.VolleysFired;
                    bp.ServerBeginSong(sg);

                    for (float t = 0f; t < 3.4f && bp != null; t += 0.2f) { local.GetComponent<Health>().ServerSetFraction(1f); bp.GetComponent<Health>().ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                    if (bp == null) break;
                    if (bp.VolleysFired > before) songs.Add(sg.ToString());
                }
                local.GetComponent<PlayerLife>().ServerDebugInvulnerable(0f);
                Log("bone piper", "tunes played " + string.Join(", ", songs) + ", volleys " + (bp != null ? bp.VolleysFired - v0 : -1), songs.Count == 4);
                if (bp == null) { Log("graze", "the piper died first", false); }
                else {
                var me = local.transform.position + Vector3.up * 1.2f;
                var side = local.transform.right * 0.75f;
                Arrows.ServerFire(me + side - local.transform.forward * 4f, local.transform.forward, 1f, Team.Players, bp.NetworkObjectId, 12f, null, false, 8f);
                yield return new WaitForSeconds(0.9f);
                Log("graze", "grazes " + grazes0 + " -> " + progG.Grazes, progG.Grazes > grazes0);
                if (bp != null) bp.GetComponent<Health>().ServerDamage(1e6f, bp.transform.position);
                }
            }
            else Log("bone piper", "no prefab", false);
        }

        private IEnumerator CheckChampionTraits()
        {
            var cdeb = local.GetComponent<PlayerDebuffs>();
            var chp = local.GetComponent<Health>();
            var pale = dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 7f, false);
            var unb = dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 7f + local.transform.right * 2f, false);
            if (pale != null && unb != null)
            {
                pale.ServerStun(10f); unb.ServerStun(10f);
                pale.ServerDebugChampion(ChampionTraits.Pale);
                unb.ServerDebugChampion(ChampionTraits.Unburied);
                cdeb.ServerCleanse();
                yield return null;
                chp.ServerSetFraction(1f);

                bool chilled = false;
                for (int tryHit = 0; tryHit < 3 && !chilled; tryHit++)
                {
                    chp.ServerSetFraction(1f);
                    chp.ServerDamage(5f, pale.transform.position, pale.NetworkObjectId);
                    yield return null;
                    chilled = cdeb.Frostbitten;
                }
                var uh = unb.GetComponent<Health>();
                uh.ServerDamage(uh.Current.Value * 3f, local.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(1.8f);
                bool rose = unb != null && !unb.IsDead && uh.Fraction > 0.3f;
                cdeb.ServerCleanse();
                Log("champion traits", "pale frostbites " + chilled + ", unburied rose " + rose + " (" + (uh != null ? (uh.Fraction * 100f).ToString("F0") : "-") + "%), says \"" + ChampionTraits.Describe(pale.Title.Value.ToString()) + "\"", chilled && rose);
                if (pale != null) pale.GetComponent<Health>().ServerDamage(1e6f, pale.transform.position);
                if (unb != null) uh.ServerDamage(1e6f, unb.transform.position);
            }
            else Log("champion traits", "no skeletons", false);
        }

        private IEnumerator CheckSlimeSplits()
        {
            var floorOozes = new System.Collections.Generic.HashSet<SlimeBrain>(EnemyBrain.All.OfType<SlimeBrain>());
            var ooze = dd.ServerDebugSpawn("slime", local.transform.position + local.transform.forward * 12f, true) as SlimeBrain;
            if (ooze != null)
            {
                float bigMax = ooze.GetComponent<Health>().Max.Value;
                ooze.GetComponent<Health>().ServerDamage(1e6f, ooze.transform.position);
                yield return new WaitForSeconds(0.3f);
                var mids = EnemyBrain.All.OfType<SlimeBrain>().Where(s => s != null && !s.IsDead && s.Stage.Value == 1 && !floorOozes.Contains(s)).ToList();
                float midMax = mids.Count > 0 ? mids[0].GetComponent<Health>().Max.Value : 0f;
                foreach (var m in mids) m.GetComponent<Health>().ServerDamage(1e6f, m.transform.position);
                yield return new WaitForSeconds(0.3f);
                var smalls = EnemyBrain.All.OfType<SlimeBrain>().Where(s => s != null && !s.IsDead && s.Stage.Value == 2 && !floorOozes.Contains(s)).ToList();
                foreach (var m in smalls) m.GetComponent<Health>().ServerDamage(1e6f, m.transform.position);
                yield return new WaitForSeconds(0.3f);
                int left = EnemyBrain.All.OfType<SlimeBrain>().Count(s => s != null && !s.IsDead && !floorOozes.Contains(s));
                Log("slime splits", mids.Count + " then " + smalls.Count + ", left " + left + ", health " + bigMax.ToString("F0") + " / " + midMax.ToString("F0"),
                    mids.Count == SlimeBrain.SplitCount && smalls.Count == SlimeBrain.SplitCount * SlimeBrain.SplitCount && left == 0 && midMax > 0f && midMax < bigMax * 0.6f);
            }
            else Log("slime splits", "no slime", false);
        }

        private IEnumerator CheckSirenLure()
        {
            lhp = local.GetComponent<Health>();
            fwd0 = local.transform.forward;
            var sirenAt = local.transform.position + fwd0 * 9f;
            for (int sa = 0; sa < 8; sa++)
            {
                var cand = local.transform.position + Quaternion.Euler(0f, sa * 45f, 0f) * fwd0 * 9f;
                if (!UnityEngine.AI.NavMesh.SamplePosition(cand, out var sn, 1.5f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                if (!CombatQuery.ClearLine(sn.position + Vector3.up * 1.5f, local.GetComponent<Health>())) continue;
                sirenAt = sn.position;
                break;
            }
            var siren = dd.ServerDebugSpawn("siren", sirenAt, false) as SirenHuskBrain;
            if (siren != null)
            {
                yield return new WaitForSeconds(0.3f);
                float d0 = Vector3.Distance(local.transform.position, siren.transform.position);
                siren.ServerDebugSing();
                float dMin = d0;
                bool sang = false;
                for (float s = 0f; s < 1.6f; s += 0.1f)
                {
                    lhp.ServerSetFraction(1f);
                    sang |= siren.Singing && siren.Rig != null && siren.Rig.Current == Art.RigAction.Sing;
                    dMin = Mathf.Min(dMin, Vector3.Distance(local.transform.position, siren.transform.position));
                    yield return new WaitForSeconds(0.1f);
                }
                bool pulled = dMin < d0 - 0.4f;
                siren.GetComponent<Health>().ServerDamage(siren.GetComponent<Health>().Max.Value * 0.12f, local.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(0.2f);
                bool broke = !siren.Singing && siren.IsStunned && siren.Broken == 1;
                Log("siren lure", "sang " + sang + ", pulled " + (d0 - dMin).ToString("F1") + " m from " + d0.ToString("F1") + " m, clear line " + CombatQuery.ClearLine(siren.Mouth, local.GetComponent<Health>()) + " (" + (Physics.Linecast(siren.Mouth, local.GetComponent<Health>().Center, out var sirenHit, ~0, QueryTriggerInteraction.Ignore) ? sirenHit.collider.name + " at " + sirenHit.distance.ToString("F1") : "nothing") + ")" + ", hit broke the song " + broke, sang && pulled && broke);
                siren.GetComponent<Health>().ServerDamage(1e6f, siren.transform.position);
            }
            else Log("siren lure", "no siren", false);
        }

        private IEnumerator CheckBannerBearer()
        {
            var bearer = dd.ServerDebugSpawn("bearer", local.transform.position + fwd0 * 12f, false, true) as StandardBearerBrain;
            if (bearer != null)
            {
                yield return new WaitForSeconds(0.3f);
                bearer.ServerDebugPlant();
                yield return new WaitForSeconds(1.6f);
                var banner = bearer.Banner;
                bool stands = bearer.BannerStands && banner != null && banner.IsWarBanner;
                var ally = stands ? dd.ServerDebugSpawn("skeleton", banner.transform.position + bearer.transform.right * 2f, false, false) : null;
                if (ally != null)
                {
                    var bannerFlat = ally.transform.position - banner.transform.position;
                    bannerFlat.y = 0f;
                    if (bannerFlat.magnitude > Breakable.BannerRadius * 0.6f) ally.ServerDebugPlace(banner.transform.position - bearer.transform.right * 1.5f);
                }
                yield return new WaitForSeconds(0.9f);
                bool buffed = ally != null && ally.Bannered && Mathf.Abs(ally.DamageScale - EnemyBrain.BannerDamage) < 0.01f;
                if (stands) banner.Health.ServerDamage(1e6f, banner.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(0.2f);
                bool staggered = bearer.IsStunned && !bearer.BannerStands;
                yield return new WaitForSeconds(1.2f);
                bool lifted = ally != null && !ally.Bannered;
                Log("banner bearer", "banner stood " + stands + ", ally buffed x" + (ally != null ? ally.DamageScale.ToString("F2") : "-") + " " + buffed + ", bearer staggered " + staggered + ", buff lifted " + lifted, stands && buffed && staggered && lifted);
                if (ally != null) ally.GetComponent<Health>().ServerDamage(1e6f, ally.transform.position);
                bearer.GetComponent<Health>().ServerDamage(1e6f, bearer.transform.position);
            }
            else Log("banner bearer", "no bearer", false);
        }

        private IEnumerator CheckFlagellantRage()
        {
            var flag = dd.ServerDebugSpawn("flagellant", local.transform.position + fwd0 * 6f, false) as FlagellantBrain;
            if (flag != null)
            {
                var fh = flag.GetComponent<Health>();
                for (int i = 0; i < 3; i++) { fh.ServerDamage(1f, local.transform.position, local.NetworkObjectId); yield return null; }
                int three = flag.Stacks.Value;
                float scale3 = flag.DamageScale;
                flag.ServerStun(0.5f);
                yield return null;
                bool cleared = flag.Stacks.Value == 0;
                flag.ServerDebugStacks(FlagellantBrain.MaxRage);
                for (float s = 0f; s < 4f && flag.Frenzies == 0; s += 0.1f) { lhp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                bool lashed = flag.Frenzies > 0;
                for (float s = 0f; s < 3f && flag.Lashing; s += 0.1f) { lhp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                Log("flagellant rage", three + " stacks x" + scale3.ToString("F2") + ", stun cleared " + cleared + ", triple lash " + lashed + ", spent " + (flag.Stacks.Value == 0),
                    three == 3 && Mathf.Abs(scale3 - (1f + 3f * FlagellantBrain.RagePerStack)) < 0.01f && cleared && lashed && flag.Stacks.Value == 0);
                fh.ServerDamage(1e6f, flag.transform.position);
            }
            else Log("flagellant rage", "no flagellant", false);
        }

        private IEnumerator CheckSplitterSplits()
        {
            lhp.ServerSetFraction(1f);

            var oldSplit = new System.Collections.Generic.HashSet<AbyssalSplitterBrain>(EnemyBrain.All.OfType<AbyssalSplitterBrain>());
            System.Collections.Generic.List<AbyssalSplitterBrain> Fresh() => EnemyBrain.All.OfType<AbyssalSplitterBrain>().Where(s => s != null && !s.IsDead && !oldSplit.Contains(s)).ToList();
            var blob = dd.ServerDebugSpawn("splitter", local.transform.position + fwd0 * 14f, false, true) as AbyssalSplitterBrain;
            if (blob != null)
            {
                yield return new WaitForSeconds(0.3f);
                float bigMax = blob.GetComponent<Health>().Max.Value;
                blob.GetComponent<Health>().ServerDamage(1e6f, blob.transform.position);
                yield return new WaitForSeconds(0.4f);
                var kids = Fresh();
                string splitWhy = "blob dead " + blob.IsDead + ", fresh " + kids.Count + ", splitlings " + kids.Count(k => k.Splitling.Value);
                float kidMax = kids.Count > 0 ? kids[0].GetComponent<Health>().Max.Value : 0f;
                bool smaller = kids.Count == 2 && kids.All(k => k.Splitling.Value) && Mathf.Abs(kidMax / bigMax - AbyssalSplitterBrain.SplitlingHealth) < 0.05f;
                foreach (var k in kids) k.ServerStun(30f);
                if (kids.Count > 0) kids[0].GetComponent<Health>().ServerDamage(1e6f, kids[0].transform.position);
                yield return new WaitForSeconds(0.3f);
                int afterKill = Fresh().Count;
                foreach (var k in Fresh()) k.GetComponent<Health>().ServerDamage(1e6f, k.transform.position);

                var twin = dd.ServerDebugSpawn("splitter", local.transform.position + fwd0 * 14f, false, true) as AbyssalSplitterBrain;
                bool merged = false; float mergedFrac = 0f;
                if (twin != null)
                {
                    yield return new WaitForSeconds(0.3f);
                    twin.GetComponent<Health>().ServerDamage(1e6f, twin.transform.position);
                    yield return new WaitForSeconds(0.4f);
                    var pair = Fresh();
                    if (pair.Count == 2)
                    {
                        yield return new WaitForSeconds(AbyssalSplitterBrain.MergeDelay);
                        if (pair[0] != null && pair[1] != null && pair[0].IsSpawned && pair[1].IsSpawned)
                            pair[1].ServerDebugPlace(pair[0].transform.position + Vector3.right * 0.5f);
                        yield return new WaitForSeconds(0.8f);
                        var one = Fresh();
                        merged = one.Count == 1 && !one[0].Splitling.Value;
                        mergedFrac = merged ? one[0].GetComponent<Health>().Fraction : 0f;
                    }
                    foreach (var k in Fresh()) k.GetComponent<Health>().ServerDamage(1e6f, k.transform.position);
                }
                Log("splitter splits", "two splitlings at " + (kidMax / Mathf.Max(1f, bigMax)).ToString("F2") + " health " + smaller + " (" + splitWhy + ")" + ", splitling death spawns " + (afterKill - 1) + " more, re-merged " + merged + " at " + (mergedFrac * 100f).ToString("F0") + "%",
                    smaller && afterKill == 1 && merged && Mathf.Abs(mergedFrac - AbyssalSplitterBrain.MergeHealth) < 0.05f);
            }
            else Log("splitter splits", "no splitter", false);
        }

        private IEnumerator CheckCeilingLurker()
        {
            var lurkRoom = DungeonDirector.Layout.StartRoom;
            var lurk = dd.ServerDebugSpawn("lurker", lurkRoom.Center + new Vector3(lurkRoom.Size.x * 0.25f, 0.1f, lurkRoom.Size.y * 0.25f), true) as LurkerBrain;
            if (lurk != null)
            {
                yield return new WaitForSeconds(0.3f);
                bool hung = lurk.Hanging.Value;
                float hangY = lurk.transform.position.y;
                lurk.ServerStun(0.05f);
                yield return new WaitForSeconds(1.6f);
                bool down = lurk != null && !lurk.Hanging.Value;
                float landY = lurk != null ? lurk.transform.position.y : 0f;
                Log("ceiling lurker", "hung " + hung + " at " + hangY.ToString("F1") + ", dropped " + down + " to " + landY.ToString("F1"), hung && down && hangY > landY + 2f);
                if (lurk != null) lurk.GetComponent<Health>().ServerDamage(1e6f, lurk.transform.position);
            }
            else Log("ceiling lurker", "no lurker", false);
        }

        private IEnumerator CheckDevils()
        {
            var devilKinds = new[] { "imp", "fiend", "sunderer", "tormentor" };
            devils = new System.Collections.Generic.List<EnemyBrain>();
            foreach (var dk in devilKinds) devils.Add(dd.ServerDebugSpawn(dk, local.transform.position + local.transform.forward * 14f + local.transform.right * (devils.Count * 2f - 3f), false));
            yield return new WaitForSeconds(0.4f);
            bool devilsOk = devils.All(dv => dv != null) && devils[0] is ImpBrain && devils[1] is FiendBrain && devils[2] is SundererBrain && devils[3] is TormentorBrain;
            bool horned = devilsOk && devils.All(dv => dv.Rig != null && dv.Rig.GetComponentsInChildren<Transform>(true).Any(t => t.name == "DevilHorn"));
            Log("devils", "spawned " + devils.Count(dv => dv != null) + " / 4, horned " + horned, devilsOk && horned);
        }

        private void CheckSunderedAndConfused()
        {
            foreach (var dv in devils) if (dv != null) dv.GetComponent<Health>().ServerDamage(1e6f, dv.transform.position);

            var sdeb = local.GetComponent<PlayerDebuffs>();
            shp = local.GetComponent<Health>();
            sdeb.ServerCleanse();
            sdeb.ServerResetGrace();
            shp.ServerHeal(shp.Max.Value);
            shp.Shield.Value = 0f;
            float beforePlain = shp.Current.Value;
            shp.Unavoidable().ServerDamage(40f, local.transform.position + local.transform.forward);
            float plainLoss = beforePlain - shp.Current.Value;
            shp.ServerHeal(shp.Max.Value);
            sdeb.ServerSunder();
            sdeb.ServerSunder();
            shp.Shield.Value = 0f;
            float beforeSunder = shp.Current.Value;
            shp.Unavoidable().ServerDamage(40f, local.transform.position + local.transform.forward);
            float sunderLoss = beforeSunder - shp.Current.Value;
            bool confused = sdeb.ServerConfuse(PlayerDebuffs.ConfuseSeconds) && sdeb.Confused;
            int stacks = sdeb.Sunder;
            sdeb.ServerCleanse();
            Log("sundered and confused", $"stacks {stacks}, hit {plainLoss:F1} -> {sunderLoss:F1}, confused {confused}, cleared {!sdeb.Sundered && !sdeb.Bewildered}",
                stacks == 2 && plainLoss > 0f && Mathf.Abs(sunderLoss / plainLoss - (1f + 2f * PlayerDebuffs.SunderPerStack)) < 0.05f && confused && !sdeb.Sundered && !sdeb.Bewildered);
        }

        private IEnumerator CheckEnemyDodges()
        {
            local.GetComponent<Health>().ServerHeal(1e6f);

            EnemyBrain.ForceWits = 1f;
            var dodger = dd.ServerDebugSpawn("ghoul", local.transform.position + local.transform.forward * 9f, false);
            yield return new WaitForSeconds(0.5f);
            if (dodger != null)
            {
                for (int shot = 0; shot < 6 && dodger != null && dodger.Dodges == 0; shot++)
                {
                    dodger.ServerAddThreat(local.NetworkObjectId, 500f);
                    var eyeAt = local.transform.position + Vector3.up * 1.5f;
                    Arrows.ServerFire(eyeAt, dodger.GetComponent<Health>().Center - eyeAt, 1f, Team.Enemies, local.NetworkObjectId, 14f);
                    yield return new WaitForSeconds(1f);
                    if (dodger != null && dodger.Dodges == 0) dodger.ServerDebugPlace(local.transform.position + local.transform.forward * 9f);
                }
                Log("enemy dodges", "dodges " + (dodger != null ? dodger.Dodges : -1) + ", " + (dodger != null ? dodger.TacticState : "") + ", you targetable " + local.GetComponent<PlayerLife>().Targetable, dodger != null && dodger.Dodges > 0);
                if (dodger != null) dodger.GetComponent<Health>().ServerDamage(1e6f, dodger.transform.position);
            }
            else Log("enemy dodges", "no ghoul", false);
        }

        private IEnumerator CheckEnemiesLeaveDanger()
        {
            var burner = dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 7f, false);
            yield return new WaitForSeconds(0.5f);
            if (burner != null)
            {
                burner.ServerAddThreat(local.NetworkObjectId, 500f);
                var fireAt = burner.transform.position;
                AiDanger.Mark(fireAt, 2.5f, 5f);
                float outBy = 0f;
                for (float w = 0f; w < 3.5f && burner != null; w += 0.1f)
                {
                    yield return new WaitForSeconds(0.1f);
                    outBy = Mathf.Max(outBy, Vector3.Distance(new Vector3(fireAt.x, 0f, fireAt.z), new Vector3(burner.transform.position.x, 0f, burner.transform.position.z)));
                }
                Log("enemies leave danger", $"exits {burner.DangerExits}, now {outBy:F1} m from the centre", outBy > 2.5f);
                AiDanger.Clear();
                burner.GetComponent<Health>().ServerDamage(1e6f, burner.transform.position);
            }
            else Log("enemies leave danger", "no skeleton", false);
        }

        private IEnumerator CheckRangedKeepDistance()
        {
            var kiter = dd.ServerDebugSpawn("archer", local.transform.position + local.transform.forward * 2.2f, false);
            float gap = 0f;
            for (float w = 0f; w < 6f && kiter != null; w += 0.1f)
            {
                kiter.ServerAddThreat(local.NetworkObjectId, 50f);
                yield return new WaitForSeconds(0.1f);
                gap = Mathf.Max(gap, Vector3.Distance(kiter.transform.position, local.transform.position));
            }
            if (kiter != null)
            {
                Log("ranged keep distance", $"kites {kiter.Kites}, gap {gap:F1} m, {kiter.TacticState}, you targetable {local.GetComponent<PlayerLife>().Targetable}", kiter.Kites > 0 && gap > 3.5f);
                kiter.GetComponent<Health>().ServerDamage(1e6f, kiter.transform.position);
            }
            else Log("ranged keep distance", "no archer", false);
        }

        private IEnumerator CheckRetreatToHealer()
        {
            mender = dd.ServerDebugSpawn("necromancer", local.transform.position + local.transform.forward * 9f, false);
            fleer = dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 3f, false);
            yield return new WaitForSeconds(0.6f);
            if (mender != null && fleer != null)
            {
                var hh = fleer.GetComponent<Health>();
                float startGap = Vector3.Distance(fleer.transform.position, mender.transform.position), nearest = startGap;
                hh.ServerDamage(hh.Max.Value * 0.8f, local.transform.position);
                for (float w = 0f; w < 3f && fleer != null && mender != null; w += 0.1f)
                {
                    yield return new WaitForSeconds(0.1f);
                    nearest = Mathf.Min(nearest, Vector3.Distance(fleer.transform.position, mender.transform.position));
                }
                bool closer = nearest < startGap - 2f;
                Log("retreat to healer", $"retreats {fleer.Retreats}, closer {closer} ({startGap:F1} -> {nearest:F1} m), {fleer.TacticState}", fleer.Retreats > 0 && closer);
            }
            else Log("retreat to healer", "spawn failed", false);
        }

        private IEnumerator CheckBruteHurlsBarrel()
        {
            foreach (var leftover in new[] { mender, fleer }) if (leftover != null && !leftover.IsDead) leftover.GetComponent<Health>().ServerDamage(1e6f, leftover.transform.position);

            var hurlHome = local.transform.position;
            if (!ThrowLane(hurlHome, 9f, out var hurlStand, out var hurlAt))
            {
                Log("brute hurls barrel", "no open 9 m lane within 10 m of " + hurlHome.ToString("F1"), false);
                yield break;
            }
            var hurlMotor = local.GetComponent<FirstPersonMotor>();
            hurlMotor.Teleport(hurlStand + Vector3.up * 0.05f, Quaternion.LookRotation(Flat3(hurlAt - hurlStand)));
            yield return new WaitForSeconds(0.1f);
            var hurler = dd.ServerDebugSpawn("brute", hurlAt, false, true) as BruteBrain;
            yield return new WaitForSeconds(0.4f);
            if (hurler != null)
            {
                var hurlKeg = dd.ServerDebugBreakable(Breakable.Kind.PowderBarrel, hurler.transform.position + hurler.transform.right * 1.8f);
                yield return new WaitForSeconds(0.3f);
                bool started = hurlKeg != null && hurler.ServerDebugHurl(local.GetComponent<Health>());
                for (float w = 0f; w < 3.5f && hurlKeg != null && hurlKeg.IsSpawned; w += 0.1f)
                {
                    local.GetComponent<Health>().ServerSetFraction(1f);
                    yield return new WaitForSeconds(0.1f);
                }
                bool hurlBlew = hurlKeg == null || !hurlKeg.IsSpawned;
                Log("brute hurls barrel", $"started {started} ({hurler.HurlWhy}), hurls {hurler.Hurls}, exploded {hurlBlew}", started && hurler.Hurls > 0 && hurlBlew);
                if (!hurler.IsDead) hurler.GetComponent<Health>().ServerDamage(1e6f, hurler.transform.position);
            }
            else Log("brute hurls barrel", "no brute", false);
            hurlMotor.Teleport(hurlHome + Vector3.up * 0.05f, local.transform.rotation);
            yield return new WaitForSeconds(0.1f);
        }

        private IEnumerator CheckEliteRally()
        {
            local.GetComponent<Health>().ServerHeal(1e6f);

            rallier = dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 10f, true, true);
            rallyMates = new[]
            {
                dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 10f + local.transform.right * 2.5f, false, true),
                dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 10f - local.transform.right * 2.5f, false, true),
            };
            yield return new WaitForSeconds(0.4f);
            if (rallier != null)
            {
                var rhh = rallier.GetComponent<Health>();
                rhh.ServerSetFraction(0.45f);
                rhh.ServerDamage(1f, local.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(0.2f);
                Log("elite rally", $"rallies {rallier.Rallies}", rallier.Rallies > 0);
            }
            else Log("elite rally", "no elite", false);
        }

        private IEnumerator CheckRoomCore()
        {
            foreach (var leftover in rallyMates.Append(rallier)) if (leftover != null && !leftover.IsDead) leftover.GetComponent<Health>().ServerDamage(1e6f, leftover.transform.position);
            lhealth = local.GetComponent<Health>();
            ldeb = local.GetComponent<PlayerDebuffs>();
            llife = local.GetComponent<PlayerLife>();
            fwd = local.transform.forward;
            ClearStrays(local.transform.position, 30f, null);

            screenFolk = new System.Collections.Generic.List<EnemyBrain>();
            for (int c = 0; c < 8; c++)
            {
                var f = dd.ServerDebugSpawn("skeleton", local.transform.position + fwd * 9f + local.transform.right * (c - 4) * 0.8f, false, true);
                if (f != null) screenFolk.Add(f);
            }
            core = dd.ServerDebugRoomCore(DungeonDirector.CoreKind.Necromancer, local.transform.position, screenFolk);
            yield return new WaitForSeconds(1.3f);
            if (core != null && screenFolk.Count >= 3)
            {
                float coreFar = Vector3.Distance(core.transform.position, local.transform.position);
                float screenFar = screenFolk.Where(f => f != null).Average(f => Vector3.Distance(f.transform.position, local.transform.position));
                bool halo = core.transform.Find("CoreHalo") != null;
                int buffed = screenFolk.Count(f => f != null && f.Bannered);
                core.GetComponent<Health>().ServerDamage(1e6f, core.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(0.3f);
                int stillBuffed = screenFolk.Count(f => f != null && !f.IsDead && f.Bannered);
                Log("room core", $"core {core.IsCore}, halo {halo}, back {coreFar:F1} vs screen {screenFar:F1} m, buffed {buffed}/{screenFolk.Count}, after the fall {stillBuffed}, routed {core.Routed}",
                    core.IsCore && halo && coreFar > screenFar + 1f && buffed >= screenFolk.Count / 2 && stillBuffed == 0 && core.Routed > 0);
            }
            else Log("room core", "no core or screen", false);
        }

        private IEnumerator CheckHuntsTheIsolated()
        {
            lhealth.ServerHeal(1e6f);

            var stalker = dd.ServerDebugSpawn("skeleton", local.transform.position + fwd * 12f, false, true);
            yield return new WaitForSeconds(0.3f);
            if (stalker != null)
            {
                var stalkerHealth = stalker.GetComponent<Health>();
                stalker.ServerStun(7f);
                stalker.ServerAggroNearest();
                EnemyBrain.ForceIsolated = stalkerHealth;
                yield return new WaitForSeconds(2f);
                float calm = stalker.ThreatOf(local.NetworkObjectId);
                EnemyBrain.ForceIsolated = lhealth;
                yield return new WaitForSeconds(2f);
                float hunted = stalker.ThreatOf(local.NetworkObjectId);
                EnemyBrain.ForceIsolated = null;
                bool solo = PlayerLife.All.Count(pl => pl != null) > 1 || !EnemyBrain.IsIsolated(llife);
                Log("hunts the isolated", $"threat {calm:F1} -> {hunted:F1} after two seconds apart, hunts {stalker.PreyHunts}, a lone player is not prey {solo}", hunted > calm + 4f && stalker.PreyHunts > 0 && solo);
                EnemyBrain.ForceIsolated = null;
                stalkerHealth.ServerDamage(1e6f, stalker.transform.position);
            }
            else Log("hunts the isolated", "no skeleton", false);
        }

        private IEnumerator CheckSpecialTellGlyph()
        {
            crumbleRoom.Pit = savedPit;
            EnemyBrain.ForceWits = -1f;
            local.GetComponent<Health>().ServerHeal(1e6f);
            local.GetComponent<FirstPersonMotor>().Teleport(aiHome, aiFacing);
            yield return new WaitForSeconds(0.3f);

            var ct = dd.ServerDebugSpawn("cantor", local.transform.position + local.transform.forward * 9f, false) as CantorBrain;
            if (ct != null)
            {
                var hdeb = local.GetComponent<PlayerDebuffs>();
                hdeb.ServerCleanse();
                hdeb.ServerResetGrace();
                ct.ServerDebugHush(local.transform.position, 0.6f);
                yield return null;
                bool specialTell = ct != null && (ct.Status.Value & 4) != 0;
                Log("special tell glyph", "a cantor singing its hush shows the attack glyph: " + specialTell, specialTell);
                for (float t = 0f; t < 1.2f && ct != null && ct.Hushes == 0; t += 0.1f) { local.GetComponent<Health>().ServerSetFraction(1f); ct.GetComponent<Health>().ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                yield return new WaitForSeconds(0.2f);

                if (!hdeb.Silenced && ct != null)
                {
                    hdeb.ServerResetGrace();
                    int h0 = ct.Hushes;
                    ct.ServerDebugHush(local.transform.position, 0.4f);
                    for (float t = 0f; t < 1f && ct != null && ct.Hushes == h0; t += 0.1f) yield return new WaitForSeconds(0.1f);
                    yield return null;
                }
                bool hushed = hdeb.Silenced, locked = UI.Binds.AbilityLock != null && UI.Binds.AbilityLock();
                hdeb.ServerCleanse();
                yield return new WaitForSeconds(0.2f);

                hdeb.ServerCleanse();
                yield return new WaitForSeconds(0.1f);
                hdeb.ServerResetGrace();
                bool dazedNow = hdeb.ServerDaze(1.5f);
                yield return null;
                float turn = hdeb.TurnMultiplier;
                hdeb.ServerCleanse();
                yield return null;
                Log("dazed", "took " + dazedNow + ", turning x" + turn.ToString("F2") + ", cleansed " + !hdeb.Dazed, dazedNow && Mathf.Abs(turn - PlayerDebuffs.DazedTurn) < 0.01f && !hdeb.Dazed);
                Log("cantor silence", "hushes " + (ct != null ? ct.Hushes : -1) + ", silenced " + hushed + ", keys locked " + locked + ", cleansed " + !hdeb.Silenced, hushed && locked && !hdeb.Silenced);
                if (ct != null) ct.GetComponent<Health>().ServerDamage(1e6f, ct.transform.position);
            }
            else Log("cantor silence", "no prefab", false);
        }

        private IEnumerator CheckPunishTheOpening()
        {
            fdeb = local.GetComponent<PlayerDebuffs>();
            var fhp = local.GetComponent<Health>();
            fwd2 = Flat3(local.transform.forward).normalized;
            why = "";

            fdeb.ServerCleanse(); fdeb.ServerResetGrace();
            fdeb.ServerCurse(4f, ulong.MaxValue);
            yield return null;
            weak = Mathf.Abs(fdeb.DamageMultiplier - PlayerDebuffs.WeaknessDamage * (1f + PlayerDebuffs.DrunkCourage * fdeb.Drunk)) < 0.01f;
            fdeb.ServerCleanse();

            slowed = false;
            followed = false;
            var mg = dd.ServerDebugSpawn("magus", local.transform.position + fwd2 * 9f, false) as RimeMagusBrain;
            if (mg != null)
            {
                mg.ServerDebugStorm(fhp, 0.3f);
                for (float t = 0f; t < 1.5f && !fdeb.Frostbitten; t += 0.1f) { fhp.ServerSetFraction(1f); mg.GetComponent<Health>().ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                slowed = fdeb.Frostbitten;
                var p0 = mg.StormPosition;
                var fmot = local.GetComponent<FirstPersonMotor>();
                fmot.Teleport(OpenSpot(Quaternion.Euler(0f, 90f, 0f) * fwd2, 4f), local.transform.rotation);
                yield return new WaitForSeconds(0.8f);
                followed = mg.StormUp && Vector3.Distance(Flat3(mg.StormPosition), Flat3(p0)) > 0.8f;
                if (!followed) why += " (storm up " + mg.StormUp + ", moved " + Vector3.Distance(Flat3(mg.StormPosition), Flat3(p0)).ToString("F2") + " m, magus alive " + !mg.IsDead + ")";
                mg.GetComponent<Health>().ServerDamage(1e6f, mg.transform.position);
            }
            else why += " no magus";
            fdeb.ServerCleanse(); fdeb.ServerResetGrace();

            blind = false;
            var lp = dd.ServerDebugSpawn("lamprey", local.transform.position + fwd2 * 7f, false) as InkLampreyBrain;
            if (lp != null)
            {
                lp.ServerDebugSpit(local.transform.position, 0.3f);
                for (float t = 0f; t < 1.2f && !fdeb.Blinded; t += 0.1f) { fhp.ServerSetFraction(1f); lp.GetComponent<Health>().ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                blind = fdeb.Blinded && PlayerDebuffs.LocalBlind;
                if (!blind) why += " (ink: blinded " + fdeb.Blinded + ", local blind " + PlayerDebuffs.LocalBlind + ", evading " + local.GetComponent<PlayerLife>().Evading + ", lamprey " + Vector3.Distance(lp.transform.position, local.transform.position).ToString("F1") + " m away, dead " + lp.IsDead + ")";
                lp.GetComponent<Health>().ServerDamage(1e6f, lp.transform.position);
            }
            else why += " no lamprey";
            fdeb.ServerCleanse(); fdeb.ServerResetGrace();

            cursed = false;
            harder = false;
            lifted = false;
            var hg = dd.ServerDebugSpawn("hag", local.transform.position + fwd2 * 8f, false) as WitheringHagBrain;
            if (hg != null)
            {
                hg.ServerDebugGaze(local.transform.position, 0.3f);
                for (float t = 0f; t < 1.2f && !fdeb.Accursed; t += 0.1f) { fhp.ServerSetFraction(1f); hg.GetComponent<Health>().ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                cursed = fdeb.Accursed;
                fhp.ServerSetFraction(1f);
                yield return null;
                float h0 = fhp.Current.Value;
                fhp.ServerDamage(20f, local.transform.position + Vector3.forward);
                float lostCursed = h0 - fhp.Current.Value;
                fdeb.HexUntil.Value = 0;
                fhp.ServerSetFraction(1f);
                yield return null;
                h0 = fhp.Current.Value;
                fhp.ServerDamage(20f, local.transform.position + Vector3.forward);
                float lostPlain = h0 - fhp.Current.Value;
                harder = lostPlain > 0f && Mathf.Abs(lostCursed / lostPlain - PlayerDebuffs.CurseTaken) < 0.08f;
                if (!harder) why += " taken " + lostCursed.ToString("F1") + " vs " + lostPlain.ToString("F1");
                fdeb.ServerAccurse(5f, hg.NetworkObjectId);
                hg.GetComponent<Health>().ServerDamage(1e6f, hg.transform.position);
                yield return new WaitForSeconds(0.3f);
                lifted = !fdeb.Accursed;
            }
            else why += " no hag";
            fdeb.ServerCleanse(); fdeb.ServerResetGrace();
            fhp.ServerSetFraction(1f);

            tolled = false;
            var rg = dd.ServerDebugSpawn("ringer", OpenSpot(fwd2, 5f), false) as BellringerBrain;
            if (rg != null)
            {
                rg.ServerDebugToll(0.3f);
                float longest = 0f;
                for (float t = 0f; t < 2f && !fdeb.Silenced; t += Time.deltaTime)
                {
                    fhp.ServerSetFraction(1f);
                    rg.GetComponent<Health>().ServerSetFraction(1f);
                    yield return null;
                    longest = Mathf.Max(longest, Time.unscaledDeltaTime);
                }
                tolled = fdeb.Silenced;
                var off = local.transform.position - rg.transform.position;
                if (!tolled) why += " (toll: rung " + rg.Tolls + ", silenced " + rg.Silenced + ", you " + Flat3(off).magnitude.ToString("F1") + " m off and " + off.y.ToString("F2") + " m above, targetable "
                    + local.GetComponent<PlayerLife>().Targetable + ", warded " + fdeb.Warded + ", ringer stunned " + rg.IsStunned + " dead " + rg.IsDead + ", longest frame " + (longest * 1000f).ToString("0") + " ms)";
                rg.GetComponent<Health>().ServerDamage(1e6f, rg.transform.position);
            }
            else why += " no ringer";
            fdeb.ServerCleanse(); fdeb.ServerResetGrace();
            fhp.ServerSetFraction(1f);
            var sk = dd.ServerDebugSpawn("skeleton", local.transform.position + fwd2 * 2.2f, false);
            bool began = false, spent = false, bit = false; float pm = 1f;
            if (sk != null)
            {
                yield return null;
                for (int tries = 0; tries < 5 && !began; tries++) { began = sk.ServerDebugSwing(); if (!began) yield return new WaitForSeconds(0.2f); }
                for (float t = 0f; t < 3f && !sk.Recovering; t += 0.05f) { fhp.ServerSetFraction(1f); yield return new WaitForSeconds(0.05f); }
                spent = sk.Recovering;
                yield return null;
                bit = (sk.Status.Value & 64) != 0;
                if (spent) pm = Classes.Combos.ServerMultiplier(sk.GetComponent<Health>(), local.GetComponent<PlayerProgress>());
                sk.GetComponent<Health>().ServerDamage(1e6f, sk.transform.position);
            }
            fhp.ServerSetFraction(1f);
            Log("punish the opening", "swung " + began + ", spent after the blow " + spent + ", synced " + bit + ", damage x" + pm.ToString("F2"),
                began && spent && bit && pm >= Classes.Combos.PunishMultiplier - 0.001f);
        }

        private void CheckDebuffFoes()
        {
            Log("debuff foes", "weakness x" + PlayerDebuffs.WeaknessDamage + " " + weak + ", blizzard slows " + slowed + " follows " + followed + ", ink blinds " + blind
                + ", evil eye curses " + cursed + " x" + PlayerDebuffs.CurseTaken + " " + harder + " lifts with the hag " + lifted + ", toll silences " + tolled + why,
                weak && slowed && followed && blind && cursed && harder && lifted && tolled);
        }

        private IEnumerator CheckHushingAndConcussive()
        {
            var adeb = local.GetComponent<PlayerDebuffs>();
            var ahp = local.GetComponent<Health>();
            var hush = dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 7f, false);
            var conc = dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 7f - local.transform.right * 2f, false);
            if (hush != null && conc != null)
            {
                hush.ServerStun(10f); conc.ServerStun(10f);
                hush.ServerMakeElite(EliteAffix.Hushing);
                conc.ServerMakeElite(EliteAffix.Concussive);
                adeb.ServerCleanse();
                adeb.ServerResetGrace();
                local.GetComponent<PlayerProgress>().ServerDebugSpendBoneWard();
                yield return new WaitForSeconds(0.1f);
                ahp.ServerSetFraction(1f);
                ahp.Shield.Value = 0f;
                ahp.ServerDamage(5f, hush.transform.position, hush.NetworkObjectId);
                ahp.ServerDamage(5f, conc.transform.position, conc.NetworkObjectId);
                yield return null;
                bool sil = adeb.Silenced, daz = adeb.Dazed;
                adeb.ServerCleanse();
                Log("hushing and concussive", "silenced " + sil + ", dazed " + daz + ", zeroed by " + ahp.LastZeroedBy + ", tags " + EliteAffixes.Tag(EliteAffix.Hushing) + "/" + EliteAffixes.Tag(EliteAffix.Concussive), sil && daz);
                hush.GetComponent<Health>().ServerDamage(1e6f, hush.transform.position);
                conc.GetComponent<Health>().ServerDamage(1e6f, conc.transform.position);
            }
        }

        private IEnumerator CheckSoulboundTwins()
        {
            var ta = dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 7f + local.transform.right * 2f, false);
            var tb = dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 7f + local.transform.right * 4f, false);
            if (ta != null && tb != null)
            {
                ta.ServerStun(10f); tb.ServerStun(10f);
                bool bound = EnemyBrain.ServerBind(ta, tb) && ta.AffixKind == EliteAffix.Soulbound && ta.TwinId.Value == tb.NetworkObjectId;
                var ha = ta.GetComponent<Health>();
                var hb = tb.GetComponent<Health>();
                ha.ServerDamage(ha.Current.Value * 3f + 200f, local.transform.position, local.NetworkObjectId);
                yield return null;
                bool fell = ha.IsAlive && ta.ServerSevered;
                ha.ServerDamage(ha.Max.Value * 3f, local.transform.position, local.NetworkObjectId);
                bool immune = ha.IsAlive;
                ta.ServerDebugEndWindow();
                yield return new WaitForSeconds(0.2f);
                bool rose = ha.IsAlive && !ta.ServerSevered && ha.Fraction > 0.4f;
                ha.ServerDamage(ha.Current.Value * 3f + 200f, local.transform.position, local.NetworkObjectId);
                yield return null;
                bool fellAgain = ha.IsAlive && ta.ServerSevered;
                hb.ServerDamage(hb.Current.Value * 3f + 200f, local.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(0.2f);
                bool both = !ha.IsAlive && !hb.IsAlive;
                Log("soulbound twins", "bound " + bound + ", fell " + fell + ", immune severed " + immune + ", rose " + rose + ", fell again " + fellAgain + ", died together " + both,
                    bound && fell && immune && rose && fellAgain && both);
                if (ha.IsAlive) ha.ServerDamage(1e6f, ta.transform.position);
                if (hb.IsAlive) hb.ServerDamage(1e6f, tb.transform.position);
            }
            else Log("soulbound twins", "no spawn", false);
        }

        private IEnumerator CheckPatrol()
        {
            var far2 = DungeonDirector.Layout.Rooms.Where(r => r.Kind == RoomKind.Combat)
                .OrderByDescending(r => Vector3.Distance(r.Center, local.transform.position)).Take(2).ToList();
            var pr0 = far2.Count > 0 && UnityEngine.AI.NavMesh.SamplePosition(far2[0].Center, out var ph0, 6f, UnityEngine.AI.NavMesh.AllAreas) ? ph0.position : local.transform.position + Vector3.forward * 30f;
            var pr1 = far2.Count > 1 && UnityEngine.AI.NavMesh.SamplePosition(far2[1].Center, out var ph1, 6f, UnityEngine.AI.NavMesh.AllAreas) ? ph1.position : pr0 + Vector3.right * 12f;
            var band = dd.ServerSpawnPatrol(new System.Collections.Generic.List<Vector3> { pr0, pr1 }, 3);
            yield return new WaitForSeconds(0.5f);
            bool marching = band.Count == 3 && band.All(b => b.OnPatrol && b.Patrolling.Value) && band[0].Elite.Value;
            bool heading = band.Count > 0 && Vector3.Distance(band[0].PatrolGoal, pr1) < 3.5f;
            Log("patrol", band.Count + " in the band, marching " + marching + ", leader heading on " + heading, marching && heading);
            foreach (var b in band) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
            yield return new WaitForSeconds(0.2f);
        }

        private IEnumerator CheckEliteAffixes()
        {
            var frAt = local.transform.position + local.transform.forward * 6f;
            var fr = dd.ServerDebugSpawn("skeleton", frAt, false);
            var gb = dd.ServerDebugSpawn("skeleton", frAt + Vector3.right * 3f, false);
            if (fr != null && gb != null)
            {
                fr.ServerMakeElite(EliteAffix.Frenzied);
                gb.ServerMakeElite(EliteAffix.Gravebound);
                yield return new WaitForSeconds(0.2f);
                bool calm = !fr.Frenzied;
                var frh = fr.GetComponent<Health>();
                frh.ServerSetFraction(0.4f);
                bool frenzied = fr.Frenzied;
                int piles0 = dd.GraveboundPileCount, made0 = dd.GraveboundPilesMade;
                var gbAt = gb.transform.position;
                gb.GetComponent<Health>().ServerDamage(1e6f, gbAt, local.NetworkObjectId);
                yield return new WaitForSeconds(0.3f);
                bool pile = dd.GraveboundPilesMade == made0 + 1;
                local.GetComponent<FirstPersonMotor>().Teleport(gbAt + Vector3.up * 0.1f, local.transform.rotation);
                yield return new WaitForSeconds(0.6f);
                bool scattered = dd.GraveboundPileCount <= piles0;
                Log("elite affixes", "frenzy only below half " + (calm && frenzied) + ", gravebound bones " + pile + ", stamped out " + scattered, calm && frenzied && pile && scattered);
                if (fr.IsSpawned) fr.NetworkObject.Despawn();
            }
            else Log("elite affixes", "no skeleton", false);
        }

        private IEnumerator CheckChoirAcolyte()
        {
            var acAt = local.transform.position + local.transform.forward * 7f;
            var ac = dd.ServerDebugSpawn("acolyte", acAt, false) as ChoirAcolyteBrain;
            var mate = dd.ServerDebugSpawn("skeleton", acAt + Vector3.right * 2f, false);
            if (ac != null && mate != null)
            {
                yield return new WaitForSeconds(0.3f);
                mate.ServerStun(20f);
                mate.ServerDebugPlace(ac.transform.position + ac.transform.right * 1.5f);
                yield return new WaitForSeconds(0.1f);
                ac.ServerBeginHymn();
                for (float t = 0f; t < ChoirAcolyteBrain.HymnSeconds + 1f && ac.HymnsSung == 0; t += 0.2f) { local.GetComponent<Health>().ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                bool warded = mate.GetComponent<Health>().Shield.Value > 0f;
                string choirWhy = "dist " + Vector3.Distance(mate.transform.position, ac.transform.position).ToString("F1") + ", mate alive " + !mate.IsDead + ", shield " + mate.GetComponent<Health>().Shield.Value.ToString("F0");
                yield return new WaitForSeconds(0.2f);
                var achp = ac.GetComponent<Health>();

                ac.ServerDebugResetHymn();
                ac.ServerBeginHymn();
                yield return new WaitForSeconds(0.3f);
                achp.ServerDamage(achp.Max.Value * 0.3f, ac.transform.position + Vector3.forward, local.NetworkObjectId);
                yield return new WaitForSeconds(0.3f);
                Log("choir acolyte", "hymn sung " + ac.HymnsSung + ", skeleton warded " + warded + ", broken " + ac.HymnsBroken + " (" + choirWhy + ")", ac.HymnsSung >= 1 && warded && ac.HymnsBroken >= 1);
                foreach (var x in new EnemyBrain[] { ac, mate }) if (x != null && x.IsSpawned) x.NetworkObject.Despawn();
            }
            else Log("choir acolyte", "no prefab", false);
        }

        private IEnumerator CheckEliteWard()
        {
            var eliteTest = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).FirstOrDefault(e => !(e is BossBrain) && !e.IsDead && !e.Elite.Value && !e.IsStunned && !e.GetComponent<Health>().Chilled.Value && e != foe);
            if (eliteTest != null)
            {
                var eh = eliteTest.GetComponent<Health>();
                eliteTest.ServerMakeElite(EliteAffix.Warded);

                eliteTest.ServerAggroNearest();
                if (eliteTest.AffixKind == EliteAffix.Warded)
                {
                    float hpA = eh.Current.Value;
                    eh.ServerDamage(50f, local.transform.position);
                    float warded = hpA - eh.Current.Value;
                    eliteTest.ServerStun(1f);
                    yield return null;
                    float hpB = eh.Current.Value;
                    eh.ServerDamage(50f, local.transform.position);
                    float broken = hpB - eh.Current.Value;
                    Log("elite ward", "warded hit " + warded.ToString("F0") + ", after stun " + broken.ToString("F0") + ", affix now " + eliteTest.AffixKind, broken > warded * 2f && eliteTest.AffixKind == EliteAffix.None);
                }
                else Log("elite ward", "rolled " + eliteTest.AffixKind + " (no ward to test)", true);
            }
        }

        private IEnumerator CheckFormations()
        {
            var vhp = local.GetComponent<Health>();
            vm = local.GetComponent<FirstPersonMotor>();
            vsr = DungeonDirector.Layout.StartRoom;
            vhp.ServerSetFraction(1f);
            drop = Mathf.Min(vsr.Height - 1f, 8.5f);
            vm.Teleport(vsr.Center + Vector3.up * drop, local.transform.rotation);
            yield return new WaitForSeconds(2f);
            afterFall = vhp.Fraction;
            vhp.ServerSetFraction(1f);
            vm.Teleport(vsr.Center + Vector3.up * 0.1f, local.transform.rotation);
            yield return new WaitForSeconds(0.3f);
            var leaper = DungeonDirector.Instance.ServerDebugSpawn("skeleton", vsr.Center + Vector3.right * 4f, false);
            landed = false; leaps = 0;
            if (leaper != null)
            {
                var landAt = leaper.transform.position + Vector3.forward * 3f;
                leaper.ServerDebugLeap(landAt);
                yield return new WaitForSeconds(EnemyBrain.LeapCrouch + EnemyBrain.LeapFlight + 0.4f);
                leaps = leaper.LeapsTaken;
                landed = Vector3.Distance(leaper.transform.position, landAt) < 1.2f;
                leaper.NetworkObject.Despawn();
            }

            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);

            blockAt = vsr.Center + new Vector3(-5f, 0.8f, 3f);

            foreach (var off in new[] { new Vector3(-5f, 0f, 3f), new Vector3(-3f, 0f, 3f), new Vector3(3f, 0f, 3f), new Vector3(-3f, 0f, -2f), new Vector3(3f, 0f, -2f), new Vector3(0f, 0f, 3.5f), new Vector3(-4f, 0f, 0f), new Vector3(4f, 0f, 0f), new Vector3(5f, 0f, 3f) })
            {
                var cand = vsr.Center + off + Vector3.up * 0.8f;
                bool head = Physics.CheckBox(new Vector3(cand.x, 2.6f + vsr.Center.y, cand.z), new Vector3(1.1f, 0.95f, 1.1f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                bool runUp = Physics.CheckBox(new Vector3(cand.x, vsr.Center.y + 1.15f, cand.z - 2.1f), new Vector3(0.5f, 0.8f, 0.55f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                if (head || runUp) continue;
                blockAt = cand;
                break;
            }
            Debug.Log("[Smoke] mantle block at " + (blockAt - vsr.Center).ToString("F1") + " in a start room " + vsr.Size + " high " + vsr.Height);
            block.transform.position = blockAt;
            block.transform.localScale = new Vector3(3f, 1.6f, 3f);
            yield return new WaitForFixedUpdate();
            vm.Teleport(blockAt + new Vector3(0f, -0.2f, -1.5f - 0.55f), Quaternion.LookRotation(Vector3.forward));
            Physics.SyncTransforms();
            yield return null;

            began = false; mantleWhy = "";
            for (int tries = 0; tries < 4 && !began; tries++)
            {
                began = vm.TryMantle();
                mantleWhy = vm.MantleWhy;
                if (!began) { vm.Teleport(blockAt + new Vector3(0f, -0.2f, -1.5f - 0.55f), Quaternion.LookRotation(Vector3.forward)); Physics.SyncTransforms(); yield return new WaitForFixedUpdate(); }
            }
            yield return new WaitForSeconds(FirstPersonMotor.MantleSeconds + 0.3f);
            onTop = Mathf.Abs(local.transform.position.y - 1.6f) < 0.35f && Mathf.Abs(local.transform.position.z - blockAt.z) < 1.5f;

            block.transform.localScale = new Vector3(3f, 6f, 3f);
            vm.Teleport(blockAt + new Vector3(0f, -0.2f, -1.5f - 0.55f), Quaternion.LookRotation(Vector3.forward));
            Physics.SyncTransforms();
            yield return null;
            refused = !vm.TryMantle();
            Destroy(block);
            vm.Teleport(vsr.Center + Vector3.up * 0.1f, local.transform.rotation);
            yield return new WaitForSeconds(0.3f);
            vhp.ServerSetFraction(1f);
            int filled = 0, asked = 0; bool fb = false, fn = false;
            foreach (DungeonDirector.Formation fm in new[] { DungeonDirector.Formation.ShieldWall, DungeonDirector.Formation.Horde, DungeonDirector.Formation.Coven })
                for (int fi = 0; fi < 5; fi++) { asked++; if (DungeonDirector.Instance.FormationPick(fm, fi, 4, ref fb, ref fn, out int fpack) != null && fpack >= 1) filled++; }
            bool pb = false, pn = false;
            var packLead = DungeonDirector.Instance.FormationPick(DungeonDirector.Formation.Pack, 0, 4, ref pb, ref pn, out int ghouls);
            Log("formations", filled + " / " + asked + " posts filled, pack leads with " + (packLead != null ? packLead.name : "nobody") + " x" + ghouls, filled == asked && packLead != null && ghouls == 2);
        }

        private IEnumerator CheckHearing()
        {
            if (net.IsServer && local != null && DungeonDirector.Layout != null && !DungeonDirector.InLobby)
            {
                var al = DungeonDirector.Layout;
                var ar = al.Rooms.FirstOrDefault(r => r.Kind == RoomKind.Combat && r.Feature == RoomFeature.None) ?? al.Rooms[0];
                var big = al.Rooms.FirstOrDefault(r => r.Kind == RoomKind.Boss);
                string roomSpace = Art.Acoustics.SpaceAt(ar.Center + Vector3.up).Name;
                string corSpace = al.Links.Count > 0 ? Art.Acoustics.SpaceAt(al.CorridorMidpoint(al.Links[0]) + Vector3.up).Name : "none";
                string bossSpace = big != null ? Art.Acoustics.SpaceAt(big.Center + Vector3.up).Name : "none";

                var earT = new Vector3(0f, -80f, 0f);
                var soundT = earT + new Vector3(0f, -0.6f, 9f);
                bool open = !Art.Sfx.Occluded(earT, soundT);
                var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                slab.transform.position = earT + new Vector3(0f, 0f, 4.5f);
                slab.transform.localScale = new Vector3(6f, 6f, 0.5f);
                Physics.SyncTransforms();
                bool walled = Art.Sfx.Occluded(earT, soundT);
                slab.AddComponent<Rigidbody>().isKinematic = true;
                Physics.SyncTransforms();
                bool loose = !Art.Sfx.Occluded(earT, soundT);
                Destroy(slab);

                var cam = Art.ViewCamera.Current;
                float muffled = -1f;
                if (cam != null)
                {
                    var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    wall.transform.position = cam.transform.position + cam.transform.forward * 1.5f;
                    wall.transform.rotation = Quaternion.LookRotation(cam.transform.forward);
                    wall.transform.localScale = new Vector3(5f, 5f, 0.4f);
                    Physics.SyncTransforms();
                    Art.Sfx.Play(Art.Sound.Hit, cam.transform.position + cam.transform.forward * 4f, 0.01f);
                    muffled = Art.Sfx.LastCutoff;
                    Destroy(wall);
                }
                yield return new WaitForSeconds(0.6f);
                Log("hearing", "room " + roomSpace + ", corridor " + corSpace + ", boss " + bossSpace + ", now " + Art.Acoustics.Current.Name
                    + "; open " + open + " stone " + walled + " loose crate clear " + loose + ", hit behind a wall at " + muffled.ToString("0") + " Hz, steps heard " + Art.HumanoidRig.SoftSteps,
                    corSpace == "corridor" && roomSpace != "corridor" && roomSpace != "outdoors" && bossSpace == "nave" && open && walled && loose
                    && (cam == null || Mathf.Approximately(muffled, Art.Sfx.WallCutoff)) && Art.HumanoidRig.SoftSteps > 0);
            }
        }

        private IEnumerator CheckUnawareOpener()
        {
            hd = DungeonDirector.Instance;
            var hlife = local.GetComponent<PlayerLife>();
            hhp = local.GetComponent<Health>();
            hfwd = local.transform.forward; hfwd.y = 0f; hfwd.Normalize();
            var earAt = local.transform.position + hfwd * 6f;
            if (UnityEngine.AI.NavMesh.SamplePosition(earAt, out var hnav, 2f, UnityEngine.AI.NavMesh.AllAreas)) earAt = hnav.position;
            hwall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hwall.transform.position = (local.transform.position + earAt) / 2f + Vector3.up * 2f;
            hwall.transform.rotation = Quaternion.LookRotation(hfwd);
            hwall.transform.localScale = new Vector3(8f, 5f, 0.5f);
            Physics.SyncTransforms();
            var listener = hd.ServerDebugSpawn("skeleton", earAt, false, true);
            quiet = false;
            heard = false;
            sawFirst = false;
            silentWalk = false;
            loudRun = false;
            hadListener = listener != null;
            if (listener != null)
            {
                yield return new WaitForSeconds(1.6f);
                sawFirst = listener.HasTarget;
                quiet = !listener.Investigating && listener.Heard == 0;
                local.GetComponent<PlayerProgress>().ServerDebugSpendBoneWard();
                hhp.ServerDamage(4f, local.transform.position + hfwd);
                for (float t = 0f; t < 1f && !listener.Investigating; t += 0.05f) yield return new WaitForSeconds(0.05f);
                heard = listener.Investigating && listener.Heard > 0;
                yield return new WaitForSeconds(0.8f);
                silentWalk = DungeonDirector.NoiseOf(hlife, 4f) <= 0f;
                loudRun = DungeonDirector.NoiseOf(hlife, 7f) >= DungeonDirector.SprintNoise;
                listener.GetComponent<Health>().ServerDamage(1e6f, listener.transform.position);
            }

            var sleeper = hd.ServerDebugSpawn("skeleton", earAt, false, true);
            bool calm = false; float first = 0f, second = 0f; int openers = 0; string calmWhy = "";
            if (sleeper != null)
            {
                yield return new WaitForSeconds(1.2f);

                for (float t = 0f; t < 8f && (sleeper.HasTarget || sleeper.Investigating); t += 0.2f) yield return new WaitForSeconds(0.2f);
                calm = !sleeper.HasTarget && !sleeper.Investigating;
                calmWhy = "target " + sleeper.HasTarget + " looking " + sleeper.Investigating + " heard " + sleeper.Heard;
                var shp = sleeper.GetComponent<Health>();
                var front = sleeper.transform.position + sleeper.transform.forward * 1.2f;
                first = shp.ServerDamage(10f, front, local.NetworkObjectId);
                yield return new WaitForSeconds(0.3f);

                front = sleeper.transform.position + sleeper.transform.forward * 1.2f;
                second = shp.ServerDamage(10f, front, local.NetworkObjectId);
                openers = sleeper.Openers;
                shp.ServerDamage(1e6f, sleeper.transform.position);
            }
            Log("unaware opener", "calm " + calm + " (" + calmWhy + "), first blow " + first.ToString("0.0") + ", next " + second.ToString("0.0") + ", openers " + openers,
                sleeper != null && calm && openers == 1 && second > 0f && first > second * 1.1f);
        }

        private IEnumerator CheckSwingTurns()
        {
            var crowd = new System.Collections.Generic.List<EnemyBrain>();
            for (int i = 0; i < 5; i++)
            {
                var c = hd.ServerDebugSpawn("skeleton", local.transform.position + Quaternion.Euler(0f, 72f * i + 180f, 0f) * hfwd * 2f, false);
                if (c != null) crowd.Add(c);
            }
            int most = 0;
            for (float t = 0f; t < 3.5f; t += Time.deltaTime)
            {
                hhp.ServerSetFraction(1f);
                most = Mathf.Max(most, crowd.Count(c => c != null && !c.IsDead && c.Swinging));
                yield return null;
            }
            int waited = crowd.Sum(c => c != null ? c.TurnsWaited : 0);
            var losing = crowd.FirstOrDefault(c => c != null && !c.IsDead && c.HasTarget);
            bool searched = false;
            if (losing != null)
            {
                losing.ServerDebugLoseTrack();
                searched = !losing.HasTarget && losing.Investigating && losing.LostTrack == 1;
            }
            foreach (var c in crowd) if (c != null && !c.IsDead) c.GetComponent<Health>().ServerDamage(1e6f, c.transform.position);
            hhp.ServerSetFraction(1f);
            Log("swing turns", crowd.Count + " round you, most swinging at once " + most + " (cap " + EnemyBrain.MaxSwingers + "), waits " + waited + ", lost one searches " + searched,
                crowd.Count == 5 && most >= 1 && most <= EnemyBrain.MaxSwingers && waited > 0 && searched);
        }

        private void CheckNoiseDrawsTheDead()
        {
            Destroy(hwall);
            hhp.ServerSetFraction(1f);
            Log("noise draws the dead", "unheard standing " + quiet + " (saw through the wall " + sawFirst + "), a fight heard " + heard + ", walking silent " + silentWalk + ", sprinting carries " + loudRun + ", heard so far " + hd.NoisesHeard,
                hadListener && quiet && !sawFirst && heard && silentWalk && loudRun);
        }

        private IEnumerator QuietRound(Health you)
        {
            local.GetComponent<PlayerDebuffs>().ServerCleanse();
            foreach (var e in EnemyBrain.All.ToArray())
                if (e != null && !e.IsDead && !(e is BossBrain) && e.HasTarget && Vector3.Distance(e.transform.position, you.transform.position) < 25f)
                    e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position);
            for (float t = 0f; t < 4f && Time.time - you.LastHurtTime < 1f; t += Time.deltaTime) yield return null;
        }

        private Vector3 OpenSpot(Vector3 forward, float distance)
        {
            var you = local.transform.position;
            for (int i = 0; i < 8; i++)
            {
                int turn = (i + 1) / 2 * (i % 2 == 0 ? 1 : -1);
                var want = you + Quaternion.Euler(0f, 45f * turn, 0f) * forward * distance;
                if (!UnityEngine.AI.NavMesh.SamplePosition(want, out var on, 1f, UnityEngine.AI.NavMesh.AllAreas) || Mathf.Abs(on.position.y - you.y) > 0.3f) continue;
                if (Physics.Linecast(you + Vector3.up * 1.2f, on.position + Vector3.up * 1.2f, out var block, ~0, QueryTriggerInteraction.Ignore) && block.collider.GetComponentInParent<Health>() == null) continue;
                return on.position;
            }
            return you + forward * distance;
        }

        private IEnumerator CheckEnemySenses()
        {
            yield return new WaitForSeconds(0.8f);
            bool blindBack = false, wary = false, noticed = false, gazed = false, mateWaited = false, mateJoined = false, sawFall = false;
            string fallBlock = "", senseWhy = "";
            float noticeTime = 0f;
            EnemyBrain watcher = null, mate = null;
            var seeAt = local.transform.position;
            var ahead = hfwd;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                yield return QuietRound(hhp);
                seeAt = OpenSpot(hfwd, 8f);
                ahead = Flat3(seeAt - local.transform.position).normalized;
                watcher = hd.ServerDebugSpawn("skeleton", seeAt, false, true);
                mate = watcher != null ? hd.ServerDebugSpawn("skeleton", seeAt + Vector3.Cross(Vector3.up, ahead) * 3f, false, true) : null;
                if (watcher == null || mate == null) break;
                var away = watcher.transform.position - local.transform.position;
                watcher.ServerDebugHold(away, 30f);
                mate.ServerDebugHold(away, 30f);
                int heard0 = watcher.Heard;
                yield return new WaitForSeconds(1.2f);
                blindBack = !watcher.HasTarget && !watcher.Suspicious;
                if (blindBack) break;
                var toYou = Flat3(local.transform.position - watcher.transform.position);
                senseWhy += " (try " + (attempt + 1) + ": " + toYou.magnitude.ToString("F1") + " m off, facing " + Vector3.Angle(Flat3(watcher.transform.forward), toYou).ToString("0") + " degrees from you, heard "
                    + (watcher.Heard - heard0) + ", looking " + watcher.Investigating + ", you were hurt " + (Time.time - hhp.LastHurtTime).ToString("F1") + " s ago)";
                if (attempt > 0 || watcher.Heard == heard0) break;
                foreach (var e in new[] { watcher, mate }) if (!e.IsDead) e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position);
            }
            if (watcher != null && mate != null)
            {
                watcher.ServerDebugHold(local.transform.position - watcher.transform.position, 30f);
                float t0 = Time.time;
                for (float t = 0f; t < 3f && !watcher.HasTarget; t += Time.deltaTime)
                {
                    if (watcher.Suspicious) wary = true;
                    yield return null;
                }
                noticed = watcher.HasTarget;
                noticeTime = Time.time - t0;
                mateWaited = mate.AwaitingCall && !mate.HasTarget;
                yield return new WaitForSeconds(1f);
                mateJoined = mate.HasTarget;
                gazed = watcher.GazeNow.Value.Mode == GazeMode.Watch && watcher.GazeNow.Value.On == local.NetworkObjectId;
                watcher.ServerStun(2f);
                mate.ServerStun(2f);
                watcher.ServerDebugPlace(seeAt);
                var side = Vector3.Cross(Vector3.up, ahead);
                var bodyAt = seeAt + (watcher.GetComponent<Health>().Center - watcher.transform.position);
                var mateAt = seeAt + side * 2.5f;
                foreach (var offset in new[] { side * 2.5f, -side * 2.5f, side * 1.8f, -side * 1.8f, ahead * 2.5f, -ahead * 2.5f })
                {
                    var spot = seeAt + offset;
                    if (!UnityEngine.AI.NavMesh.SamplePosition(spot, out var onMesh, 0.6f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                    if (Physics.Linecast(onMesh.position + Vector3.up * 1.5f, bodyAt, out var block, ~0, QueryTriggerInteraction.Ignore) && block.collider.GetComponentInParent<Health>() == null) continue;
                    mateAt = onMesh.position;
                    break;
                }
                mate.ServerDebugPlace(mateAt);
                yield return new WaitForSeconds(0.1f);
                int seen0 = mate.CorpsesSeen;
                var mateEye = mate.transform.position + Vector3.up * 1.5f;
                var deadAt = watcher.GetComponent<Health>().Center;
                if (Physics.Linecast(mateEye, deadAt, out var sight, ~0, QueryTriggerInteraction.Ignore) && sight.collider.GetComponentInParent<Health>() == null) fallBlock = sight.collider.name;
                watcher.GetComponent<Health>().ServerDamage(1e6f, watcher.transform.position);
                yield return null;
                int fallsSeen = mate.CorpsesSeen - seen0;
                sawFall = fallsSeen == 1;
                if (!sawFall) senseWhy += " (falls seen " + fallsSeen + ", fellow dead " + watcher.IsDead + ", mate dead " + mate.IsDead + ", " + Vector3.Distance(mate.transform.position, deadAt).ToString("F1") + " m apart, line to the body now "
                    + (Physics.Linecast(mateEye, deadAt, out var after, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? "hits " + after.collider.name : "clear") + ")";
            }
            foreach (var e in new[] { watcher, mate }) if (e != null && !e.IsDead) e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position);
            hhp.ServerSetFraction(1f);
            Log("enemy senses", "blind behind " + blindBack + ", wary first " + wary + ", noticed " + noticed + " after " + noticeTime.ToString("0.00") + " s, watches you " + gazed + ", pack mate waited " + mateWaited + " then joined " + mateJoined + ", saw its fellow fall " + sawFall + (fallBlock.Length > 0 ? " (sight blocked by " + fallBlock + ")" : "") + senseWhy,
                blindBack && wary && noticed && noticeTime > 0.25f && gazed && mateWaited && mateJoined && sawFall);
        }

        private IEnumerator CheckRestingFoes()
        {
            yield return new WaitForSeconds(1f);
            var restAt = local.transform.position + hfwd * 7f;
            if (UnityEngine.AI.NavMesh.SamplePosition(restAt, out var rnav, 2f, UnityEngine.AI.NavMesh.AllAreas)) restAt = rnav.position;
            var rester = hd.ServerDebugSpawn("skeleton", restAt, false, true);
            bool sat = false, drowsy = false, rose = false;
            string woke = "";
            if (rester != null)
            {
                var toMe = local.transform.position - rester.transform.position;
                rester.ServerDebugHold(toMe, 30f);
                sat = rester.ServerRest(toMe) && rester.IsResting;
                yield return new WaitForSeconds(0.7f);
                drowsy = !rester.HasTarget && rester.IsResting;
                woke = " (target " + rester.HasTarget + ", looking " + rester.Investigating + ", heard " + rester.Heard + ", suspicion " + rester.Suspicion.ToString("0.00") + ")";
                rester.GetComponent<Health>().ServerDamage(5f, local.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(0.15f);
                rose = !rester.IsResting && rester.Rises == 1;
                rester.GetComponent<Health>().ServerDamage(1e6f, rester.transform.position);
            }
            hhp.ServerSetFraction(1f);
            Log("resting foes", "sat " + sat + ", slow to wake " + drowsy + woke + ", rose when struck " + rose, sat && drowsy && rose);
        }
    }
}
