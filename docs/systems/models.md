# Models

Covers the procedural models of the 2026-12-06 batch (the user: "please add or work on 100 unique models. can be enemies, decorations, pets, accessories, etc."): room set pieces, wall pieces, pets, trinkets, the enemies' act garb, the `-galpart o` gallery and the feat unlocks. Read **The bar** first, then the section for the family you are touching.

## The bar

The user set it on reviewing the first batch: "you are being lazy in this task by cutting corners by just changing colours to enemies", "that is way too many pets", "please work on decorating the sides of rooms too, not just set pieces in the middle".

- Every model has its own **silhouette**: a new head, weapon, shield, shoulders, back or body parts, readable from the front at play distance. Colour rides along with a silhouette change.
- Rosters stay small and curated: a few strong pieces per family.
- Rooms are dressed along their walls as well as across their floors.
- A target count counts distinct silhouettes.
- A model is done when its `-galpart o` renders have been looked at and it reads well in them.

## The "model library" check

Smoke "model library" (in `tools/run_tests.py` REQUIRED) builds every model off-site and expects `SetPieceKits * SetPiecesPerKit + Cosmetics.Pets.Length - 1 + 6 kinds * 4 acts + TrinketArt.Count` = 36 + 15 + 24 + 24 = 99. It requires at least one renderer per model, at least 4 transforms named `Garb...` per enemy kind x act, and at least 3 parts per trinket, each within 0.6 m of the body's axis and 0.15-2.6 m up. The check also builds the 11 original pets, so the batch's new models are 36 + 4 + 24 + 24 = 88; the wall pieces take it past 100. Each new family joins this check and the gallery.

## Set pieces (36)

`World/DungeonBuilder.SetPieces.cs` holds the kit table and `Spot`; the pieces live in `.Crypt.cs` (Ossuary, Drowned), `.Court.cs` (Court, Cathedral) and `.Deep.cs` (Abyss, Hell). `SetPiece(kit, index, batcher, lights, at, face, ceiling, rng)` switches on `kit * 6 + index`; `SetPieceKit(theme)` = Hell ? 5 : act 0-4; names in `SetPieceNames[kit][i]`.

| Kit | Pieces |
|---|---|
| 0 Ossuary | Bone Wheel, Skull Pyramid, Gibbet Cage, Charnel Cart, Ossuary Lectern, Bone Throne |
| 1 Drowned | Fouled Anchor, Barnacled Chest, Wrecked Rowboat, Net Rack, Drowned Bell, Kelp Saint |
| 2 Court | Armour Stand, Banquet Table, Silent Harp, Celestial Globe, Gilded Birdcage, Tapestry Loom |
| 3 Cathedral | Organ Pipes, Confessional, Reliquary Cabinet, Pulpit, Bell Frame, Baptismal Font |
| 4 Abyss | Void Obelisk, Hanging Runestones, Grasping Growth, Void Cocoons, Hollow Gate, Crystallised Delver |
| 5 Hell | Chained Cauldron, Iron Maiden, Spiked Rack, Brimstone Brazier, Horned Altar, Flayed Banner |

**Placement** (`DungeonBuilder.Theme.cs` `ThemeDressing`): 2-4 theme slots a room (start room 1). A slot is a set piece at `SetPieceChance` 0.5, each piece at most once a room (`used` bits), else the act's older prop (skull shelf/bone heap, strongbox/weed chain, toppled statue/broken column/gilded urn, pews/prayer stand, crystals; Hell: shelf/heap). `ThemeWallSpot(room, rng, 0.9, ..., margin)` picks a random wall, 0.9 m in, facing into the room, clear of doorways (corridor half-width + 1.6 m + margin) and hollow walls (`WallHole.Width / 2` + 2.4 m + margin), with `SetPieceMargin` 0.7 for set pieces. Torches, feature spots, centrepieces and other dressing are not checked. Spots go into `ThemeSpots`; `ActExtras` (`DungeonBuilder.Life.cs`) adds one more act prop a room.

**`Spot`** (local +Z points into the room): `P(x,y,z)` = At + Face * (x,y,z); `Q(x,y,z)` rotation; `R(a,b)` seeded random; `Box(mat, x,y,z, sx,sy,sz, rx,ry,rz)`; `Put(mesh, mat, ...)` (3 overloads); `Rod(mat, a, b, radius, sides)`; `Glow(mesh, colour, x,y,z, scale)` returns a lit GameObject under `Lights`, outside the batch; static `GlowOn(parent, ...)`; `Fire(local, size, colour, intensity = 0, range = 1)` = `Props.AddFlame` on `Lights` (a flickering flame, with a light only when intensity > 0, never shadows); `Bone(a, b, thick, mat)`; `SkullAt(local, yaw, scale, pitch)`; `Candle(local, height, radius)`; `Hang(name, x,y,z)`. Materials are `Mat.X` names or tinted keys `"Mat#RRGGBB"` (`Tinted(mat, colour)`).

