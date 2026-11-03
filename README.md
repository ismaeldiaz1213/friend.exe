# friend.exe (Day 1 prototype)

A horror game disguised as a friendly 90s computer app. You are **PlayPal**, an AI set up to be Bahb's friend for the summer.

## Running it
1. Open the project in Unity **6000.3.25f1**.
2. Menu **friend.exe → Play From Title** (Ctrl+Shift+P), or open `Assets/Scenes/Title.unity` and press Play.
3. **friend.exe → Reset Save Data** wipes progress and settings.

Build Settings and the product name are kept in sync automatically by `Assets/Scripts/Editor/FriendExeSetup.cs`.

## Day 1 flow
`Title → Setup (parent configures PlayPal) → Desktop hub ⇄ 5 minigames → Dinner (Night 1) → End of Day → Title`

| Scene | Script | Notes |
|---|---|---|
| Title | `TitleScene` | New Game / Continue / Settings / Credits / Quit |
| Setup | `SetupScene` | Boot screen, setup wizard, the prompt, dial-up connection |
| Desktop | `DesktopScene` | Chat with Bahb, game icons, taskbar (tokens + clock), Start menu, notes.txt |
| Game_Memory | `MemoryFlashGame` | Vision game, memory flash (3 s) |
| Game_Sound | `SoundGame` | Audio game, identify sounds |
| Game_Candy | `FindCandyGame` | Find the candy until Bahb says stop |
| Game_Dog | `PetDogGame` | Rhythm game synced to the 120 BPM theme |
| Game_Smell | `SmellSwipeGame` | Swipe left/right (keys, buttons or drag) |
| Dinner | `DinnerScene` | Spectator cutscene with Bahb's thoughts |
| EndOfDay | `EndOfDayScene` | Daily report + shutdown |

**Controls:** mouse for everything · Space/arrows/F/J for the beat · ←/→ (or A/D) to swipe · Esc pauses.

## How it's built
Every scene is made of normal GameObjects you can see and edit in the Hierarchy:
`Main Camera` (with the AudioListener), `EventSystem`, `Canvas/Stage/...` (all the UI), and a
`Scene Controller` holding the scene script. The script's Inspector shows the references it uses.

- **Layout** (`Layout()` in each scene script) was generated once by the editor tool and saved into the scene.
  You can now move, restyle or swap anything by hand.
- **Logic** (`Begin()`) runs in Play mode: hooks up buttons and runs the dialogue and games. Things that change
  every round (chat lines, toy pile, rhythm notes) are spawned at runtime under objects marked `(spawned)`.
- **Persistent stuff** (music/SFX player, fade, scanlines, Pause menu, Settings window) is the prefab
  `Assets/Resources/Prefabs/Persistent.prefab`.
- **friend.exe → Rebuild Layout In Open Scene / Rebuild All Scene Layouts** regenerates layouts from code.
  This **overwrites manual edits** to that scene, so only use it if you want to reset.

Dialogue: the Day 1 chat is at the bottom of `DesktopScene.cs`, and the dinner lines are at the top of `DinnerScene.cs`.

Audio: music never stops (it gets muffled at dinner). The "computer" layer is a fan/hard-drive hum
on the desktop and in games, clicky mouse buttons and keys everywhere, a hard drive grinding on every
scene change, and Bahb's keyboard while he's typing.

## Regenerating assets
```
python Tools/gen_art.py      # sprites -> Assets/Resources/Art
python Tools/gen_audio.py    # music + sfx -> Assets/Resources/Audio
python Tools/gen_scenes.py   # scene files (keeps GUIDs)
```
Requires Python 3 with `pip install pillow numpy`. See `CREDITS.md` for asset sources.

## Playing on Linux
**Option A: build on Windows, run on Linux**
1. Unity Hub → Installs → 6000.3.25f1 → ⚙ → *Add modules* → **Linux Build Support (Mono)**.
2. File → Build Profiles → **Linux** → *Switch Platform* → *Build*. Output a folder such as `Builds/Linux/`.
3. Copy the whole folder to the Linux machine, then:
   ```
   chmod +x friend.exe.x86_64
   ./friend.exe.x86_64
   ```
   (Keep `friend.exe_Data/` and `UnityPlayer.so` next to the executable.)

**Option B: develop on Linux**: install Unity Hub for Linux with editor **6000.3.25f1**, clone the repo and open it.
The asset scripts in `Tools/` also run there (`pip install pillow numpy`); they fall back to the bundled fonts.

Saves and settings on Linux live in `~/.config/unity3d/Segfault Studios/friend.exe/prefs`.
