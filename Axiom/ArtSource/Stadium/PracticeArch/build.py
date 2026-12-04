"""Castings for the practice arch, inside the two original posts and their 70 m lintel."""
from pathlib import Path
import sys
import bpy

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import form as f

f.reset()
steel = "DarkGray"
bpy.data.materials.new(steel).diffuse_color = (.16, .21, .25, 1)

def shaft(x, levels):
    return [[(a, y, b) for a,b in f.rect(x, 0, w, d, bevel)] for y,w,d,bevel in levels]

for x in (-32, 32):
    f.solid(f.BODY, shaft(x, [(0,5.98,5.84,.35), (8,5.98,5.84,.35), (11,5.56,5.56,.48),
                               (72,5.56,5.56,.48), (76,5.98,5.84,.35), (90,5.98,5.84,.35)]))
    for side in (-1,1):
        # Two broad recessed channels and the bearing housings read from either side in the duel.
        for y, height, width in ((5.0,7.6,4.8), (41.4,55,3.75), (81,13,4.9)):
            depth = side*(2.82 if y==41.4 else 2.947)
            f.box(steel,x,y,depth,width,height,.06,.65)
        f.box(steel,x+side*2.84,43,0,.12,52,2.75)
        for y in (77.2,79.2,81.2):
            f.box(f.BODY,x,y,side*2.987,2.9,.55,.018)
    for y in (11.4,71.6):
        f.solid(steel,shaft(x, [(y-.45,5.88,5.88,.34), (y+.45,5.88,5.88,.34)]))
# Both outer faces of the lintel have four access covers and separate bearing ends.
f.box(f.BODY,0,93,0,70,6,5.72,.46)
for z in (-2.93,2.93):
    for x,w in ((-31.5,5.9),(-21,13),(-7,12.1),(7,12.1),(21,13),(31.5,5.9)):
        f.box(steel,x,93,z,w,3.7,.12,.82)
    for x in (-32,32):
        f.box(f.BODY,x,93,z*1.023,2.7,.75,.003,.26)
f.export("Stadium","PracticeArch")
