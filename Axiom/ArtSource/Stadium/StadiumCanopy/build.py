"""Build a single skin of glass, batched city silhouettes and one storm sheet in metres."""
import math
from pathlib import Path
import random
import sys

import bpy
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Architecture"))
import form

form.reset()
TAU = math.tau
stage = form.ROOT / "Axiom/Temp/ArtExport/Stadium/StadiumCanopy"
stage.mkdir(parents=True, exist_ok=True)


class Surface:
    def __init__(self, name, material):
        self.name, self.material = name, material
        self.points, self.polys, self.uv = [], [], []

    def face(self, points, uv):
        first = len(self.points)
        self.points.extend(form.view(p) for p in points)
        self.polys.append(tuple(range(first, len(self.points))))
        self.uv.extend(uv)

    def finish(self):
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata(self.points, [], self.polys)
        layer = mesh.uv_layers.new(name="Surface").data
        for poly in mesh.polygons:
            for loop in poly.loop_indices:
                layer[loop].uv = self.uv[mesh.loops[loop].vertex_index]
        mesh.update()
        ob = bpy.data.objects.new(self.name, mesh)
        bpy.context.collection.objects.link(ob)
        mesh.materials.append(bpy.data.materials.get(self.material) or bpy.data.materials.new(self.material))
        return ob


def glazing():
    sheet = Surface("Glazing", "CanopyGlass")
    for i in range(12):
        a = i*TAU/12
        def row(apothem, y):
            half = apothem*math.tan(TAU/24)
            return [(math.sin(a)*apothem+math.cos(a)*k, y, math.cos(a)*apothem-math.sin(a)*k) for k in (-half,half)]
        for r0,y0,r1,y1,run in ((1182,605,140,965,1.0),(1167,500,1167,600,0.0)):
            u0=r0*math.tan(TAU/24)/104
            u1=r1*math.tan(TAU/24)/104
            end=math.hypot(y1-y0,r1-r0)/188 if run else .52
            sheet.face(row(r0,y0)+list(reversed(row(r1,y1))),[(-u0,.03),(u0,.03),(u1,end+.03),(-u1,end+.03)])
    return sheet.finish()


