"""One recessed station on either side of the moving door's centre seam."""
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import form as f
from wall_recess import panel, joined

f.reset()
for side in (-1, 1):
    panel(lambda u, v, d: (side * 40 + u, v + 3, -3.07 - d), 47, 21, .10,
          cut=4.1, edging=.55, line_height=.42)
f.export("Stadium", "NorthGateDoorFacing", joined("Shutter shoulders and lock"))
