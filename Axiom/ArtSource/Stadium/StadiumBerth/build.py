from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f
from form import BODY,LINE,LAMP,VOID,PANE,box,polygon,hexagon,band,beam,rect
f.reset()
# Twin load paths leave the truss open when the pilot sees it from the side.
for s in (-1,1):
    box(BODY,s*7.3,295,-109,5.4,8,218,1)
    box(BODY,s*7.3,282.5,-108,3.8,5,216,.8)
    beam(LINE,(s*9.4,296,-3),(s*9.4,296,-211),.9)
    for i in range(9):
        z=-8-i*23
        beam(BODY,(s*7.4,285,z),(s*7.4,292,z-18),2.8,3.6)
for z in (-14,-61,-107,-153,-200):box(BODY,0,292,z,20,4,4,.8)
box(BODY,0,291,-214,20,14,12,2)
box(LAMP,0,292,-220.2,12,1.4,.5)
box(BODY,0,289,-4,20,18,8,2)
f.export("Stadium","StadiumBerth")
