"""A city shuttle seen through the first checkpoint window. Local +Z is the nose."""
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import form

form.reset()
# Four octagonal sections form the roof, sill and tapered ends in one solid.
sections = [(-12, -.28, 4.1, 2.6), (-8, 0, 6.6, 4.2),
            (6.8, 0, 6.6, 4.2), (12.4, -.42, 3.8, 2.25)]
rings = [[(x, y, z) for x, y in form.rect(0, centre, width, height, .68)]
         for z, centre, width, height in sections]
form.solid(form.BODY, rings)

for side in (-1, 1):
    # A break in the light at each mullion keeps the moving silhouette legible broadside.
    for z, length in [(-5.5, 3.8), (-.75, 4.4), (3.6, 3.25)]:
        form.box(form.LAMP, side * 3.35, .57, z, .10, .52, length)
form.box(form.LAMP, 0, -.55, 12.46, 2.9, .30, .12)
form.export("Rail", "RailWindowShuttle")
