"""Two tiers of three spectator bays on a 200 m lower-gallery face."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f
import bpy

f.reset()
STEEL="DarkGray"
bpy.data.materials.new(STEEL).diffuse_color=(.13,.18,.22,1)
stage=f.ROOT/"Axiom/Temp/ArtExport/Stadium/GallerySpectatorTier"
atlas=stage/"GallerySpectators.png"
if not atlas.is_file():
    raise RuntimeError("Run paint_seats.py to stage the crowd atlas")
surface=bpy.data.materials.new("GallerySpectators")
surface.use_nodes=True
node=surface.node_tree.nodes.new("ShaderNodeTexImage")
node.image=bpy.data.images.load(str(atlas))
node.image.pack()
shader=surface.node_tree.nodes.get("Principled BSDF")
surface.node_tree.links.new(node.outputs["Color"],shader.inputs["Base Color"])
surface.node_tree.links.new(node.outputs["Color"],shader.inputs["Emission Color"])
shader.inputs["Emission Strength"].default_value=.5
vertices,faces,uvs=[],[],[]
for i,cx in enumerate((-63,0,63)):
    for j,cy in enumerate((-11,14)):
        w,h=54,15.2
        outer=f.rect(cx,cy,w+3.5,h+2.8,1.8)
        inner=f.rect(cx,cy,w-.12,h-.12,.75)
        for k in range(len(outer)):
            n=(k+1)%len(outer)
            f.polygon(STEEL,[outer[k],outer[n],inner[n],inner[k]],-.16,-.045)
        # The group stays on the closed front of the original gallery collider.
        k=len(vertices)
        for x,y in f.rect(cx,cy,w,h):
            vertices.append(f.point((x,y,-.042)))
        faces.append(tuple(range(k,k+4)))
        tile=(i+2*j)%4
        left,top=(tile%2)*.5,(tile//2)*.5
        # Half-texel inset keeps adjacent banks from bleeding across their framing.
        u0,u1=left+.0005,left+.4995
        v0,v1=1-top-.498,1-top-.002
        uvs.append(((u0,v0),(u1,v0),(u1,v1),(u0,v1)))
    # Sparse aisle columns separate the galleries without making a second perimeter light.
    for side in (-1,1):
        x=cx+side*29.2
        f.box(STEEL,x,1.4,-.085,1.2,36.2,.17,.28)
objects=f.mesh_objects()
mesh=bpy.data.meshes.new("Seat banks")
mesh.from_pydata(vertices,[],faces)
mesh.update()
layer=mesh.uv_layers.new(name="Spectator atlas")
for poly,coords in zip(mesh.polygons,uvs):
    for index,uv in zip(poly.loop_indices,coords):
        layer.data[index].uv=uv
ob=bpy.data.objects.new("Seat banks",mesh)
bpy.context.collection.objects.link(ob)
mesh.materials.append(surface)
f.export("Stadium","GallerySpectatorTier",objects+[ob])
