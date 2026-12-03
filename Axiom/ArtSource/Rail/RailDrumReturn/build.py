"""Paired shutter-drive returns in the 12 m shoulders of the Drum."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from kit_hulls import Kit, f
import bpy

kit=Kit("RailDrumReturn",56)
STEEL="DarkGray"
bpy.data.materials.new(STEEL).diffuse_color=(.15,.21,.26,1)

for side in (-1,1):
    def profile(x,y,w,h,cut):
        return f.rect(side*x,y,w,h,cut)
    def segment(name,x,y,w,h,depths,cut,material=f.BODY):
        kit.prism(name,profile(x,y,w,h,cut),*depths,material=material)
    # The feet and the cast gearcase sit off the original 72 m firing line.
    for z in (-9,9):
        segment("Pedestal",43.4,3.1,7.9,5.9,(z-1.7,z+1.7),.48)
        segment("Cradle",43.4,6.9,8.7,4.2,(z-2.2,z+2.2),.8,STEEL)
    segment("Drive barrel",43.3,13.25,8.1,12.6,(-11,11),2.65)
    for z in (-10.7,-4.6,4.6,10.7):
        segment("Cooling flange",43.3,13.25,9.8,13.8,(z-.72,z+.72),2.72,STEEL)
        kit.box("Flange index",(side*38.33,13.3,z),(.16,4.7,.56),f.LINE,False)
    for sign in (-1,1):
        a,b=sorted((sign*11.45,sign*14.45))
        segment("End bell",43.3,13.26,8.55,10.5,(a,b),2.67)
        a,b=sorted((sign*14.45,sign*22.6))
        segment("Shaft",43.3,13.25,4.7,5.6,(a,b),1.52,STEEL)
        a,b=sorted((sign*21.5,sign*24.0))
        segment("Shaft bearing",43.3,12.4,7.35,8.5,(a,b),1.18)
        z=sign*24.04
        kit.box("Cap line",(side*43.3,13.1,z),(3.05,.69,.12),f.LAMP,False)
    kit.box("Arched seat",(side*44.4,4.5,0),(6.6,2.9,44.7))
    for z in (-17.4,0,17.4):
        kit.box("Plinth datum",(side*41.02,4.72,z),(.22,.51,6.1),f.LINE,False)
kit.export()
