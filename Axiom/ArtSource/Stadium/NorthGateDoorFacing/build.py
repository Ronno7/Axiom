"""Moving face plates on the shut north gate, in metres around the door pivot."""
from pathlib import Path
import sys

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import form as f

f.reset()
vertices = []
faces = []


def facing(outline, hand, level, depth):
    first = len(vertices)
    points = [(hand * x, level * y, depth) for x, y in outline]
    if hand * level < 0:
        points.reverse()
    vertices.extend(f.point(p) for p in points)
    faces.append(tuple(range(first, len(vertices))))


for hand in (-1, 1):
    for level in (-1, 1):
        # Leave a real slit in the shoulder. The dark glass of the moving door shows through.
        facing([(9, 12), (63, 12), (72, 18), (72, 34), (17, 34),
                (17, 30), (8, 23)], hand, level, -3.055)
        facing([(17, 36), (72, 36), (72, 39), (66, 43), (20, 43), (17, 39)],
               hand, level, -3.055)
        facing([(17, 34), (29, 34), (28.5, 34.5), (28.5, 35.5), (29, 36),
                (17, 36)], hand, level, -3.055)
        facing([(65, 34), (72, 34), (72, 36), (65, 36), (65.5, 35.5),
                (65.5, 34.5)], hand, level, -3.055)
    facing([(2, -5), (16, -5), (21, -9), (63, -9), (73, -5), (73, 4),
            (65, 8), (18, 8), (14, 5), (2, 5)], hand, 1, -3.07)

material = bpy.data.materials.new("DarkGray")
material.diffuse_color = (0.13, 0.18, 0.22, 1)
mesh = bpy.data.meshes.new("Shutter shoulders and lock")
mesh.from_pydata(vertices, [], faces)
mesh.update()
if any(face.normal.y < 0.99 for face in mesh.polygons):
    raise ValueError("The shutter facings must look into the arena")
obj = bpy.data.objects.new("Shutter shoulders and lock", mesh)
bpy.context.collection.objects.link(obj)
mesh.materials.append(material)
f.export("Stadium", "NorthGateDoorFacing", [obj])
