# CLAUDE.md: friend.exe

Unity 6 (**6000.3.25f1**, URP 2D, new Input System only) 2D horror game by Segfault Studios
(Ismael Diaz, Sarah Tran). The player is **PlayPal**, an AI "friend" on a 90s family computer,
keeping a lonely kid, **Bahb**, company over three days. The design doc is the source of truth
(the user keeps it outside the repo). Currently a **Day 1 prototype**. Days 2-3, forced connection, and
the ending are not built yet. See README.md for the player-facing overview.

## Tone rules (from the designers; don't break these)
- Dialogue must be **subtle**. Never state the twist (AI has taken over the parents, the escalation).
  Unsettling details are implied: parents speak in flat monotone with no question marks, say things twice,
  "We know.", "Everyone does now.", full plates, notes.txt repeating "smile at dinner".
- Bahb types like a 9-year-old: lowercase, "u", "ur", little punctuation.
- Art: cartoonish, slightly unsettling but not scary. The music is cheerful and **never stops**
  (it's muffled at dinner and keeps going on the shutdown screen).
- Everything should feel like a real retro computer: clicky mouse/keys, fan hum, HDD grind on loads.

## Layout of the code
```
Assets/Scripts/Core      GameState (PlayerPrefs save), Settings, AudioManager, Core.cs (Scenes, Inp, Art, Fonts, Persistent, SceneBase)
Assets/Scripts/UI        UI.cs (Win95 widget toolkit), Overlay.cs (fade/scanlines/pause/settings), Clickable.cs
Assets/Scripts/Scenes    TitleScene, SetupScene, DesktopScene (hub + ALL Day-1 chat), DinnerScene (dinner lines), EndOfDayScene
Assets/Scripts/Minigames MinigameScene (shared frame) + MemoryFlash, Sound, FindCandy, PetDog (rhythm), SmellSwipe, CardDrag
Assets/Scripts/Editor    FriendExeSetup (bake tool, build settings, menu), ArtImportSettings (texture import rules)
Assets/Resources/Art     generated PNGs (Art/UI = Win95 9-slice pieces). Load with Art.Get("name") / Art.Get("UI/ui_raised")
Assets/Resources/Audio   generated WAVs. Play with AudioManager.Play("name")
Assets/Resources/Fonts   PT Sans, Comic Neue, Courier Prime (SIL OFL). Use Fonts.UI / UIBold / Kid / KidBold / Mono
Assets/Resources/Prefabs/Persistent.prefab   AudioManager + Overlay (DontDestroyOnLoad)
Tools/                   gen_art.py, gen_audio.py, gen_scenes.py (Python 3 + pillow + numpy)
```
Flow: Title → Setup → Desktop ⇄ Game_* (x5) → Dinner → EndOfDay → Title. Scene names are in `Scenes` (Core.cs).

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
- The Pet Biscuit rhythm game is synced to `music_theme` at **120 BPM, beat 1 at t=0** via `AudioSettings.dspTime`.
  Keep that tempo if the music is regenerated or replaced.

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
- All art/music/SFX are original and generated by `Tools/`. Re-run them after edits;
  `gen_audio.py --computer-only` / `--dialup-only` regenerate subsets quickly.
- `gen_scenes.py` only writes the bare Bootstrap scenes (keeps GUIDs). Normally you don't need it.
- **Document every external asset in CREDITS.md** (name, link, how it was used). The course design doc requires it.
- Python lives at `C:/Users/diazi/AppData/Local/Programs/Python/Python312/python.exe` (not on PATH in bash).

## Platforms
Windows is the dev machine. The user also wants it **playable on Linux**: keep code platform-neutral
(no Windows paths or OS fonts at runtime). Linux builds need the "Linux Build Support (Mono)" module.
See README "Playing on Linux".
