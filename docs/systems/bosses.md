# Bosses

Current state of guardians, Wardens, lairs, arenas, phases and telegraphs. Edit the paragraph a change touches; git
holds the history.

## Who ends each floor
Ten floors in five acts. The first floor of an act ends at its WARDEN (`Enemies/WardenBrain` plus one partial per act),
the second at the act's master (`bossPrefabs[act]`). Floor 10 is the Unsung.

| Act | Warden (floor) | Master (floor) | Lair keeper |
|---|---|---|---|
| 0 The Ossuary | Marrowgut (1) | Gravewarden (2) | Mother Marrow |
| 1 The Drowned Vaults | the Drowned Knight (3) | Tide Lich (4) | the Lantern Fisher |
| 2 The Hollow Throne | Sir Aldous Vane, promoted (5) | Hollow King (6) | the Twice-Crowned |
| 3 The Black Cathedral | the Choirmaster, promoted (7) | Pale Cardinal (8) | Mother Veyle |
| 4 The Abyss | Gorr, promoted (9) | The Unsung (10) | none |

Vharoth guards the optional CINDER PIT. The Reliquary guards the optional RELIQUARY VAULT (Black Cathedral floors).

## The ramp
Each fight adds one idea to the last and the solo target time climbs about 20 s per floor. Health (GameBuilder):
Marrowgut 1400, Mother Marrow 800, Gravewarden 1900, Drowned Knight 2100, Lantern Fisher 1300, Tide Lich 2400,
Aldous 2800, Twice-Crowned 1500, Hollow King 3700, Vharoth 4000, Choirmaster 4700, Mother Veyle 2000, Cardinal 5200,
Reliquary 4500, Gorr 5000, Unsung 6000 (+15% per missing Seal).

| Boss | Solo target | Gates | Teaches |
|---|---|---|---|
| Marrowgut | 70-90 s | 66% Ossuary Avalanche, 33% Marrow Unbound (form) | one delayed swing, a Kneel punish, a lob, a gold wall gap, one ring jump |
| Mother Marrow | 50-65 s | 70% Cocoon, 40% Tangle, 15% Unknit (form) | ankle threads to jump, knitters that anchor them, a grab |
| Gravewarden | 100-130 s | 70% The Door Knocks Back, 40% Last Stand (form), 15% The Grave Breathes | a guard you walk around, baiting a charge into a wall, a staggered double fan, a rotating cross |
| Drowned Knight | 120-150 s | 70% High Tide, 40% Drowned in Full (form), 15% Down Into the Dark | long reach, a self-reel gap closer, a distance mixup, a moving ring gap, an in-then-out donut |
| Lantern Fisher | 80-100 s | 60% The Black Water, 25% Lights Out (form) | an ambush loop: flush the lure, dodge the Breach, break the reel; a decoy lure late |
| Tide Lich | 140-170 s | 70% The Tide Turns (form), 40% The Drowning Deep (survive 11 s), 15% Last Tide | a rooted caster behind a current, concentric flood bands |
| Aldous | 160-190 s | 75% Phalanx, 45% Banner of the Throne (form), 20% Last of the King's Guard | a posture guard you break, a counter for mashing, a formation you flank |
| Twice-Crowned | 100-130 s | 66% The Exchange, 33% As One (form) | a duo where the safe lane leads to the next crowned body |
| Hollow King | 180-220 s | 75% Audience (survive 12 s), 50% Crown's Judgement, 25% The Last Crown (form) | rule-based decrees, a travelling sweep, a bullet halo |
| Vharoth | 200-240 s | 66% The Bellows Roar (form, fifth stage), 33% The Furnace Heart (survive 9 s) | a stage cycle that grows, a stream you outrun, a burning skid lane |
| Choirmaster | 190-230 s | 75% The Choir Sings (survive 9 s), 45% The Second Choir, 20% Crescendo (form) | tempo: everything lands on an audible beat; acolytes are emitters you silence |
| Mother Veyle | 120-160 s | 50% Five Panes, 25% Shattered Glass (form) | find the true body, crossing corridor walls, a confession duel |
| Pale Cardinal | 210-250 s | 70% Excommunication, 40% Last Rites (form), 12% Final Hymn (survive 10 s) | room-filling light: lattice, marching rows, a triple bell, a rose window |
| The Reliquary | 190-230 s | 50% The Saints Fuse (form) | break the glass cases on its back: each one removes a gift (mending, a hymn ring, a front guard) and staggers it |
| Gorr | 220-260 s | 75% Rot Rising, 45% Rot Bloom (survive 8 s), 20% The Belly Opens (form) | body-mass melee, a breakable grab, a belly flop that speeds the void |
| The Unsung | 240-300 s | 80% Seal Wardens, 60% Echoes (form), 40% The Silence (survive 12 s), 20% The Last Morning (form 2) | a medley of the masters' signatures and an eclipse finale |

