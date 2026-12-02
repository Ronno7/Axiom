from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f
from form import BODY,LINE,LAMP,VOID,PANE,box,polygon,hexagon,band,beam,rect
f.reset()
polygon(BODY,rect(0,245,150,270,9),-2.2,0)
polygon(VOID,rect(0,244,140,257,6),-2.55,-2.21)
for i in range(8):
    y=349-i*29
    active=i==2
    if active:polygon(BODY,rect(-1,y,134,20,3),-3.15,-2.56)
    polygon(LAMP if active else LINE,hexagon(-58,y,4.6,4.6),-3.75,-3.4)
    box(LAMP if active else LINE,-7,y+1,-3.52,86 if active else (70,79,62)[i%3],2.5,.5)
    box(LINE,-27,y-4,-3.45,43,.7,.4)
    for j in range(1+i%3):box(LINE,47+j*4,y,-3.4,1.5,4,.4)
for s in (-1,1):box(LINE,s*69,246,-2.97,.84,231,.5)
box(LAMP,0,373,-2.86,24,1.5,.45)
f.export("Stadium","StadiumProgrammeBoard")
