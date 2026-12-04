"""The stationary north portal column reaches the underside of the city's 2.6 km cloud deck."""
from pathlib import Path
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f

f.reset()
positions,faces,uv,energy=[],[],[],[]
def vertex(x,y,z,u,v,strength):
    positions.append(f.view((x,y,z)))
    uv.append((u,v))
    energy.append(strength)

# One vertical sheet faces the court. The ring and gate give the distant column real parallax.
profile=((-1,0),(-.52,.045),(-.22,.22),(-.10,.78),(0,1),(.10,.78),(.22,.22),(.52,.045),(1,0))
levels=((-55,46,.65),(18,40,.92),(180,32,1),(2240,32,1),(2490,37,.96),(2596,64,.70),(2620,79,0))
for row,(height,radius,strength) in enumerate(levels):
    for i,(sx,light) in enumerate(profile):
        vertex(sx*radius,height,0,(sx+1)/2,.5,light*strength)
        if row and i:
            k=len(positions)-1
            faces.append((k-len(profile)-1,k-len(profile),k,k-1))

# A small pool of underlight on the cloud surface, depth tested behind every foreground tower.
base=len(positions)
for x,z,u,v in ((-260,-190,0,0),(260,-190,1,0),(260,190,1,1),(-260,190,0,1)):
    vertex(x,2595,z,u,v,.44)
faces.append((base,base+1,base+2,base+3))
mesh=bpy.data.meshes.new("North column")
mesh.from_pydata(positions,[],faces)
coords=mesh.uv_layers.new(name="Falloff").data
colors=mesh.color_attributes.new(name="Intensity",type="BYTE_COLOR",domain="CORNER")
for poly in mesh.polygons:
    for loop in poly.loop_indices:
        index=mesh.loops[loop].vertex_index
        coords[loop].uv=uv[index]
        colors.data[loop].color=(1,1,1,energy[index])
mesh.update()
obj=bpy.data.objects.new("North column",mesh)
bpy.context.collection.objects.link(obj)
mesh.materials.append(bpy.data.materials.new("NorthBeamGlow"))
f.export("Stadium","NorthPortalBeam",[obj])
