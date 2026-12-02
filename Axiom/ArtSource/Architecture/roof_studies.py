"""Pilot-height massing studies for the stadium glazing and skyline."""
from pathlib import Path
import math
import random
import sys

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import form as f

f.reset()
# Use one tenth scale in the study for camera clipping and lighting falloff.
def point(p):
    return tuple(v * .1 for v in p)

def beam(mat,a,b,width):
    f.beam(mat,point(a),point(b),width*.1)

def floor_ring(r,h,angle):
    t=math.radians(angle)
    return (math.sin(t)*r,h,math.cos(t)*r)

def facet(name,verts,faces,material):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata([f.view(point(v)) for v in verts],[],faces)
    mesh.update()
    ob=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(ob)
    mesh.materials.append(material)
    return ob

def emission(name,color):
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    nt=m.node_tree
    node=nt.nodes.new("ShaderNodeEmission")
    node.inputs[0].default_value=(*color,1)
    nt.links.new(node.outputs[0], nt.nodes.get("Material Output").inputs[0])
    return m

def weather():
    mat=emission("Underside",(.1,.16,.19))
    nt=mat.node_tree
    node=next(n for n in nt.nodes if n.type=="EMISSION")
    tex=nt.nodes.new("ShaderNodeTexNoise")
    tex.inputs["Scale"].default_value=10
    tex.inputs["Detail"].default_value=5
    tex.inputs["Distortion"].default_value=.85
    ramp=nt.nodes.new("ShaderNodeValToRGB")
    c=ramp.color_ramp
    c.elements[0].position=.26
    c.elements[0].color=(.010,.017,.026,1)
    c.elements[1].position=.72
    c.elements[1].color=(.18,.26,.30,1)
    mid=c.elements.new(.51)
    mid.color=(.035,.066,.088,1)
    nt.links.new(tex.outputs["Fac"],ramp.inputs[0])
    nt.links.new(ramp.outputs[0],node.inputs[0])
    edge=18000
    facet("Storm ceiling",[(-edge,2600,-edge),(edge,2600,-edge),(edge,2600,edge),(-edge,2600,edge)],[(0,1,2,3)],mat)

def main():
    rng=random.Random(932)
    weather()
    pane=f.material(f.PANE)
    pane.node_tree.nodes.get("Principled BSDF").inputs["Alpha"].default_value=.10
    for i in range(12):
        a=i*30-15
        b=a+30
        def corners(r,y):
            return [floor_ring(r/math.cos(math.pi/12),y,t) for t in (a,b)]
        lo=corners(1182,600)
        hi=corners(140,960)
        facet("Sloping pane",lo+hi,[(0,1,3,2)],pane)
        beam(f.BODY,lo[0],hi[0],13)
        beam(f.LINE,lo[0],hi[0],1.4)
        for t in (.0,.32,.64,1):
            ends=corners(1182+(140-1182)*t,600+360*t)
            beam(f.BODY,*ends,5.2)
            beam(f.LINE,*ends,1.15)
        base=corners(1152,0)
        wall=corners(1152,500)
        facet("Gallery",base+wall,[(0,1,3,2)],f.material(f.BODY))
        for y in (43,126,155,275,370,476,500,603):
            beam(f.LINE,*corners(1152,y),1.7 if y!=476 else 4)
        for j in range(4):
            ratio=j/4
            def mix(arr):
                return tuple(v+(w-v)*ratio for v,w in zip(*arr))
            beam(f.BODY,mix(wall),mix(lo),7)
    for ring,count,radius in ((0,26,2850),(1,35,5350)):
        for i in range(count):
            a=360*i/count+rng.uniform(-3,3)
            if 36<a<55:continue
            x,_,z=floor_ring(radius+rng.uniform(-420,430),0,a)
            h=rng.uniform(1500,2500) if ring==0 else rng.uniform(2900,4200)
            w=rng.uniform(105,260)
            d=w*.73
            for y,level,scale in ((0,.77,1),(.77,.93,.82),(.93,1,.64)):
                f.box(f.BODY,x*.1,(y+level)*h*.05,z*.1,w*scale*.1,(level-y)*h*.1,d*scale*.1,w*.012)
            for y in range(180,int(h*.83),181):
                beam(f.LINE,(x-w*.38,y,z-d*.51),(x+w*.24,y,z-d*.51),5.6)
            beam(f.LINE,(x-w*.42,110,z-d*.46),(x-w*.42,h*.77,z-d*.46),4)
    sx,_,sz=floor_ring(8000,0,45)
    for j,(w,y,h) in enumerate(((840,0,2100),(595,2100,1500),(352,3600,1300),(107,4900,1200))):
        f.box(f.BODY,sx*.1,(y+h/2)*.1,sz*.1,w*.1,h*.1,w*.066,w*.018)
        for k in (-1,1):
            beam(f.LAMP,(sx+k*w*.29,y,sz-w*.34),(sx+k*w*.29,y+h,sz-w*.34),9)
    edge=1350
    facet("Reflecting court",[(-edge,0,-edge),(edge,0,-edge),(edge,0,edge),(-edge,0,edge)],[(0,1,2,3)],f.material("Floor"))
    for k in range(-1100,1150,96):
        beam(f.LINE,(k,.1,-1140),(k,.1,1140),.65)
        beam(f.LINE,(-1140,.1,k),(1140,.1,k),.65)
    f.light("City bounce",point((-500,550,-350)),point((0,1200,1000)),750000,130,(.58,.81,1))
    f.mesh_objects()
    dest=f.ROOM/"2026-12-02-stadium-roof"
    for label,eye,yaw,pitch in (("low",(-220,42,-730),33,20),("high",(-470,385,-620),48,15)):
        yaw,pitch=map(math.radians,(yaw,pitch))
        aim=tuple(v+d*1600 for v,d in zip(eye,(math.sin(yaw)*math.cos(pitch),math.sin(pitch),math.cos(yaw)*math.cos(pitch))))
        f.render(dest/(label+"-study.png"),point(eye),point(aim),lens=22,width=1280)

main()
