"""Chamfered wall recess with a split level light. All dimensions are metres."""
import bpy
import form as f

EDGE = "DarkGray"


def panel(point, width, height, relief, *, cut=None, edging=None, line_height=None, edge_material=EDGE, inset_material=f.BODY):
    """point(u, v, depth) maps the panel's plane and its outward normal into kit space."""
    short = min(width, height)
    cut = cut if cut is not None else short * 0.17
    edging = edging if edging is not None else min(0.44, short * 0.032)
    line_height = line_height if line_height is not None else min(0.29, short * 0.037)
    if edge_material == EDGE and not bpy.data.materials.get(EDGE):
        bpy.data.materials.new(EDGE).diffuse_color = (0.23, 0.33, 0.38, 1.0)

    outer = f.rect(0, 0, width, height, cut)
    inner = f.rect(0, 0, width - 2 * edging, height - 2 * edging, cut - 0.55 * edging)
    for i in range(len(outer)):
        j = (i + 1) % len(outer)
        section = (outer[i], outer[j], inner[j], inner[i])
        back = [point(u, v, 0) for u, v in section]
        front = [point(u, v, depth * relief) for (u, v), depth in zip(section, (1, 1, 0.34, 0.34))]
        f.solid(edge_material, [back, front])

    f.solid(inset_material, [[point(u, v, d * relief) for u, v in inner] for d in (0.10, 0.30)])
    for left, right in ((-0.37, 0.14), (0.215, 0.365)):
        low, high = left * width, right * width
        half = line_height / 2
        line = [(low, -half), (high - half, -half), (high, half), (low + half, half)]
        f.solid(f.LINE, [[point(u, v, d * relief) for u, v in line] for d in (0.36, 0.65)])


def joined(name):
    """Keep the single mesh-node binding of a model that originally imported as one mesh."""
    objects = f.mesh_objects()
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.name = name
    obj.data.name = name
    return [obj]
