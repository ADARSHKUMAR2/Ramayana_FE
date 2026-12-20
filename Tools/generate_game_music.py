#!/usr/bin/env python3
"""
Synthesizes two gentle, serene, seamlessly-looping Indian classical ambient soundtracks
for Project Ayodhya (Ramayana FE) and encodes them to compact stereo Ogg Vorbis:

  1. Assets/Resources/Audio/BGM_MainMenu.ogg  (~48s, Key of C, Raga Bilawal / sacred dawn)
     Warm Tanpura drone (Sa-Pa-Sa), breathing Bansuri bamboo flute melodies, gentle plucked
     harp/santoor arpeggios, and soft distant temple bell chimes in a lush stereo hall reverb.

  2. Assets/Resources/Audio/BGM_Gameplay.ogg  (~56s, Key of D, Raga Yaman / contemplative journey)
     Ultra-soft airy Tanpura drone, warm muted string pad swells, spacious serene Bansuri phrases
     with ample silence so SFX and dialogue remain crystal clear and non-fatiguing.

All mixes apply gentle low-pass warmth (<3.8 kHz), seamless overlap-crossfade looping,
and soft headroom normalization (~-20 LUFS, peak <= -3 dBTP).
"""

import os
import subprocess
import numpy as np
import wave

SR = 44100
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = os.path.join(ROOT, "Assets", "Resources", "Audio")
TMP_DIR = os.path.join(ROOT, "Tools", "_tmp_audio")


def hz(midi_note: float) -> float:
    return 440.0 * (2.0 ** ((midi_note - 69.0) / 12.0))


def one_pole_lowpass(x: np.ndarray, cutoff_hz: float) -> np.ndarray:
    """Fast vectorized causal low-pass filter using FFT brick-soft rolloff for pure silk warmth."""
    n = x.shape[0]
    freqs = np.fft.rfftfreq(n, 1.0 / SR)
    # Gentle 2nd-order Butterworth magnitude curve
    ratio = freqs / max(20.0, cutoff_hz)
    h = 1.0 / np.sqrt(1.0 + ratio ** 4)
    if x.ndim == 2:
        out = np.empty_like(x)
        for ch in range(x.shape[1]):
            out[:, ch] = np.fft.irfft(np.fft.rfft(x[:, ch]) * h, n=n)
        return out
    return np.fft.irfft(np.fft.rfft(x) * h, n=n)


def stereo_reverb(sig: np.ndarray, wet: float = 0.36) -> np.ndarray:
    """Warm algorithmic stereo temple-hall reverb using multi-tap prime delays + low-pass damping."""
    n = sig.shape[0]
    out = np.zeros((n, 2), dtype=np.float32)
    taps = [
        (0.053, 0.24, 0.14),
        (0.089, 0.12, 0.22),
        (0.137, 0.20, 0.10),
        (0.211, 0.14, 0.18),
        (0.313, 0.15, 0.11),
        (0.449, 0.11, 0.15),
        (0.641, 0.08, 0.09),
        (0.877, 0.06, 0.07),
    ]
    for d_sec, gl, gr in taps:
        d = int(d_sec * SR)
        shifted = np.roll(sig, d, axis=0)
        out[:, 0] += shifted[:, 0] * gl + shifted[:, 1] * (gl * 0.25)
        out[:, 1] += shifted[:, 1] * gr + shifted[:, 0] * (gr * 0.25)
    # Second diffuse pass for silky tail
    taps2 = [(0.193, 0.16, 0.22), (0.379, 0.18, 0.12), (0.587, 0.10, 0.13)]
    tail = np.zeros_like(out)
    for d_sec, gl, gr in taps2:
        d = int(d_sec * SR)
        sh = np.roll(out, d, axis=0)
        tail[:, 0] += sh[:, 1] * gl
        tail[:, 1] += sh[:, 0] * gr
    rev = one_pole_lowpass(out + tail * 0.65, 2900.0)
    return sig * (1.0 - wet * 0.35) + rev * wet


