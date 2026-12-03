"""From the Hall, through its load bearing frame into the deep Trench beyond."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import form as f

f.reset()
for side in (-1,1):
    f.box(f.BODY,side*49,32,1,25,64,2)
    f.box(f.BODY,side*61,27,-45,2,54,94)
    f.box(f.BODY,side*37,58,115,2,116,178)
    for z in (-92,-44,0,24,72,120):
        x=60 if z<0 else 36
        top=48 if z<0 else (28 if z==0 else 116)
        f.box(f.LINE,side*x,top/2,z,.27,top,.37)
    f.box(f.BODY,side*42,13,-4.6,11,26,9,1.7)
    f.box(f.BODY,side*40,27,-3.6,7,20,7,1.2)
    f.box(f.LAMP,side*42,9,-9.3,5.2,.95,.4,.25)
    f.box(f.LINE,side*39,26,-7.4,1.1,12,.4,.25)
    f.box(f.BODY,side*35.9,24,49,.25,45,56)
    f.box(f.LINE,side*35.7,18,55,.20,1.2,41)
    for z in (36,52,68):f.box(f.LAMP,side*35.7,39,z,.22,5,1.2)
f.box(f.BODY,0,43,-2.3,79,15,5,2)
f.box(f.LINE,0,35.4,-5.1,65,.72,.4)
for x in (-25,25):f.box(f.LAMP,x,39.2,-5.1,12,1,.4)
f.box("Floor",0,-.9,38,192,1.8,360)
for x in range(-48,49,12):f.box(f.LINE,x,.04,35,.13,.08,360)
for z in range(-120,181,12):f.box(f.LINE,0,.04,z,116,.08,.13)
f.light("Hall return",(-33,58,-48),(0,26,0),108000,50,(.57,.76,.86))
f.render(f.ROOM/"2026-12-03-demo-push"/"trench-entry-study.png",(2,13,-70),(0,19,17),lens=27,width=1120)
