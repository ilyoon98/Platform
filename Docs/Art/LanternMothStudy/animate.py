from pathlib import Path
from PIL import Image,ImageDraw
import math
D=Path(__file__).parent
src=Image.open(D/'idle-32.png').convert('RGBA')
strip=Image.open(D/'courier-poses.png').convert('RGBA')
heroes=[]
for i in range(3):
 cell=strip.crop((strip.width*i//3,0,strip.width*(i+1)//3,strip.height))
 cell=cell.crop(cell.getbbox()); heroes.append(cell.resize((round(cell.width*.094),round(cell.height*.094)),Image.Resampling.LANCZOS))
def moth(i,mode):
 frame=Image.new('RGBA',(32,32)); body=Image.new('RGBA',(32,32))
 wings=Image.new('RGBA',(32,32))
 strength=[0,2,4,2,0,-2,-3,-2][i%8]
 if mode=='attack': strength=[0,-1,-2,-2,4,3,2,0][i]
 if mode=='hurt': strength=[0,5,5,3,1,-1,-1,0][i]
 for y in range(32):
  for x in range(32):
   c=src.getpixel((x,y))
   if not c[3]:continue
   left=x<=7 or (y<=10 and x<14) or (x<12 and y<14 and c[:3]==(117,132,101))
   wing=y<=18 and (left or x>=max(15,31-y))
   if wing:wings.putpixel((x,y),c)
   else:body.putpixel((x,y),c)
 # Pivot wing sweep at the thorax; inverse mapping keeps each wing continuous.
 k=1-strength*.105
 wings=wings.transform((32,32),Image.Transform.AFFINE,(1,0,0,0,1/k,17-17/k),Image.Resampling.NEAREST)
 power=([0,1,2,3,4,3,1,0][i] if mode=='attack' else [0,0,1,2,2,1,0,0][i])
 glow=ImageDraw.Draw(frame)
 for r,a in [(6+power,24+power*6),(4+power,50+power*8)]:
  glow.ellipse((15-r,23-r,15+r,23+r),fill=(255,172,53,a))
 frame.alpha_composite(wings);frame.alpha_composite(body)
 ink=ImageDraw.Draw(frame)
 ink.line((14,22,16+power//2,22),fill=(255,226+power*6,151+power*18),width=1+power//2)
 if mode=='hurt' and i in (1,2):
  al=frame.getchannel('A');frame=Image.blend(frame,Image.new('RGBA',frame.size,(255,235,211,255)),.54);frame.putalpha(al)
 dx=([0,2,2,1,0,-1,0,0][i] if mode=='hurt' else 0)
 dy=([0,-1,-2,-1,0,1,1,0][i] if mode=='move' else 0)
 out=Image.new('RGBA',(32,32));out.alpha_composite(frame,(dx,dy));return out
def hit(i):
 im=Image.new('RGBA',(32,32));d=ImageDraw.Draw(im);r=2+i*1.6
 for n in range(6):
  a=n*math.pi/3+.22
  def p(v):return (round(16+v*math.cos(a)),round(16+v*math.sin(a)))
  d.line([p(r*.65+i*.28),p(r)],fill=(255,213-i*9,113,255-25*i),width=2 if i<4 else 1)
 if i<3:d.ellipse((13+i,13+i,19-i,19-i),fill='#fff5c4')
 return im
def scene(i,name):
 n=16;t=i/(n-1); phase=math.sin(2*math.pi*i/n)
 im=Image.new('RGBA',(144,82));idx=['capture','resist','defeat'].index(name)
 h=heroes[idx];x=28 if idx<2 else 32;y=77-h.height
 if idx==1:x+=round(3*phase)
 im.alpha_composite(h,(x,y))
 mx=round(100-17*min(1,t*2)) if idx==0 else round(84+2*phase)
 my=round(3+6*min(1,t*2)) if idx==0 else round(8+2*phase)
 sp=moth(i%8,'move');end=(mx+15,my+23)
 target=(x+round(h.width*(.78 if idx==0 else .74)),y+round(h.height*(.37 if idx==0 else .42)))
 d=ImageDraw.Draw(im)
 if idx<2:
  reach=min(1,t*2.6) if idx==0 else 1
  tip=tuple(round(a+(b-a)*reach) for a,b in zip(end,target))
  d.line([end,((end[0]+tip[0])//2,(end[1]+tip[1])//2+round(2+2*phase)),tip],fill='#efb957',width=1)
 else:
  for j in range(5):
   v=(i+j*3)%16/16
   xx=round(mx+15-24*v+j*2); yy=round(my+22+v*33)
   d.rectangle((xx,yy,xx+1,yy+1),fill=(255,206,100,round(220*(1-v))))
 im.alpha_composite(sp,(mx,my));return im
clips={s:[moth(i,s) for i in range(8)] for s in ('idle','move','attack','hurt')}
clips['hit']=[hit(i) for i in range(8)]
for s in ('capture','resist','defeat'):clips[s]=[scene(i,s) for i in range(16)]
for s,frames in clips.items():
 w,h=frames[0].size;sheet=Image.new('RGBA',(w*len(frames),h))
 preview=[]
 for i,f in enumerate(frames):
  sheet.paste(f,(i*w,0));bg=Image.new('RGBA',(w,h),'#262334');bg.alpha_composite(f);scale=4 if w>32 else 8
  preview.append(bg.convert('RGB').resize((w*scale,h*scale),Image.Resampling.NEAREST))
 sheet.save(D/(s+'-strip.png'));preview[0].save(D/(s+'.gif'),save_all=True,append_images=preview[1:],duration={'attack':110,'hurt':65,'hit':65,'defeat':120}.get(s,95),loop=0)
 assert Image.open(D/(s+'.gif')).n_frames>1
