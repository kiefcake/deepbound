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
- OCCUPANCY (`World/Occupancy.cs`): one footprint registry per floor, reset in `BuildLocal` before the builder runs. The
  reset reserves layout zones from the seed (centrepieces and niche mouths as hubs, feature spots, rubble walls, cellar
  hatches, the spawn and peddler, and the device parts of puzzle rooms: chime plates and bell posts, watcher statues and
  sigil, scale pans, every mirror-grid cell from source to crystal, and the pressure vault's coffer, both plates, the
  brazier and its straight slide lane to each plate), so every peer builds the same dressing. Batched dressing has no collider of its own
  against other batched dressing, so the builder registers each piece as an oriented box at its true extent
  (`DungeonBuilder.Footprints.cs`): set pieces, wall pieces, theme pieces, act extras and props are measured once by building
  them into a hidden batcher and reading the mesh bounds; furniture models use the model's footprint; wall bays, pillars and
  the crypt altar are put down as fixed boxes. A piece whose box meets a reserved zone or an earlier box is skipped
  (`Occupancy.Take`; corner furniture falls back to a crate heap, which is skipped too if it does not fit). The corner
  table stands flush in the corner along one wall (`CornerTable`, sized from the model) with its stool clear in front, so no
  pocket is left behind it; the book set, plate and goblets sit apart along the top by their real sizes, and an item
  that does not fit is left off. The corner statue's moss rocks sit just off the front of its plinth. Free-standing
  braziers in decks, ruins and ziggurats hold a 0.7 m foot, so nothing spawns into them. Ruin rubble is left out where it would leave less than 1.3 m to the walls, a ramp or another
  raised block (`RubbleLeavesPass`). Crate and
  barrel heaps space their pieces by the models' real sizes (`CrateHalf`, `BarrelStep`); the top crate sits on the big
  one only when its footprint fits on the big crate's narrowest top. When the O gallery asks (`DungeonBuilder.Recording`,
  off in play) the builder also keeps each skipped piece's build as a ghost (`Ghosts`) and the real box of every part
  inside a group (heap crates and barrels, table, stool and tabletop items, commode and candles, statue and rocks; `Parts`). Corridor ribs,
  corridor clutter and molten boulders use circles. Server spawns (chests via `DropSpots.ClearForChest`,
  breakables via `SpawnBreakable`, triptychs, altars, wheels, levers, candles, cages, pages, remains, reliquaries,
  every enemy spawn through `Spawn`/`SpawnEntering`) ask `Occupancy.Place`, which keeps the wanted spot if it is
  free (no registered footprint or dressing box, live interactable or live enemy, no collider in the lifted core capsule or skirt box
  up to the piece's height, not in lava or a doorway mouth, ground below) and otherwise searches rings outward on the
  navmesh, then the room, then without hub and spot rules, then without the door rule. Once the server has baked the navmesh (`Occupancy.NavMeshReady`; build-time dressing never uses it, so every peer builds the same floor), every accepted spot must have a complete navmesh path from a floor-level point inside one of the room's doors (`Occupancy.Joined`), so nothing is placed in a pocket the doors cannot reach; a wanted spot that is itself cut off (a plinth top) is searched at the room's floor height, and when no reachable spot is left the search ignores the door rule before it gives up, so a group never collapses onto one fallback point (those spots are logged in `Occupancy.Unjoined`, refusals counted in `Occupancy.JoinRefusals`). The wall test covers the body's full height, so a grown foe also clears low ceilings and beams. A breakable that is only
  dressing is left out when even the last search finds no clear spot or only a reserved feature spot, or when its built
  body (`Occupancy.Looks`, the mesh bounds in its own frame; the O scan judges compact things by this same box) meets a dressing box, a foot or an interactable; a kept
  breakable registers that body as a box, so later spawns keep off its true size (all recorded in `Occupancy.Refused`); heal pylons always spawn. Free-placed pieces (urns,
  altar, fate wheel, side-room chest) respect feature spots; designed pieces on feature spots (vault and annex
  chests, devices) keep their spot unless blocked. Crypt coffin spots keep `CoffinSpacing` 2.7 m apart; each coffin tries
  slides toward the room centre and sideways along its wall until its full body (plinth and lid) clears colliders and
  dressing boxes, and a coffin with no clear slot is left out. Foes are placed with the prefab's radius, then settled
  again after spawning with their own size-scaled capsule (and again after an elite, champion or room-core growth), and
  never under a hanging lurker. A room foe with no clear seat at all (`Occupancy.TryFoe`, at the prefab's own radius and
  capsule height, free of foes, props, walls and lava) is not spawned, and a room foe, room core or vault guard that
  settling cannot clear once its body is spawned or grown (elite, core) is despawned again (`LeaveOut`, counted in
  `FoesLeftOut`), so a small, crowded annex never stacks foes on one spot; the annex chest spot holds 1.1 m. A high-ground archer, hexer or rime magus takes its ledge only when the ledge has a clear
  seat at that height (`Occupancy.Perch`), else another free ledge in the room; with none free the spawn moves to a ground
  spawn point and keeps its usual foe, so two never share one ledge. While a floor is being seated foes also keep off reserved feature spots, so devices spawned
  later find their spot clear. Interactables with a box collider (ward stones, chests) count as oriented boxes, not circles.
  A room core's screen and flank slots go through `Occupancy.Seat` within three rings of the wanted slot, so the screen
  still stands in front of its core; a foe with no clear slot nearby stays where it settled. A foe that settling cannot
  clear is recorded in `Occupancy.Refused` with the blocker kind (props, foes, lava, walls, void). The fate wheel needs a clear wall box; the
  side-room chest takes a wall with no door. Every networked solid (chests, breakables, altars, coffins, stones) carries a
  non-carving `NavMeshObstacle`, so walking foes steer round it; idle strolls, patrol stops and patrol formation slots
  that would put a foe's body in dressing fall back to the clear route point (`Occupancy.Walled`).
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
  flooded and molten floors). `docs/ROOM_IDENTITY.md` compares every room type on shape, height, light, landmark, sound
  and what the player does; a room must differ from its nearest neighbour on three of them.
