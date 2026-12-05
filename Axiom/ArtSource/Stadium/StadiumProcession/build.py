"""The ascending court, in metres east, north and up from the centre of the arena."""
import math
import sys
from collections import defaultdict
from pathlib import Path

import bpy
from mathutils import Vector
from mathutils.geometry import tessellate_polygon

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import form

form.reset()
BODY, EDGE, CYAN, WHITE = "GridGlass", "DarkGray", "CourtCyan", "CourtWhite"
surfaces = defaultdict(lambda: ([], []))
collision = []


def add_face(bucket, points):
    vertices, faces = bucket
    start = len(vertices)
    vertices.extend(points)
    faces.append(tuple(range(start, len(vertices))))


def area(points):
    return sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(points, points[1:] + points[:1])) / 2


def convex_hull(points):
    def cross(a, b, c):
        return (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])

    def boundary(points):
        out = []
        for p in points:
            while len(out) >= 2 and cross(out[-2], out[-1], p) <= 1e-7:
                out.pop()
            out.append(p)
        return out[:-1]

    ordered = sorted(set(points))
    return boundary(ordered) + boundary(reversed(ordered))


def convex_parts(points):
    # Merge neighbouring triangles wherever their union still has a convex outline.
    flat = [Vector((x, z, 0)) for x, z in points]
    triangles = tessellate_polygon([flat])
    pieces = [[points[i] for i in tri] for tri in triangles]
    for _ in range(len(triangles)):
        merged = False
        for i, a in enumerate(pieces):
            for j in range(i + 1, len(pieces)):
                b = pieces[j]
                if len(set(a) & set(b)) < 2:
                    continue
                hull = convex_hull(a + b)
                if abs(area(hull) - abs(area(a)) - abs(area(b))) < 0.001:
                    pieces[i] = hull
                    pieces.pop(j)
                    merged = True
                    break
            if merged:
                break
        if not merged:
            break
    return pieces


def oriented(x, depth, height, centre, angle):
    c, s = math.cos(angle), math.sin(angle)
    return (centre[0] + x*c - depth*s, centre[1] + x*s + depth*c, height)


def cross_joint(corners, inward, material, reverse_winding):
    """A short transverse seam meets the long channel at the end of a broad return."""
    a, b, c, d = map(Vector, corners)
    travel = ((d-a).length+(c-b).length)/2
    rows = []
    for distance, recess in [(0,0), (travel*.55-.82,0), (travel*.55-.28,.28),
                              (travel*.55+.28,.28), (travel*.55+.82,0), (travel,0)]:
        t = distance/travel
        left, right = a.lerp(d,t), b.lerp(c,t)
        rows.append([tuple(left.lerp(right,u) + inward*(recess if 0<u<1 else 0))
                     for u in (0,.14,.92,1)])
    for band,(lo,hi) in enumerate(zip(rows,rows[1:])):
        for k in range(3):
            finish = BODY if band == 2 and k == 1 else material
            quad = [lo[k], lo[k+1], hi[k+1], hi[k]]
            add_face(surfaces[finish], quad[::-1] if reverse_winding else quad)


def recessed_joint(front_a, back_a, front_b, material):
    """Cut a shallow dogleg into a broad return. All four silhouette corners stay put."""
    origin = Vector(front_a)
    across = Vector(back_a) - origin
    along = Vector(front_b) - origin
    inward = along.cross(across).normalized()
    # Start both hands at the foot while retaining the original solid-side normal.
    reverse_winding = along.z < 0
    if reverse_winding:
        origin = Vector(front_b)
        along = -along
    width = across.length
    # The channel changes direction once. It closes flush at the end of each structural member.
    rows = []
    paired = width >= 37 and along.length >= 45
    for height, centre, second, recess in [(0, .28, .71, 0), (.10, .28, .71, .46),
            (.26, .28, .71, .46), (.44, .51, .71, .46), (.65, .51, .85, .46),
            (.78, .51, .85, .46), (1, .51, .85, 0)]:
        stations = [(0, 0), (centre-1.05/width, 0), (centre-.38/width, recess),
                    (centre+.38/width, recess), (centre+1.05/width, 0)]
        if paired:
            stations.extend([(second-.80/width, 0), (second-.30/width, recess*.75),
                             (second+.30/width, recess*.75), (second+.80/width, 0)])
        stations.append((1, 0))
        rows.append([tuple(origin + across*u + along*height + inward*d) for u, d in stations])
    for row_index, (lo, hi) in enumerate(zip(rows, rows[1:])):
        for band in range(len(lo)-1):
            finish = material
            if band == 2:
                finish = CYAN if row_index == 1 else BODY
            elif band == 6:
                finish = EDGE if row_index == 4 else BODY
            corners = [lo[band], lo[band+1], hi[band+1], hi[band]]
            if paired and band == 0 and row_index in (1,5):
                cross_joint(corners, inward, material, reverse_winding)
            else:
                add_face(surfaces[finish], corners[::-1] if reverse_winding else corners)


