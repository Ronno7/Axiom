"""Two recessed stations on a Trench wall. The upper wall stays bare."""

from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import form as f
from wall_recess import panel

f.reset()
for z in (-24, 24):
    panel(lambda u, v, d: (0.025 + d, 22 + v, z + u), 26, 20, 0.075)
f.export("Rail", "RailTrenchServiceBay")

