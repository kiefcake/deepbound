# Deepbound — working notes for Claude

First-person 1-4 player co-op dungeon crawler. Unity **6000.3.23f1**, **URP**, **Netcode for GameObjects 2.13**
(UnityTransport for LAN/VPN/tests; Steam P2P transport + lobbies since 2026-10-26). Design source of truth: `docs/DESIGN_DOC.md` (its top table lists the
design decisions Claude made on the user's behalf).

The user wants autonomous progress: make the call, record it, keep going. They play-test builds themselves.

**Also read `docs/CAMP_AUDIT.md` (open camp items) and the CURRENT section of `docs/BOT_FINDINGS.md` (regenerate with `python tools/bot_digest.py` after any bot run) and act on them.** **Start every session by reading `docs/AGENT_PROMPT.md`** (the standing prompt: the loop, hard rules, backlog) and follow it.

**Hand-off**: when `SESSION_HANDOFF.md` exists beside this file, read it before anything else.

**Production rules** live in `docs/PRODUCTION.md` (readability, teach-by-play tips, feedback, counterplay, accessibility options, performance budget, test-before-ship). New features follow them: a telegraph or tag for every threat, a `UI/Tips` entry for every new mechanic, a smoke check, lights under the level root (`Art/LightBudget`). Use `Art.ViewCamera.Current`, never `Camera.main` (the player camera is not tagged MainCamera).

## Where the rest lives

Feature notes live in `docs/systems/`, one file per area, dated and in the order written. Before changing a system, read its area file, then grep `docs/systems/` for the class or file name: a round that touched several areas sits under its main one.

| Before you touch | Read |
|---|---|
| classes, kits, abilities and their visuals, ultimates, ranks and paths, movement, the first-person view, afflictions, flasks, teamwork | `docs/systems/player-and-classes.md` |
| enemy kinds, elites, affixes, champions, enemy AI, hit zones, enemy art | `docs/systems/enemies.md` |
| bosses, Wardens, lairs, arenas, phases, telegraphs | `docs/systems/bosses.md` |
| layout, rooms, traps, theme kits and dressing, floor events, puzzles, verticality, water, the Tallyman | `docs/systems/dungeon.md` |
| camp, townsfolk, dialogue, quests, vendors, tavern, casino, pastimes | `docs/systems/camp.md` |
| items, relics, gear, runes, economy, difficulty, omens, cosmetics, deeds | `docs/systems/progression-and-balance.md` |
| VFX, downloaded models, the retro look, audio, HUD, menus, options | `docs/systems/art-audio-ui.md` |
| networking, Steam, tests, autoplay bots, galleries and shots, performance, builds | `docs/systems/netcode-and-tools.md` |
| set pieces, wall pieces, pets, trinkets, enemy act garb, the `-galpart o` gallery, feat unlocks | `docs/systems/models.md` |

Tests: `python tools/run_tests.py --build <dir>` replaces the manual smoke recipe below; add each new check's name to its `REQUIRED` list. Compile without Unity: `python tools/compile_check.py`.

A finished system gets one dense entry at the end of its area file; add a row here when a new area appears.

## Repository and code rules

- GitHub: `origin` = https://github.com/kiefcake/deepbound (PUBLIC; local `main` -> remote `master`). Push only when the user asks; scan for secrets first.
- CODE RULE (2026-11-25, the user, hard rule): every script opened or created is rewritten to best practice with ALL comments removed, optimised, no placeholders; existing placeholders get fixed. `python tools/strip_comments.py <files>` strips comments safely (strings, verbatim/interpolated/raw strings and chars untouched); then compile_check + smoke. Design reasons live in this file and docs/, not in code. Done so far: CampChatter (rewritten: speakers keyed by FolkId, no silent placeholder speaker, every table covers Marta - striking her used to index past `Struck`), PlagueDoctorKit (dead `UnusedPandemicFxRpc` gone; spread-on-death named Contagion*, the ult's heal `ZeroHeal`/`ZeroHealRadius`), GameHud, Bestiary, Codex, DamageSheet, TutorialPanel, DungeonDirector.Tutorial. The IMGUI HUD is the shipping HUD (the old "replace with UI Toolkit at M2" note was stale). 2026-11-25 sweep: comments stripped from ALL 361 scripts (the last commented version is git `d057724`: `git show d057724:Assets/Scripts/<file>` for a removed design note); compiler warnings 24 -> 0 (`python tools/compile_check.py --warnings` lists them; keep it at 0): subclass members that hid base members renamed (Gravewarden/HollowKing `Desperate`, Warden `FuryPace`/`WardenTitles`/`EnterFury`, Mourner `StatueMinWindup`, Ink Lamprey `InkBlindSeconds`, `BossBrain.BossEntranceSeconds`/`PlayEntrance`), per-type `All` registries are `new`, `RequireOwnership` -> `InvokePermission`; 14 dead private methods (old Rain of Arrows and its RPCs, unused draw helpers) and 19 unused fields/constants removed; Mage's switched-off `const bool pyro = false` branch removed. `Core/Prefs` is the only PlayerPrefs access (safe reads with fallbacks, one warning on failure, no empty catches). IMGUI styles: never `new GUIStyle(x) { ... }` inside a draw call (it allocates every frame); use `UiSkin.Derive(base, color, fontSize:, fontStyle:, align:, wrap:)` (cached by everything but colour; give each draw site its own `slot:` so two sites with the same base and options do not share one style; shadows via `UiSkin.ShadowLabel`). `GetComponent<T>() ?? AddComponent<T>()` is wrong on Unity objects: use `TryGetComponent`.

## Build, run, test

Player builds are **release** by default since 2026-10-17 (faster, no "Development Build" stamp; logs still go to Player.log / `-logFile`). Set `DEEPBOUND_DEV=1` for a development build when you need stack traces with line numbers.

Everything is **generated by code** — textures, materials, meshes, prefabs, the scene. Never hand-edit
`Assets/Prefabs`, `Assets/Scenes`, `Assets/Resources/Materials` or `Assets/Art/Generated`: change the generator and
rebuild.

```
# Full build: bake art -> prefabs -> scene -> Windows player at Builds/Deepbound/Deepbound.exe
"/c/Program Files/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.exe" -batchmode -quit -projectPath "$(pwd -W)" \
  -executeMethod Deepbound.EditorTools.GameBuilder.BuildWithPlayer -logFile Logs/game-build.log
grep -E "error CS|warning CS|Player build" Logs/game-build.log | grep -v PackageCache
```

- **If the user has the game open**, Windows locks the exe: set `DEEPBOUND_BUILD_PATH=Builds/DeepboundNext/Deepbound.exe`
  for the build, then `cp -rf Builds/DeepboundNext/. Builds/Deepbound/` once they close it. Check with
  `tasklist | grep -i deepbound`. Never kill their game to rebuild.
- **Smoke test** (headless, the main regression check; it waits on events, so it is robust to new checks; ~100 PASS lines on host, 12 on client, zero FAIL; the client waits until the host carries it back from a soul (or its 34 s run out) and then quits, so two-player checks (voice, rage, soul skull) go in the early "while the client is still connected" block, before the soul skull):
  ```
  cd Builds/Deepbound && L=$(cygpath -w "$PWD")
  ./Deepbound.exe -batchmode -nographics -port 7791 -host -smoketest 40 -logFile "$L\\host.log" & sleep 4
  ./Deepbound.exe -batchmode -nographics -port 7791 -client -smoketest 34 -logFile "$L\\client.log" & wait
  grep -E "FAIL|Exception" host.log client.log; grep -c PASS host.log client.log
  ```
  A watchdog quits with `FAIL watchdog` if the sequence throws — then read the exception above it.
- **Screenshots** (windowed, pops a window — only when the user is not playing):
  `Deepbound.exe -shots <dir> -screen-fullscreen 0 -screen-width 1280 -screen-height 720`. Captures title, class
  screen, lobby, floors 1-3, every newer enemy, chest, pause menu, run summary. Read the PNGs to judge visuals.
- **Boss test**: `-bosstest <dir>` drops the host into each boss arena and logs `[Boss]` mechanic lines.
- **Music check**: `-executeMethod Deepbound.EditorTools.GameBuilder.TestMusic` (batch editor).
- Commit after each verified chunk, with the attribution line the session specifies.

## Layout (Assets/Scripts)

| Folder | What lives there |
|---|---|
| `Art/` | `ArtLibrary` (materials by name), `MeshKit` (box/lathe/batcher), `CharacterArt` (every humanoid), `HumanoidRig` (procedural animation, `RigAction`), `Sfx` (recorded CC0 clips by `Sound`), `TavernMusic` (the band's synthesised songs), `HitFeedback`, `LightningBolt` |
| `Combat/` | `Health` (server-authoritative HP, chill, damage modifiers, `ServerAnyDamaged`), `CombatQuery` (arc/circle/line-of-sight), `Arrows` (server-simulated projectiles + local visuals), `Telegraph`, `TrainingDummy`, `ICrowdControl` |
| `Enemies/` | `EnemyBrain` base (chase, surround, wind-up, poise, backstab, elites), `Archer/Ghoul/Brute/Necromancer`, `BossBrain` base (shared jumpable shockwave: `TryShockwave`/`ShockwaveCooldown`) + `Gravewarden` (f1), `TideLich` (f2), `HollowKing` (f3), `Cardinal` (f4), `Difficulty` (all scaling numbers) |
| `Player/` | `NetworkPlayer` (visuals, view models, spawn placement), `FirstPersonMotor`, `PlayerLife` (downed/revive, dodge, F-use, regen), `KnightKit`, `MageKit`, `IClassKit` |
| `Progression/` | `PlayerProgress` (class, stats, weapon level/path, gear, sigils/ranks, relics, gold, embers, run stats), `Shop` (per-player stock via `Shop.For`) |
| `Loot/` | `LootKind`, `LootTable`, `LootDrop` (shared pickups), `Relics`, `Gear`/`GearItem`/`GearDrop`/`GearEffects` (per-player armour + charm) |
| `World/` | `DungeonLayout` (seeded room graph), `DungeonBuilder`, `DungeonTheme`, `Props`, `Lobby`, `DungeonDirector` (run state machine), `Interactable`, `Chest`, `BloodAltar`, `Breakable`, `SpikeTrap`, `Torch` |
| `UI/` | `GameHud` (IMGUI), `TitleScreen`, `CharacterSelect`, `Minimap`, `PauseMenu`, `RunSummary`, `AudioDirector`, `MenuBackdrop`, `Settings`, `UiSkin` |
| `Networking/` | `NetworkLauncher` (host/join, CLI flags), `SmokeTest` |
| `Editor/` | `ArtBaker` (textures/materials/post), `GameBuilder` (prefabs/scene/player build) |

## How things work (the parts that are easy to get wrong)

- **Authority**: movement is owner-authoritative (NetworkTransform Owner mode); everything else — damage, loot,
  stats, AI — is server-only. Clients send intent via `[Rpc(SendTo.Server)]`; effects go out via
  `[Rpc(SendTo.ClientsAndHost)]`. The server cannot move a player; it asks the owner (`KnockbackReceiver`).
- **Floors are a seed**: `DungeonDirector.Floor` = (nonce/seed, depth); depth -1 is the lobby. Every peer rebuilds
  geometry locally; only the server bakes the navmesh and spawns networked things. `ArenaBuilt` fires on every
  rebuild; players re-place themselves on it.
- **Teams**: `Players`, `Enemies`, `Props`. Anything aimed at Enemies also hits Props (`CombatQuery.Matches`), but
  AI, radar, music and relic procs check `Team.Enemies` explicitly.
- **Damage pipeline**: `Health.ServerDamage` → DEF floor → `IncomingModifiers` in order (dodge i-frames are
  inserted first, then block, relics) → only health actually lost is reported (overkill is not damage).
- **Classes**: every kit is on the prefab; only the kit matching `PlayerProgress.ClassId` acts (`Active` check).
  Add a class = new kit implementing `IClassKit` + `ClassDefinition` entry + `CharacterArt` rig + view model +
  `ClassId` value (append only) + prefab component in `GameBuilder`.
- **Progression (no stat potions any more)**: the class weapon is never found; Embers temper it at the `Anvil`
  (start room, G opens the forge) +0..+5, each level +4 ATT +2 DEX. At +2 you pick one of two `WeaponPaths` per
  class (effects gated in kits by `progress.OnPath(n)` / `Mastered(n)` at +4). Sigils rank Q/E 1..3 at the anvil
  (`AbilityRanks`: `progress.Potency(slot)` x1.3 at rank 2, `CooldownFor(slot)` and `Twist(slot)` at rank 3).
  Gear (`GearDrop`) is rolled per player and only visible to its owner (`CheckObjectVisibility` + visual gate);
  F stows to the pack (since 2026-10-20), X scraps for embers at the anvil. Gear stats are derived from (id, quality, depth).

- **Combos** (`Classes/Combos.cs`): Shatter (heavy hits consume chill x1.5), Exposed (stunned +25%), Distracted
  (taunted, +15% from non-taunters), Blessed (in Consecrate +20%), Aegis Burst (shield broken), Mark spreads on
  kill. All player->enemy damage goes through `Health.ServerOutgoingMultiplier` (GearEffects -> Combos).
- **Anvil also**: refines/attunes worn gear (`Gear.RefineCost/AttuneCost`, `ReforgeRpc`), sets runes (`SocketRuneRpc`),
  melts spare Sigils into embers once Q and E are rank 3. Team interactions: Smoke Screen (`PlayerLife.VeiledUntil`,
  allies in a Rogue's smoke are untargetable) and Inspired (`ClericKit.IsInspired`, beam target +15%).
- **Smoke-test flakiness to avoid**: loot is random, so checks on counts (sigils, runes, gates) must be relative to
  the value before the action, and tests must not reuse an enemy an earlier check stunned/chilled.
- **Relics**: one of each per player; effects live in `Relics` (damage-dealt hook), `PlayerProgress`
  (multipliers, incoming defence, Phoenix) and kits (cooldowns via `CooldownMultiplier`).

- **Game loop** (ten floors since 2026-10-18, see the direction pass above): camp → floor → boss → back to camp with the run intact (`DungeonDirector.NextDepth`,
  `RunInProgress`, `EnterLobby(keepRun)`, `ServerBoard`) → carriage to the next floor. Wipes and the final boss
  end the run (reset). Merchant and anvil live only at camp now (`DungeonDirector.MerchantPosition`, `GearDepth`
  = next floor at camp); class/difficulty only change before a run.

## Sharp edges already hit (do not rediscover)

0. `CombatQuery.Arc/Circle` return a fresh list per call: a hit can trigger another query (thorns, Bellringer's Hauberk) mid-loop; a shared static list threw "Collection was modified".

1. **One NetworkBehaviour/MonoBehaviour per file, file named after the class.** Otherwise Unity cannot serialise it
   onto a prefab and the prefab silently has no script (NullReference at spawn). Runtime-only `AddComponent`
   helpers (e.g. `MeteorFlash`, `HitFlash`) are exempt but keep the rule anyway.
2. **NetworkObject GlobalObjectIdHash** is 0 when `NetworkObject` is added from script; `GameBuilder` re-runs
   `OnValidate` via reflection after saving each prefab. Keep using `SavePrefab`.
3. **URP strips shader variants** no material asset uses — that is why materials are baked assets in
   `Resources/Materials`, never `new Material()` with keywords at runtime.
4. **Environment reflections** are turned down (`RenderSettings.reflectionIntensity = 0.12`): Unity's default sky
   made water look like ice and steel like chrome.
5. **Glow** is HDR emission; above ~2-3x it blows out to white under ACES + bloom. Keep flame/orb glow modest.
6. **Enum values are append-only** where synced or serialised (`StatType`, `LootKind`, `Relic`, `RunPhase`,
   `ClassId`, `SkeletonKind`, `ProjectileKind`, `RigAction`, `Team`).
7. **Esc ordering**: shop/class screen close first; `PauseMenu.OtherMenuOpenLastFrame` stops the same Esc pausing.
8. **No time-scale hitstop**: on a host it would slow the whole server. Use `ConfirmHit` camera kick.
9. **IMGUI view-model and RenderTexture aspect**: draw RTs with an aspect that matches their rect, or heads get
   cropped (the class-select previews hit this).
11. `MeshKit.Lathe` partial sweeps run from +Z toward +X (same sense as Unity yaw), so the gap spans [sweep, 360]. A hood/cowl/open helm faces its opening forward with yaw `180 - sweep/2`; a cloak/ribcage with its gap at the back uses `-sweep/2` (e.g. 170 -> 95). Every hood was built facing backward until 2026-10-16. Bosses never wear a pointed hood over a face (Tide Lich and Cardinal have theirs removed).
14. Perf with `-uncapped` (shots run flag: no VSync/frame cap whatever the player saved; the user's PC is an integrated AMD Radeon and their saved preset is Low), 2026-10-21 on Low: camp road 13 ms, start room 8.6, combat 8.7, boss room 11 (76-116 fps); menus cost more (pause 13, options 18, the guide 24-32, class select 15-23 with its full-res previews) from IMGUI text; the guide caches its measured page (`guideCacheKey`). Low/Medium (render scale 0.7/0.85) upscale with FSR 1 (`urp.upscalingFilter`, sharpness 0.75): visibly crisper at the same cost.
13. Performance (2026-10-17, `[PerfSample]` lines in shots.log = 90-frame means at camp road / start room / combat / boss room, with the top renderer names): there is no occlusion culling, so the player camera's far plane follows the fog (`2.6 / fogDensity`, 45-120 m; 220 at camp). Built characters, critters, torches, braziers and spike beds call `MeshKit.MergeParts`/`MergeRig` (leaf parts under one pivot with the same material, tint, glow and shadow mode become one mesh, owned by `Art/MergedMesh`); new multi-part props should do the same. Leaf parts with extra components are never merged; a merged renderer is named "Merged".
12. View-model point lights a few cm from the hand flood it white; weapon trails via `TrailRenderer` smear with camera turns in first person (use a view-space mesh like the Knight's `Slash`).
10. Python edit scripts: put non-ASCII text (·, —) in a `.py` file via Write, not a bash heredoc — heredoc input
    mangled the escapes once.

## Backlog / ideas not yet built

The user asked (2026-10-14) to stop adding classes for now and grow the game instead. Remaining classes
(Barbarian, Druid, Engineer) only if asked; more cosmetic kinds (there are four: cloaks, patterns, heraldry, auras); UI Toolkit HUD replacing IMGUI; gamepad menus via PadCursor (a pointer, not focus navigation);
balance pass driven by the user's play feedback; GitHub remote (needs the user).