def slice_profile(profile, level, keep_above):
    """Clip the profile to one side of a diagonal course line in local x/course space."""
    out = []
    for a, b in zip(profile, profile[1:]+profile[:1]):
        inside_a = a[1] >= level if keep_above else a[1] <= level
        inside_b = b[1] >= level if keep_above else b[1] <= level
        if inside_a:
            out.append(a)
        if inside_a != inside_b:
            t = (level-a[1])/(b[1]-a[1])
            out.append((a[0]+t*(b[0]-a[0]), level))
    return out


def cheek_courses(profile, depth, centre, angle, pier):
    """Two cuts cross each broad face. They feather to zero depth at the silhouette."""
    hand = 1 if sum(x for x, y in profile) >= 0 else -1
    slope = (.28 if pier else .20)*hand
    outline = [(x, y-slope*x) for x, y in profile]
    low, high = min(q for x, q in outline), max(q for x, q in outline)

    def face(points, offsets, material):
        for side in (-1, 1):
            pts = [oriented(x, side*(depth/2-d), q+slope*x, centre, angle)
                   for (x, q), d in zip(points, offsets)]
            add_face(surfaces[material], pts if (area(points)>0) == (side<0) else pts[::-1])

    def flat(start, end):
        cut = slice_profile(slice_profile(outline, start, True), end, False)
        if len(cut) >= 3 and abs(area(cut)) > .001:
            # A bound exactly on a vertex can emit it twice.
            clean = [p for i,p in enumerate(cut) if math.dist(p,cut[i-1]) > .00001]
            face(clean, [0]*len(clean), BODY)

    def row(q):
        xs = [a[0]+(q-a[1])*(b[0]-a[0])/(b[1]-a[1])
              for a,b in zip(outline,outline[1:]+outline[:1]) if (a[1]>q) != (b[1]>q)]
        if len(xs) != 2:
            raise ValueError("A cheek course must cross one continuous face")
        left, right = sorted(xs)
        return [(left+(right-left)*u, q) for u in (0, .09, .28, .91, 1)]

    cursor = low-1
    for index, fraction in enumerate((.31, .70) if pier else (.34, .63)):
        mid = low+(high-low)*fraction
        levels = [(mid-1.05,0), (mid-.42,.40), (mid+.42,.40), (mid+1.05,0)]
        flat(cursor, levels[0][0])
        for band, ((qa, da), (qb, db)) in enumerate(zip(levels,levels[1:])):
            breaks = sorted({qa, qb, *(q for x,q in outline if qa<q<qb)})
            for first, last in zip(breaks,breaks[1:]):
                lower, upper = row(first), row(last)
                a = da+(db-da)*(first-qa)/(qb-qa)
                b = da+(db-da)*(last-qa)/(qb-qa)
                for k in range(len(lower)-1):
                    points = [lower[k], lower[k+1], upper[k+1], upper[k]]
                    inset = [a if k else 0, a if k+1<4 else 0,
                             b if k+1<4 else 0, b if k else 0]
                    material = EDGE if band == 0 else BODY
                    if band == 1 and k == 1 and index == 0:
                        material = CYAN
                    face(points, inset, material)
        cursor = levels[-1][0]
    flat(cursor, high+1)


def extrude(profile, depth, centre, angle, name):
    def ends(points):
        points = points if area(points) > 0 else points[::-1]
        return [[oriented(x, d, h, centre, angle) for x, h in points] for d in (-depth/2, depth/2)]

    front, back = ends(profile)
    if name in ("Gate shoulder", "Rim pier"):
        cheek_courses(profile, depth, centre, angle, name == "Rim pier")
    else:
        add_face(surfaces[BODY], front)
        add_face(surfaces[BODY], back[::-1])
    # The two inner returns form a pair across the flight path. On the positive
    # half the inward-facing profile edges run downwards in perimeter order.
    paired_inner = name in ("Gate shoulder", "Rim pier") and all(x > 0 for x, _ in profile)
    for i, p in enumerate(front):
        j = (i+1) % len(front)
        material = EDGE if front[j][2] > p[2] + 1 else BODY
        inner_return = paired_inner and front[j][2] < p[2] - 1
        if (material == EDGE or inner_return) and math.dist(p, front[j]) >= 25 and depth >= 32:
            recessed_joint(p, back[i], front[j], EDGE)
        else:
            add_face(surfaces[material], [p, back[i], back[j], front[j]])
    for outline in convex_parts(profile):
        a, b = ends(outline)
        collision.append((name, a, b))


