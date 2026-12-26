#!/usr/bin/env python3
"""
Builds a crisp, weighty, non-harsh Ramayana combat SFX pack by layering REAL
recorded acoustic transients (thunder, temple bell, bronze gong) with carefully
filtered sub-bass punch and velocity-swept air whooshes. Exports mono 44.1 kHz
OGG Vorbis normalized to peak -1.5 dBFS inside Assets/Resources/Audio/SFX/.
"""
import os
import subprocess
import tempfile
import wave
import numpy as np

SR = 44100
DL_DIR = "/Users/adarsh/.gemini/antigravity/brain/6dfa6439-e244-482b-b187-955393e923aa/scratch/audio_dl"
OUT_DIR = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets", "Resources", "Audio", "SFX")


def load_wav_mono(path):
    with tempfile.NamedTemporaryFile(suffix=".wav", delete=False) as tf:
        tmp = tf.name
    subprocess.run(["ffmpeg", "-y", "-hide_banner", "-loglevel", "error", "-i", path, "-ar", str(SR), "-ac", "1", tmp], check=True)
    with wave.open(tmp, "rb") as w:
        raw = w.readframes(w.getnframes())
    os.unlink(tmp)
    data = np.frombuffer(raw, dtype=np.int16).astype(np.float32) / 32768.0
    return data


def biquad_bandpass(x, f0, q=1.5):
    """Simple zero-dependency second-order bandpass filter."""
    w0 = 2.0 * np.pi * f0 / SR
    alpha = np.sin(w0) / (2.0 * q)
    b0 = alpha
    b1 = 0.0
    b2 = -alpha
    a0 = 1.0 + alpha
    a1 = -2.0 * np.cos(w0)
    a2 = 1.0 - alpha
    b0 /= a0; b2 /= a0; a1 /= a0; a2 /= a0
    y = np.zeros_like(x)
    x1 = x2 = y1 = y2 = 0.0
    for i in range(len(x)):
        xi = x[i]
        yi = b0 * xi + b2 * x2 - a1 * y1 - a2 * y2
        y[i] = yi
        x2 = x1; x1 = xi; y2 = y1; y1 = yi
    return y


def lowpass_sweep(x, f_start, f_end):
    """Smooth one-pole lowpass sweep for natural air whooshes & slams."""
    y = np.zeros_like(x)
    n = len(x)
    prev = 0.0
    for i in range(n):
        u = i / max(1, n - 1)
        fc = f_start * ((f_end / max(20.0, f_start)) ** u)
        alpha = float(np.clip(2.0 * np.pi * fc / SR, 0.001, 0.99))
        prev += alpha * (float(x[i]) - prev)
        y[i] = prev
    return y


def highpass_onepole(x, fc):
    alpha = float(np.exp(-2.0 * np.pi * fc / SR))
    y = np.zeros_like(x)
    prev_x = prev_y = 0.0
    for i in range(len(x)):
        yi = alpha * (prev_y + float(x[i]) - prev_x)
        y[i] = yi
        prev_x = float(x[i]); prev_y = yi
    return y


def soft_clip(x, drive=1.4):
    return np.tanh(x * drive) / np.tanh(drive)


def normalize_peak(x, target_db=-1.5):
    peak = float(np.max(np.abs(x))) + 1e-6
    return x * ((10.0 ** (target_db / 20.0)) / peak)


