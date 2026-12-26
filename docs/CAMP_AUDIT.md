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
  read as men (new proportions, Ysolde's face-framing locks, Marta's bun). Second render (`Shots/camp_after_int1`, plus
  the new lit close-ups `E_folk_<Folk>_<front|quarter|face|profile>` in `-galpart E`): finer brows and rosier lips for
  the women, Ysolde's broader grey locks, Marta's auburn hair and Vey's moss shawl all read. Fixed after it, NOT yet
  re-rendered: skin moves to a new `Mat.Skin` (a warm, veinless surface baked in `ArtBaker`), because the `Mat.Marble`
  veins drew dark scar lines across every face in good light (Hobb, Corwin and Aldric were worst). The coat placket now
  follows the chest up under the collar; it used to stop at the shoulder slope and stand off the cloth like a dark rod
  with a button on its end. Brann's `face_Sergeant_Brann` shot hid his eyes under the hat
  brim because folk watched the parked player's camera and stayed in their work pose, and he was off on his round in his
  use view. Saved, NOT yet re-rendered: the tour sets `ViewCamera.Override` and keeps folk home, `CampInspector` waits for
  heads to turn, and the yard lamp's post stands clear of the view. Ysolde's face is in shadow in her use view (the obelisk light is behind her). Hobb's hammer held level from
  the front can read as a rolling pin. Marta's kerchief is a plain dome. Marta's bar hides her below the chest from
  the use view.
- [ ] Station inspector on the same tour: no new flags. Known ones: `tailor_vey` FRONT-INTO her own counter cloth (a
  false positive like Marta's bar), `omen_stone` and `carriage_corwin` NO-ROOM, `pond_dock` FACES-AWAY 130 degrees (it
  looks out over the water), `fire_logs` BLOCKED-BY the bonfire. Light is 0.13-0.45 (`yard_brann` lowest at 0.128;
  nothing DIM or DARK).
- [ ] Pond at the west wall and the shrine walk (rendered with `-camptour -tourquick`: dock, shore, tailor, road, yard, far bank,
  willow, above, and the walk from the road, shrine, fire and above). The pond reads as a quiet corner between Vey's shop and
  the yard, with nothing overlapping; the walk and its two beds fill the old spot. Fixed after the render: four bare green
  discs by the tavern, tent and range are planted verges, and the hammer trophy was inside the forge masonry. To look at
  again: `pond_verge_*`, `memory_FathersHammer`, `memory_SquadStandard`, and folk walking round the fence rather than into it.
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
- [x] Prop quality pass, 2026-12-25 (before `Shots/camp_after_int1`, after `Shots/camp_iron_3`). Rebuilt and rendered:
  every lamp post and lantern (white striped boxes: untinted Steel), the anvil and brazier, the gong and frame, the
  forge, bellows, trough and grindstone, the training dummies, the hearth stones and log seats, the stall sacks and
  hanging food, the blackjack lantern, the dock bucket and crate. The tailor's mirror went black past 14 m; it now shows
  dull glass.
- [x] Batch 2, seen in `Shots/camp_int5`: Silas's counter goods, the campfire and the fire bowls' colours.
- [x] Seen in `Shots/camp_int8`: tavern tables, stools and goblets at 3,000 / 2,500 / 3,000 triangles (`ModelLod`,
  which keeps texture seams) and lantern bars as plain boxes.
- [x] Seen in `Shots/camp_int8` (the kite shield's trim still to be judged in the D gallery): the Omen Stone moved 2.7 m south, clear of the road brazier that stood in front of it;
  hair caps lifted off the skull (short-haired folk had bald patches at the back, worst on Corwin from the wagon);
  goblets on the tavern tables (never drawn before) and the kite shield's metal trim.
- [x] Seen in `Shots/camp_int6`: townsfolk, dealer and blackjack table merged (one capsule per townsperson instead of a box
  per part), the small flask's label scaled to its glass, no collider round the counter goods, deeper shelf flask colours.
- [x] Seen in `Shots/camp_int10`: the tavern bar (panelled front, foot rail, mixed shelves, tapped cask, kegs on a rack
  instead of 13 cm above the floor, the keg that filled Marta's spot stacked on two others) and the quest board (frame,
  shingles, curled sheets with wax seals, set on the board instead of 18 cm in front of it).
- [ ] Saved, NOT yet seen in the game: the Hall of Records (columns, gable, words cut into the stone and gilded, dishes under
  its two flames), the archery range (straw bales for the crates, straw butts on easels, an arrow tub), the Cardinal's
  mitre on Marta's shelf, and an even light on the three quest sheets (the bright spot followed the camera: it was the
  carried light, `PresenceLight`, now held back and dimmed in camp; `BountyLamp` stands further off).
- [ ] 79 renderers within 2 m of Marta: `inspect.txt` now names them; decide after reading the list.
- [ ] Still weak, not started: the faceted tree crowns.
- [ ] Not seen from close up: the carriage lanterns, the bellows from its handle side, the grindstone turning.
