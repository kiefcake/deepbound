# Enemies

Current state of enemy kinds, elites, affixes, champions, AI, senses, hit zones and enemy art. Bosses and lairs are in
bosses.md. Edit the paragraph a change touches; git holds the history.

## Kinds (`Enemies/*Brain.cs`, `CharacterArt.SkeletonKind`, `DungeonDirector.PickEnemy`)
- Rank and file: Skeleton warrior, Archer (sidesteps after a shot), Shieldbearer (tower shield blocks 85% in front
  until a kick or Shield Bash opens it), Ghoul (pairs, pounce), Bone Brute (hurls powder kegs), Sunderer, Necromancer
  (heals, raises, opens Soul Rifts), Wraith (ethereal -60% unless chilled/stunned/marked/consecrated), Choir Acolyte,
  Plaguebearer (spit, poison cloud on death), Frost Wight (frostbite, Frost Nova), Hexer (Weakness), Entling (roots),
  Orbweaver and Bone Piper (bullet patterns; a near miss is a GRAZE that charges the ultimate), Tongueless Cantor
  (Hush circle silences), Rime Magus (drifting blizzard), Ink Lamprey (blinding ink), Withering Hag (Curse: x1.4
  taken), Bell-Ringer (jumpable toll ring silences), Slime, Imp, Fiend, Lurker (hangs from ceilings), Mirror Nun,
  Tormentor.
- Act kinds: Siren Husk (act 1; 2.5 s song pulls players in sight toward her, weak and capped; a hit of 8% of her health
  breaks it and staggers her), Standard-Bearer (act 2; plants a breakable `Breakable.Kind.WarBanner` that gives enemies
  within 7 m +25% damage via `EnemyBrain.DamageScale` and a gold ring; he retreats behind allies while it stands; breaking
  it staggers him 2 s), Flagellant (act 3; +8% attack speed and damage per hit taken, max 5, welts and red glow grow, at 5
  a lunging triple lash that spends the stacks; stuns clear them), Abyssal Splitter (act 4; splits into two Splitlings
  at 30% health that cannot split; Splitlings meeting within 6 s merge into one Splitter at 60%, tethered by a violet
  thread), Lanternwight (acts 1-3; while the caged lantern on his pole is lit, foes within 8 m (and 4 m of height) cannot be backstabbed or caught unaware and take 25% less damage from players standing outside the light (`EnemyBrain.Lantern.cs`, white ring); the lantern is a weak-point hitbox, 15% of his health in hits douses it and drops it. Dropped into water it drowns at once (splash and steam) and he fights on without it. Otherwise he hurries to the nearest wall sconce within 25 m that has a complete navmesh path (none: to the lantern itself); the lantern relights only once 6 s have passed and he has reached that flame, so stuns, slows and body-blocking delay it, and after a further 6 s grace it relights wherever he is so a blocked path cannot strand him. A gold safe ring under the lantern shows the stand spot for the whole wait; a player standing on it at the moment it would relight keeps it dark for good. A relit floor lantern lights the area, dims visibly while a player stands on it (computed on every peer from synced positions) and is snuffed by 1.5 s of standing, or he carries it back to the pole. He walks his lantern errand even with no target (`EnemyBrain.TickErrand`). When he dies the lantern falls beside the body and goes out, so the light ends with him), Chain Warden (acts 2-4; every 9 s hooks the furthest player within 14 m and 3 m of height who is not already seized, with a 0.9 s wind-up under a red line, reels them in over 1.2 s and slams them once for 70 base flat damage with depth and party scaling minus DEF, only if they are within 3.4 m and 2 m of height (no slams through floors); breaking line of sight or dodging as the hook lands makes it miss; arrows, spells, a hit of 8% of his health or a stun snap the chain, the last two stagger him; the chain links are weak points only ranged hits reach; his death or despawn mid-reel drops the chain and its telegraph at once). Bestiary entries and smoke checks "siren lure", "banner bearer", "flagellant rage", "splitter splits", "lanternwight light", "lanternwight relight", "lanternwight dies dark", "chain warden reel", "chain warden counters".
