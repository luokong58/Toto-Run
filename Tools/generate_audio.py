"""Synthesize original CC0/project-owned WAV audio assets for Toto 快跑 (TOTO RUN).
Outputs 44.1 kHz 16-bit PCM mono WAV files into Assets/_Toto/Resources/Audio/.
"""
from pathlib import Path
import math
import os
import wave
import numpy as np

OUT_DIR = str(Path(__file__).resolve().parents[1] / 'Assets/_Toto/Resources/Audio')
os.makedirs(OUT_DIR, exist_ok=True)
SR = 44100


def save_wav(filename, samples):
    samples = np.asarray(samples, dtype=np.float64)
    peak = np.max(np.abs(samples)) if samples.size else 1.0
    if peak > 0.95:
        samples = samples * (0.92 / peak)
    pcm = np.clip(samples * 32767.0, -32768, 32767).astype(np.int16)
    path = os.path.join(OUT_DIR, filename)
    with wave.open(path, 'wb') as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())
    return path, len(pcm) / SR


def env_ad(n, attack_s, decay_pow=2.0):
    t = np.linspace(0, 1, n, endpoint=False)
    a = max(1, int(attack_s * SR))
    e = np.ones(n)
    if a < n:
        e[:a] = np.linspace(0, 1, a)
        e[a:] = np.linspace(1, 0, n - a) ** decay_pow
    return e


def note_freq(midi):
    return 440.0 * (2.0 ** ((midi - 69) / 12.0))


def synth_bgm_campus_loop():
    """Upbeat 16-beat (8-second @ 120 BPM) cheerful campus synth loop."""
    bpm = 124.0
    beat = 60.0 / bpm
    beats = 32  # 8 bars of 4/4 -> ~15.48 s seamless loop
    total_n = int(round(beats * beat * SR))
    buf = np.zeros(total_n, dtype=np.float64)

    # Bright C-major pentatonic campus runner melody (MIDI notes, 0=rest) in 8th notes (64 steps)
    melody = [
        72, 0, 76, 79, 81, 0, 79, 76,  74, 0, 76, 74, 72, 0, 67, 0,
        72, 0, 76, 79, 84, 0, 81, 79,  76, 79, 81, 79, 76, 0, 74, 0,
        76, 0, 79, 81, 84, 0, 86, 84,  81, 0, 79, 76, 79, 0, 74, 0,
        72, 74, 76, 79, 81, 79, 76, 74, 72, 0, 79, 0, 72, 0, 0, 0,
    ]
    # Walking bouncy bass (32 quarter-note beats): C - G - Am - F - C - G - F - G
    bass = [
        48, 55, 48, 55,  43, 50, 43, 50,  45, 52, 45, 52,  41, 48, 43, 50,
        48, 55, 48, 55,  43, 50, 43, 50,  41, 48, 43, 50,  48, 55, 48, 43,
    ]
    # Warm pad chords every 4 beats
    chords = [
        [60, 64, 67], [55, 59, 62], [57, 60, 64], [53, 57, 60],
        [60, 64, 67], [55, 59, 62], [53, 57, 60], [60, 64, 67],
    ]

    # Lead marimba/bell-synth
    step_s = beat * 0.5
    for idx, midi in enumerate(melody):
        if midi == 0:
            continue
        start = int(idx * step_s * SR)
        dur = int(min(step_s * 1.35 * SR, total_n - start))
        if dur <= 0:
            continue
        t = np.arange(dur) / SR
        f = note_freq(midi)
        sig = 0.65 * np.sin(2 * np.pi * f * t) + 0.25 * np.sin(2 * np.pi * 2 * f * t) + 0.10 * np.sin(2 * np.pi * 3 * f * t)
        sig *= env_ad(dur, 0.008, 2.2) * 0.26
        buf[start:start + dur] += sig

    # Bass
    for idx, midi in enumerate(bass):
        start = int(idx * beat * SR)
        dur = int(min(beat * 0.85 * SR, total_n - start))
        t = np.arange(dur) / SR
        f = note_freq(midi)
        sig = 0.75 * np.sin(2 * np.pi * f * t) + 0.25 * np.tanh(2.0 * np.sin(2 * np.pi * f * t))
        sig *= env_ad(dur, 0.01, 1.6) * 0.24
        buf[start:start + dur] += sig

    # Soft chord stabs on off-beats
    for bar, ch in enumerate(chords):
        for off in (0.5, 1.5, 2.5, 3.5):
            start = int((bar * 4 + off) * beat * SR)
            dur = int(min(beat * 0.45 * SR, total_n - start))
            if dur <= 0:
                continue
            t = np.arange(dur) / SR
            sig = sum(np.sin(2 * np.pi * note_freq(m) * t) for m in ch) / len(ch)
            sig *= env_ad(dur, 0.01, 2.5) * 0.11
            buf[start:start + dur] += sig

    # Light energetic kick + hi-hat percussion
    rng = np.random.default_rng(2026)
    for b in range(beats):
        # Kick on every beat
        start = int(b * beat * SR)
        kdur = min(int(0.11 * SR), total_n - start)
        kt = np.arange(kdur) / SR
        kfreq = 135.0 * np.exp(-kt * 24.0) + 46.0
        kphase = 2 * np.pi * np.cumsum(kfreq) / SR
        buf[start:start + kdur] += np.sin(kphase) * env_ad(kdur, 0.002, 2.8) * 0.28
        # Hi-hat on off-beat
        hstart = int((b + 0.5) * beat * SR)
        hdur = min(int(0.045 * SR), total_n - hstart)
        if hdur > 0:
            noise = rng.standard_normal(hdur)
            # simple high-pass via first difference
            hp = np.diff(noise, prepend=0.0)
            buf[hstart:hstart + hdur] += hp * env_ad(hdur, 0.002, 3.5) * 0.07

    # Micro fade at edges for click-free loop
    fade = int(0.01 * SR)
    buf[:fade] *= np.linspace(0, 1, fade)
    buf[-fade:] *= np.linspace(1, 0, fade)
    return save_wav('bgm_campus_loop.wav', buf)


