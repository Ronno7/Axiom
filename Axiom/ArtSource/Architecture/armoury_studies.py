"""Pilot-height massing studies. Run in Blender background mode before exporting any kit."""
from pathlib import Path
import sys
sys.path.insert(0, str(Path(__file__).resolve().parent))
import form as f
from form import BODY, LINE, LAMP, VOID, box, polygon, beam

OUT = f.ROOM / "2026-12-02-rail-redesign" / "armoury-and-drum"

def tunnel(half, height, bevel, spacing):
    outline = [(-half,0),(-half,height-bevel),(-half+bevel,height),
               (half-bevel,height),(half,height-bevel),(half,0)]
    box("Floor",0,-.4,85,half*2,.8,460)
    for x in range(-48,49,12):
        box("Distant",x,.025,85,.09,.04,460)
    for z in range(-108,301,12):
        box("Distant",0,.025,z,half*2,.035,.09)
    for a,b in zip(outline,outline[1:]):
        verts,faces=f.parts[("",BODY)]
        k=len(verts)
        verts.extend(f.point(p) for p in [(*a,-125),(*b,-125),(*b,310),(*a,310)])
        faces.append(tuple(range(k,k+4)))
        for z in range(-96,302,spacing):
            beam(LINE,(*a,z),(*b,z),.23)
    for x,y in outline:
        beam(LINE,(x*.998,y*.998+.05,-120),(x*.998,y*.998+.05,310),.15)
    box(VOID,0,height/2,308,half*2,height,2)
    f.light("Floor return",(0,2,-26),(0,height,12),83000,45,(.36,.63,.91))

def bay_at(s,z):
    f.offset=(s*54,0,z)
    f.side=-s
    for end in (-1,1):
        polygon(BODY,[(0,1),(12,1),(15,4),(12,9),(7,13),(7,22),
                       (12,26),(12,30),(2,32),(0,31)],end*17-2,end*17+2)
        box(LINE,9.8,5,end*17,1,.8,4.2)
    box(BODY,5,28.7,0,10,5.2,33,1.5)
    box(BODY,5,1.6,0,10,3,33,1)
    box(VOID,.8,15,0,1,24,30)
    for y in (7,15,23):
        box(LINE,1.65,y,0,.35,.3,22)
    for end in (-1,1):
        box(LAMP,10.1,3,end*9,.4,.8,6)
    f.side=1
    f.offset=(0,0,0)

def hatch_at(z):
    for s in (-1,1):
        box(BODY,s*10,44,z,4.5,7.6,28,1.4)
        box(LINE,s*10,40.1,z,1,.3,18)
    for end in (-1,1):
        box(BODY,0,44,z+end*12,18,6,4,1)
    box(VOID,0,47.2,z,18,1,23)
    for s in (-1,1):box(BODY,s*4.3,46.1,z,7.9,1.7,20,.6)
    for s in (-1,1):box(LAMP,s*6,44.9,z,.8,.3,9)

def gate():
    for s in (-1,1):
        polygon(BODY,[(s*36.4,.1),(s*52,.1),(s*52,25),(s*45,34),(s*36.4,34)],0,14)
        for y in (6,23):box(LINE,s*36.55,y,8,.35,.6,11)
        box(LAMP,s*37,4,14.2,2,.7,.4)
    polygon(BODY,[(-41,34.5),(41,34.5),(38,45),(-38,45)],0,17)
    for s in (-1,1):
        box(LINE,s*18,34.3,8,23,.2,12)

def drum():
    for s in (-1,1):
        polygon(BODY,[(s*37,0),(s*47,0),(s*47,27),(s*40,36),(s*37,33)],-5.6,-.4)
        polygon(BODY,[(s*6,35),(s*40,35),(s*29,48),(s*12,51),(s*6,44)],-6,-.4)
        for y in (5,12,19):box(LINE,s*41,y,-5.9,4,.5,.4)
        for x in (15,20,25):box(VOID,s*x,40,-6.2,2,6,.4,.7)
    box(BODY,0,48,-4,18,12,7,2)
    # A stationary stand-in for the existing shutter supplies scale in the study.
    f.band(LINE,f.hexagon(0,17,28.7,17.6),f.hexagon(0,17,28.2,17.3),0,0)
    f.band(BODY,f.hexagon(0,17,28.2,17.3),f.hexagon(0,17,15,9),0,0)
    f.band(LAMP,f.hexagon(0,17,15.2,9.2),f.hexagon(0,17,14.7,8.8),-.2,-.2)

def study(name,eye,look):
    f.reset()
    if name=="drum-bulkhead":
        tunnel(48,56,26,12)
        drum()
    else:
        tunnel(54,48,16,48)
        if name=="armoury-gate":
            gate()
            bay_at(-1,110)
        else:
            bay_at(-1,0)
            bay_at(1,90)
            hatch_at(44)
    f.render(OUT/(name+".png"),eye,look,lens=25,width=1280)

study("armoury-gate",(0,15,-67),(0,19,12))
study("armoury-bay",(-15,16,-48),(-42,16,3))
study("armoury-hatch",(2,16,-2),(0,34,49))
study("drum-bulkhead",(1,17,-74),(0,22,0))
