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
- Vault: a side room behind a portcullis; three levers (some hidden in secret niches from depth 2) opened within 15 s.
- UNDERVAULT (50% of floors from depth 1): a grand switchback stair down to a hub and four Underward rooms; kindle
  all four ward stones for a hoard. ANNEXES: upper levels and battle pits lead to a small guarded room with a chest.
  CELLARS: a cracked hatch tile drops into a small hoard room.
- Hollow walls: secret (cracked, a draught whistles; smash for a cache or a chest) and breaches (burst open mid-fight).
- Encounters: sealed guardian arena; one ambush room a floor (two waves, then a chest); lairs (bosses.md); patrols
  from depth 1; formations (shield wall, pack, horde, coven) in 35% of rooms; one champion; room clears give a small
  drop; cleared rooms can ERUPT (lesser skeletons from the walls, more likely deeper).
- Interactables: oil jars and slicks, cracked pillars (fall away from doorways), fire bowls, chandeliers, vigil
  candles, prisoner cages (an ally delver or bait), hearths, wheel of fate, blood altar, reliquary to carry home,
  expedition remains, lore lecterns, throwables (barrels, jars, urns, crates, casks), locked coffers (keys).

## Verticality
Decks walkable on top and under, perches, mezzanines, belfries, undercrofts, ramparts, ruins, battle pits. Falls hurt
(drop over 6 m: 8% max health a metre, cap 60%); a quiet net catches anyone out of the world. MANTLING climbs ledges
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

## The Tallyman (`World/Tallyman.cs`, `DungeonDirector.Tallyman.cs`)
A bell tolls 120 s before he comes (7 min + 20 s a room after the floor begins; sooner on Torment and endless laps).
He hunts the nearest standing player through walls, drains 25% max health a second up close, and leaves when the
arena seals. Holy Water repels him for 3 s; the Tallyman's Coin and Ledger buy time. Dread grows as he closes (screen
darkens, heartbeat, torches gutter).

## Tests and tools
Smoke checks cover layouts ("layout plans", "battle pit layout", "undervault layout", "annex rooms", "sinkhole
layout", "verticality", "rubble placement", "molten floors"), traps, water ("water ways"), puzzles and interactables.
`-navcheck [-navvert] [-navquick]` (AutoPlay) checks every room, niche and pit floor is reachable from the start and
explains a cut route. Galleries `-galpart v/w/u/x/m/z` show rooms, kits and hazards.

## Open
- Seed 2097670140 floor 5: two grid points of a Ruin room are boxed in by rubble (a corner enemies cannot path into).
