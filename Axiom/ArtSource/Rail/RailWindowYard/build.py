"""Exterior relay yard for a 144 m rest-window bay. The glazing is at local x=0; all fittings are outside."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f
import bpy
f.reset()
STEEL="DarkGray"
m=bpy.data.materials.new(STEEL)
m.diffuse_color=(.15,.22,.27,1)

def slab(mat,x,z,y,w,d,h,cut):
    footprint=f.rect(x,z,w,d,cut)
    f.solid(mat,[[(a,y,b) for a,b in footprint],[(a,y+h,b) for a,b in footprint]])

def stack(x,z,width,depth,h,roof):
    def tier(y,w,d):return [(a,y,b) for a,b in f.rect(x,z,w,d,min(w,d)*.17)]
    f.solid(f.BODY,[tier(.1,width+3,depth+3),tier(3.2,width+3,depth+3),tier(5.5,width,depth),
                    tier(h-5,width,depth),tier(h-2,width-2.4,depth-2.4)])
    slab(STEEL,x,z,h-2,width+1.2,depth+1.2,1.15,1.4)
    base = h-.85
    if roof == "ridge":
        f.solid(STEEL,[tier(base,width*.91,depth*.87),tier(h+2.9,width*.24,depth*.78)])
        slab(f.BODY,x,z,h+2.9,width*.26,depth*.80,.37,.32)
    elif roof == "vents":
        for dz in (-depth*.235,depth*.235):
            slab(f.BODY,x,z+dz,base,width*.40,depth*.27,4.9,.83)
            slab(STEEL,x,z+dz,base+4.9,width*.52,depth*.32,1.3,1.15)
    else:
        slab(STEEL,x-.9,z-1.0,base,width*.72,depth*.63,3.8,1.0)
        slab(f.BODY,x-width*.26,z-1.6,base+3.8,width*.22,depth*.45,3.4,.55)
    for y in range(8,int(h)-4,8):
        # The near flank and both gables read from either direction when the right-hand kit rotates.
        f.box(STEEL,x+width/2+.035,y,z,.09,2.0,depth*.64)
        f.box(f.LINE,x+width/2+.102,y+.28,z-.35,.09,.47,depth*.43)
        for side in (-1,1):
            f.box(f.LINE,x+.5,y+.28,z+side*(depth/2+.05),width*.48,.36,.105)
    f.box(f.LAMP,x+width/2+.10,h-5.3,z+depth*.18,.24,.75,depth*.25)

# A low conduit and its open trestles translate faster across the glass than the towers behind.
for z in (-53,-19,15,49):
    f.solid(f.BODY,[[(-20,.15,z-3),(-12,.15,z-3),(-12,.15,z+3),(-20,.15,z+3)],
                    [(-18,8.5,z-1.7),(-14,8.5,z-1.7),(-14,8.5,z+1.7),(-18,8.5,z+1.7)]])
slab(f.BODY,-16,0,8.45,7.8,139,3.15,.9)
slab(STEEL,-16,0,11.6,7.9,139,.48,.9)
for z in (-53,-19,15,49):
    f.box(f.LAMP,-11.98,10.14,z,.23,.56,3.75)
    f.beam(f.BODY,(-19,8.2,z-10),(-19,1.2,z-2),1.2,1.8)
stack(-32,-42,10.4,14.6,28,"ridge")
stack(-65,6,17.8,24,56,"vents")
stack(-45,53,13.2,17,38,"stepped")
# A conduit gantry joins the near and far buildings. Keep its bottom and top rails separate.
for y,mat in ((10,f.BODY),(14.3,STEEL)):
    f.box(mat,-39,y,6,49,1.25,4.8,.3)
for x in (-59,-48,-37,-26):
    for z in (4.2,7.8):f.beam(f.BODY,(x,10.6,z),(x+7.4,14.1,z),.86,.9)
f.export("Rail","RailWindowYard")