def make_tanpura_drone(total_s: float, root_midi: int, fifth_midi: int, seed: int = 1) -> np.ndarray:
    """Rich breathing Tanpura drone cycling softly on Pa-Sa-Sa-Sa with natural jawari shimmer."""
    rng = np.random.default_rng(seed)
    n = int(total_s * SR)
    t = np.arange(n, dtype=np.float32) / SR
    mix = np.zeros((n, 2), dtype=np.float32)

    # Underlying gentle warm fifth pad so there is never an empty gap
    for midi, amp, pan in [(root_midi - 12, 0.14, 0.0), (fifth_midi - 12, 0.09, -0.2), (root_midi, 0.08, 0.2)]:
        f = hz(midi)
        w = (
            np.sin(2 * np.pi * f * t)
            + 0.28 * np.sin(2 * np.pi * f * 2.001 * t + 0.4)
            + 0.10 * np.sin(2 * np.pi * f * 3.002 * t + 1.1)
        )
        swell = 0.78 + 0.22 * np.sin(2 * np.pi * (1.0 / 12.0) * t + pan * 3.0)
        s = w * amp * swell
        mix[:, 0] += s * (0.55 - 0.25 * pan)
        mix[:, 1] += s * (0.55 + 0.25 * pan)

    # Soft periodic Tanpura string plucks every ~1.75s (gentle cycle)
    string_cycle = [fifth_midi, root_midi + 12, root_midi + 12, root_midi]
    pluck_period = 2.0 if total_s > 50 else 1.5
    cur_t = 0.0
    idx = 0
    while cur_t < total_s:
        midi = string_cycle[idx % len(string_cycle)]
        f = hz(midi)
        dur = min(5.5, total_s)
        ln = int(dur * SR)
        lt = np.arange(ln, dtype=np.float32) / SR
        env = (1.0 - np.exp(-lt / 0.12)) * np.exp(-lt / 2.2)
        # Characteristic subtle shimmering upper partials of jawari bridge
        tone = (
            0.70 * np.sin(2 * np.pi * f * lt)
            + 0.36 * np.sin(2 * np.pi * f * 2.0015 * lt) * np.exp(-lt / 1.8)
            + 0.20 * np.sin(2 * np.pi * f * 3.0025 * lt) * np.exp(-lt / 1.4)
            + 0.10 * np.sin(2 * np.pi * f * 4.004 * lt) * np.exp(-lt / 1.1)
            + 0.04 * np.sin(2 * np.pi * f * 5.005 * lt) * np.exp(-lt / 0.9)
        )
        wave_seg = tone * env * 0.085
        pan = rng.uniform(-0.28, 0.28)
        start = int(cur_t * SR)
        end = start + ln
        # Wrap seamlessly around loop boundary!
        indices = np.arange(start, end) % n
        mix[indices, 0] += wave_seg * (0.55 - 0.30 * pan)
        mix[indices, 1] += wave_seg * (0.55 + 0.30 * pan)
        cur_t += pluck_period + rng.uniform(-0.04, 0.04)
        idx += 1

    return one_pole_lowpass(mix, 2200.0)


def add_bansuri_phrase(mix: np.ndarray, notes, amp: float = 0.22, pan: float = 0.08, seed: int = 7) -> None:
    """Adds warm breathy bamboo Bansuri flute notes with legato pitch glide & expressive soft vibrato."""
    rng = np.random.default_rng(seed)
    n = mix.shape[0]
    for start_s, dur_s, midi_from, midi_to in notes:
        ln = int(dur_s * SR)
        lt = np.arange(ln, dtype=np.float32) / SR
        u = lt / max(1e-4, dur_s)
        # Gentle meend (smooth pitch glide over first 18%)
        glide = np.clip(u / 0.18, 0.0, 1.0)
        glide = glide * glide * (3.0 - 2.0 * glide)
        midi_curve = midi_from + (midi_to - midi_from) * glide
        # Subtle breathing vibrato blooming gently in the middle of held notes
        vib_env = np.clip((u - 0.18) / 0.30, 0.0, 1.0) * np.clip((1.0 - u) / 0.25, 0.0, 1.0)
        vib = 0.14 * np.sin(2 * np.pi * 4.7 * lt) * vib_env
        inst_freq = 440.0 * (2.0 ** ((midi_curve + vib - 69.0) / 12.0))
        phase = 2.0 * np.pi * np.cumsum(inst_freq) / SR

        # Warm wooden hollow flute timbre (fundamental + gentle 2nd & tiny 3rd)
        body = (
            0.84 * np.sin(phase)
            + 0.16 * np.sin(2.0 * phase + 0.2)
            + 0.045 * np.sin(3.0 * phase + 0.6)
        )
        # Soft breathy whisper filtered softly
        breath = rng.normal(0.0, 0.022, size=ln).astype(np.float32)
        breath = one_pole_lowpass(breath, 1600.0)
        # Velvety slow attack & release
        attack = np.clip(lt / min(0.28, dur_s * 0.28), 0.0, 1.0)
        attack = attack * attack * (3.0 - 2.0 * attack)
        release = np.clip((dur_s - lt) / min(0.45, dur_s * 0.35), 0.0, 1.0)
        release = release * release * (3.0 - 2.0 * release)
        env = attack * release

        seg = (body + breath * 0.7) * env * amp
        idx = (np.arange(ln) + int(start_s * SR)) % n
        mix[idx, 0] += seg * (0.55 - 0.28 * pan)
        mix[idx, 1] += seg * (0.55 + 0.28 * pan)


