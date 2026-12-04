"""Practice tower in a 30 x 150 x 30 m envelope with recessed access galleries on all faces."""
from pathlib import Path
import sys
sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import bpy
import form as f

f.reset()
STEEL = "DarkGray"
bpy.data.materials.new(STEEL).diffuse_color = (.15,.20,.23,1)

def face_panel(side, material, x, y, width, height, cut, near, far):
    """Distances are measured from the tower centre toward this side of its façade."""
    def place(x, y, d):
        return ((x,y,-d),(d,y,x),(-x,y,d),(-d,y,-x))[side]
    outline = f.rect(x,y,width,height,cut)
    f.solid(material, [[place(x,y,d) for x,y in outline] for d in (near,far)])

# A recessed neck and four steel cap castings fit between the original corner uprights.
f.box(f.BODY, 0, -2.2, 0, 28.7, 145.5, 28.7)
f.box(f.BODY, 0, 72.75, 0, 26, 4.4, 26, .4)
for x in (-8.1, 8.1):
    for z in (-8.1, 8.1):
        f.box(STEEL, x, 72.50, z, 13.7, 4.1, 13.7, .8)
f.box(f.BODY, 0, 74.55, 0, 26.8, .8, 26.8, .6)
for x in (-14.1,14.1):
    for z in (-14.1,14.1):
        f.box(STEEL,x,0,z,1.8,150,1.8,.12)

for side in range(4):
    hand = 1 if side % 2 == 0 else -1
    def panel(material,x,y,w,h,cut,near,far):
        face_panel(side,material,hand*x,y,w,h,cut,near,far)
    panel(STEEL,-11.25,0,2.55,147,.35,14.34,14.96)
    # Stacked maintenance galleries sit between continuous structural uprights.
    for i, centre in enumerate((-60,-35,-10,15,40,63)):
        height = 21 if i < 5 else 16.5
        panel(STEEL,1.1,centre,19.4,height,1.6,14.34,14.57)
        panel(f.BODY,1.2,centre+.5,16.9,height-3.2,1.25,14.57,14.72)
        panel(STEEL,1.3,centre-2.3,15.2,.96,.25,14.7,14.88)
        panel(f.LINE,2.4,centre-3.2,12.8,.44,.13,14.71,14.83)
        for offset in (1.5,3.5):
            panel(STEEL,-.8,centre+offset,11.8,.58,.16,14.7,14.83)
        panel(f.BODY,-11.25,centre,2.1,7.2,.65,14.95,14.98)
        if i % 2 == side % 2:
            panel(f.LAMP,-11.25,centre+.22,1.04,3.5,.28,14.98,15)
    for y in (-73.2,-47.5,2.5,51.7,73.2):
        if y < 73:
            panel(STEEL,0,y,27.5,1.85,.44,14.35,14.98)
        panel(f.LINE,6,y,8.6,.38,.11,14.98,15)
f.export("Stadium","PracticeTower")
