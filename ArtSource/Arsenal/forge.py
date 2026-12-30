"""Arsenal / original stylized game prop. Blender 4.3.2
blender -b --factory-startup -t 2 -P forge.py -- build Eclipse
Requires Pillow, numpy and scipy in Blender's Python. No external image assets.
"""
import bpy, math, sys, os, random, json, time
from pathlib import Path
from math import sin,cos,pi,sqrt,hypot
from mathutils import Vector,Matrix
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import gaussian_filter,distance_transform_edt
SRC=Path(__file__).resolve().parent
sys.path.insert(0,str(SRC))
from design import *
argv=sys.argv[sys.argv.index('--')+1:]
ID=argv.pop(1)
iD=models.index(ID)
E=iD==0
def pick(*args):return args[iD]
D=SRC/ID
AS=SRC.parents[1]/'Assets'/'_Game'/'Arsenal'
T=AS/'Textures'/ID;P=D/'Previews'
for d in (T,P):d.mkdir(parents=True,exist_ok=True)
L=shrouds[iD]; tip=tips[iD]
S=bpy.context.scene
A=4096 if E else 2048
# Geometry in art space. Export axis -Y (forward), Z (up).
def xyz(v):
 x,y,z=v
 return (y*.01,(44-x)*.01,z*.01)
def choose(a,b,c):return [a,b,c][lod]
def dist(v,w):return math.dist(v,w)
def cross(a,b):return a[0]*b[1]-a[1]*b[0]
def sub(a,b):return (a[0]-b[0],a[1]-b[1])
def unit(v):
 l=math.hypot(*v)
 return v[0]/l,v[1]/l
def clip(poly,r):
 out=[]
 for i,p in enumerate(poly):
  q=poly[i-1];n=poly[(i+1)%len(poly)]
  a=unit(sub(q,p));b=unit(sub(n,p))
  k=min(r,dist(q,p)*.38,dist(n,p)*.38)
  out.extend([(p[0]+k*v[0],p[1]+k*v[1]) for v in (a,b)])
 return out
def inset(poly,r):
 out=[]
 for i,p in enumerate(poly):
  q=poly[i-1];n=poly[(i+1)%len(poly)]
  a=unit(sub(p,q));b=unit(sub(n,p))
  w=min(r,dist(q,p)*.32,dist(n,p)*.32)/max(.34,1+a[0]*b[0]+a[1]*b[1])
  out.append((p[0]-(a[1]+b[1])*w,p[1]+(a[0]+b[0])*w))
 return out
def face(coords,uv,key):
 # unique coordinates within a shell, never weld across articulated components
 ids=[]
 for v in coords:
  if partname=='Optic' and v[0]>51:
   v=(51+(v[0]-51)*pick(1.21,.72,1.04,.54,1.62,1.4),v[1],v[2])
  if partname=='Frame' and v[2]<-6.2 and v[0]<36.5:
   v=(v[0]+(v[2]+6.2)*pick(-.17,-.04,.13,.31,-.19,-.24),v[1],v[2])
  if v not in vs:vs[v]=len(verts);verts.append(xyz(v))
  ids.append(vs[v])
 faces.append(ids);uvs.append((key,uv))
def point(a,p,l):
 u,v=p
 return {'X':(l,u,v),'Y':(u,l,v),'Z':(u,v,l)}[a]
def part(name,pivot,parent='Frame'):
 global verts,faces,uvs,obj,partname
 verts=[];faces=[];uvs=[];partname=name
 mesh=bpy.data.meshes.new(name+'_LOD'+str(lod))
 obj=bpy.data.objects.new(mesh.name,mesh);coll.objects.link(obj)
 obj.parent=objects.get(parent,root)
 obj.location=Vector(xyz(pivot))-obj.parent.matrix_world.translation
 objects[name]=obj
 bpy.context.view_layer.update()
def end():
 m=obj.data
 m.from_pydata([Vector(v)-obj.matrix_world.translation for v in verts],[],faces)
 m.update()
 raw[(lod,partname)]=uvs
 if lod==0:
  for k,uv in uvs:
   if k not in patches:raise RuntimeError(k)
def patch(k,mat,w,h,detail='',poly=None,fac=1):
 if lod==0:patches[k]=(mat,max(w,.05),max(h,.05),detail,poly,fac)
 return k