**Fixed after the first render:** Chained Cauldron and Brimstone Brazier burn real flames; Hollow Gate is a dark void ellipse with 24 rim stones along its tangent, three spiral arms of 8 tapering shards and a core; Reliquary Cabinet doors are wooden frames with lead cames and bars, the jar obsidian with a gold cap; Drowned Bell is a smooth bronze lathe (`flat: false`) with brass bands; the Kelp Saint's basin holds a glowing pool tilted with it.

## Wall pieces (planned, about 36)

About 6 a kit, hung on the wall or standing flat against it, distinct from the set pieces and from the kit walls' own bays and door trims (`DungeonBuilder.<Kit>.cs`).

| Kit | Candidates |
|---|---|
| Ossuary | skull-niche rows, femur racks, bone sconces, epitaph plaques, manacles on chains |
| Drowned | nets with cork floats, a barnacled porthole, anchor chain on hooks, a coral-crusted relief |
| Court | tapestries, portraits, mounted shields and antlers, weapon racks |
| Cathedral | votive shelves, memorial plaques, a stations-of-the-cross relief, wall candelabra |
| Abyss | eyes in the wall, crystal veins, void cracks with tendrils, rune slabs, a delver half-sunk in stone |
| Hell | meat hooks with chains, wall cages, flayed hides, rows of horned skulls, a brimstone vent |

**Placement:** along all four walls with `KitParts` `AlongWalls`/`WallRuns` (they break at doors) or `ThemeWallSpot`; keep clear of doorways, `WallHole`s, wall torches, `FeatureSpots`, the lift shaft (`InLiftShaft`), decks and ramps (`OnDeckOrRamp`) and used `ThemeSpots`. Hang height 1.4-2.4 m by piece; floor-standing pieces sit 0.2-0.5 m off the wall. Batch through `MeshKit.Batcher`; add a light only for a real flame (`Art/LightBudget`).

## Pets (15)

`PetCompanion.Kind` value = `Cosmetics.Pets` index (0 is "No Companion"). Originals 1-11: Gallows Raven, Cellar Rat, Bone Hound, Castle Kitten, Lantern Wisp, Grave Bat, Plague Toad, Candle Imp, Mourning Moth, Ember Salamander, Mimic Pup. New 12-15: Gargoyle Whelp (200 Renown, `NeedsBoss` 2), Jarred Homunculus (180, 1), Skull Crab (140, 1), Void Jelly (240, 3).

The roster is set at 15 by the user. Cut and gone (enum values and builders deleted before anything shipped): Ash Fox, Barn Owl, Black Lamb, Bone Serpent, Crypt Spider, Ember Drake, Ferret, Gold Scarab, Hedgehog, Piglet, Tortoise, Lantern Snail. A new pet starts from the user's ask. Once committed, `Kind` and `Pets` are append only.

**Code:** `Player/PetCompanion.Breeds.cs` `BuildBreed` builds the new four (`BuildWhelp`, `BuildHomunculus`, `BuildSkullCrab`, `BuildJelly`; helpers `Seg`, `Lit`, `Blob`, `TintedPart`, `Eyes`, `CrawlerLegs`). Motion in `PetCompanion`: `Flaps` (Raven, Bat, Moth, Whelp; wing rate Moth 30, Bat 26, Whelp 17, else 22), `Flies` (Flaps + Wisp + Void Jelly), `Crawls` (Skull Crab). The jelly pulses its bell and trails tendril pivots (in `legs`); the Whelp growls like the Bone Hound; the Homunculus is a brass-bound amber jar (base, hoop, neck, five straps, cork, wax seal) with a curled figure whose head turns.

**Perks** (`PetPerks`): each new pet has its own text ("Bites enemies attacking you", "Lights hearths; provides light", "Chests may yield an extra potion", "Removes poison every 10 s"); the effect runs through `PetPerks.Family`: Whelp = Bone Hound, Homunculus = Candle Imp, Skull Crab = Mimic Pup, Void Jelly = Plague Toad.

## Trinkets (24)

`Cosmetics.Kind.Trinket` (appended); `Cosmetics.Trinkets` is append only, at most 31. `NetworkPlayer.TrinketCos` -> `BuildBody(..., trinket)` -> `Art/TrinketArt.Dress` (`Count` 24): `Measure` reads the torso's direct children for the chest front and waist; pivots Belt/Back/Shoulder/Chest hang under "Trinket"; the lantern and bell swing on `RegaliaSwing`. `Art/Dressing` holds the shared part helpers (Wear, Glow, Rod, Strap, Chain, Link, Candle, Ring, Cone, Range; colours Wax, Fire).

