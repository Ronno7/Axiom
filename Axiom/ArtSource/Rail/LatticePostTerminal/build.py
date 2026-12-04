"""Contacts at the ends of a 34 m lattice post, on the blocked side of its cyan edge."""
from pathlib import Path
import sys
import bpy
sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import form as f


def terminal(top):
    def height(y):
        return 34 - y if top else y

    profile = [(-.71, .18), (-5.85, .18), (-5.85, 1.26), (-4.86, 2.21),
               (-4.86, 4.70), (-3.10, 6.18), (-1.55, 6.18), (-.71, 5.10)]
    f.polygon(f.BODY, [(x, height(y)) for x, y in profile], -.46, .46)
    for face in (-1, 1):
        f.box(f.VOID, -2.67, height(2.98), face * .482, 3.38, 4.15, .044, .62)
        f.box(f.BODY, -2.55, height(3.12), face * .522, 2.45, 2.94, .03, .36)
        f.box(f.LINE, -2.14, height(3.05), face * .55, .31, 1.55, .018, .09)
        for y in (1.07, 4.86):
            f.box(f.LAMP, -3.39, height(y), face * .52, .37, .19, .028, .05)
        for x in (-4.52, -3.87):
            f.box(f.VOID, x, height(.51), face * .482, .29, .46, .038, .06)


f.reset()
terminal(False)
terminal(True)
# The shoe wraps the bottom contact on the blocked side, clear of its lamps and two recesses.
steel = bpy.data.materials.new("DarkGray")
steel.diffuse_color = (.15, .20, .25, 1)
shoe = [(-5.78, .04), (-.80, .04), (-.80, 1.59), (-1.36, 1.59), (-1.67, .78),
        (-3.57, .78), (-3.57, .25), (-4.89, .25), (-4.89, .89), (-5.16, 1.69),
        (-5.67, 1.69), (-5.78, 1.50)]
f.polygon("DarkGray", shoe, -.555, .555)
f.export("Rail", "LatticePostTerminal")
