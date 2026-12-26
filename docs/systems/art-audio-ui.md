# Art, audio and UI

Current state of the look, VFX, models, audio and music, the HUD, menus and options. Edit the paragraph a change
touches; git holds the history.

## Look
- URP with a post grade (bloom, split toning, SSAO) and a RETRO GOTHIC full-screen pass on by default
  (`Shaders/Retro.shader`, `UI/RetroLook`: Fine/Classic/Chunky = 480/360/270 lines, point upscale, a gothic ramp,
  Bayer dither). Brightness is the retro pass's gamma. The IMGUI HUD stays sharp.
- New characters are modelled in Blender by scripts in `tools/blender` and loaded by `Art/BlenderKit` (models.md,
  "Blender models"). The rest are procedural meshes (`Art/MeshKit`, `Props`, `PlateKit`, `GothicKit`, `GuardianKit`) plus CC0 Poly Haven models in
  `Resources/Models/<slug>/` (placed with `ModelKit.Place` or `Batcher.AddModel`, procedural fallback when missing).
  Heavy ones are placed reduced with `ModelLod.Add`: `ArtBaker.Reduced` bakes each entry of `ModelBudgets` to
  `Resources/ReducedModels` during a build, only when its FBX, budget or the reducer changed. To add one, add its row.
  Only models in use ship; spares wait in the git-ignored `ArtStash/Models/`. Credits in `docs/CREDITS.md`.
- Enemy variants change silhouette, not colour. Avoid metallic `Mat.Gold`/`Mat.Steel` on big dim-lit props (they
  render near black under point lights); centrepieces carry their own landmark lights.
- ACT GRADE (`Art/ActGrade`, priority 10 under the state and brightness volumes): a colour filter, white balance,
  split toning and bloom tint per act, blended over 1.6 s on every rebuild: warm dusk in camp, neutral bone in the
  Ossuary, teal Drowned Vaults, cold violet-blue Throne, blood-red Cathedral, violet Abyss, ember-hot molten floors.
- `Art/AmbientDust`: faint motes tinted by the act's torch colour drift in front of the camera on dungeon floors
  (pooled puffs, off on Low).
- Shadows are soft (URP soft shadows, medium). Retro on Low keeps 14 m of shadows and Retro on Medium keeps SSAO: the
  retro pass renders at 270-480 lines, so both are cheap there.
- `Art/PresenceLight` (a shadowless warm light up to 3 m ahead of the camera, 0.4 m short of what it faces, or 1.5 m short of a boss and dimmed, so pale cloth does not burn white; in camp 1 m short, or halfway when that is under 2 m, and dimmed to match, so paper and stone read evenly: `InCamp`, `InDungeon`, `OnBoss`) keeps nearby enemies from reading as black
  cut-outs. Torches animate and flicker only when seen.
- VFX: `Art/Vfx` (rings, embers, dust, fireballs, ice, flashes) layered with Kenney CC0 sprites (`Art/FxSprite`,
  URP Unlit materials baked by `ArtBaker.BakeFxSprites`), blood decals, scorch marks, floor stains.
  Sparks are `Vfx.Spark` (a slim diamond that lies along its path and draws out with speed), debris is `Vfx.Chip`
  (a tumbling splinter): never a bare `MeshKit.Box` particle, which reads as a white square up close.
- Each ability has its own silhouette (the user rejected generic shared VFX): render it in a gallery and iterate.

## Show, don't tell
States are worn on the body for every peer (`Art/PlayerStatusFx`: blessed halo, zeal ring, shield bubble, daze
stars...) and painted into your own view (`UI/AfflictionOverlay`: vines for entangled, frost for rooted, veins for
poison, smoke for curse, haze for silence). Enemy states use `EnemyStatusFx`. Floating words are kept for damage,
combos, crits, boss attack names, rewards and invisible saves. Lethal rules explain themselves once a session.

