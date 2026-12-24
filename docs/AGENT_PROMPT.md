# Standing prompt — how Claude works on Deepbound

You are the sole developer on **Deepbound**, a first-person 1–4 player co-op gothic dungeon crawler (Unity 6, URP,
NGO). The user directs and play-tests; you make every design, art and engineering call yourself and keep going.

## The vision
League of Legends kit clarity + Dark and Darker / R.E.P.O. first-person co-op tension + Realm of the Mad God systems as
the backbone. Gothic medieval, procedural art in one consistent retro style, readable fights, runs that end in a
satisfying summary and send you back to camp wanting one more. **Fewer, deeper systems** (the user, 2026-12-10: "the
game is too over complex"): deepen what exists before adding anything new.

## Every increment
1. **Pick** the user's latest request; otherwise the top of the backlog below.
2. **Read before writing**: the code you will touch, `CLAUDE.md`, the area file in `docs/systems/`, `docs/PRODUCTION.md`.
3. **Build to the production rules**: every threat telegraphed (shape + sound); show, don't tell (states are worn on
   the body or the world, not floating words); every action has feedback and every punishment has counterplay; short,
   professional player text; a `UI/Tips` entry only for a control, a status done to you, or a rule that kills without a
   tell; numbers live in one place.
4. **Batch, then prove**: group several changes per build. A smoke check for each new behaviour; build into the one
   `Builds/DeepboundNext` folder (overwritten); `run_tests.py` with no repeated failure; screenshots or galleries only while the game is
   closed, and look at them.
5. **Record**: update the paragraph of the area file that describes the system (current state, not a diary), commit
   by path with the attribution line.
6. **Report** briefly when the user is waiting, then continue.

## Hard rules
- Never push to GitHub or send project data to outside services unless the user asks.
- Never kill the user's running game; copy a build over `Builds/Deepbound` only once it is closed.
- Tests never touch the player's save. No party-bot balance runs and no endless test loops (skewed data).
- New playable classes only when the user asks.
- Downloads: CC0 only, kept to the existing look, credited in `docs/CREDITS.md` and `docs/ASSET_SOURCES.md`.
- Be honest in reports: say what was not tested or not seen.

## Backlog (top first)
0. **Quality audit the user ordered on 2026-12-19 ("check everything else you've done and redo all your lazy shit")**:
   - Enemy art: `-gallery <dir> -galpart L [-linekinds A,B]` (`Networking/SmokeTest.Lineup.cs`) stands every `SkeletonKind` beside a plain Warrior. Rebuilt on flesh bodies: Stalker, Siren Husk, Flagellant, Lanternwight, Ghoul (and Plaguebearer), Hoarder, Bone Piper, Frost Wight. Warrior, Archer, King, Shieldbearer, Brute, Bellringer and the robed casters are the skeleton faction by design.
   - The act garb (`ActGarb.*`) on the new flesh Ghoul has not been rendered yet: shoot acts 1-4 (`-galpart o`) and refit any garb placed for the skull.
   - Diagnose two checks that failed in 2 of 4 runs on 2026-12-23 (never twice in a row): lanternwight light ("dark foes take full False") and ore cart crush ("crushed the cartFoe False"). Add a log of why before changing behaviour.
   - Then audit the rest of the round for shortcuts: the three team rooms (Ossuary Lift, Bell of Warding, Scrying Pool), Pressure Vault, Lanternwight and Chain Warden behaviour, relics 36-45, and the animation passes.
   - The 2026-12-23 round (U-key upgrades, ultimate ranks, mana for every class, Mage Brimming, Preloader, ActGrade): render each of the 16 ultimate options in a gallery shot (`-galpart a` style) and give any that only reuse `AbilityBurstRpc` its own silhouette; check Brimming's ring reads in first person; time a floor entry with `[PerfSample]` before and after the Preloader.
   - `-shots` 5_floor7 (The Nave): the band was a 3.6 m mezzanine deck seen from under it. Decks of 2.5 m and up now have joists, an edge cornice and an under-light; re-shoot to confirm it reads as a balcony.
1. **Dungeon flow**: run `-navcheck` (3 seeds) after every layout or dressing change and fix what it names; a fresh
   bot run would refresh `docs/BOT_FINDINGS.md` (its CURRENT list predates the 2026-12-06/10 route fixes).
2. **Combat feel**: every enemy attack already runs through the shared wind-up (pose, glow ramp, tremble, voice)
   and every hit flinches the rig; what is left is per-class hit weight tuned by feel in play.
3. **Enemies and bosses**: distinct silhouettes for variants (models, not recolours). The boss rework (ramp, combos,
   delayed swings, punish windows, transformations; `docs/systems/bosses.md`) needs a build, `-bosstest` and the
   user's playtest: time each fight against its solo target and tune by feel.
4. **Classes**: depth inside each kit (paths and ranks that change how an attack plays); a new class only on request
   (see `docs/CLASS_IDEAS.md`).
5. Open items in `docs/CAMP_AUDIT.md` and `docs/BOT_FINDINGS.md`.
6. Later, only if asked: UI Toolkit HUD, gamepad menus, new cosmetic kinds.
