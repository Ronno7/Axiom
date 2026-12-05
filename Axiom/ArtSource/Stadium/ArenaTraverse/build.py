"""A dark traverse in the original 110 × 40 × 24 m collision box."""
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import form as f
from wall_recess import panel

f.reset()
foot = f.rect(0, 0, 109.7, 23.55, 1.3)
f.solid(f.BODY, [[(x, y, z) for x, z in foot] for y in (-20, 19.75)])
for side in (-1, 1):
    panel(lambda u, v, d: (u, v + 2, side * (11.82 + d)), 39, 14, .10,
          cut=2.4, edging=.32, line_height=.27)
f.export("Stadium", "ArenaTraverse")
