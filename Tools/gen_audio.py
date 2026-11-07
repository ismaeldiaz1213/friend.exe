"""
friend.exe -- the game's ORIGINAL music (synthesized from scratch with numpy).

Only the music comes from here now. All sound effects are real recordings built by
Tools/get_audio.py (the old synthesized SFX functions are kept below for reference,
but main() no longer writes them, so they can't overwrite the real ones).

Usage:  python Tools/gen_audio.py      writes music_theme, music_title, music_day5

Tracks (Assets/Resources/Audio/*.wav)
  music_theme   Day 1. 120 BPM toy-keyboard loop. The rhythm game syncs to it,
                so keep it at 120 BPM / beat 1 at t = 0.
  music_title   The same tune on a music box, with a little tape wobble.
  music_day5    Day 5: the Day 1 theme again, but wrong: slowed to 96 BPM, a warbling tape, crunchy and
                a little hissy. Same tempo and length, so it still loops and still
                lines up with the rhythm game.
  (Days 2-4 are Kevin MacLeod tracks, see get_audio.py.)
"""
import math
import os
import random
import wave

import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = os.path.join(ROOT, "Assets", "Resources", "Audio")
os.makedirs(OUT_DIR, exist_ok=True)
SR = 32000
rng = np.random.default_rng(7)


