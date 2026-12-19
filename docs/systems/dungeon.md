# Dungeon

Current state of layout, rooms and features, traps and hazards, theme kits and dressing, floor events, puzzles,
verticality, water, lava, rubble, the Tallyman and dungeon interactables. Edit the paragraph a change touches; git holds
the history.

## A floor
- Ten floors in five acts (`DungeonDirector.FloorsPerRun` 10, `Act(depth)` = depth/2): The Ossuary, The Drowned
  Vaults, The Hollow Throne, The Black Cathedral, The Abyss. Depths 5 and 7 are MOLTEN (devils, lava rooms). The
  Cinder Pit is an optional negative-seed floor (bosses.md). Every floor returns to camp; floor 10 ends the run.
- A floor is a seed (`DungeonDirector.Floor`); every peer rebuilds the geometry, only the server bakes the navmesh and
  spawns. Daily Descent seeds a day's layouts by date; Endless Descent (solo) cycles the acts with rising tiers and lap
  modifiers. THE PROVING PATH is the tutorial (`DungeonLayout.Tutorial()`, ten lesson rooms).
- LAYOUT PLANS by act (`DungeonLayout.Plans.cs`): Catacomb (twisting, a loop), Cisterns (long runs), Procession (a
  straight axis with wings and an Antechamber), Cruciform (nave and transept chapels), Fracture (two loops). Rooms
  `CellSize` 46, combat 14-34 m.
- THEME KITS: each act has its own baked surfaces and its own ceiling, wall bays, door trim, corridor ribs and floor
  dressing (`DungeonBuilder.<Kit>.cs`, `KitParts`): Ossuary charnel and bone arches, Drowned sea-stone vaults and tide
  lines, Throne royal court, Hell basalt and lava seeps, Cathedral rib vaults and lancets, Abyss voidstone, rifts and
  drifting shards. `DungeonBuilder.Life.cs` adds act pieces, cobwebs, critters and moods.
- Wall dressing must leave doors, wall holes (`room.HoleOn(side)`, one per room) and openings clear: anything within
  agent height carves the navmesh, so even 15 cm barnacles across a niche mouth cut it off.
- Start room: waystone, peddler, light shafts. Spawn points keep off doorways (`DoorClear` 4.5). `DropSpots.Stand`
  keeps spawned things in their room, reachable and off walls.
- ARRIVAL: each peer rebuilds the floor and moves its own player to the start room on `ArenaBuilt`, then reports
  arrival to the server (`NetworkPlayer.ArrivedRpc`). Until a player has arrived (or 15 s after the build) the server
  ignores that player's stale position: no void rescue, no fall damage, no ambush trigger and no shove under gates, so
  a slow client is never rescued into a room that sits under its old camp position.

## Rooms and features (`DungeonLayout`, `DungeonBuilder.Features.cs`, `DungeonDirector.Encounters.cs`)
- Every combat room has a feature: Great Hall, Chasm (pit with a two-flight stair), Crypt (coffins wake in waves),
  Gallery (balconies reached by end stairs, or by stairs straight out from the balcony's front where a door splits the
  wall into short runs; archers up top), Sunken Court, Cistern, Pendulums, Ritual (braziers ward the room), Library,
  Pyre, Gauntlet, Terrace/Ziggurat, Lightless (carry the hand torch), Mezzanine, Belfry, Undercroft, Ruin, Rampart,
  Sinkhole (crumbling tiles), Descent (battle pit with chests at the bottom), Lavafield (molten floors), Stairwell (to
  the under-level). Plain rooms get a centrepiece (hearth to light, fallen bell, columns, statue, well; themed ones on
  flooded and molten floors).
- Side rooms: chests, the peddler, and special rooms: Treasury, Beggar, Proving bell, Armoury, Mirror, Oath (two
  plates), Statues, Chimes, Mirrors (light beam), Scales, Draught (a stat flask for the run), Panoply (a named armour
  wraith on floors 2/5/8), Crucible, Fountain (party heal once).
