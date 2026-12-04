"""One half of the flush expansion cover where the rail floor meets the arena slab."""
from pathlib import Path
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f

f.reset()
steel="DarkGray"
bpy.data.materials.new(steel).diffuse_color=(.15,.21,.26,1)
def stamp(mat, x, z, w, length, cut, bottom, top):
    outline=f.rect(x,z,w,length,cut)
    f.solid(mat,[[(u,y,v) for u,v in outline] for y in (bottom,top)])

for n in range(4):
    x=3.85+n*5.83
    for sign in (-1,1):
        z=sign*3.37
        stamp(steel,x,z,5.54,5.94,.34,.005,.014)
        stamp(f.BODY,x,z+sign*.12,4.94,5.12,.28,.0145,.019)
        stamp(steel,x,sign*1.08,3.87,.35,.08,.0195,.021)
        for dx in (-1.85,1.85):
            stamp(steel,x+dx,z+sign*1.58,.35,.62,.08,.0195,.021)
        if n in (0,3):
            stamp(f.LINE,x,sign*5.92,2.25,.28,.08,.0195,.022)
    # The intermediate fingers bridge the expansion joint under normal thermal movement.
    for finger in (-1.55,0,1.55):
        stamp(steel,x+finger,0,.84,1.38,.12,.003,.013)
f.export("Rail","RailMouthSill")
