"""The working wall inside the 140 m Trench, seen during a bank to the next lattice gap."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import form as f

f.reset()
for side in (-1,1):
    f.box(f.BODY,side*37,58,56,1.9,116,330)
    for z in range(-72,241,48):
        f.beam(f.LINE,(side*36,.1,z),(side*36,116,z),.28)
        f.beam(f.LINE,(side*36,116,z),(side*12,140,z),.25)
        c=z+24
        f.box("Distant",side*35.92,32,c,.32,57,35)
        f.box(f.BODY,side*35.65,20,c-1,.32,23,26)
        f.box(f.LINE,side*35.36,28.3,c-3,.1,.54,21)
        for j in range(3):
            f.box("Distant",side*35.41,16.4+j*2.4,c+1,.16,1.2,20)
        f.box(f.LAMP,side*35.33,9,c+11,.16,.52,2.5)
        f.box("Distant",side*35.89,70,c+10,.40,56,7)
        f.box(f.LINE,side*35.6,73,c+8.1,.15,26,.48)
f.box("Floor",0,-.75,40,74,1.5,310)
for x in range(-36,37,12):f.box(f.LINE,x,.035,40,.12,.08,310)
for z in range(-96,192,12):f.box(f.LINE,0,.035,z,72,.08,.12)
f.light("Slot return",(-13,91,8),(33,24,59),135000,62,(.49,.7,.82))
f.render(f.ROOM/"2026-12-03-demo-push"/"trench-working-wall-study.png",(14,18,-30),(30,23,46),lens=23,width=1120,roll=-39)
