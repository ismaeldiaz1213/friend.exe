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

The **Look Controls** window has four pages:

| Page | Pillar | Controls |
| --- | --- | --- |
| Colour | *Whose influence is present?* | Preset, Palette (swap without new art), Fade to + Fade amount, Dithered fade (abrupt) vs smooth (gradual), PlayPal influence (spread), Influence strength, Signature (PlayPal purple / human amber), Influence affects (everything / environment / characters / Bahb / parents) |
| Faces | *How much individuality remains?* | Character (all, bahb, playpal, mom, dad, parents, biskit), Override faces, State 1–5 or Custom, Expression, Abstraction, Symmetry, Borrow PlayPal face, Blinking (natural / never / metronome — everyone on metronome blinks together) |
| Space | *Geometry + Perspective* | Geometry (human → artificial), Framing (integer zoom), Focus X/Y, Surveillance HUD, Video noise, Colour fidelity, Chroma bleed |
| Screen | Rendering | Pixel resolution (native, ½, ¼), Scanlines, Glow, Lens distortion, Vignette, Flicker (slow), Connection (preview), Reduce effects |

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

To add or change one: duplicate an asset in `Looks/` (or *Create → friend.exe → Art Direction → Visual Profile*),
then **friend.exe → Art Direction → Open Playground** re-collects the list. Presets are sorted by file name.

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