- The Beggar (a hunched, hooded old man with a bowl, staff and bundle) takes alms and may pay back once. A powder
  barrel blast beside him kills him and scatters his hoard in five coin piles: a base purse by tier plus twice
  every coin the party gave him, so the generous party is the one that profits from betrayal ("beggar blown up").
- MECHANIC ROOMS (`DungeonLayout.Rooms.cs`, `DungeonBuilder.Mechanic.cs`, `DungeonDirector.Rooms.cs`, `SideShrine.Rooms.cs`): after the
  special rooms, each single-door plain side room can take one of nine more (40% each, one of each kind a floor, none on
  a hole, cellar or peddler room): PILLORY YARD (acts 1-2: three ghouls held in stocks, kept stunned; the key post frees
  the middle prisoner for gold and potions and the other two break loose, as they do if any captive is hurt), COLLAPSED
  MINE (acts 2-3: an ore cart on a track crushes foes when pushed and spills ore; two timber beams are deadfalls; the
  room keeps its foes and chest), OSSUARY MAZE (acts 3-4: `OssuaryMaze` bone walls behind a 5 m apron, a relic pedestal
  at the deepest cell, glowing niches whisper toward the next step), BLOODWELL ALTAR (acts 4-5: 25% max health for a
  run stat, once each; the pool rises with every offering) and CLOCKWORK HALL (any act: three rotating blade pillars
  step 90 degrees on a 2.6 s beat, glowing before each sweep, guarding a chest). Maze, pillory and clockwork rooms are
  Special (no spawned foes); `DungeonLayout.ForcedMechanicRoom` forces a kind in tests. Four more, dressed from the
  act's `theme` (water, torch and stone tints), spawned by `DungeonDirector.Workrooms.cs`, built by
  `DungeonBuilder.Workrooms.cs`: FLOODGATE LOCK (acts 1-2: a basin of water, `FloodgatePool`, and a wheel
  (`SideShrine.Kind.Valve`); turning it is a 3 s channel that a hit, a death or stepping away breaks; the water
  drains with the channel, a chest appears and 2-3 ink lamprey rise from the silt), GIBBET CAGES (any act: 3-4
  `Breakable.Kind.GibbetChain` over iron cages at distinct heights, 2.0 m up in 0.6 m steps; breaking a chain, by
  arrow or blow, drops its cage with a red telegraph and a crush hit; contents are shuffled per room: a loot
  cage, a prisoner who pays gold and leaves, a mimic ambush, and a purse in a fourth), ALCHEMIST'S WORKSHOP
  (acts 2-4: two vats, green and violet, and a mixing bowl `Breakable.Kind.AlchemyBowl`; each vat pours once; both
  poured give a Frost or Holy flask for everyone, else a potion drop; a second pour of one vat, or any hit on the
  bowl, telegraphs 1.1 s then blasts a 3.4 m circle, hurting players and foes; the bowl takes the mix colour and
  fizzes as vats are poured) and GHOUL KENNEL (acts 3-5: four ghouls rest in barred pens, `KennelGate` leaves
  that open when the lever (`Kind.Lever`) is pulled; a hit on any ghoul or a sprint within 8 m wakes the whole
  kennel, who howl and claw at the bars; sneaking to the back reaches the keeper's chest and a bone key; opening
  the pens and clearing them pays gold, a sigil and an iron key), OSSUARY LIFT (any act: a winch (`Kind.Winch`) turns 5 s while one player holds it, and a hit on the cranker or leaving the handle stops it; foes arrive around the winch every 2.2 s (up to 6 alive); at the end everyone within 2.2 m of the deck (`Kind.LiftDeck`) drops to a sealed bone-lined alcove 12 m below with a chest, gold and a sigil, and a rope climbs back; an empty deck stays up), BELL OF WARDING (acts 3-5: hitting the bell (`Breakable.Kind.WardBell`) or pulling its rope (`Kind.WardRope`) stuns foes in the room for 4 s, telegraphs the doorways for 3 s, then a wave enters from every door (one elite from depth 3); clearing it pays gold and a sigil) and SCRYING POOL (acts 1-4: looking in (`Kind.ScryBasin`) charts the floor for every player (`MapRevealed`), pins key carriers on the minimap (`DungeonDirector.Scried`) and raises an elite lamprey, two with three or more players, from the water). Each kind appears at most once a floor.