def facing(profile, distance, centre, angle, material):
    ordered = profile if area(profile) > 0 else profile[::-1]
    for side in (-1, 1):
        points = [oriented(x, side*distance, y, centre, angle) for x, y in ordered]
        add_face(surfaces[material], points if side < 0 else points[::-1])


def threshold(radius, half, height, open_top, angle):
    centre = (math.sin(angle)*radius, -math.cos(angle)*radius)
    depth = 38 if height < 130 else 54
    base = half*1.78
    cap = height*(1.72 if open_top else 1.35)
    top = half*(.85 if open_top else .35)
    for side in (-1, 1):
        def hand(profile):
            return [(side*x, y) for x, y in profile]

        outline = [(base+16, 0), (half+23, 0), (half+15, height*.61), (half, height*.84),
                   (top, height), (top, cap-4), (half*.88, cap), (base-8, height*.58)]
        extrude(hand(outline), depth, centre, angle, "Gate shoulder")
        seam = [(half+22, 1), (half+16, height*.61), (half+1, height*.84), (top, height),
                (top, height+3), (half+4, height*.85), (half+19, height*.62), (half+25, 1)]
        facing(hand([(x+1.4, y) for x, y in seam]), depth/2+.045, centre, angle, CYAN)
        # The return slopes into the crown. Keep the trim on the cheek up the whole slope.
        def shoulder_trim(t, inset):
            x = (1-t)*(base-8) + t*half*.88 - inset
            y = (1-t)*height*.58 + t*cap
            return (x, y)
        facing(hand([shoulder_trim(.06, 1.2), shoulder_trim(.90, 1.2),
                     shoulder_trim(.89, 3.0), shoulder_trim(.08, 3.8)]),
               depth/2+.07, centre, angle, EDGE)
        facing(hand([(base+12,.4),(base-4,height*.46),(base-15,height*.52),(base-8,.4)]),
               depth/2+.10, centre, angle, EDGE)
        # Two short mitres register the foot to the shoulder on both faces of the gate.
        # Each line ends inside the dark cheek and leaves the flight aperture as the brightest edge.
        def panel_point(t, u):
            inner = half+23 - 8*t/.61
            outer = base+16 - 24*t/.58
            return (inner+(outer-inner)*u, height*t)

        crease = [panel_point(.19,.44), panel_point(.19,.64), panel_point(.32,.76),
                  panel_point(.42,.76), panel_point(.42,.73), panel_point(.33,.73),
                  panel_point(.20,.63), panel_point(.20,.44)]
        facing(hand(crease), depth/2+.16, centre, angle, EDGE)
        facing(hand([panel_point(.19,.25), panel_point(.19,.44),
                     panel_point(.20,.44), panel_point(.20,.25)]),
               depth/2+.16, centre, angle, CYAN)
    if not open_top:
        w = half*.38
        extrude([(-w,height),(w,height),(w,cap-4),(w*.70,cap+3),(-w*.70,cap+3),(-w,cap-4)],
                depth-3, centre, angle, "Lintel")
        facing([(-w*.92,height+.8),(w*.92,height+.8),(w*.83,height+3.4),(-w*.83,height+3.4)],
               (depth-3)/2+.06, centre, angle, WHITE)


