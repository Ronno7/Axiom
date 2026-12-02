from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f
from form import BODY,LINE,LAMP,VOID,PANE,box,polygon,hexagon,band,beam,rect
f.reset()
# Reusable hanging hull, local y 0 at the clamp, feet at -21 m.
polygon(BODY,[(-20,0),(20,0),(23,-3),(20,-5),(11,-5),(8,-3),(-8,-3),(-11,-5),(-20,-5),(-23,-3)],-6,6)
for s in (-1,1):
    polygon(BODY,[(s*20,-4),(s*12,-4),(s*12.8,-8),(s*15.4,-12),(s*15.7,-20.5),(s*18,-21),(s*21,-17),(s*20,-12)],-4.5,4.5)
    for z in (-4.62,4.62):
        beam(LINE,(s*13.6,-6.3,z),(s*17,-12.6,z),.65,.23)
        box(LAMP,s*17.5,-17.8,z,2.1,3.4,.26,.4)
for z in (-6.1,6.1):box(LINE,0,-1.8,z,29,.7,.27)
f.export("Stadium","StadiumRecognizer")
