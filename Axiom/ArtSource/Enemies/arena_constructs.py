"""Two three-sided arena instruments. The 1.4-metre hit sphere is the local reference."""
from pathlib import Path
import math
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import program_forms as e
from program_forms import f

def radial(r,y,n=6,phase=0):
    return [(r*math.cos(i*math.tau/n+phase),y,r*math.sin(i*math.tau/n+phase)) for i in range(n)]

def stations(angle,rows,material):
    co,si=math.cos(angle),math.sin(angle)
    sections=[]
    for radius,y,width,height in rows:
        points=f.rect(0,0,width,height,min(width,height)*.22)
        sections.append([(co*radius-si*lateral,y+vertical,si*radius+co*lateral) for lateral,vertical in points])
    f.solid(material,sections)

def build(piece):
    e.reset()
    if piece=="ArenaLockBeacon":
        f.solid(f.LAMP,[radial(.024,-.85),radial(.67,-.16),radial(.70,.09),radial(.023,.82)])
        f.solid(f.BODY,[radial(.79,-.16),radial(.79,-.08)])
        for i in range(3):
            a=math.tau*i/3+.47
            stations(a,[(.32,.49,.30,.16),(.68,.46,.34,.25),(1.14,.01,.27,.19),(1.31,-.21,.19,.11)],f.BODY)
            stations(a,[(.89,.29,.14,.052),(1.13,.044,.15,.064),(1.32,-.172,.12,.058)],f.LAMP)
            stations(a,[(.77,-.22,.13,.07),(1.09,-.39,.095,.074)],f.LINE)
        f.solid(f.LINE,[radial(.38,.48),radial(.36,.53)])
    elif piece=="ArenaPatrolDrone":
        f.solid(f.BODY,[radial(.28,-.67),radial(.67,-.34),radial(.78,.06),radial(.62,.42),radial(.23,.67)])
        f.solid(e.BODY,[radial(.76,-.18),radial(.81,-.09),radial(.78,.18),radial(.64,.30)])
        f.solid(e.LINE,[radial(.51,-.42),radial(.54,-.38)])
        for i in range(3):
            a=math.tau*i/3+.30
            stations(a,[(.27,.45,.54,.24),(.66,.38,.77,.45),(1.08,-.02,.60,.45),(1.32,-.28,.36,.27)],f.BODY)
            stations(a,[(.48,.56,.28,.04),(.68,.56,.34,.05),(1.10,.16,.28,.06),(1.34,-.17,.19,.055)],e.BODY)
            stations(a,[(.70,.59,.12,.065),(1.12,.19,.119,.065),(1.35,-.145,.12,.060)],e.LINE)
            stations(a,[(1.30,-.25,.30,.20),(1.35,-.27,.26,.16)],f.VOID)
            stations(a,[(1.350,-.27,.18,.080),(1.365,-.27,.18,.08)],e.LINE)
        f.solid(e.LINE,[radial(.185,.65),radial(.145,.69)])
    else:raise ValueError(piece)
    f.export("Enemies",piece)
