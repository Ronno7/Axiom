"""Orange flight hardware. All stations are measured from the gameplay root in Unity metres."""
from pathlib import Path
import sys
import math
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"Architecture"))
import form as f

BODY="ProgramOrange"
LINE="LightLineOrangeBright"
def reset():
    f.reset()
    for name,rgb,power in ((BODY,(.56,.12,.012),.48),(LINE,(1,.25,.022),3.2)):
        m=bpy.data.materials.new(name)
        m.use_nodes=True
        shader=m.node_tree.nodes.get("Principled BSDF")
        shader.inputs["Base Color"].default_value=(*rgb,1)
        shader.inputs["Emission Color"].default_value=(*rgb,1)
        shader.inputs["Emission Strength"].default_value=power

def station(z,x,w,base,top):
    return [(x-w*.66,base,z),(x+w*.66,base,z),(x+w,base+.06,z),(x+w,top*.44,z),
            (x+w*.47,top,z),(x-w*.47,top,z),(x-w,top*.44,z),(x-w,base+.06,z)]

def shell(mat,rows):
    f.solid(mat,[station(*r) for r in rows])

def wing(plan):
    f.solid(f.BODY,[[(x,-.12,z) for x,z in plan],[(x,.01,z) for x,z in plan]])

def jet():
    reset()
    shell(BODY,[(-1.5,0,.47,-.24,.18),(-.89,0,.63,-.26,.35),(-.18,0,.54,-.19,.49),
                (.63,0,.40,-.16,.39),(1.65,0,.22,-.10,.17),(2.48,0,.025,-.035,.045)])
    shell(f.BODY,[(-.81,0,.33,.17,.39),(-.33,0,.37,.22,.53),(.36,0,.285,.19,.44),
                  (1.17,0,.12,.10,.23),(1.36,0,.025,.09,.15)])
    for s in (-1,1):
        def p(x,y,z):return (s*x,y,z)
        plan=[(.23,1.68),(.61,.87),(1.30,.30),(1.77,-.76),(2.018,-1.39),
              (1.70,-1.45),(1.33,-1.12),(.99,-1.13),(.78,-1.63),(.41,-1.29)]
        wing([(s*x,z) for x,z in plan])
        # Paired thrust trunks leave a dark cleft down the centre of the stern.
        shell(f.BODY,[(-1.63,s*.72,.254,-.195,.18),(-1.28,s*.70,.31,-.205,.255),
                   (-.37,s*.66,.245,-.15,.38),(.45,s*.51,.135,-.11,.20),(.71,s*.48,.05,-.08,.12)])
        shell(f.BODY,[(-1.68,s*.72,.224,-.16,.155),(-1.60,s*.72,.24,-.17,.17)])
        f.polygon(LINE,f.rect(s*.72,-.012,.34,.102,.039),-1.694,-1.681)
        f.beam(LINE,p(.56,.125,.90),p(1.25,.047,.28),.043,.035)
        f.beam(LINE,p(1.25,.047,.28),p(1.978,.038,-1.355),.054,.039)
        f.beam(BODY,p(1.96,.026,-1.37),p(1.70,.024,-1.40),.085,.060)
        f.beam(LINE,p(.175,.225,1.33),p(.034,.072,2.40),.029,.03)
        # Three short vents and the return line make the engine readable on an overtaking pass.
        for j in range(3):
            f.beam(f.BODY,p(.53,.285,-.50-j*.10),p(.78,.22,-.54-j*.10),.045,.055)
        f.beam(LINE,p(.79,.204,-1.30),p(.78,.275,-.50),.032,.035)
        f.beam(BODY,p(.35,.042,-1.46),p(.55,.14,-1.05),.10,.10)
    f.polygon(f.BODY,f.rect(0,-.015,.14,.09,.025),2.32,2.48)
    f.export("Enemies","ProgramLightJet")

def missile():
    reset()
    def ring(z,r):
        return [(r*math.cos(i*math.tau/8),r*math.sin(i*math.tau/8),z) for i in range(8)]
    f.solid(BODY,[ring(-.95,.13),ring(-.60,.18),ring(.49,.17),ring(.79,.11),ring(1.03,.016)])
    f.solid(f.BODY,[ring(-1.03,.107),ring(-.95,.13)])
    f.solid(LINE,[ring(-1.043,.083),ring(-1.033,.083)])
    for i in range(4):
        a=i*math.pi/2+math.pi/4
        def point(r,z,side):
            return (r*math.cos(a)-side*math.sin(a),r*math.sin(a)+side*math.cos(a),z)
        plan=[(.13,-.86),(.36,-.89),(.33,-.61),(.15,-.24)]
        f.solid(f.BODY,[[point(r,z,side) for r,z in plan] for side in (-.023,.023)])
        f.beam(LINE,point(.175,.31,0),point(.183,-.55,0),.030,.025)
    f.export("Enemies","ProgramMissile")
