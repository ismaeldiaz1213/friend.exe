"""
friend.exe -- builds Assets/Resources/Audio from real, openly licensed recordings.

Every clip the game plays is listed in CLIPS below: which source file it comes from,
where to cut it, and how loud. Sources are downloaded once into Tools/.audio_cache/
(git-ignored), cut/normalized with ffmpeg + numpy, and written as .ogg (music as .wav
so the loop and the rhythm game stay sample-accurate). The credits table in
CREDITS.md (between the audio markers) is regenerated from SOURCES.

Usage:   python Tools/get_audio.py            build everything
         python Tools/get_audio.py snd_cat    build only the named clips
Needs:   Python 3 + numpy, and ffmpeg (on PATH, or set FFMPEG=/path/to/ffmpeg).
         7z sources need py7zr (pip install py7zr).

Music:  Day 1, Day 5 and the title use the original music from Tools/gen_audio.py.
        Days 2-4 are Kevin MacLeod tracks, each cut to start on beat 1 and loop on a whole
        number of beats: day2 "Fluffing a Duck" 122 BPM, day3 "Theme for Harold (var. 1)"
        120 BPM, day4 "Merry Go Slower" 119 BPM. GameState.MusicBpm must match them.
"""
import glob
import io
import json
import os
import shutil
import subprocess
import sys
import time
import urllib.parse
import urllib.request
import zipfile

import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "Resources", "Audio")
CACHE = os.path.join(ROOT, "Tools", ".audio_cache")
# Wikimedia asks scripts to identify themselves with a contact link (their User-Agent policy).
UA = "friendexe-asset-build/1.0 (https://github.com/ismaeldiaz1213/friend.exe) python-urllib"
SR = 44100

