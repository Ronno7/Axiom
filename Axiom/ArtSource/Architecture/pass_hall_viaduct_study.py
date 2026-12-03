"""The service deck beyond the Hall's right glazing during the turn through its hoops."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import form as f

f.reset()
f.box("Floor",60,-.7,15,380,1.4,680)
for z in range(-100,270,48):
    f.box(f.BODY,62,23,z,5,46,5,1.5)
    f.box(f.LINE,59.4,33,z, .24,14,.58)
    f.box(f.PANE,60.25,23,z+24,.08,45,42.1)
for z in range(-145,337,96):
    f.box(f.BODY,130,7,z,11,14,12,2.1)
    for dz in (-1,1):
        f.beam(f.BODY,(130,12,z),(130,35,z+dz*21),6.2,7)
        f.beam("Distant",(126.5,14,z),(126.5,32,z+dz*16),1.4,1.5)
    for x in (118,139):f.box(f.LAMP,x,32.4,z,3.7,.7,2.2)
for x in (121,139):f.box(f.BODY,x,36,95,6.6,6.8,455)
f.box("Distant",130,39.6,95,27,.9,455)
for z in range(-118,315,18):
    f.box(f.LINE,117.5,37.4,z,.35,.58,12.3)
    f.box(f.BODY,130,34,z,18,1.6,2.4)
for x in range(-36,229,24):f.box(f.LINE,x,.03,15,.12,.1,560)
for z in range(-168,277,24):f.box("Distant",59,.03,z,350,.1,.14)
for z in (-25,47,119):
    for k,(a,b) in enumerate(zip(f.hexagon(0,19,10,10),f.hexagon(0,19,10,10)[1:]+f.hexagon(0,19,10,10)[:1])):
        f.beam(f.LINE,(*a,z),(*b,z),.27)
f.light("Glazing return",(39,67,-38),(118,28,38),255000,86,(.5,.73,.86))
f.render(f.ROOM/"2026-12-03-demo-push"/"hall-circulation-deck-study.png",(5,18,-59),(44,25,53),lens=24,width=1120,roll=17)
