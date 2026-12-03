"""Exit at the north wall, viewed from the arena with the door raised."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import form as f
f.reset()
for side in (-1,1):
    f.box(f.BODY,side*203,150,15,246,300,30)
    f.box(f.BODY,side*215,58,-20,230,76,40)
    f.box(f.LINE,side*215,94,-40.1,230,2,.3)
    f.box(f.BODY,side*89,50,-.5,18,100,1.1,2)
    for y in (16,48,80):
        f.box(f.LINE,side*91,y,-1.3,2.1,20,.2,.6)
    for y in (13,81):
        f.box(f.LAMP,side*83.7,y,-1.2,2.6,14,.35,.6)
    for z in (18.7,28.5):
        f.box(f.LAMP,side*79.9,50,z,.25,83,2.7)
    f.box(f.LAMP,side*64,99.8,27.5,32,.4,3)
f.box(f.BODY,0,150,15,160,100,30)
f.box(f.BODY,0,150,-25,300,60,50)
for x in (-60,-30,0,30,60):
    f.box(f.VOID,x,151,-50.1,14,7,.4,1)
f.box(f.BODY,0,107,-.4,192,14,.9,2)
for x in (-66,66):f.box(f.LAMP,x,103,-1.2,24,2.4,.4,.8)
f.box("Floor",0,-1,-50,850,1.9,680)
for x in range(-240,241,30):f.box(f.LINE,x,.01,-60,.19,.1,380)
for z in range(-240,121,30):f.box(f.LINE,0,.01,z,610,.10,.19)
f.light("Wall wash",(-60,165,-130),(0,50,0),550000,155,(.54,.74,.91))
f.render(f.ROOM/"2026-12-03-demo-push"/"gate-reveal-study.png",(14,47,-278),(0,53,0),lens=33,width=1120)
