"""Rail lesson hardware. All dimensions are relative to the existing scoring or damage root."""
import math
from pathlib import Path
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"Architecture"))
import form as f
sys.path.insert(0,str(f.SOURCE/"Enemies"))
import program_forms as enemy

def ring_points(radius,count,z,phase=0):
    return [(radius*math.cos(phase+i*math.tau/count),radius*math.sin(phase+i*math.tau/count),z) for i in range(count)]

def hoop():
    # Build the broad backs and the separate continuous scoring light on the original six chords.
    steel = "DarkGray"
    bpy.data.materials.new(steel).diffuse_color = (.15, .21, .24, 1)
    nodes=ring_points(10,6,0)
    for i,a in enumerate(nodes):
        b=nodes[(i+1)%6]
        def chord(t,z):
            return (a[0]+t*(b[0]-a[0]),a[1]+t*(b[1]-a[1]),z)
        f.beam(f.BODY,chord(.02,0),chord(.98,0),.69,.80)
        for face in (-1,1):
            f.beam(f.LINE,chord(.038,face*.42),chord(.962,face*.42),.27,.060)
        f.box(f.BODY,*a,1.24,1.04,1.25,.24)
        for face in (-1,1):
            f.box(steel, a[0], a[1], face * .638, 1.14, .94, .082, .21)
            f.box(f.BODY,a[0],a[1],face*.65,.72,.61,.11,.13)
            f.box(f.LAMP,a[0],a[1],face*.715,.43,.36,.05,.085)
    # Keep the socket mesh identity used by all installed hoop prefabs.
    objects = f.mesh_objects()
    sockets = next(obj for obj in objects if obj.name == steel)
    sockets.name = sockets.data.name = "Recesses"
    f.export("Rail", "LessonHoop", objects)

def bezel(mat,count,inner,outer,z,depth,phase=0):
    lo=ring_points(inner,count,z,phase);hi=ring_points(outer,count,z,phase)
    for j in range(count):
        k=(j+1)%count
        a=[lo[j],hi[j],hi[k],lo[k]]
        f.solid(mat,[a,[(x,y,z+depth) for x,y,z in a]])

def target():
    # The opposed faceplates read on both sides of a pass. Four deliberate gaps reveal the core.
    bezel(f.BODY,8,1.02,1.40,-.22,.44,math.pi/8)
    bezel(f.VOID,8,.97,1.05,-.23,.46,math.pi/8)
    for side in (-1,1):
        bezel(f.LINE,8,1.23,1.28,side*.24,.026,math.pi/8)
        for i in range(4):
            x,y=math.cos(i*math.pi/2),math.sin(i*math.pi/2)
            f.beam(f.BODY,(x*.73,y*.73,side*.12),(x*1.28,y*1.28,side*.28),.25,.19)
            f.beam(f.LAMP,(x*.96,y*.96,side*.26),(x*1.22,y*1.22,side*.38),.125,.09)
    def diamond(w,h,z):return [(0,h,z),(w,0,z),(0,-h,z),(-w,0,z)]
    f.solid(f.LAMP,[diamond(.018,.02,-.56),diamond(.67,.80,-.13),diamond(.67,.80,.13),diamond(.018,.02,.56)])
    f.export("Rail","LessonTarget")

def turret():
    from mathutils import Matrix, Vector

    # The root's octahedron spans 1.30 by 1.90 m. Its four tips carry the emitter faces.
    def equator(radius, height):
        return [(radius * math.sin(i * math.pi / 2), height,
                 radius * math.cos(i * math.pi / 2)) for i in range(4)]

    f.solid(enemy.BODY, [equator(.016, -.95), equator(.65, 0), equator(.016, .95)])
    for i, tip in enumerate(equator(.65, 0)):
        for height in (-.94, .94):
            f.beam(enemy.LINE, (0, height, 0), tip, .035)
        outward = Vector(tip).normalized()
        tangent = Vector((outward.z, 0, -outward.x))
        for radius, width, height, mat in ((.625, .265, .175, f.VOID),
                                           (.664, .190, .095, enemy.LINE)):
            frame = [outward * radius + tangent * x + Vector((0, y, 0))
                     for x, y in f.rect(0, 0, width, height, .036)]
            f.solid(mat, [frame, [p + outward * .035 for p in frame]])

    # Unity composes Euler angles Z, X, Y. Both octagons use the original ring planes.
    for pitch, yaw, roll in ((12, 25, 20), (78, 0, 20)):
        basis = (Matrix.Rotation(math.radians(yaw), 3, "Y")
                 @ Matrix.Rotation(math.radians(pitch), 3, "X")
                 @ Matrix.Rotation(math.radians(roll), 3, "Z"))

        def section(angle, profile):
            return [basis @ Vector((r * math.cos(angle), r * math.sin(angle), depth))
                    for r, depth in profile]

        def track(profile, material, start, end):
            f.solid(material, [section(start, profile), section(end, profile)])

        for corner in range(8):
            a = corner * math.pi / 4
            b = a + math.pi / 4
            track([(1.42,-.05),(1.45,-.08),(1.55,-.08),(1.58,-.05),
                   (1.58,.05),(1.55,.08),(1.45,.08),(1.42,.05)], enemy.BODY, a, b)
            for side in (-1, 1):
                track([(1.48,side*.079),(1.52,side*.079),(1.52,side*.086),
                       (1.48,side*.086)], enemy.LINE, a, b)
            # Compact insulated joints at each bend leave the octagons open in silhouette.
            for start, end in ((a, a+.031), (b-.031, b)):
                track([(1.413,-.086),(1.587,-.086),(1.587,.086),(1.413,.086)],
                      f.BODY, start, end)
    f.export("Rail", "LessonTurret")

def build(name):
    enemy.reset()
    {"LessonHoop":hoop,"LessonTarget":target,"LessonTurret":turret}[name]()
