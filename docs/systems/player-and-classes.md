# Player and classes

Current state of classes, kits, mana, abilities and their visuals, ultimates, ranks and paths, movement, the
first-person view, afflictions, flasks, and co-op teamwork. Edit the paragraph a change touches; git holds the history.

## Classes (`Classes/ClassDefinition.cs`, `Player/*Kit.cs`, `IClassKit`)
Every kit sits on the player prefab; only the one matching `PlayerProgress.ClassId` acts. Class is server-written
(`ChooseClassRpc`) and changes only at camp with no run in progress.

| Class (`ClassId`) | Passive | LMB | RMB | Q | E | Ultimate (R) |
|---|---|---|---|---|---|---|
| Knight 0 | Bulwark: block 80% frontal at a mana cost; a swing within 1.6 s of a block Counters x1.4 (Riposte path x2.2) | Sword Swing (chain forehand, backhand, overhead) | Block | Shield Bash | War Cry (taunt, half damage) | Rallying Banner |
| Mage 1 | Shatter: fire on a chilled foe x1.75 | Firebolt (free) | Frostbolt (chill) | Tidal Wave | Meteor | Cataclysm |
| Cleric 2 | Benediction: overheal becomes a shield (20% max); revives x2 | Smite | Mending Beam (drains mana) | Consecrate | Divine Aegis | Dawnbreak |
| Rogue 3 | Ambush +50% (bosses +30%) on an enemy whose back is to you, who is watching someone else, or for 1.5 s after a Shadowstep | Twin Daggers (free) | Fan of Knives (mana) | Shadowstep (no target: dash) | Smoke Bomb | Death From Shadow |
| Ranger 4 | Hunter's Mark (3 hits, +25% taken); full mana = next full draw is a Deadeye x2.2 | Longbow (full draw pierces) | Disengage | Snare Shot | Volley | Twin Wyrms |
| Flagellant 5 | Mortification: up to +40% damage as health drops; Penance lifesteal | Flail (every 3rd swing a Crash) | Scourge (10% health for mana + Zeal) | Chains of Penance | Penitent Leap (spends all mana) | The Red Litany |
| Plague Doctor 6 | Contagion: vials Blight (+10% taken), festering up to 4 stacks | Vial (mana; dry vials are diluted) | Expunge | Miasma | Plague Mask | Patient Zero |
| Gaoler 7 | Turnkey: chained or hooked enemies take +20% from allies (`Combos` Turnkey) | Chain Lash (7 m arc, last metre x1.7) | Hook (mana; drags to 3 m, bosses drag you) | Shackle (mana; two enemies share half damage, snap past 8 m stuns) | Gallows (mana; post chains foes within 5 m for 8 s) | The Oubliette (6 m pit) |

## Mana (2026-12-10, the user: "replace all classes secondary bar with mana")
Every class has one blue bar, MANA (`IClassKit.ResourceName` "Mana", `Flasks.ManaColor`), that refills over time and
is spent by that class's actions. The bar carries a short `ResourceHint`.
- Knight: refills (12 + VIT/4 a second, paused 0.8 s after a blocked blow and while blocking); each blocked blow costs
  11 (DEF mastery x0.7); empty, the guard drops. Shield Bash 20, War Cry 30, so a turtled guard and the abilities
  compete for one bar. Sprinting is free.
- Mage (WELLSPRING, the user 2026-12-23: "wizard can never run out of mana"): no cast is ever refused. Frostbolt 20,
  Tidal Wave 18 and Meteor 50 drain the bar to a floor of 0; Firebolt is free. Refill is 3 + 0.15 per WIS a second
  (`ManaRegenScale`). BRIMMING: at 80% or more, the next Frostbolt, Wave or Meteor deals 30% more and flashes a blue
  ring at the feet (`MageKit.BrimRpc`), so mana is a rhythm to manage, not a gate.
- Cleric: refills from MP/WIS; the beam drains it and pauses the refill; Consecrate 42, Aegis 60.
- Rogue: 22 a second; Fan of Knives 30, Shadowstep 20 (the free Double Step costs none), Smoke 35, the Widow's Fang 6;
  daggers are free.
- Ranger: 5 a second plus 7 per landed arrow (+5 on a full draw); Snare Shot 15 (the free follow-up net costs none),
  Volley 30, the Repeater 2.5, Hunter's Larder 15; full = Deadeye, which empties it, so casting trades against Deadeye.
- Flagellant: 3 a second plus damage dealt and taken; Scourge grants 30; Penitent Leap spends it all for bonus damage
  (Blood Rain heals allies with what was spent). It is no longer a damage bonus.
