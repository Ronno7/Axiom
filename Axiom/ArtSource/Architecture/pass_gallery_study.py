"""From the arena, low rings of spectators seen through the gallery bays under their lip."""
from pathlib import Path
import sys,random
sys.path.insert(0,str(Path(__file__).resolve().parent))
import form as f

f.reset()
f.box(f.BODY,0,80,9,495,160,18)
f.box(f.BODY,0,93,0,495,6,10)
f.box(f.LINE,0,95,-5.3,495,.65,.4)
for cx in range(-210,211,52):
    for cy in (48,72):
        f.box("Distant",cx,cy,-.8,46,17.8,2.4,1.35)
        f.box(f.VOID,cx,cy,-2.2,42.4,14.5,.72,.88)
        for r in range(4):
            y=cy-5.6+r*3.35
            f.box("Distant",cx,y-.55,-2.75,39.2,.88,.38)
            rng=random.Random(int(cx+290)*41+int(cy)*4+r)
            for n in range(18):
                if rng.random()<.17:continue
                x=cx-18.6+n*2.15+rng.uniform(-.19,.19)
                h=rng.uniform(.86,1.28)
                f.polygon("Distant",[(x-.63,y),(x-.54,y+.67),(x-.22,y+h),(x+.22,y+h),(x+.58,y+.65),(x+.64,y)],-3,-2.71)
                f.box("Distant",x,y+h+.25,-2.95,.49,.58,.3,.12)
                f.box(f.LINE if n%6==1 else "Distant",x,y+h+.24,-3.15,.39,.13,.18)
                if n%5==r:f.box(f.LINE,x-.18,y+.62,-3.13,.13,.57,.15)
        f.box(f.BODY,cx,cy-7.4,-3.4,44.8,1.25,1.0,.35)
        f.box(f.LINE,cx-18,cy-7.38,-4.0,3.1,.32,.16)
f.box("Floor",0,-.4,-88,600,.8,380)
for x in range(-216,217,24):f.box(f.LINE,x,.04,-100,.14,.09,370)
f.light("Gallery wash",(-84,97,-85),(30,56,0),180000,108,(.58,.76,.84))
f.render(f.ROOM/"2026-12-03-demo-push"/"spectator-gallery-study.png",(-104,90,-173),(24,64,0),lens=35,width=1120)