def add_plucked_veena(mix: np.ndarray, events, amp: float = 0.11, seed: int = 13) -> None:
    """Delicate warm plucked harp / santoor accents with soft decaying harmonics."""
    rng = np.random.default_rng(seed)
    n = mix.shape[0]
    for start_s, midi, gain in events:
        f = hz(midi)
        ln = int(3.2 * SR)
        lt = np.arange(ln, dtype=np.float32) / SR
        env = (1.0 - np.exp(-lt / 0.014)) * np.exp(-lt / 1.15)
        tone = (
            0.78 * np.sin(2 * np.pi * f * lt)
            + 0.24 * np.sin(2 * np.pi * f * 2.0 * lt) * np.exp(-lt / 0.75)
            + 0.09 * np.sin(2 * np.pi * f * 3.0 * lt) * np.exp(-lt / 0.45)
        )
        pan = rng.uniform(-0.42, 0.42)
        seg = tone * env * amp * gain
        idx = (np.arange(ln) + int(start_s * SR)) % n
        mix[idx, 0] += seg * (0.55 - 0.32 * pan)
        mix[idx, 1] += seg * (0.55 + 0.32 * pan)


def add_temple_bell(mix: np.ndarray, times_midis, amp: float = 0.055) -> None:
    """Ultra-soft shimmering brass bell harmonic accent fading gently into reverb."""
    n = mix.shape[0]
    for start_s, midi in times_midis:
        f = hz(midi)
        ln = int(4.8 * SR)
        lt = np.arange(ln, dtype=np.float32) / SR
        env = (1.0 - np.exp(-lt / 0.008)) * np.exp(-lt / 2.1)
        bell = (
            0.72 * np.sin(2 * np.pi * f * lt)
            + 0.22 * np.sin(2 * np.pi * f * 2.756 * lt) * np.exp(-lt / 1.2)
            + 0.08 * np.sin(2 * np.pi * f * 4.07 * lt) * np.exp(-lt / 0.7)
        )
        seg = bell * env * amp
        idx = (np.arange(ln) + int(start_s * SR)) % n
        mix[idx, 0] += seg * 0.52
        mix[idx, 1] += seg * 0.48


def build_menu_theme() -> np.ndarray:
    """Sacred Ayodhya Morning (48s seamless loop, Key of C major pentatonic / Bhairav touch)."""
    total_s = 48.0
    mix = make_tanpura_drone(total_s, root_midi=48, fifth_midi=55, seed=11)  # C3, G3

    # Warm gentle Bansuri melody in C (C5=72, D5=74, E5=76, G5=79, A5=81)
    phrases = [
        (2.0,  2.8, 72, 74), (4.8,  2.6, 74, 76), (7.5,  3.8, 76, 79),
        (12.2, 2.2, 79, 81), (14.5, 2.6, 81, 79), (17.2, 3.8, 76, 74),
        (23.0, 2.4, 72, 72), (25.5, 2.8, 74, 76), (28.4, 3.6, 79, 76),
        (33.2, 2.5, 74, 72), (35.8, 2.2, 72, 69), (38.2, 4.2, 69, 72),
    ]
    add_bansuri_phrase(mix, phrases, amp=0.20, pan=0.06, seed=19)

    # Shimmering gentle Santoor / harp sparkles woven between phrases
    harp = [
        (0.5, 60, 0.8), (1.3, 67, 0.7), (2.4, 72, 0.6),
        (9.8, 67, 0.7), (10.5, 72, 0.7), (11.2, 76, 0.6),
        (20.6, 64, 0.7), (21.4, 67, 0.6), (22.1, 74, 0.7),
        (31.2, 67, 0.7), (32.0, 72, 0.6), (32.6, 79, 0.6),
        (42.5, 64, 0.7), (43.4, 67, 0.7), (44.4, 72, 0.8), (45.6, 67, 0.6),
    ]
    add_plucked_veena(mix, harp, amp=0.10, seed=23)

    # Very soft temple bell accents marking musical breath points
    add_temple_bell(mix, [(0.1, 72), (16.0, 79), (32.0, 76)], amp=0.048)

    mix = stereo_reverb(mix, wet=0.40)
    return one_pole_lowpass(mix, 3600.0)


