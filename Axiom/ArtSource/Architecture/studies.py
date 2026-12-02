"""Pilot-view massing studies. Run Blender -b -P studies.py -- Hall or a stadium piece."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
import form as f
from form import BODY,LINE,LAMP,VOID,PANE,box,polygon,hexagon,band,beam,rect

def hall():
    box("Floor",0,-.5,350,130,1,1100)
    for x in (-60,60):box(BODY,x,25,320,2,52,850)
    for z in range(42,820,48):
        for side in (-1,1):
            f.offset=(side*60,0,z)
            f.side=-side
            polygon(BODY,[(0,0),(11,0),(11,4),(8,9),(5,36),(10,42),(11,48),(0,48)],-7,7)
            box(VOID,9.1,3.8,0,4,3.5,9,1)
            box(LAMP,9.3,4,0,3.8,.55,8.2)
            beam(LINE,(7.7,8,-7.12),(4.8,34,-7.12),.25)
            box(BODY,6,44,0,12,8,18,1.5)
            box(LINE,8,41,-8.9,5,.35,.4)
            box(BODY,1.1,6,24,2,4,48)
            box(LINE,2.15,6.4,24,.25,.23,48)
            box(PANE,.7,23,24,.15,32,45)
            if z<240:f.light("Light well",(side*48,3,z-4),(side*55,35,z),7500,7,(.47,.77,1))
        f.side=1;f.offset=(0,0,0)
        box(BODY,0,69,z,85,6,28,3)
        for x in (-26,26):box(LINE,x,65.7,z,11,.35,.7)
        for x in (-46,46):beam(BODY,(x,47,z),(x*.72,67,z),3,12)
    for s in (-1,1):box(BODY,s*43,36,819,30,72,8)
    box(BODY,0,54,819,58,36,8)
    box(VOID,0,16,859,65,34,3)
    for s in (-1,1):box(LINE,s*29,17,813,.7,34,1)
    for x in range(-60,61,12):box("Distant",x,.02,400,.08,.03,1000)
    for z in range(0,800,12):box("Distant",0,.02,z,120,.03,.09)
    f.light("Vault return",(0,40,85),(0,71,105),58000,52,(.38,.57,.78))
    f.render(f.ROOM/"2026-12-02-rail-redesign/hall-pass.png",(0,16,0),(0,16,400),20,-.031,1536)

def wall_scene(name):
    box("Floor",0,-1,-400,1800,2,1500)
    for x in range(-900,901,24):box("Distant",x,.04,-430,.18,.08,1500)
    for z in range(-1050,140,24):box("Distant",0,.04,z,1800,.08,.18)
    for y in (22,95,390,466,478):
        box(BODY,0,y-7,8,1500,14,50)
        box(LINE if y!=478 else LAMP,0,y,-17.2,1500,1.4,1)
    for x in (-580,-400,400,580):box(BODY,x,250,22,7,500,32)
    for i in range(13):
        x=(i-6)*72
        box("Distant",x,320,175,55,640,55)
    if name=="ProgrammeBoard":
        box(BODY,0,245,-3,150,270,5,8)
        for i in range(8):
            y=346-29*i
            box(LAMP if i==2 else LINE,-8,y,-6,102 if i==2 else 72+(i%3)*9,2.4,1)
            box(LINE,-61,y,-6,5,5,1,1)
    elif name=="Hangars":
        for i in range(6):
            x=(i-2.5)*95
            polygon(VOID,hexagon(x,165,32,32),14,15)
            band(BODY,hexagon(x,165,37,37),hexagon(x,165,27,27),-4,12)
            band(LINE,hexagon(x,165,33,33),hexagon(x,165,32,32),-4.6,-4.6)
            box(LAMP,x,139,-6,13,1,1)
    elif name=="Berth":
        box(BODY,0,290,-110,18,13,220,3)
        for x in (-8,8):beam(LINE,(x,294,0),(x,294,-218),1)
        for z in range(-210,0,24):beam(BODY,(-8,280,z),(8,294,z+16),2.8)
        box(BODY,0,283,-200,44,5,13,1.8)
        for s in (-1,1):
            polygon(BODY,[(s*21,282),(s*12,282),(s*14,272),(s*17,262),(s*21,264)],-205,-195)
            box(LAMP,s*18,266,-205.6,3,4,1)
    elif name=="Foundry":
        box(VOID,0,240,65,124,285,2)
        for x in (-61,61):box(BODY,x,240,19,6,292,50)
        for y in (99,382):box(BODY,0,y,19,125,5,50)
        for x in (-15,15):box(LINE,x,240,42,1.7,270,2)
        for y in (150,231,311):
            box(BODY,0,y,38,84,7,37,3)
            box(LAMP,-14,y-1,18,45,1.8,1)
            polygon(BODY,hexagon(13,y+17,14,14),30,47)
        box(PANE,0,240,1,118,278,.18)
    elif name=="CircuitGate":
        for s in (-1,1):
            box(BODY,s*48,19,-60,14,38,120,3)
            box(LINE,s*42,10,-60,1,1,120)
        box(BODY,0,49,-60,110,22,120,4)
        band(LINE,hexagon(0,17,40,20),hexagon(0,17,38,18),-121,-121)
        for x in range(-600,601,36):
            for a,b in [((x-6,240,-1),(x+5,250,-1)),((x+5,250,-1),(x-6,260,-1))]:beam(LINE,a,b,1.8)
    elif name=="FloorLift":
        box(VOID,0,.1,0,24,.1,24)
        for s in (-1,1):
            box(BODY,s*9,.35,0,6,.4,24)
            box(LINE,s*12,.4,0,.4,.2,24)
            for z in (-12,12):box(LAMP,s*12,.6,z,1.3,.6,1.3,0.2)
        box(BODY,0,.12,0,12,.15,22,1)
    if name!="Foundry":
        box(BODY,0,250,40,1450,500,10)
    else:
        for s in (-1,1):box(BODY,s*391,250,22,650,500,30)
    eye,look,lens={"ProgrammeBoard":((-120,110,-400),(0,235,0),37),"Hangars":((-285,115,-400),(0,157,0),26),"Berth":((-118,240,-360),(0,279,-160),39),"Foundry":((-79,123,-345),(0,227,20),35),"CircuitGate":((108,55,-313),(0,65,-80),27),"FloorLift":((18,9,-30),(0,.4,0),31)}[name]
    f.light("Floor return",(0,3,-80),(0,190,10),330000,100,(.5,.78,1))
    f.light("Gallery return",(-140,410,-60),(0,190,0),540000,160,(.48,.65,.85))
    f.render(f.ROOM/"2026-12-02-stadium-set-pieces"/(name+".png"),eye,look,lens)

for name in sys.argv[sys.argv.index("--")+1:]:
    f.reset()
    if name=="Hall":hall()
    else:wall_scene(name)
