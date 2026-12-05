"""One level inlay in the low wall below a firing station."""

from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import form as f
from wall_recess import panel

f.reset()
panel(lambda u, v, d: (0.035 + d, 4.1 + v, u), 16, 3.8, 0.055, cut=1.15, line_height=0.16)
f.export("Rail", "RailLauncherService")

