# Progression and balance

Current state of items, relics, gear, sigils, curios and keys, the economy, difficulty and party scaling, omens,
cosmetics, deeds and records. Edit the paragraph a change touches; git holds the history.

## One job per system

Every upgrade answers one question; if two answer the same one, one of them changes.

| System | Where | Paid with | Its one job |
|---|---|---|---|
| Stats (drills, gear stats) | Brann's yard, drops | gold | Your body: health, defence, speed, attack rate, regeneration, ultimate charge |
| Weapon level (temper +1..+10, hones) | automatic in camp | embers | How hard your weapon hits |
| Weapon Path (+2, mastered at +4) | Hobb's anvil | with the level | How your weapon attacks |
| Edges (+5, +7, +9) | Hobb's anvil | with the level | Conditional damage or defence |
| Ability ranks (Q and E, 1..5) | Ysolde's stones | sigils | What your abilities do: a behaviour choice per rank |
| Ultimate ranks (1..3) | Ysolde's stones | sigils (2, 3) | What your ultimate does, and faster charge |
| Relics (eight carried) | triptychs, shrine, altars | found, gold | Rule changers and synergy pairs |
| Gear and sets | drops, Hobb, Silas | gold | Defensive identity; a set bonus for a matched armour + charm |
| Masteries (six drills in one stat) | Brann's yard | gold | A reward for committing to one stat |
| Curios (one held, charges) | locked coffers, keys | keys | A tool for a moment: light, lure, rescue, escape |
| Found weapons (3 per class) | boss caskets, gilded coffers, elites | found | Equippable from a 3-slot rack; replace the class's primary attack |
| Legacy (Renown) | pause menu | Renown | Between runs: conveniences and an heirloom relic, never raw power |

Currencies: gold (camp shops, drills), embers (tempering and hones only, spent automatically in camp), sigils (ability ranks), crafting parts, Renown
(between runs). Everything but cosmetics, deeds, feats, records and journal pages resets when a run ends.

## Weapon, edges, hones (`Progression/Edges.cs`, `World/Anvil`)
- The class weapon is never found. Embers temper it at Hobb's anvil (`Anvil.MaxLevel` 10); each level adds ATT and DEX,
  +8 is ASCENDED (x1.1 attack), +10 MASTERWORK (+8% crit). At +2 the player picks one of two `WeaponPaths`
  (`progress.OnPath(n)`, mastered at +4 via `Mastered(n)`); paths change the shape of the attack.
- At +5/+7/+9 one of three edges is forged (`Edges.Offer(runSeed, clientId, slot, taken)`, seeded so client and server
  agree; every offer = one BLADE + one GUARD + one any). Blade: Momentum, Cleaver, Lone Wolf, Opportunist,
  Desperation, Quickening, Second Wind. Guard: Bastion (+10% max health), Ironhide (+15% DEF), Retribution,
  Lifeblood, Stalwart; Bastion and Ironhide are percentages applied in `ApplyToHealth`, so they scale with the run.
  An open edge slot blocks tempering until chosen. In camp the server auto-forges (see camp.md UPGRADES); "Temper to
  +N" does the same by hand. Both stop at
  the next path or edge choice (`TemperAllRpc`).
- Past +10, hones (`Anvil.MaxHones` 5) add +3% attack each, for 220 + 80 embers per hone already made.
- Hobb also SCRAPS pack gear for embers (`AtAnvil` gates it). Gear picked up goes to the pack (or onto an empty worn
  slot). With the pack full, F opens a PACK FULL picker: the chosen pack item is left on the ground in its place
  (`GearDrop.ReplaceRpc` -> `PlayerProgress.ServerSwapBag`).