- SHAPED ROOMS (`DungeonLayout.Masonry.cs`, drawn by `DungeonBuilder.Masonry.cs`, dressed by `DungeonBuilder.Halls.cs`,
  `.Courts.cs` and `.Shrines.cs`): twenty rooms are cut by stone listed in `Room.Stonework` (wall, pier, column, parapet, rack, cut corner, overhead mass, iron grille),
  each with a footprint and a low and high edge. `DungeonLayout.Blocked(room, p, pad, low, high)` is the one test for it:
  enemy spawns, currents, niches, torches, bays, wall bands (`WallRuns`), light shafts and `ClearFloor` all ask it, and
  `Occupancy.Reset` reserves whatever stands lower than head height. New stone goes in that list, never straight into a
  batcher, or props and foes will be placed inside it.
  A collider is only a skin, so the floor inside tall stone would bake as walkable: `DungeonLayout.Hollows` lists every
  raised block and masonry piece a foe could stand in and `MarkHollows` marks their insides Not Walkable. Gallery
  `-galpart R` logs `hollows floor N` with any that still hold floor.
  - Great Hall: 34 x 24 m along its doors, a 13 m nave between piers and arches, 5.2 m aisles outside. The act's ceiling
    is built on `hallNave`, a stand-in room as wide as the nave.
  - Crypt: 22 m, 4.7 m high, four squat piers with low arches, four coffins a wall in bays between stub walls.
  - Ritual: octagon; the three braziers stand in a rotunda of eight columns with waist-high walls on four sides.
  - Pyre: a cross 11 m high with a roofed 3.2 m cell in each corner, out of reach of the eruption; hood over the fire.
  - Lightless: a 3 x 3 warren. Each gap (`Room.Gaps`) has an arch, pale jambs and a candle each side, so it shows by torchlight. A spanning tree of gaps joins every cell and two more gaps make loops; the chest is in a far corner cell.
  - Terrace: three full-width steps of 1.3 m up a wall that faces a door. When the only doors face each other the room is a
    32 m wide valley with a bank on both sides (`Raised` then holds three steps per bank). Stairs climb the middle in
    one line between braziers, two more flank the first step, and spaced merlons edge each step.
    `Tread(room, step)` is the open part of a step. With doors on all four sides the room is a Ziggurat.
  - Rampart: a 3.6 m curtain wall across the way in, its lit gate facing the door; the wall-walk runs over it, both stairs are behind it.
  - Proving: octagon with a ring wall, open to the front and back. Dark Mirror: 8 x 20 m gallery of tall mirrors.
    Armoury: 14 x 18 m, 4.7 m high, two staggered racks. A side room whose secret niche no longer fits moves it
    (`MoveHole`), or takes the next special if no wall is free.
  - Sunken Court and Sinkhole: `RoofWalk` hangs stone over the walk from 4.5 m to the roof, so only the middle rises. They
    take no kit ceiling (`OpenCourt`) and carry their own light shaft (`OwnShaft`). The court's arcade follows its edge.
  - Cistern: 24 m, 5 m high, 16 columns on a grid that leaves the door lanes clear; stepping stones skip the columns.
  - Pendulums: 16 x 30 m along its doors, four gates with a blade 1.3 m behind each.
  - Gallery: 20 x 32 m along its doors, balconies 3.8 m up on the long sides. Mezzanine: piers and arches under the deck's edge,
    on the wall facing a door where it can. Chasm: a pair of pylons at the head of each bridge, and
    in about half of them one or two archers' perches in the corners of the rim (`AddPerches`, shared with plain rooms). Set pieces, wall pieces and boulders keep off every ramp and its foot (`OnRamp`).
  - Crucible: 14 x 17 m, a hearth under a chimney mass and a fire channel down each side. Treasury: 14 x 18 m, 4.7 m high,
    iron bars with an open gate between the hall and the chests. Beggar: 14 x 18 m chapel, back corners cut into an apse,
    four broken columns. Draught: a 12 m octagon 14 m high.
  Checks: smoke "room shapes" (80 floors: every shaped room rolled, floor in one piece, no foe or fixture in stone, a
  second build identical). Gallery `-galpart R -roomdepths 1,4,6` shoots each from the door, the side, the back and upward.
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
  MINE (acts 2-3: an ore cart on a track crushes foes when pushed and spills ore; the crush sweeps the whole stretch
  the cart covered each frame, so a fast cart or a frame hitch never skips a foe, and hits foes within 1.6 m of the
  track's height; two timber beams are deadfalls; the room keeps its foes and chest), OSSUARY MAZE (acts 3-4: `OssuaryMaze` bone walls behind a 5 m apron, a relic pedestal
  at the deepest cell, glowing niches whisper toward the next step), BLOODWELL ALTAR (acts 4-5: 25% max health for a
  run stat, once each; the pool rises with every offering) and CLOCKWORK HALL (any act: three rotating blade pillars
  step 90 degrees on a 2.6 s beat, glowing before each sweep, guarding a chest). Maze, pillory and clockwork rooms are
  Special (no spawned foes); `DungeonLayout.ForcedMechanicRoom` forces a kind in tests and places it before the special rooms. In play they are rare: the special
  rooms, the cellar and the Draught usually leave no plain side room free. Four more, dressed from the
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
  the pens and clearing them pays gold, a sigil and an iron key), OSSUARY LIFT (any act: the winch (`Kind.Winch`) is mounted on the deck's back edge (`DungeonLayout.LiftWinchBack`), so the cranker rides too; cranking takes 5 s in all and a ratchet keeps the progress (`SideShrine.Wound`): a hit on the cranker or leaving the handle stops it with a pawl clack, the drum and counterweight hold where they stopped, and cranking again resumes; a wave of 1-3 foes rises 5.5 m around the deck at each of three marks of the crank (`LiftWaveMarks` 15/50/80%), so the total is bounded; at the end the cranker and everyone within 2.2 m of the deck drop to a sealed bone-lined alcove 12 m below with a chest, gold and a sigil, and a rope climbs back toward the room's front. The team answer is to guard the cranker's back; solo, crank between kills), BELL OF WARDING (acts 3-5: hitting the bell (`Breakable.Kind.WardBell`) or pulling its rope (`Kind.WardRope`) stuns foes in the room for 4 s, telegraphs the doorway for 3 s, then a wave of 2 + players (+1 from depth 6) enters through it (one elite from depth 3), sealing the party's only exit; only killing the whole wave pays gold and a sigil, and a floor change cancels a pending payout) and SCRYING POOL (acts 1-4: looking in (`Kind.ScryBasin`) charts the floor for every player (`MapRevealed`; the minimap also reads `DungeonDirector.Scried`, so a player who joins later sees the chart), pins key carriers on the minimap (`DungeonDirector.Scried`) and raises an elite lamprey, two with three or more players, from the water). Each kind appears at most once a floor. Mechanic-room state (captives, floodgates, bowls, kennels, lifts, bells, pools, vaults) is cleared with the floor (`ResetMechanicRooms`).
