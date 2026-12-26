# Camp

Current state of Castle Ravenhold: townsfolk, dialogue and quests, vendors and workstations, the tavern, casino games,
pastimes, weather and the cat. Open visual items live in `docs/CAMP_AUDIT.md`. Edit the paragraph a change touches; git
holds the history. Rule: never place props by numbers alone; run `-camptour` and log findings in CAMP_AUDIT.md.

## Layout (`World/Lobby.cs`)
A round curtain wall with six towers, a gatehouse onto a dark pine road (Corwin's carriage), a gothic keep, a market
square (Silas and Hobb on the trade row west), the fishing pond by the west wall between Vey's shop and the yard, a paved and
planted walk from the central road east to the shrine (`World/ShrineWalk`), Brann's training yard, Ysolde's standing stones, the shrine
and Aldric, the tailor shop with a live mirror, the Gutted Lantern tavern, the gaming tent, the bounty board, the Hall
of Records slab, the Omen Stone, the spawn fire with log seats, the Tally Goods stall. Every literal position goes
through `Lobby.S(x,y,z)` (`Radius` 35, `Spread` 1.35). `Lobby.Footprints` + smoke "camp props clear" catch clutter that
overlaps. Ironwork, lamps and workstation props are built in `World/CampKit*.cs` (lamp posts, lanterns, anvil and
brazier, gong and frame; `.Smithy`: forge, bellows, grindstone; `.Yard`: training dummy, hearth stones, log seats; `.Counter`: Silas's
wares; `.Fire`: the campfire; `.Tavern`: Marta's bar, shelves and kegs; `.Notices`: the quest board and its sheets; `.Records`: the Hall of Records slab, its words cut into the stone and gilded; `.Range`: straw bales, targets, arrow tub and the Cardinal's mitre). Glow colours are read as linear light, so the kit converts them with `PropKit.Emissive`. Its
builders write to a `Sink`, so one shape can go into the static batch or under a transform. `IntoDecor` (`Batcher.AddDecor`)
draws a part with the batch but leaves it out of the collider and the navmesh: only for trim in front of something solid. The baked Steel albedo is
near white: steel in the lobby batch takes `CampKit.Iron` through `BatchTint`, and any other camp steel part needs its
own tint or it blows out under the lamps. The tavern and forge chimneys are hollow stacks (`Lobby.HollowStack`: four walls, a dark sooted throat, a lip)
and the smoke rises out of the open top. Two oaks (`Lobby.Tree`, one by the training yard) stand on the ground with a
tapered, flared trunk, roots, limbs and layered canopy clumps; the camp has no hinged doors (the tavern doorway is
open, the gate is a barrier).

## Townsfolk (`World/CampFolk`, `FolkIdle`, `FolkRounds`, `FolkPlaces`, `UI/CampChatter`, `UI/Dialogue`, `DialogueLines`)
- Silas Crane (merchant), Hobb Ironside (smith), Brother Aldric (priest), Mistress Vey (tailor), Corwin (driver),
  Sergeant Brann (training yard), Ysolde (runewright: sigils and ability ranks), Marta (barkeep), Old Hollis and Big
  Gorm (tavern), Old Wick (poker). They walk errands on the server clock, hold still while you talk, greet once a
  visit, and stay home in rain. Their models are built in `World/Props.Folk.cs` (see `models.md`).
- Trade follows the PERSON: look at someone within reach and press F for a conversation (trade, work, news, about,
  farewell); the shop panels close when you walk off.
- Nobody in camp can be struck, the cat included: they have no `Health`, so attacks pass by and cost nothing (smoke
  "folk cannot be struck"). Favour from quests lowers prices and unlocks a special quest.
- Dialogue is grounded in trade: Hobb reads your weapon, Vey your look, Ysolde your rank marks, Brann your drills,
  Silas your purse, Corwin the next floor, Aldric hears confession, Marta passes on omens.

## Vendors and workstations (`Progression/Shop.cs`, `World/CampStations`, `World/Anvil`)
- Silas: Health, Frost and Holy potions, charm pendants, a rare item. Hobb: ember pouches, the Sigil, armour pieces,
  Tinker's Picks. Shrine: Holy Water, two seeded relics and two blessings. Corwin: Scout's Map, Smelling Salts,
  Hooded Lantern, Climbing Rope; difficulty, loot rule, Daily and Endless toggles and boss practice. Brann: drills by
  REGIMEN (Martial / Skirmish / Arcane by class), and talking to him opens the class screen whenever a class change is allowed
  (it also opens by itself on first arrival). Vey: cosmetics for Renown. The dungeon peddler sells flasks at a
  markup.
- SMITHY stations, used by looking and pressing F: ANVIL (temper, path, edges), GRINDSTONE (hone a +10 blade), FORGE
  hearth (scrap pack gear for embers). Each sparks or flares on every peer.
- UPGRADES (U, `Bind.Upgrades`). The user said on 2026-12-23 that "upgrading in the town has become tedious", and
  then that fewer walks did not fix it. The root cause was a camp visit made of many small purchases (one temper, one
  hone, one drill at a time) in two currencies. The visit now contains only choices:
  - AUTO-FORGE (`PlayerProgress.AutoForge.cs`): while in camp, the server tempers and hones the class weapon as far as
    the player's embers allow, every 0.5 s. It stops only at a path or edge choice. Tempering and hones cost embers only:
    `Anvil.GoldCost` and `HoneGold` are gone, and hones cost `220 + 80 x n` embers. Gold buys drills, gear, relics and
    potions.
  - CHOICE BANNER: whenever a path, an edge, or an affordable Q, E or ultimate rank is waiting (`PendingChoices`), a
    pulsing "U  N UPGRADE CHOICES ARE WAITING" strip sits under the top of the screen.
  - U opens whatever is waiting:
    - the anvil, for a path or edge;
    - otherwise Ysolde's stones, on the first affordable tab.
  - The forge has five tabs. The fourth, STONES, opens the ranks. The fifth, YARD, opens Brann's drills from anywhere in
    camp (`Shop.Remote`: Smith, Yard and Runewright stock can be bought camp-wide). Each drill row has a "Max" button
    (`BuyMaxRpc`) that buys that drill up to its cap or your purse.
  - The server accepts all of this camp-wide (`Anvil.Reach`, `AtRunewright` true in the lobby). Scrapping pack gear
    still happens at the hearth. Walking up still works and still plays the station's sparks.
- Crafting (`Progression/Crafting.cs`): parts (bone, cloth, iron) from the dungeon make items at camp.

## Quests (`World/DungeonDirector.Bounties.cs`, `QuestDungeon.cs`, `QuestCargo.cs`)
Up to two party-shared quests for the next floor, taken from the board or from the person. There are two kinds, and each
of the eight givers has one of each, so every quest is its own errand:
- FETCH (`Contract.Cargo`): one lost thing of theirs (Hobb's father's hammer, Aldric's reliquary, Brann's standard)
  waits in a far room. Carry it into the guardian's arena, before or after the fight, and it is delivered at once. Each
  slows its bearer by its weight; a hard hit knocks it loose, unharmed. Corwin's lamp lights the way.
- HUNT (`Contract.Mark`): one named champion waits in a far fighting room until it notices the party.

The map marks each quest's place from the start (`QuestPlaces`), and follows a carried object that has left its room.
A quest left unfinished ends with the floor and costs nothing. Every quest pays gold, embers and a Sigil each, and one
favour with its giver. At favour 2 a giver's next quest is special: 1.5x pay and their signature relic, once a run.
Within a run a giver offers the kind not done yet (`QuestsDone`). Back in camp the giver thanks the party by name of the
deed (`QuestThanks`, `DialogueLines.Thanks`), and what was fetched stays in camp. The same models serve both
(`World/CampKit.QuestGoods.cs`). The `Contract` numbers in between belonged to retired kinds and must not be reused.

## Tavern, casino and pastimes
- The Gutted Lantern: Marta's mead (Tipsy/Merry/Sloshed: courage and a swaying view; Sloshed shuffles your keys), a
  glass of milk sobers. Once a player is Sloshed Marta cuts them off (`TavernKeep.CutOff`, a bit per client) and refuses
  with a short line until the next camp visit (the keep is respawned each visit); milk is still served; the band plays four recorded tunes (`Art/TavernMusic`) and takes a fee to change the song; the Board of the
  Fallen lists this machine's lost delvers.
- Gaming tent: BLACKJACK against a skeleton dealer (shared four-seat round, 3D cards, insurance, double, split,
  surrender), BONE REELS slots with a progressive pot and a nudge, SKULL POKER dice (2-4 players, Old Wick sits in
  with a lone player), the LOCKSMITH'S COFFER (pick three locks for rising prizes).
- Pastimes: pond fishing, the knife board, bell peal (a blessing for the next floor), arm wrestling (Big Gorm, or
  delver against delver), the gong Test of Might, the training dummies and archery range.
- THE POND (`World/PondBuilder`, `World/CampPond`, `Lobby.PondSpot`): by the west curtain wall, between Vey's shop and
  the yard, away from the fire, the road and the stalls. `PondBuilder` builds it along its own x axis, dock first, and
  `Lobby.PondTurn` lays it north to south; use `Lobby.PondPoint(x, y, z)` for any place in or round it. An ellipse of
  calm dark water (10.8 x 8.4 m) on its own lawn (14.8 x 11.6 m) with a mossy rim of stones, cattail reeds, lily pads
  with flowers, a plank dock entered from the north that runs to the middle, rope rails, a lantern post, a bucket and
  crate, a weeping willow, a bench facing
  the water, ferns, wildflowers, grass tufts, four garden lanterns and a cool moon light. The water uses a calmer clone
  of the Water material (low bump, gentle highlights). The curtain wall is whole: the old garden annex outside it is gone.
  `CampPond` swims six dark and koi-coloured fish under the surface, sends a ripple ring now and then and drifts
  fireflies (only within 34 m of the camera). An invisible fence (`PondFence`, 2.5 m) rings the water, the dock has
  `DockRail` sides and an end, the deck (`Deck`, 0.2 m, steppable) is the only way in, so nobody wades in or jumps out.
- POND FISHING (`World/PondFishing` + `.Visuals`, `.Reel`): stand on the dock (the interactable sits at `Lobby.DockSpot`,
  range 3 m). F casts (six casts a visit): each player gets their own rod, line and float (four float spots, by client
  id), the float flies out in an arc, nibbles twice, then plunges with a ring, splash, a gold "!" and a prompt: F inside
  the 0.9 s window strikes. The reel is a vertical skill bar: hold F to raise the marker, release to sink, keep it
  inside the moving green band (the fish, coloured by rarity); inside the band the catch fills and tension eases,
  outside it progress slips and tension builds until the line snaps. Rarer fish move faster in a narrower band. The
  server checks the reel took at least half its expected time. Eleven catches over five rarities (`PondFishing.Catches`:
  junk, coins, perch, silver eel, ember stone, golden koi, a potion bottle, bone carp, the Moon Pearl); each catch rolls
  a size (0.75 to 1.35, BIG from 1.25) that scales the model and the gold or embers. The fish leaps from the float to
  hover over the angler for 2.6 s with a rarity banner and a feed line.
- KNIFE BOARD: the red, cream and black ring board by Brann's yard has a box collider on its face and post, so it
  blocks players and stops arrows.
- ARCHERY RANGE: three sledges run on twin rails (`RangeTarget.RailLength` 7.6, `RailGauge` 0.44). The rail centre is
  a synced `Home`, so every peer moves the sledge to `RailPoint(server time)` and the hit body matches what is drawn;
  each target has a kinematic rigidbody and sits on `Team.Enemies` like the training dummies, so melee, arrows, bolts
  and beams of every class register.
- TALLY GOODS (`World/TallyStall`, `Lobby.TallyStallSpot`): a green and crimson stall in the square with a Tallyman
  effigy. It sells the three merch trinkets (Tallyman Doll, Tally Sticks, Ledger Lantern) for gold; look at one and
  press F to buy (`ServerBuy`), F again to wear it. Merch is owned for good but cannot be bought with Renown at Vey's.

## Camp life
- WEATHER (`World/CampWeather`): clear, mist or rain (15% of visits, falls in showers); always clear in tests.
- CAMP MEMORY: boss deeds and fetched quest objects put trophies up in camp for good; the First Expedition roll in the
  gaming tent.
- The castle cat walks a route, can be petted (a coin once a visit), follows its petter, and perches on the
  carriage. Ravens, fireflies, chimney smoke, falling leaves, gate fog.
- CARRIAGE: everyone seated starts a 3 s countdown and a 7.5 s ride to the floor. Seated players cannot act.

## Tools
`-camptour <dir> [-tourbot] [-tourquick]` (`Networking/CampInspector`) measures light, standing room and facing at
every station and shoots contact sheets; `-talkshots <dir>` shoots every conversation page.

- Hanging signs (`SignArt.Hang`) swing on their chains with the camp wind (`World/SignSway`), harder in mist and rain.
