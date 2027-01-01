import numpy as np,sys,base64,json,io
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
from scipy.ndimage import map_coordinates
folder=Path(sys.argv[1]); data=[]
for path in sorted((folder/'data').glob('op*.json')):
 w=json.loads(path.read_text());n=w['n'];N=960;s=n+1
 grid=np.mgrid[n:0:complex(N),0:n:complex(N)]
 def load(k,t=1):return map_coordinates(np.array(w[k],float).reshape(s,s),grid,order=t)
 h=load('h',3)/100
 dy,dx=np.gradient(h*N/w['size'])
 relief=.9+np.clip((dy-dx)*1.1,-.45,.45)
 water=load('water')>.5
 base=bytes.fromhex(['778858','9D733F','BDC9CB','D4AC76','A0654A','828678','5F967F','9DA163','838885'][w['biome']])
 for mode in ['biome','height']:
  if mode=='biome':
   factor=.8+load('cover')*.0019+np.random.default_rng(9).normal(0,.042,h.shape)
   rgb=np.array(list(base))*factor[:,:,None]
  else:
   a=np.clip(h/h.max(),0,1)
   rgb=np.stack([np.interp(a,[0,.27,.59,1],v) for v in ([44,116,180,246],[82,140,145,235],[79,109,92,214])],2)
  rgb*=relief[:,:,None];rgb[(h%4)<.22]*=.78;rgb[water]=[31,80,97]
  im=Image.fromarray(rgb.clip(0,255).astype('uint8'))
  buf=io.BytesIO();im.save(buf,format='JPEG',quality=81)
  w[mode+'Image']='data:image/jpeg;base64,'+base64.b64encode(buf.getvalue()).decode()
  if mode=='biome':picture=im
 w['segments']=[]
 def point(i):return [round(i%s/n*N,2),round((n-i//s)/n*N,2)]
 draw=ImageDraw.Draw(picture)
 for i,k in enumerate(w['road']):
  if not k:continue
  for j in [i+1,i+s]:
   if j>=len(w['road'])or not w['road'][j]:continue
   a,b=point(i),point(j);kind=min(k,w['road'][j])
   w['segments'].append([*a,*b,kind]);draw.line((*a,*b),['','#dbb479','#f3dbb1','#ffbf50'][kind],width=kind+1)
 for i,k,t in w['buildings']:
  x,y=point(i);draw.rectangle((x-4,y-4,x+4,y+4),'#252724','#efdbb2')
 for key,c in [('spawn','#4dc7ff'),('exit','#79f1aa'),('goal','#ffbc4e')]:
  x,y=point(w[key]);draw.ellipse((x-13,y-13,x+13,y+13),'#161e22',c,width=4);draw.ellipse((x-4,y-4,x+4,y+4),c)
 picture.save(folder/(w['seed']+'.jpg'),quality=90)
 for k in ['water','cover','road']:del w[k]
 data.append(w)
(folder/'Operasyonlar.html').write_text(Path(__file__).with_name('atlas.html').read_text().replace('/*DATA*/',json.dumps(data,separators=(',',':'))))
