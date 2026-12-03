"""The Hall-side bearing shoes, crosshead and Trench wall indices at the 24 m link."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from kit_hulls import Kit, f

kit=Kit("RailTrenchEntry",72)
for side in (-1,1):
    def section(points):
        return [(side*x,y) for x,y in points]
    kit.prism("Bearing bed",section([(36.45,.12),(49,.12),(49,10),(45.5,13.6),(36.45,13.6)]),-8.5,-.05)
    kit.prism("Upright",section([(37,12.8),(46.4,12.8),(46.4,37.1),(41.7,43.5),(37,40.4)]),-5.5,-.05)
    kit.prism("Guide cap",section([(36.45,29),(40.3,29),(42,32),(42,39),(36.45,39)]),-7.2,-5.45)
    kit.box("Lower service recess",(side*42.5,7.7,-8.55),(9.4,3.1,.16),f.VOID,False)
    kit.box("Bearing lamp",(side*42.5,7.85,-8.70),(6.35,.9,.20),f.LAMP,False)
    kit.strip(f.LINE,(side*38.65,15.6,-5.7),(side*38.65,27.4,-5.7),.83,.26)
    for y in (31.4,34.1,36.8):
        kit.box("Guide groove",(side*39.3,y,-7.29),(3.65,.48,.20),f.LINE,False)
    # Paint directly on the Trench's two existing straight walls behind the narrow link.
    # The skins are flat on the transverse axis. There is no new obstacle in the shaft.
    for z in (31,47,63,79):
        kit.prism("Wall index",f.rect(z,26,12.4,28.2,2.4),side*35.984,side*36.006,"yz",f.BODY,False)
        kit.prism("Service inset",f.rect(z,26,10.8,23.4,1.8),side*35.963,side*35.982,"yz",f.VOID,False)
        kit.prism("Sight line",f.rect(z,16.25,10.6,.83,.29),side*35.941,side*35.962,"yz",f.LINE,False)
        kit.prism("Lift mark",f.rect(z-2.2,32,1.04,5.8,.4),side*35.941,side*35.962,"yz",f.LAMP,False)
kit.prism("Crosshead",[(-44.5,39),(-39,34.6),(39,34.6),(44.5,39),(42,45.5),(-42,45.5)],-5.25,-.05)
kit.prism("Front belt",f.rect(0,37.65,71.5,3.3,.95),-5.62,-5.2)
for x in (-25,25):
    kit.box("Crosshead lamp",(x,37.5,-5.78),(11.6,.9,.22),f.LAMP,False)
kit.box("Centre underline",(0,35.4,-5.48),(31,.45,.24),f.LINE,False)
kit.export()
