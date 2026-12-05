"""One 192 m span of the empty circulation deck outside the Hall's right glazing."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f
import bpy

f.reset()
STEEL="DarkGray"
bpy.data.materials.new(STEEL).diffuse_color=(.14,.19,.22,1)

def floorplate(mat,x,z,y,w,d,h,cut=0):
    outline=f.rect(x,z,w,d,cut)
    f.solid(mat,[[(a,y,b) for a,b in outline],[(a,y+h,b) for a,b in outline]])

def sideplate(mat,outline,x1,x2):
    f.solid(mat,[[(x,y,z) for z,y in outline] for x in (x1,x2)])

# The feet stand on the world grid. The two deep V bearings support a single continuous deck.
for z in (-48,48):
    floorplate(f.BODY,-58,z,.12,15.8,16.2,3.25,2.4)
    floorplate(STEEL,-58,z,3.37,12.8,13.3,1.55,1.7)
    f.solid(f.BODY,[[(a,4.92,b) for a,b in f.rect(-58,z,11.7,12.0,1.15)],
                    [(a,15.8,b) for a,b in f.rect(-58,z,8.5,11.4,1.3)]])
    for sign in (-1,1):
        def contour(points):
            return [(z+sign*dz,y) for dz,y in points]
        sideplate(f.BODY,contour(((.8,11.6),(6.1,11.6),(26.4,32.7),(24.5,35.4),(18.7,34.6))),-63.5,-52.5)
        sideplate(STEEL,contour(((4.7,14.9),(6.4,15.1),(22.7,32.4),(20.3,32.5))),-52.47,-52.2)
        floorplate(STEEL,-57.8,z+sign*22.4,32.7,18.9,8.1,2,1)
    # The code-side convention rotates this whole joint 180 degrees on the right wall.
    f.box(f.LAMP,-52.04,11.6,z,.27,.65,3.65)
# Side girders and separated transverse members make the passing underside visible from below.
for x in (-46.5,-69.5):
    floorplate(f.BODY,x,0,33.5,5.2,192,6.5)
    floorplate(STEEL,x,0,33.15,5.8,191.76,.65)
for z in range(-84,96,24):
    f.box(STEEL,-58,35.4,z,19.8,2.05,2.5,.42)
    f.box(f.LINE,-43.76,37.85,z,.18,.48,13.7)
floorplate(f.BODY,-58,0,39.95,29.6,192,1.4)
floorplate(STEEL,-58,0,41.35,29.6,192,.45)
for x in (-44.8,-71.2):
    f.box(f.BODY,x,43.0,0,1.2,2.4,192)
    for z in (-70,-30,10,50,84):
        f.box(STEEL,x,43.45,z,1.65,3.2,2.4,.25)
# A low maintenance landing, visible in the broadside pass, breaks the long girder face.
floorplate(f.BODY,-45.1,23,29.6,8.8,17.2,1.5,1.15)
for z in (17.3,28.7):
    f.beam(STEEL,(-48,33.2,z),(-41.4,31.1,z),.81,1.1)
    f.box(f.BODY,-41.5,32.4,z,.6,2.8,.85)
f.box(STEEL,-41.5,33.6,23,.42,.43,13.0)
f.box(f.LAMP,-41.1,30.4,23,.23,.52,4.8)
f.export("Rail","RailHallViaduct")
