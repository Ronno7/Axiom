"""Low crossing over the sunken service cut, viewed through the left Approach glazing."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import form as f

f.reset()
f.box("Floor",0,-.8,-30,80,1.6,240)
f.box("Floor",-160,-60.5,-30,240,1,260)
for z in range(-92,81,24):
    f.box(f.BODY,-36,12,z,.65,24,1.1)
    f.box(f.LINE,-36,12,z,.21,24,.26)
    f.beam(f.LINE,(-36,24,z),(-26,34,z),.23)
    f.box(f.PANE,-36.2,12,z+12,.07,23.8,23.8)
for z in (-24,6,33):
    f.box(f.BODY,-55,-29,z,6,59,6,1)
    f.box(f.BODY,-76,-29,z,6,59,6,1)
for x in (-55,-76):
    f.box(f.BODY,x,-4,-5,4.6,7.6,83)
    f.box(f.LINE,x,-.15,-5,.55,.34,77)
    for z in (-36,-12,12,36):
        f.box(f.BODY,x,3.1,z,3.1,7.4,3.1,.6)
        f.box(f.LAMP,x,6.9,z,1.8,.6,1.8)
for z in (-20,25):
    f.box(f.BODY,-97,-4.5,z,98,6,6,1)
    f.box(f.LINE,-97,-.98,z,89,.35,.64)
    for x in (-58,-77,-96,-115):
        f.beam(f.BODY,(x,-10,z),(x-16,-1,z),1.8,1.8)
f.box(f.BODY,-45.2,6,34,7.9,12,8.8,1.5)
f.box(f.LAMP,-45.2,9.4,29.4,4.7,.85,.4)
f.box("Distant",-145,180,70,210,360,30)
f.light("Causeway return",(-27,37,-39),(-69,-3,9),110000,83,(.55,.73,.86))
f.render(f.ROOM/"2026-12-03-demo-push"/"approach-gantry-study.png",(-2,16,-48),(-32,9,14),lens=24,width=1120)
