"""Practice tower in a 30 x 150 x 30 m envelope with recessed access galleries on all faces."""
from pathlib import Path
import sys
sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import bpy
import form as f
from wall_recess import panel

f.reset()
STEEL = "DarkGray"
bpy.data.materials.new(STEEL).diffuse_color = (.15,.20,.23,1)

# A recessed neck and four steel cap castings fit between the original corner uprights.
f.box(f.BODY, 0, -2.2, 0, 28.7, 145.5, 28.7)
f.box(f.BODY, 0, 72.75, 0, 26, 4.4, 26, .4)
for x in (-8.1, 8.1):
    for z in (-8.1, 8.1):
        f.box(STEEL, x, 72.50, z, 13.7, 4.1, 13.7, .8)
f.box(f.BODY, 0, 74.55, 0, 26.8, .8, 26.8, .6)
for x in (-14.1,14.1):
    for z in (-14.1,14.1):
        f.box(f.BODY,x,0,z,1.8,150,1.8,.12)

for side in range(4):
    def place(u, v, d):
        return ((u, v, -d), (d, v, u), (-u, v, d), (-d, v, -u))[side]
    panel(lambda u, v, d: place(u, 4 + v, 14.43 + d), 17.2, 26, .18,
          cut=2.8, edging=.38, line_height=.31)
    for level in (-57, 60):
        lens = f.rect(0, level, 1.1, 3.5, .22)
        f.solid(f.LAMP, [[place(u, v, d) for u, v in lens] for d in (14.41, 14.53)])
f.export("Stadium", "PracticeTower")