def ring(radius, width, z, height, gap, material, solid=False):
    for i in range(12):
        a, b = (i-.5)*math.pi/6, (i+.5)*math.pi/6
        def corner(r, t, h):
            return ((math.cos(a)*(1-t)+math.cos(b)*t)*r,
                    (math.sin(a)*(1-t)+math.sin(b)*t)*r, h)
        low = [corner(radius,gap,z), corner(radius+width,gap,z),
               corner(radius+width,1-gap,z), corner(radius,1-gap,z)]
        high = [(x,y,h+height) for x,y,h in low]
        if solid:
            # Radial joints are cut into the halo's underside. Their ends sit flush at both rims.
            lanes = (0, .12, .30, .87, 1)
            rows = []
            for along, slant, inset in [(gap,0,0), (.30,-.036,0), (.304,-.036,.36),
                    (.309,-.036,.36), (.313,-.036,0), (.69,.036,0), (.694,.036,.36),
                    (.699,.036,.36), (.703,.036,0), (1-gap,0,0)]:
                rows.append([corner(radius+width*u, along+slant*(u-.5),
                                    z+(inset if 0<u<1 else 0)) for u in lanes])
            for j,(left,right) in enumerate(zip(rows,rows[1:])):
                for k in range(len(lanes)-1):
                    finish = EDGE if j in (1,5) else material
                    if j == 2 and k == 1:
                        finish = CYAN
                    add_face(surfaces[finish], [left[k],right[k],right[k+1],left[k+1]])
        else:
            add_face(surfaces[material], low[::-1])
        add_face(surfaces[material], high)
        for j in range(4):
            k = (j+1) % 4
            add_face(surfaces[material], [low[j],low[k],high[k],high[j]])
        if solid:
            collision.append(("Halo segment", low[::-1], high[::-1]))


outer_threshold = 923  # The 38 m gate projects outward from the hoop plane at radius 904, clear of the north lift.
for bearing in (0, math.pi):
    threshold(outer_threshold, 61, 84, False, bearing)
    threshold(576, 90, 157, False, bearing)
    threshold(360, 124, 163, True, bearing)
for bearing in (math.pi/2, -math.pi/2):
    threshold(outer_threshold, 61, 84, False, bearing)
ring(328, 37, 455, 26, .009, BODY, True)
ring(327.82, .14, 458, 2.8, .024, CYAN)
ring(327.82, .14, 475, 1.15, .19, WHITE)
ring(331, 9, 454.72, .15, .026, EDGE)
ring(337, 2.4, .16, .04, .07, CYAN)
ring(368, 6, .17, .04, .32, EDGE)
for i in range(12):
    angle = math.radians(15+30*i)
    centre = (math.sin(angle)*965, -math.cos(angle)*965)
    for sign in (-1, 1):
        def hand(profile):
            return [(sign*x, h) for x, h in profile]

        extrude(hand([(11,0),(53,0),(51,180),(29,329),(13,307),(21,134)]),
                48, centre, angle, "Rim pier")
        facing(hand([(15,305),(28,324),(48,181),(46,180),(26,309),(17,299)]), 24.06, centre, angle, CYAN)
        facing(hand([(30,35),(34,35),(33,140),(30,160)]), 24.09, centre, angle, EDGE)
        # A single mitred joint marks the change from the broad foot to the upper blade.
        bottom = (27, 115 + (124-115)*5/17)
        top = (27, 118 + (126-118)*5/15.5)
        joint = [bottom,(39,124),(45,146),(44,153),(37.5,126),top]
        facing(hand(joint), 24.17, centre, angle, EDGE)
        facing(hand([(22,115),bottom,top,(22,118)]),
               24.17, centre, angle, CYAN)


def mesh_object(name, vertices, faces, material):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([(-x,-y,z) for x,y,z in vertices], [], faces)
    mesh.update()
    if material in (CYAN, WHITE):
        phases = mesh.uv_layers.new(name="Reveal").data
        for loop in mesh.loops:
            x, north, height = vertices[loop.vertex_index]
            sweep = abs(math.atan2(x, -north)) / math.pi
            delay = .32 + .53*sweep if height >= 450 else .05 + .74*sweep
            phases[loop.index].uv = (delay, 0)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    mesh.materials.append(form.material(material))
    return obj


for slot, source in [(CYAN, form.LINE), (WHITE, form.LAMP), (EDGE, form.BODY)]:
    duplicate = form.material(source).copy()
    duplicate.name = slot
    if slot == EDGE:
        duplicate.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value = (.09,.15,.19,1)

objects = [mesh_object(name, *geometry, name) for name, geometry in surfaces.items()]
for i, (label, front, back) in enumerate(collision):
    n = len(front)
    faces = [tuple(range(n)), tuple(reversed(range(n, 2*n)))]
    faces += [(j,j+n,(j+1)%n+n,(j+1)%n) for j in range(n)]
    obj = mesh_object(f"Hull {i+1:03} {label}", front+back, faces, BODY)
    obj.display_type = 'WIRE'
    obj.hide_render = True
    objects.append(obj)

form.export("Stadium", "StadiumProcession", objects)
