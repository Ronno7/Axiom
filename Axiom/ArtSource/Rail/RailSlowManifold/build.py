"""Two banks of overhead brake cylinders in the last full-height bay before the Weave."""
from pathlib import Path
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from kit_hulls import Kit,f
k=Kit("RailSlowManifold",48)
steel="DarkGray"
bpy.data.materials.new(steel).diffuse_color=(.15,.21,.26,1)

for sign in (-1,1):
    k.prism("Ceiling seat",f.rect(sign*14,0,17.1,16.2,1.1),46.5,48,"xz")
    for z in (-4.7,4.7):
        k.box("Common yoke",(sign*14,45.87,z),(16.45,1.5,1.65),steel)
    for index,offset in enumerate((8.8,14,19.2)):
        x=sign*offset
        # Stagger the return cylinder so the bank reads in silhouette against the crosshead.
        nose=-7.20-(1.25 if index==1 else 0)
        k.prism("Pressure vessel",f.rect(x,43.9,4.60,5.04,1.18),nose+.65,6.95,material=steel)
        for z in (-3,3.9):
            k.prism("Clamping band",f.rect(x,43.92,4.93,5.36,1.20),z-.35,z+.35)
        k.prism("End cap",f.rect(x,43.9,4.30,4.65,1.07),nose,nose+.67,material=steel)
        k.prism("Cap ring",f.rect(x,43.9,3.17,3.14,.79),nose-.065,nose+.017,material=f.BODY,solid=False)
        k.prism("Inspection slot",f.rect(x,43.99,2.27,.47,.14),nose-.11,nose-.07,
                material=f.LAMP if index==1 else f.LINE,solid=False)
        k.box("Return tube",(x,45.35,7.58),(1.24,1.25,1.37),steel)
    k.box("Header",(sign*14,46.27,8.52),(13.5,1.85,1.65))
k.export()
