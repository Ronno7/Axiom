"""Street-level view north from the glazed approach, before the south arcade is built."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
import form as f
from form import BODY,LINE,LAMP,VOID,PANE,box,polygon,beam
f.reset()
# The outside wall plane is z=0, at world z 5826. The rail keeps the ground under it.
box("Floor",0,-1,-160,76,2,570)
box("Floor",-160,-61,-165,260,2,480)
for x in range(-36,37,12):box("Distant",x,.02,-145,.16,.04,550)
for z in range(-408,81,12):box("Distant",0,.02,z,74,.04,.15)
for z in range(-254,83,24):
    for s in (-1,1):
        beam(BODY,(s*36,0,z),(s*36,24,z),.8)
        beam(LINE,(s*36,24,z),(s*26,34,z),.4)
        beam(BODY,(s*26,34,z),(0,34,z),.75)
    box(BODY,36,12,z,.8,24,24)
    box(PANE,-36,12,z,.1,24,23.2)
for s in (-1,1):
    box(BODY,s*182,245,15,265,490,29)
    box(LINE,s*56,24,-10,2.6,39,3)
box(BODY,0,280,15,100,440,30)
for x in (-248,-125,125,248):
    poly=[(x-42,0),(x-42,83),(x-27,109),(x+27,109),(x+42,83),(x+42,0)]
    polygon(VOID,poly,.2,1.2)
    for a,b in zip(poly,poly[1:]):
        beam(BODY,(*a,-7),(*b,-7),10,14)
        beam(LINE,(*a,-14.3),(*b,-14.3),1.35)
    box(LAMP,x,11,-18,23,1.2,1)
    box(BODY,x,2,-28,94,4,58)
    box(LINE,x,4.1,-51,70,.32,.75)
    # Paired identification strokes on a dark panel above each opening.
    for i in (-1,1):box(LINE,x+i*5,128,-1,2.1,14,1)
for s in (-1,1):
    beam(BODY,(s*57,2,-17),(s*49,150,-7),9,14)
    beam(LINE,(s*52,48,-16),(s*49,145,-14),1.6)
for i in range(4):
    y=64+i*49
    box(LAMP if i==0 else LINE,0,y+18,-3,max(1.2,5-i),36,2)
f.light("Gate well",(0,46,-9),(0,180,0),78000,14,(.48,.78,1))
for x in (-248,-125,125,248):f.light("Apron well",(x,5,-25),(x,90,0),65000,18,(.44,.74,.99))
f.render(f.ROOM/"2026-12-02-rail-redesign/south-arcade.png",(0,17,-216),(0,24,0),21,0,1392)
