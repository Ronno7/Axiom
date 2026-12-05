"""A dark wall recess beneath the Armoury feed, in its ceiling-relative joint frame."""

from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import form as f
from wall_recess import panel, joined

f.reset()
panel(lambda u, v, d: (-53.965 + d, 16.5 + v - 48, u), 36, 17, 0.11)
f.export("Rail", "RailArmouryReceivingBay", joined("Cassette receivers and return tracks"))

