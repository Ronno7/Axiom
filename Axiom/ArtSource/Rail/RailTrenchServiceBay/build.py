"""Paired, sealed inspection bays on the inside surface of the straight Trench wall."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f
import bpy

f.reset()
STEEL="DarkGray"
bpy.data.materials.new(STEEL).diffuse_color=(.13,.18,.21,1)

def plate(mat,outline,front):
    # Outline coordinates are metres along the wall and up it. These surfaces read as inlays.
    f.solid(mat,[[(depth,y,z) for z,y in outline] for depth in (front-.0006,front)])

def panel(mat,z,y,w,h,cut,depth):
    plate(mat,f.rect(z,y,w,h,cut),depth)

def rim(outer,inner,depth):
    for i,a in enumerate(outer):
        n=(i+1)%len(outer)
        plate(STEEL,[a,outer[n],inner[n],inner[i]],depth)

for z,sign in ((-24,1),(24,-1)):
    # The end of each bay carries a vertical movement joint, extending well above the flight strip.
    def P(u,y):return (z+sign*u,y)
    outer=[P(-19,8),P(-13,3.8),P(14.6,3.8),P(19.1,9.5),P(19.1,41.3),P(12.4,48),P(-14,48),P(-19,41.5)]
    inner=[P(-16.9,9.4),P(-12.5,6.1),P(13.4,6.1),P(16.9,10.5),P(16.9,40.4),P(11.4,45.8),P(-13,45.8),P(-16.9,40.4)]
    rim(outer,inner,.004)
    plate(f.BODY,inner,.004)
    # Three recessed louvre faces above a human-scale service hatch.
    for j,w in enumerate((21.5,19.0,16.6)):
        u=-12.4
        plate(STEEL,[P(u,16.8+j*3.25),P(u+w-1.5,16.8+j*3.25),P(u+w,18.3+j*3.25),P(u+1.5,18.3+j*3.25)],.009)
    panel(f.LINE,z+sign*(-2.8),30.2,20.2,.36,.12,.009)
    panel(STEEL,z+sign*11.3,11.55,4.1,6.7,.67,.009)
    panel(f.BODY,z+sign*11.3,11.5,3.25,5.6,.55,.012)
    panel(f.LAMP,z+sign*11.6,14.84,1.34,.41,.12,.014)
    for j in (0,1,2):
        panel(STEEL,z+sign*(-10.8+j*3.1),37.8,1.35,4.6,.35,.008)
    plate(STEEL,[P(12.2,49),P(18.9,42.3),P(18.9,87.2),P(14.2,96.5),P(12.2,95.5)],.004)
    panel(f.BODY,z+sign*16.0,68.4,2.4,37,.72,.008)
    panel(f.LINE,z+sign*16.0,75.5,.42,16.4,.17,.011)
    panel(STEEL,z+sign*(-1.8),52.1,20.4,.63,.20,.005)
f.export("Rail","RailTrenchServiceBay")