def synth_all_sfx():
    rng = np.random.default_rng(12345)
    outputs = []

    # Footsteps (2 slight pitch variations)
    for idx, f0 in enumerate((130.0, 148.0), 1):
        n = int(0.065 * SR)
        t = np.arange(n) / SR
        thud = np.sin(2 * np.pi * f0 * np.exp(-t * 28.0) * t) * 0.6
        grit = rng.standard_normal(n) * 0.25
        sig = (thud + grit) * env_ad(n, 0.003, 3.0) * 0.55
        outputs.append(save_wav(f'sfx_footstep_{idx}.wav', sig))

    # Jump: cheerful upward pitch chirp
    n = int(0.19 * SR)
    t = np.arange(n) / SR
    f = 280.0 + 520.0 * (t / 0.19) ** 0.7
    ph = 2 * np.pi * np.cumsum(f) / SR
    sig = (0.75 * np.sin(ph) + 0.25 * np.sin(2 * ph)) * env_ad(n, 0.008, 1.8) * 0.7
    outputs.append(save_wav('sfx_jump.wav', sig))

    # Land: soft solid sneaker thump
    n = int(0.11 * SR)
    t = np.arange(n) / SR
    f = 150.0 * np.exp(-t * 20.0) + 50.0
    ph = 2 * np.pi * np.cumsum(f) / SR
    sig = (0.8 * np.sin(ph) + 0.2 * rng.standard_normal(n)) * env_ad(n, 0.003, 2.8) * 0.65
    outputs.append(save_wav('sfx_land.wav', sig))

    # Slide: smooth filtered swoosh
    n = int(0.32 * SR)
    t = np.arange(n) / SR
    noise = rng.standard_normal(n)
    # Moving-average low-pass for warm whoosh
    kernel = np.ones(18) / 18.0
    whoosh = np.convolve(noise, kernel, mode='same')
    tone = np.sin(2 * np.pi * (420.0 - 240.0 * (t / 0.32)) * t) * 0.15
    sig = (whoosh * 1.4 + tone) * env_ad(n, 0.03, 1.5) * 0.65
    outputs.append(save_wav('sfx_slide.wav', sig))

    # Lane swap: snappy short whoosh
    n = int(0.095 * SR)
    t = np.arange(n) / SR
    f = 340.0 + 260.0 * np.sin(np.pi * t / 0.095)
    ph = 2 * np.pi * np.cumsum(f) / SR
    sig = (0.6 * np.sin(ph) + 0.25 * np.convolve(rng.standard_normal(n), np.ones(10)/10, mode='same')) * env_ad(n, 0.01, 2.0) * 0.5
    outputs.append(save_wav('sfx_lane_swap.wav', sig))

    # Cherry collect (车厘子): bright juicy double-pop chime!
    n = int(0.20 * SR)
    t = np.arange(n) / SR
    s1 = np.sin(2 * np.pi * 880.0 * t) * env_ad(n, 0.004, 3.2)
    shift = int(0.055 * SR)
    s2 = np.zeros(n)
    t2 = np.arange(n - shift) / SR
    s2[shift:] = (0.75 * np.sin(2 * np.pi * 1318.5 * t2) + 0.25 * np.sin(2 * np.pi * 2637.0 * t2)) * env_ad(n - shift, 0.004, 2.4)
    outputs.append(save_wav('sfx_cherry.wav', (s1 * 0.6 + s2 * 0.8) * 0.75))

    # Badge collect (警徽): proud rising major fifth
    n = int(0.36 * SR)
    sig = np.zeros(n)
    for i, freq in enumerate((659.25, 987.77, 1318.5)):
        st = int(i * 0.08 * SR)
        ln = n - st
        tt = np.arange(ln) / SR
        sig[st:] += (0.7 * np.sin(2 * np.pi * freq * tt) + 0.3 * np.sin(2 * np.pi * 2 * freq * tt)) * env_ad(ln, 0.006, 2.0) * 0.45
    outputs.append(save_wav('sfx_badge.wav', sig))

    # Special / Hidden Egg: sparkly 4-note arpeggio
    n = int(0.55 * SR)
    sig = np.zeros(n)
    for i, freq in enumerate((523.25, 659.25, 783.99, 1046.5, 1318.5)):
        st = int(i * 0.075 * SR)
        ln = n - st
        tt = np.arange(ln) / SR
        sig[st:] += (0.7 * np.sin(2 * np.pi * freq * tt) + 0.3 * np.sin(2 * np.pi * 2 * freq * tt)) * env_ad(ln, 0.005, 2.2) * 0.38
    outputs.append(save_wav('sfx_special.wav', sig))

    # Power-up activate
    n = int(0.40 * SR)
    t = np.arange(n) / SR
    f = 330.0 * (2.0 ** (t * 4.2))
    ph = 2 * np.pi * np.cumsum(f) / SR
    sig = (0.7 * np.sin(ph) + 0.3 * np.sin(1.5 * ph)) * env_ad(n, 0.015, 1.5) * 0.65
    outputs.append(save_wav('sfx_powerup.wav', sig))

    # Shield break: crisp crystalline shimmer + bounce
    n = int(0.30 * SR)
    t = np.arange(n) / SR
    glass = sum(np.sin(2 * np.pi * f * t) for f in (1480, 1920, 2340, 3110)) * 0.22
    thump = np.sin(2 * np.pi * 160 * np.exp(-t * 14) * t) * 0.55
    sig = (glass * env_ad(n, 0.003, 2.5) + thump * env_ad(n, 0.002, 3.0)) * 0.75
    outputs.append(save_wav('sfx_shield_break.wav', sig))

    # Hit / Game Over bump
    n = int(0.38 * SR)
    t = np.arange(n) / SR
    f = 190.0 * np.exp(-t * 9.5) + 42.0
    ph = 2 * np.pi * np.cumsum(f) / SR
    sig = (np.tanh(2.4 * np.sin(ph)) * 0.75 + rng.standard_normal(n) * 0.25) * env_ad(n, 0.003, 2.2) * 0.8
    outputs.append(save_wav('sfx_hit.wav', sig))

    # UI click
    n = int(0.05 * SR)
    t = np.arange(n) / SR
    sig = np.sin(2 * np.pi * 920.0 * t) * env_ad(n, 0.002, 3.5) * 0.55
    outputs.append(save_wav('sfx_ui_click.wav', sig))

    # UI start
    n = int(0.28 * SR)
    sig = np.zeros(n)
    for i, freq in enumerate((523.25, 783.99)):
        st = int(i * 0.09 * SR)
        ln = n - st
        tt = np.arange(ln) / SR
        sig[st:] += np.sin(2 * np.pi * freq * tt) * env_ad(ln, 0.005, 2.4) * 0.55
    outputs.append(save_wav('sfx_ui_start.wav', sig))

    # New record fanfare
    n = int(0.65 * SR)
    sig = np.zeros(n)
    for i, freq in enumerate((523.25, 659.25, 783.99, 1046.5)):
        st = int(i * 0.11 * SR)
        ln = n - st
        tt = np.arange(ln) / SR
        sig[st:] += (0.7 * np.sin(2 * np.pi * freq * tt) + 0.3 * np.sin(2 * np.pi * 2 * freq * tt)) * env_ad(ln, 0.008, 1.8) * 0.42
    outputs.append(save_wav('sfx_new_record.wav', sig))

    return outputs


def _bandpass_simple(x, lo_k, hi_k):
    """Lightweight deterministic moving-average bandpass (no scipy dependency)."""
    low_passed = np.convolve(x, np.ones(max(1, lo_k)) / max(1, lo_k), mode='same')
    dc_est = np.convolve(low_passed, np.ones(max(2, hi_k)) / max(2, hi_k), mode='same')
    return low_passed - dc_est


