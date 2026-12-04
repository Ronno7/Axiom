"""Upper transfer gallery between the two left relay houses of the first checkpoint."""
from pathlib import Path
import sys
import bpy
sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import form as f

f.reset()
steel = "DarkGray"
bpy.data.materials.new(steel).diffuse_color = (.15, .22, .27, 1)
centre = -31.5
start, end = -99.5, 99.5

# The tower landings carry the two end spans. A pair of tapered bents carry the centre span.
for z in (-36, 36):
    for x in (centre - 3.05, centre + 3.05):
        f.solid(f.BODY, [[(x + a*w, y, z + b*d) for a,b in ((-1,-1),(1,-1),(1,1),(-1,1))]
                          for y,w,d in ((.14,1.7,3.6),(2.8,1.7,3.6),(16.2,.75,1.28),(20.8,1.5,3.15))])
        f.box(steel, x, 2.1, z, 3.65, .67, 7.55, .25)
    f.beam(steel, (centre-3.05,6,z), (centre+3.05,15.5,z), .64)
    f.box(steel, centre, 20.8, z, 8.6, .72, 6.8, .22)

f.box(f.BODY, centre, 21.56, 0, 7.7, 1.50, end-start)
f.box(steel, centre, 22.36, 0, 8.18, .38, end-start)
for i in range(12):
    a = start + i*(end-start)/12
    b = start + (i+1)*(end-start)/12
    mid = (a+b)/2
    for side in (-1,1):
        x = centre + side*3.76
        f.box(steel, x, 27.05, mid, .86, .81, b-a-.08)
        f.beam(steel, (x,22.5,a), (x,26.87,mid), .70, .82)
        f.beam(steel, (x,26.87,mid), (x,22.5,b), .70, .82)
        f.box(f.BODY, x+side*.1, 24.5, a, .62, 4.2, .7)
    if i % 2 == 0:
        f.box(f.LINE, centre+3.9, 21.59, mid, .12, .38, 8.6)
    f.box(f.BODY, centre, 26.99, a, 7.05, .5, .76)

# An enclosed lookout interrupts the open truss. The slotted windows face the pilot.
f.box(f.BODY, centre, 24.65, -13, 9.1, 6.2, 12.4, 1.1)
f.box(steel, centre, 27.82, -13, 9.65, .55, 13.15, .64)
for z in (-17.1,-14.35,-11.60,-8.85):
    f.box(steel, centre+4.60, 25.30, z, .18, 2.35, 2.5, .15)
    f.box(f.LINE, centre+4.74, 25.62, z, .09, .87, 2.11, .08)
f.box(f.LAMP, centre+1.35, 24.3, -19.25, 1.65, .36, .14)
f.export("Rail","RailWindowTransfer")