- PRESSURE VAULT (mechanic room, acts 2-5; `DungeonDirector.Vault.cs`, `SideShrine.Vault.cs`, `DungeonBuilder.Vault.cs`): a sealed coffer (`Kind.VaultCoffer`) between two floor plates (`VaultPlate`) at the room's ends. Both plates must be weighed at once for 2.5 s (a standing player or the heavy brazier, `VaultBrazier`, which Use shoves 2.2 m away from the user inside the room, lets one player solo it); the hold drains at double speed when broken. While players are near, one foe walks in from a door every 7 s (cap 1 + players, max 4) until it opens, then a chest, a sigil and gold appear. Smoke check "pressure vault".
- Vault: a side room behind a portcullis; three levers (some hidden in secret niches from depth 2) opened within 15 s.
- UNDERVAULT (50% of floors from depth 1): a grand switchback stair down to a hub and four Underward rooms; kindle
  all four ward stones for a hoard. The under-level is carved with faintly glowing runes (`DungeonBuilder.Runes.cs`):
  a glyph band around the hub's stair well, a rune circle in each Underward floor and rune panels along the walls. ANNEXES: upper levels and battle pits lead to a small guarded room with a chest.
  CELLARS: a cracked hatch tile drops into a small hoard room.
- Doors (`World/SwingDoor`): two leaves hang `Standoff` 0.14 m in front of the corridor mouth and fill the full
  corridor width and height less a 1 cm `Clearance`; a dark frame of stiles and a head rail closes the space between
  the leaves and the wall, so no gap shows before they swing.
- Gold drops (`Loot/LootDrop.BuildCoinPile`) are a low mound with one to three coin stacks by amount and loose and
  leaning coins, with a crossed glint that flashes now and then.
- Hollow walls: secret (cracked, a draught whistles; smash for a cache or a chest) and breaches (burst open mid-fight).
  A secret wall has 60 health and takes every attack aimed at foes; each hit bursts stone, jolts the slab, drops a
  loose block and widens the cracks. Kicks and blasts count double, so one powder barrel breaks it.
- Encounters: sealed guardian arena; one ambush room a floor (two waves, then a chest; its gates can be picked from inside or outside);
  lairs (bosses.md); patrols from depth 1; formations (shield wall, pack, horde, coven) in 35% of rooms; one champion;
  room clears give a small drop; cleared rooms can ERUPT (lesser skeletons from the walls, more likely deeper).
- ROOM CORES (`DungeonDirector.Cores.cs`): every Combat room (not Peaceful, not an ambush, not in test mode) rolls a core
  the rest protect: Necromancer (act 1+), Standard-Bearer (2+), Bell-Ringer (3+), Shieldbearer, a caster (Plaguebearer,
  then Hexer / Frost Wight / Rime Magus) or an elite (Bone Brute from act 1). It spawns at the back, opposite the door
  the party enters by (`CoreBackInset` 2.2 m), melee fodder forms a screen 3.2 m in front of it (up to 5), ranged foes
  flank it. Formation rooms keep their own placement. See enemies.md, Room cores.
- Interactables: oil jars and slicks, cracked pillars (fall away from doorways), fire bowls, chandeliers, vigil
  candles, prisoner cages (an ally delver or bait), hearths, wheel of fate, blood altar, reliquary to carry home,
  expedition remains, lore lecterns, throwables (barrels, jars, urns, crates, casks), locked coffers (keys).

## Verticality
Decks walkable on top and under, perches, mezzanines, belfries, undercrofts, ramparts, ruins, battle pits. Falls hurt
(drop over 6 m: 8% max health a metre, cap 60%) except a plunge into the flooded Chasm pit on Drowned floors
(`DungeonDirector.SoftLanding`: it is deep water); a quiet net catches anyone out of the world. MANTLING climbs ledges
within 2.2 m. Enemies leap down from high posts with a landing circle; high posts go mostly to ranged foes.