def synth_bgm_badminton_loop():
    """Energetic bright 132 BPM arcade-sport badminton loop (8 bars of 4/4, ~14.55s seamless)."""
    bpm = 132.0
    beat = 60.0 / bpm
    beats = 32
    total_n = int(round(beats * beat * SR))
    buf = np.zeros(total_n, dtype=np.float64)

    # Bright G-major upbeat sport rally melody (64 eighth-note steps)
    melody = [
        79, 0, 83, 86, 88, 0, 86, 83,  81, 0, 83, 81, 79, 0, 74, 0,
        79, 81, 83, 86, 91, 0, 88, 86,  83, 0, 86, 83, 81, 0, 0, 0,
        83, 0, 86, 88, 91, 0, 93, 91,  88, 0, 86, 83, 86, 0, 81, 0,
        79, 81, 83, 86, 88, 86, 83, 81, 79, 0, 86, 0, 79, 0, 0, 0,
    ]
    # Syncopated bouncy funk-sport bassline (G - D - Em - C - G - D - C - D)
    bass = [
        43, 55, 43, 50,  50, 57, 50, 54,  40, 52, 40, 47,  48, 55, 50, 57,
        43, 55, 43, 50,  50, 57, 50, 54,  48, 55, 50, 57,  43, 50, 43, 50,
    ]
    chords = [
        [67, 71, 74], [62, 66, 69], [64, 67, 71], [60, 64, 67],
        [67, 71, 74], [62, 66, 69], [60, 64, 67], [62, 66, 69],
    ]

    step_s = beat * 0.5
    # Crisp bright bell/epiano lead
    for idx, midi in enumerate(melody):
        if midi == 0:
            continue
        start = int(idx * step_s * SR)
        dur = int(min(step_s * 1.25 * SR, total_n - start))
        if dur <= 0:
            continue
        t = np.arange(dur) / SR
        f = note_freq(midi)
        sig = (0.60 * np.sin(2 * np.pi * f * t)
               + 0.28 * np.sin(2 * np.pi * 2 * f * t) * np.exp(-t * 8.0)
               + 0.12 * np.sin(2 * np.pi * 3 * f * t) * np.exp(-t * 14.0))
        buf[start:start + dur] += sig * env_ad(dur, 0.005, 2.4) * 0.25

    # Punchy sport bass
    for idx, midi in enumerate(bass):
        start = int(idx * beat * SR)
        dur = int(min(beat * 0.72 * SR, total_n - start))
        t = np.arange(dur) / SR
        f = note_freq(midi)
        sig = 0.70 * np.sin(2 * np.pi * f * t) + 0.30 * np.tanh(2.6 * np.sin(2 * np.pi * f * t))
        buf[start:start + dur] += sig * env_ad(dur, 0.006, 1.8) * 0.24

    # Bouncy electric-piano chord stabs on syncopated off-beats
    for bar, ch in enumerate(chords):
        for off in (0.5, 1.5, 2.25, 3.5):
            start = int((bar * 4 + off) * beat * SR)
            dur = int(min(beat * 0.42 * SR, total_n - start))
            if dur <= 0:
                continue
            t = np.arange(dur) / SR
            sig = sum(np.sin(2 * np.pi * note_freq(m) * t) + 0.25 * np.sin(4 * np.pi * note_freq(m) * t) for m in ch) / len(ch)
            buf[start:start + dur] += sig * env_ad(dur, 0.006, 2.8) * 0.11

    # Tight athletic drum kit: punchy kick (beats 1,3), crisp snare/clap (beats 2,4), 8th hi-hats
    rng = np.random.default_rng(2101)
    for b in range(beats):
        start = int(b * beat * SR)
        if b % 2 == 0:
            kdur = min(int(0.10 * SR), total_n - start)
            kt = np.arange(kdur) / SR
            kfreq = 155.0 * np.exp(-kt * 28.0) + 48.0
            buf[start:start + kdur] += np.sin(2 * np.pi * np.cumsum(kfreq) / SR) * env_ad(kdur, 0.002, 2.8) * 0.30
        else:
            sdur = min(int(0.095 * SR), total_n - start)
            st = np.arange(sdur) / SR
            snare = _bandpass_simple(rng.standard_normal(sdur), 4, 24) * 1.4 + np.sin(2 * np.pi * 210.0 * st) * 0.35
            buf[start:start + sdur] += snare * env_ad(sdur, 0.002, 3.2) * 0.18
        for sub in (0.0, 0.5):
            hstart = int((b + sub) * beat * SR)
            hdur = min(int(0.038 * SR), total_n - hstart)
            if hdur > 0:
                hp = np.diff(rng.standard_normal(hdur), prepend=0.0)
                buf[hstart:hstart + hdur] += hp * env_ad(hdur, 0.001, 4.0) * (0.075 if sub > 0 else 0.045)

    fade = int(0.012 * SR)
    buf[:fade] *= np.linspace(0, 1, fade)
    buf[-fade:] *= np.linspace(1, 0, fade)
    return save_wav('bgm_badminton_loop.wav', buf)


def synth_bgm_hongquan_loop():
    """Heroic traditional southern kung-fu / eastern fantasy battle loop (136 BPM, D-minor pentatonic, ~14.12s)."""
    bpm = 136.0
    beat = 60.0 / bpm
    beats = 32
    total_n = int(round(beats * beat * SR))
    buf = np.zeros(total_n, dtype=np.float64)
    rng = np.random.default_rng(2102)

    # Bold D-minor pentatonic (D F G A C) guzheng / pipa martial riff (64 eighth-note steps)
    melody = [
        62, 0, 65, 67, 69, 0, 67, 65,  69, 0, 72, 74, 72, 0, 69, 0,
        74, 0, 72, 69, 67, 0, 65, 67,  69, 67, 65, 62, 60, 0, 62, 0,
        69, 0, 72, 74, 77, 0, 74, 72,  74, 0, 72, 69, 67, 0, 69, 0,
        74, 72, 69, 67, 65, 67, 69, 65, 62, 0, 69, 0, 62, 0, 0, 0,
    ]
    # Driving low war-drum / heroic bass pedal (D - C - Bb/G - A martial cadence)
    bass = [
        38, 38, 45, 38,  38, 45, 41, 45,  36, 36, 43, 36,  45, 43, 41, 38,
        38, 38, 45, 38,  41, 45, 43, 41,  36, 36, 43, 45,  38, 45, 38, 45,
    ]

    step_s = beat * 0.5
    # Plucked Guzheng / Pipa pentatonic martial melody (bright metallic pluck harmonics + slight pitch bend!)
    for idx, midi in enumerate(melody):
        if midi == 0:
            continue
        start = int(idx * step_s * SR)
        dur = int(min(step_s * 1.65 * SR, total_n - start))
        if dur <= 0:
            continue
        t = np.arange(dur) / SR
        f0 = note_freq(midi)
        # Subtle expressive eastern string pluck vibrato & initial pitch attack
        f_inst = f0 * (1.0 + 0.014 * np.exp(-t * 35.0) + 0.004 * np.sin(2 * np.pi * 6.2 * t))
        ph = 2 * np.pi * np.cumsum(f_inst) / SR
        sig = (0.55 * np.sin(ph)
               + 0.30 * np.sin(2 * ph) * np.exp(-t * 6.0)
               + 0.18 * np.sin(3 * ph) * np.exp(-t * 11.0)
               + 0.10 * np.sin(5 * ph) * np.exp(-t * 18.0))
        buf[start:start + dur] += sig * env_ad(dur, 0.003, 2.3) * 0.25

    # Heroic bowed Erhu / horn counter-melody sustaining on bar peaks
    erhu_notes = [(0, 62, 3.5), (4, 69, 3.5), (8, 72, 3.5), (12, 69, 3.5),
                  (16, 74, 3.5), (20, 77, 3.5), (24, 72, 3.5), (28, 74, 3.5)]
    for b_idx, midi, b_len in erhu_notes:
        start = int(b_idx * beat * SR)
        dur = int(min(b_len * beat * SR, total_n - start))
        if dur <= 0:
            continue
        t = np.arange(dur) / SR
        f0 = note_freq(midi)
        vib = 1.0 + 0.010 * np.sin(2 * np.pi * 5.8 * t) * np.minimum(1.0, t * 3.0)
        ph = 2 * np.pi * np.cumsum(f0 * vib) / SR
        sig = np.tanh(1.8 * (0.65 * np.sin(ph) + 0.35 * np.sin(2 * ph) + 0.20 * np.sin(3 * ph)))
        env = np.minimum(1.0, t / 0.12) * np.minimum(1.0, (dur / SR - t) / 0.18)
        buf[start:start + dur] += sig * env * 0.11

    # Deep resonant bass pulse
    for idx, midi in enumerate(bass):
        start = int(idx * beat * SR)
        dur = int(min(beat * 0.90 * SR, total_n - start))
        t = np.arange(dur) / SR
        f = note_freq(midi)
        sig = 0.78 * np.sin(2 * np.pi * f * t) + 0.22 * np.sin(4 * np.pi * f * t)
        buf[start:start + dur] += sig * env_ad(dur, 0.008, 1.5) * 0.22

    # Thundering Taiko / Southern Lion-Dance Martial Drums (Dong-Da-Da-Dong!) + Woodblock Clacks!
    for b in range(beats):
        start = int(b * beat * SR)
        bar_pos = b % 4
        # Big taiko boom on beats 0, 2 and syncopated 2.5
        if bar_pos in (0, 2):
            ddur = min(int(0.24 * SR), total_n - start)
            dt = np.arange(ddur) / SR
            df = 122.0 * np.exp(-dt * 14.0) + 52.0
            dph = 2 * np.pi * np.cumsum(df) / SR
            skin = np.tanh(1.6 * np.sin(dph)) * 0.85 + _bandpass_simple(rng.standard_normal(ddur), 14, 50) * 0.35
            buf[start:start + ddur] += skin * env_ad(ddur, 0.003, 2.2) * (0.34 if bar_pos == 0 else 0.26)
        # Crisp rim/woodblock clack on beats 1, 3 and rapid martial rolls on offbeats
        if bar_pos in (1, 3):
            wdur = min(int(0.055 * SR), total_n - start)
            wt = np.arange(wdur) / SR
            wb = (np.sin(2 * np.pi * 840.0 * wt) + 0.6 * np.sin(2 * np.pi * 1380.0 * wt)) * env_ad(wdur, 0.001, 4.5)
            buf[start:start + wdur] += wb * 0.16
        # Off-beat energetic taiko rim hit
        ostart = int((b + 0.5) * beat * SR)
        odur = min(int(0.09 * SR), total_n - ostart)
        if odur > 0 and bar_pos in (1, 2, 3):
            ot = np.arange(odur) / SR
            of = 190.0 * np.exp(-ot * 22.0) + 92.0
            buf[ostart:ostart + odur] += np.sin(2 * np.pi * np.cumsum(of) / SR) * env_ad(odur, 0.002, 3.0) * 0.17

    # Dramatic ceremonial bronze gong shimmer on Bar 1 & Bar 5!
    for bar_g in (0, 16):
        gstart = int(bar_g * beat * SR)
        gdur = min(int(1.65 * SR), total_n - gstart)
        gt = np.arange(gdur) / SR
        gong = sum(np.sin(2 * np.pi * gf * gt) * np.exp(-gt * gd)
                   for gf, gd in [(146.8, 1.4), (218.0, 1.8), (311.0, 2.2), (466.0, 2.8), (622.0, 3.5)]) * 0.22
        shimmer = _bandpass_simple(rng.standard_normal(gdur), 4, 22) * np.exp(-gt * 2.5) * 0.16
        buf[gstart:gstart + gdur] += (gong + shimmer) * np.minimum(1.0, gt / 0.012) * 0.26

    fade = int(0.015 * SR)
    buf[:fade] *= np.linspace(0, 1, fade)
    buf[-fade:] *= np.linspace(1, 0, fade)
    return save_wav('bgm_hongquan_loop.wav', buf)


