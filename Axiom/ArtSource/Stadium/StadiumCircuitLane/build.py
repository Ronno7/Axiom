from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f
from form import BODY,LINE,LAMP,VOID,PANE,box,polygon,hexagon,band,beam,rect
f.reset()
for face in (0,1,2,4):
    f.group="Face "+str(face)
    half=308.677
    gap={0:66,2:81,4:72}.get(face,0)
    ranges=[(-half,-gap),(gap,half)] if gap else [(-half,half)]
    for a,b in ranges:
        for y in (232,268):box(LINE,(a+b)/2,y,-.65,b-a,1.6,.6)
        for x in range(-288,301,48):
            if x-9<a or x+9>b:continue
            for p,q in [((x-8,241,-1.4),(x+5,250,-1.4)),((x+5,250,-1.4),(x-8,259,-1.4))]:beam(LINE,p,q,2.1,.7)
f.export("Stadium","StadiumCircuitLane")