def save_wav(x, filename):
    os.makedirs(OUT_DIR, exist_ok=True)
    x = normalize_peak(x, -1.5)
    # 12ms anti-click fade out at end
    fade_n = min(int(SR * 0.012), len(x) // 4)
    if fade_n > 0:
        x[-fade_n:] *= np.linspace(1.0, 0.0, fade_n)
    pcm = np.clip(x * 32767.0, -32767, 32767).astype(np.int16)
    out = os.path.join(OUT_DIR, filename)
    with wave.open(out, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    print(f"Wrote {filename} ({len(x)/SR:.2f}s, {os.path.getsize(out)//1024} KB)")


def pick_loudest_window(sig, length_s):
    win = int(SR * length_s)
    if len(sig) <= win:
        return np.pad(sig, (0, win - len(sig)))
    energy = np.convolve(sig * sig, np.ones(int(SR * 0.08)), mode="valid")
    start = int(np.argmax(energy))
    start = max(0, min(start - int(SR * 0.02), len(sig) - win))
    return sig[start:start + win].copy()


def main():
    rng = np.random.default_rng(108)
    thunder = load_wav_mono(os.path.join(DL_DIR, "thunder_raw.ogg"))
    gong = load_wav_mono(os.path.join(DL_DIR, "gong_raw.ogg"))
    bell = load_wav_mono(os.path.join(DL_DIR, "templebell_raw.ogg"))

    # 1. Gada Heavy Mace Hit — deep chesty impact + metallic bronze bell transient + crunch
    t = np.arange(int(SR * 0.52)) / SR
    sub = np.sin(2.0 * np.pi * (120.0 * np.exp(-t * 11.0) + 42.0) * t) * np.exp(-t * 9.5)
    crunch = lowpass_sweep(rng.standard_normal(len(t)), 2800, 260) * np.exp(-t * 16.0)
    ring = pick_loudest_window(bell, 0.52) * np.exp(-t * 8.0)
    ring = biquad_bandpass(ring, 520.0, q=1.4)
    save_wav(soft_clip(sub * 1.1 + crunch * 0.65 + ring * 0.45, 1.8), "SFX_GadaHit.wav")

    # 2. Sword Slash — whistling steel arc sweep
    t = np.arange(int(SR * 0.34)) / SR
    n = rng.standard_normal(len(t))
    whoosh = highpass_onepole(lowpass_sweep(n, 4800, 750), 360) * (np.sin(np.pi * np.clip(t / 0.34, 0, 1)) ** 1.35)
    shing = highpass_onepole(pick_loudest_window(bell, 0.34), 2200) * np.exp(-t * 12.0)
    save_wav(whoosh * 1.0 + shing * 0.25, "SFX_SwordSlash.wav")

    # 3. Parry / Counter Clang — resonant royal metal-on-metal ring from real gong + bell!
    t = np.arange(int(SR * 0.65)) / SR
    spark = highpass_onepole(rng.standard_normal(len(t)), 2600) * np.exp(-t * 28.0)
    b_hi = highpass_onepole(pick_loudest_window(bell, 0.65), 1100) * np.exp(-t * 5.2)
    g_mid = biquad_bandpass(pick_loudest_window(gong, 0.65), 880.0, q=1.8) * np.exp(-t * 4.5)
    save_wav(soft_clip(spark * 0.85 + b_hi * 0.95 + g_mid * 0.65, 1.5), "SFX_ParryClang.wav")

    # 4. Bow Shot — taut string twang + crisp arrow fly-by whoosh
    t = np.arange(int(SR * 0.38)) / SR
    twang = (np.sin(2.0 * np.pi * (240.0 * np.exp(-t * 18.0) + 115.0) * t) * 0.7
             + np.sin(2.0 * np.pi * 410.0 * t) * 0.3) * np.exp(-t * 19.0)
    air = highpass_onepole(lowpass_sweep(rng.standard_normal(len(t)), 5400, 900), 650) * np.exp(-t * 11.0)
    save_wav(twang * 0.8 + air * 0.9, "SFX_BowShot.wav")

    # 5. Wind Dash (Vayu Veg) — sweeping airy rush with warm tail
    t = np.arange(int(SR * 0.48)) / SR
    env = np.sin(np.pi * np.clip(t / 0.48, 0, 1)) ** 1.15
    wind = highpass_onepole(lowpass_sweep(rng.standard_normal(len(t)), 620, 3200), 180) * env
    wind2 = lowpass_sweep(rng.standard_normal(len(t)), 2400, 420) * env
    save_wav(wind * 0.7 + wind2 * 0.75, "SFX_WindDash.wav")

    # 6. Quake Slam (Bhumi Bhanjan / Agni Slam) — real thunder + massive sub drop + rock scatter
    t = np.arange(int(SR * 1.15)) / SR
    sub = np.sin(2.0 * np.pi * (105.0 * np.exp(-t * 8.0) + 34.0) * t) * np.exp(-t * 4.5)
    th = pick_loudest_window(thunder, 1.15) * np.exp(-t * 1.9)
    debris = lowpass_sweep(rng.standard_normal(len(t)), 1900, 160) * np.exp(-t * 6.5)
    save_wav(soft_clip(sub * 1.15 + th * 1.05 + debris * 0.55, 1.7), "SFX_QuakeSlam.wav")

    # 7. Enemy Hit — snappy crisp meaty hit confirmation
    t = np.arange(int(SR * 0.22)) / SR
    thump = np.sin(2.0 * np.pi * (165.0 * np.exp(-t * 22.0) + 58.0) * t) * np.exp(-t * 18.0)
    crack = biquad_bandpass(rng.standard_normal(len(t)), 1450.0, q=1.2) * np.exp(-t * 28.0)
    save_wav(soft_clip(thump * 1.0 + crack * 0.85, 1.6), "SFX_EnemyHit.wav")

    # 8. Enemy Defeat — dramatic boom + fading gong echo
    t = np.arange(int(SR * 0.88)) / SR
    boom = np.sin(2.0 * np.pi * (95.0 * np.exp(-t * 7.5) + 36.0) * t) * np.exp(-t * 5.2)
    g_tail = lowpass_sweep(pick_loudest_window(gong, 0.88), 1600, 380) * np.exp(-t * 3.0)
    puff = lowpass_sweep(rng.standard_normal(len(t)), 1400, 220) * np.exp(-t * 7.5)
    save_wav(soft_clip(boom * 0.9 + g_tail * 0.8 + puff * 0.55, 1.5), "SFX_EnemyDefeat.wav")

    # 9. Hero Hit — low warning thud
    t = np.arange(int(SR * 0.30)) / SR
    thud = np.sin(2.0 * np.pi * (110.0 * np.exp(-t * 15.0) + 40.0) * t) * np.exp(-t * 12.0)
    grit = lowpass_sweep(rng.standard_normal(len(t)), 900, 180) * np.exp(-t * 16.0)
    save_wav(soft_clip(thud * 1.15 + grit * 0.55, 1.8), "SFX_HeroHit.wav")


if __name__ == "__main__":
    main()