def shell(k,mat,a,rings,label='',quality=1,roundside=False):
 global vs
 vs={}
 n=len(rings[0][1])
 verts3=[[point(a,p,t) for p in ps] for t,ps in rings]
 for j in ([] if k in ['eyeframe','wood'] else [0,-1]):
  ps=rings[j][1]
  xx,yy=zip(*ps);w=max(xx)-min(xx);h=max(yy)-min(yy)
  uv=[((x-min(xx))/w,(y-min(yy))/h) for x,y in ps]
  if a=='Y' and j==-1:uv=[(1-u,v) for u,v in uv]
  cap=patch((k,j),mat,w,h,label if (a=='Y' or j==-1 or label=='glass') else '',uv,quality)
  face(verts3[j][::-1] if j==0 else verts3[j],uv[::-1] if j==0 else uv,cap)
 # ribbons, arc lengths on largest cross section
 sec=max([ps for t,ps in rings],key=lambda ps:sum(dist(p,q) for p,q in zip(ps,ps[1:]+ps[:1])))
 cum=[0]
 for i in range(n):cum.append(cum[-1]+dist(sec[i],sec[(i+1)%n]))
 v=[0]
 for l,r in zip(verts3,verts3[1:]):v.append(v[-1]+sum(dist(i,j) for i,j in zip(l,r))/n)
 key=patch((k,'wall'),mat,cum[-1],v[-1],('dial' if label=='dial' else 'band' if label=='band' else 'wall'),None,quality)
 for j in range(len(rings)-1):
  for i in range(n):
   a0=cum[i]/cum[-1];a1=cum[i+1]/cum[-1];b0=v[j]/v[-1];b1=v[j+1]/v[-1]
   y=(i+1)%n
   face([verts3[j][i],verts3[j][y],verts3[j+1][y],verts3[j+1][i]],[(a0,b0),(a1,b0),(a1,b1),(a0,b1)],key)
def panel(k,mat,p,y0,y1,b=.1,axis='Y',label='',q=1,corner=0):
 if sum(cross(a,c) for a,c in zip(p,p[1:]+p[:1]))<0:p=p[::-1]
 if corner and lod<2:p=clip(p,corner)
 b=min(b,(y1-y0)*.35)
 if lod==2 or (lod==1 and b<.09):b=0
 if b:
  pp=inset(p,b)
  rings=[(y0,pp),(y0+b,p),(y1-b,p),(y1,pp)]
 else:rings=[(y0,p),(y1,p)]
 shell(k,mat,axis,rings,label,q)
def plate(k,mat,p,w,b=.1,**kw):panel(k,mat,p,-w,w,b,**kw)
def side(k,mat,p,y,h=.07,b=.04,**kw):
 for s in [-1,1]:
  start=y if s==1 else -y-h
  panel(k+str(s),mat,p,start,start+h,b,**kw)
def box(k,mat,x0,x1,w,z0,z1,b=.09,**kw):
 plate(k,mat,[(x0,z0),(x1,z0),(x1,z1),(x0,z1)],w,b,**kw)
def rect(x,x2,z,z2):return [(x,z),(x2,z),(x2,z2),(x,z2)]
def lathe(k,mat,profile,z=0,y=0,N=(24,14,8),axis='X',label='',q=1,phase=0):
 n=choose(*N) if type(N)==tuple else N
 if E and lod==2 and type(N)==tuple:n+=3
 vec=[(cos(2*pi*i/n+phase),sin(2*pi*i/n+phase)) for i in range(n)]
 shell(k,mat,axis,[(t,[(y+r*c,z+r*s) for c,s in vec]) for t,r in profile],label,q,True)
def cyl(k,m,a,b,r,z=0,y=0,bev=.05,N=(24,14,8),axis='X',**kw):
 d=min(bev,(b-a)*.34,r*.3) if lod==0 or (lod==1 and bev>.08) else 0
 lathe(k,m,[(a,r-d),(a+d,r),(b-d,r),(b,r-d)] if d else [(a,r),(b,r)],z,y,N,axis,**kw)
def pin(k,x,z,y,r=.34):
 if lod==2:return
 for s in (-1,1):
  def disk(suf,m,delta,r,n):
   a=y+delta if s==1 else -y-delta-.055
   cyl('pin'+k+str(s)+suf,m,a,a+.055,r,z,x,.021,n,'Y',q=.8)
  disk('a','black',-.014,r*1.32,(12,8,5))
  disk('b','edge',.033,r,(12,8,5))
  if not lod:disk('c','pit',.085,r*.58,6)