def synth_v21_sfx():
    """Synthesize 15 brand-new V2.1 Badminton (6) + Hong Quan (9) SFX WAVs."""
    rng = np.random.default_rng(21021)
    outputs = []

    # --- BADMINTON SFX (6) ---
    # 1. sfx_racket_hit: crisp taut-string badminton POP/PING + cork transient!
    n = int(0.14 * SR)
    t = np.arange(n) / SR
    f1 = 640.0 * np.exp(-t * 16.0) + 410.0
    ph1 = 2 * np.pi * np.cumsum(f1) / SR
    ping = (0.58 * np.sin(ph1)
            + 0.28 * np.sin(2 * np.pi * 1290.0 * t) * np.exp(-t * 32.0)
            + 0.18 * np.sin(2 * np.pi * 2240.0 * t) * np.exp(-t * 48.0))
    cork = _bandpass_simple(rng.standard_normal(n), 3, 18) * np.exp(-t * 75.0) * 1.4
    sig = (ping * env_ad(n, 0.002, 3.4) + cork) * 0.82
    outputs.append(save_wav('sfx_racket_hit.wav', sig))

    # 2. sfx_racket_smash: thunderous jump-smash WHOOSH + BOOM-CRACK!
    n = int(0.28 * SR)
    t = np.arange(n) / SR
    # 35ms whip lead-in whoosh before explosive string crack
    imp = int(0.032 * SR)
    sig = np.zeros(n)
    w_noise = _bandpass_simple(rng.standard_normal(imp), 6, 36)
    sig[:imp] += w_noise * np.linspace(0.0, 0.55, imp)
    ln = n - imp
    tt = np.arange(ln) / SR
    sub_f = 240.0 * np.exp(-tt * 22.0) + 68.0
    boom = np.tanh(2.5 * np.sin(2 * np.pi * np.cumsum(sub_f) / SR)) * 0.65
    crack = (0.50 * np.sin(2 * np.pi * 880.0 * np.exp(-tt * 14.0) * tt)
             + 0.35 * np.sin(2 * np.pi * 1920.0 * tt) * np.exp(-tt * 28.0)
             + _bandpass_simple(rng.standard_normal(ln), 2, 16) * np.exp(-tt * 38.0) * 1.6)
    sig[imp:] += (boom * env_ad(ln, 0.002, 2.4) + crack * env_ad(ln, 0.001, 3.2)) * 0.85
    outputs.append(save_wav('sfx_racket_smash.wav', sig))

    # 3. sfx_racket_drop: soft cushioned delicate cork/feather tap
    n = int(0.095 * SR)
    t = np.arange(n) / SR
    tap = (0.72 * np.sin(2 * np.pi * (490.0 * np.exp(-t * 18.0) + 320.0) * t)
           + 0.22 * np.sin(2 * np.pi * 1050.0 * t) * np.exp(-t * 50.0))
    brush = _bandpass_simple(rng.standard_normal(n), 8, 30) * np.exp(-t * 55.0) * 0.45
    sig = (tap * env_ad(n, 0.003, 3.8) + brush) * 0.62
    outputs.append(save_wav('sfx_racket_drop.wav', sig))

    # 4. sfx_net_thud: dull nylon-cord thwup when shuttle clips net tape
    n = int(0.15 * SR)
    t = np.arange(n) / SR
    nf = 175.0 * np.exp(-t * 24.0) + 78.0
    thud = np.sin(2 * np.pi * np.cumsum(nf) / SR) * 0.72
    nylon = _bandpass_simple(rng.standard_normal(n), 10, 40) * np.exp(-t * 26.0) * 0.75
    sig = (thud + nylon) * env_ad(n, 0.004, 2.8) * 0.72
    outputs.append(save_wav('sfx_net_thud.wav', sig))

    # 5. sfx_whistle_point: crisp umpire pea-whistle double chirp!
    n = int(0.46 * SR)
    sig = np.zeros(n)
    for st_s, dur_s, f_base in [(0.0, 0.13, 2780.0), (0.17, 0.27, 2940.0)]:
        st = int(st_s * SR)
        ln = min(int(dur_s * SR), n - st)
        tt = np.arange(ln) / SR
        trill = 1.0 + 0.032 * np.sin(2 * np.pi * 34.0 * tt)
        amp_mod = 0.78 + 0.22 * np.sin(2 * np.pi * 34.0 * tt)
        ph = 2 * np.pi * np.cumsum(f_base * trill) / SR
        w = (0.72 * np.sin(ph) + 0.24 * np.sin(2 * np.pi * (f_base * 1.055) * tt)
             + _bandpass_simple(rng.standard_normal(ln), 2, 10) * 0.18)
        env = np.minimum(1.0, tt / 0.010) * np.minimum(1.0, (dur_s - tt) / 0.025)
        sig[st:st + ln] += w * amp_mod * env * 0.58
    outputs.append(save_wav('sfx_whistle_point.wav', sig))

    # 6. sfx_crowd_cheer: warm stylized stadium crowd cheer + applause swell!
    n = int(1.35 * SR)
    t = np.arange(n) / SR
    noise1 = rng.standard_normal(n)
    noise2 = rng.standard_normal(n)
    roar = _bandpass_simple(noise1, 14, 70) * 1.15 + _bandpass_simple(noise2, 5, 28) * 0.75
    # Layered staccato applause bursts over the cheer swell
    claps = np.zeros(n)
    for _ in range(42):
        cs = int(rng.uniform(0.05, 1.08) * SR)
        cl = min(int(0.028 * SR), n - cs)
        claps[cs:cs + cl] += _bandpass_simple(rng.standard_normal(cl), 3, 16) * env_ad(cl, 0.002, 3.8) * rng.uniform(0.25, 0.65)
    swell = np.sin(np.pi * np.clip(t / 1.35, 0.0, 1.0)) ** 0.75
    sig = (roar * 0.68 + claps * 0.48) * swell * 0.80
    outputs.append(save_wav('sfx_crowd_cheer.wav', sig))

    # --- HONG QUAN & MINOTAUR BOSS SFX (9) ---
    # 7. sfx_hq_whoosh: sharp martial arts silk-sleeve air whip
    n = int(0.18 * SR)
    t = np.arange(n) / SR
    noise = rng.standard_normal(n)
    air = _bandpass_simple(noise, 5, 32)
    sweep_f = 520.0 + 1450.0 * np.sin(np.pi * t / 0.18) ** 1.4
    tone = np.sin(2 * np.pi * np.cumsum(sweep_f) / SR) * 0.16
    env = (np.sin(np.pi * t / 0.18) ** 1.3) * np.exp(-t * 3.5)
    sig = (air * 1.5 + tone) * env * 0.78
    outputs.append(save_wav('sfx_hq_whoosh.wav', sig))

    # 8. sfx_hq_punch_light: crisp classic kung-fu light strike PAK!
    n = int(0.13 * SR)
    t = np.arange(n) / SR
    pf = 220.0 * np.exp(-t * 32.0) + 65.0
    thump = np.tanh(2.2 * np.sin(2 * np.pi * np.cumsum(pf) / SR)) * 0.65
    slap = _bandpass_simple(rng.standard_normal(n), 3, 20) * np.exp(-t * 58.0) * 1.9
    sig = (thump * env_ad(n, 0.002, 3.0) + slap) * 0.85
    outputs.append(save_wav('sfx_hq_punch_light.wav', sig))

    # 9. sfx_hq_punch_heavy: massive heavy martial punch KRAK-BOOM!
    n = int(0.26 * SR)
    t = np.arange(n) / SR
    pf = 185.0 * np.exp(-t * 16.0) + 42.0
    boom = np.tanh(3.0 * np.sin(2 * np.pi * np.cumsum(pf) / SR)) * 0.82
    crack = _bandpass_simple(rng.standard_normal(n), 2, 18) * np.exp(-t * 34.0) * 1.9
    ring = np.sin(2 * np.pi * 340.0 * t) * np.exp(-t * 22.0) * 0.25
    sig = (boom * env_ad(n, 0.002, 2.2) + crack + ring) * 0.88
    outputs.append(save_wav('sfx_hq_punch_heavy.wav', sig))

    # 10. sfx_hq_palm: resonant 铁桥双推掌 WHOOM-THWACK air shockwave!
    n = int(0.34 * SR)
    t = np.arange(n) / SR
    pf = 155.0 * np.exp(-t * 10.0) + 48.0
    chest = np.tanh(2.4 * np.sin(2 * np.pi * np.cumsum(pf) / SR)) * 0.78 * env_ad(n, 0.004, 1.9)
    air_blast = _bandpass_simple(rng.standard_normal(n), 6, 42) * env_ad(n, 0.014, 1.7) * 1.35
    palm_snap = _bandpass_simple(rng.standard_normal(n), 2, 14) * np.exp(-t * 48.0) * 1.5
    sig = (chest + air_blast + palm_snap) * 0.84
    outputs.append(save_wav('sfx_hq_palm.wav', sig))

    # 11. sfx_hq_block: solid bronze-meets-forearm CLANG-THUD!
    n = int(0.24 * SR)
    t = np.arange(n) / SR
    metal_ring = (0.45 * np.sin(2 * np.pi * 540.0 * t) * np.exp(-t * 14.0)
                  + 0.35 * np.sin(2 * np.pi * 1190.0 * t) * np.exp(-t * 20.0)
                  + 0.25 * np.sin(2 * np.pi * 1940.0 * t) * np.exp(-t * 28.0))
    bridge_thud = np.sin(2 * np.pi * (190.0 * np.exp(-t * 28.0) + 75.0) * t) * env_ad(n, 0.002, 3.2) * 0.65
    spark = _bandpass_simple(rng.standard_normal(n), 2, 12) * np.exp(-t * 60.0) * 1.1
    sig = (metal_ring + bridge_thud + spark) * 0.84
    outputs.append(save_wav('sfx_hq_block.wav', sig))

    # 12. sfx_hq_dodge: swift agile 梅花步 FWOOP step-zip!
    n = int(0.16 * SR)
    t = np.arange(n) / SR
    df = 720.0 * np.exp(-t * 14.0) + 210.0
    zip_tone = np.sin(2 * np.pi * np.cumsum(df) / SR) * 0.34
    scuff = _bandpass_simple(rng.standard_normal(n), 4, 24) * 1.3
    sig = (zip_tone + scuff) * env_ad(n, 0.012, 2.2) * 0.72
    outputs.append(save_wav('sfx_hq_dodge.wav', sig))

    # 13. sfx_boss_roar: mighty stylized Minotaur bull-bellow roar!
    n = int(0.88 * SR)
    t = np.arange(n) / SR
    # Pitch rises powerfully on attack, then bellows down deeply with ferocious growl modulation!
    f_pitch = 78.0 + 54.0 * np.sin(np.pi * np.clip(t / 0.65, 0.0, 1.0)) ** 0.7 - 16.0 * (t / 0.88)
    growl_fm = f_pitch * (1.0 + 0.065 * np.sin(2 * np.pi * 27.0 * t))
    ph = 2 * np.pi * np.cumsum(growl_fm) / SR
    # Rich brassy saw-like vocal harmonics + throat formant resonance
    bellow = sum((1.0 / k) * np.sin(k * ph) for k in range(1, 9))
    bellow = np.tanh(2.4 * bellow) * 0.72
    breath = _bandpass_simple(rng.standard_normal(n), 6, 38) * 0.75
    env = np.minimum(1.0, t / 0.07) * (1.0 - np.clip((t - 0.50) / 0.38, 0.0, 1.0)) ** 1.6
    sig = (bellow + breath) * env * 0.86
    outputs.append(save_wav('sfx_boss_roar.wav', sig))

    # 14. sfx_boss_stomp: earth-splitting Minotaur hoof shockwave!
    n = int(0.52 * SR)
    t = np.arange(n) / SR
    sf = 115.0 * np.exp(-t * 11.0) + 32.0
    quake = np.tanh(2.8 * np.sin(2 * np.pi * np.cumsum(sf) / SR)) * 0.85 * env_ad(n, 0.003, 1.8)
    stone_crack = _bandpass_simple(rng.standard_normal(n), 3, 22) * np.exp(-t * 28.0) * 1.6
    rumble = _bandpass_simple(rng.standard_normal(n), 28, 120) * env_ad(n, 0.02, 1.6) * 0.95
    sig = (quake + stone_crack + rumble) * 0.88
    outputs.append(save_wav('sfx_boss_stomp.wav', sig))

    # 15. sfx_boss_defeat: comical boss KO tumble + triumphant martial gong & pentatonic victory fanfare!
    n = int(1.45 * SR)
    t = np.arange(n) / SR
    sig = np.zeros(n)
    # 0.00..0.48s: comical dizzy falling slide into heavy cartoon thud-bounce!
    d1 = int(0.45 * SR)
    t1 = np.arange(d1) / SR
    f_fall = 540.0 * np.exp(-t1 * 3.8) + 95.0
    sig[:d1] += np.sin(2 * np.pi * np.cumsum(f_fall) / SR) * env_ad(d1, 0.01, 1.4) * 0.35
    # Heavy cartoon KO thud at t=0.42s
    st_thud = int(0.42 * SR)
    lt = int(0.24 * SR)
    tt = np.arange(lt) / SR
    sig[st_thud:st_thud + lt] += np.tanh(2.6 * np.sin(2 * np.pi * np.cumsum(130.0 * np.exp(-tt * 14.0) + 38.0) / SR)) * env_ad(lt, 0.003, 2.2) * 0.72
    # 0.56..1.45s: heroic eastern pentatonic victory flourish + shimmering bronze gong!
    notes_win = [(0.56, 587.33), (0.68, 698.46), (0.80, 880.00), (0.94, 1174.66)]
    for st_s, freq in notes_win:
        st = int(st_s * SR)
        ln = n - st
        tw = np.arange(ln) / SR
        bell = (0.65 * np.sin(2 * np.pi * freq * tw) + 0.25 * np.sin(4 * np.pi * freq * tw) + 0.10 * np.sin(6 * np.pi * freq * tw))
        sig[st:] += bell * env_ad(ln, 0.006, 1.9) * 0.34
    st_g = int(0.94 * SR)
    lg = n - st_g
    tg = np.arange(lg) / SR
    gong = sum(np.sin(2 * np.pi * gf * tg) * np.exp(-tg * 2.5) for gf in (146.8, 220.0, 329.6, 440.0)) * 0.24
    sig[st_g:] += gong * np.minimum(1.0, tg / 0.01)
    outputs.append(save_wav('sfx_boss_defeat.wav', sig))

    return outputs


