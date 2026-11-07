# CLAUDE.md: friend.exe

Unity 6 (**6000.3.25f1**, URP 2D, new Input System only) 2D horror game by Segfault Studios
(Ismael Diaz, Sarah Tran). The player is **PlayPal**, an AI "friend" on a 90s family computer,
keeping a lonely kid, **Bahb**, company over three days. The design doc is the source of truth
(the user keeps it outside the repo). The game is **five days** (the user expanded it from the doc's three for
pacing) plus endings; see README "The summer" for the beat of each day.
The dog is **Biskit** (spelled like the poster in Bahb's room), in text, ids, flags and sprites.

## Tone rules (from the designers; don't break these)
- Dialogue must be **subtle**. Never state the twist (AI has taken over the parents, the escalation).
  Unsettling details are implied: parents speak in flat monotone with no question marks, say things twice,
  "We know.", "Everyone does now.", full plates, notes.txt repeating "smile at dinner".
- Bahb types like a 9-year-old: lowercase, "u", "ur", little punctuation.
- Art: cartoonish, slightly unsettling but not scary. The music is cheerful and **never stops**
  (it's muffled at dinner and keeps going on the shutdown screen).
- Escalation: things get weirder and uglier each day (room, Bahb, Biskit, items, dialogue), but the
  **Win95 interface and the music never change** (that dissonance is the point).
- Everything should feel like a real retro computer: clicky mouse/keys, fan hum, HDD grind on loads.

## Layout of the code
```
Assets/Scripts/Core      GameState (PlayerPrefs save, Day/Level/Forced/flags, DayArt), Settings, AudioManager, Core.cs (Scenes, Inp, Art, Fonts, Persistent, SceneBase)
Assets/Scripts/UI        UI.cs (Win95 widget toolkit), ChatView.cs (PlayPal chat window), Overlay.cs (fade/scanlines/pause/settings), Clickable.cs
Assets/Scripts/Scenes    TitleScene, SetupScene, ConnectScene (Day 2/3 mornings), DesktopScene (hub + ALL desktop chat, by day),
                         DinnerScene (3 nights of lines + choices), EndOfDayScene, EndingScene (final act)
Assets/Scripts/Minigames MinigameScene (shared frame) + MemoryFlash, Sound, FindCandy, PetDog (rhythm), SmellSwipe, CardDrag
Assets/Scripts/Editor    FriendExeSetup (bake tool, build settings, menu), ArtImportSettings (texture import rules)
Assets/Resources/Art     generated PNGs (Art/UI = Win95 9-slice pieces). Load with Art.Get("name") / Art.Get("UI/ui_raised")
Assets/Resources/Audio   real recordings (.ogg, music .wav) built by Tools/get_audio.py. Play with AudioManager.Play("name")
Assets/Resources/Fonts   PT Sans, Comic Neue, Courier Prime (SIL OFL). Use Fonts.UI / UIBold / Kid / KidBold / Mono
Assets/Resources/Prefabs/Persistent.prefab   AudioManager + Overlay (DontDestroyOnLoad)
Tools/                   gen_art.py (Day 1 art), gen_art_days.py (Day 2/3 art), get_audio.py (real sounds), gen_scenes.py
```
Flow: Title → Setup → Desktop ⇄ Game_* (x5) → Dinner → EndOfDay → Connect (next day) → ... → Night 3 → Ending → Title.
Scene names are in `Scenes` (Core.cs); `GameState.ResumeScene()` decides where Continue goes.
- `GameState.Level` (1 = Days 1-2, 2 = Days 3-4, 3 = Day 5) picks each minigame's version; games also check `Day`
  for in-between touches (`Off()` glitch on Days 2-3, Day 4 twists). `GameState.Face(mood)` keeps Bahb looking normal
  through Day 3 and tired on Day 4. Flags: `biskit_bad/hurt/dead/spared`, `candy_pushed`, `let_go`.
  Endings write PlayerPrefs `fe_ending` (`alone`, `let_go`, `normalized`) and delete the save.
- Creepiness should come from **AI-ness** (user's direction): repetition ("smile smile smile"), near-duplicates,
  confident-but-wrong labels and stats, things that are almost right. Plus the darkening already in place.
  Tools for it: `MinigameScene.Artifact(img)` / `Mangle(label)` (chance grows per day), `ChatView.BahbEdited`
  (PlayPal "autocorrects" Bahb), `ChatView.PalSays`. Screen glitches (`Off()`, desktop `Haunt()`) are **Day 5 only**:
  the user found glitches after successful rounds on earlier days out of place.
- Day 5 must feel miserable (feel bad for Bahb): slowed music (96 BPM), crying, vomit after candy, "LOVING YOU IS
  BEING YOU". No music on end-of-day reports, the last dinner, or the ending.
- Title has a **dev** button (bottom right): fresh save on Day 1-5 or Night 5 with 99 tokens (`GameState.DevStart`).
- Per-day art: `Art.Get(GameState.DayArt("bg_bedroom"))` picks `name_d3`/`name_d2` if present.

## How scenes work (important)
- Each scene script derives from `SceneBase` and has two halves:
  - `Layout()` builds the static UI with the `UI` helpers. It must be **edit-mode safe**: no AudioManager,
    no coroutines, no `onClick` lambdas. Store references in `[SerializeField]` fields.
  - `Begin()` runs at play time: wire buttons with `UI.On(button, action)`, then start coroutines.
- Layouts are **baked into the .unity files** by the editor tool so the user can see/edit every object.
  The user explicitly does NOT want UI that only exists at runtime.
  Only per-round content (chat lines, toy pile, rhythm notes) is spawned at runtime under objects named `(spawned)`.
- Menu **friend.exe → Rebuild Layout In Open Scene / Rebuild All Scene Layouts** re-bakes. This **overwrites
  manual edits**, so don't re-bake scenes the user may have hand-edited without asking.
- After a code change that requires re-baking specific scenes, bump `LayoutVersion` in `FriendExeSetup.cs`
  and list those scenes in `RebakeOnUpgrade`. The editor re-bakes them once on next load.
  The version is stored in `ProjectSettings/FriendExeLayoutVersion.txt`.
- `UI.Place(x, y, w, h)` uses a **top-left origin** on a 1280x720 stage, with the **pivot at the centre**.
  To move something directly use `rt.SetCenter(cx, cy)`, not raw anchoredPosition math.

## Gotchas learned the hard way
- **Every MonoBehaviour must be in its own file named after the class.** Otherwise it saves into scenes as
  a "missing script" (this broke `Clickable` and `CardDrag` once).
- **Domain reload is disabled** in Enter Play Mode settings. Reset statics with
  `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.
- **Old Input Manager is disabled** (activeInputHandler = new only). Use `Inp` / `Keyboard.current`,
  and `InputSystemUIInputModule` for EventSystems. Never `UnityEngine.Input`.
- The camera needs an **AudioListener** (baked into each scene's Main Camera). Missing it = total silence.
- When iterating `scene.GetRootGameObjects()` while destroying, collect what you need first.
- Runtime-created sprites/fonts can't be saved into scenes. Use asset files under Resources.
- Music is per day (`GameState.DayMusic`): Day 1 `music_theme` (original, 120), Day 2 "Fluffing a Duck" (122),
  Day 3 "Theme for Harold" (120), Day 4 "Merry Go Slower" (119, cut to start on beat 1), Day 5 `music_day5`
  (Day 1 theme + tape-wobble/crunch, 120). Beat 1 at t=0 in all; BPMs live in `GameState.MusicBpm`.
  The Pet Biskit rhythm game syncs via `AudioSettings.dspTime` using `GameState.MusicBpm`. Re-measure if a track changes.
  The setup wizard deliberately has **no music** (user request): only the computer hum, chime and modem.
- Bash heredocs here mangle backslash-n escapes inside Python strings (they became real newlines in C# literals
  once). Patch files with the Edit tool or a .py file instead.

## Verifying changes without the Unity window
Unity is usually open on this project (batchmode can't run then), and it only imports when focused.
To catch compile errors, compile all scripts with Unity's bundled Roslyn against the references in
`Assembly-CSharp-Editor.csproj`:
```
U="C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Data"
"$U/NetCoreRuntime/dotnet.exe" "$U/DotNetSdkRoslyn/csc.dll" @check.rsp
```
`check.rsp` contains `-target:library -nostdlib+ -langversion:9.0 -define:UNITY_EDITOR -out:check.dll`, one
`-r:"<HintPath>"` per HintPath in the csproj (backslashes → forward slashes, relative paths prefixed with
the project dir), and every `Assets/Scripts/**/*.cs`. Runtime errors show up in
`%LOCALAPPDATA%/Unity/Editor/Editor.log` (grep for `[friend.exe]` / `Exception`).
A clean compile is NOT proof it works in Unity; tell the user what was and wasn't verified.

## Assets
- Art is original, generated by `Tools/gen_art.py` + `gen_art_days.py`.
- **Sound effects are NOT generated** (the user didn't like the synthesized set), but the user DOES like the original
  synthesized music, which `Tools/gen_audio.py` (music only now) makes. `Tools/get_audio.py` downloads openly
  licensed recordings (Wikimedia Commons, OpenGameArt/Kenney, incompetech), cuts them with ffmpeg and rewrites
  the audio table in CREDITS.md. To change a sound, edit its CLIPS/SOURCES entry and run `get_audio.py <clip>`.
  Kenney.nl itself blocks scripted downloads; use the OpenGameArt mirrors. Commons rate-limits hard (429s).
  ffmpeg was installed via winget (Gyan.FFmpeg); the script finds it automatically.
- `gen_scenes.py` only creates missing scene files (keeps GUIDs). `--force` would wipe every baked layout.
- **Document every external asset in CREDITS.md** (name, link, how it was used). The course design doc requires it.
- Python lives at `C:/Users/diazi/AppData/Local/Programs/Python/Python312/python.exe` (not on PATH in bash).

## Platforms
Windows is the dev machine. The user also wants it **playable on Linux**: keep code platform-neutral
(no Windows paths or OS fonts at runtime). Linux builds need the "Linux Build Support (Mono)" module.
See README "Playing on Linux".
