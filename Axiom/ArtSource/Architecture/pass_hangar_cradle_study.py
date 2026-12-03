"""Skimming along the six hangar doors level with their recessed service cradles."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import form as f

f.reset()
for x in (-142.5,-47.5,47.5,142.5):
    front=f.hexagon(x,165,32,32)
    back=f.hexagon(x,165,23,23)
    f.band(f.BODY,f.hexagon(x,165,37,37),front,-1,0)
    f.band(f.LINE,f.hexagon(x,165,33.8,33.8),f.hexagon(x,165,32.9,32.9),-1.7,-1.7)
    f.band(f.BODY,front,back,.01,27)
    f.polygon(f.VOID,back,27,30)
    f.box(f.BODY,x,157,24.8,32,13,4.2,2)
    for side in (-1,1):
        f.polygon(f.BODY,[(x+side*14,153),(x+side*18,154),(x+side*17,169),(x+side*11,174),(x+side*10,167)],23.1,26.6)
        f.box(f.LINE,x+side*13.7,165,22.9,2.3,6.8,.26,.7)
        f.box(f.LAMP,x+side*11.6,153.5,21.8,5.3,1.08,.38,.3)
    for dz in (5,11,17):
        y=138.0+dz*.30
        f.box(f.BODY,x,y,dz,23,1,2.8,.4)
        for side in (-1,1):f.box(f.LINE,x+side*8.2,y+.64,dz,5.8,.21,1.3)
f.box(f.BODY,0,68.5,15,460,137,30)
f.box(f.BODY,0,246,15,460,106,30)
for x in (-190,-95,0,95,190):f.box(f.BODY,x,165,15,31,56,30)
f.light("Wall wash",(-115,188,-80),(-32,159,22),95000,75,(.54,.69,.82))
f.render(f.ROOM/"2026-12-03-demo-push"/"hangar-cradle-study.png",(-121,153,-99),(-57,159,17),lens=27,width=1120)
