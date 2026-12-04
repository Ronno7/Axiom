from pathlib import Path
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f
from form import BODY,LINE,LAMP,VOID,PANE,box,polygon,hexagon,band,beam,rect
f.reset()
from math import sqrt
half=316.716
low,high=165-16*sqrt(3),165+16*sqrt(3)
f.group="Wall"
box(BODY,0,low/2,15,half*2,low,30)
box(BODY,0,(high+500)/2,15,half*2,500-high,30)
ends=[-half]
for i in range(6):ends.extend([(i-2.5)*95-32,(i-2.5)*95+32])
ends.append(half)
for a,b in zip(ends[::2],ends[1::2]):box(BODY,(a+b)/2,165,15,b-a,high-low,30)
for i in range(6):
    x=(i-2.5)*95
    for s in (-1,1):
        for y in (low,high):
            polygon(BODY,[(x+s*32,165),(x+s*32,y),(x+s*16,y)],0,30)
f.group="Mouths"
for i in range(6):
    x=(i-2.5)*95
    rim=hexagon(x,165,32,32); lip=hexagon(x,165,29.4,29.4); back=hexagon(x,165,23,23)
    band(BODY,hexagon(x,165,35.7,35.7),rim,-1.2,.1)
    band(LINE,hexagon(x,165,33.7,33.7),hexagon(x,165,32.8,32.8),-1.7,-1.7)
    band(BODY,rim,lip,.05,5)
    band(BODY,lip,back,5,27)
    polygon(VOID,back,27,30)
    box(LAMP,x,139.2,-1.85,12,.9,.4,.18)
    for sign in (-1,1):box(LINE,x+sign*12,165,26.7,.5,15,.32)
# A flush service track passes below the six throats. Expansion joints divide its spans.
steel = "DarkGray"
bpy.data.materials.new(steel).diffuse_color = (.15, .21, .26, 1)
f.group = "Service track"
for i in range(6):
    x = (i - 2.5) * 95
    left, right = max(x - 47.12, -271), min(x + 47.12, 271)
    polygon(steel, rect((left + right) / 2, 128, right - left, 4.6, 1.2), -.09, .01)
    polygon(steel, [(x-14,130.3),(x-9,135),(x+9,135),(x+14,130.3)], -.08, .01)
# The service level continues above the mouths. The wall shows through each panel slot.
def flush_face(outline):
    vertices, faces = f.parts[(f.group, steel)]
    first = len(vertices)
    vertices.extend(f.point((x, y, -.09)) for x, y in outline)
    faces.append(tuple(range(first, first + len(outline))))

for i in range(6):
    x = (i - 2.5) * 95
    left, right = max(-278, x - 47.12), min(278, x + 47.12)
    outer = rect((left + right) / 2, 206, right - left, 9.5, 1.5)
    slot = rect(x, 206, 63, 3.25, .8)
    for corner in range(len(outer)):
        adjacent = (corner + 1) % len(outer)
        flush_face([outer[corner], outer[adjacent], slot[adjacent], slot[corner]])

for i in range(5):
    x = (i - 2) * 95
    flush_face([(x-16,201.25),(x+16,201.25),(x+9.3,193.8),(x+7.2,176.5),
                (x+2.3,176.5),(x+2.3,191.5),(x+1.5,192.3),(x-1.5,192.3),
                (x-2.3,191.5),(x-2.3,176.5),(x-7.2,176.5),(x-9.3,193.8)])

objects = f.mesh_objects()
track = next(obj.data for obj in objects if obj.name == "Service track DarkGray")
for face in track.polygons:
    if face.center.z > 175 and face.normal.y < 0:
        face.flip()
track.update()
f.export("Stadium", "StadiumHangars", objects)
