"""Battered pier and inspection landings on the solid wall alongside the Foundry."""
from pathlib import Path
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Rail"))
from kit_hulls import Kit,f

k=Kit("FoundryWallButtress")
steel="DarkGray"
bpy.data.materials.new(steel).diffuse_color=(.15,.22,.26,1)
k.prism("Footing",f.rect(0,119.5,74,30,4.5),-5.5,.1)
k.prism("Spine",f.rect(0,241,58,256,6.5),-2.5,.12)
for s in (-1,1):
    outline=[(s*x,y) for x,y in ((13.5,118),(28.8,118),(28.8,193),(23.4,212),
                                   (23.4,337),(18.3,361),(12.9,361),(12.9,135))]
    k.prism("Battered upright",outline,-6.3,-2.35,material=steel)
    k.prism("Inner rib",[(s*x,y) for x,y in ((11.5,132),(14.2,132),(14.2,351),(11.5,351))],
            -6.65,-4.9)
for level, y in enumerate((127,206,288,354)):
    w=62 if level==0 else 49
    k.prism("Inspection landing",f.rect(0,y,w,10.5,2.4),-9.25,-2.4,material=steel)
    k.prism("Soffit",f.rect(0,y-.36,w-7,5.5,1.15),-9.32,-9.22,material=f.BODY,solid=False)
    for s in (-1,1):
        x=s*(w/2-5.7)
        k.box("Service lens",(x,y+.45,-9.40),(1.65,3.45,.23),
              f.LAMP if level in (0,3) else f.LINE,False)
    # Two triangular corbels support each overhanging landing (local profile is z, y).
    for x in (-w*.32,w*.32):
        k.prism("Corbel",[(-2.4,y-12),(-8.5,y-4.8),(-2.4,y-4.8)],x-1.6,x+1.6,"yz")
k.export("Stadium")
