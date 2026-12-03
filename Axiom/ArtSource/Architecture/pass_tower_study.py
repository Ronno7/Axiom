"""Close climbing turn past an arena practice tower at its existing collision dimensions."""
from pathlib import Path
import sys
sys.path.insert(0, str(Path(__file__).resolve().parent))
import form as f

f.reset()
for x, z, w, height in ((0, 0, 30, 150), (172, 130, 40, 120), (-95, 175, 19, 220)):
    f.box(f.BODY, x, height / 2, z, w, height, w, 1)
    for h in range(8, height-16, 22):
        f.box(f.VOID, x + 1.2, h + 4, z - w/2 - .2, w*.67, 11, .4, 1.8)
        f.box(f.LINE, x + 2, h + 2.4, z - w/2 - .46, w*.48, .55, .2)
        f.box(f.BODY, x + 1, h + 3.9, z - w/2 - .5, w*.58, 1.2, .3)
        f.box(f.LAMP, x - w*.34, h + 4.3, z - w/2 - .52, w*.039, 3.7, .4)
        f.box(f.LINE, x-w/2-.24, h+3.1, z+w*.04, .4,.46,w*.60)
    for i in (-1,1):
        f.box(f.LINE,x+i*w*.48,height/2,z-w*.49,.23,height,.24)
    f.box(f.LINE,x,height-.3,z-w*.50,w,.36,.27)
f.box("Floor",50,-.9,50,960,1.8,1100)
for x in range(-200,201,30):f.box(f.LINE,x,.03,10,.13,.09,800)
for z in range(-200,501,30):f.box(f.LINE,30,.03,z,430,.09,.13)
f.box("Distant",0,25,330,780,50,35)
f.light("Gallery return",(-45,125,-55),(0,80,0),170000,85,(.52,.72,.90))
f.render(f.ROOM/"2026-12-03-demo-push"/"practice-tower-study.png",(-37,73,-42),(1,85,9),lens=27,width=1120)
