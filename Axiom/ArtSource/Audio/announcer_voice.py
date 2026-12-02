"""The stadium announcer's calls, in a voice apart from the ship's.

The ship's own system (Emma, entry_voice.py) speaks close and dry in the cockpit. The announcer is the stadium's: a
woman's voice over the public address, so the treatment is a loudspeaker's band, a little drive, a big hall and two
echoes back off the far walls. Writes Assets/Audio/Stadium/announcer_*.wav (24 kHz, 16-bit mono), which the stadium's
announcer plays. Rerunning replaces the clips in place, so the scene needs no change.

    <voice python> Axiom/ArtSource/Audio/announcer_voice.py                  the stadium's clips
    <voice python> Axiom/ArtSource/Audio/announcer_voice.py --voice af_heart the same in another voice
    <voice python> Axiom/ArtSource/Audio/announcer_voice.py --samples DIR    every candidate voice, to compare

Needs the same voice python and model files as entry_voice.py.
"""
import argparse
from pathlib import Path

import numpy as np
import soundfile
from kokoro_onnx import Kokoro
from scipy import signal

from entry_voice import MODELS, compress, finish, presence, speak

VOICE = "af_bella"
SPEED = 0.88  # slower than the ship's voice: a call across a stadium
CANDIDATES = {"af_bella": "en-us", "af_heart": "en-us", "af_nicole": "en-us", "bf_isabella": "en-gb"}
LINES = {
    "announcer_arrival": "New contender. Prepare for aerial combat.",
    "announcer_clear": "Sector clear.",
    "announcer_final": "Final round. Engage.",
    "announcer_complete": "Match complete. The Gate of Life is open.",
    "announcer_down": "Contender derezzed.",
}
# Loudspeaker band (Hz), presence lift (dB), drive, compressor threshold (dBFS); the hall's pre-delay and decay (s) and
# wet mix; the far walls' echoes as (delay s, gain).
PA = dict(band=(220, 6000), presence=3.0, drive=1.6, threshold=-18, predelay=0.035, decay=2.4, hall=0.32,
          echoes=((0.31, 0.26), (0.62, 0.12)))
TAIL = 2.2  # seconds of hall after the last word

OUT = Path(__file__).resolve().parents[2] / "Assets/Audio/Stadium"


def hall(rate, t, seed=11):
    """A large hall: decaying noise after a short pre-delay, darker as it fades."""
    rng = np.random.default_rng(seed)
    n = int(t["decay"] * rate)
    tail = rng.standard_normal(n) * np.exp(-np.arange(n) * 6.9 / n)  # -60 dB over the decay
    tail = signal.sosfilt(signal.butter(2, 3500, "low", fs=rate, output="sos"), tail)
    return np.concatenate([np.zeros(int(t["predelay"] * rate)), tail])


def treat(x, rate, t=PA):
    x = np.concatenate([x, np.zeros(int(TAIL * rate))])
    x = signal.sosfilt(signal.butter(2, t["band"][0], "high", fs=rate, output="sos"), x)
    x = signal.sosfilt(signal.butter(4, t["band"][1], "low", fs=rate, output="sos"), x)
    x = signal.sosfilt(presence(t["presence"], rate), x)
    x = x / max(1e-9, np.max(np.abs(x)))
    x = np.tanh(t["drive"] * x) / np.tanh(t["drive"])
    x = compress(x, rate, t["threshold"])
    dry = x.copy()
    dark = signal.butter(2, 2500, "low", fs=rate, output="sos")
    for delay, gain in t["echoes"]:
        d = int(delay * rate)
        x[d:] += gain * signal.sosfilt(dark, dry[:-d])
    wet = signal.fftconvolve(dry, hall(rate, t))[:len(x)]
    return x + t["hall"] * wet / max(1e-9, np.max(np.abs(wet))) * np.max(np.abs(dry))


def render(kokoro, text, voice, speed):
    samples, rate = speak(kokoro, text, voice, speed, CANDIDATES[voice])
    return finish(treat(samples, rate), rate), rate


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--voice", default=VOICE, choices=list(CANDIDATES))
    parser.add_argument("--speed", type=float, default=SPEED)
    parser.add_argument("--samples", type=Path, help="write every candidate voice to this folder instead")
    args = parser.parse_args()

    kokoro = Kokoro(str(MODELS / "kokoro-v1.0.onnx"), str(MODELS / "voices-v1.0.bin"))
    if args.samples:
        args.samples.mkdir(parents=True, exist_ok=True)
        for voice in CANDIDATES:
            clips = [render(kokoro, text, voice, args.speed) for text in LINES.values()]
            rate = clips[0][1]
            gap = np.zeros(int(0.3 * rate), dtype=np.float32)
            reel = np.concatenate([part for clip, _ in clips for part in (clip, gap)])
            path = args.samples / f"{voice}.wav"
            soundfile.write(path, reel, rate, subtype="PCM_16")
            print(f"Wrote {path}")
        return

    OUT.mkdir(parents=True, exist_ok=True)
    for name, text in LINES.items():
        samples, rate = render(kokoro, text, args.voice, args.speed)
        path = OUT / f"{name}.wav"
        soundfile.write(path, samples, rate, subtype="PCM_16")
        print(f"Wrote {path} ({len(samples) / rate:.2f} s, {args.voice})")


if __name__ == "__main__":
    main()