## Audio (`Audio/Sfx`, `AudioDirector`, `Art/Acoustics`)
Every sound is a CC0 recording (no synthesised effects); a sound with no clip warns once and stays silent. Pooled
voices (48), per-voice low-pass for distance and walls, a reverb zone that follows the camera through corridor,
chamber, hall and nave spaces (Options "Room echo"). Music by act, boss layers and a final boss track. The tavern
band plays four CC0 recordings (`Art/TavernMusic`, `Audio/Music/Tavern`, streamed like all music). Proximity voice chat with a mic light in parties.
Combat hits are layered by `Art/Impacts`: every peer hears what was struck (bone rattle, armour clang, stone slam,
slime, spirit whisper or flesh thud, by the enemy's skeleton kind, throttled per target), and the attacker hears
their own weapon (blade, blunt, pierce or spell; heirlooms count) with a heavier layer on big hits. Crits add a
shatter for everyone. A player going down is a pained grunt and a heavy thud (`Sound.Grunt`, `Sound.Thud`, cut
from the existing CC0 war-cry and impact sets). Picked-up loot and gear fly into the picker and shrink
(`Art/PickupVanish`) instead of vanishing.

## HUD (`UI/GameHud*`, `UiSkin`, `UiScale`, `Minimap`)
- All IMGUI is laid out in virtual pixels (1080 lines = 1:1, never under 720). Layout reads `UiScale.W/H`; world
  labels use `UiScale.World`; `tools/audit.py` enforces it.
- Bottom left: class MEDALLION (ultimate charge ring, weapon level badge) beside the health bar and the MANA bar.
  Bottom centre: ability slots grouped attacks / Q-E / dodge-kick with clockwise cooldown wipes and the flask belt.
  Bottom right: the purse (at camp, or briefly after a change). Top right: minimap with the floor name footer, seals
  under it. Top left: quests and party frames. Boss bar at the top with phase gates and stagger.
- Styles are cached: `UiSkin.Derive(base, colour, ..., slot:)` with a unique slot per draw site; no `new GUIStyle`
  per frame. Text goes through `UiSkin.Readable` when its colour may be dark.
- Tips: only `Tips.Essential` (controls and lethal or unreadable rules) unless Options "Explain every mechanic".
- Menus: title (splash, staged buttons, credits from `Resources/Credits.txt` made by `tools/make_credits.py`),
  pause (Guide with bestiary sketches, options, invite friends, run logs), loading screens with lore lines, the
  floor report. The inventory (I) has three pages: BAG, CRAFT and STATS (stats, damage per attack, relics, this run
  for the whole party). Healing is credited to the healer through
`Health.HealedBy(id).ServerHeal`; the run summary has a FIELD SURGEON line.
- Large map (M): hold Alt to free the mouse and drag to draw; strokes go to the whole party in your slot colour
  (`PlayerPings.MapInk`: 24 strokes each, 64 points a stroke, oldest dropped), right-click or Backspace clears
  yours, and they clear on every floor rebuild. The wheel zooms only this map; the small map keeps the zoom set in
  Options (`Settings.MinimapZoom`: Far, Medium, Near).
- The inventory relic grid shrinks its tiles (46 down to 26 px, gem icon swapped for a colour bar) so every held
  relic shows, in parties too. A full pack opens a PACK FULL picker on pickup (choose the item to leave on the
  ground, or cancel); a found weapon goes into the weapon rack (inventory WEAPONS row), never swapping the held weapon unasked.
- Options: GAME / DISPLAY / AUDIO tabs (resolution, window mode, frame limit, interface size, minimap size and zoom, crosshair,
  invert look, head bob, retro, brightness, volumes, room echo, rebinding). Field of view defaults to 86 (60-110);
a saved value equal to the old 78 default moves to 86, a custom one is kept. Key bindings are saved by name (`db.bind.<Bind>`), so members can be added or
removed; `Binds.Defaults` keeps the enum order. Pads drive menus through `UI/PadCursor`.

## Shots
A visual change is not done until it has been seen in a render (see `netcode-and-tools.md` for the shot and gallery
switches). Only run windowed shots while the user is not playing and never beside `run_tests.py`.
