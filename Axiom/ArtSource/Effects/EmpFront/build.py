"""A radially expanding faceted crest, in unit-radius Unity space."""
import math
def crest():
    vertices=[];colors=[];triangles=[]
    def v(angle,level,reach,energy):
        radial=math.sqrt(max(0,1-level*level))*reach
        vertices.append((radial*math.sin(angle),level*reach,radial*math.cos(angle)))
        colors.append(energy)
        return len(vertices)-1
    def quads(a,b):
        for i in range(len(a)-1):
            triangles.extend(((a[i],a[i+1],b[i+1]),(a[i],b[i+1],b[i])))
    # The white edge marks the gameplay radius. The broad blue tail lies inside it.
    profile=[(-.10,.89,(0,.016,.026)),(-.044,.956,(0,.07,.11)),(-.016,.989,(.04,.28,.40)),
             (-.003,1,(.85,1,1)),(.009,1,(.88,1,1)),(.023,.987,(.02,.30,.42)),(.08,.915,(0,.018,.03))]
    for i in range(48):
        rows=[]
        for j in (i,i+1):
            a=math.tau*j/48
            tooth=(0,.018,0,-.012)[j%4]
            rows.append([v(a,y+tooth,r,c) for y,r,c in profile])
        quads(*rows)
    # Tall broken facets give a vertical scale cue at the crest without covering the target line.
    for i in range(12):
        for hand in (-1,1):
            a=math.tau*i/12+(0 if hand>0 else math.pi/12)
            starts=(i%3)*.035
            run=[(0,.047,.974,(0,.03,.048)),(.025,.12,.973,(.015,.18,.27)),
                 (.063,.22+starts,.959,(.07,.45,.57)),(.081,.33+starts,.942,(.03,.25,.33)),(.087,.405+starts,.93,(0,.007,.014))]
            left=[v(a+t,hand*y,r,c) for t,y,r,c in run]
            right=[v(a+t+w,hand*y,r,c) for (t,y,r,c),w in zip(run,(.066,.048,.028,.012,.001))]
            quads(left,right)
            # A shorter trailing face separates from the crest with a visible interval of dark sky.
            tip=[v(a+t+.095,hand*y*.83,r-.065,c) for t,y,r,c in run[1:4]]
            edge=[v(a+t+.105,hand*y*.83,r-.065,c) for t,y,r,c in run[1:4]]
            quads(tip,edge)
    return vertices,colors,triangles

if __name__ == "__main__":
    import sys
    from pathlib import Path

    import bpy

    sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
    import form

    form.reset()
    vertices, lights, triangles = crest()
    mesh = bpy.data.meshes.new("Wave crest")
    mesh.from_pydata([form.point(p) for p in vertices], [], triangles)
    mesh.update()
    color = mesh.color_attributes.new(name="Light", type="FLOAT_COLOR", domain="POINT")
    for value, rgb in zip(color.data, lights):
        value.color = (*rgb, 1.0)
    obj = bpy.data.objects.new("Wave crest", mesh)
    bpy.context.collection.objects.link(obj)
    material = bpy.data.materials.new("EmpCrest")
    mesh.materials.append(material)
    form.export("Effects", "EmpFront", [obj])