- Surprises: Mimic chests (the lid breathes), Gargoyles (stone and 90% DR until approached), Bone Hoarder (flees,
  spills gold, escapes; only source of the Gilded Skull), the Mourner (moves only while unwatched), the Tallyman
  (dungeon.md).
- Variants change the silhouette, not just the colour (the user, 2026-12-06: "models, not recolours"). Hollow Throne
  knights wear `Art/PlateKit` plate (also the Drowned, Hollow King, Twice-Crowned and Aldous): a moulded cuirass with
  a keel, plackart, rolled waist and neck edges, rivets and leather side straps; two-lame gorget; faulds and curved
  tassets; domed pauldrons with lames and spikes; tubular rerebraces, vambraces, cuisses and greaves with ridges,
  cup couters and poleyns with fans; a moulded great helm or an open war helm with cheek plates.
- Enemy bodies are sculpted from `Art/BeastKit` primitives (swept tubes, warped blobs, horns, claws, extrusions and
  double-sided cloth patches and drapes), never boxes: bone skeletons have an anatomical skull, jaw and teeth, twelve
  vertebrae, a six-pair ribcage with sternum and clavicles, a pelvis and jointed hands and feet
  (`CharacterArt.Bones.cs`); flesh foes share `CharacterArt.Flesh.cs` muscles. Soldiers (`.Soldiers.cs`: weapons,
  helms, tabard, shields, bow and quiver, brute armour, lich robe, hood and mantle), casters (`.Casters.cs`), devils,
  ghouls, the stalker, revenants, siren and flagellant, the Gargoyle, Mourner, Entling and Mimic (`.Statues.cs`, the Mimic
  wears the real chest's `PropKit` body and lid), the King and the Wraith (`.Royal.cs`) all keep their rig pivots
  and the part names brains, hit zones and garb look up. `BeastKit` lowers segment counts by 30% above a floor, so
  a common foe lands near 6-9k triangles after `MergeRig`.
- Every enemy and boss rig gets a distance model after `MergeRig` (`Art/RigLod`, `RigLodSwitch`): each merged
  bone-frame mesh is simplified by `WornLod` to 38% of its triangles on a worker thread, and the switch swaps the mesh
  on the same renderer, so pose, tints, glow and state need no copying. Glow parts are kept; non-glow parts under
  1.5 cm are dropped. The switch is at 11% of screen height with 5% hysteresis, and the cull at 2%. Reduced meshes are
  cached by mesh content and freed with the last rig that uses them; the rig shows the full mesh until every part is
  ready. Batch mode skips all of this, so the smoke test does not cover it: check it with `-galpart E`.
- Every enemy wears a dark role-coloured rim (`Art/EnemyOutline`; elites gold, champions magenta, guardians crimson,
  toned down to read as a rim). Every enemy projectile and telegraph is red (`Arrows.HostileColor`,
  `Telegraph.Make` forces Harm unless `keep: true`).

## The Stalker (`StalkerBrain`, `StalkerPresence`, `DungeonDirector.Stalker.cs`)
An optional roaming mini-boss, one per floor on depth 1+ with a 40% roll (never in `TestMode`, practice, daily runs, pits, or while the floor boss is sealed in; it withdraws when the boss is engaged). About 90 s into the floor it breaches from the wall of a room at least 24 m from the party (the Wall entrance) and hunts the most isolated player across the whole floor (`IsIsolated`, then farthest from the rest). With a grab ready it closes straight on its prey (no spread slot) and within 2.8 m (or its attack range, if larger) it winds up a grab for 0.6 s (coil pose, a low growl, a red lane along its reach, the special-tell glyph); the lane is locked when it starts, so stepping aside, backing off or dodging as it closes makes it whiff into a 1.1 s recovery, and a poise-breaking hit or a stun cancels it; it tries again 2.5 s later. A caught target is seized (`SeizeDrag`) and dragged 6 s toward the darkest, most distant point (furthest from torches and allies) while it bites for 30% of its hit each second; drag and retreat pace honour chill, water, enrage and wounds (`EnemyBrain.TravelSpeed`), and knockback lands during both, so a shove that opens a 6 m gap breaks the drag. The drag ends with the Stalker rearing up for 0.7 s (`CrushWind`, a roar, a red circle under the victim) before one flat maul of 1.4x its hit minus DEF; allies can still break the seize through that wind-up with the normal `SeizerHitBreak` path. After taking 35% of its max health in one engagement, or 20 s after first contact, it walks to the nearest navmesh edge and withdraws; its health fraction persists and it returns 45-75 s later. Death drops a relic triptych, gold and elite loot, and earns the Stalker deed. Cues are all sound and light: heavy footfalls, a chain scrape and a low drone through walls that swell with proximity, and torches within 11 m gutter (`StalkerPresence`). It never shows on the minimap. Art: tall bone figure, rib cage with a dim heart-light, over-long arms with talons, knuckle gait (`GaitKind.Knuckle`), poses `RigAction.Breach` and `Withdraw`. Smoke checks "stalker hunts", "stalker grab tell", "stalker retreats". The force flag is `DungeonDirector.ForceStalker`; `ServerDebugStalker` spawns it directly.

## Animation (`Art/HumanoidRig.cs`, procedural)
- Every enemy is a `HumanoidRig` driven by `RigAction` poses (anticipation, hit, recovery), breathing idles, hit flinch,
  a stagger on a heavy hit and a falling death. New poses: `Sing` (Siren Husk song: arms open, head back, swaying),
  `Wobble` (Splitter and Splitling spawn pop), `Cataclysm` (act master desperation gather and slam).
- Soft bodies (`rig.Soft`: Slime, Abyssal Splitter, Abyss Eye) squash and stretch the torso: idle jiggle, wind-up
  crouch, strike stretch, flinch dent, death collapse into a flat puddle.
- Ranged foes override `EnemyBrain.RangedPose`/`RangedRelease`: Imp Hurl, Plaguebearer Retch, Tormentor Cast; the release
  frame lands on the shot. The Imp hops with `HopBack`, the Hoarder startles and vanishes, the Gargoyle roars awake,
  crouches into its dive (`Leap`) and recovers grounded, the Mimic pounces when it springs.
- Flagellant: `Rig.Agitation` (0-1 from rage stacks) adds a hunched jitter; each lash alternates sides and the last
  one ends in a recovery pose. Standard-Bearer: the plant pose is timed so the pole drives in as the banner appears.
- Ghoul Kennel ghouls rest in `RestPose.Sleep` (`Emote.Sleep`): curled up, eyes dimmed, slow breathing; waking plays
  an alarm start.
- Reliquary: ward arm guard while the Ward case stands, hymn conducted (`Conduct`), spinning sweep (`Rig.Pirouette`
  turns the body through each `SweepStrike`), fused cases fly into the chest; cases sway and jolt when struck.
- Crush: a heavy attack winds up with `CrushWind` (rise on the toes, arms overhead, trembling coil) and lands with
  `CrushSlam` (drive down, fold, hold). `rig.Gait` gives each kind its walk (`GaitFor`): ghoul lurch, brute/warden/entling
  stomp with a hip drop per step, wraith and robed casters glide, skeletal fighters shamble.
- Seize: `rig.SetBond` poses both bodies (set from `PlayerDebuffs.OnSeizeChanged` on every peer): the ghoul hauls with its
  arms toward the victim, the brute leans on the victim with both arms pressing; the victim claws and kicks (dragged) or
  pushes up and kicks (pinned).
- Room core: `rig.Menace` gives a taller, wider stance with a slow torso and head sweep.
- Hits: the flinch twists away from the attacker and flings the arms; a hit over about half of the foe's max health knocks
  the hips back a step. Deaths pick a style from the last hit: heavy from the front falls backwards, otherwise a crumple or
  a drop to the knees then a topple.
- Locomotion on every rig: backpedal reverses the legs, strafing splays them and leans the torso, a run leans forward,
  turning in place shuffles the feet, rising and falling in the air tuck and reach, `rig.Crouch` bends the stance.
- Boss tactics roles and Doom play a pose (Roar, Stomp, Channel, Cast, Point).

## Big hits, grabs and cores (`EnemyBrain.Crush/Seize/Prey/Core.cs`)
- CRUSH: the Heavy move of every melee rank-and-file foe (Skeleton, Ghoul, Shieldbearer, Frost Wight...) and the Bone
  Brute / Sunderer pound deal a flat `Difficulty.Crush(players, depth)` = 85 x `DepthDamage` x `Damage(players)` x
  difficulty damage (about 100 at depth 1 solo), minus DEF, never a percent of max health. Wind-up is at least 0.95 s
  with a red cone telegraph (the Brute keeps its pound circle); a poise break or stun cancels it. Archers draw every
  fourth arrow for 0.7 s under a red line and loose 80% of a crush. Test mode keeps the old 1.8x heavy
  (`EnemyBrain.CrushInTests`).
- GRAB AND DRAG (Ghoul): a pounce that hits an isolated or rearmost player seizes them (`PlayerDebuffs.ServerSeize`,
  kind Drag). The Ghoul backs away at 62% pace towards the dark, away from allies, pulling the victim along and biting
  for 35% of its hit each second, for at most 7 s (12 s cooldown). The victim cannot walk or jump.
- PIN (Bone Brute, Sunderer): 40% of pounds pin the victim under the Brute (kind Pin): helpless (`PlayerLife.CanAct`
  false), crushed for 30% of its hit each second, 10 s at most.
- BREAKING FREE: mash Jump (drag +0.09 a press; pin +0.05 alone, +0.02 with a standing ally, so a pinned player needs a
  teammate); an ally holds Use within 2.6 m (+0.5 a second); every hit on the seizer adds 0.34 (an ally's hit counts as a
  rescue); a stun, the seizer's death, a downing or Holy Water frees at once. 1.0 breaks it and staggers the seizer.
  Warded or Ironbark players cannot be seized. Seizing is off in test mode (`EnemyBrain.SeizeInTests`). Show: a dark sinew
  tether between seizer and victim (`Art/SeizeTether`), a pulsing red ring under a pinned player, HUD line with the controls.
- PREY (`EnemyBrain.Prey.cs`): a player with no standing ally within 8 m (and at least one standing ally elsewhere, so
  never solo) is ISOLATED: foes notice them from 1.5x further and gain 4 threat a second on them within 22 m, which
  pulls fighting foes off the group. Idle foes within 22 m walk to a downed player's body for 4 s and look for revivers
  (existing reviver pressure).
- ROOM CORES: `ServerMakeCore(followers)` flags a foe (`CoreFlag`): 1.2x taller, violet eyes, a floating halo ring with
  three orbiting shards (`Art/CoreHalo`). While it lives it renews the Standard-Bearer buff (+25% damage, gold ring) on
  its screen within 16 m every 0.5 s. When it falls the buff drops at once, the screen falters 0.9 s and half the
  non-elite rest rout for 7 s (flee from the nearest player, then return). Placement is in dungeon.md.

## Elites, affixes, champions (`EliteAffix.cs`, `ChampionTraits.cs`)
- Any enemy can be elite; each rolls an affix: Warded, Vampiric, Volatile, Swift, Splitting, Thorned, Frenzied,
  Gravebound, Hushing, Concussive, Emberbound (burning footsteps). Soulbound is never rolled: `ServerBind(a, b)` makes
  twins (a lethal hit on one leaves it severed and immune for 5 s; it rises unless the twin dies).
- One champion a floor (`ServerMakeChampion`, named, x1.22 size, gear + sigil hoard) with a trait from its epithet:
  Unburied, Gravefist, Hollow, Bonegnawer, Patient, Ashenhand, Tithe-Taker, Oathbreaker, Pale, Marrowgrin.
- Growth stacks (elite x1.18, pack core x1.2, champion x1.22) but stops at the foe's roof (`EnemyBrain.Roof`, set by
  the server at spawn from `Occupancy.RoofAt`): the room's height less 0.8 m (a cellar's 3.6 m less 0.8 m), never above 4 m.