## The fights
- **Marrowgut** (`WardenBrain.Marrowgut`): two-hit strings, the Grave Hammer holds 0.55 s at its apex, the Heel Stomp
  holds its raised leg, a fist stuck in the floor opens a Kneel. Bone walls rise from his feet in bursts of three with a
  gold gap that narrows 4.0 to 3.2 m. Marrow Unbound adds a third hit, the hammer shockwave ring and the Colossus Drop
  leap on far targets.
- **Gravewarden**: shield up in front (x0.55 taken solo from the front, a 1.4 s opening after each mace ender). The
  guard is a wall you walk around. Shield Charge at range: a wall stops it and dazes him, a Knight's raised shield
  stops it too. Grave Rend: two staggered fans, the second offset to a random side. The Door Cross is a rotating
  four-arm stream that knocks 36-45 degrees each beat. Last Stand throws the shield (it lands as real cover), he takes a
  flail with a five-hit string whose three spins drift toward you, and the Grave Rush (6-12 m) ends in a Kneel. The
  Grave Breathes: a rooted Exhale (punishable) with two orbiting soul streams.
- **Drowned Knight** (`WardenBrain.Drowned`): anchor sweep to 5.6 m from mid range; the second step forks on your
  distance. The Anchor reels him across the room. Riptide rings have a gap that moves around him. Black Tide hits the
  inner circle then the outer donut. He starts the Surge arena wave himself. His add is a lamprey.
- **Tide Lich**: keeps about 6 m. Tidal fans, frost pools, the Maelstrom current that drags you while he channels
  rooted. Hug him and he Ebbs away: the hop ends in a punish that waits up to 3 s for you. The Tide Turns is a form
  change; The Drowning Deep raises concentric flood bands with dry rings between them, crossed by Surge walls. Last
  Tide adds whirlpools.
- **Aldous** (`WardenBrain.Aldous`): a posture guard (front x0.6, x0.4 deeper in the fight) that drops while he attacks
  or recovers. Mash into it and he counters; kicks and heavy hits break it into a Punish. Thrust strings hold the third
  thrust. Phalanx: royal lances and a formation whose front takes x0.2 while a guard stands, so flank it. Banner of
  the Throne changes form; Charge of the Guard is three re-aimed lunges.
- **Hollow King**: decrees from the first phase. BE STILL silences his own emitters 1 s before the toll, so freezing
  is always fair; BEGONE is broken by line of sight (cover stands in the arena). Royal Slam (held), the Kingsweep that
  travels the room, Crown of Blades. Audience survives with tolls and a blade spiral that flips on the toll. Crown's
  Judgement is the shared slam. The Last Crown is a bullet halo; the Crown Rend ender fires a gapped ring aimed at you.
  The Hush opens his volleys only while he speaks no decree.
- **Choirmaster** (`WardenBrain.Choir`): every attack resolves on an audible beat that quickens per phase; below a
  0.45 s beat the strings fall to half time. The Downbeat is his shockwave. The Choir Sings is a survival; in The
  Second Choir living acolytes are bullet emitters you silence while fighting him. Crescendo folds in the Requiem:
  rings close inward with one advancing gap.
- **Pale Cardinal**: Sermon kit (Crozier Rite, Censer Lash), the Judgement Lattice (gold empty cells are safe), the
  Peal (three bell rings 0.85 s apart, jump each), a leap that ends in a Kneel. Excommunication adds the brand and the
  Procession (pillar rows marching with a shifting 4 m gap). Last Rites grows light wings, casts a fissure shift and
  swaps the leap for Holy Descent. Final Hymn survives with the Rose Window: alternating 45-degree wedges.
