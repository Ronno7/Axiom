"""Steel entrance heads and intermediate landings between lower gallery seat banks."""
from pathlib import Path
import sys

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import form as f

f.reset()
vertices = []
faces = []


def plate(outline, depth):
    first = len(vertices)
    vertices.extend(f.point((x, y, depth)) for x, y in outline)
    faces.append(tuple(range(first, len(vertices))))


def open_frame(center_x, center_y, width, height, opening_width, opening_height):
    outer = f.rect(center_x, center_y, width, height, 1.0)
    inner = f.rect(center_x, center_y, opening_width, opening_height, 0.45)
    for index, corner in enumerate(outer):
        following = (index + 1) % len(outer)
        plate((corner, outer[following], inner[following], inner[index]), -0.19)


for aisle in (-31.5, 31.5):
    # The two breaks in the upright expose the original solid gallery through the openings.
    for bottom, top in ((-22, -1.05), (4.45, 22)):
        plate(f.rect(aisle, (bottom + top) / 2, 5.6, top - bottom), -0.17)
    plate([(aisle - 2.8, 22), (aisle + 2.8, 22),
           (aisle + 10.5, 23), (aisle - 10.5, 23)], -0.17)
    open_frame(aisle, 26.4, 23, 6.8, 11, 3.6)
    open_frame(aisle, 1.7, 25.5, 5.5, 13.2, 2.25)

mesh = bpy.data.meshes.new("Gallery entrance facings")
mesh.from_pydata(vertices, [], faces)
mesh.update()
if any(face.normal.y < 0.99 for face in mesh.polygons):
    raise ValueError("Gallery entrance faces must look into the arena")
material = bpy.data.materials.new("DarkGray")
material.diffuse_color = (0.13, 0.18, 0.22, 1)
mesh.materials.append(material)
facings = bpy.data.objects.new("Gallery entrance facings", mesh)
bpy.context.collection.objects.link(facings)
f.export("Stadium", "GalleryAccessTier", [facings])
