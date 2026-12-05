"""Recessed officials' gallery inside the original 300 by 60 by 50 m envelope."""
from pathlib import Path
import sys
import bpy

sys.path.insert(0, str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f
from wall_recess import panel

f.reset()
steel="DarkGray"
bpy.data.materials.new(steel).diffuse_color=(.15,.23,.27,1)

# The back shell seals the gallery. The front is genuinely open between sill and head.
f.box(f.BODY,0,0,3,300,60,44)
f.box(f.BODY,0,-10,-21.75,300,40,5.5)
f.box(f.BODY,0,26.75,-22,300,6.5,6)
for side in (-1,1):
    f.box(f.BODY,side*147.5,16.75,-22,5,13.5,6)
f.box(f.VOID,0,16.75,-19.28,290,13.5,.55)
f.polygon(steel,f.rect(0,10.68,293,1.35,.45),-24.98,-19.45)
f.polygon(steel,f.rect(0,23.1,293,1.0,.35),-24.96,-19.45)

for i in range(12):
    x=-132+i*24
    # Opaque rear glass and desks are set back from the mullions. Small lights mark occupied desks.
    f.polygon(f.BODY,f.rect(x,17.10,21.6,10.3,.8),-19.72,-19.58)
    f.polygon(steel,f.rect(x,13.1,18.9,2.8,.65),-21.2,-20.42)
    if i%3!=1:
        f.polygon(steel,f.rect(x-3.4,16.18,3.2,2.1,.4),-20.5,-20.1)
        f.box(f.LINE,x-3.35,16.10,-20.54,1.48,.25,.08)
    f.box(f.LINE,x+4.3,12.57,-21.24,5.3,.27,.08)
for x in range(-144,145,24):
    # Chamfered flanks catch the grazing approach before the engine lights come on.
    f.polygon(steel,f.rect(x,16.76,1.8,13.45,.25),-24.90,-19.47)
    f.box(f.BODY,x,16.76,-24.94,.61,12.4,.11)

# Five clear lamp seats at 30 m pitch. All new metal stays aft of the existing working lenses.
for x in (-60,-30,0,30,60):
    f.polygon(f.BODY,f.rect(x,-.15,22.4,19.8,3.1),-24.98,-24.62)
for side in (-1, 1):
    panel(lambda u, v, d: (side * 106 + u, -6.3 + v, -24.64 - d), 36, 12, .15,
          cut=2.4, edging=.32, line_height=.26)
f.export("Stadium", "OfficialsObservationBox")
