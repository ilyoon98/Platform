from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
from math import sin,cos,pi
root=Path(__file__).parent
ink='#331d30'; dark='#632e39'; fur='#a04b3c'; rust='#ce6946'; gold='#e4a35d'; ivory='#ffe7b5'
def draw(state,i):
    duo=state in ('pin','resist','defeat')
    im=Image.new('RGBA',(80,48) if duo else (32,32))
    d=ImageDraw.Draw(im)
    x,y=(23,10) if duo else (0,0)
    def poly(c,*pts,edge=True):
        d.polygon([(x+a,y+b) for a,b in pts],fill=c,outline=ink if edge else None)
    def box(c,a,b,e,f):d.rectangle((x+a,y+b,x+e,y+f),fill=c)
    phase=2*pi*i/8
    bite=[0,1,3,4,4,2,1,3,4,4,2,0][i%12] if state=='defeat' else 0
    push=[0,0,1,2,3,3,2,1][i%8] if state=='resist' else 0
    if duo:
        x,y=5,18
        up=state=='defeat'
        flinch=int(up and bite>=3)
        # Curled ivory tail behind the two boots
        poly('#ebcba8',(0,11),(4,9),(10,11),(21,10),(25,12),(19,15),(7,14),(2,13))
        poly('#53505a',(5,16),(22,15),(32,12),(38,16),(34,21),(10,21),(5,20))
        poly('#9a6041',(3,15),(10,16),(11,21),(3,21),(1,19))
        poly('#344e51',(25,15),(35,12),(46,12-flinch),(51,14),(52,18),(43,21),(26,21))
        poly('#eacdaa',(33,15),(39,12-flinch),(44,12-flinch),(46,14),(38,17),edge=False)
        poly('#aa5c39',(25,16),(30,16),(34,20),(31,22),(25,21))
        box(gold,27,17,29,18)
        poly('#ab4738',(45,12),(51,10),(55,13),(52,16),(46,15))
        x+=flinch;y-=push//2
        faceY=0 if up else 2
        y+=faceY
        poly('#edcba8',(48,10),(48,4),(53,6),(58,3),(62,5),(67,3),(66,11),(68,14),(65,18),(58,19),(51,16))
        poly('#ffead0',(47,11),(49,7),(53,8),(55,5),(60,5),(62,7),(58,9),(59,11),(54,10),(52,13),(50,12),edge=False)
        box('#bc897b',50,6,51,7)
        if up:
            d.line([(x+54,y+12),(x+57,y+13-flinch),(x+55,y+14)],fill=ink)
            box(ink,52,15,53+flinch,15+flinch)
        else:
            box(ink,54,13,56,13)
        x,y=5,18
        if push:
            poly('#496161',(47,17),(44,17),(40,10-push),(42,8-push),(48,13))
            box(ivory,39,6-push,42,9-push)
        else:
            poly('#486368',(49,16),(51,19),(46,21),(40,21),(40,18))
            box(ivory,37,19,40,20)
        x,y=(16,5) if up else (19-push,4)
    swing=[0,-1,-2,-1,2,3,1,0][i%8] if state=='attack' else 0
    recoil=[0,-1,-3,-3,-2,-1,0,0][i%8] if state=='hit' else 0
    x+=min(swing,1)+recoil;y+=recoil//2
    bob=round(sin(phase)) if state in ('idle','walk','pin') else 0
    y+=bob
    poly(fur,(2,19),(0,15),(1,14),(3,17),(6,17),(9,15),(9,19),(5,21))
    def leg(a,far,front):
        s=round(2*sin(phase+(pi if far^front else 0))) if state=='walk' else 0
        lift=int(state=='walk' and cos(phase+(pi if far^front else 0))>0)
        reach=(max(0,swing)*2 if state=='attack' else -recoil) if front and not far else 0
        end=min(30,a+s+reach); h=27-bob-lift-(min(4,reach) if reach else 0)
        poly(dark if far else fur,(a-2,19),(a+2,19),(a+1,22),(end+1,h-2),(end+2,h-1),(end+2,h),(end-2,h),(end-3,h-2),(a-2,23))
        box(ivory,end,h-1,end+1,h-1)
    leg(10,True,False);leg(21,True,True)
    poly(fur,(4,20),(7,16),(9,14),(8,12),(12,14),(13,10),(17,13),(20,11),(23,15),(22,20),(19,23),(11,22),(7,24),(5,23))
    poly(rust,(8,17),(10,15),(11,17),(15,14),(18,15),(21,14),(19,18),(14,17),(11,19),edge=False)
    leg(6,False,False);leg(19,False,True)
    # Head, jaw and neck use independent pixel offsets.
    y+=(3+bite if state=='defeat' else -push if push else -1 if recoil else 0)
    x+=1 if state=='defeat' else 0
    poly(gold,(15,14),(20,11),(24,12),(25,17),(22,22),(19,20),(19,17))
    poly(rust,(18,13),(18,9),(22,10),(26,9),(28,12),(30,13),(30,15),(26,16),(22,15),(20,17))
    poly(fur,(25,10),(23,7),(21,4),(17,3),(15,4),(14,7),(13,6),(13,3),(16,1),(21,1),(25,3),(27,6),(27,10))
    box(rust,17,2,20,2)
    box(ink,25,10,28,12)
    box('#ffbd36',26,11,27,11 if recoil else 12)
    gape=4-bite if state=='defeat' else 1 if swing>0 else 0
    poly(dark,(22,15),(25,15),(29,15),(28,16+gape),(24,17+gape),(22,17))
    poly(gold,(22,16),(24,16+gape),(28,15+gape),(29,15+gape),(28,17+gape),(24,18+gape),(22,17))
    if gape>=2: box(ivory,27,15,27,16)
    box(dark,29,13,30,14)
    return im
states=['idle','walk','attack','hit','pin','resist','defeat']
labels=['IDLE','WALK','ATTACK','HIT','PIN','RESIST','DEFEAT']
def bg(im,scale):
    back=Image.new('RGB',im.size,'#635967')
    back.paste(im,mask=im.getchannel('A'))
    return back.resize((im.width*scale,im.height*scale),Image.Resampling.NEAREST)
for s in states:
    n=12 if s=='defeat' else 8
    frames=[draw(s,i) for i in range(n)]
    views=[bg(f,5) for f in frames]
    views[0].save(root/(s+'.gif'),save_all=True,append_images=views[1:],loop=0,duration=[120,80,80,100,120,90,90,80,90,150,100,110] if n==12 else 110,disposal=2)
    # Native transparent frames for later import.
    for i,f in enumerate(frames):
        dest=root/'frames'/s
        dest.mkdir(exist_ok=True,parents=True)
        f.save(dest/f'{i:02}.png')
gallery=[]
for i in range(24):
    canvas=Image.new('RGB',(640,330),'#312b38')
    for k,s in enumerate(states):
        f=bg(draw(s,i%(12 if k==6 else 8)),3 if k<4 else 2)
        l,t=(k*160+32,22) if k<4 else ((k-4)*212+26,194)
        canvas.paste(f,(l,t))
        ImageDraw.Draw(canvas).text((l,t-16),labels[k],fill='#ffe1b0')
    gallery.append(canvas)
gallery[0].save(root/'overview.gif',save_all=True,append_images=gallery[1:],loop=0,duration=100)
for p in root.glob('*.gif'):
    with Image.open(p) as f:
        for i in range(f.n_frames): f.seek(i); f.load()
        print(p.name,f.n_frames)