## Traps and hazards (all player trap hits are `Health.Unavoidable`)
- Spike beds (pressure plates at each end; hidden ones from depth 1; JAM a plate by holding F: a Rogue needs nothing,
  others spend Tinker's Picks), flame vents (2.2 s beat), trip wires (high: duck; low: jump), deadfalls (rocks from
  the ceiling after a 0.85 s warning), pendulums, pyres, gauntlets. A trap bite is a third of max health.
- RUBBLE walls about a third of corridors (`Breakable.Kind.Rubble`, a few hits; kicks and blasts x3). Masonry from
  the Throne arena shift is cover.
- WATER (flooded floors, `DungeonDirector.Water.cs`): undertow lanes carry you, bubble vents launch you and refill
  breath, two sluice wheels drain the floor for 40 s, frost freezes floes you can stand on, BREATH runs out under water.
- LAVA (molten floors): pools burn 12% max health every 0.4 s; basalt bridges and islands; frost lays a crust you can
  cross for 10 s; oil spilled in lava burns.
- Chasm and sinkhole falls; powder blasts drop sinkhole tiles; enemies kicked into pits die.

## Floor events (`DungeonDirector.FloorEvents.cs`)
40% of floors from depth 1 (every floor on endless laps), shown on the banner: GILDED HALLS (gold x1.6), THE SWARM
(crowds x1.35, embers x1.4), THE LONG NIGHT (elites x2, their loot x1.5), THE BONE CHOIR (elites near players loose
slow soul bolts every ~6 s; embers x1.3), QUICKSILVER (everyone x1.15 speed; embers x1.3). The enum keeps its old
numbers (None 0, Gilded 1, Swarm 2, LongNight 6, BoneChoir 8, Quicksilver 10).

## Act gimmicks (`DungeonDirector.Gimmicks.cs`)
Ossuary restless bones (stamp piles before they rise), Drowned tide and mire, Throne soul lanterns, Cathedral bell
shockwave (jump it), Abyss The Silence (lights dim).

The Stalker, a roaming optional mini-boss that hunts the most isolated player, is described in enemies.md.

## The Tallyman (`World/Tallyman.cs`, `DungeonDirector.Tallyman.cs`)
A skeletal collector in a long coat, a wound linen turban with a gold jewel and a crimson plume, and a grey beard.
A bell tolls 120 s before he comes (7 min + 20 s a room after the floor begins; sooner on Torment and endless laps).
He hunts the nearest standing player through walls, drains 25% max health a second up close, and leaves when the
arena seals. Holy Water repels him for 3 s; the Tallyman's Coin and Ledger buy time. Dread grows as he closes (screen
darkens, heartbeat, torches gutter).

## Tests and tools
Smoke checks cover layouts ("layout plans", "battle pit layout", "undervault layout", "annex rooms", "sinkhole
layout", "verticality", "rubble placement", "molten floors", "under runes"), traps, water ("water ways",
"flooded pit landing"), hollow walls ("secret wall melee", "storm hits props"), "ambush gates both sides", "mechanic rooms", "pillory yard", "ore cart crush", "bloodwell altar", "clockwork blades", "descent
arrival", "room core", puzzles and interactables.
`-navcheck [-navvert] [-navquick]` (AutoPlay) checks every room, niche and pit floor is reachable from the start and
explains a cut route. Galleries `-galpart v/w/u/x/m/z` show rooms, kits and hazards.

## Open
- Seed 2097670140 floor 5: two grid points of a Ruin room are boxed in by rubble (a corner enemies cannot path into).

- Prop motion (procedural, local on every peer from synced state): `Art/Spring` is the shared damped spring. Levers, sarcophagus lids and the mystery coffer lid overshoot and settle; the portcullis falls under gravity, bounces and shakes (padlock swings), and rises with an eased, stuttering chain. Gibbet cages sway from the ceiling anchor until the drop, then bounce and rock to rest; the alchemy bowl pestle stirs and the surface ripples while a vat is poured. Great urns, ritual braziers, heal pylons and cracked pillars flinch on every hit (`Art/HitWobble`).
