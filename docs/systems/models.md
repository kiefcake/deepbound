# Models

Covers the procedural models of the 2026-12-06 batch (the user: "please add or work on 100 unique models. can be enemies, decorations, pets, accessories, etc."): room set pieces, wall pieces, pets, trinkets, the enemies' act garb, the `-galpart o` gallery and the feat unlocks. Read **The bar** first, then the section for the family you are touching.

## The bar

The user set it on reviewing the first batch: "you are being lazy in this task by cutting corners by just changing colours to enemies", "that is way too many pets", "please work on decorating the sides of rooms too, not just set pieces in the middle".

- Every model has its own **silhouette**: a new head, weapon, shield, shoulders, back or body parts, readable from the front at play distance. Colour rides along with a silhouette change.
- Rosters stay small and curated: a few strong pieces per family.
- Rooms are dressed along their walls as well as across their floors.
- A target count counts distinct silhouettes.
- A model is done when its `-galpart o` renders have been looked at and it reads well in them.

## Item bar (relics, curios, keys)

Set by the user on 2026-12-24 ("the items look like shit, increase standards by 3"). Relic, curio and key models are held items seen up close on triptychs, shelves and the floor, so they carry about three times the detail of a set piece:

- Smooth primitives only, from `Art/ItemKit.cs`: `Orb` (20x14), `Tube` (bevelled, at least 20 sides), `Torus` (32x10), `Slab` (rounded-edge box), smoothed `Lathe` profiles, `Gem` (faceted crown and pavilion), `Cabochon`, `Thorn`. No raw `MeshKit.Box`, `Ball` or `Cylinder` in item art.
- Crafted detail on top of the base shape: claw-set gems (`ItemKit.Setting`), filigree bands with curls and beads, rivet rings, engraved bands, chains, tassels and a soft `Halo` around the glow. Each relic's extra detail lives in `RelicArt.Adorn.cs`, each curio's in `CharacterArt.CurioAdorn.cs`.
- Glow goes in small, set pieces (stones, veins, flames) inside metal, glass or bone, never as the whole object.
- Judged in `-gallery -galpart I` beside the previous render before it lands.

## The "model library" check

Smoke "model library" (in `tools/run_tests.py` REQUIRED) builds every model off-site and expects `SetPieceKits * (SetPiecesPerKit + WallPiecesPerKit) + Cosmetics.Pets.Length - 1 + 6 kinds * 4 acts + TrinketArt.Count` = 36 + 36 + 15 + 24 + 24 = 135. It requires at least one renderer per model; per enemy kind x act at least 4 transforms named `Garb...` spread over at least 2 regions (head = under `rig.Head`, held = under Grip/BowGrip/TowerShield, arms, body); per trinket at least 3 parts, each within 0.6 m of the body's axis and 0.15-2.6 m up. The batch's new models are 36 set pieces + 36 wall pieces + 4 pets + 24 trinkets + 24 garbs = 124. Each new family joins this check and the gallery.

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

## Wall pieces (36)

`World/DungeonBuilder.WallPieces.cs` holds the table (`WallPieceNames`, `WallPieceBuilders`, `WallPiecesPerKit` 6), `WallPiece(kit, index, batcher, lights, at, face, ceiling, rng)` (same `Spot` as the set pieces, kit = `SetPieceKit(theme)`), placement and shared helpers (`GlowAt` with a rotation, `RingMesh`/`Ring` torus, `DiscMesh`/`Disc` facing the room, `WallSpikeMesh`, `Chain` with sag, `Branch` recursive coral/antler). The pieces live in `.WallPieces.Crypt.cs` (Ossuary, Drowned), `.Court.cs` (Court, Cathedral), `.Deep.cs` (Abyss, Hell). Local frame: z = 0 is the wall face, +z into the room, y up from the floor; nothing reaches past z 1 m.

| Kit | Pieces |
|---|---|
| 0 Ossuary | Skull Niches, Femur Rack, Bone Sconce, Epitaph Stone, Hanging Manacles, Charnel Frieze |
| 1 Drowned | Cork Net, Barnacled Porthole, Anchor Chain, Coral Relief, Ship's Wheel, Lobster Pots |
| 2 Court | Tapestry, Portrait, Mounted Arms, Antler Trophy, Weapon Rack, Gilded Mirror |
| 3 Cathedral | Votive Shelf, Memorial Tablet, Stations Relief, Wall Candelabrum, Saint's Niche, Rose Window |
| 4 Abyss | Wall of Eyes, Crystal Vein, Void Crack, Rune Slab, Sunken Delver, Ammonite Fossil |
| 5 Hell | Meat Hooks, Wall Cage, Hide Frames, Horned Skull Shelf, Brimstone Vent, Branding Rack |