- **Gorr** (`WardenBrain.Gorr`): grab and devour (allies or your own hits break it), a delayed Heel Crush, a bile-spray
  ender, adds that rot where they die, a weaving retch of fast and slow bolts. Rot Bloom erupts four waves at every
  player's feet. The belly weak point is open only in punish windows. The Belly Opens: the Belly Flop leap opens the
  belly on landing and speeds the void collapse on that side.
- **The Unsung**: the Dirge ring always leaves one gap; Grasping Dark (the Dirge waits until a grasp has landed, and no
  grasp starts while a ring is pending); Seal Wardens (Mourners) ward it. Echoes sings back paired masters' signatures
  (lattice then decree, door lane then blink nova). The Silence survives 12 s: its ring gap steps 35 degrees per ring
  with at least a 1 s gold cone, and each aimed shot locks its lane and shows it 0.6 s before it flies. The Last Morning
  runs the Eclipse to the end: stand in a Pool of Dawn; a Dirge sung during the Eclipse leaves a gap toward every pool
  (it used to leave one, so players in the other pools had nowhere to go). From Echoes on, CRESCENT ASCENSION (every
  ~24 s, `UnsungBrain.Crescent`): a 9 m red circle fills for about 1.9 s (dodging through the lift also escapes it),
  then everyone inside is lifted 2.4 m into a slowly turning crescent arc over pale light, rooted, while the Unsung
  channels. Each lifted player gets four random movement keys from the server (big glyphs, one lit at a time); the
  owner's presses go to the server, which checks them; a wrong key resets the sequence with a buzz. Finishing drops the
  player safely; anyone still held after 4.2 s is slammed (Hit x1.9). Every ally hit on the Unsung (one per 0.35 s)
  strikes a key from every held sequence (the AutoPlay bot presses its sequence every 0.3 s through
  `BotPressCrescent`). Breaking, a phase gate or death releases everyone. The Dirge, echoes, the
  Eclipse and arena shifts hold off for the whole crescent.
- **The Reliquary** (`ReliquaryBrain`, `ReliquaryCase`): a walking reliquary of gold and bone (`SkeletonKind.Reliquary`).
  Three glass cases ride its back as separate networked parts (Props team, own Health, 5% of the boss's health each,
  hittable by every attack and by the AutoPlay bot first via `BotCase`). Each lends one gift. MERCY heals the boss 2.5%
  after a 1.6 s Pray channel (a stun or stagger interrupts it). HYMN sings three slow rings, each with a gold gap
  toward where you stood when it was locked. WARD halves damage taken from a 75-degree front arc (a gold plate shows it).
  Breaking a case removes its gift, cancels what it was doing, opens a 1.6 s punish and fills stagger. At 50% The Saints
  Fuse (form change): remaining cases are drawn into a glowing chest (their gifts stay) and a three-spin reliquary
  sweep joins the kit. It drops a guaranteed relic. Entry: a gilded `ReliquaryGate` in a quiet room of floors 7 and 8
  (12% a floor, `DungeonDirector.Reliquary.cs`), which drops the party into a pit floor with an even negative seed
  (`IsReliquarySeed`; the Cinder Pit uses odd). `InReliquary` and `InCinderPit` split `InPit`: lava, ember tint and
  ghoul packs are Cinder only; the vault is a normal cathedral floor.
- **Vharoth** (`VharothBrain`): cycles brute, kindling, ember and seeker stages; each gate adds a stage. Kindling fires
  24-bolt rings with a gap; the flame stream turns slowly enough to outrun at a sprint; the Skid is a burning lane.
  The Bellows Roar adds the bellows breath; The Furnace Heart is a slowly turning six-spoke survival.

- **Warden signatures** (`WardenBrain.Signatures`, every act, first at 14 s, then every 20-26 s, not in `TestMode`):
  a held anticipation pose for 1.5 s and a gold-and-red zone shape, resolved through the gimmick zones. Marrowgut BONE
  RAKE: three lanes fanned 28 degrees round the aim. Drowned Knight CROSSING TIDES: an X of two lanes through your
  feet, then a circle where it met. Aldous LANCE STITCH: six circles stepping away from him 0.2 s apart. Choirmaster
  DISSONANT CHORD: two 155-degree cones round him with a 50-degree gold wedge toward you. Gorr BILE BLOOM: five circles
  bursting in turn round a ring, the centre gold.