def save(name, x, peak=0.85):
    x = np.asarray(x, dtype=np.float64)
    m = np.max(np.abs(x)) or 1.0
    x = x / m * peak
    data = (np.clip(x, -1, 1) * 32767).astype("<i2")
    with wave.open(os.path.join(OUT_DIR, name + ".wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())
    print("  audio:", name, f"{len(x) / SR:.2f}s")


def t_axis(dur):
    return np.arange(int(dur * SR)) / SR


def midi(n):
    return 440.0 * 2 ** ((n - 69) / 12)


def env_adsr(n, a=0.005, d=0.08, s=0.6, r=0.05):
    e = np.ones(n) * s
    na, nd, nr = int(a * SR), int(d * SR), int(r * SR)
    na = max(1, min(na, n)); e[:na] = np.linspace(0, 1, na)
    nd = max(1, min(nd, n - na)); e[na:na + nd] = np.linspace(1, s, nd)
    nr = max(1, min(nr, n)); e[-nr:] *= np.linspace(1, 0, nr)
    return e


def osc(kind, freq, dur, duty=0.5, phase0=0.0):
    t = t_axis(dur)
    f = np.broadcast_to(freq, t.shape) if np.ndim(freq) else np.full(t.shape, freq)
    ph = (np.cumsum(f) / SR + phase0) % 1.0
    if kind == "sine":
        return np.sin(2 * np.pi * ph)
    if kind == "square":
        return np.where(ph < duty, 1.0, -1.0)
    if kind == "tri":
        return 4 * np.abs(ph - 0.5) - 1
    if kind == "saw":
        return 2 * ph - 1
    raise ValueError(kind)


def smooth(x, k=3):
    if k <= 1:
        return x
    return np.convolve(x, np.ones(k) / k, mode="same")


def noise(dur):
    return rng.uniform(-1, 1, int(dur * SR))


def lowpass(x, cutoff):
    """One-pole lowpass (cutoff may be an array)."""
    y = np.zeros_like(x)
    c = np.broadcast_to(cutoff, x.shape)
    a = 1 - np.exp(-2 * np.pi * c / SR)
    acc = 0.0
    for i in range(len(x)):
        acc += a[i] * (x[i] - acc)
        y[i] = acc
    return y


def highpass(x, cutoff):
    return x - lowpass(x, cutoff)


def bandpass_formants(src, formants, bw=(90, 110, 160)):
    """
    Time-varying formant filter. formants: array (n_samples, 3) of F1..F3 in Hz.
    Biquad bandpass per formant, coefficients updated every 32 samples.
    """
    out = np.zeros_like(src)
    for k in range(formants.shape[1]):
        y1 = y2 = x1 = x2 = 0.0
        gain = [1.0, 0.6, 0.3][k]
        b0 = b2 = a1 = a2 = 0.0
        for i in range(len(src)):
            if i % 32 == 0:
                f = formants[i, k]
                w0 = 2 * np.pi * f / SR
                q = f / bw[k]
                al = math.sin(w0) / (2 * q)
                a0 = 1 + al
                b0 = al / a0
                b2 = -al / a0
                a1 = -2 * math.cos(w0) / a0
                a2 = (1 - al) / a0
            x0 = src[i]
            y0 = b0 * x0 + b2 * x2 - a1 * y1 - a2 * y2
            x2, x1 = x1, x0
            y2, y1 = y1, y0
            out[i] += gain * y0
    return out


def interp_track(points, n):
    """points: list of (time_fraction, value) -> array of length n."""
    xs = [p[0] for p in points]
    ys = [p[1] for p in points]
    return np.interp(np.linspace(0, 1, n), xs, ys)


def voice(dur, pitch_pts, formant_pts, breath=0.05, vib=0.0, buzz="saw"):
    """Formant-synth a creature/voice sound."""
    n = int(dur * SR)
    f0 = interp_track(pitch_pts, n)
    if vib:
        f0 = f0 * (1 + vib * np.sin(2 * np.pi * 6 * t_axis(dur)))
    src = osc(buzz, f0, dur) + breath * noise(dur)
    F = np.stack([interp_track([(p[0], p[1][k]) for p in formant_pts], n) for k in range(3)], axis=1)
    return bandpass_formants(src, F)


def place(buf, x, at):
    i = int(at * SR)
    j = min(len(buf), i + len(x))
    buf[i:j] += x[:j - i]


# =============================================================================
# MUSIC
# =============================================================================
# melody: list of bars, each bar list of (midi or None, beats)
C4, D4, E4, F4, G4, A4, B4 = 60, 62, 64, 65, 67, 69, 71
C5, D5, E5, F5, G5, A5, B5 = 72, 74, 76, 77, 79, 81, 83
C6, D6 = 84, 86
MELODY = [
    [(E5, .5), (G5, .5), (E5, .5), (C5, .5), (D5, 1), (E5, 1)],
    [(C5, .5), (E5, .5), (A5, 1), (G5, 1), (E5, 1)],
    [(F5, .5), (F5, .5), (A5, .5), (F5, .5), (E5, 1), (D5, 1)],
    [(D5, .5), (E5, .5), (F5, .5), (G5, .5), (B4, 1), (G4, 1)],
    [(E5, .5), (G5, .5), (E5, .5), (C5, .5), (D5, 1), (E5, 1)],
    [(C5, .5), (E5, .5), (A5, 1), (B5, 1), (C6, 1)],
    [(A5, .5), (G5, .5), (F5, 1), (D5, 1), (B4, 1)],
    [(C5, 1), (E5, .5), (G5, .5), (C6, 1), (None, 1)],
    [(A5, 1.5), (G5, .5), (F5, 1), (A5, 1)],
    [(G5, 1.5), (F5, .5), (D5, 1), (B4, 1)],
    [(E5, 1), (G5, 1), (B5, 1), (G5, 1)],
    [(A5, 1.5), (G5, .5), (E5, 1), (C5, 1)],
    [(F5, .5), (A5, .5), (C6, .5), (A5, .5), (F5, 1), (A5, 1)],
    [(G5, .5), (B5, .5), (D6, .5), (B5, .5), (G5, 1), (F5, 1)],
    [(F5, 1), (E5, 1), (D5, 1), (B4, 1)],
    [(C5, 1), (G4, .5), (C5, .5), (E5, .5), (G5, .5), (C6, 1)],
]
# chords per bar: list of (root midi, quality, beats)
MAJ, MIN = (0, 4, 7), (0, 3, 7)
CHORDS = [
    [(48, MAJ, 4)], [(45, MIN, 4)], [(41, MAJ, 4)], [(43, MAJ, 4)],
    [(48, MAJ, 4)], [(45, MIN, 4)], [(41, MAJ, 2), (43, MAJ, 2)], [(48, MAJ, 4)],
    [(41, MAJ, 4)], [(43, MAJ, 4)], [(40, MIN, 4)], [(45, MIN, 4)],
    [(41, MAJ, 4)], [(43, MAJ, 4)], [(38, MIN, 2), (43, MAJ, 2)], [(48, MAJ, 4)],
]


def kick():
    d = 0.18
    t = t_axis(d)
    f = 50 + 110 * np.exp(-t * 30)
    return osc("sine", f, d) * np.exp(-t * 18)


def clap():
    d = 0.14
    t = t_axis(d)
    return highpass(noise(d), 900) * np.exp(-t * 30) * 0.7


def hat():
    d = 0.04
    t = t_axis(d)
    return highpass(noise(d), 5000) * np.exp(-t * 90) * 0.35


def toy_note(n, dur):
    """Toy keyboard lead: 25% pulse + soft octave sine, tiny vibrato after attack."""
    f = midi(n)
    t = t_axis(dur)
    vib = 1 + 0.004 * np.sin(2 * np.pi * 5.5 * t) * np.clip(t * 4, 0, 1)
    x = 0.55 * osc("square", f * vib, dur, duty=0.25) + 0.35 * osc("sine", 2 * f * vib, dur)
    return smooth(x, 3) * env_adsr(len(t), 0.004, 0.12, 0.55, 0.04)


def glock(n, dur):
    f = midi(n + 12)
    t = t_axis(dur)
    x = osc("sine", f, dur) + 0.3 * osc("sine", f * 2.76, dur) * np.exp(-t * 12)
    return x * np.exp(-t * 5)


def music_box(n, dur, detune=0.0):
    f = midi(n + 12) * (1 + detune)
    d = max(dur, 1.6)
    t = t_axis(d)
    x = osc("sine", f, d) + 0.25 * osc("sine", f * 3.01, d) * np.exp(-t * 8) + 0.12 * osc("sine", f * 5.4, d) * np.exp(-t * 14)
    return x * np.exp(-t * 2.6) * env_adsr(len(t), 0.002, 0.01, 1.0, 0.05)


def build_theme():
    bpm = 120
    beat = 60 / bpm
    bars = len(MELODY)
    total = bars * 4 * beat
    out = np.zeros(int(total * SR) + SR)  # one extra second for tails (wrapped below)
    # melody + glock doubling on the first note of each bar
    pos = 0.0
    for bar in MELODY:
        first = True
        for n, b in bar:
            if n is not None:
                place(out, 0.42 * toy_note(n, b * beat * 0.92), pos)
                if first:
                    place(out, 0.18 * glock(n, 1.0), pos)
            first = False
            pos += b * beat
    # bass (bouncy root/fifth) + oom-pah chord stabs
    pos = 0.0
    for bar in CHORDS:
        for root, q, b in bar:
            for k in range(int(b)):
                bn = root - 12 + (7 if k % 2 else 0)
                place(out, 0.5 * osc("tri", midi(bn), beat * 0.8) * env_adsr(int(beat * 0.8 * SR), 0.003, 0.1, 0.6, 0.05), pos + k * beat)
                stab = sum(osc("square", midi(root + 12 + iv), beat * 0.25, duty=0.5) for iv in q)
                place(out, 0.07 * smooth(stab, 5) * env_adsr(int(beat * 0.25 * SR), 0.002, 0.05, 0.3, 0.03), pos + k * beat + beat * 0.5)
            pos += b * beat
    # drums
    for i in range(bars * 4):
        tb = i * beat
        if i % 2 == 0:
            place(out, 0.8 * kick(), tb)
        else:
            place(out, 0.45 * clap(), tb)
        place(out, hat(), tb + beat * 0.5)
        if i % 16 == 15:
            place(out, 0.6 * hat(), tb + beat * 0.75)
    # wrap tail around for seamless loop
    n = int(total * SR)
    tail = out[n:]
    out = out[:n]
    out[:len(tail)] += tail
    return out


def build_title():
    bpm = 84
    beat = 60 / bpm
    order = MELODY[8:16] + MELODY[0:8]
    total = len(order) * 4 * beat
    out = np.zeros(int(total * SR) + 3 * SR)
    r = random.Random(4)
    pos = 0.0
    for bi, bar in enumerate(order):
        for n, b in bar:
            if n is not None:
                # a couple of teeth on the comb are slightly out of tune
                det = 0.012 if (n % 12 == 11 and bi % 3 == 1) else r.uniform(-0.002, 0.002)
                place(out, 0.4 * music_box(n, b * beat, det), pos)
            pos += b * beat
    pos = 0.0
    for bar in CHORDS[8:16] + CHORDS[0:8]:
        for root, q, b in bar:
            place(out, 0.22 * music_box(root, 1.0), pos)
            place(out, 0.12 * music_box(root + q[2], 1.0), pos + beat)
            pos += b * beat
    n = int(total * SR)
    tail = out[n:]
    out = out[:n]
    out[:len(tail)] += tail
    # tape wobble: resample with slow sinusoidal speed variation
    t = np.arange(n)
    wob = t + 0.0022 * SR * np.sin(2 * np.pi * t / (SR * 3.7)) + 0.0009 * SR * np.sin(2 * np.pi * t / (SR * 0.61))
    out = np.interp(wob % n, t, out)
    return out


# =============================================================================
# SFX
# =============================================================================
def sfx():
    # UI ---------------------------------------------------------------------
    d = 0.03
    save("ui_click", highpass(noise(d), 2000) * np.exp(-t_axis(d) * 200) + 0.4 * osc("sine", 1800, d) * np.exp(-t_axis(d) * 150))
    a = np.concatenate([osc("square", midi(76), 0.05), osc("square", midi(83), 0.08)])
    save("ui_open", smooth(a, 4) * env_adsr(len(a), 0.002, 0.03, 0.7, 0.03), 0.5)
    a = sum(osc("sine", midi(n), 0.35) for n in (57, 60)) * np.exp(-t_axis(0.35) * 6)
    save("ui_error", a, 0.6)
    t = t_axis(0.6)
    a = (osc("sine", midi(84), 0.6) + 0.6 * osc("sine", midi(88), 0.6) + 0.2 * osc("sine", midi(84) * 2.76, 0.6) * np.exp(-t * 10)) * np.exp(-t * 6)
    save("correct", a, 0.6)
    a = smooth(osc("square", np.linspace(220, 140, int(0.25 * SR)), 0.25, 0.4), 6) * env_adsr(int(0.25 * SR), 0.003, 0.05, 0.6, 0.05)
    save("wrong", a, 0.45)
    a = np.concatenate([smooth(osc("square", midi(n), 0.06), 3) for n in (83, 88, 95)])
    save("token", a * env_adsr(len(a), 0.002, 0.05, 0.7, 0.05), 0.45)
    pop = osc("sine", np.linspace(500, 1200, int(0.07 * SR)), 0.07) * np.exp(-t_axis(0.07) * 40)
    save("msg_pop", pop, 0.5)
    k = highpass(noise(0.025), 3000) * np.exp(-t_axis(0.025) * 260) + 0.3 * osc("sine", 300, 0.025) * np.exp(-t_axis(0.025) * 200)
    save("type", k, 0.4)
    save("blip_bahb", smooth(osc("square", 620, 0.05, 0.5), 4) * env_adsr(int(0.05 * SR), 0.002, 0.02, 0.6, 0.02), 0.35)
    save("blip_parent", osc("tri", 196, 0.06) * env_adsr(int(0.06 * SR), 0.004, 0.02, 0.8, 0.02), 0.35)

    # startup jingle ---------------------------------------------------------
    out = np.zeros(int(3.2 * SR))
    for i, n in enumerate((60, 64, 67, 72, 76)):
        place(out, 0.4 * music_box(n - 12, 0.5), i * 0.14)
    pad = sum(osc("sine", midi(n), 2.6) for n in (60, 64, 67, 71))
    pad *= np.clip(t_axis(2.6) * 1.5, 0, 1) * np.exp(-t_axis(2.6) * 1.4)
    place(out, 0.18 * pad, 0.6)
    save("startup", out)

    # shutdown ---------------------------------------------------------------
    out = np.zeros(int(2.2 * SR))
    for i, n in enumerate((72, 67, 64, 60)):
        place(out, 0.4 * music_box(n - 12, 0.6), i * 0.22)
    save("shutdown", out)

    # dial-up-ish connect ----------------------------------------------------
    out = np.zeros(int(3.0 * SR))
    dtmf = {"5": (770, 1336), "5b": (770, 1336), "2": (697, 1336), "8": (852, 1336), "0": (941, 1336)}
    for i, key in enumerate(("5", "2", "8", "0", "5b")):
        f1, f2 = dtmf[key]
        place(out, 0.3 * (osc("sine", f1, 0.09) + osc("sine", f2, 0.09)), 0.05 + i * 0.13)
    place(out, 0.3 * osc("sine", 2100, 0.5) * env_adsr(int(0.5 * SR), 0.01, 0.01, 1, 0.05), 0.8)
    t = t_axis(1.4)
    screech = (osc("sine", 1200 + 900 * np.sin(2 * np.pi * 7 * t), 1.4) * 0.3 +
               osc("square", 1650, 1.4, 0.5) * 0.08 + highpass(noise(1.4), 3000) * 0.15 * (np.sin(2 * np.pi * 11 * t) > 0))
    place(out, screech * env_adsr(len(t), 0.02, 0.05, 1, 0.2), 1.4)
    save("dialup", out, 0.6)

    # gameplay ---------------------------------------------------------------
    t = t_axis(0.12)
    save("pet", 0.6 * osc("sine", np.linspace(420, 300, len(t)), 0.12) * np.exp(-t * 20) + 0.2 * lowpass(noise(0.12), 1500) * np.exp(-t * 25), 0.55)
    save("miss", lowpass(noise(0.12), 400) * np.exp(-t * 30), 0.4)
    t = t_axis(0.3)
    sw = noise(0.3)
    sw = lowpass(sw, np.linspace(800, 4500, len(t))) * np.sin(np.pi * t / 0.3)
    save("swipe", sw, 0.5)
    out = np.zeros(int(0.7 * SR))
    for st in (0.0, 0.3):
        s = lowpass(highpass(noise(0.18), 1200), 4000) * np.sin(np.pi * t_axis(0.18) / 0.18) ** 2
        place(out, s, st)
    save("sniff", out, 0.5)
    t = t_axis(0.5)
    save("clink", (osc("sine", 2630, 0.5) + 0.5 * osc("sine", 3910, 0.5) + 0.3 * osc("sine", 5210, 0.5)) * np.exp(-t * 14), 0.35)
    # clock tick-tock (2 s loop)
    out = np.zeros(2 * SR)
    for st, f in ((0.0, 2400), (1.0, 1900)):
        place(out, highpass(noise(0.02), f) * np.exp(-t_axis(0.02) * 300) + 0.3 * osc("sine", f / 2, 0.02) * np.exp(-t_axis(0.02) * 200), st)
    save("amb_clock", out, 0.5)

    # sound-game sounds ------------------------------------------------------
    print("  (formant voices -- takes a few seconds)")
    m = voice(0.8, [(0, 560), (0.3, 760), (0.7, 640), (1, 470)],
              [(0, (300, 1500, 2600)), (0.15, (330, 2300, 3000)), (0.45, (850, 1400, 2700)), (0.85, (450, 850, 2400)), (1, (380, 750, 2300))],
              breath=0.08, vib=0.02)
    m *= env_adsr(len(m), 0.05, 0.1, 0.9, 0.2)
    save("snd_cat", m)

    out = np.zeros(int(0.9 * SR))
    for st in (0.0, 0.32):
        b = voice(0.2, [(0, 480), (0.4, 380), (1, 300)], [(0, (650, 1100, 2400)), (1, (550, 950, 2300))], breath=0.5, buzz="saw")
        b *= env_adsr(len(b), 0.004, 0.05, 0.6, 0.06)
        place(out, b, st)
    save("snd_dog", out)

    t = t_axis(2.2)
    bell = sum(a * osc("sine", 660 * r, 2.2) * np.exp(-t * dcy) for r, a, dcy in ((1, 1, 1.6), (2.4, 0.5, 2.5), (3.0, 0.35, 3.2), (4.5, 0.25, 5), (5.4, 0.15, 7)))
    save("snd_bell", bell)

    out = np.zeros(int(1.6 * SR))
    def tom(f0, f1, dur=0.25):
        tt = t_axis(dur)
        return osc("sine", f1 + (f0 - f1) * np.exp(-tt * 18), dur) * np.exp(-tt * 10) + 0.2 * lowpass(noise(dur), 2000) * np.exp(-tt * 40)
    for i in range(6):
        place(out, 0.4 * tom(260, 180, 0.1), i * 0.06)
    place(out, tom(200, 120), 0.45)
    place(out, tom(150, 80), 0.7)
    tt = t_axis(0.8)
    place(out, 0.4 * highpass(noise(0.8), 6000) * np.exp(-tt * 5), 0.95)
    place(out, 0.8 * kick(), 0.95)
    save("snd_drum", out)

    out = np.zeros(int(0.9 * SR))
    for st in (0.0, 0.36):
        q = voice(0.26, [(0, 330), (0.3, 300), (1, 230)], [(0, (450, 1700, 2600)), (0.3, (700, 1300, 2500)), (1, (600, 1150, 2400))], breath=0.15, buzz="square")
        q *= env_adsr(len(q), 0.01, 0.04, 0.8, 0.05)
        place(out, q, st)
    save("snd_duck", out)

    out = np.zeros(int(1.6 * SR))
    for i, (n, d) in enumerate(((67, 0.14), (72, 0.14), (76, 0.14), (79, 0.9))):
        tt = t_axis(d)
        f = midi(n) * (1 + (0.006 * np.sin(2 * np.pi * 5.5 * tt) * np.clip(tt * 3 - 0.6, 0, 1)))
        tone = osc("saw", f, d)
        bright = lowpass(tone, np.clip(800 + 6000 * tt * 6, 800, 4000))
        place(out, bright * env_adsr(len(tt), 0.02, 0.08, 0.8, 0.08), [0, 0.16, 0.32, 0.48][i])
    save("snd_trumpet", out)

    out = np.zeros(int(1.3 * SR))
    for i in range(5):
        p0 = 330 - i * 14
        h = voice(0.15, [(0, p0), (1, p0 * 0.9)], [(0, (500, 1600, 2700)), (0.25, (850, 1350, 2600)), (1, (800, 1250, 2500))], breath=0.6)
        h *= np.sin(np.pi * t_axis(0.15) / 0.15) ** 0.7
        place(out, h, i * 0.21)
    save("snd_laugh", out)


def computer_sfx():
    """Physical-computer sounds: mouse, keyboard, fan/HDD ambience, window chimes."""
    # mouse button down / up (plastic micro-switch)
    def click(f_body, dur, hp, decay):
        t = t_axis(dur)
        return highpass(noise(dur), hp) * np.exp(-t * decay) + 0.5 * osc("sine", f_body, dur) * np.exp(-t * decay * 1.5)
    save("mouse_down", click(1400, 0.035, 2500, 260), 0.55)
    save("mouse_up", click(2100, 0.025, 4000, 340), 0.35)

    # keyboard clack: thock + rattle
    t = t_axis(0.07)
    k = (0.7 * osc("sine", 180, 0.07) * np.exp(-t * 70) + lowpass(highpass(noise(0.07), 1500), 6000) * np.exp(-t * 110))
    save("key", k, 0.5)

    # computer ambience: fan whoosh + mains hum + random hard-drive ticks, 8 s seamless loop
    dur, xf = 8.0, 0.5
    n = int(dur * SR)
    m = int(xf * SR)
    base = lowpass(noise(dur + xf), 350) * 1.2 + 0.25 * lowpass(noise(dur + xf), 2500)
    tt = t_axis(dur + xf)
    base += 0.05 * osc("sine", 120, dur + xf) + 0.03 * osc("sine", 240, dur + xf)
    r = random.Random(11)
    for _ in range(14):
        at = r.uniform(0.2, dur - 0.3)
        for j in range(r.randint(2, 6)):
            c = highpass(noise(0.012), 1800) * np.exp(-t_axis(0.012) * 400)
            place(base, 0.5 * c, at + j * r.uniform(0.02, 0.06))
    loop = base[:n].copy()
    fade = np.linspace(0, 1, m)
    loop[:m] = loop[:m] * fade + base[n:n + m] * (1 - fade)
    save("amb_computer", loop, 0.35)

    # hard drive grinding (scene loads)
    out = np.zeros(int(1.3 * SR))
    whir = osc("sine", 5400, 1.3) * 0.04 + lowpass(noise(1.3), 900) * 0.3
    out += whir * np.sin(np.pi * t_axis(1.3) / 1.3)
    tpos = 0.05
    while tpos < 1.2:
        c = highpass(noise(0.01), 1500) * np.exp(-t_axis(0.01) * 500)
        place(out, 0.8 * c, tpos)
        tpos += r.uniform(0.012, 0.07)
    save("hdd", out, 0.5)

    # window close (descending blip) and message-box ding
    a = np.concatenate([osc("square", midi(83), 0.05), osc("square", midi(76), 0.08)])
    save("ui_close", smooth(a, 4) * env_adsr(len(a), 0.002, 0.03, 0.7, 0.03), 0.45)
    t = t_axis(0.9)
    ding = (osc("sine", 1318, 0.9) + 0.35 * osc("sine", 1318 * 2.0, 0.9) * np.exp(-t * 6) + 0.2 * osc("sine", 1318 * 2.9, 0.9) * np.exp(-t * 9)) * np.exp(-t * 4.5)
    save("ding", ding, 0.5)
    # chat notification: two quick rising notes
    a = np.concatenate([osc("sine", midi(88), 0.06) * np.exp(-t_axis(0.06) * 20), osc("sine", midi(93), 0.12) * np.exp(-t_axis(0.12) * 14)])
    save("notify", a, 0.45)


def dialup_long():
    """~15 s modem connection: dial tone, dialing, ringing, answer, handshake, screech, hiss."""
    r = random.Random(95)
    total = 15.0
    out = np.zeros(int(total * SR))

    def tone(freqs, dur, amp=0.3):
        x = sum(osc("sine", f, dur) for f in freqs) / len(freqs)
        return amp * x * env_adsr(int(dur * SR), 0.005, 0.01, 1.0, 0.01)

    # 0.0 - 1.4  off-hook dial tone
    place(out, tone((350, 440), 1.4, 0.35), 0.0)
    # 1.6 - 3.0  DTMF dialing (7 digits)
    keys = {"1": (697, 1209), "5": (770, 1336), "9": (852, 1477), "0": (941, 1336), "2": (697, 1336), "8": (852, 1336), "4": (770, 1209)}
    for i, k in enumerate("5550192"):
        place(out, tone(keys.get(k, keys["1"]), 0.09, 0.35), 1.6 + i * 0.19)
    # 3.3 - 5.3  ring-back
    place(out, tone((440, 480), 2.0, 0.22), 3.4)
    # 5.9 - 7.7  answer tone 2100 Hz with phase-reversal clicks
    d = 1.8
    t = t_axis(d)
    ph = np.where((t // 0.45) % 2 == 0, 0.0, np.pi)
    ans = 0.3 * np.sin(2 * np.pi * 2100 * t + ph)
    place(out, ans * env_adsr(len(t), 0.01, 0.01, 1, 0.05), 5.9)
    # 7.8 - 9.4  handshake chirps: V.21 style FSK warble + 1200/2400 bursts
    pos = 7.8
    while pos < 9.3:
        f = r.choice((980, 1180, 1650, 1850))
        dur = r.uniform(0.02, 0.07)
        place(out, tone((f,), dur, 0.25), pos)
        pos += dur
    place(out, tone((1200, 2400), 0.25, 0.25), 9.1)
    # 9.4 - 10.6  "bong" probing tones
    for i, f in enumerate((1375, 2002, 1529, 2225)):
        place(out, tone((f, f * 1.5), 0.22, 0.2) * np.exp(-t_axis(0.22) * 4), 9.4 + i * 0.28)
    # 10.6 - 13.4 the screech: noisy band + sweeping carrier + gating
    d = 2.8
    t = t_axis(d)
    sweep = osc("sine", 1700 + 500 * np.sin(2 * np.pi * 0.9 * t) + 150 * np.sin(2 * np.pi * 13 * t), d)
    band = lowpass(highpass(noise(d), 1200), 3800)
    gate = 0.6 + 0.4 * (np.sin(2 * np.pi * 7.5 * t) > 0)
    scr = (0.25 * sweep + 0.5 * band + 0.08 * osc("square", 2400, d)) * gate
    place(out, scr * env_adsr(len(t), 0.02, 0.05, 1, 0.05), 10.6)
    # 13.4 - 14.8 scrambled data hiss, fading out... then silence
    d = 1.4
    hiss = highpass(noise(d), 900) * np.linspace(1, 0, int(d * SR)) ** 0.6 * 0.45
    place(out, hiss, 13.4)
    return out


SLOW = 0.8   # Day 5 plays at 80% speed (and pitch): 120 BPM -> 96 BPM. GameState.MusicBpm must match.


def distort_day3(x):
    """The Day 1 theme, slowed down and worn out. Beat 1 stays at t = 0."""
    n0 = len(x)
    x = np.interp(np.arange(int(n0 / SLOW)) * SLOW, np.arange(n0), x)    # slower and lower
    n = len(x)
    t = np.arange(n) / SR
    length = n / SR
    # tape wow: a slowly wandering delay (whole number of cycles per loop, so it loops cleanly)
    cycles = max(1, round(length / 2.3))
    flutter = max(1, round(length / 0.31))
    delay = 0.0055 * np.sin(2 * np.pi * cycles * t / length) + 0.0009 * np.sin(2 * np.pi * flutter * t / length)
    src = (t - delay) * SR
    i0 = np.floor(src).astype(int) % n
    frac = src - np.floor(src)
    y = x[i0] * (1 - frac) + x[(i0 + 1) % n] * frac
    # crunch: soft clipping + a lower bit depth / sample rate
    y = np.tanh(2.4 * y / (np.max(np.abs(y)) or 1)) / np.tanh(2.4)
    hold = 3
    y = np.repeat(y[::hold], hold)[:n]
    y = np.round(y * 48) / 48
    y = lowpass(y, 6500)
    # a little hiss
    y = y + 0.012 * lowpass(rng.uniform(-1, 1, n), 4000)
    return y


def main():
    print("Generating music ->", OUT_DIR)
    theme = build_theme()
    save("music_theme", theme, 0.8)
    save("music_day5", distort_day3(np.asarray(theme, dtype=np.float64)), 0.78)
    save("music_title", build_title(), 0.8)
    print("done.")


if __name__ == "__main__":
    main()
