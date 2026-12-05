"""Ship-local surge lanes. The two UV sets carry the stroke profile and its phase."""
import math
import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import form


def lanes():
    angles = (-64, -46, -30, -16, -3, 14, 29, 47, 65)
    for side in (-1, 1):
        for slot, angle in enumerate(angles):
            index = slot + (len(angles) if side > 0 else 0)
            variation = (index * 0.381966 + 0.24) % 1
            phase = (index * 0.618034 + 0.19 + 0.11 * (slot % 3)) % 1
            bearing = math.radians(angle + (3 if side > 0 else -2))
            cosine, sine = math.cos(bearing), math.sin(bearing)
            x = side * (30 + 8 * variation) * cosine
            y = 3 + (19 + 5 * variation) * sine
            yield (x, y), (-side * sine, cosine), 0.105 + 0.075 * variation, phase, variation


form.reset()
vertices = []
faces = []
stroke_uv = []
motion_uv = []
for (x, y), (tx, ty), half_width, phase, variation in lanes():
    start = len(vertices)
    for across, along in ((0, 0), (1, 0), (1, 1), (0, 1)):
        offset = (2 * across - 1) * half_width
        # The undistorted mesh bounds include the whole animated flight path.
        vertices.append(form.point((x + tx * offset, y + ty * offset, -27 + 80 * along)))
        stroke_uv.append((across, along))
        motion_uv.append((phase, variation))
    faces.append(tuple(range(start, start + 4)))

mesh = bpy.data.meshes.new("Surge lanes")
mesh.from_pydata(vertices, [], faces)
mesh.update()
for name, values in (("Stroke", stroke_uv), ("Motion", motion_uv)):
    layer = mesh.uv_layers.new(name=name)
    for loop in mesh.loops:
        layer.data[loop.index].uv = values[loop.vertex_index]
mesh.materials.append(bpy.data.materials.new("RibbonSurgeStreaks"))
lanes_object = bpy.data.objects.new("Surge lanes", mesh)
bpy.context.collection.objects.link(lanes_object)
form.export("Effects", "RibbonSurgeStreaks", [lanes_object])
