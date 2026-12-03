"""Metre-scale hard surface primitives and pilot-view look development."""
import math
from pathlib import Path
from collections import defaultdict
import bpy
import bmesh
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[3]
SOURCE = ROOT / "Axiom/ArtSource"
ROOM = ROOT / "DevNotes/DesignRoom"
BODY, LINE, LAMP, VOID, PANE = "GridGlass", "LightLineCyan", "LightColumnWhite", "Black", "PassageGlass"
parts = defaultdict(lambda: ([], []))
offset = (0, 0, 0)
side = 1
group = ""
def reset():
    global offset, side, group
    bpy.ops.wm.read_factory_settings(use_empty=True)
    parts.clear()
    offset, side, group = (0,0,0), 1, ""
def point(p):
    x,y,z=p
    return (-offset[0]-side*x,-offset[2]-side*z,offset[1]+y)
def solid(mat, rings):
    verts, faces=parts[(group,mat)]
    k=len(verts)
    n=len(rings[0])
    verts.extend(point(p) for ring in rings for p in ring)
    faces.append(tuple(range(k,k+n)))
    for j in range(len(rings)-1):
        for i in range(n):
            a=k+j*n+i
            b=k+j*n+(i+1)%n
            faces.append((a,b,b+n,a+n))
    faces.append(tuple(reversed(range(len(verts)-n,len(verts)))))
def polygon(mat, xy, front, back):
    solid(mat,[[(x,y,z) for x,y in xy] for z in (front,back)])
def rect(x,y,w,h,cut=0):
    a,b=w/2,h/2
    if cut<=0: return [(x-a,y-b),(x+a,y-b),(x+a,y+b),(x-a,y+b)]
    c=min(cut,a*.9,b*.9)
    return [(x-a+c,y-b),(x+a-c,y-b),(x+a,y-b+c),(x+a,y+b-c),(x+a-c,y+b),(x-a+c,y+b),(x-a,y+b-c),(x-a,y-b+c)]
def box(mat,x,y,z,w,h,d,cut=0):
    polygon(mat,rect(x,y,w,h,cut),z-d/2,z+d/2)
def hexagon(x,y,rx,ry):
    return [(x+rx*math.cos(i*math.pi/3),y+ry*math.sin(i*math.pi/3)) for i in range(6)]
def band(mat,outer,inner,z1,z2):
    for i in range(len(outer)):
        j=(i+1)%len(outer)
        solid(mat,[[(a,b,z1) for a,b in (outer[i],outer[j])]+[(a,b,z2) for a,b in (inner[j],inner[i])],
                   [(a,b,z1+.12) for a,b in (outer[i],outer[j])]+[(a,b,z2+.12) for a,b in (inner[j],inner[i])]])
def beam(mat,a,b,width,depth=None):
    a,b=Vector(a),Vector(b)
    axis=(b-a).normalized()
    ref=Vector((0,0,1)) if abs(axis.z)<.92 else Vector((0,1,0))
    u=axis.cross(ref).normalized()*width/2
    v=axis.cross(u).normalized()*(depth or width)/2
    solid(mat,[[p-u-v,p+u-v,p+u+v,p-u+v] for p in (a,b)])
def material(name):
    m=bpy.data.materials.get(name)
    if m:return m
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    s=m.node_tree.nodes.get("Principled BSDF")
    base={BODY:(.036,.062,.094),VOID:(.003,.006,.011),LINE:(.16,.59,.7),LAMP:(.74,.94,1),PANE:(.035,.12,.17),"Floor":(.018,.031,.047),"Distant":(.032,.054,.076)}[name]
    s.inputs["Base Color"].default_value=(*base,1)
    s.inputs["Metallic"].default_value=.48 if name in (BODY,"Floor") else .18
    s.inputs["Roughness"].default_value=.13 if name=="Floor" else .32
    s.inputs["Emission Color"].default_value=(*base,1)
    s.inputs["Emission Strength"].default_value={LINE:2.1,LAMP:5,BODY:.16,"Distant":.9}.get(name,.06)
    if name==PANE:
        s.inputs["Alpha"].default_value=.21
        s.inputs["Metallic"].default_value=.25
    return m
