"""The ship's voice for the entry: "Shields online." and "Flight control online.", in a calm British woman's voice.

Speech comes from Kokoro, an open text to speech model (Apache 2.0), run locally through kokoro-onnx. Writes
Assets/Audio/Entry/shields_online.wav and flight_control_online.wav (24 kHz, 16-bit mono), which OpeningEntry plays
with their captions. Rerunning with another voice replaces the clips in place, so the scene needs no change.

    <voice python> Axiom/ArtSource/Audio/entry_voice.py                  the entry's clips, in VOICE
    <voice python> Axiom/ArtSource/Audio/entry_voice.py --voice bf_lily  the same, in another voice
    <voice python> Axiom/ArtSource/Audio/entry_voice.py --samples DIR    every British voice, to compare

The voice python is a virtual environment with kokoro-onnx and soundfile installed. The model files
(kokoro-v1.0.onnx, voices-v1.0.bin, from the kokoro-onnx releases) are read from AXIOM_VOICE_MODELS, by default
%LOCALAPPDATA%/AxiomVoice.
"""
import argparse
import os
from pathlib import Path

import numpy as np
import soundfile
from kokoro_onnx import Kokoro

VOICE = "bf_emma"
SPEED = 0.92  # a touch slower than conversation: calm and precise
BRITISH_VOICES = ["bf_emma", "bf_isabella", "bf_alice", "bf_lily"]
LINES = {
    "shields_online": "Shields online.",
    "flight_control_online": "Flight control online.",
}
OUT = Path(__file__).resolve().parents[2] / "Assets/Audio/Entry"
MODELS = Path(os.environ.get("AXIOM_VOICE_MODELS", Path(os.environ.get("LOCALAPPDATA", "~")) / "AxiomVoice")).expanduser()
PEAK = 10 ** (-3 / 20)  # -3 dBFS
FADE = 0.01  # seconds at each end, so the trim never clicks


def speak(kokoro, text, voice, speed):
    samples, rate = kokoro.create(text, voice=voice, speed=speed, lang="en-gb")
    loud = np.flatnonzero(np.abs(samples) > 0.01)
    if loud.size:
        pad = int(0.04 * rate)
        samples = samples[max(0, loud[0] - pad):loud[-1] + pad]
    fade = min(int(FADE * rate), len(samples) // 2)
    ramp = np.linspace(0.0, 1.0, fade)
    samples[:fade] *= ramp
    samples[len(samples) - fade:] *= ramp[::-1]
    return samples * (PEAK / max(1e-6, float(np.max(np.abs(samples))))), rate


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--voice", default=VOICE, choices=BRITISH_VOICES)
    parser.add_argument("--speed", type=float, default=SPEED)
    parser.add_argument("--samples", type=Path, help="write every British voice to this folder instead")
    args = parser.parse_args()

    kokoro = Kokoro(str(MODELS / "kokoro-v1.0.onnx"), str(MODELS / "voices-v1.0.bin"))
    if args.samples:
        args.samples.mkdir(parents=True, exist_ok=True)
        for voice in BRITISH_VOICES:
            clips = [speak(kokoro, text, voice, args.speed) for text in LINES.values()]
            rate = clips[0][1]
            gap = np.zeros(int(0.6 * rate), dtype=np.float32)
            both = np.concatenate([clips[0][0], gap, clips[1][0]])
            path = args.samples / f"{voice}.wav"
            soundfile.write(path, both, rate, subtype="PCM_16")
            print(f"Wrote {path}")
        return

    OUT.mkdir(parents=True, exist_ok=True)
    for name, text in LINES.items():
        samples, rate = speak(kokoro, text, args.voice, args.speed)
        path = OUT / f"{name}.wav"
        soundfile.write(path, samples, rate, subtype="PCM_16")
        print(f"Wrote {path} ({len(samples) / rate:.2f} s, {args.voice})")


if __name__ == "__main__":
    main()