## Sigils and ability ranks (`Classes/AbilityRanks.cs`, Ysolde's stones)
- Ysolde (`FolkId.Ysolde`, the standing stones at `Lobby.RunewrightSpot`, G) ranks Q and E from 1 to 5
  (`AbilityRanks.MaxRank`) for sigils, melts spare sigils into embers once Q and E are rank 5 and the ultimate rank 3
  (`PlayerProgress.CanMeltSigil`; the HUD button, the server RPC and Ysolde's camp line all read it), and sells the Sigil.
  `SigilWealth` (fair-share routing) counts the ultimate's spent sigils exactly (`UltimateRanks.SigilsSpent`: 2, then 5). Her
  panel has three tabs (Q, E, Ultimate; see player-and-classes.md). Every rank offers a 1-of-2 behaviour choice (`RankChoice` bits) plus potency and cooldown
  steps. Sigils: champions `ChampionSigilChance` 0.75 per player, elites and chests a few percent.

## Relics (`Loot/Relics.cs`, `Art/RelicArt.cs`, `World/Triptych.cs`)
- Eight carried (`Relics.MaxCarried`), tiers I-III packed in the relic byte (`Relics.Pack/IdOf/TierOf`: id bits 0-4
  plus id bit 5 at bit 7, tier bits 5-6, so ids up to 63 fit and old bytes read the same;
  ids have gaps where relics were removed and are never reused: iterate `Relics.All`, and test a saved or synced number
  with `Relics.Exists` (`Legacy.ParseRelics`/`ParseHeirloom` skip unknown ones, `CanTakeRelic` refuses them);
  `RelicPower` 1/1.5/2 scales every numeric relic). A second copy empowers; a full tray feeds the weakest scalable relic
  (`PlayerProgress.FeedIndex`). Relics can be set down (inventory right-click, `ServerSetDownRelic`).
- Every random relic site raises a TRIPTYCH: three distinct relics, look at one and press F to take it (F on nothing
  takes `BestFor`: synergy > new > empower > feed); the HUD card names what it would do. The Gilded Skull (only from the
  Bone Hoarder), set-down relics, the shop, the crucible and the blood altar give a single relic.
- Each relic has its own model (see the item bar in `docs/systems/models.md`); procs flash its HUD chip (`ServerRelicFired`). Synergy pairs (`Relics.Synergies`):
  Deep Winter, Storm Caller, Reaper, Undying, Cold Steel, Reborn in Flame.
- Relic rolls are scaled by `Relics.DropRate` 0.75 (loot tables, room-clear triptychs, chests, side shrines).
- Hound's Collar (+35% to enemies above 80%), Black Candle (kills take 0.6 s off ability cooldowns), Miser's Tooth
  (+1% damage per 40 gold carried, up to +20%).
- Signature relics for special quests (`DungeonDirector.SignatureRelic`): Silas Miser's Tooth, Hobb Whetted Fang, Aldric
  Chorister's Bell, Vey Dancer's Tether, Corwin Ghost Lantern, Brann Warlord's Horn, Ysolde Echo Stone, Marta Heart of
  the Deep.
- Relic rarity (`Relics.Rarity`) weights every random roll (`Relics.Weight`: Common 1, Uncommon 0.6, Rare 0.35, Epic 0.2;
  the original relics are Common). Procs of the build-decision relics live in `Loot/RelicProcs.cs` and
  `PlayerProgress.RelicProcs.cs`; each shows a gem-coloured ring and embers where it fires, and the Guide's RELIC NOTES
  page lists them once carried:
  - Bomber's Bandolier (Common): thrown jars, urns, crates and casks hit +60% and stun twice as long; caltrops +60%.
  - Wellspring Cup (Uncommon): kills restore 3% mana; drinking a Health Potion restores 30% mana to you and allies
    within 12 m (`RelicProcs.PotionMana`; there is no mana draught to hook). Mana is
    owner-local for six classes, so the restore is an owner RPC; the Flagellant's goes on to the server.
  - Dancer's Tether (Uncommon): a dodge shields you and the nearest ally within 10 m for 10% health for 3 s; dodge
    recovery 25% slower. Dodge procs (Tether, Gravecloth) fire at most once per 80% of the dodge cooldown
    on the server (`PlayerLife.DodgeRpc`; a perfect dodge resets it), so a client cannot spam shields onto allies.
    `Health.ServerShield` shows the strongest live shield with its own expiry; a weaker shield that outlasts it waits as a spare and takes over when the strong one times out, never larger than what hits have left (damage drains the spare down to the shown value, a broken shield clears both). A short shield never cuts a long one, and a stale remnant never stretches a fresh strong one.
  - Magpie's Ring (Uncommon): the first curio charge spent each floor is not used up, and opening a locked coffer
    refills the held curio (`ServerMagpieRefill`). Not a spared key: each floor has one coffer per key kind and keys
    clear on descent, so a kept key would open nothing.
  - Lifeline Rope (Rare, party only): revives 35% faster, reviver and revived gain a 12% shield for 6 s.
  - Regicide Pin (Rare): +30% to room cores; felling one heals allies within 16 m by 12%.
  - Trophy Hook (Epic): every second elite or champion kill drops a Health Potion.
  - Bond Locket (Epic, party only): 12% less damage taken with an ally within 8 m; allies near you take 6% less.
- RELIC PROC DAMAGE is indirect: Thunder Idol lightning, Domino Skull, Wisp Lantern, Martyr's
  Thorns, the Splitting echo and caltrops land `Ticking()`, so they never count as a hit for on-hit relics (Thunder Idol,
  Thundering, Lodestone, Gambler's Bones) and never spend a next-strike bonus (Gravecloth, perfect dodge).
  Kill rewards (Wellspring Cup, Black Candle, Trophy Hook, Regicide Pin, Domino, Ravenous) count every kill credited to
  you, procs included; Vampiric Fang and Thunder Idol do not feed on their own proc damage.
- MYTHIC relics (`Loot/MythicRelics.cs`, `PlayerProgress.Mythic.cs`; weight 0.07, tiers do not scale them, the crucible
  never melts one: it takes the weakest non-mythic and refuses when only mythics are carried). Each changes how you
  fight and carries its own cost:
  - Gambler's Bones: every hit deals 20%-250% of its damage, skewed low; rolls of x1.8 or more pop a gold number.
  - Hourglass of Ruin: you deal 60% more damage and take 60% more.
  - Domino Skull: your kills burst for 20% of the dead foe's maximum health within 3.5 m. Bursts chain up to six deep;
    bosses neither burst nor take burst damage.
  - Wisp Lantern: a wisp orbits you and strikes the nearest enemy within 12 m every 2 s for 18 x attack, only one in
    clear sight that is already hunting someone (`MythicRelics.WispTarget`), so it never wakes a resting room or hits
    through walls. Everything else you do deals 10% less.
  - Martyr's Thorns: health you lose hits enemies within 6 m for three times as much. You take 20% more damage. Damage
    taken while the thorns resolve does not fire them again (so damage reflected back at you, with Hourglass x1.6 on
    both sides, cannot recurse).
  - Lodestone Heart: every 6 s, your next hit drags non-boss enemies within 8 m to its target and stuns them for 0.8 s;
    a hit with no other enemy in reach does not spend it.
- `Relics.PartyOnly` never rolls solo; `Relics.NotRandom` (Gilded Skull, Cinder Crown in tests) never rolls at random.
- The RELIC CRUCIBLE room melts a player's weakest relic into a different one a tier higher, once per player.

## Gear (`Loot/Gear.cs`, `GearDrop`, `GearEffects`)
- Armour and charm, rolled per player and visible only to the owner; stats derive from (id, quality, depth).
  Qualities Plain/Fine/Masterwork; Masterwork only from floor 3. Trade-off pieces (Bulwark Plate, Glass Heart and
  others) and SETS (armour + charm of a family, `PlayerProgress.Builds`). Boss legendaries: `Gear.RollLegendary` 8%
  with a pity on the 4th dry boss; each act's opener has its own piece (Mother Marrow's Needle, Oilskin of the Lantern
  Fisher, Mail of the Twice-Crowned, Veil of Mother Veyle, Choirmaster's Baton).
- Crit chance lives in `GearEffects.CritChance`; all player->enemy damage passes `GearEffects` then `Combos`.

## Builds (`PlayerProgress.Builds.cs`)
- Sets, Brann's MASTERIES (six drills in one stat; DEF mastery: blocking costs 30% less mana and 5% less damage taken),
  and CLASS GIFTS: Knight shield halves trap damage and stops the Gravewarden's charge, Mage sees secret walls on the
  map, Cleric MERCY lifts fallen allies twice as fast, Rogue jams spike plates, Ranger radar x1.6, Flagellant traps
  x0.7, Plague Doctor potions heal more. Every `Build*Scale` folds into the existing multipliers.
- Cooldown cuts add up with no cap; the only limit is a floor at a fifth of the base cooldown
  (`MaxCooldownCut` 0.8).

## Weapons and the rack (`Classes/Weapons.cs`, `Heirlooms.cs`, `PlayerProgress.Heirloom.cs`, `PlayerProgress.Weapons.cs`)
Weapons are items, not a permanent state. Each class has three found weapons: its heirloom (`Heirlooms`, the kit's own
primary) plus two alternates in `Weapons` (id = 16 + class x 3 + k; item = id | rarity << 8). A player carries up to
three in a rack (`PlayerProgress.Rack`, `EquipSlot`, `EquippedItem`); slot 0 is the class weapon (Hobb's temper, edges
and paths). Y cycles class weapon and rack; the inventory WEAPONS row equips (click), unequips (click again) and drops
(right-click or shift-click) a weapon as a `LootKind.Heirloom` pickup whose `Amount` is the item and which only that
class can take. Equipping triggers a 1 s draw (`Weapons.SwapSeconds`): the view model rebuilds and primary input is held
back (`Binds.PrimarySuppressed`, server `serverDrawUntil`). While any found weapon is held the Hobb path is set aside
(`OnPath`/`Mastered` need `ClassWeaponHeld`); temper and edges still apply. Rarity (Worn, Fine, Superior, Exalted) adds
8% damage per tier through `AttackMultiplier`. Sources: boss caskets (`ServerShouldDrop`, a weapon rolled for the
picker's class), gilded coffers, and elites at 4% from floor 3 (`Heirlooms.ServerEliteWeapon`); a full rack leaves the
drop on the floor.
Alternates fire from `ServerAltFire` by shape (damage = `def.Damage` x attack multiplier): Wrap (Ironbound Flail,
Rotwood Cane), Thrust (Warden's Halberd, Gutter Rapier), Cleave (Cat-o'-Nine), Slam (Sunhammer), Bolt (Votive Lamp,
which also heals allies in the line), Beam (Cinder Rod), Motes (Grimoire of Motes, homing), Lob (Barbed Hook-Chain,
Bile Flask), Fan (Throwing Knives), Arrow (Hunter's Shortbow, Siege Crossbow, piercing).
MYTHIC WEAPONS: an Exalted roll has a 30% chance (`Weapons.MarkChance`) of a MARK, packed at bits 10-11 of the item
(`Weapons.MarkOf/WithMark`; rarity is bits 8-9). The mark replaces the rarity in the name, sets the title card to
MYTHIC WEAPON and works while that weapon is drawn (`MythicRelics`):
- Thundering: every 4th direct hit calls the Thunder Sigil's chained lightning (its lightning does not advance the count).
- Ravenous: each kill adds 10% damage, up to 50%. The bonus fades 4 s after the last kill, and each kill pulls a red
  streak into you and plays a heartbeat.
- Splitting: every hit also strikes the nearest other enemy within 6 m for half damage. The echo is half the health
  the hit actually took, so it skips the outgoing multipliers already in it (only a ritual ward still halves it).
Heirlooms: Ember Orrery,
Wyrmbone Repeater, Widow's Fang, Gravebell Maul, Pilgrim's Censer, Saint Ennor's Thornwhip, Miasma Bellows. Models in
`CharacterArt.Weapons.cs` (view model, third-person prop, floor pickup). Each shape has its own motion (see
`NetworkPlayer.WeaponMotion` in player-and-classes.md); the swing is timed so the hit lands at the weapon's windup.

## Keys, locked coffers, curios (`Loot/Curios.cs`, `DungeonDirector.Keys.cs`, `Player/Flasks.Curios.cs`)
- Keys Bone (every floor), Iron (from depth 2), Gilded (from depth 5): `AssignKeys` chains one chest per kind and hands
  the key to an enemy in a combat room (champions and elites preferred); it hangs at the carrier's hip and jingles.
  A player holds one of each kind, cleared each floor. Coffers: Bone gives a curio, Iron and up add 20 embers a head,
  Gilded adds an heirloom casket and a relic.
- Curios (one held, key 6): Grave Lantern, Drowned Bell, Saint's Finger, Tallyman's Coin, Jar of Grave Wasps, Mirror
  Shard (reflects missiles x2.5, live rear view), Chalk of Passage (draws a door back to the waystone).

## Pouch and rare slot (`Player/Flasks.cs`, `Progression/RareItems.cs`)
- Health potion, Frost flask, Holy water (no mana potion). Potions are scarce: skeletons 2.5%, elites 15%, chests 20%.
- Rare slot (5): Ironbark, Bloodfury, Grave Stillness, Tome of the Phoenix.

## Economy and loot (`Enemies/Difficulty.cs`, `Loot/LootTable.cs`)
- `Difficulty.Gold(n)/Embers(n)` scale every dungeon gold/ember source (`EconomyGold` 0.54, `EconomyEmbers` 0.72;
  target: one of four on Normal reaches ~80% of tempering, hones, ranks and drills by the final guardian).
- Co-op: `KillLootShare` rolls kill tables more with more players; `FixedLootShare` = players for chests, urns, bosses,
  champions. Gold and embers are shared evenly by default (host toggles Finders Keepers with L at camp);
  `LootDrop.FairShare` routes sigils and relics to the poorest member. Inventory PARTY PURSE gives and evens out gold.
- Gold left at the end of a run tithes into Renown (`Cosmetics.TitheFor`, 100 gold each, cap 50).

## Difficulty and scaling
- PARTY SCALING (`Difficulty`, 2026-12-19; party damage is about x3 at three players): enemy health 1 + 0.75 per extra
  player (was 0.35: x2.5 at 3, x3.25 at 4, was x1.7 / x2.05), enemy damage 1 + 0.30 (was 0.22: x1.6 at 3, x1.9 at 4;
  bosses keep 0.22 via `Damage(players, true)`), spawn count 0.8 + 0.12 per extra player (was 0.32: rooms hold 1.3x the
  solo bodies at 3, 1.45x at 4, was 1.8x and 2.2x). One foe now lasts 0.83 of a solo kill time at three players
  (was 0.57) and the whole room 1.08 (was 1.02), against fewer, harder-hitting bodies. `KillLootShare` follows
  `SpawnCount`, so each player's kill income stays level with solo. Crush hits are flat (`CrushBase` 85 x depth x party
  damage), not percent of max health.
- Ten floors, five acts (`DungeonDirector.Act(depth)` = depth/2); `Tier(depth)` = depth x 0.5 drives depth curves,
  elite chance, traps and loot. `DepthHealth`/`DepthDamage` in `Difficulty`; DEF subtracts half its value with a 20%
  floor. Boss health scales with party size; `EnemyBrain.PartyHealthScale` keeps max-health-fraction hits solo-sized.
- Difficulty settings Normal/Hard/Nightmare/Torment.
- OMENS (`DungeonDirector.Omens.cs` rules, `OmenWorld.cs` signs, chosen at the Omen Stone (its dial carries the sign of the chosen
  omen and a token of it lies at the foot, `Art/OmenArt.cs`), `Omen` values append-only:
  1, 2, 4, 7 are live, 3, 5, 6 are retired numbers of cut omens). Each changes how every floor looks and plays, carries
  a real risk and a matching reward, and adds 35% renown. Rules run on the server from `ServerTickOmen` and the
  `Health` damage/death events; signs build on every peer from `ArenaBuilt`.
  - Blood Moon: room lights run red; every non-boss death leaves a blood pool (at most 8) that drains in 1.2 s with
    a player standing in it and pays gold, or after 6 s rises as an elite skeleton (the risen leave no pool). It
    replaces Act 1's bone piles while active. Elite chance x1.5.
  - Famine: ash drifts, lights turn a sallow grey-green and dead wheat stands in room corners; healing x0.5; after 10 s without a kill a player loses 1.5% max health a
    second down to 35%; every kill feeds the killer 8% max health. Embers x1.5.
  - Glass Bones: lights run pale blue and crystal clusters grow in room corners (corner signs claim their spot in `Occupancy`, so chests and props keep clear); everyone (players and foes) deals x1.5 damage; a non-boss death
    shatters, dealing 30% of its max health to other foes within 3.5 m (capped at half theirs, 2% of a boss's).
  - Avarice: lights run warm gold; a glinting gold hoard in up to 8 combat rooms, each paying 20 gold scaled by `Difficulty.Gold`; each taken pulls
    the Tallyman 25 s closer (never sooner than 30 s from now, not after his second stage). Room crowds x1.25.
- `Enemies/BalanceReport` logs swings-to-kill and hits-to-down per enemy per floor as `[Balance]` rows in the smoke
  test, flagging TANKY / FRAGILE / BRUTAL.

## Cosmetics, deeds, feats, records (`Progression/Cosmetics.cs`, `Deeds.cs`, `Feats.cs`, `Records.cs`)
- Renown is banked once per run on the summary and spent at the camp tailor: dyes, auras, heraldries, patterns, weapon
  glows, titles, pets. Saved per machine; tests set `Cosmetics.TestMode`. Some items unlock by a feat in the dungeon
  (see models.md). `Dyes` indices are append-only. MERCH trinkets (`Item.Merch`, price in `Item.Gold`) are sold only
  at the Tally Goods stall in camp for run gold and are then owned for good; tests hold them in memory
  (`Cosmetics.ResetTestMerch`).
- The Stalker deed ("Ended the Stalker") is earned by every player when it dies.
- Deeds and records are shown in the Hall of Records; the First Expedition (four remains, one per act) is a deed thread.

## Removed in the simplify pass (2026-12-10)
Runes and sockets, gear refine and attune, Warden's Ingots, the shrines of trade-off (bargains), and eight floor events.
Kept by the user's choice: crafting, curios, keys and coffers, blessings, edges, legacy, contracts, omens and every camp
extra.