**Placement** (`PlaceWallPieces`, called at the end of `ThemeDressing` with its own `Random(DecorSeed ^ 0x3a11)` so the older dressing rolls do not shift): not in boss rooms, Descent/Stairwell rooms or rooms under 3.4 m; 1 in the start room, else 1-3, each piece once a room. A spot comes from a `WallRuns(room, side, 0, 3.2, 0.9)` run (breaks at doors, openings and wall holes), 1.3 m + half a piece (1.1) from the corners, not by a wall torch (`TorchNear` 1.6) or bay (`BayNear` 2.1), with its probe point 0.8 m in clear of the lift shaft, decks/ramps, low areas, raised floors, `FeatureSpots` (2 m), `ThemeSpots` (2.4 m) and other wall pieces (3 m). Spots go into `WallPieceSpots` (cleared with `ThemeSpots`). Real flames (Bone Sconce, Brimstone Vent, Branding Rack) use `Spot.Fire`; only the Branding Rack's coal bowl carries a light. Candles are glow only.

## Pets (15)

`PetCompanion.Kind` value = `Cosmetics.Pets` index (0 is "No Companion"). Originals 1-11: Gallows Raven, Cellar Rat, Bone Hound, Castle Kitten, Lantern Wisp, Grave Bat, Plague Toad, Candle Imp, Mourning Moth, Ember Salamander, Mimic Pup. New 12-15: Gargoyle Whelp (200 Renown, `NeedsBoss` 2), Jarred Homunculus (180, 1), Skull Crab (140, 1), Void Jelly (240, 3).

The roster is set at 15 by the user. Cut and gone (enum values and builders deleted before anything shipped): Ash Fox, Barn Owl, Black Lamb, Bone Serpent, Crypt Spider, Ember Drake, Ferret, Gold Scarab, Hedgehog, Piglet, Tortoise, Lantern Snail. A new pet starts from the user's ask. Once committed, `Kind` and `Pets` are append only.

**Code:** `Player/PetCompanion.Breeds.cs` `BuildBreed` builds the new four (`BuildWhelp`, `BuildHomunculus`, `BuildSkullCrab`, `BuildJelly`; helpers `Seg`, `Lit`, `Blob`, `TintedPart`, `Eyes`, `CrawlerLegs`). Motion in `PetCompanion`: `Flaps` (Raven, Bat, Moth, Whelp; wing rate Moth 30, Bat 26, Whelp 17, else 22), `Flies` (Flaps + Wisp + Void Jelly), `Crawls` (Skull Crab). The jelly pulses its bell and trails tendril pivots (in `legs`); the Whelp growls like the Bone Hound; the Homunculus is a brass-bound amber jar (base, hoop, neck, five straps, cork, wax seal) with a curled figure whose head turns.

**Perks** (`PetPerks`): each new pet has its own text ("Bites enemies attacking you", "Lights hearths; provides light", "Chests may yield an extra potion", "Removes poison every 10 s"); the effect runs through `PetPerks.Family`: Whelp = Bone Hound, Homunculus = Candle Imp, Skull Crab = Mimic Pup, Void Jelly = Plague Toad.

## Trinkets (27)

`Cosmetics.Kind.Trinket` (appended); `Cosmetics.Trinkets` is append only, at most 31. `NetworkPlayer.TrinketCos` -> `BuildBody(..., trinket)` -> `Art/TrinketArt.Dress` (`Count` 27): `Measure` reads the torso's direct children for the chest front and waist; pivots Belt/Back/Shoulder/Chest hang under "Trinket"; the lantern and bell swing on `RegaliaSwing`. `Art/Dressing` holds the shared part helpers (Wear, Glow, Rod, Strap, Chain, Link, Candle, Ring, Cone, Range; colours Wax, Fire).

| Slot (`SlotOf`) | Trinkets |
|---|---|
| Belt 1-12 | Reliquary Vial, Skull Lantern, Gambler's Bones, Brass Hourglass, Grave Bell, Gaoler's Keys, Chained Ledger, Pilgrim's Scallop, Straw Poppet, Vial Bandolier, Rosary of Teeth, Fat Purse |
| Back 13-18 | Order Pennon, Lantern Pole, Bone Totem, Scroll Case, Gravedigger's Spade, Shrine Bell |
| Shoulder 19-20 | Ossuary Epaulette, Shoulder Shrine |
| Chest 21-24 | Raven Charm, Abyssal Eye, Sunburst Medallion, Fang Necklace |
| Merch 25-27 (`MerchSlots`) | Tallyman Doll (Belt), Tally Sticks (Back), Ledger Lantern (Chest): sold at the Tally Goods stall |

