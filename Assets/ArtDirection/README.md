# friend.exe — Art Direction Playground

An isolated, editor-only place to explore the game's visual identity without touching production scenes,
gameplay, dialogue, music, Build Settings or save data. Nothing here is canon: states, presets and the
Connection dial are artistic experiments, not story beats or day assignments.

## Open it

1. Unity menu **friend.exe → Art Direction → Open Playground** (creates `Assets/ArtDirection/ArtPlayground.unity` the first time).
2. Press **Play**.

| Key | Action |
| --- | --- |
| `←` / `→` | previous / next preset |
| `1`–`9`, `0` | jump to preset 1–10 |
| `Tab` | hide/show the panels (clean screenshots) |
| `Esc` | the normal pause menu |

The **Look Controls** window has seven pages (the last three are the Outline Horror / Hidden Details section, key `O` jumps to its presets):

| Page | Pillar | Controls |
| --- | --- | --- |
| Colour | *Whose influence is present?* | Preset, Palette (swap without new art), Fade to + Fade amount, Dithered fade (abrupt) vs smooth (gradual), PlayPal influence (spread), Influence strength, Signature (PlayPal purple / human amber), Influence affects (everything / environment / characters / Bahb / parents) |
| Faces | *How much individuality remains?* | Character (all, bahb, playpal, mom, dad, parents, biskit), Override faces, State 1–5 or Custom, Expression, Abstraction, Symmetry, Borrow PlayPal face, Blinking (natural / never / metronome — everyone on metronome blinks together) |
| Space | *Geometry + Perspective* | Geometry (human → artificial), Framing (integer zoom), Focus X/Y, Surveillance HUD, Video noise, Colour fidelity, Chroma bleed |
| Screen | Rendering | Pixel resolution (native, ½, ¼), Scanlines, Glow, Lens distortion, Vignette, Flicker (slow), Connection (preview), Reduce effects |
| Outline | *How much of a person is left?* | Character style (Expressive / Outline), Outline applies to (everything / environment / characters / Bahb / parents), Silhouette only, Edge thickness 1-3, Own colour each, Interior lines, Keep face, Outline CRT texture, Wall shadows, Idle sway (preview) |
| Anomaly | *What has the copy got slightly wrong?* | Day profile (1-5), Scale by day, Anomaly intensity, then independent toggles: Imperfect copy, Repetition / sync, Identity bleed, Loss of control, Wrong shadows, Fragmentation, Screen glitch (**Day 5 only**) |
| Hidden | *What can a player miss?* | Easter eggs (Off / Subtle / Visible / Locator), Strength (0 = from the day), Placement seed, Second playthrough |

**Without Play Mode:** select *Scene Controller* in the Hierarchy and edit the **ArtDirector** inspector
(`scene`, `look`, `cast`). The Game view updates live.

## Presets (`Looks/`)

| # | Look | What it explores |
| --- | --- | --- |
| 1–4 | Bedroom: physical / digital / subconscious / Connection | four compositions, not recolours |
| 5 | Dinner: security camera, ordinary evening | PlayPal outside, observing |
| 6 | Dinner: security camera, something is off | same camera; parents' identical stare and smile, synchronised blinks, refilled plates |
| 7 | Dinner: through Bahb's eyes | PlayPal inside; no interface; half resolution = closer; purple seeps in from his own seat |
| 8 | Dinner: shared consciousness | endless table, repeated parents, the camera feed at the vanishing point |
| 9 | Characters: lineup | full-size faces to play with |
| 10 | Characters: exploration states | 5 characters × 5 states, side by side |
| 11 | Bedroom: four interpretations side by side | |
| 12–14 | Examples | cheerful colour + uneasy faces; natural faces + artificial room; all channels together |
| 30–43 | **Outline Horror / Hidden Details** | see the section below (key `O`) |

To add or change one: duplicate an asset in `Looks/` (or *Create → friend.exe → Art Direction → Visual Profile*),
then **friend.exe → Art Direction → Open Playground** re-collects the list. Presets are sorted by file name.

## Outline Horror / Hidden Details (experimental, playground only)

