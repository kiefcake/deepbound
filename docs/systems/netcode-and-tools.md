# Netcode and tools

Current state of networking and Steam, tests, bots, navcheck, galleries and shots, run logs, performance and builds.
Edit the paragraph a change touches; git holds the history.

## Networking (`Networking/NetworkLauncher.cs`, `SteamPlatform.cs`, `SteamTransport.cs`, `PortMapper.cs`)
- NGO 2.13. Host/join by STEAM (Steamworks.NET, Spacewar test app 480 until a real app id: friends-only lobbies,
  invites, rich presence join, P2P over SteamNetworkingSockets with framed and chunked reliable messages) or BY ADDRESS
  (UnityTransport, UPnP attempt; the user's router does not answer UPnP, so address play needs a VPN). Connection
  approval checks `BuildId` and party size 4. Players show their Steam name. `-nosteam` skips Steam; `-steamcheck`
  hosts a lobby and quits. The live Steam path was verified in the four-player playtest of 2026-11-27.
- Network ids are never reused (`RecycleNetworkIds` off in `GameBuilder`): many tables remember foes by id, and a reused
  one made a new foe count as already dead, so a quest mark could die without credit.
- Party size changes mid-floor rescale every living enemy (`ServerRescaleParty`). Late joiners pick a class at camp
  until the carriage leaves.
- Windows build is DirectX 11 only (DX12 drew half-lit on the user's GPU). Player guide: `docs/PLAY_WITH_FRIENDS.txt`.

## Tests (`Networking/SmokeTest.*.cs`, `tools/run_tests.py`)
- `python tools/run_tests.py --build Builds/DeepboundNext --port 78xx` runs a headless host and client
  (`-smoketest`), prints FAIL lines and "N host + M client checks passed"; a name in `REQUIRED` that never appears is a
  failure. Add every new check there. About 370 checks, ~10 minutes; run it in the background.
- Tests never write the save (`Cosmetics/Journal/Deeds/Codex.TestMode`, `NetworkLauncher.TestRun`). `DungeonDirector.TestMode`
  turns off random spawns that would disturb checks. Two-player checks go in the early block while the client is
  connected. The watchdog quits with `FAIL watchdog` if the sequence throws.
  `run_tests.py` ends the run as soon as the host log shows an exception inside a check. Checks that place foes or
  props ahead of the player call `TakeOpenGround` first (`SmokeTest.Ground.cs`): it finds level floor of the length
  asked for, in another room if this one has none. The first floor is random, so replay a failure on its own floor
  with `run_tests.py --seed N` (N is in the "Floor 1 started, seed N" line). `--tag` names the logs, so two
  runs of one build can go side by side on two ports. `WaitForPartyOnFloor` holds the
  two-player checks until the client has arrived. `FirstPersonMotor.Teleport` passes moves over 12 m to
  `NetworkTransform.Teleport`, so other players see an arrival, not a glide.
- FLAKES: zero FAIL lines is the bar. Checks share one live, randomly dressed floor, so a check can fail once and
  pass on a rerun of the same build; a check that fails twice in its last five runs is a bug (in the game or the test)
  to log and fix, never waved through. Known single-failure causes, each with its fix or open question: stray hits or
  strays in range (unaware opener, throwables, reliquary, flame vent: checks now clear strays or block other blows),
  a spot that is not what the check assumed (water ways, deadfall, ice floes, mourner: checks now probe the spot with
  the game's own rule), pure loot chance (loot drops: victims topped up to 10), a client picking up a test key
  (checks look at every pouch), an invulnerability window left by an earlier check (emberbound: the check now clears it),
  a woken earlier foe hitting the carrier (throwables oil jar: the check now clears the area first). Recurring, not yet
  diagnosed, treated as bugs: boss repositions (logs its strafe miss), debuff foes ink blinds (logs why), boss chain and
  crush (the player now starts at an open arena spot with a clear NavMesh line to the boss; if none, the boss is moved
  to the arena centre and the search repeated, and the check fails with that reason rather than pulling from outside
  the room), splitter splits and boss desperation (about half of runs), lanternwight light and ore cart
  crush (2 of 4). New checks set up their own state in their own `SmokeTest.<Area>.cs` partial. Never run a windowed
  game beside the tests (it caused 8 failures in one run). If a hung run holds the port, use another `--port`.
- `python tools/compile_check.py [--warnings] [--root <worktree>]` compiles game and editor scripts in ~9 s.
- `-classdps` (windowed) logs single-target DPS per class and path on a dummy.

## Bots (`Networking/AutoPlay.cs`)
- `Deepbound.exe -autoplay <dir> [-autoclass X] [-autodepth N] [-endless] -port 7795 -screen-fullscreen 0 ...`
  (windowed) plays a run through `Binds.BotPress` (no input system): navmesh walking, fighting, abilities, loot, gear,
  camp shopping, the carriage, all ten floors. Lethal blows leave it at 1 HP ("near-downs"). It writes
  `<dir>/autoplay.txt` with everything heard, status lines, per-floor numbers and "??" problems with `WhyStuck`
  diagnostics (blockers within 40 m, cut doors). It breaks rubble on a partial path, hurries to the guardian after
  390 s, breaks heal pylons first.
- `python tools/bot_digest.py` turns bot logs into the CURRENT section of `docs/BOT_FINDINGS.md`.
- Party bots (`-autoparty`, `-autofollow`, `tools/test_party.py`) exist but are NOT to be used for balance (the user,
  2026-11-26: skewed data).
- NAVCHECK: `-autoplay <dir> -navcheck [-navvert] [-navquick] [-floorseed N]` builds every floor (3 seeds, or 1
  quick) and checks that every room, niche, deck, pit floor and annex is reachable from the start room after clearing
  carving breakables, with the player moved to the start and the boss and lift spots checked before the niche and annex shots (which walk
  the player into ambush rooms whose gates would cut the route); the floor line counts closed gates. It explains each cut, decks included (way ends at, colliders, navmesh strips, and for a niche every mesh piece
  inside its mouth with its size) and, windowed, shoots it and every balcony annex host (`nav_annex_*`).

## Shots and galleries (windowed, only while the user is not playing)
`-shots <ABS dir>` (title, menus, floors, enemies, HUD), `-gallery -galpart <letters>` (a: abilities, b: relics and
curios, e: enemies, f: projectiles, h: echoes, j: new foes (bearer, flagellant, splitter and splitlings), core halo, crush cone, seize tethers, Gaoler and Oubliette, Reliquary and its cases, rack weapons in hand (`SmokeTest.ArtShots.cs`, free camera framed on bounds), m: lava/devils/rubble, n: enemy poses, q: heirlooms and keys, R: the shaped rooms from four angles on `-roomdepths` floors, all or those named by `-rooms`; `-hollowfloor <depth> <seed>` first logs the hollows of one exact floor (`SmokeTest.RoomShots.cs`), M: every omen on one floor and the Omen Stone's sign for it (`SmokeTest.OmenShots.cs`), v/w/u/x:
rooms and kits, z: arena shifts, J: the ten newest relic models, U: every ultimate-option visual (`UltRankShots`), I: every relic and curio three to a shot on a lit shelf, seated on their own bases (`ItemShowcase`), Q: quests (`SmokeTest.QuestShots.cs`): each quest object lying, carried in first person and seen carried from outside by a different class each, every other carried object on a knight, the hand torch at 2.5, 1.2 and 0.6 m from a wall, the map marks, and a delivery during a guardian fight, N: the carried light (`SmokeTest.NearLight.cs`): a skeleton and the Stalker at 1.5 and 3 m in one dark corridor and a wall at 1 m, with how far each foe stands out from what is behind it in the log, B: enemy attacks and bullet patterns, run as their smoke checks (`SmokeTest.EnemyAttacks.cs`), O: overlap audit (`SmokeTest.Spacing.cs`): floors 1-10 twice (test seeds 9100+, live seeds 9200+) and the camp, logs `[Gallery] overlaps floor N` naming every chest, prop, shrine, loot or foe inside another, inside geometry, over the void, in lava (devils may wade) or in a doorway, plus every batched dressing box inside another, every part inside the same group (heap pieces, tabletop items, the statue's rocks) by its real box with stacking allowed and every stacked part whose centre is off its support (`(group)` faults), and every networked solid whose renderer bounds meet a dressing box (with the box indices and whether the game's own body test meets it), every foe in geometry (the Spike Gauntlet's floor spikes excepted) with its body size, room height, elite/core/champion flags and whether the wall test sees it now, (by the game's own `Occupancy.Looks` box, or per renderer for things spread wider than 3.2 m such as puzzle rooms), and shoots the first offenders from a clear standing spot inside the room (16 directions at three distances, else toward the room centre); the camp scan starts with the dungeon's recorded parts cleared; it also logs `dressing refused floor N` (each piece the builder skipped and what it would have met), `unsettled foes floor N` (foes settling could not clear, with the blocker), `foes left out floor N` (foes not spawned or despawned for want of a clear seat, out of the foes on the floor), `door network floor N` (candidate spots `Occupancy.Joined` refused and the spots placed off the door network as a last resort), `breakables floor N` (placed and skipped), `group parts floor N` (recorded parts per kind, the coverage of the group check), and `coffins floor N` per crypt (overlapping pairs among the unspaced coffin spots, spots kept, coffins spawned, slid and skipped, overlapping pairs now); on the act-0 floors it rebuilds up to ten skipped pieces as ghosts and up to four dropped coffins beside the kept one and shoots each spot with and without the ghost (`O_was_*`, `O_now_*`) (each floor is also scanned in the spawn frame, before AI moves, and logged as `spawn overlaps floor N`; lava devils are exempt. The smoke check `no overlaps` runs both scans on four seeded floors without centrepieces: every settled fault but foes', plus every spawn-frame foe fault; the gallery logs that rehearsal as `overlaps smoke floors`), D: dungeon prop close-ups, every chest, door, light, shrine, trap, breakable, side shrine and centrepiece on a lit stage (`SmokeTest.Props.cs` `PropShowcase`, `D_<name>_a`/`_b`), E: bestiary close-ups, every enemy kind, garb kind by act, devil, boss and class body front, quarter and bust (`SmokeTest.Bestiary.cs`, `-bestonly <prefixes>`), P: every class bare and wearing a full set of 8 relics (2 mythic), a curio and keys, full body, front, right, back and left, plus four trinket clash variants (`SmokeTest.Worn.cs` `WornShots`, `P_<class>_*`), W: armory on a lit stage (`SmokeTest.Armory.cs` `ArmoryShots`): both alternate weapons per class on a rack (`W_rack_<class>`, `_head`), each heirloom (`W_heirloom_<class>`), the three marks (`W_marks_*`), four rarities (`W_rarity_*`), every pet three to a shot (`W_pets_NN`), floor loot and gear drops (`W_loot_*`), each class body with its class weapon on every Weapon Path from the front, the main hand, the main hand from above, the off hand, and the main hand mid-channel with the weapon pulse held off and then on (`W_body_<class>_p0-3`, `_back`, `_main`, `_main_top`, `_off`, `_pose`, `_cast`, each logging `[Gallery] tris` with renderer and material counts; racks, heirlooms, pets and drops log `[Gallery] model <name> <tris> renderers= materials=`), and the first-person view of each class weapon, each path, heirloom and alternate (`W_vm_<class>_base`, `_path1-3`, `W_vm_<class>0-2`)), `-bosstest <dir>`, `-camptour <dir>`, `-talkshots <dir>`, `-ixshots <dir>`,
`-portraits <dir>`. Read the PNGs; a feature is not done until it has been seen.

## Run logs (`Progression/RunLog.cs`, `tools/run_report.py`)
Real runs (never tests or bots) write JSONL to `%USERPROFILE%/AppData/LocalLow/Deepbound/Deepbound/RunLogs/` on the host
(whole party: layout, census, ticks, every hit by tag, kills, downs, revives, purchases, interactables) and each
client (fps, ping). Local only, nothing is sent. `python tools/run_report.py <files>` prints per-floor tables and flags.
Playtest logs carry player names: never commit them.

## Performance
- The user's PC has an integrated AMD GPU, preset Low. `-uncapped` lifts VSync and the frame cap for perf runs;
  `[PerfSample]` (cpu/gpu ms), `[PerfHud]` (per HUD piece) and, in `DEEPBOUND_DEV=1` builds, `[PerfMarkers]`.
  Run-to-run noise is ±3-5 ms: compare markers, not frame means.
- 2026-12-10: 100x faster is impossible on this hardware: an empty Unity player takes 0.76-0.80 ms a frame, so the
  ceiling is ~18-32x. The frame is IMGUI (~8 ms), rendering CPU (~11-15 ms with GPU waits) and scripts (~2-3 ms);
  the next real cut is moving the HUD off IMGUI.
- PRELOAD (`Art/Preloader`, the user 2026-12-23: "no random lag spikes"): at boot, spread at ~6 ms a frame behind the
  title screen, it loads and decompresses every sound effect (they are DecompressOnLoad with preload off, so the first
  play of each used to hitch), draws every baked material once to a 128 px offscreen camera with a shadowed point light
  (compiles the shader variants), builds and drops every `SkeletonKind` rig (fills the `MeshKit`/`Shapes` mesh caches;
  enemy rigs are built at spawn), and stocks 240 pooled puffs. Materials are a set (the `Materials` load already walks
  `Materials/Models`, so each is drawn once); the warm-up cube is the shared `MeshKit.Box` cache entry and is not
  destroyed. Nothing waits on it: a floor entered mid-preload simply compiles what is still cold. It logs
  `[Preload] ... in N ms`. Batch mode skips it. Floor-entry timing before and after (`[PerfSample]`) is still unmeasured.
- Rules that keep it fast: OnGUI sets `useGUILayout = false` before any early return; no per-frame `new GUIStyle`;
  `UiSkin.Panel` is one baked 9-slice; the minimap skips rooms outside its frame; torches animate only when seen;
  tinted renderers keep a cached material copy for the SRP Batcher; multi-part props are merged. Anything asked for on a timer comes from a static list (`Interactable.All`, `Breakable.All`, `CrackedWall.All`, `EnemyBrain.All`), never `FindObjectsByType`: one search costs milliseconds on a deep floor. `MeshKit.Upload` sends every mesh of a finished floor or camp to the GPU before the loading screen lifts. Floor and camp scenery is merged per material for collision, but drawn in squares (`Batcher.Build` `area`: 16 m on floors, 12 m in camp): one floor-wide mesh was redrawn whole for every lamp shadow.

## Builds
`GameBuilder.BuildWithPlayer` bakes art, prefabs, the scene and the player (release by default, `DEEPBOUND_DEV=1` for
development). `DEEPBOUND_BUILD_PATH` picks the folder. `steam_appid.txt` is written beside the exe; the zip leaves out
the D3D12 folder.
