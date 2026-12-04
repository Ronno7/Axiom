"""Metre-scale chapter fittings. The lower 72 by 34 metres remain clear in every joint."""
from pathlib import Path
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parent))
from kit_hulls import Kit, f

def mouth(k):
    # A short narrow mouth opens into a 120 m hall. The returns live on the hall side.
    steel = bpy.data.materials.new("DarkGray")
    steel.diffuse_color = (.15, .21, .26, 1)
    facings = [
        [(.7,12.4),(1.65,11.25),(6.7,11.25),(7.55,12.1),(7.55,24.1),
         (5.45,27.5),(2.15,27.5),(.7,25.2)],
        [(.7,28.1),(2.25,28.1),(3.05,29.0),(5.65,29.0),(7.55,26.2),
         (7.55,31.2),(5.65,33.5),(.7,33.5)],
        [(.8,3.1),(6.8,3.1),(9.2,5.2),(9.2,8.8),(7.7,10.5),(.8,10.5)],
    ]
    for s in (-1,1):
        # The original lamps stand proud of these skins. The narrow face stays outside x = ±36.
        for outline in facings:
            k.prism("Return facing", outline, s*36.14, s*36.175, "yz", steel.name, False)
        # Split the flared footing from the upright so each collision hull is convex.
        k.prism("Foot",[(s*36.18,.1),(s*51,.1),(s*51,11),(s*47,17),(s*36.18,17)],.2,10)
        k.prism("Cheek",[(s*36.18,11),(s*47,11),(s*47,39),(s*40,46),(s*36.18,42)],.2,8)
        k.prism("Trailing heel",[(s*36.35,.1),(s*47,.1),(s*44,6.5),(s*36.35,6.5)],10,17)
        for z in (2.3,5.9):
            k.box("Return light",(s*36.07,19,z),(.18,15,.65),f.LINE,False)
        k.box("Heel lens",(s*40.8,3.6,17.1),(5.8,.86,.18),f.LAMP,False)
    k.prism("Lintel",[(-44,35.1),(-36,34.28),(36,34.28),(44,35.1),(40,44),(-40,44)],.25,10)
    k.prism("Soffit",f.rect(0,11.4,69,11,2),34.15,38.6,"xz")
    for x in (-24,-12,12,24):
        k.box("Soffit lens",(x,34.08,12.3),(7,.11,1.5),f.LAMP,False)

def trench_gate(k):
    # The coded lattice fills the low opening four metres beyond this gate.
    for s in (-1,1):
        k.prism("Load leg",[(s*11.6,35.2),(s*29.1,35.2),(s*31.8,41),(s*27,91),(s*20,101),(s*15.2,95)],-9.4,-.3)
        k.prism("Head shoe",[(s*12.6,91),(s*28.4,91),(s*24,112),(s*16,118),(s*12.6,113)],-6,-.3)
        k.strip(f.LINE,(s*15,43,-9.52),(s*17.6,79,-9.52),.63,.24)
        for y in (42,50,58):
            k.box("Service notch",(s*24,y,-9.51),(4.6,.54,.2),f.VOID,False)
    k.prism("Bridge",f.rect(0,39,35,8,1.4),-11,-.25)
    k.box("Underside lens",(0,35.35,-11.1),(17,.52,.18),f.LAMP,False)

def shoulder(k):
    # Two bearings on the sloping upper wall and a service bridge above the skylight.
    for s in (-1,1):
        k.prism("Upper shoulder",[(s*30.8,105),(s*35.7,104),(s*35.7,116),(s*17,137),(s*12,138),(s*12,133)],-1.9,1.9)
        k.strip(f.LINE,(s*31,109,-2.03),(s*15.4,132,-2.03),.53,.15)
        k.box("Skylight seat",(s*12.5,141,0),(3.8,2.2,5.8))
    k.prism("Service bridge",f.rect(0,149,37,4,1.4),-2.9,2.9)
    for s in (-1,1):
        k.box("Bridge lamp",(s*6,146.86,0),(5,.25,2.25),f.LAMP,False)