- PRESSURE VAULT (mechanic room, acts 2-5; `DungeonDirector.Vault.cs`, `SideShrine.Vault.cs`, `DungeonBuilder.Vault.cs`): a sealed coffer (`Kind.VaultCoffer`) between two floor plates (`VaultPlate`) at the room's ends. Both plates must be weighed at once for 2.5 s (a standing player or the heavy brazier, `VaultBrazier`, which Use shoves 2.2 m away from the user inside the room and which seats onto a plate's seal when a shove ends within 1 m of it, lets one player solo it); the hold drains at double speed when broken. Plates and the lift deck have no solid body, so a player can stand on the seal; each plate thunks down and creaks up as it is weighed and released. While a player is in the room, one foe walks in from the door every 7 s (cap 1 + players alive, max 4; at most `VaultTrickleBudget` = 2 + 2 x players in all, so the vault cannot be farmed) until it opens, then a chest, a sigil and gold appear. The server spawns the vault only when the coffer and both plates stand on walkable floor (at most 0.3 m off), both plates can be walked to from the coffer, and the brazier (searched up to 1.35 m from its spot) has a clear NavMesh line to at least one plate; otherwise the vault is left out with a warning, so a vault in play is always solvable. Smoke checks "pressure vault", "vault trickle budget".
- Vault: a side room behind a portcullis; three levers (some hidden in secret niches from depth 2) opened within 15 s.
- UNDERVAULT (50% of floors from depth 1): a grand switchback stair down to a hub and four Underward rooms; kindle
  all four ward stones for a hoard. The under-level is carved with faintly glowing runes (`DungeonBuilder.Runes.cs`):
  a glyph band around the hub's stair well, a rune circle in each Underward floor and rune panels along the walls. ANNEXES: upper levels and battle pits lead to a small guarded room with a chest.
  CELLARS: a cracked hatch tile drops into a small hoard room.
