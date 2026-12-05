"""Open switchback stair between the low relay apron and the last yard's upper landing."""
from pathlib import Path
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f

f.reset()
steel="DarkGray"
bpy.data.materials.new(steel).diffuse_color=(.15,.22,.26,1)
centre=-27
for x in (centre-6.5, centre+6.5):
    for z in (-9.4,9.4):
        f.box(f.BODY,x,1.16,z,2.55,2.12,2.7,.38)
        f.box(steel,x,19.84,z,1.12,38.5,1.4,.16)
        for y in (6.6,18.6,30.6):
            f.box(f.BODY,x,y,z,1.48,.74,1.8,.12)
for flight in range(6):
    y=.9+flight*5.9
    sign=1 if flight%2==0 else -1
    a,b=-7.65*sign,7.65*sign
    x=centre+2.85*sign
    for side in (-1,1):
        edge=x+side*2.34
        f.beam(steel,(edge,y-.2,a),(edge,y+5.7,b),.47,.54)
        f.beam(f.BODY,(edge,y+1.16,a),(edge,y+7.06,b),.28,.31)
        if side==1:
            f.beam(f.LINE,(edge+.09,y+1.28,a),(edge+.09,y+7.18,b),.12,.16)
        for fraction in (.04,.34,.65,.96):
            zz=a+(b-a)*fraction
            yy=y+5.9*fraction
            f.box(steel,edge,yy+.49,zz,.16,1.30,.18)
    # One closed sawtooth profile per flight keeps the real tread rhythm even in silhouette.
    steps=34
    profile=[(a,y-.48),(b,y+5.42),(b,y+5.9)]
    for i in range(steps-1,-1,-1):
        zz=a+(b-a)*i/steps
        profile.extend(((zz,y+5.9*(i+1)/steps),(zz,y+5.9*i/steps)))
    f.solid(f.BODY,[[(xx,yy,zz) for zz,yy in profile] for xx in (x-2.38,x+2.38)])
    f.box(steel,centre,y-.03,a-sign*1.13,12.48,.54,3,.22)
    f.box(f.LAMP,centre+6.32,y+.04,a-sign*1.13,.14,.35,1.23)
f.box(f.BODY,centre,36.34,-8.85,13.6,.84,4,.25)
f.box(steel,centre,39.26,0,14.4,.9,21.5,.34)
f.box(f.BODY,centre,39.95,0,15.2,.52,22.2,.4)
# Tie the fourth landing back to the adjacent relay house.
f.beam(steel,(-32.7,24.4,-8.4),(-44.5,24.4,16.4),2.94,1.05)
for dx in (-1.28,1.28):
    f.beam(f.BODY,(-32.7+dx,25.7,-8.4),(-44.5+dx,25.7,16.4),.19)
f.export("Rail","RailYardStair")