def weave(k):
    # Flush enamel timing marks on the opaque skin. The existing rib is the raised part.
    for s in (-1,1):
        for y,length in ((4.8,4.2),(18.5,2.2)):
            k.box("Side timing mark",(s*36.18,y,-2.4),(.36,.92,length),f.LINE,False)
        k.box("Timing stud",(s*36.18,6.45,-2.4),(.36,.64,1.8),f.LAMP,False)
    for x in (-16,16):
        k.box("Roof timing mark",(x,34.18,-2.4),(7,.36,1.1),f.LINE,False)

def window(k):
    # Local +x is inward. All structural glazing furniture is on the far side of the pane.
    k.prism("Sill",[(-.82,.15),(-5.7,.15),(-5.7,5.4),(-2.6,8.3),(-.82,8.3)],-23.92,23.92)
    k.box("Upper lip",(-.46,7.55,0),(.90,1.1,47.8))
    for z in (-22.7,22.7):
        k.prism("Mullion",[(-.14,6.5),(-5.1,6.5),(-5.1,21),(-2.3,24.2),(-.14,24.2)],z-.85,z+.85)
        k.box("Post index",(-.07,16,z),(.12,4.2,.64),f.LINE,False)
    k.box("Sill joint",(-.12,5,0),(.22,1.3,40),f.VOID,False)
    for z in (-12,12):
        k.box("Sill lamp",(-.055,5,z),(.10,.53,10),f.LAMP,False)
    k.box("Top rail",(-2.2,22.8,0),(3.6,.9,46))

def outrigger(k):
    # Origin aligned to the turret height at the wall. Bracket, backing and launch index stay outboard.
    k.prism("Outrigger spine",[(-.38,-4),(-4.4,-4),(-10,-.8),(-10,1.7),(-5,4.4),(-.38,4.4)],-8.8,8.8)
    for z in (-8,8):
        k.prism("Side housing",[(0,-4.8),(-9,-4.8),(-12,0),(-8,5),(0,5)],z-1.25,z+1.25)
    for y in (-3.2,3.2):
        k.box("Service stripe",(-.16,y,0),(.32,.62,12.6),f.LINE,False)
    for z in (-5.6,0,5.6):
        k.box("Launch index",(-.17,0,z),(.34,1.15,2.6),f.LAMP,False)
    steel = "DarkGray"
    bpy.data.materials.new(steel).diffuse_color = (.15, .21, .26, 1)
    # A flush contact plate joins the three launch indices between the existing guide strips.
    # Keep a window around each lens so its face stays exposed from either direction.
    def plate(outline):
        k.prism("Contact plate", outline, .002, .009, "yz", steel, False)
    plate([(-8.75,.99),(-7.55,1.83),(7.55,1.83),(8.75,.99),(7.83,.74),(-7.83,.74)])
    plate([(-8.75,-1.25),(-7.67,-2.36),(7.67,-2.36),(8.75,-1.25),(7.85,-.75),(-7.85,-.75)])
    for z in (-8.0,-2.8,2.8,8.0):
        plate([(z-.58,-.75),(z+.58,-.75),(z+.47,.74),(z-.47,.74)])

def approach(k):
    # The glass flank reveals bearings on the outside of the original 72 m link.
    for s in (-1,1):
        k.prism("Shoe",[(s*36.1,.1),(s*43.5,.1),(s*43.5,6),(s*39.7,9.6),(s*36.1,9.6)],.3,10.8)
        k.prism("Stanchion",[(s*36.18,6.4),(s*40,6.4),(s*40,25),(s*36.18,28)],1.8,7.2)
        k.box("Passing light",(s*36.08,13.5,4.5),(.14,9,.8),f.LINE,False)
        k.box("Foot lens",(s*36.04,4,5),(.07,1,5.3),f.LAMP,False)
    k.prism("Skylight collar",f.rect(0,6.2,64,11,2.4),34.25,37.6,"xz")
    for s in (-1,1):
        k.box("Lintel lamp",(s*16,34.11,5.4),(12,.22,.88),f.LINE,False)

def build(name):
    recipes={"RailMouthPortal":(34,mouth),"RailTrenchGate":(140,trench_gate),
             "RailTrenchShoulder":(140,shoulder),"RailWeaveRib":(34,weave),
             "RailRestWindow":(0,window),"RailTurretOutrigger":(0,outrigger),"RailApproachPortal":(34,approach)}
    ceiling,make=recipes[name]
    kit=Kit(name,ceiling)
    make(kit)
    kit.export()
