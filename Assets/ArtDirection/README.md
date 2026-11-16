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
* Not migrated yet: Connect, Title, Ending, Dinner, minigame backgrounds (still the old Resources art).

## Decisions so far

* Pixel scale may change with perspective (Bahb's first-person dinner is 8×).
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
```

Then **friend.exe → Art Direction → Import Art**. Generators are deterministic (seeded). Faces are hand-authored
glyphs in `gen_characters.py` (`EYE`, `BROW`, `HUMAN_MOUTH`, …). Expressions and the five states live in the
same file and are written to each `rig.json`.

* **Palettes:** edit the assets in `Palettes/` directly (they are the source of truth after the first import).
  **Reset Palettes From JSON** restores `Tools/graphics/palettes.json`.
* **Preview scenes / looks** are only *created* when missing, so your edits are never overwritten.
* **Captures:** **friend.exe → Art Direction → Capture Screen (1280x720)** writes to `Temp/Captures/`.

## Rules kept

* No production scene, prefab, script behaviour, audio or Build Settings changed. `LayoutVersion` untouched.
* No screen glitches (Day 5 only). Flicker and noise are slow and low-amplitude; **Reduce effects** caps them.
* Win95 widgets come from the existing `UI` helpers; fonts are the existing `Fonts`.
* All artwork is original and generated by code. No external assets.
