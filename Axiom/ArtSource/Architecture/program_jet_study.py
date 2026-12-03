"""Intercept silhouette and engine layout before the flight model."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import form as f
f.reset()
orange=f.material(f.LINE)
s=orange.node_tree.nodes.get("Principled BSDF")
s.inputs["Base Color"].default_value=(.92,.21,.024,1)
s.inputs["Emission Color"].default_value=(1,.24,.028,1)
dark=f.BODY
# Short rear shoulders and a continuous orange chine make the Program recognizable from behind.
for side in (-1,1):
    pts=[(side*.20,1.85),(side*.56,.94),(side*1.37,.16),(side*2.03,-1.35),
         (side*1.73,-1.45),(side*1.17,-1.04),(side*.64,-1.64),(side*.35,-1.25)]
    f.solid(dark,[[(x,-.16,z) for x,z in pts],[(x,.02,z) for x,z in pts]])
    for a,b in zip(pts[:3],pts[1:4]):
        f.beam(f.LINE,(a[0],.035,a[1]),(b[0],.035,b[1]),.052)
    f.box(dark,side*.73,.035,-.63,.51,.45,1.95,.10)
    f.box(f.LINE,side*.73,.07,-1.62,.35,.135,.12,.03)
f.solid(dark,[[(-w,-.18,z),(w,-.18,z),(w,.03,z),(w*.38,y,z),(-w*.38,y,z),(-w,.03,z)]
              for z,w,y in ((-1.48,.54,.18),(-.3,.64,.52),(.55,.48,.44),(2.45,.04,.04))])
f.beam(f.LINE,(0,.07,2.35),(0,.42,.55),.062)
f.box("Floor",0,-.75,0,40,.08,40)
for x in range(-20,21,2):f.beam(f.VOID,(x,-.704,-20),(x,-.704,20),.022)
f.light("Hangar bounce",(-2.5,5,1),(0,0,0),630,5,(.62,.74,.81))
f.render(f.ROOM/"2026-12-03-demo-push"/"program-jet-study.png",(4,2.65,-5.65),(0,.05,.16),lens=46,width=1120)