def mesh_objects():
    result=[]
    for (label,mat),(v,f) in parts.items():
        name=(label+" " if label else "")+{BODY:"Structure",LINE:"Guides",LAMP:"Lenses",VOID:"Recesses",PANE:"Glazing"}.get(mat,mat)
        mesh=bpy.data.meshes.new(name)
        mesh.from_pydata(v,[],f)
        mesh.update()
        bm=bmesh.new();bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        bm.to_mesh(mesh);bm.free()
        ob=bpy.data.objects.new(name,mesh)
        bpy.context.collection.objects.link(ob)
        mesh.materials.append(material(mat))
        result.append(ob)
    parts.clear()
    return result
def view(p):
    return Vector((-p[0],-p[2],p[1]))
def light(name,p,target,power,size,color):
    l=bpy.data.lights.new(name,"AREA")
    l.energy=power;l.shape="DISK";l.size=size;l.color=color
    o=bpy.data.objects.new(name,l);bpy.context.collection.objects.link(o)
    o.location=view(p);o.rotation_euler=(view(target)-o.location).to_track_quat("-Z","Y").to_euler()
def render(path,eye,look,lens=28,shift=0,width=1200,roll=0):
    mesh_objects()
    scene=bpy.context.scene
    scene.render.engine="CYCLES"
    scene.cycles.samples=8
    scene.cycles.use_denoising=True
    scene.cycles.max_bounces=4
    try:
        pref=bpy.context.preferences.addons["cycles"].preferences
        pref.compute_device_type="OPTIX";pref.get_devices()
        if any(d.type=="OPTIX" for d in pref.devices):
            for d in pref.devices:d.use=d.type=="OPTIX"
            scene.cycles.device="GPU"
    except (TypeError,RuntimeError):pass
    w=bpy.data.worlds.new("Night haze");scene.world=w;w.use_nodes=True
    bg=w.node_tree.nodes.get("Background")
    bg.inputs[0].default_value=(.052,.085,.125,1);bg.inputs[1].default_value=.6
    c=bpy.data.cameras.new("Pilot");c.lens=lens;c.clip_end=5000;c.shift_y=shift
    o=bpy.data.objects.new("Pilot",c);bpy.context.collection.objects.link(o)
    o.location=view(eye);o.rotation_euler=(view(look)-o.location).to_track_quat("-Z","Y").to_euler();scene.camera=o
    if roll:
        o.rotation_euler.rotate_axis("Z", math.radians(roll))
    scene.render.resolution_x=width;scene.render.resolution_y=round(width*9/16);scene.render.resolution_percentage=100
    scene.render.image_settings.file_format="PNG";scene.view_settings.view_transform="AgX"
    path.parent.mkdir(parents=True,exist_ok=True)
    scene.render.filepath=str(path);bpy.ops.render.render(write_still=True)
def export(area,name,objects=None):
    from mathutils import Matrix
    objs=objects or mesh_objects()
    folder=SOURCE/area/name;folder.mkdir(parents=True,exist_ok=True)
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(folder/(name+".blend")))
    # Unity's baked FBX importer maps source +X and +Y to game +X and +Z.
    stage=ROOT/"Axiom/Temp/ArtExport"/area/name;stage.mkdir(parents=True,exist_ok=True)
    for ob in objs:ob.data.transform(Matrix.Rotation(math.pi,4,"Z"))
    bpy.ops.object.select_all(action="DESELECT")
    for ob in objs:ob.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(stage/(name+".fbx")),use_selection=True,object_types={"MESH"},axis_forward="-Z",axis_up="Y",bake_space_transform=True,apply_scale_options="FBX_SCALE_UNITS",bake_anim=False,add_leaf_bones=False)
