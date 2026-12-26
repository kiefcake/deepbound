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
        private void CheckDeathRecap()
        {
            bool recapSeen = false;
            PlayerLife.DownedRecap += (killer, lines) => { if (recapSeen) return; recapSeen = true; Log("death recap", "downed by " + killer + " | " + lines.Replace("\n", "; ").Replace("\t", " "), !string.IsNullOrEmpty(killer)); };
        }

        private void CheckPartyNumbers()
        {
            Log("party numbers", "hit x" + Difficulty.Damage(1) + " / " + Difficulty.Damage(2) + " / " + Difficulty.Damage(4) + ", boss x" + Difficulty.BossHealth(1) + " / " + Difficulty.BossHealth(2) + " / " + Difficulty.BossHealth(4) + ", crowd x" + Difficulty.SpawnCount(1) + " / " + Difficulty.SpawnCount(4),
                Mathf.Approximately(Difficulty.Damage(1), 1f) && Mathf.Abs(Difficulty.Damage(2) - 1.3f) < 0.001f && Mathf.Abs(Difficulty.Damage(4) - 1.9f) < 0.001f
                && Mathf.Abs(Difficulty.Damage(2, true) - 1.22f) < 0.001f && Mathf.Abs(Difficulty.Damage(4, true) - 1.66f) < 0.001f
                && Mathf.Abs(Difficulty.Crush(1, 1) - Difficulty.CrushBase * Difficulty.DepthDamage(1)) < 0.01f
                && Mathf.Approximately(Difficulty.BossDepth(1, 9), 1f) && Mathf.Abs(Difficulty.BossDepth(4, 9) - 2.62f) < 0.001f && Mathf.Approximately(Difficulty.BossDepth(4, 0), 1f)
                && Mathf.Approximately(Difficulty.BossHealth(1), Difficulty.BossToughness) && Difficulty.BossHealth(4) > Difficulty.BossHealth(2) && Difficulty.BossHealth(2) > Difficulty.BossHealth(1)
                && Difficulty.EnemyHealth(4) > Difficulty.EnemyHealth(1) && Difficulty.SpawnCount(4) > Difficulty.SpawnCount(1));
        }

        private IEnumerator CheckRole()
        {
            float waitUntil = Time.time + 180f;
            while ((DungeonDirector.Layout == null || NetworkPlayer.Local == null) && Time.time < waitUntil) yield return null;
            yield return new WaitForSeconds(2f);

            layout = DungeonDirector.Layout;
            Log("role", net.IsHost ? "host" : net.IsClient ? "client" : "none", net.IsHost || net.IsConnectedClient);
        }

        private void CheckBalanceReport()
        {
            var rows = BalanceReport.Compute(DungeonDirector.Instance.AllEnemyPrefabs());
            Debug.Log(BalanceReport.Format(rows));
            Log("balance report", rows.Count + " rows, " + rows.Count(r => r.Flag != null) + " flagged", rows.Count > 0);
        }

        private void CheckDungeon()
        {
            Log("dungeon", layout != null ? layout.Rooms.Count + " rooms, depth " + layout.Depth : "missing", layout != null);
        }

        private void CheckEnemies()
        {
            int enemies = Health.All.Count(h => h != null && h.Team == Team.Enemies);
            Log("enemies", enemies.ToString(), enemies > 0);
        }

        private void CheckPlayers()
        {
            Log("players", PlayerLife.All.Count.ToString(), PlayerLife.All.Count > 0);
        }

        private void CheckVoiceCodec()
        {
            float snr = VoiceCodec.RoundTripSnr();
            Log("voice codec", "round trip SNR " + snr.ToString("F1") + " dB", snr > 15f);
        }

        private void CheckLocalPlayer()
        {
            if (!net.IsServer && NetworkPlayer.Local != null)
            {
                var tone = new float[VoiceCodec.SampleRate * 6 / 5];
                for (int i = 0; i < tone.Length; i++) tone[i] = 0.25f * Mathf.Sin(i * 2f * Mathf.PI * 330f / VoiceCodec.SampleRate);
                NetworkPlayer.Local.GetComponent<PlayerVoice>().DebugInject(tone);
            }

            local = NetworkPlayer.Local;
            if (local != null && layout != null)
            {
                var room = layout.RoomAt(local.transform.position);
                Log("local player", local.transform.position.ToString("F1") + " in " + (room != null ? room.Kind.ToString() : "no room"),
                    room != null && local.transform.position.y > -1f);
            }
            else
            {
                Log("local player", "missing", false);
            }
        }

        // A slow client is still leaving camp, far above the floor, when the host's checks begin.
        private IEnumerator WaitForPartyOnFloor()
        {
            const float limit = 40f;
            float from = Time.realtimeSinceStartup;
            bool below = false;
            while (!below && Time.realtimeSinceStartup - from < limit)
            {
                below = PlayerLife.All.All(pl => pl == null || OnMesh(pl.transform.position, 1.5f, out _));
                if (!below) yield return null;
            }
            Log("party on the floor", PlayerLife.All.Count + " players, waited " + (Time.realtimeSinceStartup - from).ToString("F1") + " s", below);
        }

        private IEnumerator CheckPingRoundTrip()
        {
            local.GetComponent<PlayerPings>().PingSpot(local.transform.position + local.transform.forward * 5f);
            yield return new WaitForSeconds(0.5f);
            Log("ping round trip", "own ping visible: " + PlayerPings.Active.ContainsKey(local.NetworkObjectId), PlayerPings.Active.ContainsKey(local.NetworkObjectId));
        }

        private IEnumerator CheckPingWheel()
        {
            local.GetComponent<PlayerPings>().PingKind(PlayerPings.Kind.Danger, local.transform.position + local.transform.forward * 6f);
            yield return new WaitForSeconds(0.5f);
            bool danger = PlayerPings.Active.TryGetValue(local.NetworkObjectId, out var dp) && dp.Kind == PlayerPings.Kind.Danger;
            local.GetComponent<PlayerPings>().PingKind(PlayerPings.Kind.Help, local.transform.position);
            yield return new WaitForSeconds(0.5f);
            bool help = PlayerPings.Active.TryGetValue(local.NetworkObjectId, out var hp2) && hp2.Kind == PlayerPings.Kind.Help && hp2.Follow == local.transform;
            Log("ping wheel", "danger " + danger + ", help pinned to self " + help, danger && help);
        }

        private IEnumerator CheckFinalPhase()
        {
            local.ChatRpc("smoke chat from the client");
            var myLife = local.GetComponent<PlayerLife>();
            bool wasSoul = false;
            // Leaving is cued by the soul skull return; the limit only covers a host that never gets there.
            float leaveBy = Time.time + seconds * 8f;
            while (Time.time < leaveBy && !(wasSoul && !myLife.Soul.Value && !myLife.Downed.Value))
            {
                wasSoul |= myLife.Soul.Value;
                yield return null;
            }
            yield return new WaitForSeconds(1f);
            Log("final phase", DungeonDirector.Instance != null ? DungeonDirector.Instance.Phase.Value.ToString() : "no director", true);
        }

        private IEnumerator CheckChat()
        {
            for (int k = 0; k < 200 && !UI.ChatBox.Heard("smoke chat from the client"); k++) yield return new WaitForSeconds(0.1f);
            Log("chat", "heard the client: " + UI.ChatBox.Heard("smoke chat from the client") + " (last: " + UI.ChatBox.Last + ")", UI.ChatBox.Heard("smoke chat from the client"));
        }

        private IEnumerator CheckSharedGold()
        {
            var mate = PlayerLife.All.FirstOrDefault(pl => pl != null && pl.gameObject != local.gameObject);
            if (mate != null)
            {
                var myP = local.GetComponent<PlayerProgress>();
                var mateP = mate.GetComponent<PlayerProgress>();
                int mineBefore = myP.Gold.Value, mateBefore = mateP.Gold.Value;
                DungeonDirector.Instance.ServerDropLoot(local.transform.position + Vector3.up * 0.3f, LootKind.Gold, 40);
                for (int k = 0; k < 20 && myP.Gold.Value == mineBefore; k++) yield return new WaitForSeconds(0.1f);
                int gotMine = myP.Gold.Value - mineBefore, gotMate = mateP.Gold.Value - mateBefore;
                Log("shared gold", "picked up 40 (x gold bonus): me +" + gotMine + ", ally +" + gotMate + " (rule " + (DungeonDirector.ShareLoot ? "shared" : "finders keepers") + ")",
                    gotMate > 0 && Mathf.Abs(gotMine - gotMate) <= 1);
                int mateBag = mateP.BagCount;
                myP.ServerStow(new GearItem(GearId.HuntersTooth, 0, 0));
                myP.BagGiftRpc(myP.BagCount - 1);
                yield return new WaitForSeconds(0.3f);
                myP.ServerAddGold(100);
                int beforeGive = mateP.Gold.Value;
                myP.GiveGoldRpc(mate.NetworkObjectId, 25);
                yield return new WaitForSeconds(0.3f);
                Log("gifts", "ally's pack " + mateBag + " -> " + mateP.BagCount + ", gave 25 gold: ally " + beforeGive + " -> " + mateP.Gold.Value,
                    mateP.BagCount == mateBag + 1 && mateP.Gold.Value == beforeGive + 25);
            }
        }

        private IEnumerator CheckVoiceRoundTrip()
        {
            var remoteVoice = PlayerLife.All.Where(pl => pl != null && pl.gameObject != local.gameObject).Select(pl => pl.GetComponent<PlayerVoice>()).FirstOrDefault();
            if (remoteVoice != null)
            {
                for (float t = 0f; t < 12f && remoteVoice.ServerFramesFrom < 10; t += 0.2f) yield return new WaitForSeconds(0.2f);
                yield return new WaitForSeconds(0.3f);
                Log("voice round trip", "host got " + remoteVoice.ServerFramesFrom + " frames from the client, played " + remoteVoice.FramesHeard +
                    " (distance " + Vector3.Distance(local.transform.position, remoteVoice.transform.position).ToString("F0") + " m)", remoteVoice.ServerFramesFrom >= 10);
            }
        }

        private IEnumerator CheckSheltered()
        {
            fm = local.GetComponent<FirstPersonMotor>();

            var behind = PlayerLife.All.FirstOrDefault(pl => pl != null && pl.gameObject != local.gameObject);
            if (behind != null)
            {
                var hp0 = local.GetComponent<PlayerProgress>();
                var classBefore = hp0.ClassId.Value;
                hp0.ClassId.Value = Classes.ClassId.Knight;
                var kk = local.GetComponent<KnightKit>();
                kk.DebugHoldBlock = true;
                yield return new WaitForSeconds(0.2f);
                var front = local.transform.position + local.transform.forward * 5f;
                var rear = local.transform.position - local.transform.forward * 5f;
                var spotBehind = local.transform.position - local.transform.forward * 1.5f;

                var was = behind.transform.position;
                behind.transform.position = spotBehind;
                bool fromFront = KnightKit.ShelterFor(behind, front), fromRear = KnightKit.ShelterFor(behind, rear);
                behind.transform.position = was;
                kk.DebugHoldBlock = false;
                hp0.ClassId.Value = classBefore;
                Log("sheltered", "blow from the front sheltered " + fromFront + ", from behind " + fromRear, fromFront && !fromRear);
            }
        }

        private IEnumerator CheckDragTheDowned()
        {
            var dragged = PlayerLife.All.FirstOrDefault(pl => pl != null && pl.gameObject != local.gameObject);
            if (dragged != null)
            {
                var hostLife = local.GetComponent<PlayerLife>();
                fm.Teleport(dragged.transform.position + Vector3.right * 1.2f + Vector3.up * 0.1f, local.transform.rotation);
                yield return new WaitForSeconds(0.2f);
                dragged.Health.ServerDamage(1e6f, dragged.transform.position + Vector3.forward);
                yield return new WaitForSeconds(0.4f);
                float speedBefore = local.GetComponent<PlayerProgress>().SpeedMultiplier;
                dragged.DragRpc(local.NetworkObject);
                yield return new WaitForSeconds(0.3f);
                bool holding = dragged.BeingDragged && !hostLife.CanAct && local.GetComponent<PlayerProgress>().SpeedMultiplier < speedBefore;
                var startAt = dragged.transform.position;

                var away = local.transform.position - startAt;
                away.y = 0f;
                away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.right;
                for (int st = 0; st < 8; st++)
                {
                    fm.Teleport(local.transform.position + away * 0.5f, Quaternion.LookRotation(away));
                    yield return new WaitForSeconds(0.25f);
                }
                yield return new WaitForSeconds(0.5f);
                float moved = Vector3.Distance(dragged.transform.position, startAt);
                dragged.DragRpc(local.NetworkObject);
                yield return new WaitForSeconds(0.3f);
                Log("drag the downed", "held " + holding + ", body moved " + moved.ToString("F1") + " m, let go " + !dragged.BeingDragged, holding && moved > 2f && !dragged.BeingDragged);
                dragged.ServerRevive(1f);
                yield return new WaitForSeconds(0.3f);

                {
                    var giver = local.GetComponent<GiveWheel>();
                    var myProg = local.GetComponent<PlayerProgress>();
                    var theirProg = dragged.GetComponent<PlayerProgress>();
                    var myPouch = local.GetComponent<Flasks>();
                    var theirPouch = dragged.GetComponent<Flasks>();
                    local.GetComponent<FirstPersonMotor>().Teleport(dragged.transform.position + Vector3.right * 1.5f + Vector3.up * 0.1f, local.transform.rotation);
                    yield return null;
                    myProg.Gold.Value += 60;
                    myPouch.ServerAdd(Flasks.Kind.Health, 1);
                    while (theirPouch.Count(Flasks.Kind.Health) >= Flasks.Max) theirPouch.ServerTakeOne(Flasks.Kind.Health);
                    int g0 = theirProg.Gold.Value, h0 = theirPouch.Count(Flasks.Kind.Health), mine0 = myPouch.Count(Flasks.Kind.Health);
                    bool gaveGold = giver.ServerGive(dragged.NetworkObjectId, GiveWheel.Gift.Gold);
                    bool gavePotion = giver.ServerGive(dragged.NetworkObjectId, GiveWheel.Gift.Health);
                    yield return new WaitForSeconds(0.2f);
                    bool ok = gaveGold && gavePotion && theirProg.Gold.Value == g0 + GiveWheel.GoldStep && theirPouch.Count(Flasks.Kind.Health) == h0 + 1 && myPouch.Count(Flasks.Kind.Health) == mine0 - 1;
                    Log("give wheel", "gold +" + (theirProg.Gold.Value - g0) + ", potion " + h0 + " -> " + theirPouch.Count(Flasks.Kind.Health) + ", giver " + mine0 + " -> " + myPouch.Count(Flasks.Kind.Health), ok);
                }

                {
                    var poker = DungeonDirector.Instance.ServerDebugSpawnPoker(local.transform.position + Vector3.forward * 30f + Vector3.down * 20f);
                    var hostP = local.GetComponent<PlayerProgress>();
                    var mateP = dragged.GetComponent<PlayerProgress>();
                    if (poker == null) Log("skull poker", "no table at camp", false);
                    else
                    {
                        PokerDiceTable.DebugNoDistance = true;
                        hostP.Gold.Value += 200; mateP.Gold.Value += 200;
                        bool sat = poker.ServerSit(hostP) & poker.ServerSit(mateP);
                        int hs = poker.SeatOfClient(local.OwnerClientId), ms = poker.SeatOfClient(dragged.OwnerClientId);
                        int total0 = hostP.Gold.Value + mateP.Gold.Value;
                        bool dealt = poker.ServerDeal(hs, 25);
                        int pot1 = poker.State.Value.Pot;
                        poker.ServerReroll(hs, 31);
                        poker.ServerReroll(ms, 0b00111);
                        var st = poker.State.Value;
                        bool betting = st.Phase == (byte)PokerDiceTable.Phase.Betting;
                        int first = st.Turn, second = first == hs ? ms : hs;
                        poker.ServerAct(first, PokerDiceTable.Act.Bet);
                        poker.ServerAct(second, PokerDiceTable.Act.Call);
                        st = poker.State.Value;
                        int hostScore = PokerDiceTable.Score(PokerDiceTable.Hand(st, hs)), mateScore = PokerDiceTable.Score(PokerDiceTable.Hand(st, ms));
                        int expectWin = hostScore > mateScore ? 1 << hs : mateScore > hostScore ? 1 << ms : (1 << hs) | (1 << ms);
                        bool settled = st.Phase == (byte)PokerDiceTable.Phase.Showdown && st.Pot == 100 && st.WinMask == expectWin && hostP.Gold.Value + mateP.Gold.Value == total0;

                        bool ranks = PokerDiceTable.Score(new[] { 2, 2, 2, 2, 2 }) > PokerDiceTable.Score(new[] { 6, 6, 6, 6, 5 })
                            && PokerDiceTable.Score(new[] { 3, 3, 3, 5, 5 }) > PokerDiceTable.Score(new[] { 2, 3, 4, 5, 6 })
                            && PokerDiceTable.Score(new[] { 2, 3, 4, 5, 6 }) > PokerDiceTable.Score(new[] { 1, 2, 3, 4, 5 })
                            && PokerDiceTable.Score(new[] { 1, 2, 3, 4, 5 }) > PokerDiceTable.Score(new[] { 6, 6, 6, 1, 2 })
                            && PokerDiceTable.Score(new[] { 4, 4, 2, 2, 6 }) > PokerDiceTable.Score(new[] { 4, 4, 2, 2, 5 })
                            && PokerDiceTable.Score(new[] { 1, 2, 3, 4, 6 }) / 1000000 == 0;

                        poker.ServerDeal(hs, 10);
                        poker.ServerReroll(hs, 31); poker.ServerReroll(ms, 31);
                        st = poker.State.Value;
                        int t1 = st.Turn, t2 = t1 == hs ? ms : hs;
                        poker.ServerAct(t1, PokerDiceTable.Act.Bet);
                        poker.ServerAct(t2, PokerDiceTable.Act.Fold);
                        st = poker.State.Value;
                        bool foldWin = st.Phase == (byte)PokerDiceTable.Phase.Showdown && st.WinMask == (1 << t1) && st.InMask == 0;

                        poker.ServerLeave(dragged.OwnerClientId);
                        poker.ServerLeave(local.OwnerClientId);
                        bool empty = poker.SeatOfClient(local.OwnerClientId) < 0 && poker.SeatOfClient(dragged.OwnerClientId) < 0;
                        poker.NetworkObject.Despawn();
                        PokerDiceTable.DebugNoDistance = false;
                        Log("skull poker", "sat " + sat + ", dealt " + dealt + " pot " + pot1 + ", betting " + betting + ", showdown pot " + st.Pot + " settled " + settled + ", ranks " + ranks + ", fold wins unseen " + foldWin + ", stools empty " + empty,
                            sat && dealt && pot1 == 50 && betting && settled && ranks && foldWin && empty);
                    }
                }
            }
        }

        private IEnumerator CheckPartyRescale()
        {
            var tmate = PlayerLife.All.FirstOrDefault(pl => pl != null && pl.gameObject != local.gameObject && !pl.Downed.Value);
            if (tmate != null)
            {
                var tw_hostLife = local.GetComponent<PlayerLife>();
                var hostProg = local.GetComponent<PlayerProgress>();
                var mateProg = tmate.GetComponent<PlayerProgress>();
                var mateTeam = tmate.GetComponent<Teamwork>();
                var hostTeam = local.GetComponent<Teamwork>();

                var tw_side = local.transform.position - tmate.transform.position;
                tw_side.y = 0f;
                tw_side = tw_side.sqrMagnitude > 0.01f ? tw_side.normalized : Vector3.right;
                fm.Teleport(tmate.transform.position + tw_side * 6f + Vector3.up * 0.1f, Quaternion.LookRotation(-tw_side));
                yield return new WaitForSeconds(0.3f);
                var tw_mid = (local.transform.position + tmate.transform.position) / 2f;
                var tw_foe = DungeonDirector.Instance.ServerDebugSpawn("skeleton", tw_mid, false);
                yield return new WaitForSeconds(0.3f);
                float tw_pinc = 0f, tw_sameSide = 0f;
                int assistsBefore = mateTeam != null ? mateTeam.ServerAssists : 0;
                bool tw_assisted = false;
                if (tw_foe != null)
                {
                    var rsH = tw_foe.GetComponent<Health>();
                    rsH.ServerSetFraction(0.6f);
                    float max2 = rsH.Max.Value;
                    tw_foe.ServerRescaleParty(1);
                    float max1 = rsH.Max.Value, frac1 = rsH.Fraction;
                    tw_foe.ServerRescaleParty(2);
                    float want = Difficulty.EnemyHealth(1) / Difficulty.EnemyHealth(2);
                    Log("party rescale", "max " + max2.ToString("F0") + " -> " + max1.ToString("F0") + " (x" + (max1 / max2).ToString("F2") + ", want x" + want.ToString("F2") + "), fraction kept " + frac1.ToString("F2") + ", back " + rsH.Max.Value.ToString("F0"),
                        Mathf.Abs(max1 / max2 - want) < 0.02f && Mathf.Abs(frac1 - 0.6f) < 0.02f && Mathf.Abs(rsH.Max.Value - max2) < 1f);
                    rsH.ServerSetFraction(1f);
                    var tw_fh = tw_foe.GetComponent<Health>();

                    var fpos = tw_foe.transform.position;
                    var away = fpos - tmate.transform.position;
                    away.y = 0f;
                    away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.right;
                    fm.Teleport(fpos + away * 2f + Vector3.up * 0.1f, Quaternion.LookRotation(-away));
                    yield return new WaitForSeconds(0.1f);
                    Teamwork.ServerPincer(tw_fh, mateProg);
                    tw_pinc = Teamwork.ServerPincer(tw_fh, hostProg);

                    var tw_foe2 = DungeonDirector.Instance.ServerDebugSpawn("skeleton", tmate.transform.position - tw_side * 2f, false);
                    yield return new WaitForSeconds(0.3f);
                    if (tw_foe2 != null)
                    {
                        var tw_f2 = tw_foe2.GetComponent<Health>();

                        fm.Teleport(tmate.transform.position + Vector3.Cross(Vector3.up, tw_side) * 0.8f + Vector3.up * 0.1f, local.transform.rotation);
                        yield return new WaitForSeconds(0.1f);
                        Teamwork.ServerPincer(tw_f2, mateProg);
                        tw_sameSide = Teamwork.ServerPincer(tw_f2, hostProg);
                        tw_f2.ServerDamage(1e6f, tw_f2.transform.position, local.NetworkObjectId);
                    }
                    tw_fh.ServerDamage(1e6f, tw_fh.transform.position, local.NetworkObjectId);
                    yield return new WaitForSeconds(0.3f);
                    tw_assisted = mateTeam != null && mateTeam.ServerAssists > assistsBefore;
                }
                Log("pincer and assist", "opposite sides x" + tw_pinc.ToString("F2") + ", same side x" + tw_sameSide.ToString("F2") + ", assist credited " + tw_assisted,
                    Mathf.Approximately(tw_pinc, Teamwork.PincerMultiplier) && Mathf.Approximately(tw_sameSide, 1f) && tw_assisted);

                fm.Teleport(tmate.transform.position + tw_side * 1.2f + Vector3.up * 0.1f, local.transform.rotation);
                yield return new WaitForSeconds(0.2f);
                int clutchesBefore = hostTeam.ServerClutches;
                tmate.Health.ServerDamage(1e6f, tmate.transform.position + Vector3.forward);
                yield return new WaitForSeconds(0.4f);
                bool tw_stand = Teamwork.InLastStand(tw_hostLife);
                float tw_taken = 100f;
                foreach (var mod in local.GetComponent<Health>().IncomingModifiers) tw_taken = mod(tw_taken, local.transform.position + Vector3.forward * 30f);
                for (int i = 0; i < 40 && tmate.Downed.Value; i++)
                {
                    tmate.ReviveHoldRpc(local.NetworkObject);
                    yield return new WaitForSeconds(0.1f);
                }
                yield return new WaitForSeconds(0.3f);
                Debug.Log("[Smoke] clutch: revive gap " + Vector3.Distance(local.transform.position, tmate.transform.position).ToString("F1") + " m, progress " + tmate.ReviveProgress.Value.ToString("F2") + ", downed " + tmate.Downed.Value);
                bool tw_clutched = hostTeam.ServerClutches > clutchesBefore && !tmate.Downed.Value && local.GetComponent<Emotes>().Brothers;
                Log("last stand and clutch", "last stand " + tw_stand + " (100 taken -> " + tw_taken.ToString("F0") + "), clutch " + tw_clutched + ", after it " + Teamwork.InLastStand(tw_hostLife),
                    tw_stand && tw_taken < 100f && tw_clutched && !Teamwork.InLastStand(tw_hostLife));
                if (tmate.Downed.Value) tmate.ServerRevive(1f);
                yield return new WaitForSeconds(0.3f);

                {
                    int ll0 = Player.Ultimates.ServerLastLight(tmate.transform.position, 5f);
                    tmate.ServerDebugInvulnerable(0f);
                    tmate.Health.ServerDamage(1e6f, tmate.transform.position + Vector3.forward);
                    yield return new WaitForSeconds(0.3f);
                    bool llDown = tmate.Downed.Value;
                    int llNone = Player.Ultimates.ServerLastLight(tmate.transform.position, 5f);
                    hostProg.ServerAddRelic(Relic.ConvergentStar);
                    hostProg.ServerAddRelic(Relic.RallyingBell);
                    int llRose = Player.Ultimates.ServerLastLight(tmate.transform.position, 5f);
                    yield return new WaitForSeconds(0.2f);
                    bool llUp = !tmate.Downed.Value;
                    hostProg.ServerRemoveRelic(Relic.ConvergentStar);
                    hostProg.ServerRemoveRelic(Relic.RallyingBell);
                    if (tmate.Downed.Value) tmate.ServerRevive(1f);
                    Log("last light", "downed " + llDown + ", without the pair " + llNone + ", with it " + llRose + " rose, up " + llUp,
                        ll0 == 0 && llDown && llNone == 0 && llRose == 1 && llUp);
                    tmate.Health.ServerSetFraction(1f);
                    yield return new WaitForSeconds(0.2f);
                }

                {
                    var dh = local.GetComponent<Health>();
                    var mh = tmate.Health;
                    fm.Teleport(tmate.transform.position + tw_side * 1.2f + Vector3.up * 0.1f, local.transform.rotation);
                    yield return new WaitForSeconds(0.2f);
                    dh.ServerSetFraction(1f); mh.ServerSetFraction(1f); dh.Shield.Value = 0f; mh.Shield.Value = 0f;
                    float d0 = dh.Current.Value, m0 = mh.Current.Value;
                    int sharedBy = BossBrain.ServerResolveDoom(tmate.transform.position, 60f, ulong.MaxValue);
                    float dLost = d0 - dh.Current.Value, mLost = m0 - mh.Current.Value;
                    yield return new WaitForSeconds(0.2f);
                    mh.ServerSetFraction(1f); mh.Shield.Value = 0f;
                    fm.Teleport(tmate.transform.position + tw_side * 8f + Vector3.up * 0.1f, local.transform.rotation);
                    yield return new WaitForSeconds(0.2f);
                    m0 = mh.Current.Value;
                    float d1 = dh.Current.Value;
                    int aloneBy = BossBrain.ServerResolveDoom(tmate.transform.position, 60f, ulong.MaxValue);
                    float aloneLost = m0 - mh.Current.Value;
                    bool hostSpared = Mathf.Approximately(d1, dh.Current.Value);
                    Log("shared doom", "shared by " + sharedBy + " (host -" + dLost.ToString("F0") + ", client -" + mLost.ToString("F0") + "), alone by " + aloneBy + " (-" + aloneLost.ToString("F0") + "), host spared " + hostSpared,
                        sharedBy == 2 && aloneBy == 1 && dLost > 0f && mLost > 0f && aloneLost > mLost * 1.5f && hostSpared);
                    dh.ServerSetFraction(1f); mh.ServerSetFraction(1f);

                    if (!Application.isBatchMode)
                    {
                        var look = Art.ViewCamera.Current != null ? Art.ViewCamera.Current.transform.forward : local.transform.forward;
                        look.y = 0f; look = look.sqrMagnitude > 0.01f ? look.normalized : Vector3.forward;
                        var across = Vector3.Cross(Vector3.up, look);
                        var eye = local.transform.position;
                        var t1 = DungeonDirector.Instance.ServerDebugSpawn("skeleton", eye + look * 4.5f + across * 1.6f, false);
                        var t2 = DungeonDirector.Instance.ServerDebugSpawn("skeleton", eye + look * 4.5f - across * 1.6f, false);
                        Debug.Log("[Smoke] coop shot: twins at " + (t1 != null ? Vector3.Distance(eye, t1.transform.position).ToString("F1") : "-") + " / " + (t2 != null ? Vector3.Distance(eye, t2.transform.position).ToString("F1") : "-") + " m");
                        if (t1 != null && t2 != null)
                        {
                            t1.ServerStun(10f); t2.ServerStun(10f);
                            EnemyBrain.ServerBind(t1, t2);

                            var ag1 = t1.GetComponent<UnityEngine.AI.NavMeshAgent>();
                            var ag2 = t2.GetComponent<UnityEngine.AI.NavMeshAgent>();
                            var spot1 = eye + look * 5f + across * 1.6f;
                            var spot2 = eye + look * 5f - across * 1.6f;
                            if (ag1 != null && ag1.enabled) ag1.Warp(spot1); else t1.transform.position = spot1;
                            if (ag2 != null && ag2.enabled) ag2.Warp(spot2); else t2.transform.position = spot2;
                            yield return new WaitForSeconds(2.5f);
                            Art.DoomMark.Attach(t1.transform, BossBrain.DoomRadius, 3f, BossBrain.DoomColor);
                            yield return new WaitForSeconds(1.6f);
                            var shotCam = Art.ViewCamera.Current;
                            if (shotCam != null)
                            {
                                var cf = shotCam.transform.forward; cf.y = 0f; cf = cf.sqrMagnitude > 0.01f ? cf.normalized : Vector3.forward;
                                var cr = Vector3.Cross(Vector3.up, cf);
                                var floor = new Vector3(shotCam.transform.position.x, local.transform.position.y, shotCam.transform.position.z);
                                if (ag1 != null && ag1.enabled) ag1.Warp(floor + cf * 5f + cr * 1.6f); else t1.transform.position = floor + cf * 5f + cr * 1.6f;
                                if (ag2 != null && ag2.enabled) ag2.Warp(floor + cf * 5f - cr * 1.6f); else t2.transform.position = floor + cf * 5f - cr * 1.6f;
                                yield return new WaitForSeconds(0.3f);
                            }
                            if (shotCam != null)
                                Debug.Log("[Smoke] coop shot: twin 1 alive " + t1.GetComponent<Health>().IsAlive + " at view " + shotCam.WorldToViewportPoint(t1.transform.position + Vector3.up) +
                                    ", twin 2 alive " + t2.GetComponent<Health>().IsAlive + " at view " + shotCam.WorldToViewportPoint(t2.transform.position + Vector3.up) + ", cam " + shotCam.transform.position + " host " + local.transform.position);
                            yield return new WaitForEndOfFrame();
                            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath, "..", "coop.png"));
                            yield return new WaitForSeconds(0.3f);
                            t1.GetComponent<Health>().ServerDamage(1e6f, t1.transform.position);
                            t2.GetComponent<Health>().ServerDamage(1e6f, t2.transform.position);
                        }
                    }
                }

                var grudgeFoe = DungeonDirector.Instance.ServerDebugSpawn("skeleton", tmate.transform.position + Vector3.forward * 2f, false);
                yield return new WaitForSeconds(0.3f);
                bool avenged = false, marked = false;
                if (grudgeFoe != null)
                {
                    int before = Teamwork.ServerAvenged;
                    var gh = grudgeFoe.GetComponent<Health>();
                    tmate.Health.ServerDamage(1e6f, grudgeFoe.transform.position, grudgeFoe.NetworkObjectId);
                    yield return new WaitForSeconds(0.3f);
                    marked = gh.Marked.Value;
                    gh.ServerDamage(1e6f, gh.transform.position, local.NetworkObjectId);
                    yield return new WaitForSeconds(0.3f);
                    avenged = Teamwork.ServerAvenged > before;
                }
                Log("vengeance", "downed by a skeleton: marked " + marked + ", avenged " + avenged, marked && avenged);
                if (tmate.Downed.Value) tmate.ServerRevive(1f);
                yield return new WaitForSeconds(0.3f);

                Teamwork.ServerFloorStarted();
                var honourFoe = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 3f, false);
                yield return new WaitForSeconds(0.3f);
                if (honourFoe != null) honourFoe.GetComponent<Health>().ServerDamage(1e6f, honourFoe.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(0.3f);
                var honours = Teamwork.ServerFloorHonours();
                Log("floor honours", string.Join(" | ", honours), honours.Exists(l => l.StartsWith("BUTCHER: " + local.name)));

                local.GetComponent<Health>().ServerDamage(1e6f, local.transform.position + Vector3.forward);
                yield return new WaitForSeconds(0.4f);
                Teamwork.DebugWatch(tmate);
                yield return null;
                yield return null;
                var watchCam = Art.ViewCamera.Current;
                if (!Application.isBatchMode)
                {
                    yield return new WaitForSeconds(0.6f);
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath, "..", "spectate.png"));
                    yield return null;
                }
                float gap = watchCam != null ? Vector3.Distance(Teamwork.LastWatchCamera, tmate.transform.position + Vector3.up * 1.7f) : 99f;
                bool hostDown = local.GetComponent<PlayerLife>().Downed.Value;
                local.GetComponent<PlayerLife>().ServerRevive(1f);
                yield return new WaitForSeconds(0.3f);
                Log("spectate while down", "host down " + hostDown + ", camera " + gap.ToString("F1") + " m from the ally's head, released " + (Teamwork.Watching == null),
                    hostDown && gap < 4f && Teamwork.Watching == null);
            }
        }

        private void CheckJoinAddressParsing()
        {
            bool a1 = NetworkLauncher.ParseAddress(" 203.0.113.7:7790 ", out var ip1, out var p1, out _);
            bool a2 = NetworkLauncher.ParseAddress("http://192.168.1.20/", out var ip2, out var p2, out _);
            bool a3 = NetworkLauncher.ParseAddress("localhost", out var ip3, out _, out _);
            bool a4 = !NetworkLauncher.ParseAddress("1.2.3.4:99999", out _, out _, out var why4);
            Log("join address parsing", ip1 + ":" + p1 + ", " + ip2 + ":" + p2 + ", localhost -> " + ip3 + ", bad port says '" + why4 + "', build " + NetworkLauncher.BuildId,
                a1 && ip1 == "203.0.113.7" && p1 == 7790 && a2 && ip2 == "192.168.1.20" && p2 == 7777 && a3 && ip3 == "127.0.0.1" && a4);
        }

        private IEnumerator CheckUnstuck()
        {
            if (DungeonDirector.Instance.Phase.Value == RunPhase.Wiped) DungeonDirector.Instance.ServerDebugHoldPhase(false);

            bool un1 = local.ServerUnstuck(), un2 = local.ServerUnstuck();
            yield return null; yield return null;
            Log("unstuck", "first " + un1 + ", again at once " + un2 + " (cooldown)", un1 && !un2);
        }

        private void CheckCoopLootShare()
        {
            float k4 = Difficulty.KillLootShare(4), perPlayer = Difficulty.SpawnCount(4) / Difficulty.SpawnCount(1) * k4 / 4f;
            Log("coop loot share", "kill rolls x" + k4.ToString("F2") + " for 4, each player's kill income x" + perPlayer.ToString("F2") + " of solo; chests x" + Difficulty.FixedLootShare(4),
                Mathf.Abs(perPlayer - 1f) < 0.01f && Difficulty.KillLootShare(1) == 1f && Difficulty.FixedLootShare(4) == 4f);
        }

        private IEnumerator CheckFinalPhase2()
        {
            yield return new WaitForSeconds(2f);
            Log("final phase", DungeonDirector.Instance != null ? DungeonDirector.Instance.Phase.Value.ToString() : "no director", true);
        }
    }
}
