"""A low traverse on the training floor. Its origin is the centre of the 110 × 40 × 24 m box."""
from pathlib import Path
import sys
import bpy

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import form as f

f.reset()
steel = "DarkGray"
bpy.data.materials.new(steel).diffuse_color = (.16,.21,.26,1)

def deck(material, x, z, width, depth, cut, bottom, top):
    footprint = f.rect(x,z,width,depth,cut)
    f.solid(material,[[(u,y,v) for u,v in footprint] for y in (bottom,top)])

deck(f.BODY,0,0,109.9,23.28,.82,-20,18.65)
deck(steel,0,0,109.9,23.64,.9,-19.98,-18.2)
for x in (-47,-15.6,15.6,47):
    deck(steel,x,0,13.4,23.78,.95,18.56,19.98)
    for sign in (-1,1):
        front,back=sign*11.97,sign*11.63
        outline=[(x-5.8,-18.7),(x+5.8,-18.7),(x+4.8,-13),
                 (x+3.55,17.9),(x-3.55,17.9),(x-4.8,-13)]
        f.polygon(steel,outline,min(front,back),max(front,back))
        f.box(f.BODY,x,7.2,sign*11.982,1.5,13.4,.021,.55)
for x in (-31.3,0,31.3):
    deck(steel,x,0,16.7,19.8,.85,18.63,19.36)
    deck(f.BODY,x,0,14.8,17.25,.77,19.35,19.59)
    deck(steel,x,0,9.6,5.3,.7,19.58,19.86)
    for dx in (-5.9,5.9):
        deck(steel,x+dx,.35,1.12,11.9,.36,19.58,19.81)
# The end shoes give a pilot approaching along the short axis a different silhouette.
for sign in (-1,1):
    for z in (-6.4,6.4):
        f.box(steel,sign*54.94,.1,z,.093,29.4,4.6,.04)
f.export("Stadium","ArenaTraverse")
