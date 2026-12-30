"""Bake tileable surface colours, tangent XY, height and microsurface gloss (linear data)."""
import numpy as np, random,math
from scipy.ndimage import gaussian_filter as blur
from PIL import Image, ImageDraw
from pathlib import Path
root=Path(__file__).resolve().parents[2]/'Assets/_Game/LivingWorld/Resources/Living'
rng=np.random.default_rng(727)
random.seed(321)
R=random.uniform
def atlas(name,palette,n,cols,gloss):
 out=Image.new('RGBA',(n*cols,n*4))
 masks=out.copy()
 Y,X=np.indices((n,n))
 for i,h in enumerate(palette.split()):
  def noise(scale):
   v=blur(rng.normal(size=(n,n)),scale,mode='wrap')
   return v/v.std()
  a,b,c,d=noise(n/23),noise(n/100),noise(1.4),noise(0)
  base=np.array(list(bytes.fromhex(h)))
  ht=.48+.086*a+.073*b+.055*c+.04*d
  alpha=Image.new('L',(n,n),255)
  def stone(x,y):
   return np.minimum(x%1,1-x%1)+np.minimum(y%1,1-y%1)*0
  if name=='Land':
   if i in (0,1,3,7,8,9,10):
    ht-=.29*np.exp(-abs(a+.25*b+.06*c)*22)
   if i==8:ht+=.15*np.tanh(c)
   if i in (5,6):ht=.32+.045*a+.02*b+.015*c+.012*d
   if i in (2,11,12):
    lines=Image.new('L',(n,n),0);dr=ImageDraw.Draw(lines)
    for j in range(6500 if i==2 else 1600):
     x,y=R(0,n),R(0,n);p=R(0,6.28);s=R(4,16);u,v=s*math.cos(p),s*math.sin(p);q=.08 if i==2 else .32
     dr.polygon([(x,y),(x+u*.5-v*q,y+v*.5+u*q),(x+u,y+v),(x+u*.5+v*q,y+v*.5-u*q)],fill=random.randint(58,250))
    ht+=np.asarray(lines)/1100
   if i==13:ht+=.12*np.sin(X/n*math.tau*9+a*.25)
  else:
   if i in (0,16,17,18,19,25):
    ht+=.095*np.sin(X*.39+a+b*.65+Y*.03)+.045*np.sin(X*.9+a*4)
   if i in (20,21,22,23):
    row=Y*12/n;col=X*(8 if i==20 else 6)/n+np.floor(row)*.5
    ht-=.29*np.exp(-np.minimum(stone(col,row),stone(row,col))*34)
    if i==20:ht+=.065*np.cos(col*math.tau)
   if i in range(1,10) or i in [14,15]:
    alpha=Image.new('L',(n,n),0);dr=ImageDraw.Draw(alpha)
    if i<8:
     for j in range(22):
      angle=math.tau*j/22;s=R(64,118)
      u,v=math.cos(angle),math.sin(angle)
      dr.line((128,128,128+s*u,128+s*v),255,width=2)
      for k in range(24):
       t=R(0,s);r=R(-19,19)
       x=128+t*u-v*r;y=128+t*v+u*r
       rad=R(4,12) if i!=6 else R(3,7)
       dr.ellipse((x-rad*.75,y-rad,x+rad*.75,y+rad),255)
       ht[int(max(0,y-rad)):int(y+rad),int(max(0,x-rad)):int(x+rad)]+=R(-.055,.055)
    elif i<=9:
     for j in range(85):
      x=R(16,240);y=R(12,214)
      dr.polygon([(x-4,255),(x+3,255),(x+R(-42,42),y)],255)
    else:
     dr.line((128,256,128,56),255,width=7)
     for j in range(43):
      y=R(42,210);w=(y*.37 if i==15 else 68)*R(.55,1.2)
      dr.ellipse((128-w,y-32,128+w,y+13),255)
  gy,gx=[(np.roll(ht,-1,k)-np.roll(ht,1,k))*.85 for k in [0,1]]
  color=base*(.65+.71*ht[:,:,None])
  if name=='Land' and i==12:color[:,:,1]+=a*12
  rgba=np.dstack([color,np.asarray(alpha)])
  packed=np.stack([.5-gx,.5+gy,ht,gloss[i]+(ht-.5)*.16],axis=2)*255
  xy=(i%cols*n,i//cols*n)
  for im,val in [(out,rgba),(masks,packed)]:
   im.paste(Image.fromarray(np.clip(val,0,255).astype('uint8')),xy)
 out.save(root/(name+'.png'))
 masks.save(root/(name+'Data.png'))
atlas('Land','554332 99734e 78824b 493d32 d6b17d dfe5ed 91baca 807971 988e7b 494748 979388 5a5031 a85725 b59a4a 747752 586345',512,4,[.34,.16,.19,.61,.12,.31,.88,.19,.19,.26,.22,.18,.26,.22,.21,.22])
atlas('Folio','514233 d9982c af551e cbb335 923e16 66783b 344f38 869541 83904a b19446 f3c168 d9b665 a64f32 566438 b88530 364a33 805137 52382c af8253 73543d a64831 9d5640 807365 626969 d4c2a1 47716a 323c40 91a6a3 e9d6ab e5a451 85432e 292622',256,8,[.14]*16+[.23,.2,.21,.23,.3,.23,.19,.22,.16,.26,.53,.86,.19,.35,.32,.2])