# -----------------------------------------------------------------------------
# SOURCES: key -> where it comes from + license.  kind: commons | url
#   commons: "title" is the File: page on Wikimedia Commons
#   url:     direct download; "member" picks a file inside a .zip/.7z
# -----------------------------------------------------------------------------
KEN = "Kenney (kenney.nl)"
OGA = "https://opengameart.org/sites/default/files/"
SOURCES = {
    # ---- music
    "duck": dict(url="https://incompetech.com/music/royalty-free/mp3-royaltyfree/Fluffing%20a%20Duck.mp3",
                 page="https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1100239", title='"Fluffing a Duck"',
                 author="Kevin MacLeod (incompetech.com)", license="CC BY 4.0"),
    "harold": dict(url="https://incompetech.com/music/royalty-free/mp3-royaltyfree/Theme%20for%20Harold%20var%201.mp3",
                   page="https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1200008", title='"Theme for Harold (var. 1)"',
                   author="Kevin MacLeod (incompetech.com)", license="CC BY 4.0"),
    "merry": dict(url="https://incompetech.com/music/royalty-free/mp3-royaltyfree/Merry%20Go%20Slower.mp3",
                  page="https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1100732", title='"Merry Go Slower"',
                  author="Kevin MacLeod (incompetech.com)", license="CC BY 4.0"),
    # ---- Kenney packs (mirrored on OpenGameArt)
    "k_interface": dict(url=OGA + "kenney_interfaceSounds.zip", page="https://opengameart.org/content/interface-sounds",
                        title="Interface Sounds", author=KEN, license="CC0"),
    "k_uisfx": dict(url=OGA + "UI_SFX_Set.zip", page="https://opengameart.org/content/51-ui-sound-effects-buttons-switches-and-clicks",
                    title="51 UI sound effects", author=KEN, license="CC0"),
    "k_jingles": dict(url=OGA + "jingleSounds_Kenney.zip", page="https://opengameart.org/content/85-short-music-jingles",
                      title="85 short music jingles", author=KEN, license="CC0"),
    "k_casino": dict(url=OGA + "kenney_casino-audio.zip", page="https://opengameart.org/content/54-casino-sound-effects-cards-dice-chips",
                     title="Casino Audio", author=KEN, license="CC0"),
    "retro": dict(url=OGA + "50-CC0-retro-synth-SFX.zip", page="https://opengameart.org/content/50-cc0-retro-synth-sfx",
                  title="50 CC0 retro synth SFX", author="rubberduck", license="CC0"),
    # ---- OpenGameArt
    "oga_dogbark": dict(url=OGA + "dog_barking_mono.wav", page="https://opengameart.org/content/dog-barking-mono",
                        title="Dog barking (mono)", author="haeldb", license="CC0"),
    "oga_dogs": dict(url=OGA + "dog.7z", page="https://opengameart.org/content/dog-sounds",
                     title="Dog sounds", author="pauliuw", license="CC0"),
    "oga_answer": dict(url=OGA + "answer_me_1.ogg", page="https://opengameart.org/content/answer-me-0",
                       title="Answer me!", author="NocturnalVanguard", license="CC0"),
    "oga_nonono": dict(url=OGA + "female_distressed_no_no_no.ogg", page="https://opengameart.org/content/female-distressed-no-no-no",
                       title="Female distressed: no no no", author="NocturnalVanguard", license="CC0"),
    "oga_groans": dict(url=OGA + "female_hurt_grunts_groans_1.ogg", page="https://opengameart.org/content/female-hurt-grunts-groans",
                       title="Female hurt grunts / groans", author="NocturnalVanguard", license="CC0"),
    "oga_crash": dict(url=OGA + "qubodup-crash.ogg", page="https://opengameart.org/content/crash-collision",
                      title="Crash collision", author="qubodup", license="CC0"),
    "oga_gas": dict(url=OGA + "compressed_gas_leak.ogg", page="https://opengameart.org/content/compressed-gas-leak-sfx",
                    title="Compressed gas leak", author="0new4y", license="CC0"),
    "oga_sniff": dict(url=OGA + "Sniffing.wav", page="https://opengameart.org/content/sniffing",
                      title="Sniffing", author="spookymodem", license="CC BY 3.0"),
    "oga_bee": dict(url=OGA + "bee.ogg", page="https://opengameart.org/content/single-bee-sound",
                    title="Single bee sound", author="imadeit", license="CC BY 3.0"),
    "oga_hum": dict(url=OGA + "ambient_hum.mp3", page="https://opengameart.org/content/ambient-spaceship-hums",
                    title="Ambient spaceship hums", author="dklon", license="CC BY 3.0"),
    "oga_floppy": dict(url=OGA + "amiga_600_floppy_sounds.zip", page="https://opengameart.org/content/amiga-600-floppy-drive-sounds",
                       title="Amiga 600 floppy drive sounds", author="asie", license="CC0"),
    # ---- SoundBible.com (only the Attribution 3.0 ones)
    "sb_cat": dict(url="https://soundbible.com/grab.php?id=1290&type=wav", file="sb_1290.wav", page="https://soundbible.com/1290-Cat-Meowing.html",
                   title="Cat Meowing", author="Mike Koenig (SoundBible.com)", license="CC BY 3.0"),
    "sb_dog": dict(url="https://soundbible.com/grab.php?id=2215&type=wav", file="sb_2215.wav", page="https://soundbible.com/2215-Labrador-Barking-Dog.html",
                   title="Labrador Barking Dog", author="Daniel Simion (SoundBible.com)", license="CC BY 3.0"),
    "sb_heart": dict(url="https://soundbible.com/grab.php?id=1001&type=wav", file="sb_1001.wav", page="https://soundbible.com/1001-Heartbeat.html",
                     title="Heartbeat", author="Mike Koenig (SoundBible.com)", license="CC BY 3.0"),
    "sb_crash": dict(url="https://soundbible.com/grab.php?id=1757&type=wav", file="sb_1757.wav", page="https://soundbible.com/1757-Car-Brake-Crash.html",
                     title="Car Brake Crash", author="Cam Martinez (SoundBible.com)", license="CC BY 3.0"),
    "sb_vomit": dict(url="https://soundbible.com/grab.php?id=173&type=wav", file="sb_173.wav", page="https://soundbible.com/173-Puke-Vomit-Ralph.html",
                     title="Puke Vomit Ralph", author="Mike Koenig (SoundBible.com)", license="CC BY 3.0"),
    "oga_scream": dict(url=OGA + "female_scream_1.ogg", page="https://opengameart.org/content/female-scream-1",
                       title="Female scream", author="NocturnalVanguard", license="CC0"),
    # ---- Wikimedia Commons
    "c_cat": dict(commons="Meow of a Siamese cat - freemaster2.wav", license="CC0", author="freemaster2"),
    "c_cathiss": dict(commons="Cat hissing - Zabuhailo.wav", license="CC0", author="Zabuhailo"),
    "c_duck": dict(commons="Anas platyrhynchos - Mallard - XC62258.ogg", license="CC BY-SA 3.0", author="Jonathon Jongsma (xeno-canto)"),
    "c_bell": dict(commons="Bicycle-bell-1.wav", license="CC0", author="Soundscape_Leuphana"),
    "c_drum": dict(commons="Snare drum unmuffled.ogg", license="CC BY-SA 3.0", author="Wikimedia Commons contributor"),
    "c_trumpet": dict(commons="02. B3-flat-trumpet.ogg", license="CC0", author="ПростоУчастник"),
    "c_laugh": dict(commons="Four Years Old child laughing.ogg", license="CC BY 3.0", author="morgantj"),
    "c_baby": dict(commons="Babys disappointed crying.oga", license="Public domain", author="natalie"),
    "c_woman": dict(commons="Cry of woman.ogg", license="CC0", author="AlucardsBride"),
    "c_glass": dict(commons="Glass breaking (Gravity Sound).wav", license="CC BY 4.0", author="Gravity Sound"),
    "c_door": dict(commons="Slam closet door (Gravity Sound).wav", license="CC BY 4.0", author="Gravity Sound"),
    "c_dialup": dict(commons="Dial up connection.ogg", license="Public domain", author="ezwa"),
    "c_hddbad": dict(commons="WD102AA Scratched area read retries.ogg", license="CC0", author="AlepouTheFox"),
    "c_mouse": dict(commons="Computer mouse single click.ogg", license="CC0", author="Darklanlan"),
    "c_typing": dict(commons="Typing - Model M 1986.ogg", license="CC0", author="Raymangold22"),
    "c_clock": dict(commons="Clock ticking.ogg", license="Public domain", author="natalie"),
    "c_fan": dict(commons="Ventilador de estudio.ogg", license="CC BY-SA 4.0", author="Hippocampuz"),
    "c_heart": dict(commons="Human heart rate.flac", license="CC0", author="Wilfredor"),
}

