from pathlib import Path
from PIL import Image,ImageFont,ImageDraw
import numpy as np,math
from scipy.ndimage import gaussian_filter
dest=Path(__file__).resolve().parents[2]/'Assets/_Game/Vehicles/Resources/Drive'
rng=np.random.default_rng(913)
n=512
pal='495744 393e46 b79a71 cb592c cd9733 16191c 313537 272425 a2a9ab 202428 738588 f5efcb b6281b f19f28 181d21 c5ab72 101519 101519 15262a e1d9b9 8f9387 25362b 514437 0e1012 975835 4b5555 6c706b 254143 d4d6cb 0e1417 193637 323f39'.split()
maps=[Image.new(m,(n*4,n*8)) for m in ['RGB','RGB','RGBA','L','L','L']]
def rgb(s):return tuple(bytes.fromhex(s))
def font(sz):return ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',sz)
for j,color in enumerate(pal):
 y,x=np.indices((n,n));f=rng.normal(0,1,(n,n));h=gaussian_filter(f,2)*.05+f*.003
 if j in [5,7,9,22]:h+=.014*np.sin(.73*y)*np.sin(x*.93)
 if j==14:h+=.027*np.sign(np.sin(.43*x+.43*y))*np.cos(y*.76)
 dirt=gaussian_filter(f,13)*1.6
 if j<5 or j in [20,21,24]:
  scratches=Image.new('L',(n,n));d=ImageDraw.Draw(scratches)
  for _ in range(29):
   u,v=rng.integers(n,size=2);d.line([u,v,u+rng.integers(10,90),v+rng.integers(-12,12)],fill=int(rng.integers(10,75)))
  h-=np.array(scratches)/1800
  dirt+=np.array(scratches)/350
 a=np.clip(np.array(rgb(color))*(1+(h*5+dirt)[:,:,None]),0,255).astype('uint8')
 im=Image.fromarray(a);d=ImageDraw.Draw(im)
 text=lambda x,y,s,z,c='e8e2ca':d.text((x,y),s,font=font(z),fill=rgb(c),anchor='mm')
 if j in (16,17):
  for r,c in [(248,'727d78'),(240,'121918'),(224,'303431'),(221,'121716')]:d.ellipse((256-r,256-r,256+r,256+r),fill=rgb(c))
  for k in range(51):
   angle=math.radians(135+k*5.4);q=lambda r:(256+r*math.cos(angle),256+r*math.sin(angle))
   d.line([q(213),q(185 if k%5==0 else 201)],fill=rgb('ec6939' if k>39 else 'c6dbce'),width=6 if k%5==0 else 3)
   if k%5==0:text(*q(154),str(k*(4 if j==16 else 1) if j==16 else k//5),26)
  text(256,333,'km/h' if j==16 else 'rpm x1000',22)
  text(256,368,'K  /  07',16,'d4a45c')
 if j==18:
  for k in range(0,512,32):d.line((0,k,512,k),fill='#253b3b');d.line((k,0,k,512),fill='#253b3b')
  for k in range(10):d.line([(0,75*k),(165,25*k),(310,73*k),(420,k*38),(512,k*41)],fill='#506563',width=5)
  d.line([(46,512),(116,260),(305,218),(346,43),(492,0)],fill='#dbb469',width=13)
  d.polygon([(231,201),(278,274),(232,255),(195,274)],fill='white')
  text(130,49,'FIELD MAP',26);text(406,461,'100 M',24)
 if j==19:
  d.rectangle((9,12,503,500),outline='#252623',width=15);text(256,268,'KV  4829',94,'1e2322')
  d.rectangle((15,25,48,485),fill='#4f6f81')
 if j==20:
  d.polygon([(42,88),(471,88),(256,463)],fill='#181d1d')
  d.line([(92,123),(256,375),(422,123)],fill='#dfad59',width=25);text(256,188,'K',92)
 if j in (28,29,30,31):
  text(256,245,['RANGER','TITAN','NOMAD','TRAIL'][j-28],82,'171f1a' if j==28 else 'dbd5b4')
  text(256,347,'A  W  D    /    0 7',33,'b08138')
 met= .56 if j<5 else .87 if j in (8,20,25,26) else .07
 gloss=[.46,.65,.48,.5,.56,.18,.28,.32,.83,.21,.92,.65,.65,.63,.64,.69][j] if j<16 else .42
 gy,gx=np.gradient(h);occ=np.clip(.93+h*1.6,0,1);smooth=np.clip(gloss+dirt*.5,.08,1)
 norm=np.dstack([.5-gx*1.9,.5-gy*1.9,np.ones_like(h)])
 mask=np.dstack([np.full_like(h,met),occ,np.zeros_like(h),smooth])
 for dst,v in zip(maps,[im,norm,mask,mask[:,:,0],smooth,occ]):
  if not isinstance(v,Image.Image):v=Image.fromarray(np.clip(v*255,0,255).astype('uint8'))
  dst.paste(v,(j%4*n,j//4*n))
for k,i in zip(['Finish','Detail','Packed','Metallic','Smoothness','AO'],maps):
 if k in ['Finish','Detail','Packed']:i.save(dest/(k+'.png'))
 else:i.save(Path(__file__).with_name(k+'.png'))