- **Desperation moves** (`BossBrain.Desperation.cs`): each act master has one, fired once when it drops below 8%
  (after its last gate), only when not holding ground, in a combo, casting, dashing, punished, broken or stunned; it
  retries every 0.5 s until free. The master plays `RigAction.Cataclysm` (arms raised and trembling through the telegraph, slam on release). A 2.8 s telegraph (x0.72 at depth 8), Hit x1.0, resolved through `CastZones`; a safe
  zone with the same strike time shelters a player standing in it. Gravewarden THE GRAVES OPEN: four quadrant blocks
  strike, the cross of gold lanes between them is safe. Tide Lich THE FLOOD: the whole floor strikes except five stone
  islands. Hollow King THE CROWN SPLITS: three blade arms spiral inward over 2 s, a gold circle under the king is safe.
  Pale Cardinal THE BELL TOLLS: four masonry pillars rise, the floor strikes except the gold shadow strips behind them.

## Lairs (`World/DungeonDirector.Lair.cs`, `Enemies/LairBrain.cs`)
Acts 0-3, 60% of floors: a plain combat room that seals on whoever walks in when the sleeping keeper wakes (within
7.5 m); the gates lift once all inside are down or the keeper dies (chest, deed). Lair keepers scale once (no double
scaling). Heal pylons feed only the arena guardian, never a lair keeper.
- MOTHER MARROW: ankle threads sweep from wall spools (jump them; 1 s thread immunity after a hit), anchored by
  knitters; the Cocoon wards her while knitters live; Knit You grabs; Tangle fights inside a moving pattern; Unknit
  sends needle fans.
- THE LANTERN FISHER: the lure hunts for 5 s (4.5 s deep); three hits on it flush her into an early Breach lane. Bite
  pairs hold the second bite (a retch if you back off); break the reel for a Break. Lights Out adds a decoy lure with no
  wake and no ink rings.
- THE TWICE-CROWNED: king and shadow; only the crowned one can be hurt. A 0.9 s crown cue shows on the receiving body,
  then the Coronation Ring's gap points at it. The unseen body never starts a string off-screen. Exchange and Twin
  Charge; at 33% they merge As One.
- MOTHER VEYLE: mirror copies (the true body has a shadow and a glint); hitting a copy cracks for 0.45 s, then
  backlashes. Penance prays rooted and can be hit. Five Panes sends crossing wall pairs whose gaps meet at a confession
  point; Shattered Glass orbits shards in a gold confession ring.

## Shared boss machinery (`Enemies/BossBrain.cs` and partials)
- Bosses sleep and take no damage until the whole standing party is inside; the arena seals on `AllStandingInside`;
  an intro card names the boss, epithet and hint.
- PHASES: `PhaseGates` clamp damage at the next gate until the phase begins. Stances: Transition (immune, a line and a
  pose), ChangeForm (a transformation: new kit, new geometry on the body, the form flips 60% through), Survive(seconds),
  InvulnerableWhile(wards), Armored. Any transition cancels the running combo, non-persistent patterns and telegraphs.
  Hits of `KillDamage` 1e5+ skip everything (tests).
- COMBOS (`BossBrain.Combo`): each boss has a kit of strings picked by range and weight. Every step locks its aim at
  the start of the wind-up. A DELAYED SWING holds at its raised apex (the rig trembles, a creak loops, a swing sound
  plays 0.15 s before release). A string can fork on distance (`Far`). After a string the boss RECOVERS in a pose:
  Kneel, Plant or Recover. Only Kneel is always safe to punish; from Aldous on, a standing Recover may cancel into a
  quick poke.
- PUNISH WINDOWS (`OpenPunish`): rooted, punishable time after leaps, charges into walls, Ebbs, Exhales and enders.
- PATTERNS: bullet emitters (arms, spin, speed, orbit origins) with a warning; persistent patterns pause while the boss
  is Broken or transitioning.
- TELEGRAPHS (`Combat/Telegraph`): circles, lanes, cones and donuts with a fill, a sweep edge and a landing flash;
  enemy ones are always red, safe spaces gold. `Difficulty.Tell(depth)` shortens tells from x1.0 to x0.72 at depth 8.
  Every telegraph has a body cue and a sound.
