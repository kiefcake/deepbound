# Session hand-off (2026-12-06)

You are picking up the "100 unique models" batch. Work through the steps in order; each ends on a **Done when** line, and a step is finished only when that line is true. Everything about the models themselves (what exists, the code, the rules, the planned looks) is in `docs/systems/models.md`: read it before step 3.

## Steps

1. **Check the machine.** Run `tasklist | grep -i deepbound`. An entry you did not start means the user is playing: leave it running and hold windowed runs (gallery, shots) until the list is empty.
   Done when you know whether windowed runs are possible.

2. **Land what is already built.** The batch is uncommitted and its new files are untracked (State below).
   - `python tools/compile_check.py`.
   - Strip comments and placeholders from every `.cs` file in the State list (`python tools/strip_comments.py <files>`), then compile again.
   - One build to `Builds/DeepboundNext3` (Commands).
   - `python tools/run_tests.py --build Builds/DeepboundNext3`. A single failing check is a likely flake: rerun the same build once. A check that fails twice is real: fix it and rebuild.
   - Commit by path: the State files, without `Assets/Scenes/Deepbound.unity` and `Assets/Resources/PerformanceTestRun*.json`.
   Done when the run is green ("model library" 99 of 99, zero FAIL) and `git status` lists no untracked `.cs` files.

3. **Rebuild the 24 enemy act looks** from the planned-looks table in `docs/systems/models.md`, one act at a time, splitting `ActGarb` into partials.
   Done when every kind x act changes at least two silhouette regions, each has front, bust and back renders you have looked at, and "model library" still passes.

4. **Build the feat unlocks** to the user's four rules in `docs/systems/models.md` (Feat unlocks), picking the feats from `docs/UNLOCKS_BRAINSTORM.md`.
   Done when each feat item shows blacked out as "???" while locked, unlocks only for the player who did the feat, has no price, and a smoke check earns one.

5. **Build the wall pieces**, about 6 a kit, placed by the rules in `docs/systems/models.md`.
   Done when every kit's rooms carry them on their walls, each piece is in "model library" and the gallery, and a render of each kit shows them in place.

6. **Fix the gallery's foe framing** (`SmokeTest.ModelLineup`, `BoundsOf`).
   Done when the foe shots fill most of the frame.

7. **Close out.** Compile check and comment strip of every touched file; one build; one green test run; `-galpart o` renders of every new or changed model, looked at and iterated; one dense entry per finished system in `docs/systems/models.md`; commit with the trailer below; delete this file in that commit.
   Done when `git status` is clean apart from the scene and perf files and this file is gone. Pushing is the user's call.

## State (end of 2026-12-06 session)

- Last commits: `74eba4c` (layout plans, floor kits, arena shifts) and `efee4d0` (CLAUDE.md split into `docs/systems/`). Everything below is uncommitted.
- New files: `Assets/Scripts/Art/ActGarb.cs`, `Art/Dressing.cs`, `Art/TrinketArt.cs`, `Player/PetCompanion.Breeds.cs`, `World/DungeonBuilder.SetPieces.cs` with `.Crypt.cs`, `.Court.cs`, `.Deep.cs` (each with its `.meta`); `docs/systems/models.md`; `docs/UNLOCKS_BRAINSTORM.md`; this file.
- Modified: `Enemies/EnemyBrain.cs` (garb call), `Enemies/LairBrain.cs` (`EchoHits`, TestMode only: names the hit that shatters a Mirror Nun copy), `Networking/SmokeTest.cs` (model library, `ModelLineup`), `Player/NetworkPlayer.cs`, `Player/PetCompanion.cs`, `Player/PetPerks.cs`, `Progression/Cosmetics.cs`, `UI/Wardrobe.cs`, `World/DungeonBuilder.Theme.cs`, `tools/run_tests.py`, `CLAUDE.md` (hand-off pointer, models row).
- `Builds/DeepboundNext3` was built at 06:51, before the pet cut. Its last run: "model library" 111/111 under the old count; "debuff foes" ("toll silences") and "water ways" ("tossed") failed once each, both outside this batch, so likely flakes; "lair keepers" passed.
- Since that build, the pet cut, the jelly's return and the snail's removal compile but are untested.
- Renders of the fixed set pieces, trinkets and the act-1 ghoul are in `Builds/gallery_models` (sheets in `sheets/`), not yet looked at.

## Commands (from `Deepbound/`)

- Build: `DEEPBOUND_BUILD_PATH=Builds/DeepboundNext3/Deepbound.exe "/c/Program Files/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.exe" -batchmode -quit -projectPath "$(pwd -W)" -executeMethod Deepbound.EditorTools.GameBuilder.BuildWithPlayer -logFile Logs/game-build.log`. Build only to Next3 (Next2 is the user's). The log still prints "-> Builds/Deepbound"; confirm by the timestamp of `Builds/DeepboundNext3/Deepbound_Data/Managed/Assembly-CSharp.dll`.
- Tests: `python tools/run_tests.py --build Builds/DeepboundNext3` (log `Builds/DeepboundNext3/host.log`).
- Gallery: the `-galpart o` command in `docs/systems/models.md`.
- Commit trailer: `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. The repo is public: commit locally and leave pushing to the user.
