"""Arena sightline studies for the incoming deck and the training constructs."""
import math
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
import form as f
sys.path.insert(0,str(f.SOURCE/"Enemies"))
import program_forms as enemy
enemy.reset()
piece=sys.argv[-1]
if piece=="lift":
    f.box(f.VOID,0,.08,0,26,.15,26)
    for s in (-1,1):
        f.box(f.BODY,s*10,0,0,8,1,24,.5)
        f.box(f.LINE,s*12.3,.42,0,.26,.28,25)
        f.box(f.LINE,0,.42,s*12.3,25,.28,.26)
        for t in (-1,1):
            x,z=s*14.75,t*14.75
            f.box(f.BODY,x,.44,z,5.2,.84,3.1,.4)
            f.beam(f.LAMP,(x,1,z),(x-s*4.6,1,z),.38,.52)
            f.beam(f.LAMP,(x,1,z),(x,1,z-t*4.6),.38,.52)
            for y,w in ((1.4,2.6),(2.25,1.55),(3.1,.72)):f.box(f.LAMP,x,y,z,w,.24,w,.1)
    eye,aim,lens=(5,14,-58),(0,2,2),42
elif piece=="targets":
    # Nearer white practice beacon and the three-wing patrol drone present unlike silhouettes.
    f.solid(f.LAMP,[[(-.95,3.0,0),(0,3.95,0),(.95,3,0),(0,2.05,0)],[(-.02,3,-.8),(0,3.02,-.8),(.02,3,-.8),(0,2.98,-.8)]])
    for j in range(3):
        a=j*math.tau/3+.4;x,z=math.cos(a),math.sin(a)
        f.beam(f.BODY,(x*.70,3.65,z*.70),(x*1.65,2.92,z*1.65),.34,.52)
        f.beam(f.LAMP,(x*1.46,3.06,z*1.46),(x*1.63,2.93,z*1.63),.22,.32)
        f.beam(f.BODY,(4.8+x*.30,3.60,z*.30),(4.8+x*1.6,2.60,z*1.6),.6,.62)
        f.beam(enemy.LINE,(4.8+x*.91,3.28,z*.91),(4.8+x*1.62,2.59,z*1.62),.23,.2)
    f.polygon(enemy.BODY,f.hexagon(4.8,3.22,.79,.72),-.6,.6)
    eye,aim,lens=(1,4.3,-13),(2.35,3,0),49
else:raise ValueError(piece)
f.box("Floor",0,-.18,14,600,.30,700)
for j in range(-64,66,8):
    f.beam(f.LINE,(j,.002,-90),(j,.002,95),.032)
    f.beam(f.LINE,(-75,.002,j),(75,.002,j),.032)
f.box(f.BODY,0,13.9,68,160,27.7,4)
for y in (2,17,22):f.box(f.LINE,0,y,65.9,160,.12,.12)
f.light("Gallery return",(-5,14,-8),(1,2,3),6200,13,(.52,.71,.81))
f.render(f.ROOM/"2026-12-03-demo-push"/("match-"+piece+"-study.png"),eye,aim,lens=lens,width=1120)
