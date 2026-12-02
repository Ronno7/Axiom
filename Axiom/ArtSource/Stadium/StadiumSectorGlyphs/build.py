from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f
from form import BODY,LINE,LAMP,VOID,PANE,box,polygon,hexagon,band,beam,rect
f.reset()
from math import cos,sin,pi
for sector in range(1,7):
    f.group="Sector "+str(sector)
    outline=hexagon(0,550,30,30)
    for side in range(6):
        # Count from the top, then counterclockwise, matching the blockout.
        i=(side+1)%6
        a=outline[i];b=outline[(i+1)%6]
        beam(BODY,(*a,9.8),(*b,9.8),4,2)
        p=(a[0]*.94+b[0]*.06,a[1]*.94+b[1]*.06,8.5)
        q=(b[0]*.94+a[0]*.06,b[1]*.94+a[1]*.06,8.5)
        if side<sector:beam(LAMP,p,q,2.25,.6)
f.export("Stadium","StadiumSectorGlyphs")
