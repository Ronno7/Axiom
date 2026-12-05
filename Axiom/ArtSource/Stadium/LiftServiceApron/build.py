"""Two understated floor marks outside the moving lift deck."""
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import form as f
from wall_recess import panel

f.reset()
for z in (-22.8, 20.4):
    panel(lambda u, v, d: (u, .009 + d, z + v), 18.0, 4.2, .018,
          cut=.85, edging=.16, line_height=.14)
f.export("Stadium", "LiftServiceApron")
