"""One floor lift corner in the existing lamp's 1.5-metre local frame. +X and +Z point along the hatch."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f
f.reset()
f.box(f.BODY,.14,-.14,.14,2.11,.55,2.11,.27)
for x,z,w,d in ((1.45,.07,3.28,.77),(.07,1.45,.77,3.28)):
    f.box(f.BODY,x,-.13,z,w,.47,d,.10)
    f.box(f.VOID,x,.108,z,w*.94,.055,d*.87,.08)
    f.box(f.LAMP,x,.168,z,w*.83,.082,d*.63,.07)
# Three shelves give the pulse height at the very low sightline of a pilot on the far side.
for y,w in ((.44,1.40),(.93,1.00),(1.42,.61)):
    f.box(f.LAMP,0,y,0,w,.16,w,.11)
    f.box(f.BODY,0,y-.115,0,w*.80,.078,w*.80,.09)
f.box(f.BODY,0,.69,0,.28,1.40,.28,.055)
f.export("Stadium","LiftCornerSignal")
