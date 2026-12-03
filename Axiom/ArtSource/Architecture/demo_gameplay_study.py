"""Sight-line study. A ten-metre hoop sits downrange of the two metre-scale instruments."""
from pathlib import Path
import math
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import form as f
sys.path.insert(0,str(f.SOURCE/"Enemies"))
import program_forms as orange
orange.reset()
def octagon(cx,cy,r,segments):
    return [(cx+r*math.cos(i*math.tau/segments),cy+r*math.sin(i*math.tau/segments)) for i in range(segments)]
def loops(x,y,z,r,n):
    polygon=octagon(x,y,r,n)
    for a,b in zip(polygon,polygon[1:]+polygon[:1]):
        f.beam(f.BODY,(*a,z),(*b,z),r*.085,r*.11)
        f.beam(f.LINE,(*a,z-r*.06),(*b,z-r*.06),r*.032)
        f.box(f.BODY,*a,z,r*.125,r*.13,r*.18,.14)
        f.box(f.LAMP,*a,z-r*.096,r*.048,r*.06,.04)
loops(-11.2,4,26,8,6)
f.band(f.BODY,octagon(0,2.23,1.38,8),octagon(0,2.23,1.07,8),-.15,-.34)
for j in range(4):
    theta=j*math.pi/2
    x,y=math.cos(theta),math.sin(theta)
    f.beam(f.LAMP,(x*.74,2.23+y*.74,-.38),(x*1.18,2.23+y*1.18,-.38),.12,.14)
f.solid(f.LAMP,[[(0,2.25+.53,-.03),(.37,2.25,-.03),(0,2.25-.53,-.03),(-.37,2.25,-.03)],[(0,2.26,-.57),(.02,2.25,-.57),(0,2.24,-.57),(-.02,2.25,-.57)]])
x,y,z=3.65,2.28,0
f.polygon(f.BODY,f.hexagon(x,y,1.15,.99),-.42,.68)
for s in (-1,1):
    f.box(f.BODY,x+s*.71,y,z-.55,.53,.84,1.54,.17)
    f.box(orange.LINE,x+s*.71,y,z-1.33,.33,.18,.02,.04)
f.polygon(orange.BODY,f.hexagon(x,y,.54,.46),-.77,-.42)
f.box("Floor",0,-.2,24,80,.3,140)
for x in range(-40,41,6):f.beam(f.LINE,(x,0,-18),(x,0,90),.018)
for z in range(-12,90,6):f.beam(f.LINE,(-40,0,z),(40,0,z),.018)
f.light("Grazing return",(-5,9,-5),(1,2,6),3500,8,(.48,.72,.82))
f.render(f.ROOM/"2026-12-03-demo-push"/"gameplay-pieces-study.png",(0,2.5,-11),(.12,2.7,5),lens=30,width=1240)