def ridges(k,mat,a,b,r,z=0,y=0,axis='X',num=32,width=.09,height=.07,low=False):
 if lod==2 or (lod==1 and not low):return
 for i in range(num if not lod else num//2):
  th=i*2*pi/(num if not lod else num//2)
  ps=[(y+u*cos(th)-v*sin(th),z+u*sin(th)+v*cos(th)) for u,v in [(r-.04,-width*1.2),(r+height,-width),(r+height,width),(r-.04,width*1.2)]]
  panel('rib'+k+str(i),mat,ps,a,b,0,axis,q=.5)
def build():
 part('Frame',(38,0,-2),None)
 flank()
 # Faceted upper housing with a continuous dark chassis behind the armour.
 plate('body','black',[(26,-1.65),(28,-3.1),(32,-3.1),(34,-4.4),(51,-4.4),(55,-2.3),(55,2.1),(53,3.2),(28,3.2),(26,1.8)],2.23,.26)
 plate('upper','sand',[(27.4,-1.5),(31,-1.5),(32.2,-2.8),(38,-2.8),(39.4,-1.55),(51.9,-1.55),(53.8,.35),(53.8,2.72),(29,2.72),(27.4,1.55)],2.48,.16,label='upper',q=1.65)
 plate('lower','slate',[(31,-2.9),(38.1,-2.9),(39.4,-1.7),(53.8,-1.7),(52.8,-6.7),(43,-6.7),(41.2,-4.85),(34.7,-4.85),(32.3,-5.6)],2.31,.18,label='lower',q=1.4)
 plate('well','black',[(42.65,-5.8),(53.2,-5.8),(53,-7.2),(42.6,-7.2)],2.55,.14)
 plate('guard','steel',[(35,-5),(36.4,-4.5),(37.3,-8.4),(42,-8.4),(43,-7.1),(43,-5.4),(44,-5.5),(43.7,-7.8),(42.3,-9.2),(36.5,-9.2)],.98,.10)
 box('tang','black',23.3,28,1.96,-1.92,2.27,.25)
 box('join','steel',25.1,26.35,2.31,-2.48,2.6,.21)
 box('rearline','orange',26.23,26.7,2.13,-2.06,2.36,.08)
 # asymmetric ports and recessed plating
 side('track','black',[(29,.03),(38.65,.03),(39.2,.59),(39.2,1.56),(30.1,1.56),(29,1.03)],2.46,.12,.05,corner=.17)
 side('slider','steel',rect(29.9,38.8,.33,1.23),2.57,.045,.02,corner=.23)
 side('line','pit',rect(30.4,38.5,.58,1),2.605,.05,.01,corner=.10)
 side('chev','orange',[(51.2,-1.58),(52,-1.58),(53.82,.31),(53.82,1.15)],2.46,.055,.025)
 side('selectorPad','black',[(33,-3.85),(34,-2.46),(37,-2.46),(37.48,-3.4),(36.9,-4.35),(33.6,-4.35)],2.3,.24,.06)
 if lod<2:
  side('magwell','black',[(43.7,-5.52),(51.85,-5.52),(52.43,-2.21),(44.75,-2.21),(43.7,-3.1)],2.29,.08,.045,corner=.18)
  side('magcover','sand',[(43.95,-5.34),(51.69,-5.34),(52.17,-2.38),(44.82,-2.38),(43.95,-3.2)],2.36,.105,.05,label='magplate',q=1.7)
  for i,(x,z,y) in enumerate([(28.45,-.59,2.48),(31,2,2.48),(37.56,-1.85,2.48),(52.73,1.87,2.48),(42.32,-3,2.31),(44.84,-4.5,2.46),(51,-3.32,2.46),(25.78,-.15,2.31)]):pin('body'+str(i),x,z,y,.29)
  for i in range(4):
   x=32+i*.74
   side('slit'+str(i),'slate',[(x,-1.73),(x+.4,-1.73),(x+1.09,-.5),(x+.69,-.5)],2.47,.045,0)
  side('id','black',rect(38.55,42.18,-4.18,-3.45),2.29,.08,.02,label='code',q=2)
 # integral angled grip
 plate('grip','grip',[(31.5,-4.4),(36.8,-4.4),(37.15,-5.8),(36.2,-7.2),(36.4,-8),(33.45,-15.7),(32.3,-16.36),(27.65,-15.42),(28.1,-13.9),(30.76,-7.9),(30.1,-6.15)],1.79,.3,corner=.37)
 plate('heel','black',[(27.8,-14.92),(33.7,-15.65),(33.3,-16.83),(27.18,-16.12)],1.92,.16)
 side('gripin','rubber',[(31.58,-7.41),(34.65,-7.89),(35,-8.44),(32.53,-14.84),(28.96,-14.42)],1.75,.17,.1,corner=.3,q=1.3)
 if lod<2:
  for i in range(6):
   x=29.27+i*.41;z=-14.02+i*.98
   side('g'+str(i),'grip',[(x,z),(x+2.97,z+.18),(x+3.14,z+.54),(x+.22,z+.42)],1.91,.08,.035)
  pin('grip',33.3,-6.49,1.79,.33)
 stock()
 end()
 part('Buttpad',(1.72,0,-4))
 plate('pad','rubber',[(.3,2.48),(1.78,2.12),(1.57,-10.45),(.44,-10.82),(-.1,-10.4),(.37,-5.56),(-.22,1.87)],2.21,.19,corner=.17)
 if lod<2:
  for i in range(10):
   z=-9.74+1.19*i
   side('pad'+str(i),'pit',rect(.51,1.31,z,z+.32),2.2,.05,0)
 end()
 part('CheekRest',(12,0,1))
 plate('rest','sand',[(3.8,1.75),(5.8,3.19),(19.5,3.19),(22.72,.44),(22.33,-.45),(17.84,-.45),(16.69,.18),(6.33,.18)],2.29,.21,corner=.28,label='cheek',q=1.28)
 plate('toprest','grip',[(4.37,2.78),(6,3.82),(18.6,3.82),(20.21,2.77)],2.16,.24,corner=.25)
 if lod<2:
  pin('cheek1',6.45,1.49,2.29,.38);pin('cheek2',19.91,.97,2.29,.38)
 end()

 part('Trigger',(39.8,0,-4.7))
 plate('trig','edge',[(39,-4.6),(40.35,-4.61),(39.4,-6.3),(39.52,-7.15),(40.25,-7.74),(39.34,-7.65),(38.8,-6.99),(38.76,-6.13)],.42,.08)
 end()
 part('Selector',(35.95,0,-3.27))
 side('lever','steel',[(33.76,-3.94),(33.74,-3.53),(35.74,-2.76),(36.42,-2.94),(36.55,-3.57),(35.92,-3.86)],2.47,.48,.085)
 pin('lever',36,-3.28,2.95,.32)
 side('dot','orange',rect(33.95,34.34,-3.81,-3.54),2.938,.036,0)
 end()
 part('Bolt',(35,0,.78))
 box('bolt','edge',32.6,34.6,2.85,.43,1.1,.1)
 side('paddle','black',[(31.51,.25),(32.22,-.04),(34.4,.15),(34.58,1.52),(31.92,1.47)],2.75,.98,.14,corner=.14)
 if lod<2:
  for i in range(5):
   x=32.07+i*.43
   side('kn'+str(i),'slate',[(x,.18),(x+.19,.22),(x+.44,1.3),(x+.21,1.3)],3.72,.085,.02)
 end()
 part('MagRelease',(41.4,0,-3.05))
 side('release','slate',rect(40.18,41.78,-3.32,-2.12),2.27,.48,.08,corner=.29)
 if lod<2:
  for i in range(3):side('bars'+str(i),'edge',rect(40.55,41.45,-3.03+.25*i,-2.93+.25*i),2.74,.07,0)
 end()
 part('Magazine',(47.9,0,-6.4))
 magazine()
 end()
 part('FrontAssembly',(54,0,0))
 front()
 end()
 part('Optic',(41,0,3.89))
 z=9.05
 box('shoe','black',32,50,1.82,3.91,4.64,.14)
 for i,x in enumerate((34.45,47.76)):
  k='mount'+str(i)
  plate(k,'steel',[(x-2.15,4.35),(x+2,4.35),(x+1.53,5.33),(x+1.13,5.76),(x+1.13,8.52),(x-1.14,8.52),(x-1.14,5.72),(x-2.15,5.14)],1.46,.1)
  cyl(k+'ring','slate',x-1.17,x+1.17,2.39,z,bev=.13)
  box(k+'brkt','black',x-1.09,x+1.09,2.69,8.74,9.46,.09)
  pin(k,x,4.61,1.46,.47)
  if lod<2:
   pin(k+'side',x,9.11,2.69,.25)
   cyl(k+'trim','edge',x-.68,x-.45,2.401,z,bev=0)
 lenssize=pick(3.78,3.02,3.32,2.67,4.08,4.35)
 lathe('barrel','black',[(25.63,2.74),(28.78,2.74),(29.56,2.29),(31.45,2.29),(32.41,1.9),(50.11,1.9),(50.77,2.07),(54.64,lenssize),(60.69,lenssize),(61,lenssize-.18),(61,lenssize-.4),(59.93,lenssize-.4)],z,N=(48,24,12),q=1.3)
 cyl('ocular','grip',24.74,27.05,2.99,z,bev=.18,N=(40,22,12))
 cyl('hood','slate',24.38,24.94,2.83,z,bev=.1,N=(40,22,12))
 cyl('orim','orange',24.29,24.4,2.51,z,bev=.025,N=(40,22,12))
 cyl('mountin','pit',24.21,24.32,2.37,z,bev=.03,N=(40,22,12))
 cyl('e','lens',24.16,24.23,2.12,z,bev=.01,N=(48,24,12),label='glass',q=2.6)
 cyl('lens','lens',59.95,60.06,lenssize-.42,z,bev=.01,N=(48,24,12),label='glass',q=2.1)
 cyl('accent','orange',55.4,55.94,lenssize+.035,z,bev=.042,N=(40,20,12))
 cyl('shield','grip',56.29,59.85,lenssize+.095,z,bev=.08,N=(40,22,12),label='band',q=1.6)
 if lod<2:
  for i,x in enumerate([26.7,27.42,49.87,51.26,54.7,59.73]):
   cyl('oring'+str(i),'edge',x,x+.15,[3,2.78,1.94,2.32,lenssize+.03,lenssize+.045][i],z,bev=.01,N=(32,18,10))
 ridges('eye','rubber',25.19,26.28,2.98,z,num=36,width=.105)
 cyl('drum','slate',38,44,2.35,z,bev=.29)
 box('dome','slate',38.6,43.4,2.61,7.04,11.14,.31,corner=.48)
 optics(z)
 ocular(z)
 end()
 part('ZoomRing',(30,0,z),'Optic')
 cyl('zoom','steel',28.45,31.74,2.76,z,bev=.17,N=(36,20,10),label='band',q=2)
 ridges('zoom','black',28.72,30.41,2.74,z,num=32,height=.19,width=.14,low=True)
 box('zoomtab','black',28.75,30.34,.54,11.56,12.83,.15,corner=.17)
 box('zt','orange',29.07,30,.56,12.36,12.57,.02)
 end()
 for a,t,s in [('Z','Elevation',1),('Y','Windage',1),('Y','Focus',-1)]:
  o=z if a=='Z' else 0
  part(t,(41,0 if a=='Z' else s*2.25,z if a=='Y' else 11.22),'Optic')
  def dial(k,m,p1,p2,r,b=.05,label=''):
   cyl(t+k,m,o+(p1 if s>0 else -p2),o+(p2 if s>0 else -p1),r,z if a=='Y' else 0,41,b,(21,16,10),a,label=label,q=1.7)
  dial('base','black',2,3.16,1.87,.13)
  dial('red','orange',3.16,3.37,1.74,.02)
  dial('dial','steel',3.37,4.81,2.01,.12,'dial')
  dial('top','black',4.78,5.01,1.64,.07)
  dial('top2','slate',5,5.08,1.25,.02,'logo')
  if lod<2:ridges(t,'black',o+(4.26 if s>0 else -4.71),o+(4.71 if s>0 else -4.26),2,z if a=='Y' else 0,41,a,20,.106,.086)
  end()
def makegeometry():
 global root,coll,lod,objects,raw,patches
 raw={};patches={}
 bpy.ops.wm.read_factory_settings(use_empty=True)
 global S
 S=bpy.context.scene
 for lod in range(3):
  objects={};coll=bpy.data.collections.new('Rig_LOD'+str(lod));S.collection.children.link(coll)
  root=bpy.data.objects.new('Rig_LOD'+str(lod),None);coll.objects.link(root);root.empty_display_size=.025
  build()
  for tag,loc in [('Display',(24.94,4.97,2.58)),('Exit',(tip,0,0)),('Eye',(24.16,0,9.05)),('Datum',(24.16,0,0))]:
   marker=bpy.data.objects.new(tag+'_'+str(lod),None);coll.objects.link(marker)
   marker.parent=root;marker.location=xyz(loc);marker.empty_display_size=.004
  print('LOD',lod,sum(len(f.vertices)-2 for o in objects.values() for f in o.data.polygons),[(o.name,len(o.data.polygons))for o in objects.values()],flush=True)


def pack():
 global layout
 for density in range(33,3,-1):
  xy={};rows=[]
  for k,(m,w,h,tag,ps,q) in patches.items():
   a,b=max(4,round(w*density*q)),max(4,round(h*density*q))
   rows.append((max(a,b)+10,min(a,b)+10,k,a>b))
  X=Y=H=0
  for h,w,k,r in sorted(rows,key=lambda v:-v[0]):
   if X+w>A:Y+=H;X=H=0
   if Y+h>A:break
   xy[k]=(X+5,Y+5,w-10,h-10,r)
   H=max(H,h);X+=w
  else:
   print('atlas',len(xy),density,Y+H,flush=True);layout=xy;return
 raise ValueError('atlas capacity')
def paint():
 # atlas in sRGB, tangent normals in OpenGL convention, metal and gloss linear
 rng=np.random.default_rng(731+iD);random.seed(731)
 colors={'sand':(203,181,141,42,103),'black':(46,55,64,149,128),'slate':(78,91,99,158,118),'steel':(107,121,128,209,157),'edge':(162,169,173,220,176),'rubber':(43,47,51,0,62),'grip':(64,67,68,2,75),'orange':(249,84,27,52,131),'lens':(23,98,130,160,236),'pit':(20,24,30,36,90)}
 colors['sand']=(*bytes.fromhex(coats[iD]),168 if E else 54,122)
 colors['orange']=(*bytes.fromhex(trims[iD]),238 if E else 88,187)
 colors['carbon']=(29,32,36,85,155)
 colors['screen']=(14,19,22,74,186)
 if E:colors.update(black=(24,26,32,170,108),slate=(45,46,52,158,111),steel=(72,72,77,196,144),grip=(32,32,35,3,78),rubber=(26,27,28,0,61))
 out=np.zeros((A,A,8),np.uint8)
 def noise(s):
  return np.array(Image.fromarray(rng.standard_normal((A//s,A//s)).astype('f')).resize((A,A),Image.Resampling.BICUBIC))
 fine=noise(1);med=noise(5);coarse=noise(23)
 scratch=Image.new('L',(A,A));d=ImageDraw.Draw(scratch)
 for i in range(6800):
  x,y=random.randrange(A),random.randrange(A);d.line((x,y,x+random.randrange(-6,7),y+random.randrange(3,26)),random.randrange(20,190))
 scratches=np.array(scratch)/255.
 def font(n):return ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',max(5,int(n)))
 for k,(x,y,w,h,r) in layout.items():
  m,_,_,tag,ps,q=patches[k];rgb=colors[m]
  W,H=(h,w) if r else (w,h)
  def region(arr):
   v=arr[y:y+h,x:x+w]
   return np.rot90(v) if r else v
  f,g,l,sc=map(region,[fine,med,coarse,scratches])
  if ps and W*H>100:
   mask=Image.new('L',(W,H));ImageDraw.Draw(mask).polygon([(int(u*(W-1)),int((1-v)*(H-1))) for u,v in ps],fill=1)
   edge=distance_transform_edt(np.pad(np.array(mask),1))[1:-1,1:-1]
  else:
   yy,xx=np.ogrid[:H,:W];edge=np.minimum(np.minimum(xx,W-1-xx),np.minimum(yy,H-1-yy))+1
  wear=np.clip((2.15-edge+.72*g+.58*f+.25*l)*.73,0,1)*.73+sc*.6
  if m in ['rubber','grip','pit','lens']:wear*=.12
  if E:wear*=.34
  else:wear*=.61
  arr=np.zeros((H,W,8),np.float32)
  arr[:,:,:3]=rgb[:3]+(f*4+g*2+l*3+sc*25)[:,:,None]
  arr[:,:,:3]+=(np.array([193,192,181])-rgb[:3])*wear[:,:,None]
  arr[:,:,3]=rgb[3]+(225-rgb[3])*wear;arr[:,:,4]=rgb[4]+11*g+f*5+wear*40
  arr[:,:,5:7]=128
  arr[:,:,7]=np.clip(246+g*4-55*np.exp(-edge*.38)-(24 if m=='pit' else 0),0,255)
  if m=='carbon':
   y1,x1=np.mgrid[:H,:W]
   weave=((x1+y1)//6+(x1-y1)//6)%2
   arr[:,:,:3]+=(weave*13+5*np.cos((x1+y1*(weave*2-1))*1.65))[:,:,None]
   arr[:,:,4]+=weave*31
  if tag=='glass':
   yy,xx=np.mgrid[-1:1:H*1j,-1:1:W*1j];rr=xx**2+yy**2
   arr[:,:,:3]=np.stack([20+13*yy,60+31*yy,93+38*yy],2)*(1-rr[:,:,None]*.81)+np.exp(-((rr-.86)*17)**2)[:,:,None]*np.array([20,69,85])
   arr[:,:,4]=231
  im=Image.fromarray(arr[:,:,:3].clip(0,255).astype('uint8'));d=ImageDraw.Draw(im)
  pale=(238,228,203);ink=(43,49,52);amber=(254,82,25)
  if E or iD in [2,3,5]:ink=colors['orange'][:3]
  def text(s,u,v,size,c):
   d.text((W*u,H*v),s,font=font(size),anchor='mm',fill=c)
  def logo(u,v,s,c):
   if E:
    cx,cy=W*u,H*v
    for r in [.48,.34]:d.arc((cx-r*s,cy-r*s,cx+r*s,cy+r*s),-72,248,fill=c,width=max(2,int(s*.068)))
    d.line((cx-s*.53,cy+s*.22,cx+s*.53,cy-s*.22),fill=c,width=max(1,int(s*.046)))
    return
   for j in (-1,1):
    d.polygon([(W*u+j*a*s,H*v+b*s) for a,b in [(.055,.49),(.48,-.5),(.43,.165),(.28,.14)]],fill=c)
   d.polygon([(W*u+a*s,H*v+b*s) for a,b in [(-.21,-.28),(.21,-.28),(0,.16)]],fill=c)
  # Game LCD digits are supplied by ArsenalRig. Render views use counter().
  if tag=='upper':
   left=k[1]==-1
   a=.31 if left else .69
   text(labels[iD],a,.286,H*.20,ink);text(('X1    /    0007-A' if E else codes[iD]+'   SERIES  04'),a,.466,H*.084,ink)
   logo(.116 if left else .51,.326,H*.4,ink)
  if tag=='magplate':text(codes[iD],.5,.47,H*.42,ink);text(('007' if E else labels[iD][:4]),.5,.775,H*.144,ink)
  if tag=='cheek':text(codes[iD]+'     ////',.47,.56,H*.233,ink)
  if tag=='code':
   for j in range(3,W-2,3):d.line((j,2,j,H-3),fill=pale,width=random.randint(1,2))
  if tag in ['dial','band']:
   n=32
   for j in range(n):
    u=(j+.5)/n
    d.line((u*W,H*.96,u*W,H*(.65 if j%4 else .53)),fill=pale if j else amber,width=2 if not j%4 else 1)
    if j%4==0:text(str(j//4),u,.37,H*.23,pale)
  if tag=='logo':logo(.5,.5,min(W,H)*.65,pale)
  arr[:,:,:3]=np.asarray(im)
  strength=9 if m in ['rubber','grip'] else 3.4 if m!='lens' else 0
  yv,xv=np.gradient((f*.44+g+sc*2)*strength)
  arr[:,:,5]=128-xv;arr[:,:,6]=128+yv
  if r:arr=np.rot90(arr,-1);arr[:,:,5:7]=np.stack((arr[:,:,6],256-arr[:,:,5]),2)
  out[y-5:y+h+5,x-5:x+w+5]=np.pad(arr.clip(0,255).astype('uint8'),((5,5),(5,5),(0,0)),'edge')
 def dump(n,v):Image.fromarray(v).save(T/(ID+'_'+n+'.png'))
 dump('Albedo',out[:,:,:3]);dump('Metallic',out[:,:,3]);dump('Smoothness',out[:,:,4])
 dump('MetallicSmoothness',out[:,:,[3,3,3,4]])
 dump('AO',out[:,:,7])
 dump('Normal',np.dstack([out[:,:,5:7],np.full((A,A),255,dtype=np.uint8)]))
def material():
 mat=bpy.data.materials.new(ID+'_Cerakote');mat.use_nodes=True
 tree=mat.node_tree;bs=tree.nodes.get('Principled BSDF')
 for j,tag in enumerate(('Albedo','Metallic','Smoothness','Normal')):
  node=tree.nodes.new('ShaderNodeTexImage');node.location=(-720,300-j*300)
  node.image=bpy.data.images.load(str(T/(ID+'_'+tag+'.png')))
  if j:node.image.colorspace_settings.name='Non-Color'
  val=node.outputs[0]
  if j==2:
   inv=tree.nodes.new('ShaderNodeInvert');inv.location=(-355,-130);tree.links.new(val,inv.inputs[1]);val=inv.outputs[0]
  if j==3:
   norm=tree.nodes.new('ShaderNodeNormalMap');norm.location=(-355,-370);tree.links.new(val,norm.inputs[1]);val=norm.outputs[0]
  tree.links.new(val,bs.inputs[['Base Color','Metallic','Roughness','Normal'][j]])
 return mat
def finalize(mat):
 import bmesh
 for (i,name),values in raw.items():
  ob=bpy.data.objects[name+'_LOD'+str(i)];m=ob.data
  layer=m.uv_layers.new(name='UVMap')
  for f,(k,coords) in zip(m.polygons,values):
   x,y,w,h,r=layout[k]
   for li,(u,v) in zip(f.loop_indices,coords):
    if r:u,v=v,1-u
    layer.data[li].uv=((x+u*w)/A,1-(y+(1-v)*h)/A)
  bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
  for f in bm.faces:f.smooth=True
  for e in bm.edges:e.smooth=e.calc_face_angle(3)<1.04
  bm.to_mesh(m);bm.free();m.update()
  ob.data.materials.append(mat)
  mod=ob.modifiers.new('Face weighted normals','WEIGHTED_NORMAL');mod.keep_sharp=True;mod.weight=38
  tri=ob.modifiers.new('Game triangles','TRIANGULATE');tri.keep_custom_normals=True
def studio():
 S.render.engine='CYCLES';S.cycles.use_denoising=False;S.cycles.samples=16;S.cycles.max_bounces=3;S.cycles.sample_clamp_indirect=2.0;S.cycles.sample_clamp_direct=6
 S.render.resolution_percentage=100;S.render.image_settings.file_format='PNG'
 S.view_settings.view_transform='AgX';S.view_settings.look='AgX - Medium High Contrast'
 w=bpy.data.worlds.new('Softbox');w.use_nodes=True;S.world=w
 w.node_tree.nodes['Background'].inputs[0].default_value=(.32,.37,.46,1)
 def light(v,power,size,c):
  bpy.ops.object.light_add(type='AREA',location=xyz(v));ob=bpy.context.object;ob.data.energy=power;ob.data.shape='DISK';ob.data.size=size;ob.data.color=c
  ob.rotation_euler=(Vector(xyz((48,0,0)))-ob.location).to_track_quat('-Z','Y').to_euler()
 light((68,49,97),26,1.02,(1,.86,.69));light((12,-65,43),38,.66,(.64,.8,1));light((93,-73,66),12,.5,(1,.68,.38));light((23,78,20),12,.54,(.79,.89,1));light((-30,8,28),12,.6,(1,.91,.79))
 bpy.ops.object.camera_add();S.camera=bpy.context.object;S.camera.data.clip_start=.005
 S.render.film_transparent=True
def counter():
 f=bpy.data.curves.new('Preview LCD','FONT');f.body='05';f.size=.019;f.align_x='CENTER';f.align_y='CENTER'
 display=bpy.data.objects.new('Preview only',f);S.collection.objects.link(display)
 display.location=xyz((24.91,4.97,2.58));display.rotation_euler=(pi/2,0,pi)
 m=bpy.data.materials.new('Phosphor');m.use_nodes=True
 b=m.node_tree.nodes['Principled BSDF'];b.inputs['Emission Color'].default_value=(1,.53,.12,1);b.inputs['Emission Strength'].default_value=2.5
 f.materials.append(m)
def view(mode,quick=False):
 v,t,size,lens,res={'Right':((tip/2,-164,-2),(tip/2,0,-2),(tip+11)/100,0,(2100,780)),'Side':((tip/2,164,-2),(tip/2,0,-2),(tip+11)/100,0,(2100,780)),'Front':((215,0,-2),(54,0,-2),.415,0,(1050,1350)),'Perspective':((tip/2+tip*.87,tip*1.35,tip*.49),(tip*.54,0,-1),0,55,(1920,960)),'FPS':((-10,9,14),(60,-6,5),0,33,(1600,960)),'Detail':((10,71,34),(38,0,.3),0,58,(1500,990)),'Wireframe':((tip/2+26,150,45),(tip/2,0,-2),(tip+12)/100,0,(2100,900))}[mode]
 c=S.camera;c.location=xyz(v);c.rotation_euler=(Vector(xyz(t))-c.location).to_track_quat('-Z','Y').to_euler()
 c.data.type='PERSP' if lens else 'ORTHO'
 if lens:c.data.lens=lens
 else:c.data.ortho_scale=size
 S.render.resolution_x,S.render.resolution_y=res;S.render.resolution_percentage=36 if quick else (80 if E else 64);S.cycles.samples=3 if quick else (14 if E else 9)
 if mode=='Wireframe':
  m=bpy.data.materials.new('Topology');m.use_nodes=True;nt=m.node_tree;nt.nodes.clear()
  w=nt.nodes.new('ShaderNodeWireframe');w.use_pixel_size=True;w.inputs[0].default_value=.85
  mix=nt.nodes.new('ShaderNodeMixRGB');mix.inputs[1].default_value=(.21,.33,.45,1);mix.inputs[2].default_value=(.004,.009,.015,1);nt.links.new(w.outputs[0],mix.inputs[0])
  bs=nt.nodes.new('ShaderNodeBsdfPrincipled');nt.links.new(mix.outputs[0],bs.inputs[0]);nt.links.new(bs.outputs[0],nt.nodes.new('ShaderNodeOutputMaterial').inputs[0])
  bpy.context.view_layer.material_override=m
 path=P/(mode+('_draft' if quick else '')+'.png')
 S.render.filepath=str(path);bpy.ops.render.render(write_still=True)
 bpy.context.view_layer.material_override=None
 # compose the rendered RGBA over a neutral studio sweep
 im=Image.open(path).convert('RGBA');w,h=im.size
 yy,xx=np.mgrid[0:h,0:w];f=np.exp(-(((xx/w-.47)*1.72)**2+((yy/h-.43)*1.48)**2))
 bg=Image.fromarray((np.array([20,26,34])+f[:,:,None]*[67,77,82]).astype('uint8'))
 from PIL import ImageFilter
 mask=im.getchannel(3).filter(ImageFilter.GaussianBlur(w*.014)).point(lambda v:v*.44)
 bg.paste((4,10,16),(int(w*.008),int(h*.045),int(w*1.008),int(h*1.045)),mask)
 bg.paste(im,(0,0),im.getchannel(3));bg.save(path)
exec((SRC/'styles.py').read_text())
if argv[0]=='count':makegeometry()
if argv[0]=='build':
 makegeometry();pack();paint();finalize(material())
 bpy.ops.object.select_all(action='SELECT')
 bpy.ops.export_scene.fbx(filepath=str(AS/'Models'/(ID+'.fbx')),use_selection=True,use_mesh_modifiers=True,add_leaf_bones=False,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',path_mode='RELATIVE',bake_anim=False)
 for i in [1,2]:
  c=bpy.data.collections['Rig_LOD'+str(i)];c.hide_render=True;c.hide_viewport=True
 studio();bpy.ops.object.select_all(action='DESELECT')
 bpy.ops.file.pack_all()
 S.camera.location=xyz((54,160,-2));S.camera.rotation_euler=(Vector(xyz((54,0,-2)))-S.camera.location).to_track_quat('-Z','Y').to_euler()
 S.camera.data.type='ORTHO';S.camera.data.ortho_scale=1.23
 bpy.context.preferences.filepaths.save_version=0
 bpy.ops.wm.save_as_mainfile(filepath=str(D/(ID+'.blend')))
if argv[0] in ('draft','render'):
 bpy.ops.wm.open_mainfile(filepath=str(D/(ID+'.blend')));S=bpy.context.scene
 if E:counter()
 for mode in argv[1:]:view(mode,argv[0]=='draft')