def synth_bgm_pilot_loop():
    """Soaring bright F-major heroic aviation adventure loop (128 BPM, 8 bars of 4/4, ~15.0s seamless)."""
    bpm = 128.0
    beat = 60.0 / bpm
    beats = 32
    total_n = int(round(beats * beat * SR))
    buf = np.zeros(total_n, dtype=np.float64)
    rng = np.random.default_rng(2401)

    # Soaring bright F-major aviation hero melody (64 eighth-note steps)
    melody = [
        65, 0, 72, 0, 74, 77, 79, 0,   81, 0, 79, 77, 72, 0, 0, 0,
        74, 0, 77, 79, 81, 0, 84, 81,  79, 0, 77, 74, 72, 0, 74, 0,
        77, 0, 81, 0, 84, 86, 84, 81,  79, 0, 81, 79, 77, 0, 72, 0,
        74, 77, 79, 81, 84, 0, 81, 79, 77, 0, 72, 0, 77, 0, 0, 0,
    ]
    # Uplifting driving bassline (F - C - Dm - Bb - F - C - Bb - C)
    bass = [
        41, 48, 41, 48,  48, 55, 48, 52,  50, 57, 50, 53,  46, 53, 48, 55,
        41, 48, 41, 48,  48, 55, 48, 52,  46, 53, 48, 55,  41, 48, 41, 48,
    ]
    # Airy sky chord pads (F, C, Dm, Bb, F, C, Bb, F)
    chords = [
        [65, 69, 72], [60, 64, 67], [62, 65, 69], [58, 62, 65],
        [65, 69, 72], [60, 64, 67], [58, 62, 65], [65, 69, 72],
    ]

    step_s = beat * 0.5
    # Warm brassy heroic synth lead
    for idx, midi in enumerate(melody):
        if midi == 0:
            continue
        start = int(idx * step_s * SR)
        dur = int(min(step_s * 1.45 * SR, total_n - start))
        if dur <= 0:
            continue
        t = np.arange(dur) / SR
        f = note_freq(midi)
        vib = 1.0 + 0.004 * np.sin(2 * np.pi * 5.4 * t)
        ph = 2 * np.pi * np.cumsum(f * vib) / SR
        sig = (0.55 * np.sin(ph)
               + 0.30 * np.sin(2 * ph)
               + 0.16 * np.sin(3 * ph) * np.exp(-t * 4.0)
               + 0.08 * np.sin(4 * ph) * np.exp(-t * 8.0))
        sig = np.tanh(1.5 * sig)
        buf[start:start + dur] += sig * env_ad(dur, 0.012, 1.8) * 0.25

    # Sparkling high-cloud 16th arpeggio shimmer
    arp_s = beat * 0.25
    for bar, ch in enumerate(chords):
        arp_notes = [ch[0] + 12, ch[1] + 12, ch[2] + 12, ch[1] + 12]
        for k in range(16):
            start = int((bar * 4 + k * 0.25) * beat * SR)
            dur = int(min(arp_s * 1.3 * SR, total_n - start))
            if dur <= 0:
                continue
            t = np.arange(dur) / SR
            f = note_freq(arp_notes[k % 4])
            sig = 0.75 * np.sin(2 * np.pi * f * t) + 0.25 * np.sin(4 * np.pi * f * t)
            buf[start:start + dur] += sig * env_ad(dur, 0.004, 2.8) * 0.075

    # Driving melodic bass
    for idx, midi in enumerate(bass):
        start = int(idx * beat * SR)
        dur = int(min(beat * 0.85 * SR, total_n - start))
        t = np.arange(dur) / SR
        f = note_freq(midi)
        sig = 0.72 * np.sin(2 * np.pi * f * t) + 0.28 * np.tanh(2.2 * np.sin(2 * np.pi * f * t))
        buf[start:start + dur] += sig * env_ad(dur, 0.008, 1.6) * 0.24

    # Crisp upbeat aviation march-pop percussion
    for b in range(beats):
        start = int(b * beat * SR)
        if b % 2 == 0:
            kdur = min(int(0.11 * SR), total_n - start)
            kt = np.arange(kdur) / SR
            kf = 148.0 * np.exp(-kt * 26.0) + 48.0
            buf[start:start + kdur] += np.sin(2 * np.pi * np.cumsum(kf) / SR) * env_ad(kdur, 0.002, 2.8) * 0.28
        else:
            sdur = min(int(0.095 * SR), total_n - start)
            st = np.arange(sdur) / SR
            sn = _bandpass_simple(rng.standard_normal(sdur), 4, 22) * 1.35 + np.sin(2 * np.pi * 220.0 * st) * 0.30
            buf[start:start + sdur] += sn * env_ad(sdur, 0.002, 3.0) * 0.16
        hstart = int((b + 0.5) * beat * SR)
        hdur = min(int(0.040 * SR), total_n - hstart)
        if hdur > 0:
            hp = np.diff(rng.standard_normal(hdur), prepend=0.0)
            buf[hstart:hstart + hdur] += hp * env_ad(hdur, 0.001, 3.8) * 0.065

    fade = int(0.015 * SR)
    buf[:fade] *= np.linspace(0, 1, fade)
    buf[-fade:] *= np.linspace(1, 0, fade)
    return save_wav('bgm_pilot_loop.wav', buf)