# -----------------------------------------------------------------------------
# CLIPS: output name -> recipe
#   src, member (file inside an archive), start/dur (seconds), peak (0..1),
#   fade_in/fade_out (s), lowpass/highpass (Hz), auto (trim leading silence),
#   speed (resample factor), loop (crossfade seconds), wav (keep as .wav), mix: extra layers
#   "use": where the game plays it (for CREDITS.md)
# -----------------------------------------------------------------------------
JM = "OGG/jingles_STEEL/"
IA = "Audio/"
CLIPS = {
    # ---- music (never stops)
    "music_day2": dict(src="duck", start=0.0, dur=124 * 60 / 122, peak=0.8, fade_out=0.015, wav=True, stereo=True,
                       use="Day 2 music (loop cut at 124 beats; Pet Biskit syncs to it at 122 BPM)"),
    "music_day3": dict(src="harold", start=0.0, dur=224 * 60 / 120, peak=0.8, fade_out=0.015, wav=True, stereo=True,
                       use="Day 3 music (224 beats at 120 BPM)"),
    "music_day4": dict(src="merry", start=0.126, dur=252 * 60 / 119, peak=0.8, fade_out=0.015, wav=True, stereo=True,
                       use="Day 4 music (starts on beat 1, 252 beats at 119 BPM)"),
    # ---- the computer
    "startup": dict(src="k_jingles", member=JM + "jingles_STEEL02.ogg", peak=0.6, use="PlayPal startup jingle"),
    "shutdown": dict(src="k_jingles", member=JM + "jingles_STEEL01.ogg", peak=0.6, use="Shut down"),
    "amb_computer": dict(src="c_fan", start=1.0, dur=12.0, lowpass=2500, peak=0.45, loop=1.0, use="Computer fan under the desktop and games"),
    "hdd": dict(src="oga_floppy", member="floppy_access6.ogg", peak=0.55, use="Drive grinding on every scene load"),
    "hdd_bad": dict(src="c_hddbad", start=0.0, dur=3.0, peak=0.5, fade_out=0.3, use="Day 3 boot: the drive struggles"),
    "dialup_long": dict(src="c_dialup", start=1.3, dur=20.2, peak=0.6, fade_out=0.15, use="First connection (setup wizard)"),
    "dialup": dict(src="c_dialup", start=2.5, dur=9.6, peak=0.6, fade_out=0.3, use="Reconnecting on Days 2-3"),
    "dialup_force": dict(src="c_dialup", start=17.0, dur=9.0, peak=0.6, fade_in=0.05, fade_out=0.3, use="Forcing the connection on Day 3 (the handshake screech)"),
    "mouse_down": dict(src="k_uisfx", member="mouseclick1.wav", peak=0.5, use="Every mouse press"),
    "mouse_up": dict(src="k_uisfx", member="mouserelease1.wav", peak=0.4, use="Every mouse release"),
    "key": dict(src="c_typing", start=0.0, dur=12.0, pick_onset=3, peak=0.5, use="Every key press, Bahb typing"),
    "type": dict(src="c_typing", start=1.0, dur=1.2, peak=0.4, fade_out=0.1, use="(spare) typing burst"),
    # ---- interface
    "ui_click": dict(src="k_interface", member=IA + "click_001.ogg", peak=0.5, use="Button click"),
    "ui_open": dict(src="k_interface", member=IA + "maximize_006.ogg", peak=0.45, use="Window opens"),
    "ui_close": dict(src="k_interface", member=IA + "minimize_006.ogg", peak=0.45, use="Window closes"),
    "ui_error": dict(src="k_interface", member=IA + "error_006.ogg", peak=0.55, use="Errors, disconnects"),
    "ding": dict(src="k_interface", member=IA + "question_001.ogg", peak=0.55, use="Message boxes"),
    "notify": dict(src="k_interface", member=IA + "pluck_002.ogg", peak=0.55, use="New chat message from Bahb"),
    "msg_pop": dict(src="k_interface", member=IA + "drop_002.ogg", peak=0.5, use="PlayPal sends a message"),
    "correct": dict(src="k_interface", member=IA + "confirmation_001.ogg", peak=0.55, use="Right answer"),
    "wrong": dict(src="k_interface", member=IA + "error_008.ogg", peak=0.5, use="Wrong answer"),
    "miss": dict(src="k_interface", member=IA + "back_002.ogg", peak=0.4, use="Missed beat / wrong toy"),
    "token": dict(src="retro", member="retro_coin_01.ogg", peak=0.45, use="Token earned"),
    "blip_bahb": dict(src="k_interface", member=IA + "tick_002.ogg", peak=0.45, use="Bahb's text voice"),
    "blip_parent": dict(src="k_interface", member=IA + "tick_001.ogg", peak=0.4, speed=0.75, use="Mom and Dad's text voice (flat)"),
    "swipe": dict(src="k_casino", member=IA + "card-slide-1.ogg", auto=True, peak=0.5, use="Card swipes, shelf cover"),
    "clink": dict(src="k_interface", member=IA + "glass_001.ogg", peak=0.4, use="Cutlery at dinner"),
    "amb_clock": dict(src="c_clock", peak=0.5, use="Dining room clock"),
    # ---- minigames
    "pet": dict(src="k_interface", member=IA + "scratch_002.ogg", peak=0.55, use="Petting Biskit"),
    "pet_hard": dict(src="k_interface", member=IA + "scratch_005.ogg", peak=0.8, speed=0.8, use="Petting Biskit too hard (Days 4-5)"),
    "glitch": dict(src="k_interface", member=IA + "glitch_002.ogg", peak=0.35, use="The little 'off' moments at the end of rounds"),
    "amb_bahb_cry": dict(src="c_baby", start=6.0, dur=6.0, speed=0.86, peak=0.6, loop=0.8, use="Bahb crying in the last scene (slowed so it sounds older)"),
    "snd_scream": dict(src="oga_scream", auto=True, speed=1.15, peak=0.98, rms=0.3, fade_out=0.2, use="Bahb screaming as he's dragged out (pitched up)"),
    "snd_nonono": dict(src="oga_nonono", start=0.0, dur=2.6, speed=1.18, peak=0.9, fade_out=0.3, use="Bahb pleading in the last scene (pitched up)"),
    "sniff": dict(src="oga_sniff", start=0.1, dur=0.9, peak=0.5, fade_out=0.1, use="Smell Swipe card appears"),
    "snd_cat": dict(src="sb_cat", auto=True, peak=0.85, use="What's That Sound? (Day 1)"),
    "snd_dog": dict(src="sb_dog", start=0.15, dur=1.3, auto=True, peak=0.85, fade_out=0.15, use="What's That Sound? (Day 1)"),
    "snd_duck": dict(src="c_duck", start=0.9, dur=1.8, peak=0.8, fade_out=0.15, use="What's That Sound? (Day 1)"),
    "snd_bell": dict(src="c_bell", peak=0.7, use="What's That Sound? (Day 1)"),
    "snd_drum": dict(src="c_drum", auto=True, dur=1.6, peak=0.8, fade_out=0.3, use="What's That Sound? (Day 1)"),
    "snd_trumpet": dict(src="c_trumpet", start=0.0, dur=2.2, peak=0.7, fade_out=0.3, use="(spare) trumpet"),
    "snd_laugh": dict(src="c_laugh", auto=True, dur=3.0, peak=0.8, fade_out=0.4, use="What's That Sound? (Days 1-2)"),
    "snd_dog_sad": dict(src="oga_dogs", member="Dog/Sad Dog.wav", start=0.0, dur=2.6, peak=0.75, fade_out=0.3, use="Day 2-3 sound game, Biskit whimpering when petted"),
    "snd_door": dict(src="c_door", auto=True, peak=0.8, use="Day 2 sound game, the final scene"),
    "snd_cat_hiss": dict(src="c_cathiss", start=0.8, dur=1.5, peak=0.75, fade_out=0.2, use="Day 2 sound game"),
    "snd_glass": dict(src="c_glass", auto=True, peak=0.75, use="Day 2 sound game"),
    "snd_cry": dict(src="c_baby", start=6.6, dur=3.2, peak=0.75, fade_in=0.05, fade_out=0.4, use="Day 2 sound game"),
    "snd_crash": dict(src="sb_crash", peak=0.9, rms=0.3, mix=[dict(src="c_glass", auto=True, at=1.35, gain=0.55)],
                      use="Day 5 sound game (brakes + crash, with breaking glass layered in)"),
    "snd_cry_woman": dict(src="c_woman", start=4.2, dur=3.4, peak=0.75, fade_in=0.05, fade_out=0.4, use="Day 3 sound game"),
    "snd_yell": dict(src="oga_answer", peak=0.8, use="Day 3 sound game"),
    "snd_pain": dict(src="oga_groans", start=0.4, dur=1.5, peak=0.75, fade_out=0.25, use="Day 3 sound game"),
    "snd_heartbeat": dict(src="sb_heart", start=0.0, dur=4.2, highpass=40, peak=0.95, rms=0.35, fade_out=0.4, use="Day 5 sound game"),
    "snd_vomit": dict(src="sb_vomit", start=3.0, dur=3.6, peak=0.95, rms=0.25, fade_out=0.4, use="Day 5: Bahb throws up after Find the Candy"),
    "snd_flies": dict(src="oga_bee", start=0.0, dur=1.6, speed=1.6, lowpass=5000, peak=0.35, fade_in=0.1, fade_out=0.3,
                      use="Rotten cards in Smell Swipe (a bee, sped up into a fly)"),
    "snd_gas": dict(src="oga_gas", peak=0.5, fade_out=0.2, use="Gas can card in Smell Swipe"),
}


