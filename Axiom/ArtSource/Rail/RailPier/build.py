from pathlib import Path
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f
from form import BODY,LINE,LAMP,box,beam,rect
f.reset()
steel = "DarkGray"
bpy.data.materials.new(steel).diffuse_color = (.15, .21, .26, 1)
# Each station is a chamfered cross section in the horizontal plane.
def station(y,reach,half,corner):
    return [(x,y,z) for x,z in rect(reach/2,0,reach,half*2,corner)]
f.solid(steel,[station(0,11.8,8,1.6),station(1.7,11.8,8,1.6),station(3.1,9.3,6.4,1.2)])
f.solid(BODY,[station(3,7.4,5.8,1.1),station(7,8.9,6.5,1.3),station(34,5.9,5.1,1),station(40.6,9.4,7.7,1.5)])
# Cast cheeks shade a recessed strip that lights the lower face.
for z in (-5.5,5.5):
    box(steel,8.5,4.65,z,5.6,3.8,2.1,.8)
box(BODY,8.15,4.3,0,.8,2.7,9.1)
box(LAMP,8.66,4.15,0,.23,.84,8.7)
box(BODY,9.15,6.05,0,3.8,.8,11.8,.32)
for s in (-1,1):
    beam(LINE,(7.92,8,s*6.48),(5.0,33,s*5.16),.18,.18)
    box(LAMP,8.4,2.3,s*7.2,2.8,.26,.38)
# The shoulder sits across the capital. The narrow joint stays visible below it.
f.solid(BODY,[station(40.65,9.35,7.6,1.5),station(41.35,9.35,7.6,1.5)])
f.solid(steel,[station(41.35,9.7,7.9,1.3),station(43.5,12,9,1.45),station(48,11,9,1.4)])
for s in (-1,1):
    box(BODY,6.8,45.1,s*9.01,6.4,1.45,.14,.55)
    box(LINE,6.7,44.9,s*9.12,4.8,.31,.13)
# Two blind bearing seats cross the change of slope on the inward face of the capital.
# The steel web between them and the existing lamps on the end faces stay clear.
def capital_nose(y):
    if y <= 43.5:
        return 9.7 + (y - 41.35) * 2.3 / 2.15
    return 12 - (y - 43.5) / 4.5


seat_vertices, seat_faces = f.parts[("", BODY)]
seat_start = len(seat_vertices)
for hand in (-1, 1):
    for outline in (
        ((.85, 43.5), (5.85, 43.5), (5.4, 45.45), (4.65, 46.05), (1.4, 46.05), (.85, 45.4)),
        ((1.2, 42.15), (4.85, 42.15), (5.85, 43.5), (.85, 43.5)),
    ):
        first = len(seat_vertices)
        seat_vertices.extend(f.point((capital_nose(y) + .018, y, hand * z)) for z, y in outline)
        seat_faces.append(tuple(range(first, len(seat_vertices))))

# Preserve the four imported mesh-node identities used by the installed prefab.
objects = f.mesh_objects()
structure = next(obj.data for obj in objects if obj.name == "Structure")
for face in structure.polygons:
    if min(face.vertices) >= seat_start and face.normal.x > 0:
        face.flip()
structure.update()
cast_faces = next(obj for obj in objects if obj.name == steel)
cast_faces.name = "Recesses"
cast_faces.data.name = "Recesses"
f.export("Rail","RailPier",objects)