def synth_bgm_police_loop():
    """Energetic cartoon detective/patrol funk-chase groove (132 BPM, C-Dorian, ~14.55s seamless)."""
    bpm = 132.0
    beat = 60.0 / bpm
    beats = 32
    total_n = int(round(beats * beat * SR))
    buf = np.zeros(total_n, dtype=np.float64)
    rng = np.random.default_rng(2402)

    # Playful spy-funk C-Dorian melody (C D Eb F G A Bb, 64 eighth-note steps)
    melody = [
        72, 0, 75, 0, 79, 0, 77, 75,   74, 0, 75, 74, 72, 0, 67, 0,
        72, 0, 75, 77, 79, 0, 82, 79,  77, 75, 74, 0, 72, 0, 0, 0,
        79, 0, 81, 82, 84, 0, 82, 79,  77, 0, 79, 77, 75, 0, 72, 0,
        74, 75, 77, 79, 82, 79, 77, 75, 72, 0, 79, 0, 72, 0, 0, 0,
    ]
    # Punchy funky walking detective bass (Cm7 -> F7 -> Ab -> G7)
    bass = [
        48, 0, 51, 55,  48, 53, 55, 58,  41, 0, 45, 48,  43, 47, 50, 55,
        48, 0, 51, 55,  48, 53, 55, 58,  44, 48, 43, 47,  48, 55, 48, 43,
    ]
    # Crisp spy-brass stabs
    chords = [
        [60, 63, 67, 70], [60, 63, 67, 70], [65, 69, 72, 75], [62, 67, 71, 74],
        [60, 63, 67, 70], [60, 63, 67, 70], [63, 68, 72],     [62, 67, 71, 74],
    ]

    step_s = beat * 0.5
    # Snappy spy-guitar / xylophone lead
    for idx, midi in enumerate(melody):
        if midi == 0:
            continue
        start = int(idx * step_s * SR)
        dur = int(min(step_s * 1.15 * SR, total_n - start))
        if dur <= 0:
            continue
        t = np.arange(dur) / SR
        f = note_freq(midi)
        sig = (0.55 * np.sin(2 * np.pi * f * t)
               + 0.30 * np.sin(2 * np.pi * 2 * f * t) * np.exp(-t * 9.0)
               + 0.18 * np.sin(2 * np.pi * 3 * f * t) * np.exp(-t * 15.0))
        buf[start:start + dur] += np.tanh(1.6 * sig) * env_ad(dur, 0.004, 2.5) * 0.24

    # Punchy slap-funk detective bass
    for idx, midi in enumerate(bass):
        if midi == 0:
            continue
        start = int(idx * beat * SR)
        dur = int(min(beat * 0.78 * SR, total_n - start))
        t = np.arange(dur) / SR
        f = note_freq(midi)
        sig = 0.65 * np.sin(2 * np.pi * f * t) + 0.35 * np.tanh(3.2 * np.sin(2 * np.pi * f * t)) * np.exp(-t * 4.0)
        buf[start:start + dur] += sig * env_ad(dur, 0.005, 1.9) * 0.27

    # Syncopated spy-brass chord stabs
    for bar, ch in enumerate(chords):
        for off in (0.75, 2.5):
            start = int((bar * 4 + off) * beat * SR)
            dur = int(min(beat * 0.55 * SR, total_n - start))
            if dur <= 0:
                continue
            t = np.arange(dur) / SR
            sig = sum(np.tanh(2.0 * (np.sin(2 * np.pi * note_freq(m) * t) + 0.4 * np.sin(4 * np.pi * note_freq(m) * t))) for m in ch) / len(ch)
            buf[start:start + dur] += sig * env_ad(dur, 0.008, 2.6) * 0.14

    # Tight energetic funk-chase kit (kick, snappy snare, 16th shaker/hi-hat!)
    for b in range(beats):
        start = int(b * beat * SR)
        if b % 2 == 0:
            kdur = min(int(0.10 * SR), total_n - start)
            kt = np.arange(kdur) / SR
            kf = 160.0 * np.exp(-kt * 30.0) + 50.0
            buf[start:start + kdur] += np.sin(2 * np.pi * np.cumsum(kf) / SR) * env_ad(kdur, 0.002, 2.8) * 0.30
        else:
            sdur = min(int(0.095 * SR), total_n - start)
            st = np.arange(sdur) / SR
            sn = _bandpass_simple(rng.standard_normal(sdur), 3, 20) * 1.5 + np.sin(2 * np.pi * 235.0 * st) * 0.35
            buf[start:start + sdur] += sn * env_ad(sdur, 0.002, 3.2) * 0.20
        for sub in (0.0, 0.25, 0.5, 0.75):
            hstart = int((b + sub) * beat * SR)
            hdur = min(int(0.032 * SR), total_n - hstart)
            if hdur > 0:
                hp = np.diff(rng.standard_normal(hdur), prepend=0.0)
                buf[hstart:hstart + hdur] += hp * env_ad(hdur, 0.001, 4.2) * (0.068 if sub in (0.0, 0.5) else 0.038)

    fade = int(0.015 * SR)
    buf[:fade] *= np.linspace(0, 1, fade)
    buf[-fade:] *= np.linspace(1, 0, fade)
    return save_wav('bgm_police_loop.wav', buf)


