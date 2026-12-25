# Camp audit (Castle Ravenhold)

Open visual findings at camp. The rule (the user, 2026-11-07): nothing should seem out of place, so never place a
prop by numbers alone; render the camp, read the sheets, log every finding here and tick it off on a fresh tour.
Closed findings are removed; git holds them.

## How to look at the camp

`Deepbound.exe -batchmode -camptour <ABS dir> -port 7813` (NOT -nographics; no window, safe while someone plays).
Writes, with no HUD:
- `plan_all.png` (2048 px = 82 m, origin at the centre pixel, north up, ~25 px/m) and `plan_NW/NE/SW/SE.png`
  (2048 px = 44.1 m, centred at +-17.1 m).
- `air_*` aerial obliques (8 high from outside the wall, 8 lower and closer).
- `walk_<x>_<z>_<N|E|S|W>.png`: head-height views every 8 m across the courtyard, four headings each.
- `eye_*_<station>_fromN/E/S/W/a/top.png`: every station from all four sides and above; `wallNN_in/along`.
- `tour.txt`: station positions relative to the origin.
- `fire_<side>_<stand|sit>`: from the spawn fire's log ring toward each side; `tent_inside_up/out/table`; `blackjack_seat/hit` (seated at the card table with a hand dealt).
- **The inspector bot**: `-camptour <dir> -tourbot` (Networking/CampInspector) stands where a player uses each station, renders with the game's own light (plus the light players carry), and writes `inspect.txt`: DARK/DIM (measured brightness), NO-ROOM-TO-STAND, BLOCKED-BY, FRONT-INTO, FACES-AWAY, CROWDED; contact sheets `sheet_NN.jpg` (use view | approach), `faces_NN.jpg` (every named person), `round_<who>_walking/there.jpg` (rounds fast-forwarded). Run it after every camp change; it takes about two minutes.
- Add `-tourquick` to skip the walk grid and the station views (about a minute instead of ten). Output is JPG now.

Layout code: `Assets/Scripts/World/Lobby.cs` (positions use `S(x, y, z)` = x and z times `Spread` 1.35 from
`Origin`; the curtain wall is at radius 35 m; the gate is north).

## Open

- [ ] Townsfolk rebuild (`World/Props.Folk.cs`), rendered with `-camptour -tourbot -tourquick` (faces, rounds, station
  sheets). Every figure is now sculpted: a head with socketed eyes, lids, lips, ears and a hairline cap, a sloped torso
  (narrower for Vey, Ysolde and Marta), jointed arms with four-fingered hands, and garb per trade. Reads well on the
  faces sheets: the band (fiddle under the chin with the bow across it, lute with the left hand on the neck, drum and
  beater), Silas (dark hood, glowing eyes, staff lantern, pack), Hobb (apron, raised hammer), Aldric kneeling at the
  shrine with a censer, Corwin on the box, Hollis and Gorm with tankards. Fixed after the first render: Silas's face
  rendered pale (Dark tinted white), Brann's mail mantle read as a steel barrel (now a short aventail), Aldric's tonsure
  read as a metal halo and his stoles were too wide, the shoulders were puffy and the torso barrel-shaped, and the women
  read as men (new proportions, Ysolde's face-framing locks, Marta's bun). Fixed after the second render, NOT yet
  re-rendered (playtest hold): skin moves from `Mat.Bone` to `Mat.Marble` (the bone cracks read as scars on every face),
  women get finer brows and rosier lips (Vey read as moustached), Ysolde's locks are broader and less white (they read
  as cords), Marta's hair is a darker auburn so her hairline does not read as a tall forehead under the kerchief, and
  Vey's shawl is a dark moss wool (the cream one read as puffed sleeves). Still open: Ysolde's face is in shadow in her
  use view (the obelisk light is behind her); Brann's face shot catches his back while he drills; Hobb's hammer held
  level from the front can read as a rolling pin; Marta's kerchief is a plain dome.
