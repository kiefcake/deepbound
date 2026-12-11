# Bosses

Current state of guardians, Wardens, lairs, arenas, phases and telegraphs. Edit the paragraph a change touches; git
holds the history.

## Who ends each floor
Ten floors in five acts. The first floor of an act ends at its WARDEN (`Enemies/WardenBrain`), the second at the act's
master (`bossPrefabs[act]`). Floor 10 is the Unsung.

| Act | Warden (floor) | Master (floor) |
|---|---|---|
| 0 The Ossuary | Marrowgut (1) | Gravewarden (2) |
| 1 The Drowned Vaults | the Drowned Knight (3) | Tide Lich (4) |
| 2 The Hollow Throne | Sir Aldous Vane, promoted (5) | Hollow King (6) |
| 3 The Black Cathedral | the Choirmaster, promoted (7) | Pale Cardinal (8) |
| 4 The Abyss | Gorr (9) | The Unsung (10) |

- Gravewarden: shield (frontal x0.25, an opening after each Mace Sweep), charge into walls (a Knight's raised shield
  stops it), Shield Quake, Grave Rend, Last Stand.
- Tide Lich: volleys, frost pools, blink, Tidal Surge, Maelstrom, survival spiral.
- Hollow King: cleave, slam, Royal Guard, Crown's Judgement (shared slam), Crown of Blades, DECREES (BE STILL /
  BEGONE).
- Pale Cardinal: Toll of the Bell shockwave, Judgement pillars, wraith choirs, Excommunication brand, Last Rites,
  Final Hymn.
- The Unsung: Dirge rings, Grasping Dark, Seal Wardens (Mourners), The Silence, ECHOES of the four masters, The Last
  Morning with the ECLIPSE (stand in a Pool of Dawn). Each missing Seal (champions of acts 0-3) adds 15% health.
- Wardens have a second move below half. Marrowgut and the Drowned Knight have two gates (66%, 33%); Sir Aldous Vane,
  the Choirmaster and Gorr are promoted: three gates (75%, 45%, 20%) with named movements. Gorr's are Rot Rising
  (spit spiral), Rot Bloom (four waves of eruptions telegraphed at every player's feet, each leaving a rot pool) and
  Fury.
- Vharoth guards the CINDER PIT (an optional negative-seed floor reached by an Ember Rift on floors 5-8; lava pools;
  imps, ember race, seeker mines, Furnace Heart).

## Lairs (`World/DungeonDirector.Lair.cs`, `Enemies/LairBrain.cs`)
Acts 0-3, 60% of floors: a plain combat room that seals on whoever walks in when the sleeping keeper wakes (within
7.5 m); the gates lift once all inside are down or the keeper dies (chest, deed). Keepers: MOTHER MARROW (cocoon while
knitters live), the LANTERN FISHER (lure, bite, surface, reel), the TWICE-CROWNED (king and shadow; only the crowned
one can be hurt, the crown leaps every 4.5-6.5 s; the crown is matte gold with lit tines, a turning halo of motes and
its own light so it reads across the arena; Exchange, Twin Charge), MOTHER VEYLE (mirror copies that backlash,
Penance beam, Confession ring). Heal pylons feed only the arena guardian, never a lair keeper.

## Shared boss machinery (`Enemies/BossBrain.cs` and partials)
- Bosses sleep and take no damage until the whole standing party is inside; the arena seals on `AllStandingInside`;
  an intro card names the boss, epithet and hint.
- PHASES: `PhaseGates` (HP fractions) clamp damage at the next gate until the phase begins; stances Transition,
  InvulnerableWhile(wards), Survive(seconds), Armored. Hits of `KillDamage` 1e5+ skip everything (tests).
- TELEGRAPHS (`Combat/Telegraph`): circles, lanes and cones with a fill, a sweep edge and a landing flash; enemy ones
  are always red. `Difficulty.Tell(depth)` shortens tells with depth. Every telegraph has a body cue (`Art/BossWindup`
  Gather) and a sound. Boss swings lock their direction at the start of the wind-up (dodgeable up close).
- HUNTS from depth 1: predicted-feet circles and lance fans; quick shots at kiting parties; DASHES (charge, shield
  charge, blink, leap) at far targets; REPULSE if hugged for 3 s; shockwaves you must jump.
- STAGGER: weak points, stuns, kicks and bashes fill a meter; full = BROKEN for 3.5 s (x1.5 taken, patterns cut).
- SHARED DOOM (party of 2+): a ring under one player; its damage is split among everyone inside.
- CRUSHING BLOW skips block and shields; CHAIN drags a player to the boss. `LoneCatchUp` keeps a lone survivor's fight
  fair.
- ARENA SHIFTS (`DungeonDirector.ArenaShift.cs`): the arena itself changes by act every ~24 s, escalating at 66% and
  33%: Graves (Ossuary), Surge wave with one gap (Drowned), falling Masonry that leaves cover (Throne), lava
  Fissures (Pit), hunting Searchlights (Cathedral), Voidfall cells (Abyss).
- Boss arenas have layouts (Colonnade, Dais, Ruins) and quirks (heal pylons, ballistas, chandelier, sanctum).
- Death: a column of light, torches gutter, "<NAME> FALLS"; the GRAVE LIFT cage then carries the party to camp.
- BOSS PRACTICE: from Corwin's carriage panel (host, camp, no run), any beaten guardian at 60% health and damage, no
  loot.

## Tests
`-bosstest <dir>` (windowed) drops the host into each arena and walks every gate; smoke checks "boss stagger", "boss
swing locked", "boss hunts", "shared doom", "arena shifts", "lair keepers", "boss chain and crush".

