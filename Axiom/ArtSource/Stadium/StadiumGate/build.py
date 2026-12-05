from pathlib import Path
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f
from wall_recess import panel, joined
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
polygon(BODY,[(-55,38),(-45,53),(-31,60),(31,60),(45,53),(55,38)],-120,0)
for s in (-1,1):
    beam(LINE,(s*53,39,-120.25),(s*32,57,-120.25),1.2,.45)
    box(LAMP,s*46,12,-120.3,3,13,.5,.8)
# Fixed surround outside the 74 by 35 m rectangular flight clearance.
for p,q in [((-49,3,-120.5),(-49,30,-120.5)),((-49,30,-120.5),(-37.5,40,-120.5)),((-37.5,40,-120.5),(37.5,40,-120.5)),((37.5,40,-120.5),(49,30,-120.5)),((49,30,-120.5),(49,3,-120.5))]:beam(LINE,p,q,1.35,.5)
objects = f.mesh_objects()
for side in (-1, 1):
    panel(lambda u, v, d: (side * (39.95 - d), 8 + v, -104 + u), 17, 7.5, .12,
          cut=1.55, edging=.22, line_height=.20, edge_material=f.BODY, inset_material=f.VOID)
objects += joined("DarkGray")
f.export("Stadium", "StadiumGate", objects)
