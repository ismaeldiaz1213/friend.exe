# friend.exe — Asset & Code Credits

Segfault Studios: Ismael Diaz, Sarah Tran

## Assets

All prototype art, music and sound effects were **generated from scratch by scripts in `Tools/`**.
No external sprite packs, samples or music were used. The only downloaded assets are the three open-license fonts listed below.

| Asset | Source | How it's used |
|---|---|---|
| All sprites (`Assets/Resources/Art/*.png`) | Original, drawn procedurally by `Tools/gen_art.py` (Python + Pillow) | Characters, items, icons, backgrounds, logo |
| Music `music_theme`, `music_title` | Original, synthesized by `Tools/gen_audio.py` (Python + numpy) | Main looping theme (120 BPM; the rhythm game syncs to it) and music-box title version |
| All sound effects (`Assets/Resources/Audio/*.wav`) | Original, synthesized by `Tools/gen_audio.py` | UI sounds, minigame sounds, the cat/dog/duck/laugh "voices" (formant synthesis) |
| **PT Sans** (Regular, Bold) by ParaType | https://fonts.google.com/specimen/PT+Sans | Main UI font. Used as-is. SIL Open Font License (`Assets/Resources/Fonts/OFL-PTSans.txt`) |
| **Comic Neue** (Regular, Bold) by Craig Rozynski & Hrant Papazian | https://fonts.google.com/specimen/Comic+Neue | Bahb's chat/dialogue font. Used as-is. SIL OFL (`OFL-ComicNeue.txt`) |
| **Courier Prime** by Alan Dague-Greene | https://fonts.google.com/specimen/Courier+Prime | Boot screen, setup fields and notepad text. Used as-is. SIL OFL (`OFL-CourierPrime.txt`) |
| Comic Sans MS / Courier New (Windows system fonts) | (installed with Windows) | Only used by `gen_art.py` to rasterize the title-logo letters into `logo.png`; the font files are not included in the project |

> If you swap in external assets later, add a row here: source name, link, and how you used it.

## Code

| Source | Link | How it's used |
|---|---|---|
| Unity uGUI, Input System, URP packages | https://docs.unity3d.com | Engine packages used as-is |
| Unity `.gitignore` template | https://github.com/github/gitignore | Shipped with the project template |
| Pillow, numpy | https://python-pillow.org, https://numpy.org | Libraries used by the asset generator scripts (not shipped in the game) |

All game code in `Assets/Scripts` was written for this project.
