from pathlib import Path
import sys
import bpy
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from kit_hulls import Kit, f

k = Kit("RailHatch")
# The back of the coffer is at y=0. Its lips and inspection lamps face the approaching ship.
k.prism("Hatch bed", f.rect(0,0,25,32,3.3), -1.35,-.18,"xz",f.VOID)
for s in (-1,1):
    k.prism("Split leaf", f.rect(s*4.9,0,9.25,24.8,1.9), -2.6,-1.38,"xz")
    outline=[(s*7.9,-1.15),(s*13.2,-1.15),(s*13.2,-5.5),(s*11.1,-8.45),(s*8.9,-8.45),(s*7.9,-6.1)]
    k.prism("Coffer rail",outline,-13.3,13.3)
    k.box("Bearing inset",(s*10,-8.47,0),(1.25,.08,20.8),f.VOID,False)
    k.box("Guide inlay",(s*10,-8.54,0),(.50,.09,17.6), f.LINE,False)
    k.prism("End shoe", f.rect(0,s*13.9,23.5,4,1.55),-5.4,-.65,"xz")
    for z in (-8,0,8):
        k.box("Door seam",(s*4.9,-2.68,z),(6.5,.12,.26),f.LINE,False)
    k.box("Inspection lamp",(s*5.7,-5.46,-13.6),(4.1,.12,.75),f.LAMP,False)
# The dark insert sits on the underside of each steel leaf, behind its original light seams.
vertices, faces = f.parts[("", f.VOID)]
inset_height = -2.64
for side in (-1, 1):
    for z in (-8, 0, 8):
        outline = f.rect(side * 4.9, z, 6.8, 5.6, .95)
        first = len(vertices)
        vertices.extend(f.point((x, inset_height, depth)) for x, depth in outline)
        faces.append(tuple(range(first, first + len(outline))))

objects = f.mesh_objects()
# Keep the imported mesh IDs and the existing four renderer slots on both hatches.
steel = bpy.data.materials.new("DarkGray")
steel.diffuse_color = (.15, .21, .26, 1)
structure = next(obj for obj in objects if obj.name == "Structure")
structure.data.materials[0] = steel
recesses = next(obj.data for obj in objects if obj.name == "Recesses")
for face in recesses.polygons:
    if abs(face.center.z - inset_height) < .001 and face.normal.z > 0:
        face.flip()
recesses.update()
k.export(objects=objects)