| Slot (`SlotOf`) | Trinkets |
|---|---|
| Belt 1-12 | Reliquary Vial, Skull Lantern, Gambler's Bones, Brass Hourglass, Grave Bell, Gaoler's Keys, Chained Ledger, Pilgrim's Scallop, Straw Poppet, Vial Bandolier, Rosary of Teeth, Fat Purse |
| Back 13-18 | Order Pennon, Lantern Pole, Bone Totem, Scroll Case, Gravedigger's Spade, Shrine Bell |
| Shoulder 19-20 | Ossuary Epaulette, Shoulder Shrine |
| Chest 21-24 | Raven Charm, Abyssal Eye, Sunburst Medallion, Fang Necklace |

Wardrobe: a TRINKETS tab; tabs wrap to two rows past six; the preview turns to show the trinket's side. Fixed after the first render: brighter keys on a bigger ring; the ledger 1.3x at the hip with red covers; the rosary a U of 15 beads with teeth on every other bead and a cross; the spade's blade on the end of its haft.

## Enemy act garb (24, being rebuilt)

`Art/ActGarb.Dress(rig, kind, act, variant)` dresses Warrior, Archer, Ghoul, Brute, Shieldbearer and Necromancer for acts 1-4 (act 0 keeps the Ossuary skeleton), seeded `variant * 31 + act`. It runs in `EnemyBrain.OnNetworkSpawn` (`DungeonDirector.Act(Layout.Depth)`, `CharacterArt.SkeletonVariant`) before `MeshKit.MergeRig`, and in SmokeTest (model library, gallery).

**Status:** the current looks were rejected as recolours: most re-tint bones and cloth (`Bones`, `Recolour`, `Skin`, `Robes`) and add small bits. The shape helpers carry over (`Anchor`, `Fishbone`, `Starfish`, `Kelp`, `Barnacles`, `Net`, `Tendril`, `Shard`, `Strip`, `Seek`; meshes ShardMesh, SpineMesh, ThornMesh, CrownPoint, StarArm, BarnacleMesh), as does the palette (DrownedBone, CourtBone, AshBone, VoidBone, Weed, Shell, Verdigris, Rust, Iron, Rotwood, Ebony, Velvet, Tarnish, Brass, Linen, Parchment, Crimson, Rope, Cord, Hide, VoidShell, VoidSkin, ClawDark; glows VoidFire, HolyFire, SeaFire).

**Rebuild rules:** each kind x act changes at least two silhouette regions (head, weapon, off-hand/shield, shoulders/chest, back, body parts); a new part replaces the old one (`Strip`) rather than sitting on top of it. Split the file into partials: `ActGarb.cs` (dispatch + shared helpers: clear the grip, bare the head, replace the shield face, replace the bow, strip cloak/quiver/tabard) and `ActGarb.Drowned.cs` / `.Court.cs` / `.Cathedral.cs` / `.Abyss.cs`.

**Keep working:**
- Head garb hangs under a "Garb" pivot on `rig.Head`, so `HitZones.MeasureHead` ignores it; a helm meant to count as head sits on Head.
- The Shieldbearer's "TowerShield" pivot on ArmL stays (`rig.SetGuardShield`; `ShieldbearerBrain` and `WardenBrain` find it by name): change its children.
- The Archer's "BowGrip" pivot on ArmL stays (`rig.OffhandItem`, turned by the Draw action).
- `MergeRig` runs after the garb; leaf parts carrying extra components stay unmerged.

**Skeleton rig** (`CharacterArt.BuildSkeleton`): body scale Brute 1.45, Ghoul 0.92, Necromancer 1.05; Hips (0, 0.92, 0); Torso pivot at the hips; Head at torso (0, 0.66, 0), skull about 0.27 tall, eyes `EyeL/EyeR` at (+-0.045, 0.128, 0.118); arms (`BuildBoneArm`) at (+-0.21, 0.58, 0), hand near y -0.61. Weapons hang on `Grip` = Pivot(ArmR, (0, -0.6, 0.02), euler (80, 0, 0)): grip +Y points forward, +Z down, +X right, so a weapon is foreshortened from the front. Judge weapons from the side or back shot, heads and chests from the front and bust shots.

