"""Pilot-view massing for the five remaining rail chapters. Run one plate per Blender job."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import form as f

chapter=sys.argv[-1]
if chapter not in ("mouth","trench","weave","windows","crossing"):
    raise ValueError("Choose a rail chapter")
f.reset()
b,l,w,g=f.BODY,f.LINE,f.LAMP,f.VOID
def segment(x,y,z,X,Y,Z,width,material=l):
    f.beam(material,(x,y,z),(X,Y,Z),width)
def wall(face,mat):
    verts,polys=f.parts[("",mat)]
    start=len(verts)
    verts.extend(f.point(p) for p in face)
    polys.append(tuple(range(start,start+4)))
def shell(half,height,bevel,z0,z1,spacing,glass=False):
    outline=[(-half,0),(-half,height-bevel),(-half+bevel,height),(half-bevel,height),(half,height-bevel),(half,0)]
    for i,(a,c) in enumerate(zip(outline,outline[1:])):
        surface=f.PANE if (glass and i!=2) or (chapter=="trench" and i==2) else b
        wall([(*a,z0),(*c,z0),(*c,z1),(*a,z1)],surface)
        for z in range(z0,z1,spacing):
            segment(*a,z,*c,z,.24)
    for x,y in outline:segment(x,y,z0,x,y,z1,.20)
def lamp(x,y,z,dx,dy,dz):
    f.box(w,x,y,z,dx,dy,dz)
def casting(s,z,high):
    f.polygon(b,[(s*36.3,.1),(s*48,.1),(s*48,high-8),(s*40,high),(s*36.3,high-5)],z,z+8)
    for h in (5,high-10):
        f.box(l,s*36.35,h,z+4,.25,.8,6)
def tower(x,z,h):
    f.box(b,x,h/2,z,14,h,16,2)
    for y in range(10,h,12):f.box(l,x,y,z-8.1,7,.42,.3)
if chapter=="mouth":
    shell(36,34,10,-75,0,24)
    shell(60,72,24,0,280,48)
    for s in (-1,1):
        casting(s,0,43)
        f.box(b,s*33,40,9,20,9,18,2);lamp(s*37,3,9,3,.7,.6)
    f.box(b,0,38.4,8,72,8,16,2);f.box(l,0,34.45,8,42,.3,.6)
    eye,aim=(0,15,-40),(0,22,35)
elif chapter=="trench":
    shell(36,140,24,-78,360,48)
    for z in (0,140,320):
        f.box(b,0,89,z+4,71,106,6,2)
        for s in (-1,1):
            f.box(b,s*19,67,z-4,13,64,8,3)
            segment(s*29,35,z-5,s*13,71,z-5,2.2)
        f.box(l,0,39,z-6,26,.8,.6)
    for z in range(-45,311,48):
        f.box(b,0,148,z,34,3.5,5)
        lamp(0,145.8,z,9,.6,1.8)
    eye,aim=(0,16,-71),(0,47,40)
elif chapter=="weave":
    shell(36,34,10,-50,215,12)
    for z in range(-36,204,12):
        for s in (-1,1):
            f.box(b,s*35.9,11,z-.8,.45,17,3)
            for j in (5,17):f.box(l,s*35.62,j,z-.8,.13,1.6,2.5)
        f.box(l,0,33.8,z-.8,9,.2,1)
    eye,aim=(0,14,-40),(1,16,85)
elif chapter=="windows":
    shell(36,34,10,-60,250,24,True)
    for z in range(-48,245,48):
        for s in (-1,1):
            f.polygon(b,[(s*36,0),(s*42,0),(s*41,8),(s*38,11),(s*36,11)],z-23,z+23)
            segment(s*37,4,z,s*37,24,z,2,b)
            f.box(l,s*36.2,7,z,1,.35,38)
            lamp(s*36.5,4,z,1,.6,3)
    for x,z,h in ((-67,75,94),(84,158,64),(-91,191,131)):tower(x,z,h)
    eye,aim=(-7,15,-23),(-26,17,52)
else:
    shell(36,34,10,-75,125,24)
    shell(36,34,10,125,290,24,True)
    for s in (-1,1):
        for z in (0,104):
            f.box(b,s*35.9,10,z,1,13,21,2)
            for j in range(4):f.box(l,s*35.6,6+j*1.4,z+j,1,.45,9)
        casting(s,126,33)
    for z in (0,100):f.box(b,-9 if z==0 else 10,20 if z==0 else 10,z,2.5,2,3)
    eye,aim=(-1,17,-45),(-13,16,55)
f.box("Floor",0,-.65,120,150,1.2,470)
for x in range(-36,37,12):segment(x,.03,-100,x,.03,340,.08)
for z in range(-90,330,12):segment(-60,.03,z,60,.03,z,.08)
f.light("Floor return",(-8,4,-28),(0,46,62),125000,50,(.41,.64,.79))
f.render(f.ROOM/"2026-12-03-demo-push"/(chapter+"-study.png"),eye,aim,lens=24,width=1120)
