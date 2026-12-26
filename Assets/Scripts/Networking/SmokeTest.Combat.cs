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
        private IEnumerator CheckEntlingsOneEach()
        {
            var entMate = PlayerLife.All.FirstOrDefault(pl => pl != null && pl.gameObject != local.gameObject && pl.Targetable);
            if (entMate != null)
            {
                var entMid = (local.transform.position + entMate.transform.position) / 2f;
                var e1 = DungeonDirector.Instance.ServerDebugSpawn("entling", entMid + Vector3.forward * 6f, false) as EntlingBrain;
                var e2 = DungeonDirector.Instance.ServerDebugSpawn("entling", entMid + Vector3.forward * 6.5f, false) as EntlingBrain;
                yield return new WaitForSeconds(0.6f);
                string q1 = e1 != null && e1.Quarry != null ? e1.Quarry.name : "none", q2 = e2 != null && e2.Quarry != null ? e2.Quarry.name : "none";
                Log("entlings one each", "first after " + q1 + ", second after " + q2, e1 != null && e2 != null && e1.Quarry != null && e2.Quarry != null && e1.Quarry != e2.Quarry);
                if (e1 != null && e1.IsSpawned) e1.NetworkObject.Despawn();
                if (e2 != null && e2.IsSpawned) e2.NetworkObject.Despawn();
                yield return new WaitForSeconds(0.2f);
            }
        }

        private void CheckHitZones()
        {
            fm2 = local.GetComponent<FirstPersonMotor>();
            features = string.Join(", ", layout.Rooms.Where(r => r.Feature != RoomFeature.None).Select(r => r.Feature.ToString()));

            var zoneT = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).FirstOrDefault(e => e.GetType() == typeof(EnemyBrain) && !e.IsDead && e.Rig != null && e.Rig.Head != null
                && e.Rig.Current == Art.RigAction.None && e.Rig.Head.position.y - e.transform.position.y > 1.4f);
            if (zoneT != null)
            {
                var zh = zoneT.GetComponent<Health>();
                var headP = zoneT.Rig.Head.position + zoneT.Rig.Head.up * 0.12f;
                var side = Vector3.Cross(Vector3.up, zoneT.transform.forward);
                var headZone = HitZones.Along(zh, headP - side * 3f, headP + side * 3f, out _);
                var chestP = zh.Center;
                var chestZone = HitZones.Along(zh, chestP - side * 3f, chestP + side * 3f, out _);
                bool bodyHit = zh.SegmentTouchesBody(chestP - side * 3f, chestP + side * 3f, 0.1f);
                bool missWide = zh.SegmentTouchesBody(chestP - side * 3f + zoneT.transform.forward * 1.5f, chestP + side * 3f + zoneT.transform.forward * 1.5f, 0.1f);
                Log("hit zones", "head line " + headZone + ", chest line " + chestZone + ", body hit " + bodyHit + ", 1.5 m off misses " + !missWide + ", headshot x" + HitZones.Multiplier(zh, HitZone.Head, true),
                    headZone == HitZone.Head && chestZone == HitZone.Body && bodyHit && !missWide);
            }
        }

        private IEnumerator CheckFrostFlask()
        {
            var flaskT = local.GetComponent<Flasks>();
            var flaskFoe = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).FirstOrDefault(e => !(e is BossBrain) && !e.IsDead && !e.GetComponent<Health>().Chilled.Value && !(e is GargoyleBrain) && !(e is MournerBrain) && !(e is HoarderBrain));
            if (flaskT != null && flaskFoe != null)
            {
                int frostBefore = flaskT.Frost.Value;
                flaskFoe.ServerStun(3f);
                fm2.Teleport(flaskFoe.transform.position - flaskFoe.transform.forward * 6f + Vector3.up * 0.1f, local.transform.rotation);
                yield return new WaitForSeconds(0.2f);
                flaskT.ServerDebugThrow(Flasks.Kind.Frost, flaskFoe.transform.position);
                yield return new WaitForSeconds(0.9f);
                Log("frost flask", "flasks " + frostBefore + " -> " + flaskT.Frost.Value + ", chilled " + flaskFoe.GetComponent<Health>().Chilled.Value,
                    flaskT.Frost.Value == frostBefore - 1 && flaskFoe.GetComponent<Health>().Chilled.Value);

                fm2.Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
                foreach (var pl in PlayerLife.All) { if (pl.Downed.Value) pl.ServerRevive(1f); pl.Health.ServerSetFraction(1f); }
                yield return new WaitForSeconds(0.2f);
            }
        }

        private IEnumerator CheckWindUpTell()
        {
            yield return TakeOpenGround(local, "wind-up tell", 6f);
            var tellFoe = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 1.8f, false);
            bool sawTell = false;
            for (float t = 0f; t < 6f && tellFoe != null && !sawTell; t += 0.05f)
            {
                sawTell = (tellFoe.Status.Value & 4) != 0;
                local.GetComponent<Health>().ServerSetFraction(1f);
                yield return new WaitForSeconds(0.05f);
            }
            Log("wind-up tell", tellFoe == null ? "no skeleton" : "saw the wind-up flag " + sawTell + " (" + tellFoe.TacticState + ", " + Vector3.Distance(tellFoe.transform.position, local.transform.position).ToString("F1") + " m away)", sawTell);
            if (tellFoe != null && !tellFoe.IsDead) tellFoe.GetComponent<Health>().ServerDamage(1e6f, tellFoe.transform.position);
            fm2.Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
            foreach (var pl in PlayerLife.All) { if (pl.Downed.Value) pl.ServerRevive(1f); pl.Health.ServerSetFraction(1f); }
            yield return new WaitForSeconds(0.2f);
        }

        private IEnumerator CheckAfflictions()
        {
            var deb = local.GetComponent<PlayerDebuffs>();
            if (deb != null)
            {
                float speedBefore = local.GetComponent<PlayerProgress>().SpeedMultiplier;
                deb.ServerPoison(4f, 5f);
                deb.ServerFrostbite(4f);
                deb.ServerCurse(4f, ulong.MaxValue);
                yield return new WaitForSeconds(0.2f);
                bool afflicted = deb.Poisoned && deb.Frostbitten && deb.Cursed && local.GetComponent<PlayerProgress>().SpeedMultiplier < speedBefore;
                deb.ServerCleanse();
                yield return new WaitForSeconds(0.2f);
                Log("afflictions", "afflicted " + afflicted + ", cleansed " + !(deb.Poisoned || deb.Frostbitten || deb.Cursed), afflicted && !(deb.Poisoned || deb.Frostbitten || deb.Cursed));
                local.GetComponent<Health>().ServerSetFraction(1f);
            }
        }

        private IEnumerator CheckShieldKick()
        {
            var sbT = FindObjectsByType<ShieldbearerBrain>(FindObjectsSortMode.None).FirstOrDefault(e => !e.IsDead);
            if (sbT != null)
            {
                sbT.ServerBreakGuard(3.5f);
                yield return new WaitForSeconds(0.6f);
                Log("shield kick", "guard down " + sbT.GuardDown + ", shield up " + sbT.ShieldUp, sbT.GuardDown && !sbT.ShieldUp);
            }
        }

        private IEnumerator CheckKickIntoTheAbyss()
        {
            var abyssRoom = layout.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Chasm);
            var shoved = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).FirstOrDefault(e => !(e is BossBrain) && !e.IsDead && !(e is HoarderBrain));
            if (abyssRoom != null && shoved != null)
            {
                var lip = new Vector3(abyssRoom.Pit.xMin - 0.6f, 0f, abyssRoom.Pit.center.y + abyssRoom.Pit.height * 0.3f);
                shoved.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(lip);
                yield return null;
                DungeonDirector.Instance.ServerCheckShove(shoved.GetComponent<Health>(), Vector3.right * 15f, local.NetworkObjectId);
                yield return new WaitForSeconds(0.2f);
                Log("kick into the abyss", "dead " + shoved.IsDead, shoved.IsDead);
            }
        }

        private IEnumerator CheckPowderBarrelCarry()
        {
            aiHome = local.transform.position;
            aiFacing = local.transform.rotation;
            arena = DungeonDirector.Layout.Rooms.Where(r => r.Kind == RoomKind.Combat && !r.Under && r.Feature == RoomFeature.None && Mathf.Abs(Art.Vfx.Floor(r.Center + Vector3.up * 3f).y) < 0.5f).OrderByDescending(r => r.Size.x * r.Size.y).FirstOrDefault()
                ?? DungeonDirector.Layout.Rooms.Where(r => !r.Under).OrderByDescending(r => r.Size.x * r.Size.y).First();
            foreach (var e in EnemyBrain.All.ToArray()) if (e != null && !e.IsDead && !(e is BossBrain) && DungeonDirector.Layout.RoomAt(e.transform.position, 2f) == arena) e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position);
            var lane = arena.Size.x >= arena.Size.y ? Vector3.right : Vector3.forward;
            var aiStand = arena.Center - lane * ((lane.x > 0f ? arena.Size.x : arena.Size.y) * 0.35f) + Vector3.up * 0.1f;
            local.GetComponent<FirstPersonMotor>().Teleport(aiStand, Quaternion.LookRotation(lane));
            yield return new WaitForSeconds(0.5f);
            var kegAt = local.transform.position + local.transform.forward * 1.5f;
            var keg = dd.ServerDebugBreakable(Breakable.Kind.PowderBarrel, kegAt);
            yield return new WaitForSeconds(0.3f);
            if (keg != null)
            {
                var handle = keg.GetComponent<ThrowHandle>();
                var lprog = local.GetComponent<Progression.PlayerProgress>();
                handle.ServerDebugCarry(lprog);
                yield return new WaitForSeconds(0.2f);
                bool held = handle.Carried && Vector3.Distance(keg.transform.position, local.transform.position) < 2f;
                var from = keg.transform.position;
                handle.ServerThrow(local.transform.forward + Vector3.up * 0.2f);
                yield return new WaitForSeconds(0.25f);
                bool flew = keg != null && handle.Flying.Value;
                float went = keg != null ? Vector3.Distance(from, keg.transform.position) : 0f;
                yield return new WaitForSeconds(2.5f);
                bool blew = keg == null || !keg.IsSpawned;
                Log("powder barrel carry", $"held {held}, flying {flew}, moved {went:F1} m, exploded {blew}", held && flew && went > 1.5f && blew);
            }
            else Log("powder barrel carry", "no barrel", false);
        }

        private IEnumerator CheckGrabDragBreak()
        {
            foreach (var f in screenFolk) if (f != null && !f.IsDead) f.GetComponent<Health>().ServerDamage(1e6f, f.transform.position);
            if (core != null && !core.IsDead) core.GetComponent<Health>().ServerDamage(1e6f, core.transform.position);

            lhealth.ServerHeal(1e6f);
            EnemyBrain.SeizeInTests = true;
            EnemyBrain.ForceIsolated = lhealth;
            var grabber = dd.ServerDebugSpawn("ghoul", local.transform.position + fwd * 2f, false, true) as GhoulBrain;
            yield return new WaitForSeconds(0.3f);
            if (grabber != null)
            {
                var start = local.transform.position;
                bool grabbed = grabber.ServerDebugGrab(lhealth) && ldeb.Dragged && ldeb.Rooted;
                float pulled = 0f;
                for (float w = 0f; w < 1.6f; w += 0.1f)
                {
                    lhealth.ServerHeal(1e6f);
                    yield return new WaitForSeconds(0.1f);
                    pulled = Mathf.Max(pulled, Vector3.Distance(start, local.transform.position));
                }
                var ghoulHealth = grabber.GetComponent<Health>();
                for (int h = 0; h < 3; h++) ghoulHealth.ServerDamage(1f, grabber.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(0.2f);
                bool hitFreed = !ldeb.Seized && !grabber.Seizing;
                for (float w = 0f; w < 4f && grabber.IsStunned; w += 0.1f) yield return new WaitForSeconds(0.1f);
                bool regrab = grabber.ServerDebugGrab(lhealth) && ldeb.Dragged;
                for (int m = 0; m < 12; m++) ldeb.ServerStruggle();
                bool mashFreed = !ldeb.Seized && ldeb.SeizesBroken >= 2;
                Log("grab drag break", $"grabbed {grabbed}, dragged {pulled:F1} m, hits freed {hitFreed}, mash freed {mashFreed} (regrab {regrab})", grabbed && pulled > 1.2f && hitFreed && regrab && mashFreed);
                if (!grabber.IsDead) ghoulHealth.ServerDamage(1e6f, grabber.transform.position);
            }
            else Log("grab drag break", "no ghoul", false);
        }

        private IEnumerator CheckSeizeBodyMotion()
        {
            EnemyBrain.ForceIsolated = null;
            lhealth.ServerHeal(1e6f);

            var pinner = dd.ServerDebugSpawn("brute", local.transform.position + fwd * 2.5f, false, true) as BruteBrain;
            yield return new WaitForSeconds(0.3f);
            if (pinner != null)
            {
                bool pinned = pinner.ServerDebugPin(lhealth) && ldeb.PinnedDown;
                bool helpless = !llife.CanAct;
                yield return null;
                bool bonded = pinner.Rig != null && local.Rig != null && pinner.Rig.Bond == Art.BondKind.Pinning && local.Rig.Bond == Art.BondKind.Pinned && pinner.Rig.Gait == Art.GaitKind.Stomp;
                Log("seize body motion", $"pinner leans on victim and victim struggles {bonded}", bonded);
                for (int m = 0; m < 12; m++) ldeb.ServerStruggle();
                bool heldOnMash = ldeb.PinnedDown;
                var pinnerHealth = pinner.GetComponent<Health>();
                var mate = PlayerLife.All.FirstOrDefault(pl => pl != null && pl.gameObject != local.gameObject);
                ulong ally = mate != null ? mate.NetworkObjectId : ulong.MaxValue - 1;
                for (int h = 0; h < 3; h++) pinnerHealth.ServerDamage(1f, pinner.transform.position, ally);
                yield return new WaitForSeconds(0.2f);
                bool allyFreed = !ldeb.Seized && !pinner.Seizing && ldeb.SeizesRescued >= 1;
                yield return new WaitForSeconds(1f);
                bool repin = pinner.ServerDebugPin(lhealth) && ldeb.PinnedDown;
                for (int m = 0; m < 60; m++) ldeb.ServerStruggle();
                bool aloneFreed = !ldeb.Seized;
                Log("pin freed by ally", $"pinned {pinned}, helpless {helpless}, held through 12 mashes {heldOnMash}, ally hits freed {allyFreed}, alone mash freed {aloneFreed} (repin {repin}, ally can free {ldeb.AllyCanFree})",
                    pinned && helpless && heldOnMash && allyFreed && repin && aloneFreed && llife.CanAct);
                if (!pinner.IsDead) pinnerHealth.ServerDamage(1e6f, pinner.transform.position);
            }
            else Log("pin freed by ally", "no brute", false);
        }

        private IEnumerator CheckThrowables()
        {
            EnemyBrain.ForceIsolated = null;
            EnemyBrain.SeizeInTests = false;

            EnemyBrain.ForceWits = 0f;
            var lprog2 = local.GetComponent<Progression.PlayerProgress>();
            ClearStrays(local.transform.position, 30f, null);
            urnTarget = dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 4f, false, true);
            var urn = dd.ServerDebugBreakable(Breakable.Kind.Urn, local.transform.position + local.transform.forward * 1.2f);
            yield return new WaitForSeconds(1.8f);
            if (urn != null && urnTarget != null)
            {
                var uh = urn.GetComponent<ThrowHandle>();
                var th = urnTarget.GetComponent<Health>();
                float before = th.Current.Value;
                uh.ServerDebugCarry(lprog2);
                yield return new WaitForSeconds(0.2f);
                ClearStrays(local.transform.position, 30f, urnTarget);
                string urnState = $"carried {uh.Carried} alive {urn != null && urn.IsSpawned}";
                uh.ServerThrow(th.Center - (local.transform.position + Vector3.up * 1.6f));
                urnState += $", flying {uh.Flying.Value}";
                bool urnStun = false;
                for (float w = 0f; w < 1.5f && urnTarget != null; w += 0.05f)
                {
                    yield return new WaitForSeconds(0.05f);
                    urnStun |= urnTarget != null && urnTarget.IsStunned;
                }
                bool urnBroke = urn == null || !urn.IsSpawned;
                float urnHurt = urnTarget != null ? before - th.Current.Value : before;
                urnState += $", landed {uh.LastLanding}, target at {(urnTarget != null ? urnTarget.transform.position.ToString("F1") : "gone")}, thrown from {local.transform.position:F1}";
                if (urnTarget != null && !urnTarget.IsDead) th.ServerDamage(1e6f, urnTarget.transform.position);
                ClearStrays(local.transform.position, 30f, null);
                int slicks = OilSlick.All.Count;
                var jar = dd.ServerDebugBreakable(Breakable.Kind.OilJar, local.transform.position + local.transform.forward * 1.2f);
                yield return new WaitForSeconds(0.3f);
                bool spilled = false;
                string jarState = jar == null ? "no jar" : "";
                if (jar != null)
                {
                    var jh = jar.GetComponent<ThrowHandle>();
                    jh.ServerDebugCarry(lprog2);
                    yield return new WaitForSeconds(0.2f);
                    jarState = $"carried {jh.Carried}{(jh.Carried ? "" : " (" + jh.DropWhy + ", kind " + jar.Type.Value + ")")}";
                    jh.ServerThrow(local.transform.forward + Vector3.up * 0.1f);
                    yield return new WaitForSeconds(1.5f);
                    spilled = OilSlick.All.Count > slicks;
                    jarState += $" landed {jh.LastLanding}, broke {jar == null || !jar.IsSpawned}, slicks {slicks} -> {OilSlick.All.Count}";
                }
                Log("throwables", $"{urnState}, urn broke {urnBroke}, hit for {urnHurt:F0}, stunned {urnStun}, oil jar spilled {spilled} ({jarState})", urnBroke && urnHurt > 0f && urnStun && spilled);
                foreach (var slick in OilSlick.All.ToArray()) if (slick != null && slick.IsSpawned) slick.NetworkObject.Despawn();
            }
            else Log("throwables", "spawn failed", false);
        }

        private IEnumerator CheckCombos()
        {
            foe = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(e => !(e is BossBrain) && !e.IsDead)
                .OrderBy(e => e.Recovering || e.IsStunned || e.Taunter != null ? 1 : 0).FirstOrDefault();
            if (foe != null)
            {
                var fh = foe.GetComponent<Health>();
                for (int w = 0; w < 20 && (foe.Recovering || foe.IsStunned); w++) yield return new WaitForSeconds(0.1f);
                float plain = Classes.Combos.ServerMultiplier(fh, progress);
                foe.ServerStun(2f);
                float exposed = Classes.Combos.ServerMultiplier(fh, progress);
                fh.ServerChill(3f);
                float shatter = Classes.Combos.TryShatter(fh);
                Log("combos", "plain x" + plain.ToString("F2") + ", stunned x" + exposed.ToString("F2") + ", shatter x" + shatter + ", chill left " + fh.Chilled.Value + ", credited " + progress.CombosTriggered.Value,
                    exposed > plain * 1.2f && shatter > 1.4f && !fh.Chilled.Value && progress.CombosTriggered.Value > 0);
            }
        }

        private IEnumerator CheckHeadshotHitboxes()
        {
            var heads = new System.Collections.Generic.List<string>();
            bool allOk = true;
            foreach (var kind in new[] { "skeleton", "brute", "wraith", "eye", "piper", "ghoul", "hexer" })
            {
                var e = DungeonDirector.Instance.ServerDebugSpawn(kind, local.transform.position + local.transform.forward * 7f + local.transform.right * 3f, false);
                if (e == null) continue;
                yield return new WaitForSeconds(0.15f);
                e.ServerStun(3f);
                var rig = e.GetComponentInChildren<Deepbound.Art.HumanoidRig>();
                var eh = e.GetComponent<Health>();
                if (rig == null || rig.Head == null) { e.NetworkObject.Despawn(); continue; }

                var rs = rig.Head.GetComponentsInChildren<Renderer>().Where(r => r.transform.parent == rig.Head).ToArray();
                var drawn = rs.Length > 0 ? rs.Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; }) : new Bounds(rig.Head.position, Vector3.one * 0.2f);
                var eye = drawn.center - e.transform.forward * -6f + Vector3.up * 0.3f;
                var zone = HitZones.Along(eh, eye, drawn.center + (drawn.center - eye).normalized * 0.5f, out _);
                var over = drawn.center + Vector3.up * (drawn.extents.y + 0.45f);
                var zoneOver = HitZones.Along(eh, eye, over + (over - eye).normalized * 0.5f, out _);
                bool ok = zone != HitZone.Body && zoneOver == HitZone.Body;
                allOk &= ok;
                heads.Add(kind + (ok ? " ok" : " " + zone + "/" + zoneOver));
                e.NetworkObject.Despawn();
            }
            Log("headshot hitboxes", string.Join(", ", heads), allOk && heads.Count >= 5);
        }

        private IEnumerator CheckEntling()
        {
            var me2 = local.GetComponent<FirstPersonMotor>();
            deb2 = local.GetComponent<PlayerDebuffs>();
            hp2 = local.GetComponent<Health>();

            foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                if (!e.IsDead && !(e is BossBrain) && Vector3.Distance(e.transform.position, local.transform.position) < 30f) e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position);
            yield return new WaitForSeconds(0.3f);
            var ent = DungeonDirector.Instance.ServerDebugSpawnEntling(local.transform.position + local.transform.forward * 5f);
            if (ent != null) { ent.ServerDebugPlace(local.transform.position + local.transform.forward * 1.6f); ent.ServerAggroNearest(); }
            bool held = false;
            for (float t = 0f; t < 9f && ent != null && !held; t += 0.2f) { hp2.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); held = deb2.Entangled; }
            bool cantMove = deb2.Rooted && deb2.SpeedMultiplier == 0f;
            if (ent != null) ent.GetComponent<Health>().ServerDamage(1e6f, ent.transform.position, local.NetworkObjectId);
            yield return new WaitForSeconds(0.4f);
            Log("entling", "held " + held + ", rooted " + cantMove + ", free after it died " + !deb2.Entangled +
                (held ? "" : " (target " + (ent != null && ent.CurrentTarget != null ? ent.CurrentTarget.name : "none") + ", dist " + (ent != null ? Vector3.Distance(ent.transform.position, local.transform.position).ToString("F1") : "-") +
                ", targetable " + PlayerLife.CanTarget(local.GetComponent<Health>()) + ")"), ent != null && held && cantMove && !deb2.Entangled);
        }

        private IEnumerator CheckMania()
        {
            deb2.ServerMania(1f);
            yield return new WaitForSeconds(0.2f);
            bool manic = deb2.Manic && !local.GetComponent<PlayerLife>().CanAct;

            bool psalter = local.GetComponent<PlayerProgress>().HasRelic(Relic.IronPsalter);
            deb2.ServerCleanse();
            Log("mania", (psalter ? "immune (Iron Psalter), " : "") + "manic " + manic + ", cleansed " + !deb2.Manic, (manic || psalter) && !deb2.Manic);
        }

        private IEnumerator CheckIronPsalter()
        {
            var pp2 = local.GetComponent<PlayerProgress>();

            if (!pp2.HasRelic(Relic.IronPsalter) && pp2.RelicCount >= Relics.MaxCarried) pp2.ServerDebugRemoveRelic(pp2.RelicAt(0));
            pp2.ServerAddRelic(Relic.IronPsalter);
            yield return new WaitForSeconds(4f);
            deb2.ServerMania(1f);
            yield return new WaitForSeconds(0.2f);
            Log("iron psalter", "maddened " + deb2.Manic, !deb2.Manic);
        }

        private void CheckFalloff()
        {
            Log("falloff", "at 30% " + Arrows.Falloff(9f, 30f).ToString("F2") + ", at 75% " + Arrows.Falloff(22.5f, 30f).ToString("F2") + ", at the end " + Arrows.Falloff(30f, 30f).ToString("F2"),
                Arrows.Falloff(9f, 30f) >= 0.999f && Arrows.Falloff(30f, 30f) <= Arrows.FalloffFloor + 0.001f && Arrows.Falloff(22.5f, 30f) < 1f);
        }

        private void CheckHealingDone()
        {
            var hp = local.GetComponent<PlayerProgress>();
            hh = local.GetComponent<Health>();
            int healedBefore = hp.HealingDone.Value;
            hh.Current.Value = Mathf.Max(1f, hh.Max.Value * 0.5f);
            hh.HealedBy(local.NetworkObjectId).ServerHeal(20f);
            int healedSelf = hp.HealingDone.Value;
            hh.ServerHeal(20f);
            Log("healing done", "credited " + healedBefore + " -> " + healedSelf + ", uncredited heal left it at " + hp.HealingDone.Value,
                healedSelf > healedBefore && hp.HealingDone.Value == healedSelf);
        }

        private void CheckPerfectDodge()
        {
            bool ready = Time.time < pp.PerfectStrikeUntil;
            var foeP = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 4f, false, calm: true);
            var fhp = foeP != null ? foeP.GetComponent<Health>() : null;
            float boosted = 0f, plain = 0f;
            if (fhp != null)
            {
                fhp.ServerSetMax(5000f, refill: true);
                float f0 = fhp.Current.Value; fhp.ServerDamage(20f, local.transform.position, local.NetworkObjectId); boosted = f0 - fhp.Current.Value;
                float f1 = fhp.Current.Value; fhp.ServerDamage(20f, local.transform.position, local.NetworkObjectId); plain = f1 - fhp.Current.Value;
                foeP.NetworkObject.Despawn();
            }

            int pd1 = pl.PerfectDodges;
            Log("perfect dodge", "dodged untouched " + untouched + ", perfect " + pd0 + " -> " + pd1 + ", counter ready " + ready + ", counter hit " + boosted.ToString("F1") + " vs next " + plain.ToString("F1"),
                untouched && pd1 == pd0 + 1 && ready && boosted > plain * 1.2f);
        }

        private void CheckDamageSheet()
        {
            var dl = Progression.DamageSheet.For(cp);
            float ratio = cp.AttackMultiplier / Progression.DamageSheet.StartMultiplier(cp);
            bool sheetOk = dl.Count >= 3 && dl.TrueForAll(l => l.Now > 0f && l.Start > 0f) && Mathf.Abs(dl[0].Now / dl[0].Start - ratio) < 0.01f;
            Log("damage sheet", cp.ClassId.Value + ": " + string.Join(", ", dl.ConvertAll(l => l.Name + " " + Mathf.RoundToInt(l.Now) + " (start " + Mathf.RoundToInt(l.Start) + ")")), sheetOk);
        }

        private IEnumerator CheckCounterKeptFromTicks()
        {
            if (net.IsServer && NetworkPlayer.Local != null && DungeonDirector.Instance != null)
            {
                var kme = NetworkPlayer.Local;
                var kp = kme.GetComponent<PlayerProgress>();
                var kfoe = DungeonDirector.Instance.ServerDebugSpawn("skeleton", kme.transform.position + kme.transform.forward * 5f, false, calm: true);
                bool kept = false, spent = false;
                if (kfoe != null)
                {
                    var kh = kfoe.GetComponent<Health>();
                    kh.ServerSetMax(5000f, refill: true);
                    yield return null;
                    kp.PerfectStrikeUntil = Time.time + 2f;
                    kh.Ticking().ServerDamage(3f, kh.transform.position, kme.NetworkObjectId);
                    kept = kp.PerfectStrikeUntil > Time.time;
                    kh.ServerDamage(3f, kme.transform.position, kme.NetworkObjectId);
                    spent = kp.PerfectStrikeUntil <= 0f;
                    if (kfoe.IsSpawned) kfoe.NetworkObject.Despawn();
                }
                Log("counter kept from ticks", "spawned " + (kfoe != null) + ", kept through a tick " + kept + ", spent by a blow " + spent, kept && spent);
            }
        }
    }
}
