# Dungeon unlocks: brainstorm (2026-12-06)

The ask: some cosmetics and pets unlock by doing things in the dungeon, not by spending Renown.

## How it would work

- Each unlockable item names one feat. A feat is a `Deeds.Deed` (the enum already holds 22, saved per machine, append only), so the Hall of Records slab lists it as well.
- The wardrobe shows a locked item greyed out, with the feat as one line: "Free a prisoner from a cage". Secret feats show "???" until earned.
- When it is earned: a title card "UNLOCKED: GAOLER'S KEYS" and a feed line for the party.
- `Cosmetics.Item` gains `NeedsDeed`; `Unlocked()` checks it the way it checks `NeedsBoss`. `AllFree` goes off for these items only.
- Items without a feat keep their Renown price, so the tailor still has a shop.

## Pets (15)

| Pet | Feat | Hooks into |
|---|---|---|
| Cellar Rat | Starter, always owned | - |
| Castle Kitten | Pet the cat sleeping below | `ShaftCat`, deed FoundCat exists |
| Gallows Raven | Smash open a secret wall | `CrackedWall` niches |
| Grave Bat | Clear a Lightless Hall | `RoomFeature.Lightless` |
| Bone Hound | Stamp out 10 bone piles before they rise, in one run | Restless Bones gimmick |
| Plague Toad | Fell Gorr the Rotting without being poisoned | Warden act 4, `PlayerDebuffs` |
| Candle Imp | Light all four vigil candles in a room | `VigilCandle` |
| Mourning Moth | Deliver the Reliquary at 70%+ integrity | `Reliquary` |
| Ember Salamander | Burn 5 enemies with lit oil in one run | `OilSlick` |
| Mimic Pup | Kill a mimic without taking its bite | `MimicBrain` |
| Lantern Wisp | Solve the light-beam mirror room | `PuzzleRoom.Kind.Mirrors` |
| Gargoyle Whelp | Kill a gargoyle while it is still stone | `GargoyleBrain` dormant |
| Homunculus | Set off 25 Thermal Shocks in one run | `Combos` |
| Skull Crab | Freeze an enemy standing in water | `Health.FreezesWhenChilled` |
| Void Jelly | Cancel an Abyssal Eye's beam with a stun | `AbyssEyeBrain.ServerLockOn` |

## Trinkets (24)

| Trinket | Feat |
|---|---|
| Reliquary Vial | Deliver the Reliquary |
| Skull Lantern | Carry the hand torch through a Lightless Hall to its chest |
| Gambler's Bones | Land the Jackpot on the Wheel of Fate |
| Brass Hourglass | Clear a floor in under 4 minutes |
| Grave Bell | Repel the Tallyman with Holy Water (deed exists) |
| Gaoler's Keys | Free a prisoner from a cage |
| Chained Ledger | Outrun the Tallyman (deed exists) |
| Pilgrim's Scallop | Finish a Daily Descent floor (deed exists) |
| Straw Poppet | Kill a Hexer while it has you cursed |
| Vial Bandolier | Use all four flask types on one floor |
| Rosary of Teeth | Kill three champions in one run |
| Fat Purse | Kill a Bone Hoarder before it escapes |
| Order Pennon | Keep an oath (deed exists) |
| Lantern Pole | Carry a quest's cargo out on the grave lift |
| Bone Totem | Fell a Warden (deed exists) |
| Scroll Case | Find all three journal pages of one act |
| Gravedigger's Spade | Open five secret walls in one run |
| Shrine Bell | Solve the chime room |
| Ossuary Epaulette | Clear floors 1 and 2 without going down |
| Shoulder Shrine | Fill a blood altar's chalice |
| Raven Charm | Solve the watchers (statue) room |
| Abyssal Eye | Reach the Abyss (deed exists) |
| Sunburst Medallion | Fell the Pale Cardinal |
| Fang Necklace | Kill a soulbound pair within 2 s of each other |

## Other kinds, a few each

- Auras: fell each act boss with nobody going down (one aura per boss); BROKEN finishing blow on a guardian.
- Weapon glows: kill 100 enemies with one class; win a run on Hard or above.
- Titles: "the Untouched" (a floor with no damage taken), "Tallyman's Debtor" (caught by the Tallyman and lived), "Oathkeeper", "Lamplighter".
- Cloaks/patterns: a "Drowned" dye from clearing the Mire at its peak; a bone pattern from stamping 100 bone piles in total.

## Open questions (answered: see Decisions)

1. Co-op: does the whole party earn a feat, or only the player who did it? (Proposed: the doer for skill feats, everyone present for room/boss feats.)
2. Show every hint, or keep a few secret as "???"?
3. Should feat items also be buyable with Renown, or feat only?

## Decisions (the user, 2026-12-06)

1. Only the player who performs the feat earns the unlock.
2. Every unlock stays secret until that player earns it; they can then tell others how.
3. In the wardrobe, a locked feat item is blacked out and named "???", with no hint text.
4. Feat items cannot be bought with Renown.
