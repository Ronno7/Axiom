"""Dark floor block within the original 60 m collision envelope."""
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import form as f
from wall_recess import panel

f.reset()
footprint = f.rect(0, 0, 59.6, 59.6, 2.6)
f.solid(f.BODY, [[(x, y, z) for x, z in footprint] for y in (-30, 29.76)])
for side in range(4):
    def place(u, v, depth):
        d = 29.82 + depth
        return ((u, v, -d), (d, v, u), (-u, v, d), (-d, v, -u))[side]
    panel(place, 31, 17, .12, cut=3.1, line_height=.32)
panel(lambda u, v, d: (u, 29.82 + d, v), 22, 10, .09)
f.export("Stadium", "ArenaEquipmentHouse")