A second rendering mode beside the cute expressive characters, plus anomalies and hidden details. Nothing here is canon or
gameplay; production scenes, dialogue, endings and logic are untouched (every new feature is a no-op unless a look opts in).
The idea: *an intelligence gradually learning to reproduce and control a human world, sometimes showing that its understanding
is imperfect* - never a computer randomly malfunctioning.

| # | Preset | Shows |
| --- | --- | --- |
| 30 | Expressive beside outline | the five characters twice: same silhouettes, no faces, thin coloured edge |
| 31 | The dinner, Day 1 | the established camera view: normal shadows, hidden details at a few percent |
| 32 | The dinner, subtly wrong (Day 3) | expressive faces untouched; parents share one shadow shape, sway in step, faint echoes |
| 33 / 34 | Outline dinner, Day 2 / Day 4 | the room as silhouettes; Day 4: lag, held pose, PlayPal's purple in Bahb's edge, Dad briefly Bahb |
| 35 | Day 5, corrupted outlines | localized: slipped and missing slices, displaced copies, colour bleeding; a thin screen-glitch accent |
| 36 | The motifs | floor line, reflections (an earlier pose), shadows; toggle each anomaly alone |
| 37 | Hidden: design view beside as shipped | every egg at full contrast vs a few percent |
| 38 | Hidden: where they are | every egg boxed (design view only) |
| 39-43 | Higher, wider camera | refinement experiment for non-connected dinners (427x240 at 3x): Day 1 / 3 expressive, Day 1 / 4 / 5 outline |

**Rendering.** Outline style is a mode of `PaletteMap.shader` (`_Outline`): solid = any opaque pixel, the 1-3 px inner edge takes the
outline colour, the inside is near-black, role-*ink* pixels survive as interior lines. Characters keep one colour each (Bahb amber,
PlayPal purple, parents the same sand - their sameness is the point). Faces are removed in outline style only (`Keep face` brings back
eyes at 0.34, mouth at 0.67); expressive characters never lose theirs. Environment silhouettes are separate art
(`outline_dinner_cam_*`, `Tools/graphics/gen_outline.py`), drawn only by layers marked *OutlineOnly*; the expressive art is *ExpressiveOnly*.

**Anomalies** (`OutlineSettings`, `OutlineRig`, `GhostLayer`, `CharacterMotion`). Each is a toggle x Intensity x what the day allows
(`DayProfile`):

