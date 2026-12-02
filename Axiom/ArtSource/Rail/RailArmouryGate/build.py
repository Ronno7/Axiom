from pathlib import Path
import sys
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from kit_hulls import Kit, f

k = Kit("RailArmouryGate", ceiling=48)
# The smaller link opens into the nave here. Deep jamb returns carry the entrance light forward.
for s in (-1,1):
    jaw=[(s*36.5,.08),(s*51.5,.08),(s*51.5,24.5),(s*44.5,33.5),(s*36.5,33.5)]
    k.prism("Gate jamb",jaw,.20,7.4)
    k.prism("Inner return",[(s*36.55,1),(s*42.4,1),(s*42.4,30.0),(s*38.6,33.4),(s*36.55,33.4)],7.4,17)
    k.prism("Jamb foot",[(s*36.35,0),(s*47.7,0),(s*45.2,6.3),(s*36.35,6.3)],17,20)
    for y in (9,23):
        k.box("Socket",(s*36.45,y,10),(.13,1.25,12.5),f.VOID,False)
        k.box("Return lamp",(s*36.36,y,10),(.1,.42,9.6),f.LINE,False)
    k.box("Foot light",(s*40.8,2.4,20.12),(5.5,.56,.18),f.LAMP,False)
    k.box("Exit index",(s*40.2,27.3,17.13),(3.35,.47,.18),f.LINE,False)
    for y in (8,12,16):
        k.prism("Inspection groove",f.rect(s*44,y,8,.95,.30),.05,.18,material=f.VOID,solid=False)
crown=[(-42.2,34.55),(42.2,34.55),(39.4,42.6),(35,46.8),(-35,46.8),(-39.4,42.6)]
k.prism("Crown beam",crown,.22,9.6)
k.prism("Soffit",f.rect(0,12.55,71.6,13.1,3.4),34.46,39.5,"xz")
for s in (-1,1):
    k.box("Soffit rebate",(s*18,34.43,12.4),(20,.09,7),f.VOID,False)
    for z in (9.9,14.7):
        k.box("Soffit inlay",(s*18,34.33,z),(17,.09,.38),f.LINE,False)
    k.box("Rear crown lens",(s*14.4,36.6,19.17),(9,.54,.15),f.LAMP,False)
k.export()