# =============================================================================
def ffmpeg():
    exe = os.environ.get("FFMPEG") or shutil.which("ffmpeg")
    if not exe:
        for p in glob.glob(os.path.expandvars(r"%LOCALAPPDATA%/Microsoft/WinGet/Packages/Gyan.FFmpeg*/ffmpeg-*/bin/ffmpeg.exe")):
            exe = p
    if not exe:
        sys.exit("ffmpeg not found (install it, or set FFMPEG=/path/to/ffmpeg)")
    return exe


FF = None


def fetch(url):
    for attempt in range(8):
        time.sleep(1.0)
        try:
            req = urllib.request.Request(url, headers={"User-Agent": UA})
            with urllib.request.urlopen(req, timeout=90) as r:
                return r.read()
        except urllib.error.HTTPError as e:
            if e.code != 429:
                raise
            wait = int(e.headers.get("Retry-After") or 15 * (attempt + 1))
            print("    (rate limited, waiting %ds)" % wait, flush=True)
            time.sleep(wait)
    raise RuntimeError("could not download " + url)


def save_bytes(fn, data):
    """Write only complete downloads (an interrupted run must not leave an empty 'cached' file)."""
    if not data:
        raise RuntimeError("empty download: " + fn)
    with open(fn + ".part", "wb") as f:
        f.write(data)
    os.replace(fn + ".part", fn)