Wardrobe: a TRINKETS tab; tabs wrap to two rows past six; the preview turns to show the trinket's side. Fixed after the first render: brighter keys on a bigger ring; the ledger 1.3x at the hip with red covers; the rosary a U of 15 beads with teeth on every other bead and a cross; the spade's blade on the end of its haft.

## Enemy act garb (24)

`Art/ActGarb.Dress(rig, kind, act, variant)` dresses Warrior, Archer, Ghoul, Brute, Shieldbearer and Necromancer for acts 1-4 (act 0 keeps the Ossuary skeleton), seeded `variant * 31 + act`. It runs in `EnemyBrain.OnNetworkSpawn` (`DungeonDirector.Act(Layout.Depth)`, `CharacterArt.SkeletonVariant`) before `MeshKit.MergeRig`, and in SmokeTest (model library, gallery).

**Files:** `ActGarb.cs` (palette, dispatch, helpers), `ActGarb.Drowned.cs`, `.Court.cs`, `.Cathedral.cs`, `.Abyss.cs` (one method per kind, e.g. `DiverWarrior`, `AnchorBrute`). Helpers: `Hat(rig)` = the "Garb" pivot on the Head; `Grip(rig, keep...)`, `Shield(rig)`, `Bow(rig)` empty those pivots (keeping named children, e.g. the necromancer's `Orb`, which holds `OrbLight` and is in `GlowRenderers`: move it, never delete it); `BareHead` strips KettleHelm/BrokenHelm/Helm/Hood/Horn/Hair; `StripKit` strips pauldron, round shield, tabard, quiver, arrows, cloak, scarf; `Eyes(rig, l, r, scale)` moves or grows the eye glows; `Spikes`, `Tendril`, `Kelp`, `Barnacles`, `Net`, `Shard`, `Strip`, `Recolour`, `Bones`; meshes ShardMesh, SpineMesh, CrownPoint, BarnacleMesh. Every new part goes through `Dressing.Wear`/`Glow` (named Garb/GarbGlow).

| Kind | Act 1 Drowned | Act 2 Court | Act 3 Cathedral | Act 4 Abyss |
|---|---|---|---|---|
| Warrior | brass diving helmet with portholes, corselet, hose, cork bandolier, harpoon, ball and chain | plumed armet with visor, cuirass, faulds, halberd | bucket helm, surcoat, penitent cross on the back, morning star | shard crown, third eye, tendrils, jagged obsidian blade |
| Archer | sou'wester, whalebone bow, creel, net with floats | cocked brim, plume, ruff, doublet, puffed sleeves, gilded recurve (mantle stripped) | capotain, long coat (sweep 300), stake bandolier, black bow | one big eye (x2.8), spines, tendril bow |
| Ghoul | crab pincer arm, angler lure, fins | two-colour cap with 3 belled tips, motley, marotte | scold's bridle, back cross, scourge | mandibles on the JawHinge, 9 eyes, back and shoulder spines |
| Brute | anchor weapon, barrel armour (sweep 290), rope coils | pointed hood, cape, apron, headsman's axe | censer slab raised to y 0.98 with a post so the back weak point stays visible, chains, shoulder candles, censer flail | 6-segment horns, back shards, crystal club |
| Shieldbearer | conch helm, clam fan shield with a closed backing plate (pivot euler (0,0,128), child (90,0,0)), trident | crowned great helm, pavise, glaive | candle sallet, triptych shield, processional cross | obsidian helm, horns, rift slab, crystal lance |
| Necromancer | coral antlers, net shawl, driftwood lantern staff (Orb moved into the lantern) | tall hat, crescent, stars, armillary staff | mitre, cope, crozier (Orb at the curl) | broken halos, eye stalks, floating-eye staff |

**Fixed after renders:** the court archer's ruff sat under the mantle (mantle stripped, ruff at y 0.58); the act-4 ghoul was too subtle (mandibles and nine eyes); the censer slab hid the brute's weak point; the act-4 brute's horns curled into a handle (joint bend (-8, 0, side*15)); the clam shield's backing plate faced into the shield.

**Keep working:**
- Head garb hangs under a "Garb" pivot on `rig.Head`, so `HitZones.MeasureHead` ignores it; a helm meant to count as head sits on Head.
- The Shieldbearer's "TowerShield" pivot on ArmL stays (`rig.SetGuardShield`; `ShieldbearerBrain` and `WardenBrain` find it by name): change its children.
- The Archer's "BowGrip" pivot on ArmL stays (`rig.OffhandItem`, turned by the Draw action).
- `MergeRig` runs after the garb; leaf parts carrying extra components stay unmerged.

**Skeleton rig** (`CharacterArt.BuildSkeleton`): body scale Brute 1.45, Ghoul 0.92, Necromancer 1.05; Hips (0, 0.92, 0); Torso pivot at the hips; Head at torso (0, 0.66, 0), skull about 0.27 tall, eyes `EyeL/EyeR` at (+-0.045, 0.128, 0.118); arms (`BuildBoneArm`) at (+-0.21, 0.58, 0), hand near y -0.61. Weapons hang on `Grip` = Pivot(ArmR, (0, -0.6, 0.02), euler (80, 0, 0)): grip +Y points forward, +Z down, +X right, so a weapon is foreshortened from the front. Judge weapons from the side or back shot, heads and chests from the front and bust shots.

**Base parts to strip or replace:**
- WARRIOR (`DressWarrior`, by `SkeletonVariant`): Handle/Guard/Blade, Haft/AxeHead/AxeBack, Haft/MaceHead/Flange or Shaft/Spearhead; BrokenHelm or KettleHelm; optional Pauldron, Tabard/TabardBack, RoundShield pivot on ArmL.
- ARCHER: BowGrip (Limb-3..3, Grip, String), Quiver, Shaft0-5, Fletch0-5, Bracer, Hood, Mantle, optional Scarf, cloak (`GothicKit.Cloak`: CloakHang > Cloak).
- FLESH BODIES (`CharacterArt.Flesh.cs`: `StripBones` removes every skeleton renderer, `FleshBody(rig, FleshLook)` builds pelvis, waist, chest, belly, neck, shoulders, limbs and hands or claws `Claw0-3` from `Skin`, `Girth`, `Belly`, `Limb`, `Reach`). Built on it: Siren Husk, Flagellant, Lanternwight, Ghoul, Hoarder (and the Plaguebearer through the Ghoul), Bone Piper, Frost Wight. The Stalker strips the bones and builds its own body. Each makes its own `EyeL/EyeR` or glow renderers.
- GHOUL (`CharacterArt.Ghouls.cs`): gaunt long-armed flesh body hunched 30 degrees, ribs through the skin, Hump, SpineKnob x7, Gut, an elongated Skull with Snout, Jaw, red Maw and two rows of Fang, Brow, pointed Ear, lank Hair x9, Rags and RagStrip x5.
- HOARDER (`CharacterArt.Ghouls.cs`): fat, hunched miser (Girth 1.35, Belly 1.3): Breeches, Belt and Buckle, four Purses, a red Vest, gold Chains, SackRoot > Sack with Patches, SackTie and Coins (the weak point stays on the sack), Straps, jowly head with Nose, GoldTooth, Ears, a red Cap and gold Circlet, rings and a Pouch in the right hand.
- BONE PIPER (`CharacterArt.Revenants.cs`): thin grey body in a long split Coat and CoatBody with bone Toggles, a bone SkullMask with Sockets and MaskTooth, a tall HatCrown, HatBrim, HatBand and Feather, a PipeBag pivot (BagHide with five BagRibs, the weak point), three Drones and the Chanter in the mouth (DroneGlow and Holes glow).
- FROST WIGHT (`CharacterArt.Revenants.cs`): pale blue clawed body, Shroud with FrozenRags and RagIcicles, an IceGrowth of seven IceSpurs bursting from the right shoulder, back Crust, Cowl, an icicle Beard, five IceShards on the head, ArmIcicles, Handle and IceBlade.
- LANTERNWIGHT (`CharacterArt.Keepers.cs`): thin grey wax body, WightRobe, Rags, WightMantle, ChestDrip, a WaxSkull with WaxPool, sealed lids (LidSeam), a stitched mouth (MouthSeam, Stitch x5), nine Drips and four Candles with CandleFlames on top (the glow renderers); the LanternStaff, CagedLantern, Taper and OilFlasks are unchanged.
- BRUTE: Pad and Spike0-2 on each arm, Belt; grip Haft, Head, Band, MaulHead pivot, HaftWrap0-3.
- SHIELDBEARER: TowerShield (Face, RimTop, RimBottom, RimSide, Boss, SigilV, SigilH), Shaft/Spearhead, Helm.
- NECROMANCER (`BuildLich`): Robe (hips), Mantle, Hood; grip Staff, Knop, Orb, Claw0-3, OrbLight; `CasterHorns` (Horn pivots with HornSeg/HornJoint); MantleSpine x5.

## Gallery (`-galpart o`)

Windowed, for when the user is not playing: `cd Builds/DeepboundNext && ./Deepbound.exe -gallery "<ABS Windows dir>" -galpart o -port 7820 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -retrosize 0 -logFile "<dir>\gallery.log"`, output in `Builds/gallery_models`.

`SmokeTest.ModelLineup` builds a stage at (5000, -4000, 0) on a dark cloth disc (radius 9) with a 30 deg FOV camera and stage lamps; `Frame(bounds, name, yaw, pitch)` fits the eight bound corners with a 1.08 margin. Shots: `o_piece<kit><i>_<slug>_a` (yaw 215, pitch 18) / `_b` (145, 30); `o_pet<NN>_<slug>_a` (215, 16) / `_side` (270, 6); `o_foe_<Kind>_act<0-4>_front` (200, 8) / `_bust` (195, 4, top 54% of the bounds) / `_back` (30, 10); `o_trinket<NN>_<slug>_close` / `_body`. Contact sheets need a short PIL script (none in the repo).

`-galonly "<families>"` (any of `piece wall pet foe trinket`, space separated, default all) limits the lineup, e.g. `-galonly foe` for the garb alone. Wall pieces render in front of a 4.5 x 4 m stone slab that is left out of the framing bounds: `o_wall<kit><i>_<slug>_a` (yaw 180, pitch 8, straight on) / `_b` (215, 20).

**Framing (checked 2026-12-06):** `BoundsOf` skips particle, trail and line renderers. The foes' bounds are about 2 m and fill ~80% of the frame height; they only looked small in contact sheets of uncropped 16:9 shots. Crop to the middle ~45% for foe sheets.

## Feat unlocks (14)

The rules (the user, 2026-12-06): only the player who performs the feat earns it; every unlock stays secret until earned; a locked feat item is blacked out in the wardrobe and named "???" with no hint; feat items cannot be bought.

**Code:** `Progression/Feats.cs`: `Feat` enum (append only, at most 31), bits in Prefs `deepbound.feats` (in memory while `Deeds.TestMode`). `Cosmetics.Item.NeedsFeat` marks a feat item (Cost 0, `NeedsBoss` -1): `Owns`/`Unlocked` return `Feats.Has` whatever `AllFree` says, `Hidden(kind, i)` is true until earned, `Worn` falls back to 0 for an unearned feat item, `Rewarding(feat)` names the item. Earning: the server calls `Feats.ServerGrant(PlayerProgress | playerObjectId, feat)` -> `PlayerProgress.FeatRpc` (`SendTo.Owner`) -> `Feats.Earn` on the doer's machine, which shows the title card "UNLOCKED: <ITEM>" and a feed line. Feats every player does on their own machine (a daily floor, reaching the Abyss) call `Feats.Earn` locally. Kills are credited to `Health.LastHitFrom` (the killing blow's player object id) through `Health.AnyDied` (server only). Wardrobe: a hidden row draws a black icon and "???", no subtitle, no button and no hover preview; "Show: can buy" skips feat items; an earned one reads "Earned".

