# friend.exe

A horror game disguised as a friendly 90s computer app. You are **PlayPal**, an AI set up to be Bahb's friend for the summer.

## Running it
1. Open the project in Unity **6000.3.25f1**.
2. Menu **friend.exe → Play From Title** (Ctrl+Shift+P), or open `Assets/Scenes/Title.unity` and press Play.
3. **friend.exe → Reset Save Data** wipes progress and settings.

Build Settings and the product name are kept in sync automatically by `Assets/Scripts/Editor/FriendExeSetup.cs`.

## The summer (a 5-day assessment)
```
Title → Setup (no music; parent configures PlayPal: 5-day trial, fail it and PlayPal is deleted)
Each day  Morning: free boot. Afternoon: play any games, replays too (win 2 tokens, finished loss 1).
          After 3 rounds Mom calls dinner: let him go, or "one more round?" (up to 2), then Mom comes.
          Evening: pay 10 tokens to come to dinner inside Bahb, or watch the security camera.
          Inside him PlayPal can let him answer or suggest his words; each connected evening his mouth
          follows PlayPal more closely and the interface corrupts more (STAY). He still disconnects.
          Report: what his parents heard. Complaints and other friends count against PlayPal.
Day 5     Final assessment. "Tell us whether you want to keep PlayPal."
          Honour his request → Alone (always kind) or Let Go (pushed him before).
          Connect anyway and ask him to stay → with 3 connected evenings: the STAY window, hold him, put
          "I want to keep PlayPal." in his mouth → Normalized. Without: he gets out → Fractured
          (or, with exactly 2, request one more day once → Day 6). Release connection always works.
```
Design: `docs/specs/companion-assessment.md`, `docs/specs/connection-story-and-dialogue.md`, issues #1–#8.
The Win95 interface stays recognizable; the room, Bahb, Biskit and the games get worse, and more
"AI-made" (repeats, near-duplicates, misspelled labels, fake candies).

| Scene | Script | Notes |
|---|---|---|
| Title | `TitleScene` | New Game / Continue / Settings / Credits / Quit |
| Setup | `SetupScene` | Boot screen, setup wizard, the prompt, dial-up connection |
| Connect | `ConnectScene` | Mornings: free boot (final assessment / extension notices) |
| Desktop | `DesktopScene` | Chat with Bahb, game icons, taskbar, Start menu, notes.txt; dinner call and dinner purchase |
| Game_Memory | `MemoryFlashGame` | Vision game, memory flash (3 / 2.5 / 2 s) |
| Game_Sound | `SoundGame` | Audio game: animals → slammed doors and crying → crash, yelling, pain |
| Game_Candy | `FindCandyGame` | Find the candy; from Day 3 he asks to stop and you decide |
| Game_Dog | `PetDogGame` | Rhythm game synced to the day's music; petting hurts, then kills, Biskit |
| Game_Smell | `SmellSwipeGame` | Swipe left/right; rot, gas, Mom and Dad, Biskit |
| Dinner | `DinnerScene` | Camera or through his eyes; suggestions, STAY, the final assessment |
| EndOfDay | `EndOfDayScene` | Assessment report for the parents + shutdown, then the next morning |
| Ending | `EndingScene` | Alone, Let Go, Fractured, Normalized; the Day 6 extension offer |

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

Dialogue: the desktop chat for all three days is at the bottom of `DesktopScene.cs` (grouped by day),
the dinner lines are at the top of `DinnerScene.cs`, the final act is in `EndingScene.cs`, and each
minigame keeps its per-level lines at the top of its own file.

Audio: each day has its own music (Day 1 the original theme, Days 2-4 Kevin MacLeod tracks, Day 5 the
Day 1 theme again, worn and a little distorted). The setup wizard has no music at all, only the computer.
Once it starts, the music never stops (it gets muffled at dinner). The "computer" layer is a fan/hard-drive hum
on the desktop and in games, clicky mouse buttons and keys everywhere, a hard drive grinding on every
scene change, and Bahb's keyboard while he's typing.

## Regenerating assets
```
python Tools/gen_art.py        # Day 1 sprites -> Assets/Resources/Art
python Tools/gen_art_days.py   # Day 2/3 variants (needs gen_art.py's output)
python Tools/gen_audio.py      # the original music (Day 1, title, Day 3) -> Assets/Resources/Audio
python Tools/get_audio.py      # downloads the real sound effects + Day 2 music and cuts them
python Tools/gen_scenes.py     # creates missing scene files only (--force rewrites all, wiping layouts)
```
Requires Python 3 with `pip install pillow numpy py7zr`, and **ffmpeg** for the audio script.
All sound effects are openly licensed recordings; `CREDITS.md` lists every one (generated by get_audio.py).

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
