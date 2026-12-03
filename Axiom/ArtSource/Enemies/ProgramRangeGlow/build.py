"""The far camera sees the glow of two engine ports. Each crossed card uses the existing soft-dot shader."""
from pathlib import Path
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f

f.reset()
positions=[]
faces=[]
uv=[]
for side in (-1,1):
    for direction in range(3):
        start=len(positions)
        for a,b in ((-1,-1),(1,-1),(1,1),(-1,1)):
            if direction==0: delta=(a*3.8,b*1.8,0)
            elif direction==1: delta=(0,b*1.8,a*3.7)
            else: delta=(a*3.8,0,b*3.7)
            positions.append(f.view((side*1.15+delta[0],.04+delta[1],-1.36+delta[2])))
            uv.append(((a+1)/2,(b+1)/2))
        faces.append(tuple(range(start,start+4)))
mesh=bpy.data.meshes.new("Exhaust light")
mesh.from_pydata(positions,[],faces)
layer=mesh.uv_layers.new(name="Falloff").data
for face in mesh.polygons:
    for loop in face.loop_indices:layer[loop].uv=uv[mesh.loops[loop].vertex_index]
color=mesh.color_attributes.new(name="Glow",type="BYTE_COLOR",domain="CORNER")
for entry in color.data:entry.color=(1,1,1,1)
mesh.update()
ob=bpy.data.objects.new("Exhaust light",mesh)
bpy.context.collection.objects.link(ob)
mesh.materials.append(bpy.data.materials.new("ProgramRangeGlow"))
f.export("Enemies","ProgramRangeGlow",[ob])