| Channel | What it does |
| --- | --- |
| Imperfect copy | rows of a silhouette shift by up to 1-2 art px (almost-right anatomy, slightly wrong object outlines) |
| Repetition / sync | parents sway in step; near-identical dithered echoes behind them |
| Identity bleed | PlayPal's colour migrates into Bahb's edge from the head down; Bahb's silhouette briefly becomes the monitor; Dad briefly Bahb |
| Loss of control | Bahb's outline lags, a copy holds a pose, one moves before he does; movement turns mechanical; reflections show an earlier pose |
| Wrong shadows | warped shadows; the parents cast the same shape (Mom's) despite different bodies |
| Fragmentation | Day 5: stepped row corruption + scattered duplicates in PlayPal purple and red |
| Screen glitch | Day 5 only: `OutlineSettings.Strength` returns 0 on any other day, whatever the toggle says |

| Day | Recon | Repeat | Identity | Control | Shadows | Frag | Glitch | Egg strength |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | - | - | - | - | - | - | - | 0.45 |
| 2 | .35 | .22 | - | - | .35 | - | - | 0.50 |
| 3 | .45 | .45 | .30 | .25 | .70 | - | - | 0.60 |
| 4 | .55 | .35 | .85 | .80 | .80 | - | - | 0.75 |
| 5 | 1 | 1 | 1 | 1 | 1 | 1 | on | 0.90 |

Day 4 is about identity and control: a purple outline moves before Bahb and he follows, his own outline lags and holds a pose,
purple creeps down from his hair, his silhouette becomes the monitor for a moment, Dad briefly has Bahb's outline.
Day 5 is localized: slices of each person's outline slip or go missing, a displaced copy jumps between held positions, someone
else's colour bleeds out of one side, the parents move as one. The room is never corrupted; the screen glitch is a thin accent.

All motion is whole art pixels; pulses step 4 times and take seconds; glitch bands re-roll at most 2.5 x a second; **Reduce effects** halves
motion/fragmentation and caps glitch/noise. Idle sway is a preview device (`CharacterMotion`) so lag and sync can be seen; it is not a game mechanic.

**Hidden details** (`HiddenDetail` assets in `Hidden/`, placements in each `PreviewScene.hidden`). A white sprite whose alpha is its tone, tinted
black or white at ~10-22% x the day's strength (x 0.07 in outline scenes, where a tint on near-black reads far louder in linear colour space).
No pop-ups, no text, no achievements. Placement is deterministic: the seed picks one of an egg's anchors (FNV hash of seed + id).
`Subtle` is what a player would get; `Visible` / `Locator` are design views only. Placed set (only meaningful ones, so the rest
of the room stays ordinary): a fourth person in the family photo, the smile motif twice in the wallpaper (expressive only), the night
window's reflection with a monitor where Bahb's head should be, a napkin shaped like notes.txt, a fourth glass at a table for three,
`78920819` (hem / sideboard). Alternates kept in `Hidden/`, not placed: Bahb's drawing (wobbly, tidy, ruled by day), a *FAMILY D:*
calendar, a figure outside the window (zoomed in only), a vase that moves along the sideboard each day. To add one: a sprite in `Tools/graphics/gen_outline.py`, an asset via
*Create > friend.exe > Art Direction > Hidden Detail*, a `HiddenPlacement` in a scene.

**Regenerate / reset.** `.venv/bin/python Tools/graphics/gen_outline.py [--preview DIR]`, then **friend.exe > Art Direction > Import Art**
(create-if-missing); **Reset Outline Horror Examples** rebuilds just presets 30-38, their scenes and the eggs.
Review boards: `Temp/Captures/outline_horror/` (refinement before/after: `refine/`) (`OutlineHorrorCapture.Shot` can pin the preview clock, so lag is capturable in Edit Mode).

## Production Dinner: camera follows the Connection (integrated 2026-11-17)

`DinnerScene` picks its view from `GameState.PalInsideBahb` (not from the day):

| PlayPal | View | Style | Looks / rig |
| --- | --- | --- | --- |
| outside (not connected) | fixed, high security camera + a small CAM / REC overlay | outline | `48-52_Dinner_Cam_D1-5` on `Dinner_SecurityCam_High` (`Camera Art`) |
| inside Bahb (connected) | across the table, his back in front | expressive | `44-47_Dinner_POV_*` on `Dinner_Front*` (`Room Art`) |

* `PalInsideBahb`: a story flag wins (`pal_inside` / `pal_outside`, for the Connection mechanics when they exist); otherwise
  it follows the dinner script: Night 1 PlayPal can't come yet (camera, dialogue still overheard "(downstairs)"), Nights 2-5 inside.
* Anomalies follow each look's day profile; dinner Easter eggs are placed only in the dinner scenes. Switch one off with
  `HiddenDetail.enabled` (everywhere) or `HiddenPlacement.enabled` (one scene); all of them with the look's `outline.eggs`.
* Reversible: looks `24-28` are untouched; `Assets/Scenes/Backups/Dinner_before_outline.unity` is the pre-integration bake
  (LayoutVersion 16 rebakes Dinner only).

## Production Desktop (migrated)

`Desktop.unity` now draws Bahb's room in this direction (the old `DesktopArtPreview` PoC toggle is retired).
`DesktopScene.Layout` bakes a `Room Art` rig (`ArtDirector` + `DesktopRoom`) under the scene controller and a
`Wallpaper (Bahb's room)` RawImage at the back of the stage; looks, palettes and shaders are serialized into the
scene, so builds need nothing from `Resources`.

| Day | Look | Preview scene | Art |
| --- | --- | --- | --- |
| 1–2 | `15_Desktop_D1` | `Desktop_Bedroom` | `bedroom_physical` |
| 3 | `16_Desktop_D3` | `Desktop_Bedroom_D3` | `bedroom_physical_d3`: overcast, toys on the floor, drawing peeling |
| 4 | `17_Desktop_D4` | `Desktop_Bedroom_D4` | `_d4`: window covered, PlayPal drawings, SMILE, dog bed pushed away |
| 5 | `18_Desktop_D5` | `Desktop_Bedroom_D5` | `_d5`: darker, writing all over the walls |

* Ported from the old `bg_bedroom_d3`…`_d5` (same story beats). Day 2 looks like Day 1, as before.
* Bahb's face follows `ChatView.SetMood` (`bahb_<face>` → rig expression, `grin` → `too_wide`); hidden on disconnect;
  idle bob snapped to whole art pixels (still on Day 4+). Day 5's night flash → `env_subconscious` palette.
* The chat avatar is the Bahb rig at 1:1 (head and shoulders), same expressions.
* Biskit is left out on purpose: his story state (hurt, gone) would be contradicted on the real desktop.
* Edit the looks/preview scenes freely (they also appear in the playground); changing which looks a day uses
  means editing `DesktopScene.AssignRoomArt` and re-baking Desktop.

## Whole game (migrated)

Every production scene now uses this direction. The Win95 interface, dialogue, music, flags and timing are unchanged.

**Building blocks** (`Assets/Scripts/ArtDirection/`)

* `PixelStage` - a scene's illustrated layer: `PixelStage.Build<T>(owner, parent, rig, display)` in `Layout()` (edit-mode
  safe), `AssignLooks(...)` (editor) serializes the looks; at runtime `ShowDay` / `ShowLook`, `SetFace(id, name)`,
  `SetVisible`, `SetAlt` (palette swap), `SetLayerAlpha` / `SetAlpha` (fades), `Layer(name)`, `Character(id)`, `SetTint`, `bob`.
  `DesktopRoom` is now a `PixelStage` subclass (`days`/`nightPalette` kept via `FormerlySerializedAs`).
