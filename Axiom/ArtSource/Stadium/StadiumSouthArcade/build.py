from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f
from form import BODY,LINE,LAMP,VOID,PANE,box,polygon,hexagon,band,beam,rect
f.reset()
# Each face has a separate culling group. All coordinates use the existing wall pivot.
strokes=[((0,1),(1,1)),((1,1),(1,.5)),((1,.5),(1,0)),((0,0),(1,0)),((0,.5),(0,0)),((0,1),(0,.5)),((0,.5),(1,.5))]
digits={"0":"012345","1":"12","2":"01643","3":"01623","4":"5612","5":"05623","6":"056423","7":"012","8":"0123456","9":"012356"}
def number(text,x,y):
    for k,char in enumerate(text):
        left=x+10-k*12
        for seg in digits[char]:
            a,b=strokes[int(seg)]
            beam(LINE,(left-a[0]*7,y+a[1]*14,32.2),(left-b[0]*7,y+b[1]*14,32.2),1.1,.6)
for face in (5,6,7):
    f.group="Face "+str(face)
    centres=(248,125,-125,-248) if face==6 else (232,77,-77,-232)
    for i,x in enumerate(centres):
        outline=[(x-43,4),(x-43,81),(x-28,107),(x+28,107),(x+43,81),(x+43,4)]
        polygon(VOID,outline,30.15,30.45)
        for a,b in zip(outline,outline[1:]):
            beam(BODY,(*a,37.5),(*b,37.5),9,14)
            beam(LINE,(*a,44.8),(*b,44.8),1.25,.65)
        for s in (-1,1):
            box(BODY,x+s*43,13,41,12,22,25,2)
            box(LAMP,x+s*37,7,51,2,1.5,2)
        box(BODY,x,2.1,54,98,4.2,48,1.4)
        box(LINE,x,4.28,72,78,.13,.9)
        for s in (-1,1):box(LINE,x+s*38,4.28,58,.8,.13,27)
        box(LAMP,x,9,31.5,22,1,1)
        number(str((face-5)*4+i+1).zfill(2),x,66)
        for s in (-1,1):beam(BODY,(x+s*32,-38,31),(x+s*32,1,67),3.4,5)
    if face==6:
        for s in (-1,1):
            beam(BODY,(s*55,2,45),(s*49,150,36),8,12)
            beam(LINE,(s*54,46,49),(s*48,145,43),1.6,.8)
        box(BODY,0,55,35,92,9,10,3)
        box(LAMP,0,60,41,16,1,2)
        # Narrow luminous strips ascend from the gate well. Their total width tapers with height.
        for j in range(5):
            box(LAMP if j==0 else LINE,0,80+j*40,31.1,max(.9,5-j),36,1)
f.export("Stadium","StadiumSouthArcade")
