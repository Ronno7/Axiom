"""Two slotted service ports let into the low wall at each turret station."""
from pathlib import Path
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f

f.reset()
steel="DarkGray"
bpy.data.materials.new(steel).diffuse_color=(.16,.21,.26,1)
def face(mat, points, x1, x2):
    f.solid(mat,[[(x,y,z) for z,y in points] for x in (x1,x2)])

for hand in (-1,1):
    centre=hand*10.2
    def local(outline):
        return [(centre+z*hand,y) for z,y in outline]
    face(steel,local([(-7.45,1.4),(6.4,1.4),(7.7,2.6),(7.7,5.9),(6.9,6.6),(-5.1,6.6),(-7.45,4.3)]),.002,.010)
    face(f.BODY,local([(-7.1,1.66),(6.22,1.66),(7.35,2.7),(7.35,5.7),(6.8,6.26),(-5,6.26),(-7.1,4.17)]),.011,.014)
    face(f.VOID,local([(-5.9,2.61),(5.9,2.61),(6.55,3.2),(6.55,5.32),(5.96,5.8),(-4.0,5.8),(-5.9,4.05)]),.015,.018)
    for i in range(6):
        z=-3.76+i*1.60
        face(steel,local([(z-.42,2.91),(z+.39,2.91),(z+.88,5.39),(z+.13,5.39)]),.019,.022)
    face(f.LINE,local([(-4.55,1.95),(2.45,1.95),(2.01,2.27),(-4.55,2.27)]),.017,.021)
    face(steel,local([(4.52,1.91),(5.64,1.91),(5.94,2.24),(4.82,2.24)]),.017,.021)
f.export("Rail","RailLauncherService")
