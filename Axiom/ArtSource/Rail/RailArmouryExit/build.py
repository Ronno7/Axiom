"""A rear armoury frame with buttressed feet and a five-cassette crown."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from kit_hulls import Kit, f
import bpy

kit=Kit("RailArmouryExit",48)
STEEL="DarkGray"
bpy.data.materials.new(STEEL).diffuse_color=(.16,.21,.24,1)
for side in (-1,1):
    def face(outline):
        return [(side*x,y) for x,y in outline]
    kit.prism("Rear pier",face([(36.9,.15),(51.2,.15),(51.2,26.7),(44,34.2),(36.9,31.4)]),-6.2,-.12)
    kit.prism("Heel",face([(37.6,.18),(50.8,.18),(50.8,10.6),(46.6,14.7),(37.6,10.6)]),-23.9,-6.2)
    # Each recoil brace runs diagonally in elevation, with a narrow exposed strip facing the ship.
    for z in (-22.5,-15.8,-9.1):
        kit.prism("Recoil brace",[(z,6.9),(z+2.3,6.9),(z+8.4,24),(z+6.1,24)],side*38.8,side*45.1,"yz",STEEL)
        kit.prism("Brace inlay",[(z+.85,8.7),(z+1.55,8.7),(z+6.55,22.6),(z+5.85,22.6)],side*38.64,side*38.79,"yz",f.LINE,False)
    kit.prism("Foot cover",f.rect(side*44.2,7.1,10.3,5.8,1.35),-24.45,-23.88,material=STEEL)
    kit.box("Service lamp",(side*44,7.3,-24.56),(6.1,.92,.22),f.LAMP,False)
    kit.box("Edge marker",(side*37.45,2.9,-15.1),(.25,.64,10.3),f.LINE,False)
    kit.prism("Crown chair",face([(36.7,30),(42,30),(42,36.2),(38.2,40.2),(36.7,39.2)]),-8.4,-1.1)
kit.prism("Crown casting",[(-41,37.7),(-36.3,34.82),(36.3,34.82),(41,37.7),(35.5,45.7),(-35.5,45.7)],-6.9,-.08)
for x in (-24,-12,0,12,24):
    kit.prism("Service cassette",f.rect(x,39.4,9.8,6.1,1.15),-7.76,-6.85,material=STEEL)
    kit.prism("Cassette inset",f.rect(x,39.58,7.7,3.95,.71),-7.89,-7.71,material=f.BODY,solid=False)
    kit.box("Cassette index",(x,38.5,-8.00),(6.2,.65,.19),f.LINE,False)
kit.export()
