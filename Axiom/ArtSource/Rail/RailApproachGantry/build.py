"""Low handling gantry and landing pedestal at the north end of the sunken approach cut."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f
import bpy

f.reset()
STEEL="DarkGray"
bpy.data.materials.new(STEEL).diffuse_color=(.15,.21,.255,1)

def deck(x,z,y,width,depth,height,cut,mat):
    foot=f.rect(x,z,width,depth,cut)
    f.solid(mat,[[(a,y,b) for a,b in foot],[(a,y+height,b) for a,b in foot]])

# The x origin is the glass. The deck starts over the 60 m cut, well outboard of its lip.
for x in (-18.8,-39.5):
    for z in (-40,-13,16):
        deck(x,z,-59.8,7.8,8.7,3.7,1.2,STEEL)
        if (x,z) == (-39.5,-40):
            # The outer leading guide rises from the excavated floor past deck level.
            rings = [(-56.1,7.2,7.8),(-48.0,6.9,7.5),(8.2,6.9,7.5),(11.0,5.6,6.2)]
            f.solid(STEEL,[[(a,y,b) for a,b in f.rect(x,z,w,d,1.1)] for y,w,d in rings])
            for low,high in ((-47.8,-24.1),(-21.9,8.2)):
                f.box(f.BODY,x,(low+high)/2,z-3.78,2.6,high-low,.18,.65)
                f.box(f.BODY,x+3.48,(low+high)/2,z,.18,high-low,2.8)
            deck(x,z,-24.1,11.8,11.1,2.2,1.15,STEEL)
            f.box(f.LINE,x,-22.8,z-5.6,5.8,.38,.17,.12)
            f.box(f.LINE,x+5.95,-22.8,z,.17,.38,5.1)
        else:
            f.solid(f.BODY,[[(a,-56.1,b) for a,b in f.rect(x,z,5.3,6.2,.65)],
                            [(a,-10.5,b) for a,b in f.rect(x,z,3.7,4.5,.65)]])
        f.beam(f.BODY,(x,-27,z),(x,-9,z+9),1.65,2.25)
    deck(x,-5,-9.2,5.3,86,1.6,.45,STEEL)
    deck(x,-5,-7.6,3.1,86,6.3,.35,f.BODY)
    deck(x,-5,-1.4,5.4,86,1.4,.46,STEEL)
    for z in (-37,-13,11,32):
        deck(x,z,-.05,2.8,3.6,6.4,.48,f.BODY)
        deck(x,z,6.35,2.24,3.04,.72,.46,f.LAMP)
    for z in (-31,-7,17):
        f.box(f.LINE,x+2.73,-.68,z,.12,.45,18.5)
# Two transverse truss bridges show the width of the excavation from the rail.
for z in (-24,18):
    for y in (-9.5,-.9):
        deck(-56,z,y,81,6.3,1.45,.48,STEEL)
    for x in (-25,-40,-55,-70,-85):
        for dz in (-2.4,2.4):
            f.beam(f.BODY,(x,-7.95,z+dz),(x-11.5,-.88,z+dz),1.18,1.05)
    for x in (-28,-52,-76):
        f.box(f.LINE,x,.62,z-2.7,16.5,.4,.51)
# The landing pedestal at the far lip is visible for the last second of a straight approach.
deck(-9.7,32,.06,8.3,13.4,2.4,1.35,f.BODY)
deck(-9.7,32,2.46,6.5,10.5,8.3,1.03,STEEL)
deck(-9.7,32,10.76,7.5,11.4,1.2,1.04,f.BODY)
f.box(f.LAMP,-9.7,8.75,26.62,4.1,1.18,.34,.26)
f.box(f.LINE,-6.38,7.8,32,.21,.8,6.6)
deck(-14.3,32,.08,7.5,3.3,1.16,.55,STEEL)
f.export("Rail","RailApproachGantry")
