from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f
from form import BODY,LINE,LAMP,VOID,PANE,box,polygon,hexagon,band,beam,rect
f.reset()
half=316.716
f.group="Wall"
for s in (-1,1):box(BODY,s*(half+60)/2,250,15,half-60,500,30)
box(BODY,0,50,15,120,100,30)
box(BODY,0,440,15,120,120,30)
f.group="Annex"
box(BODY,0,240,86,146,300,4)
for s in (-1,1):
    box(BODY,s*64,240,41,8,290,86)
    box(LINE,s*55,240,30,1.4,274,1.8)
    box(BODY,s*13,238,66,5,265,7,1)
    box(LINE,s*12,238,61.8,1.4,258,1)
for y in (97,383):box(BODY,0,y,42,132,6,86)
for i,y in enumerate((150,229,309)):
    polygon(BODY,rect(0,y,88,8,2),26,41)
    for side in (-1,1):polygon(BODY,rect(side*34,y,20,8,2),41,72)
    box(LAMP,-10,y-1,25.2,47,1.8,1)
    for s in (-1,1):beam(BODY,(s*39,y-4,28),(s*45,y-18,65),3)
    for k in range(i+1):
        band(BODY,hexagon(18,y+15,13-k*1.4,13-k*1.4),hexagon(18,y+15,9-k,9-k),40+k*7,41+k*7)
f.group="Carriage"
box(BODY,0,246,53,43,7,20,2)
box(LINE,0,246,42.5,32,1.6,1)
f.group="Window"
# One quad; the double-sided shared material supplies the other view.
verts,faces=f.parts[(f.group,PANE)]
verts.extend(f.point((x,y,.5)) for x,y in [(-60,100),(60,100),(60,380),(-60,380)])
faces.append((0,1,2,3))
f.export("Stadium","StadiumFoundry")