- An elite below 50% rallies nearby foes once (enraged 6 s).

## AI (`EnemyBrain.cs` and partials)
- THREAT: a per-enemy table on the server; hits add damage x `ClassThreat` (Knight 2.6 ... Rogue 0.7); blocks, Bash and
  War Cry add more; healing spreads threat; it decays. `PickTarget` switches only past 1.2x the hunted player's rage.
  Elites, champions and bosses sync it for the HUD rage bars.
- MOVE SET (melee non-bosses): Heavy, Flurry, Sweep, Lunge, each with its own wind-up pose and tell. After a blow the
  creature RECOVERS (weapon low, eyes dimmed): a PUNISH hit there deals x1.2. `MeleeStep` lets melee players step in.
- SWING TURNS: no more than 3 (4 on Torment) foes wind up on one target at once; the rest circle at reach.
- TACTICS (`EnemyBrain.Tactics.cs`, gated by `Wits` 0.35 + 0.07 tier): dodge incoming arrows, leave danger
  (`AiDanger` zones), hesitate, retreat to a healer below 30%, ranged kite, reposition for a clear line, spread round
  the target, pressure revivers.
- ENTRANCES: anything raised mid-fight climbs out of a wall, heaves up through the floor or steps from a rift after a
  0.9 s tell, taking x1.5 while emerging. Swarms by act; breach patrols from depth 4 hunt the party.
