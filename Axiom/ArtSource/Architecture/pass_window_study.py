"""View down the first rest window, with a low near service spine and relay stacks beyond."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import form as f
f.reset()
for s in (-1,1):
    for z in range(-36,324,48):
        f.box(f.BODY,36.8*s,4,z,2.4,8,47)
        f.box(f.BODY,37*s,14,z,2,28,2)
        f.box(f.LINE,36.3*s,6,z,1,.32,33)
        f.box(f.PANE,36.2*s,16,z,.1,20,47)
    f.box(f.BODY,s*55,7,95,9,10,212)
    for i in range(5):
        z=28+i*48
        x=s*(68 if i%2 else 88)
        h=[31,53,23,61,48][i]
        f.box(f.BODY,x,h/2,z,15,h,17,2.4)
        f.box(f.BODY,x,h+1,z,19,2,20,.6)
        for j in range(7,h,9):
            f.box(f.LINE,x,j,z-8.6,7,.63,.3)
        f.box(f.LAMP,x-s*7.8,h-2,z-3,.4,1.3,5)
for z in range(-30,275,24):
    f.beam(f.LINE,(-34,26,z),(-27,34,z),.14)
    f.beam(f.LINE,(-27,34,z),(27,34,z),.16)
    f.beam(f.LINE,(27,34,z),(34,26,z),.14)
f.box("Floor",0,-.32,110,265,.5,420)
for x in range(-36,37,12):f.beam(f.LINE,(x,.03,-80),(x,.03,300),.075)
for z in range(-60,301,12):f.beam(f.LINE,(-36,.03,z),(36,.03,z),.075)
f.light("Haze return",(-21,23,-23),(-65,13,95),64000,40,(.42,.65,.77))
f.render(f.ROOM/"2026-12-03-demo-push"/"window-yard-study.png",(-4,16,-20),(-14,16,47),lens=23,width=1120)
