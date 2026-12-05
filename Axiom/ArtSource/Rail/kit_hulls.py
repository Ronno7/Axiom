"""Build a render mesh and its matching convex collision shapes in the joint's metre frame."""
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "Architecture"))
import form as f

def triplet(p):
    return " ".join(format(value, ".7g") for value in p)

class Kit:
    def __init__(self, name, ceiling=0):
        f.reset()
        self.name = name
        self.ceiling = ceiling
        self.collision = ET.Element("collision")

    def local(self, p):
        return (p[0], p[1] - self.ceiling, p[2])

    def box(self, name, center, size, material=f.BODY, solid=True, render_size=None):
        p = self.local(center)
        f.box(material, *p, *(render_size or size))
        if solid:
            ET.SubElement(self.collision, "box", name=name, center=triplet(p), size=triplet(size))

    def prism(self, name, outline, low, high, plane="xy", material=f.BODY, solid=True, render_outline=None):
        def vertex(u, v, depth):
            if plane == "yz":
                return self.local((depth, v, u))
            if plane == "xz":
                return self.local((u, depth, v))
            return self.local((u, v, depth))
        rings = [[vertex(u, v, d) for u,v in outline] for d in (low,high)]
        visible = [[vertex(u, v, d) for u, v in render_outline] for d in (low, high)] if render_outline else rings
        f.solid(material, visible)
        if solid:
            hull = ET.SubElement(self.collision, "prism", name=name)
            for ring in rings:
                for p in ring:
                    ET.SubElement(hull, "v").text = triplet(p)

    def strip(self, material, start, end, width, depth):
        f.beam(material, self.local(start), self.local(end), width, depth)

    def export(self, area="Rail", objects=None):
        f.export(area, self.name, objects)
        path = f.ROOT / "Axiom/Temp/ArtExport" / area / self.name / "collision.xml"
        ET.ElementTree(self.collision).write(path, encoding="utf-8", xml_declaration=True)
