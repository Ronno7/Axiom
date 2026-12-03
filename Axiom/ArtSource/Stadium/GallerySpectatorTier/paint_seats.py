"""Paint four opaque seat banks for the stadium gallery. Each helmet is about half a metre across."""
from pathlib import Path
from random import Random
from PIL import Image, ImageDraw

W,H=1024,256
ROOT=Path(__file__).resolve().parents[4]
STAGE=ROOT/"Axiom/Temp/ArtExport/Stadium/GallerySpectatorTier"
STAGE.mkdir(parents=True,exist_ok=True)

def bank(variant):
    rng=Random(4270+variant*319)
    image=Image.new("RGB",(W,H))
    d=ImageDraw.Draw(image)
    aisle=(.30,.66,.47,.76)[variant]*W
    for y in range(H):
        t=y/H
        d.line((0,y,W,y),fill=(int(20-9*t),int(36-17*t),int(44-21*t)))
    # The top of the gallery is a deep soffit, divided into structural bays.
    d.rectangle((0,0,W,17),fill=(15,27,33))
    d.polygon([(0,15),(W,15),(W,20),(0,21)],fill=(44,66,76))
    for bay in range(6):
        x=bay*171+8
        d.rectangle((x,18,x+99,21),fill=(63,100,111))
    for row in range(5):
        foot=54+row*42
        d.rectangle((4,foot-12,W-5,foot+4),fill=(30+row,47+row,55+row))
        d.line((4,foot+2,W-4,foot+2),fill=(52,72,80),width=2)
        stairs=round(aisle+(row-2)*5)
        d.polygon([(stairs-20,foot-29),(stairs+20,foot-29),(stairs+23,foot+6),(stairs-23,foot+6)],fill=(19,34,41))
        d.line((stairs-19,foot+1,stairs+19,foot+1),fill=(50,74,83),width=2)
        for sx in (stairs-19,stairs+19):
            d.rectangle((sx-2,foot-1,sx+2,foot+2),fill=(125,170,177))
        for seat in range(40):
            x=17+seat*25+(row%2)*7+rng.randint(-2,2)
            if abs(x-stairs)<28 or x>W-11 or rng.random()<.15:continue
            # Helmets, shoulder plates and collars face the track. The height varies with posture.
            lean=rng.choice((-2,-1,0,0,0,1,2))
            top=foot-rng.randint(22,30)
            head=x+lean
            tone=rng.randint(37,68)
            jacket=(tone-8,tone+8,tone+15)
            d.polygon([(x-10,foot),(x-9,foot-9),(x-5,top+11),(x+6,top+11),(x+10,foot-9),(x+10,foot)],fill=jacket)
            d.polygon([(x-8,foot-9),(x-5,top+12),(x,top+16),(x-3,foot-3)],fill=(tone+4,tone+16,tone+20))
            d.polygon([(x+2,top+16),(x+7,top+12),(x+9,foot-8),(x+4,foot-2)],fill=(22,37,45))
            d.polygon([(head-5,top+3),(head-3,top),(head+3,top),(head+5,top+3),(head+4,top+9),
                       (head+1,top+12),(head-3,top+10)],fill=(tone+7,tone+19,tone+25))
            d.polygon([(head-4,top+4),(head+5,top+4),(head+3,top+8),(head-2,top+9)],fill=(19,30,37))
            glint=rng.randrange(10)
            line=(144,181,186) if glint==0 else ((91,135,145) if glint<5 else (64,93,102))
            d.line((head-4,top+4,head+2,top+4),fill=line,width=2)
            if glint<7:
                d.line([(x-6,top+14),(x-3,top+17),(x-2,foot-5)],fill=line,width=2)
            if glint in (1,5):
                d.line([(x+5,top+14),(x+7,top+17),(x+6,foot-6)],fill=(64,111,124),width=2)
        # A continuous balustrade holds each row together once the people shrink below one pixel.
        d.rectangle((2,foot+3,W-3,foot+8),fill=(24,40,48))
        d.line((2,foot+3,W-3,foot+3),fill=(65,86,94),width=2)
    d.rectangle((0,H-12,W,H),fill=(21,34,43))
    for x in (38,W-63):
        d.rectangle((x,H-14,x+22,H-11),fill=(131,166,173))
    return image

atlas=Image.new("RGB",(W*2,H*2))
for i in range(4):
    atlas.paste(bank(i),((i%2)*W,(i//2)*H))
atlas.save(STAGE/"GallerySpectators.png")
