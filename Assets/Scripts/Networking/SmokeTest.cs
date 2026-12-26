using System.Collections;
using System.Linq;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Loot;
using Deepbound.Progression;
using Deepbound.Player;
using Deepbound.World;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest : MonoBehaviour
    {
        private static bool SideOf(DungeonLayout lay, DungeonLayout.Link l, DungeonLayout.Room host, int side)
        {
            side %= 4;
            if (l.A == host.Id) return l.Dir == side && lay.Rooms[l.B].Kind == RoomKind.Side;
            if (l.B == host.Id) return (l.Dir + 2) % 4 == side && lay.Rooms[l.A].Kind == RoomKind.Side;
            return false;
        }

        private static Vector3 Flat3(Vector3 v) { v.y = 0f; return v; }
        private static UI.PauseMenu PauseMenuOf(Component player) => player.TryGetComponent<UI.PauseMenu>(out var menu) ? menu : FindFirstObjectByType<UI.PauseMenu>();

        private static int CacheDraughts(DungeonLayout layout) => FindObjectsByType<StatDraught>(FindObjectsSortMode.None)
            .Count(d => { var r = layout.RoomAt(d.transform.position, 0f); return r == null || r.Feature != RoomFeature.Draught; });

        private static System.Collections.Generic.List<ScaleWeight> ScaleAnswer(System.Collections.Generic.List<ScaleWeight> urns, int target)
        {
            var best = new System.Collections.Generic.List<ScaleWeight>();
            for (int m = 1; m < (1 << urns.Count); m++)
            {
                int sum = 0, n = 0;
                for (int i = 0; i < urns.Count; i++) if ((m & (1 << i)) != 0) { sum += urns[i].Weight.Value; n++; }
                if (sum != target || (best.Count > 0 && n >= best.Count)) continue;
                best = new System.Collections.Generic.List<ScaleWeight>();
                for (int i = 0; i < urns.Count; i++) if ((m & (1 << i)) != 0) best.Add(urns[i]);
            }
            return best;
        }

        private void Awake()
        {
            Progression.Cosmetics.TestMode = true;
            DungeonDirector.TestMode = true;
            World.FolkRounds.StayHome = true;
            UI.Journal.TestMode = true;
            Progression.Deeds.TestMode = true;
        }

        public void Run(float seconds)
        {
            World.Centrepieces.Off = true;
            StartCoroutine(Sequence(seconds));

            Invoke(nameof(Timeout), seconds * 28f);
        }

        private void Timeout()
        {
            Debug.Log("[Smoke] FAIL watchdog: sequence did not finish (see exceptions above)");
            Application.Quit(1);
        }

        private IEnumerator Guardian()
        {
            while (true)
            {
                yield return null;
                var net = NetworkManager.Singleton;
                if (net == null || !net.IsServer) continue;
                var me = NetworkPlayer.Local;
                if (me == null) continue;
                var life = me.GetComponent<PlayerLife>();
                if (life != null && !life.Downed.Value && life.Health.IsAlive && life.Health.Fraction < 0.4f) life.Health.ServerSetFraction(0.8f);
            }
        }

        private float seconds;
        private NetworkManager net;
        private NetworkPlayer me;
        private PlayerProgress progressMe;
        private Health dummy;
        private MageKit mage;
        private Vector3 from;
        private float before;
        private Health meHp;
        private ClericKit cleric;
        private RogueKit rogue;
        private RangerKit ranger;
        private FlagellantKit flag;
        private Health fh;
        private PlagueDoctorKit pd;
        private Health ph;
        private GaolerKit gk;
        private Vector3 geye;
        private bool climbs;
        private DungeonLayout layout;
        private NetworkPlayer local;
        private BossBrain boss;
        private FirstPersonMotor fm;
        private Chest[] chests;
        private CrackedWall[] walls;
        private CrackedWall secret;
        private int breachWalls;
        private bool hadSecret;
        private FirstPersonMotor fm2;
        private string features;
        private PlayerProgress sp;
        private DungeonDirector dd;
        private Vector3 near;
        private SideShrine ped;
        private SideShrine ped2;
        private SideShrine whet;
        private SideShrine mirror;
        private float max0;
        private float maxCursed;
        private bool wasCursed;
        private float maxClean;
        private SideShrine beggar;
        private SideShrine poor;
        private Health lhp;
        private Vector3 fwd0;
        private System.Collections.Generic.List<EnemyBrain> devils;
        private Health shp;
        private Vector3 aiHome;
        private Quaternion aiFacing;
        private DungeonLayout.Room arena;
        private EnemyBrain mender;
        private EnemyBrain fleer;
        private EnemyBrain rallier;
        private EnemyBrain[] rallyMates;
        private Health lhealth;
        private PlayerDebuffs ldeb;
        private PlayerLife llife;
        private Vector3 fwd;
        private System.Collections.Generic.List<EnemyBrain> screenFolk;
        private EnemyBrain core;
        private EnemyBrain urnTarget;
        private DungeonLayout.Room crumbleRoom;
        private Rect savedPit;
        private PlayerDebuffs fdeb;
        private Vector3 fwd2;
        private string why;
        private bool weak;
        private bool slowed;
        private bool followed;
        private bool blind;
        private bool cursed;
        private bool harder;
        private bool lifted;
        private bool tolled;
        private int live0;
        private int live1;
        private float hp0;
        private float hp1;
        private bool scorched;
        private Vector3 lc;
        private Vector2 lsize;
        private Health hpL;
        private string lwhy;
        private bool lok;
        private LootDrop[] drops;
        private PlayerProgress progress;
        private FirstPersonMotor motor;
        private bool wasAsleep;
        private ArenaEngine bal;
        private ArenaEngine winch;
        private FirstPersonMotor bossFm;
        private Health hugHp;
        private float crushIn;
        private float crushOut;
        private System.Collections.Generic.List<string> crushCuts;
        private float crushLost;
        private PlayerDebuffs tDeb;
        private Vector3 nearAt;
        private bool stillHere;
        private DungeonDirector dc;
        private PlayerProgress pc;
        private CampCat catT;
        private FirstPersonMotor gm;
        private bool slotOk;
        private bool bjOk;
        private int solid;
        private PlayerProgress progress2;
        private FirstPersonMotor motor2;
        private RangeTarget targetT;
        private NetworkPlayer npT;
        private int patBefore;
        private Classes.ClassId clsT;
        private KnifeBoard board;
        private string caught;
        private int s;
        private int paid;
        private int again;
        private int paidAgain;
        private int miss;
        private bool spots;
        private PlayerDebuffs deb2;
        private Health hp2;
        private PlayerProgress tp;
        private System.Collections.Generic.List<Edge> offered;
        private Health hh;
        private GearItem outgoing;
        private GearDrop[] left;
        private int mezz;
        private int belf;
        private int under;
        private int perched;
        private int ruins;
        private int ramparts;
        private int bad;
        private int pits;
        private int pitBad;
        private string pitWhy;
        private int vaults;
        private int vaultBad;
        private string vaultWhy;
        private int rubbleWalls;
        private int rubbleLinks;
        private int rubbleBad;
        private FirstPersonMotor vm;
        private DungeonLayout.Room vsr;
        private float drop;
        private float afterFall;
        private bool landed;
        private int leaps;
        private Vector3 blockAt;
        private bool began;
        private string mantleWhy;
        private bool onTop;
        private bool refused;
        private DungeonDirector hd;
        private Health hhp;
        private Vector3 hfwd;
        private GameObject hwall;
        private bool quiet;
        private bool heard;
        private bool sawFirst;
        private bool silentWalk;
        private bool loudRun;
        private bool hadListener;
        private DungeonDirector pd2;
        private int depthBefore;
        private bool inPit;
        private string pitTheme;
        private int pools;
        private VharothBrain vh;
        private Health hpP;
        private bool burned;
        private int burst;
        private int stages;
        private PlayerProgress synP;
        private EnemyBrain shockBrain;
        private bool alone;
        private bool samePlayer;
        private bool far;
        private bool pair;
        private byte pCls;
        private bool late;
        private PlagueDoctorKit pdk;
        private EnemyBrain dil;
        private PlayerLife pl;
        private PlayerProgress pp;
        private int pd0;
        private bool untouched;
        private bool wasDowned;
        private byte oldPet;
        private bool poisonedFirst;
        private bool gulped;
        private PlayerProgress cp;

        private IEnumerator Sequence(float seconds)
        {
            this.seconds = seconds;
            StartCoroutine(Guardian());

            CheckDeathRecap();
            yield return new WaitForSeconds(4f);

            net = NetworkManager.Singleton;
            if (net.IsServer)
            {
                CheckLobby();

                CheckBuildIdentity();

                CheckPathTriads();

                yield return CheckVitRegeneration();

                CheckBuildChoices();

                yield return CheckWorkstations();

                yield return CheckClassSwitch();

                yield return CheckFrostboltChills();
                yield return CheckRelics();
                CheckFireboltShatters();

                yield return CheckMagePaths();

                yield return CheckTidalWave();

                yield return CheckClericAegis();

                yield return CheckClericConsecrate();

                yield return CheckRogueAmbush();

                yield return CheckRogueStepWindow();

                yield return CheckRogueDuelistAndDash();

                yield return CheckRangerMark();

                yield return CheckRangerDeadeye();

                yield return CheckRangerSnare();

                yield return CheckWeaponAttacks();

                yield return CheckBowArmsSettle();

                yield return CheckFlagellant();
                CheckFlagellantChains();
                yield return CheckPlagueDoctor();
                yield return CheckPlagueMiasma();
                yield return CheckGaolerTurnkey();

                yield return CheckGaolerLash();

                yield return CheckGaolerGrapnel();
                yield return CheckGaolerHook();

                yield return CheckGaolerShackle();
                yield return CheckUiSpace();
                CheckMinimapLayout();
                CheckMinimapZoom();

                CheckOptionsLists();

                CheckTripWires();
                CheckWardrobeTabs();
                CheckModelLibrary();
                CheckReducedModels();
                CheckBossModels();
                CheckEnemyOutlines();

                CheckEverySoundRecorded();

                CheckEnemySizes();

                CheckPartyNumbers();
                CheckTrapBeat();
                CheckTrapNumbers();

                progressMe.ClassId.Value = Classes.ClassId.Mage;
                yield return new WaitForSeconds(0.3f);
                // Replays the first floor of an earlier run: a failure on a random floor is not a flake until it passes on the same one.
                var cl = System.Environment.GetCommandLineArgs();
                int seedAt = System.Array.IndexOf(cl, "-smokeseed");
                if (seedAt >= 0) DungeonDirector.ForcedSeed = int.Parse(cl[seedAt + 1]);
                DungeonDirector.Instance.ServerStartRun();
                DungeonDirector.ForcedSeed = 0;
            }

            yield return CheckRole();
            if (net.IsHost && DungeonDirector.Instance != null)
            {
                CheckBalanceReport();
                CheckBossOneHitCap();
            }
            CheckDungeon();

            CheckEnemies();
            CheckPlayers();

            CheckUiScale();

            CheckVoiceCodec();
            CheckLocalPlayer();

            if (local != null)
            {
                yield return CheckPingRoundTrip();
                yield return CheckPingWheel();
            }

            CheckBoss();
            CheckBossIntro();

            if (!net.IsServer && local != null)
            {
                yield return CheckFinalPhase();
                Debug.Log("[Smoke] done");
                Application.Quit(0);
                yield break;
            }

            if (net.IsServer && local != null && layout != null)
            {
                yield return WaitForPartyOnFloor();
                yield return CheckRage();

                yield return CheckChat();

                yield return CheckSharedGold();
                yield return WornChecks(local);
                yield return OmenFloorChecks(local);

                yield return CheckBossPhaseGate();

                yield return CheckVoiceRoundTrip();

                yield return CheckFeatUnlocks();

                CheckInscriptions();

                yield return CheckSheltered();

                yield return CheckClassReworks();

                yield return CheckKnightCounter();

                yield return CheckDragTheDowned();

                yield return CheckPartyRescale();

                yield return CheckEntlingsOneEach();

                yield return CheckSoulSkull();

                yield return CheckChampionSeal();

                CheckJournalPage();

                yield return CheckPotionPouch();

                yield return CheckInventory();

                yield return CheckReliquary();

                yield return CheckMourner();
            }

            if (net.IsServer && net.IsHost)
            {
                CheckNavmeshAgents();

                yield return CheckRange();

                CheckDoorsPassable();

                CheckChestsClear();
            }

            if (net.IsServer && local != null)
            {
                CheckDungeonObjects();
                yield return CheckOpenChest();
                yield return CheckRelicTriptych();
                yield return CheckPowderBarrel();

                yield return CheckSecretWallMelee();
                CheckSecretWall();
                yield return CheckWallBreach();

                CheckHitZones();

                yield return CheckRestlessBones();

                yield return CheckRitual();

                yield return CheckMimic();

                yield return CheckFrostFlask();

                yield return CheckWindUpTell();

                yield return CheckAfflictions();

                yield return CheckShieldKick();

                yield return CheckKickIntoTheAbyss();

                yield return CheckWheelOfFate();
                CheckFeatureRooms();
                CheckNewRooms();
                CheckPeddlerRoomsPeaceful();
                CheckSpecialRooms();
                yield return CheckTreasuryPedestals();
                yield return CheckArmouryWhetstone();
                yield return CheckRelicCrucible();
                CheckDarkMirror();
                yield return CheckBeggar();

                yield return CheckBeggarBlownUp();
                ClearDebugShrines();

                yield return CheckBonePiper();

                yield return CheckChampionTraits();

                yield return CheckSlimeSplits();
                yield return TakeOpenGround(local, "banner bearer", 12f);
                yield return CheckBannerBearer();

                yield return CheckFlagellantRage();
                yield return CheckSplitterSplits();

                yield return TakeOpenGround(local, "keepers", 18f);
                yield return KeeperChecks(local, dd);
                yield return TakeOpenGround(local, "stalker", 14f);
                yield return StalkerChecks(local, dd);
                yield return RelicAuditChecks(local, dd);

                yield return CheckCeilingLurker();

                yield return CheckDevils();
                CheckSunderedAndConfused();
                yield return CheckRubbleWalls();

                yield return CheckPowderBarrelCarry();
                yield return CheckPacksHoldTwoTargets(local);
                yield return TakeOpenGround(local, "enemy dodges", 11f);
                yield return CheckStillPlayerReached(local);
                yield return CheckEnemyDodges();

                yield return CheckEnemiesLeaveDanger();

                yield return CheckRangedKeepDistance();

                yield return TakeOpenGround(local, "retreat to healer", 12f);
                yield return CheckRetreatToHealer();
                yield return CheckBruteHurlsBarrel();
                yield return CheckEliteRally();
                yield return TakeOpenGround(local, "room core", 16f);
                yield return CheckRoomCore();
                yield return CheckGrabDragBreak();
                yield return CheckSeizeBodyMotion();
                yield return CheckHuntsTheIsolated();
                yield return CheckThrowables();
                yield return CheckCrumblingFloor();
                yield return CheckSpecialTellGlyph();
                yield return CheckSilencedAndDazed();
                yield return CheckPunishTheOpening();

                yield return CheckHearthBrazier();
                CheckDebuffFoes();

                yield return CheckExpandingRings();
                yield return CheckHushingAndConcussive();
                yield return CheckEnemyAttacks(local);

                yield return CheckSoulboundTwins();
                yield return CheckRebornInFlame();
                CheckCinderCrown();
                CheckFloorEvent();
                yield return CheckNewFloorEvents();

                yield return CheckRoomCleared();

                yield return CheckPatrol();

                yield return CheckShaftCat();

                yield return CheckExpeditionRemains();

                yield return CheckHandTorch();

                yield return CheckOathPlates();

                yield return CheckEliteAffixes();
                CheckEliteRolls();
                CheckSpawnPicks();
                CheckSpawnShares();
                CheckNetworkIds();

                yield return CheckChoirAcolyte();
                yield return CheckMotherMarrowThreads();
                yield return CheckLanternFisherFlushed();

                yield return CheckTwiceCrownedAsOne();

                yield return CheckMirrorNunShattered();
                yield return CheckBossWeakPoints();
                CheckOpeners();

                yield return CheckAbyssalEye();
                CheckTallymanClock();

                yield return CheckTallyman();
                CheckRoomTraps();

                yield return CheckSpikePlate();

                yield return CheckBloodAltar();

                yield return CheckCrypt();

                yield return CheckVault();

                yield return CheckFountain();

                yield return CheckChasmFall();
                yield return CheckFloodedPitLanding();

                yield return CheckDescentArrival();

                CheckUnderRunes();

                yield return CheckAmbushGatesBothSides();

                yield return CheckLootDrops();

                CheckLootReachable();

                yield return CheckPickup();

                yield return CheckCombos();

                yield return CheckEliteWard();

                motor.Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
            }

            yield return new WaitForSeconds(1f);

            if (net.IsServer && boss != null)
            {
                yield return CheckBossAsleepUntilThePartyIsIn();
                yield return CheckBossEntrance();
                yield return CheckArenaDevicesPlaced();
                yield return CheckArenaShifts();
                yield return CheckStraightFronts();
                CheckArena();
                yield return CheckArenaMachinery();
                yield return CheckBossDash();
                yield return CheckBossRepulse();

                yield return CheckBossChainAndCrush();
                yield return CheckBossRepositions();

                yield return CheckBossAfflictions();
                yield return CheckBossRoleMechanics();
                yield return CheckBossArenaGimmicks();

                yield return CheckBossSwingLocked();
                yield return CheckBossKillPhase();

                CheckBossLastWords();

                yield return CheckClearedFloorPicksYouUp();
                CheckExitAtWill();
            }

            yield return CheckGraveLiftRide();
            if (net.IsServer && local != null)
            {
                CheckCampBetweenFloors();
                yield return CheckBlackjackRules();
                yield return CheckCatVerdict();
                CheckCampFolk();
                CheckTentGamesAndTheCat();
                CheckCampStations();
                yield return CheckAnvil();

                yield return CheckMysteryCoffer();

                yield return CheckBoneReelsPot();

                yield return CheckShrine();

                yield return CheckArcheryRange();

                CheckRangeTargetRails();

                CheckKnifeBoardSolid();

                yield return CheckTallyGoodsStall();

                yield return CheckBartenderCutOff();

                yield return CheckFishingReel();

                CheckTentAndPondSolid();

                yield return CheckTestOfMight();

                yield return CheckHeadshotHitboxes();

                CheckJoinAddressParsing();

                yield return CheckTailorDye();
                yield return CheckCloakPattern();
                yield return CheckTailorAura();
                yield return CheckUltimate();
                CheckRallyingBanner();

                CheckOmenStone();

                CheckOmenChoices();
                CheckNpcDialogue();
                CheckClassFromBrann(local);

                CheckQuests();
                CheckQuestProgress();

                yield return CheckCampMemory();
                yield return CheckCampWeather();

                CheckTavernRegular();

                yield return CheckBellPeal();

                yield return CheckArmWrestling();

                yield return CheckOldWick();
                CheckCampPastimes();
                yield return CheckBountyBoard();

                yield return CheckCarriageRide();
                yield return CheckContractLive();

                yield return CheckQuestsOnTheFloor();

                CheckFloorRegisters();
                yield return CheckDungeonInteractables();

                yield return CheckPuzzleRooms();
                CheckNextFloor();

                yield return CheckActTwo();
                yield return CheckWaterWays();
                CheckDoorSpawnsClear();
                yield return CheckDeadfall();
                yield return CheckGateLockpick();
                yield return CheckBossHunts();
                yield return CheckTide();
            }

            if (net.IsServer && local != null && DungeonDirector.Layout != null)
            {
                yield return CheckEntling();
                yield return CheckMania();
                deb2.ServerCleanse();
                hp2.ServerSetFraction(1f);
            }

            CheckFalloff();

            if (net.IsServer && local != null && DungeonDirector.InLobby == false)
            {
                CheckAnvilTo10();

                CheckEdgesAndHones();
            }

            if (net.IsServer && local != null)
            {
                CheckRelicPacking();

                CheckHealingDone();
                yield return CheckMapInk();

                yield return CheckPackReplace();
                foreach (var g in left) if (g.IsSpawned && g.Item.Value.Equals(outgoing)) g.NetworkObject.Despawn();
            }

            if (net.IsServer && local != null)
            {
                CheckAnnexRooms();

                CheckMoltenFloors();
                CheckRubblePlacement();

                CheckSinkholeLayout();
                CheckLayoutPlans();
                CheckRoomShapes();

                CheckUndervaultLayout();

                CheckBattlePitLayout();

                yield return CheckFormations();
                yield return CheckNoWallClimbing();
                CheckMantle();
                CheckVerticality();
            }

            yield return CheckHearing();

            if (net.IsServer && local != null && DungeonDirector.Layout != null && !DungeonDirector.InLobby)
            {
                yield return CheckUnawareOpener();

                yield return CheckSwingTurns();
                CheckNoiseDrawsTheDead();

                yield return CheckEnemySenses();
                yield return CheckRestingFoes();
            }

            if (net.IsServer && local != null)
            {
                yield return CheckVharothKindling();
                CheckCinderPit();
                pd2.ServerDebugStartFloor(depthBefore);
                yield return new WaitForSeconds(2.5f);
            }

            yield return CheckBossDesperation();

            yield return CheckReliquaryCases();

            yield return CheckUnsungCrescent();

            yield return CheckClimbingRope();

            yield return CheckRunSummary();

            if (net.IsServer && local != null)
            {
                CheckRelicSynergy();

                CheckRelicTray();

                CheckNewSynergies();

                yield return CheckNewRelics();

                CheckRetiredRelics(local);

                CheckThermalShock();
                yield return CheckEmberbound();
                yield return CheckPlagueCenser();
                CheckConvergence();
                CheckDiluteVials();
                yield return CheckFesteringBlight();
                CheckTrapsIgnoreDodge();
                CheckPerfectDodge();
                CheckTrapSpacing();

                yield return CheckVialPerStack();

                yield return CheckClericBenedictionAndDawnbreak();

                yield return CheckNewPets();
                CheckPetPerks();
                yield return CheckUnstuck();

                yield return CheckRankChoices();

                CheckCoopLootShare();

                yield return CheckRareDraughts();
            }

            if (net.IsServer && NetworkPlayer.Local != null)
            {
                CheckGuideAndBestiaryFillIn();

                CheckDamageSheet();

                yield return CheckWisdomAndWyrmAim();
            }

            yield return CheckCounterKeptFromTicks();

            yield return CheckProvingPath();

            yield return CheckFinalPhase2();
            Debug.Log("[Smoke] done");
            Application.Quit(0);
        }

        private static FirstPersonMotor lobbyMotorFor(NetworkPlayer p) => p.GetComponent<FirstPersonMotor>();

        private static IEnumerator SamplePerf(string name)
        {
            yield return new WaitForSeconds(1f);
            float sum = 0f, worst = 0f, best = 1f;
            double cpu = 0, gpu = 0; int timed = 0, spikes = 0;
            long gcBytes = 0;
            var gcRec = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame");
            var timings = new FrameTiming[1];

            string[] markerNames = { "Update.ScriptRunBehaviourUpdate", "PreLateUpdate.ScriptRunBehaviourLateUpdate", "FixedUpdate.PhysicsFixedUpdate", "PostLateUpdate.UpdateCustomRenderPipeline",
                "PostLateUpdate.FinishFrameRendering", "GUI.Repaint", "GUIUtility.ProcessEvent", "PreLateUpdate.DirectorUpdateAnimationBegin", "Update.ScriptRunDelayedDynamicFrameRate", "PostLateUpdate.UpdateAllRenderers", "Inl_RenderCameraStack", "Culling" };
            var handles = new System.Collections.Generic.List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>();
            Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(handles);
            var markers = new System.Collections.Generic.List<(string, Unity.Profiling.ProfilerRecorder)>();
            foreach (var hnd in handles)
            {
                var desc = Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(hnd);
                if (System.Array.IndexOf(markerNames, desc.Name) >= 0) markers.Add((desc.Name, Unity.Profiling.ProfilerRecorder.StartNew(desc.Category, desc.Name)));
            }
            var markerSum = new double[markers.Count];
            UI.UiTimer.Reset();
            for (int i = 0; i < 90; i++)
            {
                yield return null;
                float dt = Time.unscaledDeltaTime;
                sum += dt; worst = Mathf.Max(worst, dt); best = Mathf.Min(best, dt);
                if (dt > 0.025f) spikes++;
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timings) > 0) { cpu += timings[0].cpuMainThreadFrameTime; gpu += timings[0].gpuFrameTime; timed++; }
                if (gcRec.Valid) gcBytes += gcRec.LastValue;
                for (int m = 0; m < markers.Count; m++) if (markers[m].Item2.Valid) markerSum[m] += markers[m].Item2.LastValue;
            }
            gcRec.Dispose();
            var parts = new System.Collections.Generic.List<string>();
            for (int m = 0; m < markers.Count; m++) { if (markerSum[m] > 0) parts.Add(markers[m].Item1 + " " + (markerSum[m] / 90.0 / 1e6).ToString("F2")); markers[m].Item2.Dispose(); }
            if (parts.Count > 0) Debug.Log("[PerfMarkers] " + name + ": " + string.Join(", ", parts));
            if (UI.UiTimer.Totals.Count > 0)
                Debug.Log("[PerfHud] " + name + ": " + string.Join(", ", UI.UiTimer.Totals.OrderByDescending(kv => kv.Value).Take(14).Select(kv => kv.Key + " " + (kv.Value / 90.0).ToString("F2"))));
            Debug.Log("[PerfSample] " + name + " mean " + (sum / 90f * 1000f).ToString("F1") + " ms (" + (90f / sum).ToString("F0") + " fps), best " + (best * 1000f).ToString("F1") + ", worst " + (worst * 1000f).ToString("F1") +
                ", cpu " + (timed > 0 ? (cpu / timed).ToString("F1") : "?") + " gpu " + (timed > 0 ? (gpu / timed).ToString("F1") : "?") + " ms, spikes>25ms " + spikes + ", gc " + (gcBytes / 90 / 1024) + " KB/frame" +
                ", renderers " + FindObjectsByType<Renderer>(FindObjectsSortMode.None).Count(r => r.isVisible) + " visible, lights " + FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.isActiveAndEnabled) +
                ", top: " + string.Join(", ", FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.isVisible)
                    .GroupBy(r => (r.transform.parent != null ? r.transform.parent.name + "/" : "") + r.name).OrderByDescending(g => g.Count()).Take(10).Select(g => g.Key + " x" + g.Count())));
        }

        private static IEnumerator Shot(string dir, string name)
        {
            Debug.Log("[Perf] " + name + " " + (Time.smoothDeltaTime * 1000f).ToString("F1") + " ms, " +
                FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.enabled) + " lights on, " +
                FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.enabled && l.shadows != LightShadows.None) + " shadowed");
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, name + ".png"));
            yield return null;
            yield return null;
        }

        private static float PathLength(UnityEngine.AI.NavMeshPath p)
        {
            float len = 0f;
            for (int i = 1; i < p.corners.Length; i++) len += Vector3.Distance(p.corners[i - 1], p.corners[i]);
            return len;
        }

        private static void ClearStrays(Vector3 around, float radius, EnemyBrain keep)
        {
            foreach (var stray in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                if (stray != null && stray != keep && !stray.IsDead && !(stray is BossBrain) && Vector3.Distance(stray.transform.position, around) < radius)
                    stray.GetComponent<Health>().ServerDamage(1e6f, stray.transform.position);
        }

        private static void Log(string check, string value, bool ok)
        {
            Debug.Log("[Smoke] " + (ok ? "PASS " : "FAIL ") + check + ": " + value);
        }
    }
}