- [ ] Station inspector on the same tour: no new flags. Known ones: `tailor_vey` FRONT-INTO her own counter cloth (a
  false positive like Marta's bar), `omen_stone` and `carriage_corwin` NO-ROOM, `pond_dock` FACES-AWAY 130 degrees (it
  looks out over the water), `fire_logs` BLOCKED-BY the bonfire. Light is 0.17-0.43 everywhere (nothing DIM or DARK).
- [ ] Pond in the courtyard (third pond pass, rendered with `-camptour -tourquick`): the user called the wall annex "the worst
  location possible", so the annex is gone (the curtain wall is whole) and the pond sits at `Lobby.PondSpot` (10.8, -6.8)
  east of the central road, between the road lamps (x 4.3), the shrine and its braziers (x 19+) and the gaming tent
  (z -13). It is smaller (5.4 x 4.2 m) on its own lawn; the dock starts at the road edge. Seen on the plan and in
  `pond_from_fire`, `pond_from_road`, the dock and bank shots: in view from the fire and the road, nothing overlaps.
  Fixed after the render: the willow strands hung across the whole pond and the dock like a thicket of poles (fewer,
  shorter, crown pulled back to the bank; not re-rendered yet). Still open: the dock lantern glass reads cream at close
  range; check that folk and the cat path around the fence rather than along the road edge.
- [ ] Pond and clutter pass (rendered with `-camptour -tourquick`, which now also shoots `pond_*` from the dock, the shore,
  the road and the banks): the well is replaced by the pond. REMOVED as purposeless or in the way: the well and its
  torch; the two six-metre banner poles that flanked it; three hay bales, two barrels and a lone plank box by the gate
  road; the crate and barrel dumped behind the gaming tent; the Unsung skull trophy (a bone sphere on a stone block
  beside the road, `CampMemory`, with Ysolde's line about it). The gaming tent walls and inside roof now have colliders
  (`TentWall*` boxes 0.5 m thick, taller than the cloth; `TentRoofInside` mesh) so nobody jumps through. Still to check at
  ground level (the quick tour skips the walk grid): fish ripples and the cast on a live `-shots` run (`pastime_*_pond_*`),
  the lone festoon pole by the fire road (it carries the string lights; kept), and any clutter near the
  tailor and bounty board that the plan sheets do not show.
- [ ] Playtest batch 1, placed by numbers and not yet rendered: the Tally Goods stall at `Lobby.TallyStallSpot`
  (S(-6.6, 0, 8.2), facing +X; check against folk rounds, braziers and lantern poles and add a footprint), its effigy
  and the size of the three merch trinkets on their stands; the two rebuilt oaks (`Lobby.Tree`) by the yard and the
  plaza; the hollow tavern and forge chimneys (the dark throat should read from the yard); the twin range rails under
  the sledges; the Tallyman's turban and beard; the well catch held over the well; the standing hand torch.

- [ ] Carriage horse (rebuilt 2026-11-07, `World/CarriageRide.cs` BuildHorse/AnimateHorse): check on a tour that the
  hooves do not float ~6 cm at full stride, the knee and hock bends, bit vs reins during a head toss, hind legs clear
  of the shafts.
- [ ] Not yet seen on renders: the knife lane (`pastime_4-8`), the bell frame (`bells_1-2`), the arm-wrestle barrel
  (`wrestle_1-3`), Old Wick on his stool (`casino_8_old_wick`), rain and mist (`weather_1-3`), pet tricks
  (`pet_1-4`, `camp_9b_pet_asleep`), the camp map, the blackjack cards at their current size.
- [ ] Inspector false positives to silence in `CampInspector`: `fire_logs` BLOCKED-BY the bonfire's own collider,
  NO-ROOM at the omen stone, Corwin's box and Marta's bar.
- [ ] `camp props clear` does not cover overlaps between two pieces of batched dressing (stalls, logs, planks): check
  those by eye on the plan sheets.
- [ ] The first zone reviews (2026-11-07, Round 1) were made on the old layout and mostly superseded when the tavern,
  tent and yard moved. Run a full `-camptour <dir> -tourbot` and log what still reads wrong here.