- Doors (`World/SwingDoor`): the door sits `Standoff` 0.14 m in front of the corridor mouth inside its own doorcase
  (0.18 m posts, a 0.28 m head and a stone sill, 0.35 m deep, running back into the mouth), and two leaves hinge on the
  posts and fill the case less a 1 cm `Clearance`, so no gap shows before they swing. `SwingDoor.For(theme.Kit)` picks
  the style: Crypt (Ossuary and every other kit: oak planks, scroll strap hinges, ledged and braced back, skull
  keystone), Bound (Drowned: iron bands and bolts on both faces, grille hatch, two knockers), Royal (Throne: panelled
  and gilt, crest with a gem) and Infernal (Cathedral: ember-lit seams, thorn hinges, spiked cross straps, fanged
  head). The theme's masonry surround stays outside the opening and above the leaf sweep (the Drowned arch's raised
  grille teeth end 4 cm above the leaves' top edge). Doors have no colliders.
- Gold drops (`Loot/LootDrop.BuildCoinPile`) are a low mound with one to three coin stacks by amount and loose and
  leaning coins, with a crossed glint that flashes now and then.
- Hollow walls: secret (cracked, a draught whistles; smash for a cache or a chest) and breaches (burst open mid-fight).
  A secret wall has 60 health and takes every attack aimed at foes; each hit bursts stone, jolts the slab, drops a
  loose block and widens the cracks. Kicks and blasts count double, so one powder barrel breaks it.
