# Deepbound — production rules we follow

General game-production practice, written down so every new feature is held to it. Each rule
names how Deepbound applies it today.

## 1. Readability before difficulty
Every threat must be readable before it hurts you.
- Every big attack is telegraphed (`Telegraph.Show` circles and lines, wind-up animations whose
  length is the gameplay wind-up). New attacks must use one.
- Show, don't tell: an enemy with a special rule wears it on the body or the world (a ward shell, a
  ghostly body, a glowing weak point, an affix aura, a trail on the floor). A floating word (SHIELDED,
  ETHEREAL, affix tags) is secondary at most, never the only cue. New rules get a body or world cue first.
- Afflictions show as cues on the afflicted player (wisps, tint, posture) that allies can see, with a
  HUD icon for the player it is done to.

## 2. Teach by play, not by manual
- Tips (`UI/Tips.cs`) only for controls, statuses done to you, co-op rescue and rules that kill without a
  tell (`Tips.Essential`), each shown once. Every other mechanic is left for the player to discover
  (Options "Explain every mechanic" turns the rest back on). Do not add a tip outside those groups.
- The floor banner states the floor's rule; the pause-menu Guide is the reference, not the tutorial.

## 3. Feedback for every action ("juice")
- Hits: sound, damage number, camera kick; heavier for crits, headshots and weak points.
- Every kill-worthy moment has a callout (multi-kills, SLICED, INTO THE ABYSS, SHIELD BROKEN).
- If an action has no visible or audible response, it is not finished.

## 4. Counterplay for every punishment
Nothing should only be suffered. Each threat has an answer the player can learn:
- Shields → kick / bash / flank. Ethereal → chill, stun, mark. Curse → kill the Hexer.
- Poison, frostbite, curse → Holy Water. Shockwaves → jump. Tide → high ground.

## 5. Accessibility and comfort
- Options: mouse sensitivity, volume, FOV, **screen shake** strength (0 = off), **damage numbers**
  toggle, **reduce flashing** (dims every `Vfx.Flash`), **tips** toggle, **frame-rate readout**.
- Colour is never the only signal: tags carry words, telegraphs have shapes and sounds.

## 6. Performance budget
- Target 60 fps (16.7 ms). The screenshot run logs `[Perf]` frame time and light counts per view.
- `Art/LightBudget`: lights beyond 42 m are switched off; only the 4 nearest shadow-casters keep
  shadows. New light sources must be children of the level root to fall under it.
- Visual-only effects (motes, shaft dust, pendulums, flames) run only near the camera.

## 7. Stability: test before shipping
- Every feature lands with a smoke-test check (`-smoketest`), and the build ships only with zero
  FAIL lines. A check that fails twice in its last five runs is a bug to log and fix, not a flake.
- Each check sets up its own state (its own foe, a cleared area, a fixed spot) in its own
  `SmokeTest.<Area>.cs` partial, so one check cannot break the next.
- Tests must never touch the player's real save (`TestMode` flags).
- Commit after each verified chunk; the playable build is replaced only when the game is closed.

## 8. Scope and iteration
- Small, complete increments over big unfinished ones, committed one subject at a time.
- Depth over breadth: no new content kind (enemy, room, relic, weapon, class, system, key binding)
  unless the user asks; finish and deepen what exists first (`AGENT_PROMPT.md` Scope).
- Balance numbers are first guesses until the user has played them (the playtest gate); they live
  in one place per system so they are easy to tune.