- DASHES: charge, shield charge, Blink (vanish, arrive, a nova after a hop back) and Leap (a landing ring, Hit x1.5).
  HUNTS from depth 1 for bosses that use them; REPULSE if hugged for 3 s; shockwaves you must jump (`Combat/ExpandingRing`, shared with the toll and bell rings: one hit per player; rings, bolt walls and the arena surge all test through `SweptBand`, which covers the ground crossed since the last frame). The CHAIN (a far
  player is dragged in along a red line) misses a player inside dodge frames.
- STAGGER: weak points, stuns, kicks and bashes fill a meter; full = BROKEN for 3.5 s (x1.5 taken, patterns cut).
  Boss stuns are capped short (0.5 s) and cancel a charging wind-up, a rend or a maelstrom.
- SHARED DOOM (party of 2+): a ring under one player; its damage is split among everyone inside.
- TACTICS (`BossBrain.Tactics`, `.Roles`, `.Gimmicks`): each boss declares a `BossTactics` (movement, one role
  mechanic, an optional arena gimmick, a tint and the status effect it inflicts). They run from `LateUpdate`, never
  while the boss is in a combo, casting, dashing, punished, broken, immune or holding its ground (`HoldsGround`: each
  boss overrides it while its own special is pending - Marrowgut walls and tosses, Drowned tide, donut, anchor and
  surge, Aldous charges and fans, Choirmaster volleys, silence and verses, Gorr grab and heel, Tide Lich volleys, ebb,
  maelstrom and floods, Vharoth fan, ring, summon, stream and skid and its Ember and Bellows stages, the Hollow King
  tolls, judgement, columns and Audience, the Cardinal peal, brand and rose), and a transition aborts them. Roles and
  gimmicks never overlap: each reserves the tactics for its whole length. Natural tactics are off in `TestMode`; the smoke test drives them.
  - MOVEMENT every 8-16 s (x0.7 by the last gate): Strafe (a sidestep glide 55-95 degrees round the target), Retreat
    (glides back to 8-10 m), Leap (a telegraphed hop next to the target, Hit x0.8, a short punish) or Blink (vanish,
    0.55 s of smoke at both ends, arrive on a flank).
  - ROLE MECHANICS: Spread (a ring follows each player and bursts where they stand; some leave a burning pool),
    Soak (gold circles with one light per player needed, half the party up to two; a held circle splits the hit, an
    empty one strikes everyone), Tether near or far (two players, or one player and the boss when solo; the bond is
    gold while kept and red while broken, and a broken bond hurts both ends) and Intercept (motes drift from the walls
    to the boss; a player who touches one absorbs it for a small hit, each that arrives Empowers the boss: it takes 10%
    less damage per stack, three at most, for 20 s, worn as rising motes; its hits never grow, so the one-hit cap holds).
  - ARENA GIMMICKS (the boss channels; arena shifts and patterns hold): Quadrants (four cones round the boss, one gold,
    the gold one turns 90 degrees each 1.8 s beat, the next shown a beat ahead), Lanes (strips across the room, every
    third one strikes and the pattern marches one lane per 1.5 s beat), Closing Walls (bands close in from both sides
    in three steps to a gold strip, then the strip itself strikes) and Tile Sequence (four waves of floor tiles, each
    shown 1.8 s ahead and 0.9 s apart; a tile that just burst is never in the next wave).

| Boss | Moves | Role mechanic (from gate) | Gimmick (from gate) | Inflicts |
|---|---|---|---|---|
| Marrowgut | Leap | Spread MARROW SPURS (1) | none | Bleeding |
| Mother Marrow | Strafe | Tether near KIN THREAD (1) | none | Bleeding |
| Gravewarden | Strafe | Intercept SOUL LANTERNS (1) | Closing Walls THE CRYPT CLOSES (2) | Rotting, Bleeding |
| Drowned Knight | Strafe | Soak UNDERTOW (0) | Lanes TIDE LANES (1) | Drenched |
| Lantern Fisher | Blink | Spread INK BLOTS with ink pools (0) | none | Drenched |
| Tide Lich | Retreat | Tether far FROST BOND (0) | none (it has the floods) | Frostbitten |
| Aldous | Strafe | Soak HOLD THE LINE (0) | Quadrants THE KING'S COURT (1) | Sundered, Bleeding |
| Twice-Crowned | Blink | Soak SPLIT COURT, two circles (0) | none | Cursed |
| Hollow King | Strafe | Intercept TITHES (0) | Tile Sequence THE THRONE FLOOR (1) | Cursed, Sundered |
| Vharoth | Leap | Spread EMBER BRANDS with burning pools (0) | Quadrants THE FURNACE WHEEL (1) | Scorched |
| Choirmaster | Strafe | Soak UNISON (0) | Tile Sequence THE HYMN FLOOR (1) | Dazed, Confused |
| Mother Veyle | Blink | Tether far REFLECTION (0) | none | Confused |
| Pale Cardinal | Strafe | Intercept PENITENT CANDLES (0) | Closing Walls THE NAVE NARROWS (1) | Scorched |
| Gorr | Leap | Soak BILE GLOBE (0) | Lanes PERISTALSIS (1) | Rotting |
| The Unsung | Blink | Crescent Ascension (allies free the lifted) | none | Mania (Grasping Dark) |

