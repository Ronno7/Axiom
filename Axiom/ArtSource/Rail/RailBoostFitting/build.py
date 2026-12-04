"""Flush 72 m wall fittings for the five boost hoops."""
from pathlib import Path
import sys
import bpy

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import form as f

f.reset()
steel = "DarkGray"
bpy.data.materials.new(steel).diffuse_color = (.15,.21,.27,1)

def inlay(material, outline, depth):
    # Wall joint frame: x points into the tunnel; the fitting is part of its existing surface.
    f.solid(material, [[(x,y,z) for z,y in outline] for x in (depth-.001,depth)])

for height, offset in ((7.8,0), (16.4,-2.8)):
    def strip(z0, z1, half_height, cut, material, depth):
        outline = f.rect((z0+z1)/2+offset, height, z1-z0, 2*half_height, cut)
        inlay(material, outline, depth)

    strip(-31.8,33.0,1.50,1.25,steel,.005)
    strip(-30.8,32.25,1.07,.84,f.VOID,.008)
    # A broad blind panel tapers in plan at the sleeve. The light is horizontal, never an arrow.
    strip(-29.4,23.3,.68,.54,f.BODY,.012)
    strip(-27.1,21.0,.12,.10,f.LINE,.017)
    strip(24.1,26.3,.82,.27,steel,.014)
    strip(27.1,28.05,.70,.20,steel,.014)
    strip(29.05,30.1,.53,.13,steel,.014)
    # A broad, flush strap crosses the existing casing, with dark packing under its ends.
    strap_z = 31.35 + offset
    inlay(f.BODY, f.rect(strap_z, height, 2.22, 4.05, .30), .010)
    inlay(steel, f.rect(strap_z, height, 1.54, 3.59, .25), .016)

f.export("Rail", "RailBoostFitting")
