from pathlib import Path
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f
from form import BODY,LINE,LAMP,VOID,PANE,box,polygon,hexagon,band,beam,rect
f.reset()
# A suspended coffer with two deep shoulders and a recessed centre channel.
for s in (-1,1):
    polygon(BODY,[(s*1.8,-.2),(s*35,-.2),(s*34,-3.2),(s*27,-6.3),(s*8,-6.3),(s*2,-3.7)],-8.8,8.8)
    box(VOID,s*18,-6.33,0,14,.14,10,2)
    box(LINE,s*18,-6.44,-3.65,11,.17,.42)
    for z in (-6.6,6.6):box(BODY,s*17,-4.1,z,29,3,2,1)
box(BODY,0,-1.5,0,5,2.6,13,.7)
box(LAMP,0,-2.88,0,1.1,.13,6)
# Give the inset access covers a steel face. Keep their mesh identity for prefab overrides.
pieces = f.mesh_objects()
covers = next(piece for piece in pieces if piece.name == "Recesses")
steel = bpy.data.materials.new("DarkGray")
steel.diffuse_color = (.15, .21, .26, 1)
covers.data.materials[0] = steel
f.export("Rail", "RailCeilingPlate", pieces)