- Encounters: sealed guardian arena; one ambush room a floor (two waves, then a chest; its gates can be picked from inside or outside);
  patrols from depth 1; formations (shield wall, pack, horde, coven) in 35% of rooms (a coven is a Brute, a Necromancer, then Rime Magi, Hexers and Bone Pipers); one champion;
  room clears give a small drop; cleared rooms can ERUPT (lesser skeletons from the walls, more likely deeper).
- ROOM CORES (`DungeonDirector.Cores.cs`): every Combat room (not Peaceful, not an ambush, not in test mode) rolls a core
  the rest protect: Necromancer (act 1+), Standard-Bearer (2+), Bell-Ringer (3+), Shieldbearer, a caster (Plaguebearer,
  then Hexer / Rime Magus) or an elite (Bone Brute from act 1). It spawns at the back, opposite the door
  the party enters by (`CoreBackInset` 2.2 m), melee fodder forms a screen 3.2 m in front of it (up to 5), ranged foes
  flank it. Formation rooms keep their own placement. See enemies.md, Room cores.
- Interactables: oil jars and slicks, cracked pillars (fall away from doorways; only under roofs above 5.5 m), the blood altar (mid-wall away from the doors, else beside one: `AltarSpot`), fire bowls, chandeliers, vigil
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
  cross for 10 s; oil spilled in lava burns. Pool beds are baked as the navmesh area "Lava" (cost 4): devils
  (`EnemyBrain.WadesLava`: Imp, Fiend, Tormentor, Sunderer) wade but prefer the bridges, every other foe keeps to rock.
- Chasm and sinkhole falls; powder blasts drop sinkhole tiles; enemies kicked into pits die. `CrumbleFloor` tiles sit at the room's floor height under each tile (`DungeonLayout.FloorY`, so a tile on a Descent tier sits on that tier), and a player counts as standing on a tile from 0.6 m below to 1.2 m above it; the "crumbling floor" smoke check teleports onto the tile at that height.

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
arena seals. Holy Water repels him for 3 s; the Tallyman's Coin buys time. Dread grows as he closes (screen
darkens, heartbeat, torches gutter).

## Tests and tools
Smoke checks cover layouts ("layout plans", "battle pit layout", "undervault layout", "annex rooms", "sinkhole
layout", "verticality", "rubble placement", "molten floors", "under runes"), traps, water ("water ways",
"flooded pit landing"), hollow walls ("secret wall melee", "storm hits props"), "ambush gates both sides", "mechanic rooms", "pillory yard", "ore cart crush", "bloodwell altar", "clockwork blades", "descent
arrival", "room core", puzzles and interactables.
`-navcheck [-navvert] [-navquick]` (AutoPlay) checks every room, niche and pit floor is reachable from the start and
explains a cut route. Galleries `-galpart v/w/u/x/m/z` show rooms, kits and hazards.

## Open
- Seed 2097670140 floor 5: two grid points of a Ruin room are boxed in by rubble (a corner enemies cannot path into). `RubbleLeavesPass` should cure it; confirm with -navcheck.

- Prop motion (procedural, local on every peer from synced state): `Art/Spring` is the shared damped spring. Levers, sarcophagus lids and the mystery coffer lid overshoot and settle; the portcullis falls under gravity, bounces and shakes (padlock swings), and rises with an eased, stuttering chain. Gibbet cages sway from the ceiling anchor until the drop, then bounce and rock to rest; the alchemy bowl pestle stirs and the surface ripples while a vat is poured. Great urns, ritual braziers, heal pylons and cracked pillars flinch on every hit (`Art/HitWobble`).