* `PixelPortrait` - a rig inside a Win95 slot at an integer scale (chat avatars, the PlayPal mascot, the minigame face, Biskit).
* `ProductionFaces` - the old sprite names (`bahb_grin`, `playpal_d4`, `mom_d4`, ...) -> rig expression, so scene code
  still speaks in the names it always used. Faces only: exploration states stay a designer decision.
* `Art.Get(name)` prefers `Resources/Art/Pixel/<name>` (Tools/graphics/`gen_icons.py`): pixel replacements for UI-scale
  sprites (hand, rug, shelf, 57 items). The originals stay in `Resources/Art`; delete a pixel file to go back.
  `MinigameScene.PixelFit` shows them at whole multiples.

| Scene | What is pixel art | Looks / art | Notes |
| --- | --- | --- | --- |
| Minigame frame (5 games) | room behind the window, Bahb's face in the footer | `19-22_Room_*` (`Room_Empty*`) | same day variants as the desktop, empty; Day 5 `Off()` uses `SetFace` + `SetTint` |
| Setup / EndOfDay / Connect | PlayPal mascot (2x); Connect wallpaper | `playpal` rig; `19-22` | `playpal` -> smile, `_d3` -> smile_wide, `_d4` -> smile_tiled, `_wait` -> wait |
| Title | night basement, PlayPal (4x) | `23_Title_Night` + palette `env_physical_night` | the logo is kept |
| Dinner | dining room, Mom, Dad, table, Bahb's back; Night 1 hall | `24-28_Dinner_*`, 160x90 (8x) | grime N3+, the photo's identical smiles + full plates N4+, darker N5; parents breathe in sync (1 art px) |
| Ending | night basement, Bahb, avatar, the parents, final-report PlayPal | `29_Ending_Night` | the stair door is off-screen: the parents are a lit panel with their silhouettes (`ending_shadows`, `_smile`), faded in by the game |
| Pet Biskit | Biskit (6x), PlayPal's hand (6x) | `biskit` rig, `Pixel/hand` | 9 old sprites -> faces + bandage; dead = still face, on his side; beat timing untouched |
| Find the Candy / Memory Flash | rug (5x), shelf (6x) | `Pixel/bg_carpet*`, `Pixel/shelf*` | |
| Items (Memory, Sound, Candy, Smell) | 57 icons, 40 px | `Pixel/item_*` | converted from the originals (ink lines, <= 8 colours); random rotations in Candy kept |

