from pathlib import Path
import sys
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from kit_hulls import Kit, f

k = Kit("RailBay")
# A solid inner door stands behind two split buttresses. Dimensions use +x into the nave.
k.prism("Door bed", f.rect(0, 15, 33, 27, 3), .15, .85, "yz", f.VOID)
for sign in (-1, 1):
    k.prism("Door leaf", f.rect(sign*7.3, 15.6, 14.1, 21, 1.8), .86, 1.24, "yz")
    z = sign*17
    k.prism("Foot casting", [(0,.15),(12.4,.15),(15,3.3),(13.8,6),(8.2,10.6),(0,10.6)], z-2.1, z+2.1)
    k.prism("Jamb base", [(0,8.8),(8.8,8.8),(7.2,13),(0,13)], z-1.7, z+1.7)
    k.prism("Jamb", [(0,13),(7.2,13),(7.2,22),(0,24)], z-1.7, z+1.7)
    k.prism("Upper casting", [(0,21.5),(7.1,21.5),(12.3,26.8),(12.3,29.2),(7,31.9),(0,31.9)], z-2.1, z+2.1)
    k.box("Heel socket", (7.9,3.2,z+sign*2.14),(6.8,2.6,.08), f.VOID, False)
    k.box("Heel lamp", (8.1,3.4,z+sign*2.22),(3.9,.66,.11), f.LAMP, False)
    k.strip(f.LINE,(7.4,12.8,z+sign*1.76),(6.7,20.6,z+sign*1.76),.20,.15)
k.prism("Lintel", [(0,26.9),(8.3,26.9),(11,28.7),(9.1,31.8),(0,31.8)], -15,15)
k.prism("Loading sill",[(0,.14),(12.7,.14),(12.7,1.65),(8,3.45),(0,3.45)],-15,15)
for sign in (-1,1):
    k.box("Sill lens",(12.76,1.13,8.3*sign),(.12,.42,7), f.LAMP, False)
    for y in (9,16,23):
        k.box("Door inlay",(1.30,y,sign*7.4),(.08,.32,10.4), f.LINE,False)
    k.box("Lintel datum",(9.4,28.5,sign*15.08),(2.5,.42,.15), f.LINE,False)
k.export()
