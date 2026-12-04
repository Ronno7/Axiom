"""Replaceable impact tiles set into the two leaves of the Armoury range door."""
from pathlib import Path
import sys
import bpy
sys.path.insert(0, str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f

f.reset()
steel = "DarkGray"
bpy.data.materials.new(steel).diffuse_color = (.15,.22,.27,1)

def plate(material, y, z, height, width, cut, near, far):
    outline = f.rect(z,y,width,height,cut)
    f.solid(material, [[(x,b,a) for a,b in outline] for x in (near,far)])

for leaf in (-1,1):
    for course, (y, height) in enumerate(((7.20,2.34),(12.49,5.05),(19.55,5.12),(24.78,2.28))):
        for column in (-1,1):
            z=leaf*7.3+column*3.30
            plate(f.VOID, y,z,height,6.12,.35,1.241,1.250)
            plate(steel, y+.07,z,height-.26,5.72,.31,1.251,1.259)
            plate(f.BODY, y+.22,z+.14*column,height-.89,4.96,.27,1.260,1.265)
            # Only two inspection marks per leaf catch a little light at cockpit distance.
            if column == -leaf and course in (1,2):
                plate(steel, y+.39,z,height*.09,2.20,.05,1.266,1.271)
    for y in (12.5,19.5):
        plate(steel,y,leaf*.96,2.8,.56,.12,1.242,1.264)
# These wear plates sit directly on the original castings. Only their outer face is visible.
def cheek(outline, depth, side):
    vertices, faces = f.parts[("", steel)]
    first = len(vertices)
    vertices.extend(f.point((x, y, depth)) for x, y in outline)
    indices = tuple(range(first, first + len(outline)))
    faces.append(indices if side < 0 else indices[::-1])

for jamb_z in (-17, 17):
    for side in (-1, 1):
        wide = jamb_z + side * 2.109
        narrow = jamb_z + side * 1.709
        cheek([(4.1,5.18),(12.5,5.18),(12.5,5.78),(8.1,9.58),
               (4.1,9.58),(3.35,8.8)], wide, side)
        cheek([(3.0,13.75),(6.15,13.75),(6.55,14.17),(6.55,20.68),
               (4.7,21.48),(3.0,21.48),(3.0,18.9),(3.8,18.6),
               (3.8,17.9),(3.0,17.9)], narrow, side)
        cheek([(2.35,22.70),(6.44,22.70),(10.89,27.25),(10.89,28.48),
               (9.1,29.41),(8.58,28.99),(7.87,29.36),(8.33,29.82),
               (6.67,30.62),(2.35,30.62),(1.67,29.91),(1.67,23.38)], wide, side)
# These disconnected faces have no enclosed volume for a normals operation to orient.
objects = f.mesh_objects()
wear_mesh = next(obj.data for obj in objects if obj.name == steel)
for polygon in wear_mesh.polygons:
    rail_z = -polygon.center.y
    from_jamb = rail_z - (17 if rail_z > 0 else -17)
    if min(abs(abs(from_jamb) - depth) for depth in (1.709, 2.109)) < .0001:
        if polygon.normal.y * from_jamb > 0:
            polygon.flip()
wear_mesh.update()
f.export("Rail", "RailRangeBackstop", objects)
