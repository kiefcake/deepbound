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
  thread). Bestiary entries and smoke checks "siren lure", "banner bearer", "flagellant rage", "splitter splits".
- Surprises: Mimic chests (the lid breathes), Gargoyles (stone and 90% DR until approached), Bone Hoarder (flees,
  spills gold, escapes; only source of the Gilded Skull), the Mourner (moves only while unwatched), the Tallyman
  (dungeon.md).
- Variants change the silhouette, not just the colour (the user, 2026-12-06: "models, not recolours"). Hollow Throne
  knights wear `Art/PlateKit` plate.
- Every enemy wears a dark role-coloured rim (`Art/EnemyOutline`; elites gold, champions magenta, guardians crimson,
  toned down to read as a rim). Every enemy projectile and telegraph is red (`Arrows.HostileColor`,
  `Telegraph.Make` forces Harm unless `keep: true`).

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
- Boss tactics roles and Doom play a pose (Roar, Stomp, Channel, Cast, Point).

## Elites, affixes, champions (`EliteAffix.cs`, `ChampionTraits.cs`)
- Any enemy can be elite; each rolls an affix: Warded, Vampiric, Volatile, Swift, Splitting, Thorned, Frenzied,
  Gravebound, Hushing, Concussive, Emberbound (burning footsteps). Soulbound is never rolled: `ServerBind(a, b)` makes
  twins (a lethal hit on one leaves it severed and immune for 5 s; it rises unless the twin dies).
- One champion a floor (`ServerMakeChampion`, named, x1.22 size, gear + sigil hoard) with a trait from its epithet:
  Unburied, Gravefist, Hollow, Bonegnawer, Patient, Ashenhand, Tithe-Taker, Oathbreaker, Pale, Marrowgrin.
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
foes", "enemy outlines", "special tell glyph". Gallery `-galpart n` shows rest, gaze, alarm, limp and death poses.
