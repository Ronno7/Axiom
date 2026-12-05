"""A short horizontal index on each boost bay, with the wall visible between stations."""

from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import form as f
from wall_recess import panel

f.reset()
panel(lambda u, v, d: (0.025 + d, 12 + v, u), 21, 4.2, 0.055, cut=1.35, line_height=0.22)
f.export("Rail", "RailBoostFitting")