def commons_info(title):
    q = urllib.parse.urlencode({"action": "query", "format": "json", "prop": "imageinfo", "iiprop": "url",
                                "titles": "File:" + title})
    d = json.loads(fetch("https://commons.wikimedia.org/w/api.php?" + q))
    page = next(iter(d["query"]["pages"].values()))
    ii = page["imageinfo"][0]
    return ii["url"], ii["descriptionurl"]


def source_file(key, member=None):
    """Path of the cached source (downloading / unpacking it if needed)."""
    s = SOURCES[key]
    os.makedirs(CACHE, exist_ok=True)
    if "commons" in s:
        fn = os.path.join(CACHE, s["commons"].replace(" ", "_"))
        if not os.path.exists(fn):
            url, page = commons_info(s["commons"])
            print("  download", s["commons"], flush=True)
            save_bytes(fn, fetch(url))
        return fn
    url = s["url"]
    fn = os.path.join(CACHE, s.get("file") or urllib.parse.unquote(url.split("/")[-1]).replace(" ", "_"))
    if not os.path.exists(fn):
        print("  download", url, flush=True)
        save_bytes(fn, fetch(url))
    if member is None:
        return fn
    xdir = fn + ".x"
    if not os.path.isdir(xdir):
        if fn.endswith(".zip"):
            zipfile.ZipFile(fn).extractall(xdir)
        elif fn.endswith(".7z"):
            import py7zr
            py7zr.SevenZipFile(fn).extractall(xdir)
    hits = [p for p in glob.glob(os.path.join(xdir, "**", "*"), recursive=True)
            if p.replace("\\", "/").endswith(member)]
    if not hits:
        raise FileNotFoundError(member + " in " + fn)
    return hits[0]


