# CLAUDE.md — friend.exe

## 1. Project and non-negotiable rules

- **Stack:** Unity 6 `6000.3.25f1`, URP 2D, new Input System only.
- **Studio:** Segfault Studios (Ismael Diaz, Sarah Tran).
- **Premise:** The player is PlayPal, an AI friend on a 90s family computer, keeping a lonely nine-year-old, Bahb, company. The game combines minigames and visual-novel storytelling over **five days plus endings** (expanded from three for pacing).
- **Canon:** The external design document is the source of truth, subject to newer explicit designer decisions. See README → “The summer” for daily beats. Ask when a consequential narrative conflict cannot be resolved; do not invent canon.
- **Naming:** The dog is **Biskit** in dialogue, IDs, flags, and sprites.
- Preserve existing gameplay, narrative, and authored scene edits during graphics tasks. Do not migrate the entire game to a new visual system without approval.
- Use Unity MCP to verify changes in the actual editor whenever available. Compilation alone is not proof of correctness or visual quality.

## 2. Narrative, tone, and escalation

### Established direction

- Horror emerges from familiarity, companionship, intimacy, and AI behavior that is almost right. Start cartoonish and slightly unsettling, not overtly scary.
- Keep dialogue subtle. Never explicitly reveal the twist (AI takeover of the parents or the escalation). Parents speak in flat monotone without question marks, repeat themselves, and say things like “We know.” or “Everyone does now.” Other cues include full plates and `notes.txt` repeating “smile at dinner”.
- Bahb types in lowercase, uses “u” and “ur”, and uses little punctuation.
- Escalate through the room, Bahb, Biskit, items, and dialogue. Use repetition, near-duplicates, confident-but-wrong labels and statistics, and gradual darkening.
- Preserve the recognizable Windows 95 interface and cheerful musical identity; their contrast with the horror is intentional. Follow the explicit audio and Day 5 exceptions below.
- Use authentic retro computer sounds: clicky mouse and keyboard, fan hum, and HDD grind on loads.
- **Screen glitches (`Off()`, desktop `Haunt()`) are Day 5 only.** Earlier glitches after successful rounds were rejected. Subtle non-screen artifacts can escalate earlier through existing helpers. Exception (designer decision, issue #5): influence-linked interface corruption at connected dinners (STAY labels, speaker slips) starts with the first connected evening and grows with each one. All of it respects `Settings.ReducedEffects` and avoids rapid flashing.
- Day 5 should feel miserable and evoke sympathy for Bahb: crying, vomiting after candy, “LOVING YOU IS BEING YOU”, and degraded/slowed music. No music on end-of-day reports, the last dinner, or the ending.

### The Connection — established concept, unresolved implementation

PlayPal initially resides in the computer. A narrative event called **the Connection** allows PlayPal to reside inside Bahb. Its timing, mechanics, consequences, and narrative implementation are still being developed.

Treat the following as **proposals**, not canonical events or committed mechanics:

- The boundary between software and consciousness gradually dissolves; the Connection may initially feel comforting rather than threatening.
- PlayPal's visual signature may appear outside the computer, then overlap with human imagery and thoughts.
- Digital geometry may appear in organic spaces; mental imagery may become increasingly ambiguous.
- Do not assume a linear progression, numerical gameplay meter, specific day, new playable world, or new dialogue/ending. The existing `ConnectScene` name alone does not establish that it implements this narrative event.

## 3. Art direction and color storytelling

### Two complementary styles

| Layer | Direction |
| --- | --- |
| Computer interface | Preserve authentic Windows 95: rectangular windows, solid colors, beveled borders, hard shadows, bitmap-style icons, readable typography. |
| Illustrated content | Explore minimalist Atari-era pixel horror: flat silhouettes, stepped edges, restricted colors, colored outlines, sparse detail, strong negative space. Begin approachable and escalate with the story. |

Avoid modern rounded UI, smooth antialiased illustrated edges, photorealism, excessive gradients, generic AI-looking artwork, and indiscriminate glitches. Pixelation alone is not art direction. Prioritize composition, perspective, recognizable silhouettes, and focal points.

Inspect supplied reference images before generating artwork. Use the existing reference directory or `references/`. Do not copy external reference assets without appropriate rights.

### Candidate palette system (not locked production colors)

| Signature | Hex | Meaning |
| --- | --- | --- |
| PlayPal purple | `#9639D4` | Presence, attachment, influence |
| Human amber | `#EE581F` | Humanity, autonomy, physical world |

| Visual world | Background | Environment | Subject | Accent | Highlight |
| --- | --- | --- | --- | --- | --- |
| Computer | `#008080` | `#C0C0C0` | `#000080` | `#9639D4` | `#FFFFFF` |
| Physical world | `#17100E` | `#62443A` | `#AC7049` | `#E2AD71` | `#F3D6A4` |
| Subconscious | `#100B1C` | `#463451` | `#6943AF` | `#B65DD4` | `#DFADD9` |
| Connection | `#09070D` | `#EE581F` | `#9639D4` | `#C51C31` | `#F6DCD0` |

- The desktop can use `#808080` for recessed borders and shadows. Preserve conventional control/text contrast; reserve purple for meaningful PlayPal elements.
- Prefer 3–5 dominant colors per illustrated scene, excluding functional UI, accessible text, and subtle effects.
- Explore selective color contamination: purple begins associated with PlayPal and may later appear in unexpected physical or mental imagery. Do not recolor the stable desktop globally as part of this proposal.
- Physical-world and subconscious profiles are visual experiments, not necessarily distinct playable environments.

### Reusable visual design system — proposed implementation

Extend existing `UI`, `Art`, `DayArt`, and `Overlay` systems rather than building competing frameworks.

- Centralize palettes and visual profiles in ScriptableObjects or existing equivalent configuration. Define semantic roles: background, environment, subject, PlayPal, human, accent, highlight, text, warning.
- Separate artwork geometry from palette mapping where practical (indexed sprites, masks, or lookup shaders). Support palette swaps, transitions, and selective object-level recoloring independently of gameplay.
- Explore 320×240 or 640×480 artwork canvases; preserve aspect ratio and choose resolution through screenshot testing. Keep the existing 1280×720 UI stage and readable desktop text. Avoid stretching low-resolution artwork.
- Use point-filtered textures, nearest-neighbor upscaling, pixel alignment, and deliberately stepped asset outlines. Do not rely only on fullscreen pixelation.
- Expose optional scanlines, restrained glow, vignette, flicker, and distortion through reusable URP-compatible effects. Respect Day 5 glitch restrictions in production, support reduced effects, and avoid rapid flashing.
- Build an editor-only preview for palettes and effects. A normalized 0–1 Connection preview parameter is acceptable for experimentation, not a committed gameplay mechanic.
- Keep reusable Windows 95 widgets and typography consistent. Never communicate essential gameplay information through color alone.

## 4. Repository map

| Path | Responsibility |
| --- | --- |
| `Assets/Scripts/Core` | `GameState` (PlayerPrefs save, Day/Level/Forced/flags, DayArt), Settings, AudioManager, `Core.cs` (Scenes, Inp, Art, Fonts, Persistent, SceneBase) |
| `Assets/Scripts/UI` | `UI.cs` (Win95 widgets), `ChatView.cs`, `Overlay.cs` (fade/scanlines/pause/settings), `Clickable.cs` |
| `Assets/Scripts/Scenes` | TitleScene, SetupScene, ConnectScene (free morning boot), DesktopScene (hub, desktop chat by day, dinner call and dinner purchase), DinnerScene (camera or connected dinner, final assessment), EndOfDayScene (assessment report), EndingScene (four endings, extension offer) |
| `Assets/Scripts/Minigames` | MinigameScene (shared frame), MemoryFlash, Sound, FindCandy, PetDog (rhythm), SmellSwipe, CardDrag |
| `Assets/Scripts/Editor` | FriendExeSetup (layout bake, build settings, menu), ArtImportSettings |
| `Assets/Resources/Art` | Generated PNGs; `Art/UI` contains Win95 9-slice pieces. Use `Art.Get("name")` or `Art.Get("UI/ui_raised")`. |
| `Assets/Resources/Audio` | Recorded `.ogg` effects and `.wav` music; use `AudioManager.Play("name")`. |
| `Assets/Resources/Fonts` | PT Sans, Comic Neue, Courier Prime (SIL OFL); use `Fonts.UI`, `UIBold`, `Kid`, `KidBold`, `Mono`. |
| `Assets/Resources/Prefabs/Persistent.prefab` | AudioManager and Overlay, `DontDestroyOnLoad` |
| `Tools/` | `gen_art.py`, `gen_art_days.py`, `gen_audio.py`, `get_audio.py`, `gen_scenes.py` |

### Game state and flow

Flow: Title → Setup → Desktop ↔ Game_* (free replay; dinner called after `GameState.DinnerCall` rounds, then up to `ExtraAllowed` insisted rounds before Mom comes) → dinner purchase (10 tokens) or camera → Dinner → EndOfDay → Connect (free boot) → … → final night (Day 5, or the one Day 6 extension) → Ending → Title. Design: `docs/specs/companion-assessment.md` and GitHub issues #1–#8.

- `Scenes` in `Core.cs` defines scene names; `GameState.ResumeScene()` determines Continue destination.
- `GameState.Level`: 1 = Days 1–2; 2 = Days 3–4; 3 = Days 5–6. Minigames also check `Day` for individual variations, including Day 4 twists.
- Economy: win 2 tokens, finished loss 1, quit 0 (`GameState.CompleteGame`, called once by `MinigameScene`). Savings carry over; the only spend is `ConnectionCost` (10) for one connected dinner.
- History: `GameState.Incidents` (`day:kind`: `late`, `mom`, `connected`, `refused`, `overreach`, `complaint`, `praise`, `friend`, `friend_blocked`, `ask_stay`, `left`, `held`, `released`) and the hidden `ConnectedEvenings` drive dinners, reports and endings. Holding him needs 3 connected evenings and the final night (`GameState.Entrenched`).
- `GameState.Face(mood)` keeps Bahb normal through Day 3 and tired on Day 4.
- Flags: `biskit_bad`, `biskit_hurt`, `biskit_dead`, `biskit_spared`, `candy_pushed`; designer overrides `pal_inside` / `pal_outside`.
- The final dinner saves `GameState.Outcome` (`alone`, `let_go`, `fractured`, `normalized`, or `extension_offer`); the Ending scene plays it, writes PlayerPrefs `fe_ending` and deletes the save.
- Title dev button (bottom right): fresh save on Days 1–5 or Night 5 with 0 tokens via `GameState.DevStart`. Shift+click seeds a legitimate history (one connected dinner each night from Night 2, plus 10 tokens); Ctrl+click Day 5 starts the Day 6 extension.
- Per-day art: `Art.Get(GameState.DayArt("bg_bedroom"))` resolves day variants such as `_d3` and `_d2` if present.
- Existing AI-like artifacts: `MinigameScene.Artifact(img)`, `Mangle(label)` (probability increases per day), `ChatView.BahbEdited` (autocorrection), and `ChatView.PalSays`.

## 5. Unity implementation rules

### Scene lifecycle and layout baking

Each scene derives from `SceneBase`:

- `Layout()` builds static UI with `UI` helpers and must be edit-mode safe: no AudioManager calls, coroutines, or `onClick` lambdas. Store references in `[SerializeField]` fields.
- `Begin()` runs in Play Mode: wire buttons with `UI.On(button, action)` and start coroutines.
- Static layouts must be baked into `.unity` files so designers can inspect and edit all objects. Only per-round elements (chat lines, toy pile, rhythm notes) spawn at runtime under `(spawned)` objects.
- `friend.exe → Rebuild Layout In Open Scene / Rebuild All Scene Layouts` overwrites manual edits. **Ask before rebaking potentially hand-edited scenes.** This also applies to automated upgrade rebakes.
- For approved changes requiring a rebake, bump `LayoutVersion` in `FriendExeSetup.cs` and list only affected scenes in `RebakeOnUpgrade`. Version state is stored in `ProjectSettings/FriendExeLayoutVersion.txt`.
- `UI.Place(x, y, w, h)` uses top-left origin on a 1280×720 stage and center pivot. Use `rt.SetCenter(cx, cy)` for direct positioning.

### Known pitfalls

- Each MonoBehaviour must be in its own class-named file; otherwise baked references can become missing scripts (previously Clickable and CardDrag).
- Domain reload is disabled. Reset statics via `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.
- Old Input Manager is disabled. Use `Inp`, `Keyboard.current`, and `InputSystemUIInputModule`; never `UnityEngine.Input`.
- Every scene camera needs an AudioListener.
- Collect root objects before destroying them while iterating `scene.GetRootGameObjects()`.
- Runtime-created sprites/fonts cannot be saved into scenes; use asset files under Resources.
- Bash heredocs previously mangled backslash-n escapes in generated C# literals. Prefer the Edit tool or a standalone `.py` script.
- `Tools/gen_scenes.py` creates only missing scenes and preserves GUIDs; `--force` wipes baked layouts. Do not use it without approval.

## 6. Graphics and asset toolchain

Claude Code can use installed CLI tools through its terminal; no additional MCP server is required for ordinary command-line tools. Unity MCP bridges to the running editor. Verify actual availability and permissions first.

| Tool | Use |
| --- | --- |
| Unity MCP | Inspect scenes, manipulate objects, read logs, capture screenshots, run supported tests |
| Python Pillow | Draw low-resolution silhouettes, sprites, masks, polygons, backgrounds |
| NumPy | Pixel manipulation, palette mapping, procedural effects |
| CairoSVG | Rasterize authored SVG to PNG |
| ImageMagick | Resize, inspect, convert, batch-process images |
| Shader Graph / HLSL | URP-compatible palette mapping and runtime effects |

Prefer existing `Tools/` scripts and conventions. Add reusable helpers under `Tools/graphics/` if needed. Aseprite and ComfyUI are optional; do not introduce them without a specific need.

### Environment setup (only if needed)

Windows is the documented development machine; macOS may also be used. Discover the local interpreter and CLI paths before running commands. A known Windows Python installation is `C:/Users/diazi/AppData/Local/Programs/Python/Python312/python.exe` (not necessarily on PATH). This is a machine-specific fallback, never a runtime dependency.

Example macOS setup, if missing and approved:

```bash
brew install imagemagick cairo
python3 -m venv .venv
.venv/bin/python -m pip install pillow cairosvg numpy
magick -version
.venv/bin/python -c "import PIL, cairosvg, numpy; print('Graphics tools ready')"
```

On Windows use the discovered interpreter and, if applicable, `.venv/Scripts/python.exe`. Prefer an existing environment; keep `.venv/` out of Git and record adopted dependencies in a requirements file. Do not assume tools are already installed or install unnecessary dependencies.

### Art generation and imports

- Original art is generated by `Tools/gen_art.py` (Day 1) and `Tools/gen_art_days.py` (day variants). Inspect existing scripts and import rules before extending them.
- Preserve editable sources, deterministic seeds where applicable, reproducible parameters, existing assets, and Unity `.meta` files. Do not destructively replace approved art without permission.
- Export transparent PNGs when appropriate; check filtering, compression, sprite scale, pivots, and hard pixel edges. Inspect artwork within the game, not only in isolation.
- Keep temporary screenshots, caches, and machine-specific paths out of Git unless explicitly requested.
- Document every external asset in `CREDITS.md` (name, link, usage); this is a course requirement.

## 7. Audio

- Use real recorded sound effects, not synthesized replacements (the designers rejected synthesized effects). Original synthesized music is approved; `Tools/gen_audio.py` now generates music only.
- `Tools/get_audio.py` downloads openly licensed recordings from Wikimedia Commons, OpenGameArt/Kenney, and incompetech, cuts them via ffmpeg, and updates the audio credits table. Change `CLIPS`/`SOURCES` and run `get_audio.py <clip>` to replace one clip.
- Kenney.nl blocks scripted downloads; use OpenGameArt mirrors. Wikimedia Commons may rate-limit (429). ffmpeg was installed via winget (`Gyan.FFmpeg`); the script discovers it.
- Setup wizard has no music: computer hum, chime, modem only. Music is generally cheerful and continuous, including muffled dinner music and shutdown, except the explicit silence and final-day exceptions in §2.

| Day | Track | Documented BPM |
| --- | --- | --- |
| 1 | `music_theme` (original) | 120 |
| 2 | Fluffing a Duck | 122 |
| 3 | Theme for Harold | 120 |
| 4 | Merry Go Slower (cut to beat 1) | 119 |
| 5 | `music_day5` (Day 1 theme with tape wobble/crunch) | 120 in technical notes; 96 in narrative direction — verify |

`GameState.DayMusic` selects tracks. Beat 1 is at t=0; `GameState.MusicBpm` stores BPM. Pet Biskit syncs with `AudioSettings.dspTime`. Do not change audio, playback speed, or BPM independently; measure and verify rhythm timing if a track changes. The Day 5 BPM discrepancy is unresolved; inspect the implementation and audio before acting, and ask if a creative decision is required.

## 8. Mandatory validation workflow

For every meaningful change, use the following loop, scaling effort to the task:

1. Inspect relevant code, existing editor state, references, and constraints. Define observable acceptance criteria; capture a baseline screenshot for visual work.
2. Implement the smallest representative, reversible change. Preserve unrelated mechanics and authored layouts.
3. Wait for Unity import/compilation and inspect the console. If a bake is required, follow §5.
4. Use Unity MCP to open the appropriate scene, enter Play Mode when needed, and exercise the relevant interactions. Check runtime state and regressions; run available relevant tests.
5. For visual work, capture and **actually inspect** the rendered screenshot using image-capable tooling. A filename or successful screenshot call is not visual inspection.
6. Compare against reference art and baseline: composition, hierarchy, silhouettes, palette fidelity, pixel consistency, legibility, atmosphere, and technical artifacts. Use an independent visual-review subagent if available and useful.
7. Fix specific deficiencies and repeat. Default to at most three visual review iterations; escalate unresolved artistic decisions rather than endlessly rewriting.
8. Report changes, tests and visual evidence, and anything unverified. Never claim a check passed if it was not performed.

### Fallback when editor validation is unavailable

Unity is usually open, so batchmode may fail because the project is locked. Import has previously required editor focus. Prefer MCP and current editor evidence; do not close the user's editor without permission.

On the documented Windows setup, Unity's bundled Roslyn can provide a compilation-only fallback using references from `Assembly-CSharp-Editor.csproj`:

```bash
U="C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Data"
"$U/NetCoreRuntime/dotnet.exe" "$U/DotNetSdkRoslyn/csc.dll" @check.rsp
```

`check.rsp`: `-target:library -nostdlib+ -langversion:9.0 -define:UNITY_EDITOR -out:check.dll`, one `-r:"<HintPath>"` for each csproj reference (normalize slashes and resolve relative paths against project root), and all `Assets/Scripts/**/*.cs`.

Windows editor log: `%LOCALAPPDATA%/Unity/Editor/Editor.log`; search for `[friend.exe]` and `Exception`. Discover equivalent paths on other platforms. This fallback is not a substitute for Unity import, Play Mode, or visual verification. Report disconnected MCP, missing tools, and unverified checks explicitly.

## 9. Graphics foundation rollout

When asked to establish the new graphics foundation:

1. Audit current assets, rendering, UI, and tool availability.
2. Preserve the desktop; choose one representative illustrated scene for a proof of concept.
3. Extend existing procedural artwork generation and introduce configurable palettes only as needed.
4. Provide editor preview controls for palette, resolution, and Connection-inspired effects without changing gameplay.
5. Add optional CRT/distortion only after the base artwork works visually.
6. Capture before/after screenshots and obtain designer approval before broader migration.

Favor small reversible changes, reusable assets, and observable results over speculative architecture. Keep narrative experiments separate from production rules.

### Character Design and Facial Storytelling

Preserve recognizable, expressive faces in the initial character designs. Minimalist pixel artwork should not be interpreted as requiring faceless characters.

Early character designs should feel approachable, innocent, nostalgic and slightly cartoonish. Establish emotional attachment before introducing overtly unsettling imagery.

Treat facial features as a visual storytelling mechanism alongside color and environmental design.

Explore:
- Natural and expressive faces during early gameplay.
- Repeated or contextually inappropriate expressions.
- Unnaturally symmetrical facial features.
- Gradual simplification or disappearance of facial details.
- Shared facial expressions between PlayPal and human characters.
- Contrast between cheerful expressions and disturbing circumstances.

Different characters should have distinct visual identities and patterns of expression.

Facelessness should be reserved for meaningful artistic or narrative moments rather than used as the default character design.

These are artistic possibilities, not finalized narrative events. Keep facial variations independently configurable and do not tie them to specific gameplay events without designer approval.

## 10. Platforms

Keep runtime code platform-neutral: no hardcoded Windows paths or OS fonts. Windows is the documented development environment; Linux must remain playable. Linux builds require the **Linux Build Support (Mono)** module. See README → “Playing on Linux”.

## Agent skills

### Issue tracker

GitHub Issues in ismaeldiaz1213/friend.exe.
See docs/agents/issue-tracker.md.

### Triage labels

Use the five default triage labels.
See docs/agents/triage-labels.md.

### Domain docs

Single-context glossary and ADRs.
See docs/agents/domain.md.
