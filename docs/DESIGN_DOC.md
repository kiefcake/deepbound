# Deepbound design

First-person 1-4 player co-op gothic dungeon crawler for Steam. The current design in one page; each area's detail is
in `docs/systems/`. Edit a line when a decision changes; git holds the history.

## Vision
- League of Legends kit clarity: every ability has one job, one silhouette and a readable tell.
- Dark and Darker / R.E.P.O. first-person tension: dim halls, sounds through walls, enemies that notice you.
- Realm of the Mad God systems as the backbone: a run of stat growth, loot tiers and a hard reset.
- Fewer, deeper systems (the user, 2026-12-10): when a system overlaps another, cut it and deepen what remains.
- Show, don't tell: states are auras and body cues, tips only for controls and lethal rules.

## Decisions in force
| Area | Decision |
|---|---|
| Players | 1-4, group first, solo possible. Enemy health and numbers scale per player and rescale mid-floor. Friendly fire off. |
| Netcode | NGO; Steam P2P lobbies and invites, address play as a fallback. Server-authoritative damage, loot and AI. |
| Art | Procedural meshes and textures in one style, CC0 models and sprites where they fit; a retro gothic pixel pass. |
| Audio | CC0 recordings only; the tavern band's tunes are original and synthesised. |
| Run | Ten floors in five acts of two (Ossuary, Drowned Vaults, Hollow Throne, Black Cathedral, Abyss). The first floor of an act ends at its opening guardian, the second at the act's master; the Unsung ends floor 10. The Abyss needs the four seals. |
| Camp | Castle Ravenhold between every floor: trade, the smithy, quests, the tavern and pastimes. The carriage leaves when everyone is seated. |
| Death | Downed, not dead: an ally revives (hold F) or drags you; bleeding out leaves a soul skull to carry back. All down = the run ends. |
| Reset | Everything from a run resets. Cosmetics, deeds, records, journal pages, bestiary sketches and camp memory stay. |
| Classes | Knight, Mage, Cleric, Rogue, Ranger, Flagellant, Plague Doctor, Gaoler. Every class spends MANA (2026-12-10). New classes only when the user asks; ideas in `docs/CLASS_IDEAS.md`. |
| Combat | Melee winds up and swings an arc; blocks, dodges with perfect-dodge counters, kicks. Arrows and knives drop; player shots lose damage past 45% of range. No hitstop (camera kick instead). |
| Growth in a run | Stat potions, the class weapon tempered with embers (+10, a path at +2 mastered at +4, edges), Q/E ranks with a behaviour choice each rank, gear per player, relics, curios and keys, heirloom weapons. |
| Rewards | Gold and embers shared by default (host can switch to finders keepers); gear is rolled per player. |
| Scope | No new content kinds (enemies, rooms, relics, weapons, classes, systems, key bindings) unless the user asks (2026-12-25); deepen and finish what exists. The user playtests after every three batches or any change to how a fight plays. |
| Difficulty | Normal, Hard, Nightmare, Torment (after a full descent); Daily and Endless modes. |

## Cut on purpose
Runes, refine/attune, Warden's Ingots, shrine bargains and most floor events (2026-12-10, too much overlap); the mana
potion (2026-11-22); per-class resources (2026-12-10, now mana); synthesised sound effects (2026-11-01).