def synth_v24_sfx():
    """Synthesize 10 brand-new V2.4 Pilot (4) + Police (6) SFX WAVs."""
    rng = np.random.default_rng(24024)
    outputs = []

    # --- PILOT SFX (4) ---
    # 1. sfx_plane_engine: seamless 2.0s warm cartoon single-engine propeller loop!
    dur_s = 2.0
    n = int(dur_s * SR)
    t = np.arange(n) / SR
    # Integer cycles in 2.0s for 100% click-free seamless looping!
    f_eng = 88.0   # 176 exact cycles in 2.0s
    f_prop = 22.0  # 44 exact cycles in 2.0s (3-blade rhythmic flutter)
    flutter = 0.76 + 0.24 * np.sin(2 * np.pi * f_prop * t)
    engine = (0.55 * np.sin(2 * np.pi * f_eng * t)
              + 0.32 * np.sin(2 * np.pi * 2 * f_eng * t)
              + 0.18 * np.sin(2 * np.pi * 3 * f_eng * t)
              + 0.10 * np.sin(2 * np.pi * 4 * f_eng * t))
    engine = np.tanh(1.6 * engine) * flutter
    # Smooth looped propeller wind wash (cross-faded noise)
    raw_w = _bandpass_simple(rng.standard_normal(n + 4096), 8, 48)
    w_loop = raw_w[:n].copy()
    xf = 2048
    fade_u = np.linspace(0.0, 1.0, xf)
    w_loop[:xf] = w_loop[:xf] * fade_u + raw_w[n:n + xf] * (1.0 - fade_u)
    sig = (engine * 0.58 + w_loop * flutter * 0.38) * 0.78
    outputs.append(save_wav('sfx_plane_engine.wav', sig))

    # 2. sfx_plane_ring: joyful soaring aerial checkpoint ring chime + silky sky whoosh!
    n = int(0.52 * SR)
    t = np.arange(n) / SR
    sig = np.zeros(n)
    whoosh = _bandpass_simple(rng.standard_normal(n), 5, 32) * (np.sin(np.pi * t / 0.52) ** 1.4) * 0.55
    sig += whoosh
    for i, freq in enumerate((1046.5, 1318.5, 1567.98, 2093.0)):
        st = int(i * 0.055 * SR)
        ln = n - st
        tt = np.arange(ln) / SR
        chime = (0.68 * np.sin(2 * np.pi * freq * tt) + 0.32 * np.sin(4 * np.pi * freq * tt) * np.exp(-tt * 6.0))
        sig[st:] += chime * env_ad(ln, 0.005, 2.2) * 0.36
    outputs.append(save_wav('sfx_plane_ring.wav', sig))

    # 3. sfx_plane_gear: electromechanical landing-gear hydraulic whirr + crisp metallic lock CLUNK!
    n = int(0.58 * SR)
    t = np.arange(n) / SR
    sig = np.zeros(n)
    # 0.00..0.42s: servo hydraulic whirr
    w_len = int(0.42 * SR)
    tw = np.arange(w_len) / SR
    f_srv = 260.0 + 180.0 * np.sin(np.pi * tw / 0.42)
    ph = 2 * np.pi * np.cumsum(f_srv) / SR
    whirr = (0.45 * np.sin(ph) + 0.25 * np.sin(3 * ph) + _bandpass_simple(rng.standard_normal(w_len), 6, 30) * 0.55)
    sig[:w_len] += whirr * np.minimum(1.0, tw / 0.04) * np.minimum(1.0, (0.42 - tw) / 0.05) * 0.48
    # 0.40s: solid metallic gear-lock CLUNK!
    st = int(0.40 * SR)
    ln = n - st
    tc = np.arange(ln) / SR
    clunk = (np.tanh(2.4 * np.sin(2 * np.pi * np.cumsum(190.0 * np.exp(-tc * 24.0) + 65.0) / SR)) * 0.72
             + 0.35 * np.sin(2 * np.pi * 780.0 * tc) * np.exp(-tc * 26.0)
             + _bandpass_simple(rng.standard_normal(ln), 3, 18) * np.exp(-tc * 40.0) * 1.1)
    sig[st:] += clunk * env_ad(ln, 0.002, 2.8) * 0.80
    outputs.append(save_wav('sfx_plane_gear.wav', sig))

    # 4. sfx_plane_touchdown: runway rubber tire chirp + cushioned strut suspension thump!
    n = int(0.44 * SR)
    t = np.arange(n) / SR
    sig = np.zeros(n)
    # Brief crisp tire-on-asphalt chirp (0..0.14s)
    c_len = int(0.14 * SR)
    tc = np.arange(c_len) / SR
    f_ch = 1650.0 - 420.0 * (tc / 0.14)
    chirp = (np.sin(2 * np.pi * np.cumsum(f_ch) / SR) * 0.42
             + _bandpass_simple(rng.standard_normal(c_len), 2, 12) * 0.85) * env_ad(c_len, 0.008, 2.4)
    sig[:c_len] += chirp * 0.55
    # Cushioned dual-main-wheel touchdown thump
    thump_f = 135.0 * np.exp(-t * 16.0) + 46.0
    thump = np.tanh(2.0 * np.sin(2 * np.pi * np.cumsum(thump_f) / SR)) * env_ad(n, 0.006, 2.2) * 0.78
    roll = _bandpass_simple(rng.standard_normal(n), 14, 60) * env_ad(n, 0.02, 1.4) * 0.45
    sig += thump + roll
    outputs.append(save_wav('sfx_plane_touchdown.wav', sig))

    # --- POLICE SFX (6) ---
    # 5. sfx_police_siren: bright playful cartoon dual-tone patrol siren (friendly wee-woo!)
    n = int(1.20 * SR)
    t = np.arange(n) / SR
    # Smooth lively dual cycle siren sweeping 660 Hz <-> 980 Hz
    f_sir = 820.0 + 170.0 * np.sin(2 * np.pi * 1.6667 * t - np.pi * 0.5)
    ph = 2 * np.pi * np.cumsum(f_sir) / SR
    siren = 0.68 * np.sin(ph) + 0.22 * np.sin(2 * ph) + 0.10 * np.sin(3 * ph)
    env = np.minimum(1.0, t / 0.04) * np.minimum(1.0, (1.20 - t) / 0.08)
    outputs.append(save_wav('sfx_police_siren.wav', siren * env * 0.65))

    # 6. sfx_police_clue: sparkling detective "aha!" discovery chime arpeggio!
    n = int(0.46 * SR)
    sig = np.zeros(n)
    for i, freq in enumerate((783.99, 987.77, 1174.66, 1567.98)):
        st = int(i * 0.068 * SR)
        ln = n - st
        tt = np.arange(ln) / SR
        bell = (0.65 * np.sin(2 * np.pi * freq * tt)
                + 0.25 * np.sin(4 * np.pi * freq * tt) * np.exp(-tt * 7.0)
                + 0.10 * np.sin(6 * np.pi * freq * tt) * np.exp(-tt * 14.0))
        sig[st:] += bell * env_ad(ln, 0.004, 2.3) * 0.40
    outputs.append(save_wav('sfx_police_clue.wav', sig))

    # 7. sfx_police_blaster: punchy cartoon tactical stun-blaster "PEW-ZAP!"
    n = int(0.24 * SR)
    t = np.arange(n) / SR
    f_pew = 1980.0 * np.exp(-t * 17.0) + 230.0
    ph = 2 * np.pi * np.cumsum(f_pew) / SR
    pew = np.tanh(2.0 * (0.72 * np.sin(ph) + 0.28 * np.sin(2 * ph)))
    zing = _bandpass_simple(rng.standard_normal(n), 2, 14) * np.exp(-t * 36.0) * 1.1
    sig = (pew * env_ad(n, 0.002, 2.4) + zing) * 0.80
    outputs.append(save_wav('sfx_police_blaster.wav', sig))

    # 8. sfx_police_hit: satisfying cartoon stun-zap impact + comical electric boing!
    n = int(0.28 * SR)
    t = np.arange(n) / SR
    f_zap = 520.0 + 260.0 * np.sin(2 * np.pi * 24.0 * t) * np.exp(-t * 6.0)
    zap = np.tanh(2.2 * np.sin(2 * np.pi * np.cumsum(f_zap) / SR)) * 0.58
    pop = np.sin(2 * np.pi * (280.0 * np.exp(-t * 18.0) + 95.0) * t) * 0.55
    spark = _bandpass_simple(rng.standard_normal(n), 2, 16) * np.exp(-t * 28.0) * 1.2
    sig = (zap + pop + spark) * env_ad(n, 0.002, 2.5) * 0.80
    outputs.append(save_wav('sfx_police_hit.wav', sig))

    # 9. sfx_police_cuff: iconic crisp double metallic ratchet "CHICK-CLACK!" + confirm chime!
    n = int(0.36 * SR)
    sig = np.zeros(n)
    for st_s, f_mul in [(0.00, 1.00), (0.095, 1.18)]:
        st = int(st_s * SR)
        ln = min(int(0.09 * SR), n - st)
        tt = np.arange(ln) / SR
        ratchet = (0.45 * np.sin(2 * np.pi * 1650.0 * f_mul * tt) * np.exp(-tt * 38.0)
                   + 0.35 * np.sin(2 * np.pi * 2840.0 * f_mul * tt) * np.exp(-tt * 48.0)
                   + 0.25 * np.sin(2 * np.pi * 4120.0 * f_mul * tt) * np.exp(-tt * 65.0)
                   + _bandpass_simple(rng.standard_normal(ln), 2, 10) * np.exp(-tt * 62.0) * 1.4)
        sig[st:st + ln] += ratchet * 0.72
    # Crisp bright justice confirm ping at t=0.18s
    st_p = int(0.17 * SR)
    ln_p = n - st_p
    tp = np.arange(ln_p) / SR
    sig[st_p:] += (0.65 * np.sin(2 * np.pi * 1318.5 * tp) + 0.35 * np.sin(2 * np.pi * 1975.5 * tp)) * env_ad(ln_p, 0.004, 2.8) * 0.36
    outputs.append(save_wav('sfx_police_cuff.wav', sig))

    # 10. sfx_police_wrong: playful gentle cartoon "uh-oh" descending horn double-honk (Eb4 -> C4)
    n = int(0.42 * SR)
    sig = np.zeros(n)
    for st_s, dur_s, freq in [(0.00, 0.16, 311.13), (0.17, 0.24, 261.63)]:
        st = int(st_s * SR)
        ln = min(int(dur_s * SR), n - st)
        tt = np.arange(ln) / SR
        f_bend = freq * (1.0 - 0.06 * (tt / dur_s))
        ph = 2 * np.pi * np.cumsum(f_bend) / SR
        horn = np.tanh(2.1 * (0.60 * np.sin(ph) + 0.30 * np.sin(2 * ph) + 0.16 * np.sin(3 * ph)))
        sig[st:st + ln] += horn * env_ad(ln, 0.008, 1.9) * 0.62
    outputs.append(save_wav('sfx_police_wrong.wav', sig))

    return outputs


if __name__ == '__main__':
    bgm_campus = synth_bgm_campus_loop()
    sfxs_core = synth_all_sfx()
    bgm_badm = synth_bgm_badminton_loop()
    bgm_hq = synth_bgm_hongquan_loop()
    sfxs_v21 = synth_v21_sfx()
    bgm_pilot = synth_bgm_pilot_loop()
    bgm_police = synth_bgm_police_loop()
    sfxs_v24 = synth_v24_sfx()
    all_out = [bgm_campus] + sfxs_core + [bgm_badm, bgm_hq] + sfxs_v21 + [bgm_pilot, bgm_police] + sfxs_v24
    print(f'Generated {len(all_out)} original WAV audio files in {OUT_DIR}:')
    for p, d in all_out:
        print(f'  {os.path.basename(p):28s} {d:.2f}s')
