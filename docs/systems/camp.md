# Camp

Current state of Castle Ravenhold: townsfolk, dialogue and quests, vendors and workstations, the tavern, casino games,
pastimes, weather and the cat. Open visual items live in `docs/CAMP_AUDIT.md`. Edit the paragraph a change touches; git
holds the history. Rule: never place props by numbers alone; run `-camptour` and log findings in CAMP_AUDIT.md.

## Layout (`World/Lobby.cs`)
A round curtain wall with six towers, a gatehouse onto a dark pine road (Corwin's carriage), a gothic keep, a market
square (Silas and Hobb on the trade row west, the well), Brann's training yard, Ysolde's standing stones, the shrine
and Aldric, the tailor shop with a live mirror, the Gutted Lantern tavern, the gaming tent, the bounty board, the Hall
of Records slab, the Omen Stone, the spawn fire with log seats. Every literal position goes through `Lobby.S(x,y,z)`
(`Radius` 35, `Spread` 1.35). `Lobby.Footprints` + smoke "camp props clear" catch clutter that overlaps.

## Townsfolk (`World/CampFolk`, `FolkIdle`, `FolkRounds`, `FolkPlaces`, `UI/CampChatter`, `UI/Dialogue`, `DialogueLines`)
- Silas Crane (merchant), Hobb Ironside (smith), Brother Aldric (priest), Mistress Vey (tailor), Corwin (driver),
  Sergeant Brann (training yard), Ysolde (runewright: sigils and ability ranks), Marta (barkeep), Old Hollis and Big
  Gorm (tavern), Old Wick (poker). They walk errands on the server clock, hold still while you talk, greet once a
  visit, and stay home in rain.
- Trade follows the PERSON: look at someone within reach and press F for a conversation (trade, work, news, about,
  farewell); the shop panels close when you walk off.
- Striking a folk adds a grudge (prices +25% a level, make amends for gold); favour from quests lowers prices and
  unlocks a special quest.
- Dialogue is grounded in trade: Hobb reads your weapon, Vey your look, Ysolde your rank marks, Brann your drills,
  Silas your purse, Corwin the next floor, Aldric hears confession, Marta passes on omens.

## Vendors and workstations (`Progression/Shop.cs`, `World/CampStations`, `World/Anvil`)
- Silas: Health, Frost and Holy potions, charm pendants, a rare item. Hobb: ember pouches, the Sigil, armour pieces,
  Tinker's Picks. Shrine: Holy Water, two seeded relics and two blessings. Corwin: Scout's Map, Smelling Salts,
  Hooded Lantern, Climbing Rope; difficulty, loot rule, Daily and Endless toggles and boss practice. Brann: drills by
  REGIMEN (Martial / Skirmish / Arcane by class). Vey: cosmetics for Renown. The dungeon peddler sells flasks at a
  markup.
- SMITHY stations, used by looking and pressing F: ANVIL (temper, path, edges), GRINDSTONE (hone a +10 blade), FORGE
  hearth (scrap pack gear for embers). Each sparks or flares on every peer.
- Crafting (`Progression/Crafting.cs`): parts (bone, cloth, iron) from the dungeon make items at camp.

## Quests (`World/DungeonDirector.Bounties.cs`, `QuestDungeon.cs`)
Up to three party-shared quests from the board or from people. Kinds include kill counts, elites, room sweeps, urns,
gold runs, and on the floor: CARGO (carry a fragile or heavy thing into the guardian's arena and up the lift), GATHER
(one find a room, held until the lift), MARK (a named champion). Clauses (before the bell, unbowed, dry) pay more;
failing costs favour. Rewards gold, embers, sigils, signature relics on special quests.

## Tavern, casino and pastimes
- The Gutted Lantern: Marta's mead (Tipsy/Merry/Sloshed: courage and a swaying view; Sloshed shuffles your keys), a
  glass of milk sobers; the band plays four original tunes (`Art/TavernMusic`, synthesised) for a fee; the Board of the
  Fallen lists this machine's lost delvers.
- Gaming tent: BLACKJACK against a skeleton dealer (shared four-seat round, 3D cards, insurance, double, split,
  surrender), BONE REELS slots with a progressive pot and a nudge, SKULL POKER dice (2-4 players, Old Wick sits in
  with a lone player), the LOCKSMITH'S COFFER (pick three locks for rising prizes).
- Pastimes: well fishing, the knife board, bell peal (a blessing for the next floor), arm wrestling (Big Gorm, or
  delver against delver), the gong Test of Might, the training dummies and archery range.

## Camp life
- WEATHER (`World/CampWeather`): clear, mist or rain (15% of visits, falls in showers); always clear in tests.
- CAMP MEMORY: boss deeds and delivered quest finds put trophies up in camp for good; the First Expedition roll in the
  gaming tent.
- The castle cat walks a route, can be petted (a coin once a visit), follows its petter, perches on the carriage, and
  snubs anyone who strikes it. Ravens, fireflies, chimney smoke, falling leaves, gate fog.
- CARRIAGE: everyone seated starts a 3 s countdown and a 7.5 s ride to the floor. Seated players cannot act.

## Tools
`-camptour <dir> [-tourbot] [-tourquick]` (`Networking/CampInspector`) measures light, standing room and facing at
every station and shoots contact sheets; `-talkshots <dir>` shoots every conversation page.
