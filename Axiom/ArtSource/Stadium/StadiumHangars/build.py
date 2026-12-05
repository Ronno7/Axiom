from pathlib import Path
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f
from wall_recess import panel, joined
from form import BODY,LINE,LAMP,VOID,PANE,box,polygon,hexagon,band,beam,rect
f.reset()
from math import sqrt
half=316.716
low,high=165-16*sqrt(3),165+16*sqrt(3)
f.group="Wall"
box(BODY,0,low/2,15,half*2,low,30)
box(BODY,0,(high+500)/2,15,half*2,500-high,30)
ends=[-half]
for i in range(6):ends.extend([(i-2.5)*95-32,(i-2.5)*95+32])
ends.append(half)
for a,b in zip(ends[::2],ends[1::2]):box(BODY,(a+b)/2,165,15,b-a,high-low,30)
for i in range(6):
    x=(i-2.5)*95
    for s in (-1,1):
        for y in (low,high):
            polygon(BODY,[(x+s*32,165),(x+s*32,y),(x+s*16,y)],0,30)
f.group="Mouths"
for i in range(6):
    x=(i-2.5)*95
    rim=hexagon(x,165,32,32); lip=hexagon(x,165,29.4,29.4); back=hexagon(x,165,23,23)
    band(BODY,hexagon(x,165,35.7,35.7),rim,-1.2,.1)
    band(LINE,hexagon(x,165,33.7,33.7),hexagon(x,165,32.8,32.8),-1.7,-1.7)
    band(BODY,rim,lip,.05,5)
    band(BODY,lip,back,5,27)
    polygon(VOID,back,27,30)
    box(LAMP,x,139.2,-1.85,12,.9,.4,.18)
    for sign in (-1,1):box(LINE,x+sign*12,165,26.7,.5,15,.32)
objects = f.mesh_objects()
f.group = ""
# One restrained mark above each open throat, with clear wall between bays.
for i in range(6):
    x = (i - 2.5) * 95
    panel(lambda u, v, d: (x + u, 206 + v, -.12 - d), 41, 11, .16,
          cut=2.5, edging=.48, line_height=.41, edge_material=f.BODY, inset_material=f.VOID)
objects += joined("Service track DarkGray")
f.export("Stadium", "StadiumHangars", objects)
