from pathlib import Path
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f
from form import BODY,LINE,LAMP,VOID,PANE,box,polygon,hexagon,band,beam,rect
f.reset()
steel = "DarkGray"
bpy.data.materials.new(steel).diffuse_color = (.15, .21, .26, 1)
for s in (-1,1):
    polygon(BODY,[(s*40,.1),(s*55,.1),(s*55,38),(s*49,44),(s*40,38)],-120,0)
    for z in (-105,-61,-17):
        box(VOID,s*47,13,z,12,16,10,2)
        box(LAMP,s*40.0,6,z,.3,.8,6)
    box(LINE,s*40.12,26,-60,.4,1.1,118)
    # Steel footplates on the stadium side of the glazed rail wall.
    foot = [(.2,-119.85),(10.6,-119.85),(13.8,-116),(13.8,-103),
            (8.4,-95),(3,-88),(.2,-88)]
    f.solid(steel, [[(s*x,y,z) for y,z in foot] for x in (39.92,40.04)])
polygon(BODY,[(-55,38),(-45,53),(-31,60),(31,60),(45,53),(55,38)],-120,0)
for s in (-1,1):
    beam(LINE,(s*53,39,-120.25),(s*32,57,-120.25),1.2,.45)
    box(LAMP,s*46,12,-120.3,3,13,.5,.8)
# Fixed surround outside the 74 by 35 m rectangular flight clearance.
for p,q in [((-49,3,-120.5),(-49,30,-120.5)),((-49,30,-120.5),(-37.5,40,-120.5)),((-37.5,40,-120.5),(37.5,40,-120.5)),((37.5,40,-120.5),(49,30,-120.5)),((49,30,-120.5),(49,3,-120.5))]:beam(LINE,p,q,1.35,.5)
f.export("Stadium","StadiumGate")
