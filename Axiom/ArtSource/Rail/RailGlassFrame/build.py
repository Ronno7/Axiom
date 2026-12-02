from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f
from form import BODY,LINE,LAMP,VOID,PANE,box,polygon,hexagon,band,beam,rect
f.reset()
# The section supplies the single transparent pane. This frame straddles a rib.
for y,h,reach in [(2.1,4.2,2.8),(43.8,2.4,1.3)]:
    box(BODY,reach/2,y,0,reach,h,48,.45)
box(LINE,2.86,3.1,0,.14,.32,48)
for z in (-15,15):
    box(BODY,.55,23,z,1.1,40,1.15,.18)
    box(LINE,1.15,36,z,.15,3,.36)
f.export("Rail","RailGlassFrame")
