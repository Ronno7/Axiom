"""A 60 m equipment house, inside the original training-floor obstacle."""
from pathlib import Path
import sys
import bpy

sys.path.insert(0, str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f

f.reset()
steel="DarkGray"
bpy.data.materials.new(steel).diffuse_color=(.16,.22,.26,1)

def face(side, mat, x, y, width, height, cut, back, front):
    outline=f.rect(x,y,width,height,cut)
    def point(a,b,d):
        return ((a,b,-d),(d,b,a),(-a,b,d),(-d,b,-a))[side]
    f.solid(mat,[[point(a,b,d) for a,b in outline] for d in (back,front)])

def roof(mat,x,z,w,d,cut,bottom,top):
    outline=f.rect(x,z,w,d,cut)
    f.solid(mat,[[(a,y,b) for a,b in outline] for y in (bottom,top)])

f.box(f.BODY,0,-1,0,58,58,58)
for x in (-29,29):
    for z in (-29,29):
        f.box(steel,x,0,z,2,60,2,.35)
for side in range(4):
    # Framed intakes alternate with a wider two-leaf service shutter.
    for x in (-16.2, 0, 16.2):
        shutter = side in (0,2) and x==0
        face(side,steel,x,-1.2,14,41,1.8,28.9,29.38)
        face(side,f.VOID,x,-1.7,12.1,36.2,1.3,29.37,29.53)
        if shutter:
            for hand in (-1,1):
                face(side,f.BODY,x+hand*2.73,-4.5,5.2,27,.5,29.52,29.74)
            for y in (-10.5,.5):
                face(side,steel,x,y,10.4,.67,.12,29.74,29.88)
        else:
            for row in range(7):
                face(side,steel,x,-15.2+row*4.5,10.65,1.42,.36,29.49,29.87)
        face(side,f.LINE,x,15.1,7.6,.38,.14,29.54,29.77)
    face(side,steel,0,22.1,54,2.4,.75,28.95,29.84)
    face(side,f.VOID,-9,22.2,32,.62,.17,29.84,29.92)
    for x in (-22,22):
        face(side,steel,x,-24.3,8.1,2.3,.4,29,29.72)

for x in (-17,0,17):
    roof(steel,x,0,13.8,42,2.1,28.0,28.54)
    roof(f.VOID,x,0,12.2,40,1.5,28.54,28.77)
    for z in range(-16,17,4):
        # The roof stays below the original collision top, including the inclined vanes.
        f.solid(steel,[[(x+dx,y,z+dz) for y,dz in
                        ((28.72,-1.45),(28.72,.88),(29.78,1.22),(29.78,-.30))]
                       for dx in (-5.4,5.4)])
    for s in (-1,1):
        roof(f.LINE,x,s*19.1,6.6,.48,.17,28.78,28.86)
for x in (-25.4,25.4):
    roof(steel,x,0,2.8,51,.8,28,28.6)
    for z in (-21,-7,7,21):roof(f.BODY,x,z,2.55,1,.22,28.6,28.68)
f.export("Stadium","ArenaEquipmentHouse")
