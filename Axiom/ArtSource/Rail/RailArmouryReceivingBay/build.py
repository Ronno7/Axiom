"""One recessed cassette station on the left wall under an existing Armoury feed span."""
from pathlib import Path
import sys

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import form as f

f.reset()
vertices = []
faces = []


def face(points):
    first = len(vertices)
    vertices.extend(f.point((x, y - 48, z)) for x, y, z in points)
    faces.append(tuple(range(first, len(vertices))))


def wall(outline, relief):
    # In this section the vertical left wall meets the 45-degree shoulder at y=32.
    face([(-54 + max(0, y - 32) + relief, y, z) for z, y in outline])


def surround(outer, opening, relief):
    for i, corner in enumerate(outer):
        following = (i + 1) % len(outer)
        wall([corner, outer[following], opening[following], opening[i]], relief)


surround(f.rect(0, 16.5, 43, 25, 3.6), f.rect(0, 16.5, 37, 19, 1.6), 0.035)
for height in (10.5, 16.5, 22.5):
    surround(f.rect(-4.2, height, 24, 4.55, 1.15),
             f.rect(-4.2, height, 14, 1.25, 0.35), 0.050)

# The narrow return track sits beside the stacked cassettes inside the same dark recess.
for z in (10.2, 17.0):
    wall(f.rect(z, 16.5, 0.9, 17.1, 0.32), 0.035)
for height in (11.6, 16.5, 21.4):
    wall(f.rect(13.6, height, 4.9, 2.25, 0.6), 0.050)

for z in (-12, 12):
    # Follow both wall planes. The shoes turn onto the roof at the existing hanger centres.
    for bottom, top in ((29, 32), (32, 47.96)):
        wall([(z - 2.05, bottom), (z + 2.05, bottom),
              (z + 2.05, top), (z - 2.05, top)], 0.035)
    face([(-38.005, 47.96, z - 2.05), (-38.005, 47.96, z + 2.05),
          (-35.8, 47.96, z + 1.20), (-35.8, 47.96, z - 1.20)])

mesh = bpy.data.meshes.new("Cassette receivers and return tracks")
mesh.from_pydata(vertices, [], faces)
mesh.update()
if any(p.normal.x > 0.01 or p.normal.z > 0.01 for p in mesh.polygons):
    raise ValueError("The receiving faces must point into the passage")
material = bpy.data.materials.new("DarkGray")
material.diffuse_color = (0.15, 0.20, 0.25, 1)
mesh.materials.append(material)
receiver = bpy.data.objects.new("Cassette receivers and return tracks", mesh)
bpy.context.collection.objects.link(receiver)
f.export("Rail", "RailArmouryReceivingBay", [receiver])
