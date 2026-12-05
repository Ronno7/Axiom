from pathlib import Path
import sys
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from kit_hulls import Kit, f
from wall_recess import panel

k = Kit("RailHatch")
# The back of the coffer is at y=0. Its lips and inspection lamps face the approaching ship.
k.prism("Hatch bed", f.rect(0,0,25,32,3.3), -1.35,-.18,"xz",f.VOID)
for s in (-1,1):
    k.prism("Split leaf", f.rect(s*4.9,0,9.25,24.8,1.9), -2.6,-1.38,"xz")
    outline=[(s*7.9,-1.15),(s*13.2,-1.15),(s*13.2,-5.5),(s*11.1,-8.45),(s*8.9,-8.45),(s*7.9,-6.1)]
    k.prism("Coffer rail",outline,-13.3,13.3)
    k.box("Bearing inset",(s*10,-8.47,0),(1.25,.08,20.8),f.VOID,False)
    k.box("Guide inlay",(s*10,-8.54,0),(.50,.09,17.6), f.LINE,False)
    k.prism("End shoe", f.rect(0,s*13.9,23.5,4,1.55),-5.4,-.65,"xz")
    panel(lambda u, v, d: (s * 4.9 + u, -2.63 - d, v), 6.8, 18.0, 0.045,
          cut=1.15, edging=0.16, line_height=0.16, edge_material=f.VOID)
    k.box("Inspection lamp",(s*5.7,-5.46,-13.6),(4.1,.12,.75),f.LAMP,False)
k.export()
