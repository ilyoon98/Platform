from PIL import Image,ImageDraw,ImageChops
from pathlib import Path
names=['idle','walk','attack','hit','pin','resist','defeat']
def paint(im,z):
 im=im.convert('RGBA'); b=Image.new('RGB',im.size,'#625966'); b.paste(im,mask=im.getchannel('A'));return b.resize((b.width*z,b.height*z),0)
ref=Image.open('../idle-32.png').convert('RGBA')
assert ref.tobytes()==Image.open('frames/idle/0.png').convert('RGBA').tobytes()
sheets=[]
for k in range(8):
 b=Image.new('RGB',(800,380),'#302c33');d=ImageDraw.Draw(b)
 for n,s in enumerate(['reference']+names):
  im=ref if not n else Image.open(f'frames/{s}/{k}.png')
  a=paint(im,4 if n<5 else 2);x,y=(8+n*160,32) if n<5 else (4+(n-5)*265,205)
  b.paste(a,(x,y));d.text((x,y-18),s.upper(),fill='#ffe1bf')
 sheets.append(b)
for s in names:
 ims=[Image.open(f'frames/{s}/{k}.png') for k in range(8)]
 for im in ims:
  assert im.getbbox() and im.getbbox()[3]<im.height or s in ('attack','hit')
 imgs=[paint(im,4) for im in ims]
 imgs[0].save(s+'.gif',save_all=True,append_images=imgs[1:],duration=[140,90,150,90,90,90,140,90] if s=='defeat' else 110,loop=0,disposal=2)
sheets[0].save('overview.gif',save_all=True,append_images=sheets[1:],duration=110,loop=0)
sheets[4].save('reference-check.png')
for k,f in [(0,'open'),(2,'contact')]:paint(Image.open(f'frames/defeat/{k}.png'),4).save(f+'.png')