def decode(path, channels=1, lowpass=None, highpass=None, speed=None):
    af = []
    if highpass:
        af.append("highpass=f=%d" % highpass)
    if lowpass:
        af.append("lowpass=f=%d" % lowpass)
    if speed:
        af.append("asetrate=%d,aresample=%d" % (int(SR * speed), SR))
    cmd = [FF, "-v", "error", "-i", path, "-ac", str(channels), "-ar", str(SR)]
    if af:
        cmd += ["-af", ",".join(af)]
    cmd += ["-f", "f32le", "-"]
    x = np.frombuffer(subprocess.run(cmd, capture_output=True, check=True).stdout, dtype=np.float32).copy()
    return x.reshape(-1, channels)


def first_onset(x, thresh=0.06):
    a = np.abs(x).max(axis=1)
    pk = a.max() or 1
    i = np.argmax(a > pk * thresh)
    return max(0, i - int(0.004 * SR))


def onsets(x, n):
    """Start sample of the n-th distinct transient (for slicing single key presses)."""
    a = np.abs(x).max(axis=1)
    env = np.convolve(a, np.ones(64) / 64, mode="same")
    pk = env.max()
    out, last = [], -SR
    for i in range(1, len(env)):
        if env[i] > pk * 0.25 >= env[i - 1] and i - last > int(0.08 * SR):
            out.append(i)
            last = i
    return out


def fades(x, fin, fout):
    if fin:
        k = min(len(x), int(fin * SR))
        x[:k] *= np.linspace(0, 1, k)[:, None]
    if fout:
        k = min(len(x), int(fout * SR))
        x[-k:] *= np.linspace(1, 0, k)[:, None]
    return x


