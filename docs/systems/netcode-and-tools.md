# Netcode and tools

Current state of networking and Steam, tests, bots, navcheck, galleries and shots, run logs, performance and builds.
Edit the paragraph a change touches; git holds the history.

## Networking (`Networking/NetworkLauncher.cs`, `SteamPlatform.cs`, `SteamTransport.cs`, `PortMapper.cs`)
- NGO 2.13. Host/join by STEAM (Steamworks.NET, Spacewar test app 480 until a real app id: friends-only lobbies,
  invites, rich presence join, P2P over SteamNetworkingSockets with framed and chunked reliable messages) or BY ADDRESS
  (UnityTransport, UPnP attempt; the user's router does not answer UPnP, so address play needs a VPN). Connection
  approval checks `BuildId` and party size 4. Players show their Steam name. `-nosteam` skips Steam; `-steamcheck`
  hosts a lobby and quits. The live Steam path was verified in the four-player playtest of 2026-11-27.
- Party size changes mid-floor rescale every living enemy (`ServerRescaleParty`). Late joiners pick a class at camp
  until the carriage leaves.
- Windows build is DirectX 11 only (DX12 drew half-lit on the user's GPU). Player guide: `docs/PLAY_WITH_FRIENDS.txt`.

## Tests (`Networking/SmokeTest.cs`, `tools/run_tests.py`)
- `python tools/run_tests.py --build Builds/DeepboundNext --port 78xx` runs a headless host and client
  (`-smoketest`), prints FAIL lines and "N host + M client checks passed"; a name in `REQUIRED` that never appears is a
  failure. Add every new check there. About 370 checks, ~10 minutes; run it in the background.
- Tests never write the save (`Cosmetics/Journal/Deeds/Codex.TestMode`, `NetworkLauncher.TestRun`). `DungeonDirector.TestMode`
  turns off random spawns that would disturb checks. Two-player checks go in the early block while the client is
  connected. The watchdog quits with `FAIL watchdog` if the sequence throws.
- FLAKES: the floor and its dressing are random and checks share one live floor, so a check can fail once. Rerun the
  same build first; a check that fails twice in a row is real. Checks seen failing once and passing on a rerun: spike
  plate, spike jam, flame vent, trap beat, unaware opener, loot drops, blood altar, relic crucible, new pets
  (salamander), throwables, water ways, arena shifts (void), deadfall, boss chain and crush, lair keepers, debuff foes,
  choir acolyte, perfect dodge, knight counter, swing turns, retreat to healer, oath plates, festering blight,
  enemy senses, mirror shard, chalk of passage, dungeon interactables, sundered and confused, ceiling lurker,
  dilute vials, quests on the floor. Never run a windowed game beside the tests (it caused 8 failures in one run).
  If a hung run holds the port, use another `--port` and a fresh build folder.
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
  carving breakables; it explains each cut (way ends at, colliders, navmesh strips, and for a niche every mesh piece
  inside its mouth with its size) and, windowed, shoots it and every balcony annex host (`nav_annex_*`).

## Shots and galleries (windowed, only while the user is not playing)
`-shots <ABS dir>` (title, menus, floors, enemies, HUD), `-gallery -galpart <letters>` (a: abilities, b: relics and
curios, e: enemies, f: projectiles, h: echoes, j: new foes (siren, bearer, flagellant, splitter and splitlings), core halo, crush cone, seize tethers, Gaoler and Oubliette, Reliquary and its cases, rack weapons in hand (`SmokeTest.ArtShots.cs`, free camera framed on bounds), m: lava/devils/rubble, n: enemy poses, q: heirlooms and keys, v/w/u/x:
rooms and kits, z: arena shifts, J: the ten newest relic models, U: every ultimate-option visual (`UltRankShots`), I: every relic and curio three to a shot on a lit shelf, seated on their own bases (`ItemShowcase`)), `-bosstest <dir>`, `-camptour <dir>`, `-talkshots <dir>`, `-ixshots <dir>`,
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
  enemy rigs are built at spawn), and stocks 240 pooled puffs. It logs `[Preload] ... in N ms`. Batch mode skips it.
- Rules that keep it fast: OnGUI sets `useGUILayout = false` before any early return; no per-frame `new GUIStyle`;
  `UiSkin.Panel` is one baked 9-slice; the minimap skips rooms outside its frame; torches animate only when seen;
  tinted renderers keep a cached material copy for the SRP Batcher; multi-part props are merged.

## Builds
`GameBuilder.BuildWithPlayer` bakes art, prefabs, the scene and the player (release by default, `DEEPBOUND_DEV=1` for
development). `DEEPBOUND_BUILD_PATH` picks the folder. `steam_appid.txt` is written beside the exe; the zip leaves out
the D3D12 folder.