- `LoneCatchUp` keeps a lone survivor's fight fair.
- ARENA SHIFTS (`DungeonDirector.ArenaShift.cs`): every ~24 s, escalating at 66% and 33%: Graves (Ossuary), Surge wave
  with one gap (Drowned), Masonry that leaves cover (Throne), lava Fissures (floors 6 and 8 and the Pit), Searchlights
  (Cathedral), Voidfall cells (Abyss). Some bosses cast a shift as an attack.
- Boss arenas have layouts (Colonnade, Dais, Ruins) and quirks (heal pylons, ballistas, chandelier, sanctum).
- Death: a column of light, torches gutter, "<NAME> FALLS"; the GRAVE LIFT cage then carries the party to camp.
- BOSS PRACTICE: from Corwin's carriage panel (host, camp, no run), any beaten guardian at 60% health and damage, no
  loot.

## Fairness rules
- No hit lands without a red shape and a sound; every safe space is gold and reachable in the tell.
- No single boss hit takes more than 45% of an expected Knight's health on the deepest floor it appears on
  (`BalanceReport.HitShares`, smoke check "boss one-hit cap").
- A guard is either a wall you go around (Gravewarden) or a posture you break (Aldous, which drops while he attacks or
  recovers); never both, and never a stall.
- Every rotating ring or row leaves a gap; a gap that moves moves at walking pace. A ring fired while several safe
  spots are lit (Pools of Dawn) leaves a gap toward each of them.
- While the Unsung holds players in its crescent it starts no other attack.
- Off-screen bodies (the Twice-Crowned shadow, Veyle's copies) never start a string unseen.

## Tests
Smoke (`-smoketest`, in `tools/run_tests.py` REQUIRED): "boss phase gate", "boss dash", "boss repulse", "boss chain
and crush", "boss swing locked", "boss hunts", "boss stagger", "shared doom", "arena shifts", "boss one-hit cap",
"lair keepers", "mother marrow threads", "lantern fisher flushed", "lantern fisher lights out", "twice-crowned as one",
"mirror nun shattered", "cinder pit", "boss desperation" (each master, forced below 8%, fires its move once and its zones resolve), "reliquary cases" (a floor of its own: three cases, pulse, hymn, ward halves the front, breaking a case removes it and staggers, fusion at 50%, relic drop), "vharoth kindling", "vharoth bellows", "boss repositions" (a strafe and a blink
each move the boss), "boss afflictions" (Drenched slows, Rotting cuts healing, Scorched stacks and burns, Bleeding
hurts only while moving, a cleanse clears them), "boss role mechanics" (spread, soak, tether, intercept), "boss arena
gimmicks" (all four resolve and strike a player who stands still), "warden signature" (each Warden casts its signature, the zones resolve), "unsung crescent" (on floor 10: a lift raises the
player, the right keys drop them safely, a held player is slammed and lands).

`-bosstest <dir>` (windowed) drops the host into each arena, runs each boss's signature checks (Gravewarden charge,
rend, door cross, exhale; Cardinal brand, lattice, procession, peal, rose, descent; Marrowgut combos and wall; Drowned
anchor, tide, riptide, surge; Aldous guard counter and break; Gorr belly; Tide Lich fan, maelstrom, floods, ebb, last
tide; Hollow King decrees and hush; Unsung eclipse and dawn gap), then walks every gate and checks the form after each
transformation and the phase signature (Last Stand shield and rush, Last Rites, Phalanx, The Second Choir voices and
beat, Crescendo, The Last Crown halo, Marrow Unbound hammer wave and drop, Audience decrees).
