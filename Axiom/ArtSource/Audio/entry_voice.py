"""The ship's voice for the entry: "Shields online." and "Flight control online.", in a calm British woman's voice.

Speech comes from Kokoro, an open text to speech model (Apache 2.0), run locally through kokoro-onnx. A treatment
then makes it the cockpit's own system speaking rather than a studio recording: the lows and the airy top cut away, a
presence lift, light saturation and compression, a short metallic comb, a slightly coarse digital edge and a cockpit
sized room. Writes Assets/Audio/Entry/shields_online.wav and flight_control_online.wav (24 kHz, 16-bit mono), which
OpeningEntry plays with their captions. Rerunning replaces the clips in place, so the scene needs no change.

    <voice python> Axiom/ArtSource/Audio/entry_voice.py                      the entry's clips
    <voice python> Axiom/ArtSource/Audio/entry_voice.py --treatment radio    the same, treated harder
    <voice python> Axiom/ArtSource/Audio/entry_voice.py --samples DIR        every voice and treatment, to compare

The voice python is a virtual environment with kokoro-onnx, soundfile and scipy installed. The model files
(kokoro-v1.0.onnx, voices-v1.0.bin, from the kokoro-onnx releases) are read from AXIOM_VOICE_MODELS, by default
%LOCALAPPDATA%/AxiomVoice.
"""
import argparse
import os
from pathlib import Path

import numpy as np
import soundfile
from kokoro_onnx import Kokoro
from scipy import signal

VOICE = "bf_emma"
SPEED = 0.92  # a touch slower than conversation: calm and precise
BRITISH_VOICES = ["bf_emma", "bf_isabella", "bf_alice", "bf_lily"]
LINES = {
    "shields_online": "Shields online.",
    "flight_control_online": "Flight control online.",
}

# Each treatment: band (Hz), presence lift (dB at 2.5 kHz), saturation drive, compressor threshold (dBFS), metallic comb
# (ms, mix), bit depth, room mix. "cockpit" is the game's; "light" and "radio" bracket it for comparison.
TREATMENT = "cockpit"
TREATMENTS = {
    "clean": None,
    "light": dict(band=(180, 7500), presence=2.0, drive=1.3, threshold=-16, comb=(9.0, 0.12), bits=16, room=0.06),
    "cockpit": dict(band=(250, 5500), presence=4.0, drive=2.0, threshold=-20, comb=(9.0, 0.22), bits=12, room=0.10),
    "radio": dict(band=(400, 3400), presence=6.0, drive=3.5, threshold=-24, comb=(6.5, 0.30), bits=10, room=0.04),
}

OUT = Path(__file__).resolve().parents[2] / "Assets/Audio/Entry"
MODELS = Path(os.environ.get("AXIOM_VOICE_MODELS", Path(os.environ.get("LOCALAPPDATA", "~")) / "AxiomVoice")).expanduser()
PEAK = 10 ** (-3 / 20)  # -3 dBFS
FADE = 0.01  # seconds at each end, so the trim never clicks
TAIL = 0.12  # seconds of room after the last word


def speak(kokoro, text, voice, speed, lang="en-gb"):
    samples, rate = kokoro.create(text, voice=voice, speed=speed, lang=lang)
    loud = np.flatnonzero(np.abs(samples) > 0.01)
    if loud.size:
        pad = int(0.04 * rate)
        samples = samples[max(0, loud[0] - pad):loud[-1] + pad]
    return samples.astype(np.float64), rate


def presence(gain_db, rate, centre=2500.0, q=1.0):
    """A peaking EQ section (RBJ cookbook) as second order sections."""
    a = 10 ** (gain_db / 40)
    w = 2 * np.pi * centre / rate
    alpha = np.sin(w) / (2 * q)
    b = [1 + alpha * a, -2 * np.cos(w), 1 - alpha * a]
    d = [1 + alpha / a, -2 * np.cos(w), 1 - alpha / a]
    return np.array([[b[0] / d[0], b[1] / d[0], b[2] / d[0], 1.0, d[1] / d[0], d[2] / d[0]]])