- STUNS stop everything (`HeldByStun()` first in every Update); `Art/StunDaze` shows it.

## Senses (`EnemyBrain.Senses.cs`, `EnemyBrain.Rest.cs`, `EnemyGaze.cs`)
- SIGHT: a cone (62°, 110° when alert) round the head's axis, plus 2.6 m all round. Bosses, Mourners, Mimics,
  Gargoyles and hanging Lurkers see all round.
- SUSPICION: an unaware foe that sees you stops, turns and shows a grey "?" while suspicion fills (0.3-1.2 s by
  distance, faster when alert, slower when resting); break the line before it fills and it searches or shrugs.
- HEARING (`DungeonDirector.Hearing.cs`): blows are heard at 16 m and sprinting at 11 m (walls damp it); walking is
  silent. Idle foes go to look; shouts in voice chat wake foes within 10 m.
- LOSING TRACK: unseen for 6 s beyond 6 m, a foe searches your last seen spot (a Rogue's smoke).
- UNAWARE OPENERS: a calm foe with no target takes x1.5 from the first blow (pale gold UNAWARE).
- PACK CALLS: a spotter points or startles; allies within 12 m look and join after a delay by distance.
- GAZE: `GazeNow` (Ahead/Watch/Point) is synced; the head shows what the server cone sees. The Rogue's Ambush reads it.
- FALLEN ALLIES: foes that see a body glance at it and turn alert; an elite's fall makes them falter 0.6 s.
- RESTING: 30% of room foes sit, kneel in prayer or feed on a carcass; they see less and rise when they commit, are
  called, hear something or are hurt.
- WOUNDS: below 45% health legged foes limp and slow; deaths fall away from the killing blow.

## Hit zones (`Combat/HitZones.cs`, `Health.DistanceToBody`)
Hits test the creature's own capsule. HEADSHOT x1.5 ranged / x1.25 aimed melee (bosses less). WEAK POINTS (glowing
marks: brute back rune, phylacteries, gargoyle heart, hoarder sack, mimic maw, boss cracks and gems) x2 / x1.6 at most
every 1.4 s per creature, then a burst hits neighbours; beasts enrage when struck there. Backstabs x1.35 (bosses 1.2).

## Afflicting foes
Weakness (Hexer), Curse (Hag), Blind (Lamprey), Silence (Cantor, Bell-Ringer, Hushing), Daze (Brute pound, Gargoyle
dive, Concussive), Frostbite (Frost Wight, Rime Magus), Poison (Plaguebearer), Sundered and Confused. Each has a
telegraph, a screen picture and counterplay (Holy Water cleanses).

## Tests
Smoke checks include "enemy senses", "resting foes", "swing turns", "punish the opening", "unaware opener", "noise
draws the dead", "enemy dodges", "retreat to healer", "elite rally", "soulbound twins", "champion traits", "debuff
foes", "enemy outlines", "special tell glyph", "room core", "grab drag break", "pin freed by ally", "hunts the isolated". Gallery `-galpart n` shows rest, gaze, alarm, limp and death poses.