* Win95 chrome kept everywhere: windows, buttons, desktop/menu icons (`icon_*`), the token, the logo.
* Dinner and Ending staging (160x90; parents as light and shadows) are Sarah's decisions, 2026-11-16.
* Baked through `FriendExeSetup.BakeScene`, one approved scene group at a time (`LayoutVersion` 9-15).
* Before/after boards: `Temp/Captures/migration/<scene>/`.

## Decisions so far

* Pixel scale may change with perspective (Bahb's first-person dinner is 8×; the production Dinner is 8× too).
* PlayPal's face is signature purple (`chr_playpal`); mint stays as `chr_playpal_classic`.
* Bahb's room is in the **basement**: low ceiling, a high window at grass level, a bare bulb, stairs up.
* Direction 1 (physical) is the first desktop proof of concept, now the production Desktop (Sarah, 2026-11-16: Desktop first; rebake per scene after a hand-edit check).

## How it works

```
Tools/graphics/gen_*.py ──► role-indexed PNGs (R=role, G=contamination order, B=geometry reveal order)
                              │   imported point / linear / uncompressed (ArtImportSettings)
PaletteProfile (16 roles) ──► PaletteMap.shader  per object (PaletteImage, IMaterialModifier)
CharacterDesign (layers) ───► PixelCharacter: body + eyes/brows/mouth/extras, symmetry, blink, borrow
PreviewScene + LookSettings ► ArtDirector: art canvas (1 unit = 1 art pixel) → camera → point RenderTexture
                              └► ScreenFX.shader on the display (ScreenEffect): scanlines, glow, lens,
                                 vignette, slow flicker, noise, colour fidelity, chroma bleed, Connection
```

* **Colour.** Art stores *roles*, not colours, so any palette recolours it instantly. Contamination palettes
  are derived (luminance → signature ramp). Each artwork carries an authored contamination order: rooms
  spread outward from the computer; characters take it like a rim light, the face last.
* **Faces.** All face layers share one 64×64 frame. Symmetry mirrors the left half in the shader — the eye
  highlight then flips, which reads as subtly wrong. Abstraction removes extras → brows → detail → mouth →
  eyes. Dad's glasses survive every level. Biskit never goes faceless (`maxAbstraction`).
* **Geometry.** Optional `*_geo.png` overlays reveal digital intrusions in an authored order.
* **Perspective.** Each preview scene declares a perspective. Framing is integer zoom only, so pixels stay square.

## Modify the art

```bash
python3 -m venv .venv && .venv/bin/pip install -r Tools/graphics/requirements.txt   # once
.venv/bin/python Tools/graphics/gen_characters.py --preview /tmp/fe_prev
.venv/bin/python Tools/graphics/gen_environments.py --preview /tmp/fe_prev
.venv/bin/python Tools/graphics/gen_icons.py --preview /tmp/fe_prev      # Resources/Art/Pixel (hand, rug, shelf, items)
```

Then **friend.exe → Art Direction → Import Art**. Generators are deterministic (seeded). Faces are hand-authored
glyphs in `gen_characters.py` (`EYE`, `BROW`, `HUMAN_MOUTH`, …). Expressions and the five states live in the
same file and are written to each `rig.json`.

* **Palettes:** edit the assets in `Palettes/` directly (they are the source of truth after the first import).
  **Reset Palettes From JSON** restores `Tools/graphics/palettes.json`.
* **Preview scenes / looks** are only *created* when missing, so your edits are never overwritten.
* **Captures:** **friend.exe → Art Direction → Capture Screen (1280x720)** writes to `Temp/Captures/`.

## Rules kept

* The playground itself changes no production scene. The production migration (above) re-baked scenes one approved
  group at a time; audio, dialogue, flags, timing and Build Settings are unchanged.
* No screen glitches (Day 5 only). Flicker and noise are slow and low-amplitude; **Reduce effects** caps them.
* Win95 widgets come from the existing `UI` helpers; fonts are the existing `Fonts`.
* All artwork is original and generated by code. No external assets.
