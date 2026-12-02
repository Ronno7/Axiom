from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f
from form import BODY,LINE,LAMP,VOID,PANE,box,polygon,hexagon,band,beam,rect
f.reset()
f.group="Frame"
for s in (-1,1):
    box(BODY,s*12.65,.24,0,1.3,.45,25.8,.12)
    box(LINE,s*12.48,.5,0,.3,.1,24.8)
    box(BODY,0,.24,s*12.65,24,.45,1.3,.14)
    box(LINE,0,.5,s*12.48,24,.1,.3)
    for z in (-14.75,14.75):box(BODY,s*14.75,.49,z,2.5,.96,2.5,.32)
# All moving meshes are in their original component's unit-box frame.
for sign,title in ((-1,"Left"),(1,"Right")):
    f.group=title
    box(BODY,0,0,0,.998,.97,.998,.055)
    for z in (-.36,.36):box(LINE,sign*.28,.492,z,.19,.016,.014)
    for z in (-.22,0,.22):box(VOID,-sign*.26,.491,z,.31,.017,.019)
f.group="Deck"
box(BODY,0,0,0,1,1,1,.055)
for s in (-1,1):
    box(LINE,s*.45,.51,0,.011,.015,.80)
    for z in (-.4,.4):box(VOID,s*.34,.509,z,.14,.018,.024)
f.group="Lamp"
polygon(LAMP,rect(0,.04,.9,.56,.12),-.44,.44)
f.export("Stadium","FloorLift")