- Gaoler: 7 a second, local to the owner like the Rogue's; Hook 20, Shackle 25, Gallows 30; lash hits restore 4. Its heirloom is the Bailiff's Grapnel (a 9 m line that drags foes closer); alternates are Ball and Chain (slam) and Gibbet Hook (piercing bolt). `GaolerKit` tracks chained enemies server-side (`MarkChained`, `IsChained`), which feeds Turnkey and the Keeper path.
- Plague Doctor: refills from WIS while not throwing; vials, Expunge, Miasma 25 and Plague Mask 30 cost it; Blighted
  kills and Expunge restore it.
- There is no mana potion (class draughts were removed 2026-11-22; `Flasks.Kind.Mana` stays in the synced enum but is never dropped, sold or crafted).

## Weapon paths and ability ranks (`Classes/WeaponPaths.cs`, `PathTriads.cs`, `AbilityRanks.cs`, `AbilityKit.cs`)
- Paths change how the weapon attacks; picked at +2, locked for the run, mastered at +4. Knight Greatblade / Spiked
  Shield / Bulwark; Mage Inferno (held flame stream) / Stormcaller (forking lightning: the first bolt takes the nearest foe on the aim
  line, or whatever prop, barrel or cracked wall the aim ray strikes first; forks jump between foes; it has its own cast flash and strike, no frost impact) / Wardweaver; Cleric Zealot /
  Shepherd / Anchorite; Rogue Assassin (x2 ambush + bleed) / Duelist (5th stab Flourish) / Shadowskin; Ranger
  Splitshot / Blasthead / Pathwarden; Flagellant Fanatic / Penitent (360 whirl) / Scarred; Plague Doctor Pestilence /
  Physician / Mithridate; Gaoler Chain Gang (every third lash a Coil) / Hangman (tip x2.3, chains) / Keeper (5% less per chained foe within 12 m, up to 15%).
- Ability ranks 2-5 each offer a choice of two behaviours (`AbilityRanks.Get(class, slot, tier, b)`, 112 options;
  `RankChoice` bits), locked for the run; potency is a quiet +10% per rank. Server helpers in `AbilityKit` (Later,
  Repeat, Bleed, Blast, Lane, PullTo, Stun, Push); shared FX RPCs in `PlayerProgress.AbilityFx.cs`.
- Heirlooms replace the primary attack (see progression-and-balance.md).

## Ultimates (`Player/Ultimates.cs`, R)
Charge is server-owned, fills from damage dealt and taken and a trickle on floors; WIS charges it 1.5% faster per point
over the class's base. Rallying Banner (allies +100 max HP, inside the circle 35% less damage, faster attacks and
movement), Cataclysm, Dawnbreak (pillar that revives, stuns and heals), Death From Shadow, Twin Wyrms (along the
crosshair, through walls), The Red Litany (6 s whirl, ends in AMEN), Patient Zero (a plague carrier that coughs and
jumps on death). CONVERGENCE: two players' ultimates within 4 s and 20 m burst at their midpoint and give the party
Bloodlust.

ULTIMATE RANKS (`Classes/UltimateRanks.cs`, `PlayerProgress.Ultimate.cs`, effects in `Ultimates.Ranks.cs`): the
ultimate ranks 1-3 at Ysolde's stones (third tab) for 2 then 3 sigils. Each rank charges it 15% faster
(`UltChargeRate`) and offers a 1-of-2 behaviour choice (`UltRank`, `UltChoice` bits), locked for the run:
| Class | Rank 2 | Rank 3 |
|---|---|---|
| Knight | Second Wind (allies inside heal 30%) / Warlord's Charge (hurl and stun within 7 m) | Last Stand (downed allies inside rise at 40%) / Martyr's Pole (the banner explodes when it falls) |
| Mage | Ashfall (craters burn 4 s) / Glacial Cataclysm (freeze 1.5 s, chill) | Seven Stars (two more meteors) / Rekindling (kills return 12% charge) |
| Cleric | High Noon (50% wider) / Searing Dawn (triple burn, half heal) | Ascension (25% shields) / Judgement Day (a lance each second on the healthiest foe) |
| Rogue | Shadow Flurry (two 40% follow-ups) / Fan of Shadows (half damage within 4 m) | Execution (double below 40%) / Phantom Chain (leaps on a kill, twice) |
| Ranger | Venom Wyrms (bleed) / Rending Bite (Mark on first bite) | Third Wyrm / Wyrm's Return (the wyrms fly back) |
| Flagellant | Scourged Choir (allies Bloodlust 10 s) / Rapture (drag in before the Crash) | Double Amen (a wider second Crash) / Penance Shared (the Crash heals allies 20%) |
| Plague Doctor | Pandemic (two neighbours blighted at full stacks) / Quarantine (Zero stunned 2.5 s) | Mass Grave (Zero bursts on death) / Physician's Gift (20% shields) |
| Gaoler | Iron Maiden (pit bleeds) / Gravity of Guilt (drag in before it opens) | Second Sentence (opens again) / Hangman (Mark 8 s) |

