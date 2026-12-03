"""Looking past the return motor to a Drum shutter at flight height."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import form as f

f.reset()
for side in (-1,1):
    f.box(f.BODY,side*49,15,70,1.8,30,235)
    for z in range(-40,170,12):
        for a,b in [((side*48,.1,z),(side*48,30,z)),((side*48,30,z),(side*22,56,z)),((side*22,56,z),(0,56,z))]:
            f.beam(f.LINE,a,b,.19)
    for z in (12,85):
        f.box(f.BODY,side*44,8,z,8.5,10,38,2)
        f.polygon(f.BODY,f.rect(side*43.4,13,9,13,2.7),z-11,z+10)
        for dz in (-10,-5,8):
            f.polygon(f.BODY,f.rect(side*43.4,13,10.2,14,3.4),z+dz-.6,z+dz+.6)
            f.box(f.LINE,side*38.2,13,z+dz,.24,5.8,.75)
        f.box(f.LAMP,side*43,14,z-11.2,4.2,1,.4)
        for j in (-1,1):f.box(f.LINE,side*40,5.5,z+j*14,.22,.56,8)
for outer,inner,mat in [(15.5,13.1,f.BODY),(13.0,12.7,f.LINE),(8.5,8.2,f.LAMP)]:
    f.band(mat,f.hexagon(0,17,outer,outer),f.hexagon(0,17,inner,inner),135,135.1)
f.box("Floor",0,-.9,60,105,1.8,270)
for x in range(-36,37,12):f.box(f.LINE,x,.04,60,.12,.1,260)
for z in range(-60,181,12):f.box(f.LINE,0,.04,z,96,.1,.12)
f.light("Drum return",(-26,37,-45),(40,15,15),115000,55,(.54,.72,.86))
f.render(f.ROOM/"2026-12-03-demo-push"/"drum-return-study.png",(4,16,-54),(17,16,36),lens=25,width=1120)