def render(spec):
    ch = 2 if spec.get("stereo") else 1
    x = decode(source_file(spec["src"], spec.get("member")), ch, spec.get("lowpass"), spec.get("highpass"), spec.get("speed"))
    if "pick_onset" in spec:
        on = onsets(x, spec["pick_onset"])
        i = on[min(spec["pick_onset"], len(on) - 1)]
        x = x[max(0, i - int(0.003 * SR)): i + int(0.09 * SR)]
        x = fades(x, 0.002, 0.04)
    else:
        start = int(spec.get("start", 0) * SR)
        if spec.get("auto"):
            start += first_onset(x[start:])
        end = len(x) if "dur" not in spec else start + int(spec["dur"] * SR)
        x = x[start:end]
        x = fades(x, spec.get("fade_in", 0.003 if spec.get("auto") else 0), spec.get("fade_out", 0))
    for m in spec.get("mix", []):
        y = decode(source_file(m["src"], m.get("member")), ch)
        if m.get("auto"):
            y = y[first_onset(y):]
        at = int(m.get("at", 0) * SR)
        if len(x) < at + len(y):
            x = np.vstack([x, np.zeros((at + len(y) - len(x), ch), np.float32)])
        peak_y = np.abs(y).max() or 1
        x[at:at + len(y)] += y / peak_y * np.abs(x).max() * m.get("gain", 1)
    if spec.get("loop"):
        k = int(spec["loop"] * SR)
        head, body = x[:k], x[k:]
        body[-k:] = body[-k:] * np.linspace(1, 0, k)[:, None] + head * np.linspace(0, 1, k)[:, None]
        x = body
    if spec.get("rms"):
        # loudness, not peak: push it up to a target RMS and soft-limit the peaks (heartbeat, crash)
        rms = np.sqrt(np.mean(x ** 2)) or 1
        x = np.tanh(x / rms * spec["rms"] * 1.4) / 1.4
    peak = np.abs(x).max() or 1
    return (x / peak * spec.get("peak", 0.8)).astype(np.float32)


def write(name, x, wav):
    ext = ".wav" if wav else ".ogg"
    # remove any older version with another extension (Resources.Load would pick one at random)
    for old in glob.glob(os.path.join(OUT, name + ".*")):
        if not old.endswith(".meta") and not old.endswith(ext):
            os.remove(old)
            if os.path.exists(old + ".meta"):
                os.remove(old + ".meta")
    out = os.path.join(OUT, name + ext)
    ch = x.shape[1]
    cmd = [FF, "-v", "error", "-y", "-f", "f32le", "-ar", str(SR), "-ac", str(ch), "-i", "-"]
    cmd += (["-c:a", "pcm_s16le"] if wav else ["-c:a", "libvorbis", "-q:a", "6"]) + [out]
    subprocess.run(cmd, input=x.tobytes(), check=True)
    print("  %-14s %5.2fs  %s" % (name, len(x) / SR, os.path.basename(out)), flush=True)


def credits():
    used = {}
    for name, c in CLIPS.items():
        used.setdefault(c["src"], []).append(name)
        for m in c.get("mix", []):
            used.setdefault(m["src"], []).append(name + " (layer)")
    rows = ["| Clip(s) | Source | Author | License | How it's used |", "|---|---|---|---|---|"]
    for key, names in used.items():
        s = SOURCES[key]
        if "commons" in s:
            title = s["commons"]
            link = "https://commons.wikimedia.org/wiki/File:" + urllib.parse.quote(title.replace(" ", "_"))
        else:
            title, link = s["title"], s["page"]
        how = "; ".join(sorted({CLIPS[n.split(" ")[0]]["use"] for n in names}))
        rows.append("| %s | [%s](%s) | %s | %s | Cut/normalized by Tools/get_audio.py. %s |" % (
            ", ".join("`%s`" % n for n in names), title, link, s["author"], s["license"], how))
    table = "\n".join(rows)
    path = os.path.join(ROOT, "CREDITS.md")
    text = open(path, encoding="utf-8").read()
    a, b = "<!-- audio:begin -->", "<!-- audio:end -->"
    if a in text and b in text:
        text = text[:text.index(a) + len(a)] + "\n" + table + "\n" + text[text.index(b):]
        open(path, "w", encoding="utf-8", newline="\n").write(text)
        print("CREDITS.md audio table updated (%d sources)" % len(used))
    else:
        print("(CREDITS.md has no audio markers; table not written)")


def main():
    global FF
    FF = ffmpeg()
    os.makedirs(OUT, exist_ok=True)
    only = set(sys.argv[1:])
    failed = []
    for name, spec in CLIPS.items():
        if only and name not in only:
            continue
        try:
            write(name, render(spec), spec.get("wav", False))
        except Exception as e:      # keep going; report at the end
            failed.append(name)
            print("  !! %s: %s" % (name, e))
    if not only:
        credits()
    if failed:
        print("FAILED:", ", ".join(failed))
        sys.exit(1)


if __name__ == "__main__":
    main()