def city():
    sectors = {}
    rng = random.Random(12097)
    def tower(x,z,w,d,h,turn,kind,spire=False):
        # A whole tower, including its windows, shares a culling bound with its neighbours.
        if spire:
            name = "City skyline Spire"
        else:
            ring = "near" if math.hypot(x,z) < 4000 else "far"
            octant = int((math.atan2(x,z)/TAU*8 + .5) % 8)
            bearing = ("N","NE","E","SE","S","SW","W","NW")[octant]
            name = f"City skyline {ring} {bearing}"
        if name not in sectors:
            sectors[name] = Surface(name, "CityFacade")
        surface = sectors[name]
        def face(points,tone):
            surface.face(points,[(tone,0)]*len(points))
        ca,sa=math.cos(turn),math.sin(turn)
        bevel=.16 if kind!=2 else .30
        foot=[(-.5+bevel,-.5),(.5-bevel,-.5),(.5,-.5+bevel),(.5,.5-bevel),
              (.5-bevel,.5),(-.5+bevel,.5),(-.5,.5-bevel),(-.5,-.5+bevel)]
        def vertex(q,scale,y,dx=0,dz=0):
            u=q[0]*w*scale+dx
            v=q[1]*d*scale+dz
            return x+ca*u-sa*v,y,z+sa*u+ca*v
        profiles=[[(0,1),(.71,1),(.73,.84),(.90,.84),(.92,.59),(1,.59)],
                  [(0,1),(.80,.79),(.92,.76),(1,.37)],
                  [(0,1),(.61,1),(.65,.7),(.88,.7),(.91,.49),(1,.49)]]
        profile=profiles[kind] if not spire else [(0,1),(.27,.90),(.30,.72),(.58,.56),(.63,.32),(.84,.25),(.89,.12),(1,.035)]
        shades=(.22,.32,.53,.46,.33,.25,.14,.18)
        if spire:
            # Pilots see a slice of the southwest shaft through the glass, below its crown.
            shades=(.34,.32,.53,.46,.33,.25,.48,.29)
        for (lo,sl),(hi,sh) in zip(profile,profile[1:]):
            for side,q in enumerate(foot):
                p=foot[(side+1)%8]
                pts=[vertex(q,sl,h*lo),vertex(p,sl,h*lo),vertex(p,sh,h*hi),vertex(q,sh,h*hi)]
                # UV.x selects solid face tone or luminous fenestration. UV.y stays available for tools.
                face(pts,shades[side])
                if hi-lo<.05:continue
                def trim(t0,t1,y0,y1,tone):
                    points=[]
                    for t,y in ((t0,y0),(t1,y0),(t1,y1),(t0,y1)):
                        scale=sl+(sh-sl)*(y-lo)/(hi-lo)
                        s=(q[0]+(p[0]-q[0])*t,q[1]+(p[1]-q[1])*t)
                        points.append(vertex(s,scale+max(1.6/w,.004),h*y))
                    face(points,tone)
                if side%2==0:
                    if spire and side in (0,6):
                        trim(.13,.30,lo+.002,hi-.002,1.0)
                    elif spire or (side//2+kind)%3==0:
                        trim(.08,.14 if spire else .11,lo+.009,hi-.008,1.0 if spire else .83)
                    spacing=(118 if spire else 110+kind*33)/h
                    for k in range(1,math.floor((hi-lo)/spacing)+1):
                        y=lo+k*spacing
                        if y+.006>=hi:continue
                        trim(.15,.67 if (k+side)%3 else .91,y,y+(6 if not spire else 12)/h,.82 if k%4 else .93)
                elif spire and side in (1,7):
                    trim(.38,.71 if side==7 else .54,lo+.003,hi-.003,.96)
        last=profile[-1]
        face([vertex(q,last[1],h) for q in foot],.36)
    for count,rad,base,top in ((26,2850,1500,2500),(36,5350,3000,4200)):
        for j in range(count):
            deg=360*j/count+rng.uniform(-4,4)
            if 33 < deg < 55:continue
            a=math.radians(deg)
            # The north avenue leaves a sightline between the two first lots to the distant beam.
            bearing = math.radians(5.0 if rad < 4000 else -3.8) if j == 0 else a
            r=rad+rng.uniform(-420,520)
            width=rng.uniform(125,315)
            tower(math.sin(bearing)*r,math.cos(bearing)*r,width,width*rng.uniform(.60,1.18),rng.uniform(base,top),
                  a+rng.uniform(-.22,.25),j%3)
    tower(8000/math.sqrt(2),8000/math.sqrt(2),820,650,6100,math.radians(28),0,True)
    return [surface.finish() for surface in sectors.values()]


def deck():
    sky=Surface("Storm underside", "StormUnderside")
    radius=17000
    sky.face([(-radius,2600,-radius),(radius,2600,-radius),(radius,2600,radius),(-radius,2600,radius)],
             [(0,0),(1,0),(1,1),(0,1)])
    return sky.finish()


def cloud_map():
    """Periodic, packed cloud density and two underside highlights, sampled once per pixel."""
    size=1024
    yy,xx=np.mgrid[:size,:size]/size
    def noise(x,y,cells,seed):
        rng=np.random.default_rng(seed)
        values=rng.random((cells,cells))
        x,y=x*cells,y*cells
        ix,iy=np.floor(x).astype(int),np.floor(y).astype(int)
        fx,fy=x-ix,y-iy
        fx,fy=fx*fx*(3-2*fx),fy*fy*(3-2*fy)
        def v(dx,dy):
            return values[(iy+dy)%cells,(ix+dx)%cells]
        return (1-fy)*(v(0,0)*(1-fx)+v(1,0)*fx)+fy*(v(0,1)*(1-fx)+v(1,1)*fx)
    x=xx+.08*noise(xx,yy,5,94)+.022*noise(xx,yy,13,15)
    y=yy+.095*noise(xx,yy,4,32)+.018*noise(xx,yy,16,23)
    density=sum(weight*noise(x,y,cells,seed) for weight,cells,seed in
                ((.48,6,731),(.27,12,751),(.14,26,18),(.07,52,95),(.03,111,88),(.01,220,63)))
    density=np.clip((density-.20)/.59,0,1)
    slope=np.clip(.35+(np.roll(density,8,0)-np.roll(density,-5,1))*3.1,0,1)
    light=np.clip(.1+.95*slope*(.45+.55*density),0,1)
    arr=np.stack((density,light,noise(xx,yy,4,55),np.ones_like(xx)),axis=-1).astype('float32')
    img=bpy.data.images.new("Storm banks",width=size,height=size,alpha=False)
    img.colorspace_settings.name="Non-Color"
    img.pixels.foreach_set(arr.ravel())
    img.filepath_raw=str(stage/"StormBanks.png")
    img.file_format="PNG"
    img.save()

cloud_map()
form.export("Stadium","StadiumCanopy",[glazing(),*city(),deck()])
