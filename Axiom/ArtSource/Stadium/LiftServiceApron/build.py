"""Low-contrast fixed service covers outside the travel of a pooled floor lift."""
from pathlib import Path
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f

f.reset()
steel="DarkGray"
bpy.data.materials.new(steel).diffuse_color=(.15,.21,.26,1)
def panel(material, x, z, width, depth, cut, low, high):
    outline=f.rect(x,z,width,depth,cut)
    f.solid(material,[[(a,y,b) for a,b in outline] for y in (low,high)])

for x in (-11.4,0,11.4):
    panel(steel,x,-23.9,10.8,8.3,.95,.005,.012)
    panel(f.BODY,x,-23.76,9.4,6.80,.72,.013,.018)
    for dx in (-3.64,3.64):
        panel(steel,x+dx,-26.24,.70,.60,.16,.019,.021)
    panel(steel,x,-21.43,4.6,.38,.08,.019,.021)
for x in (-11.7,11.7):
    panel(steel,x,20.4,8.45,4.0,.63,.005,.012)
    for dx in (-1.82,1.82):
        panel(f.BODY,x+dx,20.4,3.20,2.88,.34,.013,.018)
f.export("Stadium","LiftServiceApron")
