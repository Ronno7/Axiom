"""Flush entrance plates and work lights on the fixed 160 x 100 m gate jambs."""
from pathlib import Path
import sys
sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import bpy
import form as f

f.reset()
STEEL = "DarkGray"
bpy.data.materials.new(STEEL).diffuse_color = (.12, .18, .22, 1)

for side in (-1, 1):
    # A continuous backing and three inset plates fit between the throat and lower gallery.
    f.box(f.BODY, side * 89.7, .1, -.12, 19.2, 99.6, .3, 1.2)
    for height in (-33, 0, 33):
        f.box(STEEL, side * 90.2, height, -.38, 16.7, 31.5, .34, 2)
        f.box(f.BODY, side * 90.8, height, -.61, 11.5, 26.4, .25, 1.4)
        f.box(f.LINE, side * 92.5, height, -.79, 1.5, 21.6, .18, .55)
        for dy in (-9, 9):
            f.box(STEEL, side * 87.3, height + dy, -.8, 4.8, .8, .19, .24)
    for height in (-33.5, 33.5):
        f.box(f.LAMP, side * 83.65, height, -.7, 2.2, 16, .25, .7)
    # These ribbons sit on the existing throat surface. The closed door hides the aft pair.
    for depth in (6, 24.5):
        f.box(STEEL, side * 80.02, 0, depth, .12, 96, 5.4)
        for height in (-24.6, 24.6):
            f.box(f.LAMP if depth > 15 else f.LINE, side * 79.91, height, depth, .14, 44.8, 2.35)
    for x in (38, 66):
        f.box(f.BODY, side * x, 53.8, -.36, 26.8, 6.3, .64, 1.2)
        f.box(STEEL, side * x, 53.5, -.88, 25.5, 4.3, .44, .75)
    f.box(f.LAMP, side * 66, 53.55, -1.23, 23.8, 1.88, .27, .58)
    f.box(f.LINE, side * 38, 53.55, -1.23, 16.4, .68, .27, .22)
    # Visible overhead on the opening side of the raised door.
    for depth in (6, 25):
        f.box(STEEL, side * 60, 50.01, depth, 39.8, .13, 6)
        f.box(f.LAMP if depth > 15 else f.LINE, side * 60, 49.88, depth, 36, .14, 2.8)
f.export("Stadium", "GateLightReveal")
