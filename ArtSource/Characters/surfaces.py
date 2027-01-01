from config import *
import numpy as np
from PIL import Image,ImageDraw
from scipy.ndimage import zoom,gaussian_filter
rng=np.random.default_rng(751)
def noise(h,w,p,q=None):
 q=q or p
 return zoom(rng.normal(size=(p,q)).astype('f'),(h/p,w/q),order=1)
def norm(h):
 dy,dx=np.gradient(h)
 n=np.dstack([-dx,dy,np.ones_like(h)])
 return n/np.linalg.norm(n,axis=2,keepdims=True)*127+128
def save(k,v):Image.fromarray(np.clip(v,0,255).astype('uint8')).save(T/(k+'.png'),compress_level=3)
for kind,n in [('Cloth',2048),('Kit',1024)]:
 w=n//8;h=n//4
 out=np.zeros((n,n,8),'f')
 y,x=np.mgrid[:h,:w].astype('f')
 for j,key in enumerate(SWATCH):
  a=noise(h,w,10,6);b=noise(h,w,32,16);f=noise(h,w,h,w)
  fine=np.cos(x*2.1)*np.sin(y*1.8)+.34*np.sin(x+y*1.63)
  crease=np.cos(y*.057+4*a+1.4*b)
  grain=f*4+3*b+4*a+fine*5;rel=.09*f+.115*fine+.11*b
  metal=0;gloss=65
  if 12<=j<=19:
   grain=f*3+2*b+2*a;rel=.04*f+.03*b;gloss=104
  elif key in ('steel','gold','trim','lens','ivory','eye','iris'):
   metal=220 if key in ('gold','steel')else 4;gloss=224 if key in ('lens','eye','iris')else 142
   grain=grain*.32;rel=rel*.16
   if key=='lens':grain+=np.exp(-((y/h-.35+x/w*.13)*12)**2)*55
  else:
   grain+=crease*2.1;rel+=.18*crease
   if key in ['boot','black','dark']:gloss=97;grain-=fine*4;rel+=.15*b
   if key in ['pack','strap','web','field']:
    hem=(np.minimum(x,w-1-x)<w*.049)&(np.minimum(x,w-1-x)>w*.029)&(y%(h/27)<h/43)
    grain+=hem*17;rel+=.32*hem
  if key in ('steel','boot','trim','pack','dark'):
   line=Image.new('L',(w,h));draw=ImageDraw.Draw(line)
   for _ in range(110):
    u=rng.uniform(0,w);v=rng.uniform(0,h)
    draw.line((u,v,u+rng.uniform(-7,8),v+rng.uniform(2,24)),int(rng.uniform(0,50)))
   scratch=np.array(line);grain+=scratch;rel-=scratch*.009
  dust=np.clip(.7*a+.4*b+.26*f-1.15,0,1) if j<10 else a*0
  grain+=dust*14
  out[j//8*h:(j//8+1)*h,j%8*w:(j%8+1)*w]=np.dstack((grain,rel,a*0+metal,gloss+b*5+dust*6,239+6*b+4*f,np.zeros_like(a),a,b))
  # pad texture cells by replicating the sampled border
 save(kind+'_Normal',norm(out[:,:,1]))
 save(kind+'_Mask',np.dstack((out[:,:,2],out[:,:,4],out[:,:,2]*0,out[:,:,3])))
 for idx,ch in [(2,'Metallic'),(3,'Smoothness'),(4,'AO')]:save(kind+'_'+ch,out[:,:,idx])
 for bi,theme in enumerate(BIOMES):
  c,b,l,t,leaf,straw=PAL[bi].split()
  colors=[c,b,t,c,'433a32','353b3d','4d493e','21282c','545b60','d6a058','1b424b','e1cba2']+SKINS+['974f42','3b2923','7d7465','c7b5a2','52442c','2e2723','d47c39',leaf,straw,'ab976f','15191a','303d49','753831']
  rgb=lambda v:np.array(list(bytes.fromhex(v)),dtype='f')
  pic=np.zeros((n,n,3),'f')
  for j,key in enumerate(SWATCH):
   s=out[j//8*h:(j//8+1)*h,j%8*w:(j%8+1)*w]
   tile=s[:,:,0,None]+rgb(colors[j])
   if key in ('cam','pack','leaf','straw'):
    scale=[11,8,17,13,19,10,12,9][bi]
    fields=noise(h,w,scale*2,scale)+.5*noise(h,w,scale*6,scale*3)
    if bi in (3,4):fields=np.repeat(np.repeat(fields[::6,::6],6,0),6,1)[:h,:w]
    mask=(fields>.47)[:,:,None];mask2=(fields<-.77)[:,:,None]
    tile+=mask*(rgb(b)-rgb(c))*.82+mask2*(rgb(l)-rgb(c))*.73
    if key in ['leaf','straw']:tile+=np.sin(y[:,:,None]*.3+x[:,:,None]*.5)*6
   pic[j//8*h:(j//8+1)*h,j%8*w:(j%8+1)*w]=tile
  save(kind+'_'+theme,pic)
y,x=np.mgrid[0:512,0:512]
save('Weave',norm(.115*np.sin(x*2.1)*np.cos(y*1.83)+.06*noise(512,512,512)))
# Cutout silhouettes on four vertical cards per biome: fern, torn hessian, nets and strips
for bi,name in enumerate(BIOMES):
 im=Image.new('RGBA',(512,512));d=ImageDraw.Draw(im)
 for j in range(4):
  c='#'+PAL[bi].split()[4+j%2]
  mid=j*128+64
  d.line((mid,0,mid,510),c,10)
  if bi in (0,5,6):
   for y in range(22,511,27 if bi!=5 else 44):
    for q in (-1,1):d.polygon([(mid,y),(mid+q*int(rng.uniform(28,59)),y+31),(mid+q*23,y+36),(mid,y+12)],c)
  else:
   for i in range(-3,4):
    x=mid+i*15;d.line((x,0,x+int(rng.integers(-9,9)),int(rng.integers(310,512))),c,[8,12,15,5,8,8,7,9][bi])
   for y in range(0,375,17 if bi==3 else 38):d.line((mid-53,y,mid+53,y+13),c,6)
 im.save(T/('Scrim_'+name+'.png'))
