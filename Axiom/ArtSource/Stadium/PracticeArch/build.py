"""Castings for the practice arch, inside the two original posts and their 70 m lintel."""
from pathlib import Path
import sys
import bpy

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import form as f
from wall_recess import panel

f.reset()
steel = "DarkGray"
bpy.data.materials.new(steel).diffuse_color = (.16, .21, .25, 1)

def shaft(x, levels):
    return [[(a, y, b) for a,b in f.rect(x, 0, w, d, bevel)] for y,w,d,bevel in levels]

for x in (-32, 32):
    f.solid(f.BODY, shaft(x, [(0,5.98,5.84,.35), (8,5.98,5.84,.35), (11,5.56,5.56,.48),
                               (72,5.56,5.56,.48), (76,5.98,5.84,.35), (90,5.98,5.84,.35)]))
    for side in (-1, 1):
        panel(lambda u, v, d: (x + u, 40 + v, side * (2.82 + d)), 4.5, 10.2, .08,
              cut=.9, edging=.13, line_height=.15)
    for y in (11.4,71.6):
        f.solid(steel,shaft(x, [(y-.45,5.88,5.88,.34), (y+.45,5.88,5.88,.34)]))
# The unbroken lintel frames the floor sightline.
f.box(f.BODY,0,93,0,70,6,5.72,.46)
f.export("Stadium","PracticeArch")
