"""A 96 m ammunition carrier on both high shoulders of the Armoury."""
from pathlib import Path
import sys
import bpy

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from kit_hulls import Kit, f

kit = Kit("RailArmouryFeed", ceiling=48)
steel = "DarkGray"
bpy.data.materials.new(steel).diffuse_color = (.19, .24, .28, 1)

for side in (-1, 1):
    def section(points):
        return [(side*x, y) for x, y in points]

    # Two load rails flank a recessed carrier. The black underside shows between the cassettes.
    kit.prism("Feed trunk", section([(30.8,42.2),(31.8,41.1),(37.9,41.1),
                                     (39.1,42.6),(38,45.7),(31.7,45.7)]), -48, 48)
    kit.box("Carrier bed", (side*34.8,40.95,0), (6.4,.4,96), f.VOID, render_size=(6.4,.4,95.76))
    for z in (-36, -12, 12, 36):
        # A hanger ties into the solid roof. Two broad lugs clamp the upper rail.
        kit.prism("Roof hanger", section([(31.1,44.5),(32.7,44.5),(35.6,46.7),
                                          (38.7,46.7),(37.5,48),(33.7,48)]), z-1.25, z+1.25, material=steel)
        kit.box("Locking shoe", (side*31.25,43.6,z), (1.0,2.15,4.0))
        for offset in (-5.7, 5.7):
            center = z + offset
            # Broad flats and a stepped nose form one readable cartridge at flight speed.
            lower = [(30.9,39.5),(32.0,38.15),(36.0,38.15),(37.7,39.3),
                     (37.7,40.86),(30.9,40.86)]
            kit.prism("Feed cassette", section(lower), center-4.35, center+4.35, material=steel)
            kit.box("Cassette strap", (side*34.0,38.04,center-1.8), (3.58,.24,1.05))
            kit.box("Index lens", (side*31.14,39.28,center+.18), (.30,.33,3.85), f.LINE, False)
        kit.box("Transfer block", (side*34.8,40.45,z), (5.0,.63,1.35))
    # The butt joint recurs once per span, distinct from the short cassette pitch.
    for z in (-47.4,47.4):
        kit.prism("Expansion collar", section([(30.37,42.2),(31.55,40.73),(38.13,40.73),
                                               (39.51,42.55),(38.26,46),(31.46,46)]), z-.57, z+.57, material=steel)
    kit.box("Return line", (side*30.88,43.56,0), (.14,.19,79), f.LINE, False)

kit.export()
