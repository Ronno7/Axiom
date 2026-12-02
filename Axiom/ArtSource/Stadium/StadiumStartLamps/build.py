from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f
from form import BODY,LINE,LAMP,VOID,PANE,box,polygon,hexagon,band,beam,rect
f.reset()
for i in range(5):
    x=(i-2)*30
    outer=rect(x,150,19,18,4)
    inner=rect(x,150,13,12.5,3)
    band(BODY,outer,inner,-50.1,-53.4)
    polygon(VOID,inner,-53.35,-52.8)
    polygon(LAMP,rect(x,150,11.6,10.6,2.4),-53.5,-53.36)
    box(LINE,x,140.4,-50.6,12,.6,.8)
f.export("Stadium","StadiumStartLamps")
