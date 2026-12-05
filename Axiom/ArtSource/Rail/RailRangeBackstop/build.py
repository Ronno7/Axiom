"""A recessed mark on each closed leaf behind the firing targets."""

from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import form as f
from wall_recess import panel

f.reset()
for side in (-1, 1):
    panel(lambda u, v, d: (1.28 + d, 16.2 + v, side * 7.3 + u), 11.4, 15.8, 0.065,
          cut=1.75, edging=0.23, line_height=0.19)
f.export("Rail", "RailRangeBackstop")

