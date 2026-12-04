"""Single-surface smoked infill for the rectangular rail lattice cells."""
import bpy
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f

f.reset()
# A single surface per cell keeps the tint equal from either side.
name = "LatticePanel"
material = bpy.data.materials.new(name)
material.diffuse_color = (58/255, 83/255, 98/255, .62)
verts, faces = f.parts[("", name)]
for col in range(4):
    for row in range(3):
        x = -18 + 12 * col
        y = (row - 1) * 34 / 3
        outline = f.rect(x, y, 11.77, 34/3 - .22, .43)
        start = len(verts)
        verts.extend(f.point((u, v, 0)) for u, v in outline)
        faces.append(tuple(range(start, start + len(outline))))
f.export("Rail", name)
