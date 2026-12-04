"""A maintenance gallery cast into the pilot-facing skin of the first lattice header."""
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from kit_hulls import Kit, f
import bpy

# The roof joint sits at y=140. The header has a one-metre collider centred on z=0.
# All surfaces fit between its front face (-0.5) and the underlying wall surface (0).
kit = Kit("RailTrenchGallery", 140)
steel = "DarkGray"
bpy.data.materials.new(steel).diffuse_color = (.15, .21, .25, 1)
kit.prism("Lower chord", f.rect(0, 59, 70.4, 2.4, .7), -.39, -.025, material=steel, solid=False)
kit.prism("Handrail", f.rect(0, 68.2, 70.4, 1.3, .45), -.34, -.025, material=steel, solid=False)
for x in range(-35, 35, 10):
    kit.strip(steel, (x, 60, -.19), (x+5, 67.8, -.19), 1.10, .25)
    kit.strip(steel, (x+5, 67.8, -.19), (x+10, 60, -.19), 1.10, .25)
for x in (-31, 31):
    kit.prism("Wall bearing", f.rect(x, 63.5, 4.8, 11.7, 1.2), -.28, -.02, material=steel, solid=False)
kit.prism("Inspection cabinet", f.rect(-5, 64, 7.2, 5.5, .95), -.41, -.025, material=steel, solid=False)
for y in (63.1, 64.3, 65.5):
    kit.box("Louvre", (-5, y, -.43), (4.7, .28, .03), f.BODY, False)
kit.export()