def compress(x, rate, threshold_db, ratio=4.0, attack=0.003, release=0.08):
    """Feed forward peak compressor, so every word sits at the same level."""
    up, down = np.exp(-1 / (attack * rate)), np.exp(-1 / (release * rate))
    level, gain = 0.0, np.ones_like(x)
    threshold = 10 ** (threshold_db / 20)
    for i, s in enumerate(np.abs(x)):
        k = up if s > level else down
        level = k * level + (1 - k) * s
        if level > threshold:
            gain[i] = (threshold * (level / threshold) ** (1 / ratio)) / level
    return x * gain


def room(rate, seconds=0.06, seed=7):
    """A small, dark cockpit: decaying noise, low passed."""
    rng = np.random.default_rng(seed)
    n = int(seconds * rate)
    impulse = rng.standard_normal(n) * np.exp(-np.arange(n) / (0.012 * rate))
    return signal.sosfilt(signal.butter(2, 3000, "low", fs=rate, output="sos"), impulse)


def treat(x, rate, t):
    if t is None:
        return x
    x = np.concatenate([x, np.zeros(int(TAIL * rate))])
    x = signal.sosfilt(signal.butter(2, t["band"][0], "high", fs=rate, output="sos"), x)
    x = signal.sosfilt(signal.butter(4, t["band"][1], "low", fs=rate, output="sos"), x)
    x = signal.sosfilt(presence(t["presence"], rate), x)
    x = x / max(1e-9, np.max(np.abs(x)))
    x = np.tanh(t["drive"] * x) / np.tanh(t["drive"])
    x = compress(x, rate, t["threshold"])
    delay, mix = int(t["comb"][0] / 1000 * rate), t["comb"][1]
    x = x + mix * np.concatenate([np.zeros(delay), x[:-delay]])
    wet = np.convolve(x, room(rate))[:len(x)]
    x = x + t["room"] * wet / max(1e-9, np.max(np.abs(wet))) * np.max(np.abs(x))
    steps = 2 ** (t["bits"] - 1)
    x = x / max(1e-9, np.max(np.abs(x)))
    return np.round(x * steps) / steps


def finish(x, rate):
    fade = min(int(FADE * rate), len(x) // 2)
    ramp = np.linspace(0.0, 1.0, fade)
    x = x.copy()
    x[:fade] *= ramp
    x[len(x) - fade:] *= ramp[::-1]
    return (x * (PEAK / max(1e-9, float(np.max(np.abs(x)))))).astype(np.float32)


def render(kokoro, text, voice, speed, treatment):
    samples, rate = speak(kokoro, text, voice, speed)
    return finish(treat(samples, rate, TREATMENTS[treatment]), rate), rate


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--voice", default=VOICE, choices=BRITISH_VOICES)
    parser.add_argument("--speed", type=float, default=SPEED)
    parser.add_argument("--treatment", default=TREATMENT, choices=list(TREATMENTS))
    parser.add_argument("--samples", type=Path, help="write every voice and treatment to this folder instead")
    args = parser.parse_args()

    kokoro = Kokoro(str(MODELS / "kokoro-v1.0.onnx"), str(MODELS / "voices-v1.0.bin"))
    if args.samples:
        args.samples.mkdir(parents=True, exist_ok=True)
        pairs = [(v, "clean") for v in BRITISH_VOICES] + [(args.voice, t) for t in TREATMENTS if t != "clean"]
        for voice, treatment in pairs:
            clips = [render(kokoro, text, voice, args.speed, treatment) for text in LINES.values()]
            rate = clips[0][1]
            both = np.concatenate([clips[0][0], np.zeros(int(0.6 * rate), dtype=np.float32), clips[1][0]])
            path = args.samples / (f"{voice}.wav" if treatment == "clean" else f"{voice}-{treatment}.wav")
            soundfile.write(path, both, rate, subtype="PCM_16")
            print(f"Wrote {path}")
        return

    OUT.mkdir(parents=True, exist_ok=True)
    for name, text in LINES.items():
        samples, rate = render(kokoro, text, args.voice, args.speed, args.treatment)
        path = OUT / f"{name}.wav"
        soundfile.write(path, samples, rate, subtype="PCM_16")
        print(f"Wrote {path} ({len(samples) / rate:.2f} s, {args.voice}, {args.treatment})")


if __name__ == "__main__":
    main()