| Item | Feat | Hook |
|---|---|---|
| Reliquary Vial | carry the Reliquary to the waystone | `Reliquary.ServerDelivered` carrier |
| Gambler's Bones | spin the Jackpot | `FateWheel.Resolve` spinner |
| Grave Bell | drive off the Tallyman with Holy Water | `Flasks` Holy splash thrower |
| Chained Ledger | outrun the Tallyman | `Tallyman.ServerLeave`, every living player |
| Pilgrim's Scallop | finish a Daily Descent floor | `GameHud` beside the DailyFloor deed |
| Order Pennon | keep an oath | `OathPlates.ServerTick`, the players standing on a plate |
| Bone Totem | fell a Warden | killing blow |
| Fat Purse | kill a Bone Hoarder (before it escapes) | killing blow |
| Shoulder Shrine | make the offering that fills a blood altar's chalice | `BloodAltar.ServerUse` |
| Abyssal Eye | reach the Abyss | `DungeonDirector.AbyssArrivalRpc`, after the Abyss card |
| Sunburst Medallion | fell the Pale Cardinal | killing blow |
| Castle Kitten | pet the cat below | `ShaftCat.ServerUse` |
| Mimic Pup | kill a mimic | killing blow |
| Gargoyle Whelp | shatter a gargoyle while it is still stone | killing blow while `GargoyleBrain.Woken` is false |