Every option has its own visual (`Art/UltRankFx.cs`, sent by `Ultimates.RankFxRpc`):
- Knight: Second Wind lifts green motes and a gold cross over each healed ally. Warlord's Charge sends a steel
  shockwave and floor cracks. Last Stand raises a gold column at each risen ally. Martyr's Pole goes off as a fireball
  with a scorched crater and screen shake.
- Mage: Glacial Cataclysm raises ice spikes and snowflakes. Seven Stars draws gold constellation lines between the
  meteor spots. Rekindling streaks an ember from each kill back to the Mage.
- Cleric: High Noon hangs a sun disc over the circle. Searing Dawn cracks the floor with embers. Ascension sets a teal
  cross and bubbles on each shielded ally. Judgement Day drops a lance and a holy cross on its target.
- Rogue: Shadow Flurry leaves triple cross-cuts. Fan of Shadows throws ten rings of violet shards. Execution flashes a
  crimson X. Phantom Chain tears through shadow to the next target.
- Ranger: Venom Wyrms bubbles poison. Rending Bite puts the hunter's mark on the bitten foe.
- Flagellant: Scourged Choir raises a blood column on each ally. Rapture hooks a chain to every dragged foe. Double
  Amen cracks a crater. Penance Shared raises a rose cross over each ally.
- Plague Doctor: Pandemic creeps veins to the neighbour. Quarantine draws a green circle and smoke. Mass Grave bursts
  a festering pool. Physician's Gift wraps each ally in bubbles.
- Gaoler: Iron Maiden raises rusted spikes. Gravity of Guilt chains every dragged foe. Hangman hangs a rope and a red
  glint over each marked foe.

## Combos (`Classes/Combos.cs`)
Shatter (fire on chill), Exposed (stunned +25%), Distracted (taunted +15%), Blessed (in Consecrate +20%), Aegis Burst,
Thermal Shock (fire then chill), Purge (Cleric on Blight x1.25), Plague Crash (Flagellant crash spreads Blight),
Pincer (two allies 120° apart x1.15), Convergence. A combo is named on screen the first time and learned into the Guide.

## Movement and feel (`Player/FirstPersonMotor.cs`, `NetworkPlayer.cs`)
- Pace: base speeds are x0.68 (`PaceCut`; walk, sprint, slide, crouch follow, crawl 0.47). Every speed bonus (SPD stat, boots, Ghost Lantern, Swiftness, Rally, banner, Wraithstep, road set, Quicksilver, Rogue hidden, Zealous) goes through `PlayerProgress.SpeedBonus`, which keeps 80% of the bonus; slows are untouched. Dodge cooldown 2.0 s (Ghost Lantern halves it).
- Mantle only lands on ledges at least `LedgeDepth` (1.3 m) deep, so wall tops and thin parapets cannot be climbed by jump-spamming; the 'no wall climbing' smoke check covers it.
- Accel/decel, air momentum, coyote 0.12 s, jump buffer 0.15 s, landing dip, head bob, strafe lean, sprint FOV (all
  x `Settings.ShakeScale`). Dodge with i-frames; a PERFECT DODGE (a blow inside them) refunds it and readies a x1.3
  counter for 2 s. Kick shoves enemies and allies (no damage to allies).
- `AddImpulse` clamps stacked impulse to 36 m/s; `Unsink` puts a falling capsule back on a floor it passed through.
- Melee weight: `MeleeSwing` leans and rolls the camera, `ConfirmMelee(weight)` adds view-model hit-stop and a jolt;
  Knight and Flagellant are slowed through wind-up and strike; hits shove non-heavy enemies.
- Ranged weight: a landed hit that kills or takes 20% of a foe's health gives a small `ConfirmLanded` kick (from the
  hit mark), skipped within 0.2 s of a melee confirm so melee is not doubled.
- View model: spring sway and lag, strafe roll, sprint carry pose, raise on rebuild, punch on hit; idles per class;
  cast gestures (`ViewGesture`, keyed by `RigAction`) after the class animator. Other players see a body pose per
  ability (`NetworkPlayer.Act`).
