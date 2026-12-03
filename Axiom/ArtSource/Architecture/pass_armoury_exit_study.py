"""The end of the gun hall from the last firing lane, with paired recoil braces."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import form as f

f.reset()
for side in (-1,1):
    f.box(f.BODY,side*54.7,16,-68,1.35,32,140)
    for z in (-119,-71,-23,1,25,49,73):
        x,h,top=(54,32,48) if z<0 else (36,22,34)
        f.beam(f.LINE,(side*x,0,z),(side*x,h,z),.17)
        f.beam(f.LINE,(side*x,h,z),(side*(x-(top-h)),top,z),.17)
        f.beam(f.LINE,(side*(x-(top-h)),top,z),(0,top,z),.17)
    f.polygon(f.BODY,[(side*36.8,0),(side*52,0),(side*52,26),(side*43,35),(side*36.8,31)],-6,0)
    for z in (-22,-13,-5):
        f.box(f.BODY,side*45,7,z,13,13,3.6,1.2)
        f.beam(f.BODY,(side*40,5,z-4),(side*47,25,z+5),3.1,1.8)
        f.beam(f.LINE,(side*40,6,z-5),(side*46,24,z+2),.65,.65)
    f.box(f.LAMP,side*44,9.6,-24,7.4,.85,.5)
f.box(f.BODY,0,39.8,-3.5,80,10,7,2)
for x in range(-24,25,12):
    f.box(f.VOID,x,39,-7.2,8.6,4.2,.5,.7)
    f.box(f.LINE,x,38.1,-7.55,6.75,.68,.5)
f.box("Floor",0,-.75,-15,125,1.5,340)
for x in range(-48,49,12):f.box(f.LINE,x,.04,-25,.13,.08,290)
for z in range(-132,109,12):f.box(f.LINE,0,.04,z,106,.09,.13)
f.light("Armoury return",(-38,38,-66),(0,22,0),88000,61,(.53,.72,.82))
f.render(f.ROOM/"2026-12-03-demo-push"/"armoury-exit-study.png",(-2,17,-92),(0,19,0),lens=29,width=1120)