The other brainstorm feats (bone hound piles, lightless hall, vigil candles, mirror room and so on) need new counters; their items keep their Renown price until then. Smoke "feat unlocks" (REQUIRED): every feat maps to exactly one item, no feat item has a price, the Jackpot trinket is hidden and unowned before, a grant to the client does not reach the host, a grant to the host does.

## Feats tied in: Records, Wardrobe, camp folk, inscriptions (2026-12-06)
- **Records** (`GameHud.DrawRecords`, every style through `UiSkin.Derive`): a "SECRETS FOUND n / `Feats.Count`" section in pale blue lists the earned feats only ("+ " + `Feats.Describe`), two columns; unearned feats stay unnamed, so the list is a tally of discoveries, not a checklist. `Feats.Count` and `Feats.Earned` are derived from the enum.
- **Wardrobe**: an owned feat item's subtitle is its `Feats.Describe` line ("Spun the Jackpot") instead of "Owned".
- **Camp folk notice worn feat items** (`CampChatter.WornNotices`, (folk, kind, item name, line)): each speaker's news first checks the local player's worn trinket/pet (`NetworkPlayer.CosmeticSlot(kind)`) and says the matching line once (`Speaker.Said`), then falls back to its usual news. 17 lines: Silas (Gambler's Bones, Fat Purse), Hobb (Bone Totem, Gargoyle Whelp), Aldric (Grave Bell, Shoulder Shrine, Sunburst Medallion), Vey (Abyssal Eye, Reliquary Vial), Corwin (Chained Ledger, Pilgrim's Scallop), the dealer (Gambler's Bones), Brann (Order Pennon, Mimic Pup), Ysolde (Abyssal Eye), Marta (Castle Kitten, Mimic Pup). `WornNoticesUnmatched()` counts lines naming no feat item (typo guard).
- **Inscriptions** (`DungeonBuilder.Inscriptions.cs`): five wall pieces carry text: Epitaph Stone (crypt), Portrait (court), Memorial Tablet (cathedral), Rune Slab and Sunken Delver (abyss), six texts each, picked by the room's wall-piece rng (same on every peer). Each text is a carved first line plus an italic second line, and ties the floors to the camp: Hobb's grandfather Odric who held the door, Marrowgut, the Ravenhold Baron, Brann's company, Aldric as a novice who left with the collection plate, Gerrit Hale's expedition and the anvil, Sister Ines singing for the court, Jory, Maud's "no wood", the four Seals, the Unsung. `PlaceWallPieces` calls `Inscribe` after each piece (text anchor 0.15 m off the face at the piece's text height); cleared with `WallPieceSpots`. `UI/InscriptionReader` (local player only) reads one when the eye is within 2.8 m flat, in front of its face, and within 30 degrees of the view, after a 0.35 s dwell; it fades in over 0.5 s at two-thirds screen height, shadowed, and hides under menus, photo mode and cinematics; never in camp. No prompt, no key: you read by looking. Every text read this session goes into `InscriptionReader.Read`; camp folk answer what you read once each (`CampChatter.ReadNotices`, checked after worn-item notices): Hobb (his grandfather Odric's stone), Aldric (his own novice tablet), Brann (Willem Ash), Corwin (his name scratched in the deep), the dealer (JORY under the portrait), Ysolde (the anvil's rune in the deep), Silas (the untithed grave), Marta (Maud), Vey (the painted-over queen); `ReadNoticesUnmatched()` joins the smoke check's typo guard. Reading is also a collection: `InscriptionReader.Remember` sets bit `DungeonBuilder.InscriptionId(text)` (texts in table-key order, `InscriptionTotal` 30) in Prefs `deepbound.inscriptions` (in memory while `Deeds.TestMode`), and the Records panel shows "INSCRIPTIONS READ n / 30" on the Secrets row. The smoke check also reads one text twice and a probe once: counted once, the probe not at all. Smoke "inscriptions" (REQUIRED): exactly five inscribed pieces, every text has two lines, every placed inscription sits by a wall piece, a probe stone reads when faced and not from behind, from 5 m or looking away, and no folk notice names a missing item. Gallery `-galpart p` adds `p<depth>_inscription` (1.7 m in front of the first one).