- Owner-initiated motion (`NetworkPlayer.Motion.cs`): `Motion`/`Sustain`/`WeaponMotion` play the view gesture at once and
  relay a whitelisted `RigAction` to the other clients (`MotionRpc`). Covered: rack weapons (heavy Slam wind-up, Whirl
  for flail and hook-chain, Release for bows with a nock/crank recovery, Lob, Fan, Lash, Hurl), interacting (`Interact`
  maps Lever to Pull, wheels to Crank, locks and cages to Pick, fountains and altars to Pour, the rest to Reach; social
  props are skipped), held jams and chokes (`GameHud.ShowHold` sustains Pick), reviving (Revive), dodge, kick (Stomp),
  hard landings (Land), standing up (Recover), hook haul (Reel, Gaoler), weapon swap (view model lowers on Y, the new
  one rises with a Swap gesture; other players see Swap). Crawling while downed alternates the hands. Looped gestures
  (Pick, Crank, Revive) blend in and out with `ViewGesture.Sustain`; `HumanoidRig.Play` keeps Pick and Revive on their
  plateau when re-sent.
- The Oubliette sinks every foe in the pit (`Art/PitDrop`) for the stun length, then they climb out.
- Aim: `NetworkPlayer.AimRay`/`TryAimFloor` skip your own capsule and the view-model layer.
- Seized (`Thrash` loop, `Wrench`): first person shakes and rolls with the strain, the hands claw, and each Jump press
  kicks the view (`StruggleMash`); the ally freeing a pinned player pulls with `Wrench`. Relic procs raise the right hand to
  a charm (`Charm`, `NetworkPlayer.RelicGesture`) from `RelicBurstFxRpc` and `RelicLinkFxRpc`.
- First-person weight: bob, idle sway, lag and landing dip scale with the weapon's `Interval` (0.7 to 1.5); the idle breath
  deepens and quickens, with a view sway, below a third of health.

## Ability visuals (`Art/ClassFx`, `FxShape`, `Shapes`, `AbilityFx`, `BoltFx`)
Each class has its own shape language (the user rejected shared recoloured rings): Knight a kite shield of light and
steel crescents; Cleric crosses and light from above; Flagellant blood and broken ground; Rogue cuts and dark
afterimages; Plague Doctor flasks, flies and veins; Mage flame tails, ice spears, snowflakes and closing meteor rings;
Ranger green streaks, mark reticles, leaves. Crescents and thrusts are drawn only for other players. Gallery
`-galpart a` shoots every ability on a bare stage. Open: Ranger Disengage still reads weakly.

## Afflictions on players (`Player/PlayerDebuffs.cs`, `UI/AfflictionOverlay`)
Poisoned, Frostbitten (x0.6 move), Cursed (x0.7 damage, x0.5 healing), Dazed (x0.5 turn), Silenced, Sloshed (controls
shuffled 30 s), Confused, Sundered. Boss afflictions (`PlayerDebuffs.Ailments.cs`, applied through
`ServerAfflict(Ailment, seconds)`): BLEEDING (1.5% max health per half second, only while you move; red drops, red
veins pulse at the screen edge), DRENCHED (x0.82 move, Frostbite lasts twice as long; dripping blue, a cold band over
the top of the screen), SCORCHED (up to 3 stacks of 0.8% max health per half second each, put out by standing in
water; flames on the body, a low fire at the screen bottom) and ROTTING (healing x0.4; circling flies, brown-green
smoke in the corners). Cleansed by Holy Water or going down; Plague Mask wards. Each state has its own screen picture
and a body cue allies can see. BREATH: under water you lose breath, then drown at 12% a second.

## Flasks and pouch (`Player/Flasks.cs`, `GiveWheel.cs`)
Health (45% over 3 s) on key 1, Frost flask and Holy water (thrown) on 2 and 3, five of each at most; the rare slot and the
curio slot sit beside them. Hold G on an ally for the GIVE WHEEL (potions, 25 gold, 10 embers, the rare item, a high
five, salute, bow).

## Life, downs and teamwork (`Player/PlayerLife.cs`, `Teamwork.cs`)
- Downed players bleed out after 40 s (while an ally stands) into a SOUL SKULL that must be carried to the waystone.
  F tap drags a downed ally, hold revives. A downed player crawls at 0.55 m/s (`FirstPersonMotor.Crawling`,
  `PlayerLife.CanCrawl`: not while dragged, seated or a soul skull); no sprint, jump, crouch or mantle. VIT mends health over time (class share). Death recap names what downed you.
- Teamwork: Pincer, Assist (+3 ult), Last Stand (the last one up x1.25 out / x0.8 in), Clutch, Vengeance (the killer
  is Marked; avenging shortens the bleed-out), Floor Honours, Two Hands (a second reviver x1.5), spectate while down,
  Brothers in Arms (high five, +10% for 20 s).
- Proximity voice (`PlayerVoice`, IMA-ADPCM, host forwards within 30 m; shouts wake nearby enemies), pings (middle
  mouse), emotes (wheel of 12).
- Solo pause stops time while the menu is open with nobody else connected.
