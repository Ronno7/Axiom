"""Flush steel surrounds for the timing lamps beside the five slow Weave crossings."""
from pathlib import Path
import sys
import bpy

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import form as f

f.reset()
steel = bpy.data.materials.new("DarkGray")
steel.diffuse_color = (.15, .21, .26, 1)
vertices, faces = f.parts[("", steel.name)]

def plate(side, outline):
    first = len(vertices)
    vertices.extend(f.point((side * 35.975, y - 34, z)) for z, y in outline)
    faces.append(tuple(range(first, first + len(outline))))

for side in (-1, 1):
    # The long lower lens nearly touches a passage rib. Leave that end of its mount open.
    plate(side, [(-.26,5.67),(-5.98,5.67),(-6.48,5.17),(-6.48,4.45),
                 (-5.98,3.93),(-.26,3.93),(-.26,4.18),(-4.60,4.18),
                 (-4.75,4.33),(-4.75,5.27),(-4.60,5.42),(-.26,5.42)])
    for y, outer_z, width, height, lens_width, lens_height in (
        (6.45, -3.2, 5.35, 1.38, 1.8, .64),
        (18.5, -2.9, 4.8, 1.95, 2.2, .92),
    ):
        rim = f.rect(outer_z, y, width, height, .32)
        opening = f.rect(-2.4, y, lens_width + .35, lens_height + .30, .08)
        for corner in range(len(rim)):
            adjacent = (corner + 1) % len(rim)
            plate(side, [rim[corner], rim[adjacent], opening[adjacent], opening[corner]])

objects = f.mesh_objects()
mesh = objects[0].data
for face in mesh.polygons:
    # Blender X runs opposite game X. The visible side of each plate faces the cockpit.
    if face.normal.x * face.center.x > 0:
        face.flip()
mesh.update()
f.export("Rail", "RailWeaveLampMount", objects)