**Base parts to strip or replace:**
- WARRIOR (`DressWarrior`, by `SkeletonVariant`): Handle/Guard/Blade, Haft/AxeHead/AxeBack, Haft/MaceHead/Flange or Shaft/Spearhead; BrokenHelm or KettleHelm; optional Pauldron, Tabard/TabardBack, RoundShield pivot on ArmL.
- ARCHER: BowGrip (Limb-3..3, Grip, String), Quiver, Shaft0-5, Fletch0-5, Bracer, Hood, Mantle, optional Scarf, cloak (`GothicKit.Cloak`: CloakHang > Cloak).
- GHOUL: flesh-tinted bones, Claw0-2 on each arm, Hide, Hump, Gut, SpineKnob, Blade, Hair x11, Rags.
- BRUTE: Pad and Spike0-2 on each arm, Belt; grip Haft, Head, Band, MaulHead pivot, HaftWrap0-3.
- SHIELDBEARER: TowerShield (Face, RimTop, RimBottom, RimSide, Boss, SigilV, SigilH), Shaft/Spearhead, Helm.
- NECROMANCER (`BuildLich`): Robe (hips), Mantle, Hood; grip Staff, Knop, Orb, Claw0-3, OrbLight; `CasterHorns` (Horn pivots with HornSeg/HornJoint); MantleSpine x5.

**Planned looks** (the design call is made; build these):

| Kind | Act 1 Drowned | Act 2 Court | Act 3 Cathedral (penitent) | Act 4 Abyss |
|---|---|---|---|---|
| Warrior | brass diving helmet, boat hook or harpoon, cork floats, ball and chain | plumed armet, cuirass, halberd | templar bucket helm, morning star | crystal crown or an extra eye, jagged obsidian blade, tendrils |
| Archer | sou'wester, whalebone bow, creel on the back, net cape | cavalier hat, ruff, puffed sleeves, gilded recurve | witch-hunter capotain, stake bandolier, long coat | one-eyed skull, tendril bow |
| Ghoul | one crab-claw arm, anglerfish lure from the brow, fins | jester: belled cap, motley, marotte | scold's bridle, cross on the back, scourge | dorsal spines, split jaw, many eyes |
| Brute | anchor as the weapon, barrel armour | executioner: hood, headsman's axe, apron | censer flail, shoulder candles | crystal club, crystal growth on the back, horns |
| Shieldbearer | clam-shell shield, trident, conch helm | crowned great helm, gilded pavise, glaive | triptych shield, processional cross, candle sallet | obsidian rift slab, crystal lance, horned helm |
| Necromancer | coral antlers, float-net shawl, driftwood lantern staff | astrologer: tall hat, armillary staff | mitre and crozier | broken halo rings, eye-stalk crown, floating-eye staff |

## Gallery (`-galpart o`)

Windowed, for when the user is not playing: `cd Builds/DeepboundNext3 && ./Deepbound.exe -gallery "<ABS Windows dir>" -galpart o -port 7820 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -retrosize 0 -logFile "<dir>\gallery.log"`, output in `Builds/gallery_models`.

`SmokeTest.ModelLineup` builds a stage at (5000, -4000, 0) on a dark cloth disc (radius 9) with a 30 deg FOV camera and stage lamps; `Frame(bounds, name, yaw, pitch)` fits the eight bound corners with a 1.08 margin. Shots: `o_piece<kit><i>_<slug>_a` (yaw 215, pitch 18) / `_b` (145, 30); `o_pet<NN>_<slug>_a` (215, 16) / `_side` (270, 6); `o_foe_<Kind>_act<0-4>_front` (200, 8) / `_bust` (195, 4, top 54% of the bounds) / `_back` (30, 10); `o_trinket<NN>_<slug>_close` / `_body`. Contact sheets need a short PIL script (none in the repo).

**Open:** foe shots come out far too small. `BoundsOf` takes every renderer under the holder and something on the built skeleton has huge bounds: log the biggest renderers' names, then leave out particle, trail and line renderers and any bounds over ~3 m.

## Feat unlocks (decided, not built)

Candidates in `docs/UNLOCKS_BRAINSTORM.md` (pets, trinkets, auras, weapon glows, titles, patterns, each tied to a dungeon feat). The user's rules (2026-12-06):
1. Only the player who performs the feat earns the unlock.
2. Every unlock stays secret until earned; the player can then share the method.
3. In the wardrobe, a locked feat item is blacked out and named "???", with no hint text.
4. Feat items cannot be bought.

Mechanism: `Cosmetics.Item.NeedsDeed` checked in `Unlocked()` beside `NeedsBoss`; each feat a `Deeds.Deed` appended after `PitLord` 21 (the Hall of Records lists it once earned); deed items stay locked whatever `Cosmetics.AllFree` says; earning one shows a title card and a feed line to the earner.