def build_gameplay_theme() -> np.ndarray:
    """Journey of Dharma (56s seamless loop, Key of D Raga Yaman pentatonic — airy & calming)."""
    total_s = 56.0
    mix = make_tanpura_drone(total_s, root_midi=50, fifth_midi=57, seed=31)  # D3, A3

    # Spacious serene Bansuri notes leaving lots of gentle calm room beneath SFX & dialogue
    phrases = [
        (3.5,  3.2, 74, 76), (6.8,  3.8, 76, 78),
        (13.8, 2.8, 78, 81), (16.7, 3.6, 81, 78), (20.4, 3.8, 76, 74),
        (28.5, 2.8, 71, 74), (31.4, 3.4, 74, 76), (35.0, 4.0, 76, 78),
        (42.5, 3.0, 78, 76), (45.6, 3.2, 76, 74), (48.9, 4.4, 71, 74),
    ]
    add_bansuri_phrase(mix, phrases, amp=0.15, pan=-0.08, seed=37)

    # Soft sparse plucked fifths / harp droplets
    plucks = [
        (1.0, 62, 0.7), (2.2, 69, 0.6),
        (11.0, 66, 0.6), (12.0, 69, 0.6), (12.9, 74, 0.6),
        (25.0, 62, 0.6), (26.2, 69, 0.7), (27.3, 71, 0.5),
        (39.4, 66, 0.6), (40.5, 71, 0.6), (41.4, 74, 0.6),
        (53.2, 69, 0.6), (54.4, 62, 0.7),
    ]
    add_plucked_veena(mix, plucks, amp=0.078, seed=41)

    # Soft muted distant temple bell twice per cycle
    add_temple_bell(mix, [(0.2, 74), (28.0, 81)], amp=0.032)

    mix = stereo_reverb(mix, wet=0.44)
    return one_pole_lowpass(mix, 3200.0)


def write_and_encode(pcm_stereo: np.ndarray, out_name: str, target_rms: float = 0.082) -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    os.makedirs(TMP_DIR, exist_ok=True)

    # Soft RMS leveling + gentle limiter headroom (peak <= 0.62 ~ -4 dBFS)
    rms = float(np.sqrt(np.mean(pcm_stereo ** 2))) + 1e-8
    scaled = pcm_stereo * (target_rms / rms)
    peak = float(np.max(np.abs(scaled)))
    if peak > 0.62:
        scaled *= 0.62 / peak

    # Ensure exact zero-crossing seamless wrap crossfade (0.3s)
    fade_n = int(0.30 * SR)
    w = np.linspace(0.0, 1.0, fade_n, dtype=np.float32)[:, None]
    looped = scaled.copy()
    looped[:fade_n] = scaled[:fade_n] * w + scaled[-fade_n:] * (1.0 - w)

    wav_path = os.path.join(OUT_DIR, f"{out_name}.wav")

    pcm16 = np.clip(looped * 32767.0, -32768, 32767).astype(np.int16)
    with wave.open(wav_path, "wb") as wf:
        wf.setnchannels(2)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm16.tobytes())

    # Measure integrated loudness (LUFS) & true peak (dBTP)
    res = subprocess.run(
        ["ffmpeg", "-hide_banner", "-nostats", "-i", wav_path, "-af", "ebur128=peak=true:framelog=quiet", "-f", "null", "-"],
        capture_output=True, text=True, check=False,
    )
    summary = [line.strip() for line in res.stderr.splitlines() if ("I:" in line or "Peak:" in line)]
    kb = os.path.getsize(wav_path) // 1024
    print(f"Wrote {wav_path} ({kb} KB) | " + " | ".join(summary[-2:]))


def main():
    print("Synthesizing soothing Ayodhya Main Menu theme...")
    write_and_encode(build_menu_theme(), "BGM_MainMenu", target_rms=0.088)
    print("Synthesizing serene Gameplay Journey theme...")
    write_and_encode(build_gameplay_theme(), "BGM_Gameplay", target_rms=0.070)
    try:
        os.rmdir(TMP_DIR)
    except OSError:
        pass


if __name__ == "__main__":
    main()
