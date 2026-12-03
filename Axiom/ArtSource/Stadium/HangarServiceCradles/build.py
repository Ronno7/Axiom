"""Roller thresholds and parked handling cradles inside the six recessed hangars."""
from pathlib import Path
from math import sqrt
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Rail"))
from kit_hulls import Kit, f
import bpy

kit=Kit("HangarServiceCradles")
STEEL="DarkGray"
bpy.data.materials.new(STEEL).diffuse_color=(.15,.19,.22,1)
for bay in range(6):
    x=(bay-2.5)*95
    # The stop bed sits against the closed blast door. The two capture arms face the arena.
    kit.prism("Stop bed",f.rect(x,155.7,30.4,7.2,1.45),24.4,27,material=STEEL)
    kit.prism("Carriage",f.rect(x,156.4,23.4,4.25,.95),22.9,24.45)
    for side in (-1,1):
        cheek=[(x+side*u,y) for u,y in ((9.3,154.2),(15.6,154.2),(18.3,158.1),
                                      (16.6,169.6),(12.1,174.4),(9.8,172.2),(11.8,167.5))]
        # Split the change of angle into two convex castings.
        kit.prism("Capture arm",[cheek[j] for j in (0,1,2,3,6)],23.6,27,material=STEEL)
        kit.prism("Capture jaw",[cheek[j] for j in (3,4,5,6)],23.1,27)
        kit.prism("Arm face",f.rect(x+side*14.45,162.7,2.65,9.5,.81),23.38,23.64,solid=False)
        kit.prism("Arm marking",f.rect(x+side*14.45,162.25,.87,6.2,.28),23.18,23.40,material=f.LINE,solid=False)
        kit.box("Bed lamp",(x+side*8.3,156.3,22.76),(4.4,.9,.25),f.LAMP,False)
    # Each transverse roller sits proud of the sloping floor of the hexagonal throat.
    for z in (6.4,12.5,18.6):
        floor_y=165-sqrt(3)*.5*(29.4-(z-5)*6.4/22)
        kit.prism("Roller sill",f.rect(x,z,23.4,2.8,.62),floor_y-.42,floor_y+.64,"xz",STEEL)
        for side in (-1,1):
            kit.box("Roller mark",(x+side*7.65,floor_y+.70,z),(5.5,.16,1.45),f.LINE,False)
kit.export("Stadium")
