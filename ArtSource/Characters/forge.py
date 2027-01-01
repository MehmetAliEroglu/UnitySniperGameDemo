"""Kuzgun modular cast. Authoring space centimetres, +X anatomical left, -Y forward, Z up."""
import bpy,bmesh,sys,random,json,math,os
from math import *
from mathutils import Vector as V, Matrix, Quaternion
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from config import *
args=sys.argv[sys.argv.index('--')+1:]
K=args[0];idx=NAMES.index(K)
hat,vest,pack,glove,boot,gog,mask,build,face=KITS[idx]
sn=idx in SN; heavy=idx==3;vip=idx==5
rank=SN.index(idx)+1 if sn else 0
skin='skin'+str(face)
uniform='navy' if vip else 'dark' if idx in (2,6) else 'cam'
rng=random.Random(602+idx)
rand=rng.uniform
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
scene=bpy.context.scene
scene.render.fps=30
def rigging():
 global rig
 arm=bpy.data.armatures.new('Kuzgun')
 rig=bpy.data.objects.new('Kestrel',arm);scene.collection.objects.link(rig)
 rig.select_set(True);bpy.context.view_layer.objects.active=rig
 bpy.ops.object.mode_set(mode='EDIT')
 def bone(k,p,a,b):
  t=arm.edit_bones.new(k);t.head=V(a)*.01;t.tail=V(b)*.01
  if p:t.parent=arm.edit_bones[p]
  if abs((t.tail-t.head).normalized().z)<.97:t.align_roll(V((0,0,1)))
 bone('Hips',None,(0,0,94),(0,0,107))
 bone('Abdomen','Hips',(0,0,107),(0,0,119))
 bone('Torso','Abdomen',(0,0,119),(0,0,148))
 bone('Neck','Torso',(0,0,148),(0,-1,156))
 bone('Head','Neck',(0,-1,156),(0,-1,179.5))
 bone('Head_end','Head',(0,-1,179.5),(0,-1,181))
 bone('Grip','Torso',(0,-36,127),(0,-66,127))
 for s,L in [(1,'.L'),(-1,'.R')]:
  bone('Shoulder'+L,'Torso',(s*4,0,144),(s*19,0,143))
  bone('UpperArm'+L,'Shoulder'+L,(s*19,0,143),(s*50,0,143))
  bone('LowerArm'+L,'UpperArm'+L,(s*50,0,143),(s*77,0,143))
  bone('Fist'+L,'LowerArm'+L,(s*77,0,143),(s*86,0,143))
  for name,pts in fingers(s):
   p='Fist'+L
   for j in range(3):
    k=name+str(j+1)+L;bone(k,p,pts[j],pts[j+1]);p=k
  bone('UpperLeg'+L,'Hips',(s*9.6,0,94),(s*10,-2.3,51))
  bone('LowerLeg'+L,'UpperLeg'+L,(s*10,-2.3,51),(s*10,0,9))
  bone('Foot'+L,'LowerLeg'+L,(s*10,0,9),(s*10,-14,4))
  bone('Toe'+L,'Foot'+L,(s*10,-14,4),(s*10,-20,4))
 bpy.ops.object.mode_set(mode='OBJECT')
def fingers(s):
 for j,k in enumerate(['Index','Middle','Ring','Little']):
  y=-3.23+j*2.12
  yield k,[(s*(86.4+[8.3,9,8.45,6.93][j]*u),y*(1+.24*u),143-1.54*u*u) for u in (0,.46,.76,1)]
 yield 'Thumb',[(s*x,y,z)for x,y,z in [(79,-3.1,142),(81.8,-5.2,141.6),(84.8,-6.3,141.3),(87.4,-6.8,140.8)]]
rigging()
materials={}
def mat(name):
 if name in materials:return materials[name]
 m=bpy.data.materials.new(name);m.use_nodes=True;materials[name]=m
 nodes=m.node_tree.nodes;link=m.node_tree.links.new;bs=nodes.get('Principled BSDF')
 def image(tag,y):
  n=nodes.new('ShaderNodeTexImage');n.image=bpy.data.images.load(str(T/(name+'_'+tag+'.png')),check_existing=True);n.location=(-900,y)
  if tag!='Woodland':n.image.colorspace_settings.name='Non-Color'
  return n
 al=image('Woodland',310);link(al.outputs[0],bs.inputs['Base Color'])
 if name=='Scrim':link(al.outputs[1],bs.inputs['Alpha']);return m
 normal=nodes.new('ShaderNodeNormalMap');normal.inputs[0].default_value=.63;normal.location=(-400,-370)
 link(image('Normal',-370).outputs[0],normal.inputs[1]);link(normal.outputs[0],bs.inputs['Normal'])
 n=image('Mask',-50);sep=nodes.new('ShaderNodeSeparateColor');sep.location=(-550,0);link(n.outputs[0],sep.inputs[0]);link(sep.outputs[0],bs.inputs['Metallic'])
 inv=nodes.new('ShaderNodeInvert');inv.location=(-380,-110);link(n.outputs[1],inv.inputs[1]);link(inv.outputs[0],bs.inputs['Roughness'])
 return m
parts={}
def part(name,bone,kind='Kit'):
 global buf,B,atlas
 B=bone;atlas=kind
 buf=parts.setdefault((name,kind),[[],[],[],[],[]])
def ramp(t):return max(0,min(1,t))
def soft(a,b,t):
 t=ramp(t);t=t*t*(3-2*t)
 return {a:1-t,b:t}
def geom(points,faces,uv,key,smooth=True,b=None):
 verts,fs,uvs,weights,softs=buf;o=len(verts)
 j=SWATCH.index(key) if atlas!='Scrim' else key
 for p in points:
  verts.append(tuple(v*.01 for v in p));w=b or B
  weights.append(w(*p) if callable(w) else {w:1} if isinstance(w,str) else w)
 for f,coords in zip(faces,uv):
  fs.append(tuple(o+k for k in f));softs.append(smooth)
  uvs.extend([((j%8+.027+.946*x)/8,1-(j//8+.03+.94*(1-y))/4) if atlas!='Scrim' else ((j+.005+.99*x)/4,.005+.99*y)for x,y in coords])
def loft(key,rings,caps=True,smooth=True,b=None,openring=False):
 n=len(rings[0]);m=len(rings);steps=n-int(openring)
 fs=[];uv=[]
 dist=[0.]
 for i in range(1,m):dist.append(dist[-1]+sum((V(a)-V(c)).length for a,c in zip(rings[i],rings[i-1]))/n)
 # Preserve fabric grain scale in rectangular atlas cells. Match U to the
 # average perimeter arc, not the number of vertices in a bevel.
 scrim=atlas=='Scrim'
 arc=[0.]
 for j in range(steps):
  arc.append(arc[-1]+sum((V(row[j])-V(row[(j+1)%n])).length for row in rings)/m)
 ratio=(2*.94/.946)*arc[-1]/max(.0001,dist[-1])
 sx=1 if scrim else min(1,ratio)
 sy=1 if scrim else min(1,1/max(1e-6,ratio))
 for i in range(m-1):
  y=.5+sy*(dist[i]/dist[-1]-.5);v=.5+sy*(dist[i+1]/dist[-1]-.5)
  for j in range(steps):
   a=i*n+j;c=i*n+(j+1)%n
   fs.append((a,c,c+n,a+n))
   x,u=[k/steps if scrim else .5+sx*(arc[k]/arc[-1]-.5) for k in (j,j+1)]
   uv.append(((x,y),(u,y),(u,v),(x,v)))
 if caps:
  for t in [0,m-1]:
   order=list(range(n)) if t else list(range(n))[::-1]
   fs.append([t*n+j for j in order])
   row=[V(p) for p in rings[t]]
   center=sum(row,V())/n
   length=max((p-center).length for p in row)
   axis=(row[0]-center).normalized()
   normal=sum(((p-center).cross(row[(q+1)%n]-center)for q,p in enumerate(row)),V()).normalized()
   cross=normal.cross(axis).normalized()
   uv.append([(.5+.47*(row[j]-center).dot(axis)/length,.5+.235*(row[j]-center).dot(cross)/length)for j in order])
 geom(sum(rings,[]),fs,uv,key,smooth,b)
def power(x,k):return copysign(abs(x)**k,x)
def section(key,rows,n=16,k=1,axis='z',func=None,b=None,caps=True):
 rings=[]
 for i,(z,c,d,w,h)in enumerate(rows):
  row=[]
  for j in range(n):
   a=2*pi*j/n+pi;x=c+w*power(sin(a),k);y=d-h*power(cos(a),k)
   p=(x,y,z)
   if func:p=func(*p,a,i)
   if axis=='x':p=(p[2],p[0],p[1])
   if axis=='y':p=(p[0],p[2],p[1])
   row.append(p)
  rings.append(row)
 loft(key,rings,caps,True,b)
def tube(key,pts,r,n=6,b=None):
 rings=[];pts=list(map(V,pts));u=None
 for j,p in enumerate(pts):
  d=(pts[min(len(pts)-1,j+1)]-pts[max(0,j-1)]).normalized()
  if not u:u=d.orthogonal().normalized()
  v=d.cross(u).normalized();u=v.cross(d).normalized()
  rad=r[j] if type(r) in (list,tuple) else r
  rings.append([p+rad*(u*cos(t*2*pi/n)+v*sin(t*2*pi/n))for t in range(n)])
 loft(key,rings,b=b)
def bar(key,p,q,r,n=8,b=None):tube(key,[p,q],r,n,b)
def oval(key,p,r,n=12,m=7,b=None):
 x,y,z=p;u,v,w=r
 section(key,[(z+w*sin(t),x,y,u*cos(t),v*cos(t))for t in [(-.49+.98*i/(m-1))*pi for i in range(m)]],n,b=b)
def pad(key,p,size,r=.32,rot=(0,0,0),n=2,b=None):
 from mathutils import Euler
 a,c,d=[i*.5 for i in size];r=min(r,.8*a,.8*c,.8*d);R=Euler(rot).to_matrix()
 rings=[]
 for z,r1 in [(-d,r*.48),(-d+r*.6,r),(d-r*.6,r),(d,r*.48)]:
  ring=[]
  for j in range(4):
   for i in range(n):
    t=(j+i/(n-1))*pi/2
    ring.append(V(p)+R@V(((a-r)*(1 if j in (0,3) else -1)+r1*cos(t),(c-r)*(1 if j<2 else -1)+r1*sin(t),z)))
  rings.append(ring)
 loft(key,rings,True,False,b)
def trunk(x,y,z):
 if z<114:return soft('Hips','Abdomen',(z-100)/13)
 return soft('Abdomen','Torso',(z-114)/15)
def legs(s,l):
 def w(x,y,z):
  if z>77:return soft('UpperLeg'+l,'Hips',(z-81)/17)
  return soft('LowerLeg'+l,'UpperLeg'+l,(z-43)/16)
 return w
def arms(s,l):
 def w(x,y,z):
  t=abs(x)
  if t<28:return soft('Torso','UpperArm'+l,(t-10.8)/15.8)
  if t>69:return soft('LowerArm'+l,'Fist'+l,(t-72)/10)
  return soft('UpperArm'+l,'LowerArm'+l,(t-41)/18)
 return w
sides=[(-1,'.R'),(1,'.L')]
def uniform_body():
 part('Jacket',trunk,'Cloth')
 def cloth(x,y,z,a,i):
  fold=sin(z*1.57+3*cos(a*2+.31*z))*.41+cos(9*a+sin(z*.26))*.39
  return x+sin(a)*fold,y-cos(a)*fold,z+.54*cos(a*3+.25*z)
 rows=[(88,18,12),(91,19,13),(94,18.6,12.4),(97,17.6,12),(100,17,11.8),(103,16,11),(105,16.6,11.6),(108,17,11.9),(111,16.9,11.5),(115,16,11.9),(119,16.8,12.1),(125,18,12.7),(131,19.5,13.8),(136,20,13.5),(140,21.2,12.2),(144,21.8,10.3),(146,20.1,9.3),(148,12,8.1),(149,7.5,7.6)]
 section(uniform,[(z,0,0,x*build,y*build)for z,x,y in rows],28,.85,func=cloth)
 section('field',[(144,0,-.2,10,10),(149,0,-.5,9,9),(153.5,0,-.8,8.3,8.2),(154,0,-.8,7.7,7.9)],22,.88,b='Torso')
 section(skin,[(146,0,0,8,8),(151,0,-.4,6.6,7.1),(156,0,-.7,5.8,6.6),(162,0,-1,6.6,7.6)],20,b=lambda x,y,z:soft('Neck','Head',(z-152)/9))
 for s,l in sides:
  w=legs(s,l);part('Trousers'+l,w,'Cloth')
  a=s*10;g=build
  legsizes=[(16,6,6),(18,6.6,7),(20,6.5,6.6),(21.4,7.8,8.2),(23,7.7,8),(24,7,7),(25.5,7.6,7.8),(28,7.9,8.3),(31,8,8.2),(34,8.1,8.5),(37,8,8.3),(40,7.7,8.3),(42,7.6,7.7),(44,7.5,8),(46,7.3,7.8),(48,7.3,8.2),(50,7.5,8.5),(52,7.7,8.6),(54,7.8,8.7),(56,7.8,8.8),(58,8.1,8.8),(61,8.6,9.4),(65,8.7,10.3),(69,9,10.8),(73,9.3,11.5),(79,9.6,11.9),(84,9.9,12.1),(88,10.3,12.8),(94,10.5,12.3),(98,9.2,10.6)]
  def crease(x,y,z,t,j):
   f=(.34+.48*exp(-((z-45)/8)**2))*(sin(z*.99+sin(t*2+z*.32)*2)+.53*cos(6*t+.4*z))
   return x+f*sin(t),y-f*cos(t),z+.66*cos(3*t+.42*z)
  section(uniform,[(z,a*(1-.16*ramp((z-77)/17)),-2.2*exp(-((z-51)/15)**2)+.68*cos(z/15),u*g**.6,v*g)for z,u,v in legsizes],20,.92,func=crease)
  part('Cargo'+l,w)
  pad('pack',(s*(10+9*build),.6,72),(4.6,14.5,16.6),1.37,(.057,0,0),3)
  pad('web',(s*(10+11*build),.5,77),(1.3,14.9,6),.6)
  for y in [-4,4]:bar('trim',(s*(10+11*build),y,76),(s*(10+12*build),y,76),.72)
  for z in [44,56]:
   section('strap',[(z+j,a,-2,8.35*g**.6,9.17*g)for j in (-1,1)],16,b=w)
  if idx not in (4,5):
   part('Knees'+l,w)
   section('trim' if not sn else 'field',[(z,a,y-2*g,x*(1.16 if heavy else 1),d)for z,y,x,d in [(42,-7,3,1.5),(44,-7.5,5,2.5),(50,-8,6.7,3.4),(55,-8.1,6,2.9),(58,-7.1,4.7,2.1),(59,-7,3.4,1.8)]],14,.67)
   for j in range(3):pad('dark',(a,-13.2-(g-1)*6,48+j*2),(7+j*.6,.86,.72),.35)
  w=arms(s,l)
  part('Sleeve'+l,w,'Cloth')
  sizes=[(13,6.4,6),(16,8.3,7.1),(19,8.8,7.75),(22,8.6,7.94),(25,8,7.8),(28,7.1,7.5),(32,6.9,7.2),(36,6.7,6.9),(39,6.4,6.5),(41,6.4,6.5),(43,6,5.9),(45,6.4,6.5),(47,6.1,6),(49,5.8,6.1),(51,6.3,6.2),(53,6.2,6.1),(55,6.1,6.2),(58,6.3,6.2),(61,6.1,5.9),(64,5.8,5.6),(67,5.6,5.4),(70,5.3,5.1),(72,5.5,5),(74,4.8,4.5),(76,4.5,4)]
  def cuff(x,y,z,t,j):
   f=.34*sin(z*1.23+sin(t*3+.21*z)*2.8)+.24*cos(7*t-z*.3)
   return x+f*sin(t),y-f*cos(t),z+.56*cos(2*t+.29*z)
  section(uniform,[(s*x,0,143,u*build,v*build)for x,u,v in sizes],16,.95,'x',cuff)
  part('Elbow'+l,'LowerArm'+l)
  if idx not in (4,5):
   pad('strap',(s*52,5.05*build,143),(11,3.9,9),1.38,n=3)
   pad('trim',(s*52,6.72*build,143),(8,2.1,7.5),.86,n=3)
  part('Insignia'+l,'UpperArm'+l)
  pad('pack',(s*32,0,149.1*build**.05),(13,11,3.5),1.1,n=3)
  pad('dark',(s*31,0,151*build**.05),(8.9,8.5,.62),.25)
  # Two angled feathers from the same fictional corvid insignia.
  for q in (-1,1):
   tube('gold' if vip or rank==3 else 'ivory',[(s*28,-3*q,151.55*build**.05),(s*31,q*2,151.55*build**.05),(s*33,0,151.55*build**.05)],[.17,.59,.37],5)
  for j in range(rank or 1):bar('amber' if sn else 'web',(s*34,-2+j*1.56,151.55*build**.05),(s*35,-2+j*1.56,151.55*build**.05),.39,5)
def portrait():
 part('Portrait'+str(face),'Head','Cloth')
 jaw=[1,.92,1.02,1.07,.91,.97,1.03][face]
 eye=[3.19,3.22,3.41,3.36,3.12,3.28,3.08][face]
 age=face in (5,6)
 profile=[(155.8,2.6,-7.4,3.4),(156.3,4,-9.2,4.3),(157,5.5,-10.25,5.6),(158,6.46,-10.6,6.8),(159,6.71,-10.22,7.6),(160.4,6.85,-10.41,8.44),(161.6,7,-10.38,8.94),(162.5,7.33,-10.18,9.22),(164,7.54,-9.91,9.55),(165.25,7.61,-9.68,9.82),(166.25,7.66,-9.21,10.11),(167,7.7,-9.3,10.15),(167.95,7.79,-9.72,10.2),(169,7.89,-10.06,10.17),(170,7.98,-9.92,10.14),(172,8.05,-9.53,9.93),(174.5,7.7,-8.65,9.46),(176.8,6.8,-7.17,8.16),(178,5.53,-5.36,6.64),(179.1,3.57,-3.4,4.66),(179.68,1.08,-.7,1.6)]
 from scipy.interpolate import PchipInterpolator
 import numpy as np
 prof=PchipInterpolator([r[0]for r in profile],[r[1:]for r in profile])
 rows=[]
 for z in np.linspace(155.8,179.68,46):
  w,f,r=prof(z);rows.append((z,0,(r+f)/2,w*(1+(jaw-1)*ramp((169-z)/10)),(r-f)/2))
 def sculpt(x,y,z,a,i):
  u=abs(x);g=lambda x0,z0,w,h:exp(-((u-x0)/w)**2-((z-z0)/h)**2)
  if cos(a)>0:
   y+=.93*g(eye,166.57,2.36,1.33)-.7*g(4.15,164.4,2.35,1.5)-.59*g(eye,168.3,2.45,.76)-.68*g(.1,166.4,1.31,2.1)
   y-=.28*g(1.5,161.3,2,1)+.2*g(.3,158,1.9,1)
   y+=.52*g(5.6,161.5,1.7,2.1)+(.26 if age else .15)*g(2.1+(162-z)*.29,161.45,.45,1.6)
  return x,y,z
 section(skin,rows,52,.87,func=sculpt)
 # Nose bridge, alae & nostrils
 wid=[1,.87,1.11,1.08,.92,1.02,.94][face]
 section(skin,[(z,0,y,w*wid,d)for z,y,w,d in [(162,-10.23,.47,.43),(162.46,-10.88,1,.97),(162.87,-11.19,1.24,1.43),(163.42,-11.16,1.27,1.73),(164,-10.86,1.11,1.48),(165,-10.53,.96,1.17),(166.65,-10.02,.98,1.02),(167.9,-9.78,1.18,.85),(168.4,-9.41,1.4,.6)]],16)
 for s,l in sides:
  oval(skin,(s*1.22*wid,-10.62,162.9),(.77,.97,.61),10,6)
  oval('brow',(s*1.12*wid,-11.27,162.56),(.44,.24,.21),8,5)
  # narrow almond shaped exposed cornea and concentric eyelid loops
  cx=s*eye;z0=166.54+.15*(face%2);cy=-8.76
  oval('eye',(cx,cy,z0),(1.36,1.29,1.23),18,10)
  for q in [1,-1]:
   rings=[]
   for band in range(5):
    f=band/4;ring=[]
    for j in range(17):
     a=-1+j/8;u=a*(1.37+.71*f)
     z=z0+.11*a+q*((.55 if q>0 else .44)*(1-a*a)**.8+f*(1.25-.47*a*a))
     yy=cy-1.31*sqrt(max(.01,1-(u/1.43)**2-((z-z0)/1.35)**2))
     y=min(yy-.035,-9.42+.48*a+.54*a*a+.1*q)-.09*sin(pi*f)
     if band==4:y+=.74+.25*a
     ring.append((cx+s*u,y,z))
    rings.append(ring)
   loft(skin,rings,False,True,openring=True)
   tube('brow' if q>0 else 'lips',rings[0],[.024 if q<0 else .059 for _ in rings[0]],4)
  for j,(r,c,yy) in enumerate([(.51,'iris',-10.027),(.29,'black',-10.066),(.087,'ivory',-10.103)]):
   oval(c,(cx+(.18 if j==2 else 0),yy,z0+(.13 if j==2 else 0)),(r,.044,r),12,5)
  tube('hair' if not age else 'brow',[(s*x,y,z)for x,y,z in [(1.12,-10.66,168.01),(2.34,-10.6,168.25),(3.76,-10.02,168.55),(5.06,-9.1,168.52),(6.16,-7.64,168.13)]],[.23,.38,.37,.32,.074],8)
  if age:
   for j in range(2):tube('skin1',[(s*2.3,-9.76,165.1-j*.33),(s*3.68,-9.46,165.08-j*.33),(s*5.15,-8.14,165.41-j*.33)],.046,4)
  # Ear rim, antihelix, lobe
  oval(skin,(s*7.68,-.62,164.54),(1.43,1.73,3.26),14,9)
  oval('skin1',(s*8.96,-.67,164.58),(.21,1.07,1.79),10,6)
  tube(skin,[(s*8.79,y,z)for y,z in [(-1.7,164.22),(-1.92,165.9),(-1.2,167.04),(-.11,167.23),(.58,166.42),(.55,164.36),(-.12,163),(-.83,162.34)]],.32)
  tube(skin,[(s*9.11,-1.35,165.58),(s*9.22,-.5,165.87),(s*9.12,-.38,164.38),(s*9.03,-.96,163.52)],.18)
  if sn:
   for j in range(2):
    tube('field' if j else 'web',[(s*2.19,-9.99,164.88-j*.7),(s*3.9,-9.64,164.11-j*.7),(s*5.29,-8.58,163.65-j*.7),(s*6.31,-7.14,163.51-j*.7)],[.15,.35,.39,.08],5)
 for q in [1,-1]:
  pts=[];rs=[]
  for j in range(17):
   t=j/8-1;pts.append((2.85*t,-10.73+.86*t*t,160.48-.24*t*t+q*(.185+.078*sin(abs(t)*pi*1.7))))
   rs.append(.046+(.195 if q==1 else .273)*(1-t*t))
  tube('lips',pts,rs,8)
 tube('brow',[(2.68*t,-10.95+.96*t*t,160.47-.18*t*t)for t in [-1,-.67,-.31,0,.31,.67,1]],.059,5)
 part('Crop'+str(face),'Head','Cloth')
 def hair(x,y,z,a,i):
  back=ramp((1-cos(a))*.65)
  return x,y,z-(9*back+1.21*abs(sin(3*a)))*(1-i/5)
 section('grey' if age else 'hair',[(z,0,0,w,d)for z,w,d in [(173,7.98,9.56),(174.4,8.14,10.12),(176.4,7.65,9.5),(178.1,6.6,7.4),(179.82,4,4.39),(180,.98,1.12)]],24,func=hair)
 if vip or face in [0,6]:
  col='grey' if vip else 'brow'
  for s,l in sides:
   tube(col,[(s*x,y,z)for x,y,z in [(7.62,-3,165),(7.23,-4,161.9),(6.29,-5.81,159.2),(4.54,-7.95,157.68),(2.87,-9.44,157.2),(0,-10.06,157.16)]],[.45,.86,1.08,1.28,1.3,1.4]if vip else [.28,.5,.64,.68,.75,.86],8)
   if vip:
    tube('brow',[(s*.08,-10.89,161.67),(s*1.39,-10.93,161.52),(s*2.6,-10.54,161.15),(s*3.56,-10.06,159.86),(s*3.6,-9.48,158.57)],[.44,.57,.56,.43,.65],8)
    for j in range(42):
     u=rand(0,4.97);y=-11.22+.097*u*u;z=rand(156.9,159.56)
     bar('grey' if j%3 else 'brow',(s*u,y,z),(s*(u+.17),y-.09,z-rand(.45,1.32)),[.126,.028],4)
def extremities():
 for s,l in sides:
  part('Glove'+str(glove)+l,'Fist'+l)
  c=['','boot','black','web'][glove]
  section(c,[(x*s,0,143,a,b)for x,a,b in [(74,4.53,4.43),(77,4.43,3.29),(79,3.88,2.72),(82,4.57,2.47),(85,4.46,2.19),(86.9,4.22,1.78)]],14,.77,'x')
  section('strap',[(x*s,0,143,a,b) for x,a,b in [(73,5.22,4.77),(74,5.3,4.8),(76,4.98,4.2),(77.2,4.5,3.8)]],14,.84,'x')
  pad('trim',(75*s,-.52,147.38),(2.37,5.67,.88),.34)
  for j,(name,pts) in enumerate(fingers(s)):
   pts=list(map(V,pts));r=[1.04,1.08,1.01,.92,1.34][j]
   for t in range(3):
    p,q=pts[t:t+2];b=name+str(t+1)+l
    tube(c,[p.lerp(q,-.095),p.lerp(q,.15),p.lerp(q,.78),p.lerp(q,1.055)],[r*.87,r,r*.96,r*(.69 if t==2 else .89)],8,b)
    if not t:oval('trim' if glove==2 else 'strap',p+(V((0,0,1.55))if j<4 else V((0,-.68,.65))),(1.59,r,.99),8,5,b)
    r*=.94
  if glove==2:pad('steel',(83*s,0,145.33),(4.32,7,.86),.39,n=3)
  if glove==3:
   for k in range(4):bar('straw',(79*s,-3+k*1.6,145.67),(85*s,-2+k*1.6,145.02),.19,5)
  part('Boot'+str(boot)+l,'Foot'+l)
  a=s*10;g=1.09 if boot==2 else 1
  def sole(x,y,z,t,i):return x,y,z+.91*ramp((-y-14)/6)**2
  section('black',[(z,a,-6,w*g,d)for z,w,d in [(0,5.37,13.66),(.52,5.91,14.25),(2.62,6.1,14.38),(3.2,6,14.27)]],20,.54,func=sole)
  for y in range(-17,7,3):pad('dark',(a,y,.76+.75*ramp((-y-14)/6)),(11*g,1.86,1.51),.35)
  section('boot' if boot==1 else 'trim' if boot==2 else 'field',[(z,a,y,w*g,d)for z,y,w,d in [(2.64,-6,5.88,14.1),(4.66,-6,5.96,14),(6.53,-5.8,5.83,13.58),(7.76,-4.42,5.64,11.65),(9.35,-2.25,5.14,9.25),(11.1,-.6,5.27,7.83),(13,0,5.46,7.35),(17,0,5.82,7.42),(20,0,6.4,7.7),(21,0,6.72,7.8)]],20,.75,func=sole)
  section('strap',[(z,a,0,6.86*g,8.1)for z in [17.52,20.58]],14,.75)
  for j in range(5):
   y=-7.36-4*exp(-j);z=8.62+1.88*j
   for k in [-1,1]:bar('black' if boot==1 else 'web',(a+2.7*k,y,z),(a-2.71*k,y+.63,z+1.46),.244,5)
  if boot==3:
   for j in range(3):tube('straw',[(a-5,-5,13+j*2),(a,-8.23,14+j*2),(a+5,-5,15+j*2)],.33,5)
def rigkit():
 g=build
 part('Belt','Hips')
 section('strap',[(z,0,0,x*g,y*g)for z,x,y in [(95,18.48,13),(96,18.76,13.41),(100,18.11,13.21),(101,17.69,12.85)]],24,.8)
 pad('gold' if vip else 'trim',(0,-13.62*g,98),(7,1.79,4.5),.45)
 pad('strap',(0,-14.48*g,98),(5,.43,2.72))
 for s,l in sides:
  for j in range(2 if not vip else 1):
   a=1.27-j*.45
   pad('web' if not vip else 'boot',(s*19*g*sin(a),-15*g*cos(a),97.44),(6,5.1,9.6),.8,(0,0,s*a))
   pad('field' if not vip else 'boot',(s*20.7*g*sin(a),-17*g*cos(a),100.13),(6.25,2.6,4),.74,(0,0,s*a))
 if vip:
  part('Gorget','Torso')
  for s,l in sides:
   pad('patch',(s*12,0,148),(11,6,1.5),.5,(0,.14*s,0))
   for j in range(3):pad('gold',(s*(8+j*2),0,149.39-.24*j),(.8,5.46,.5),.2)
   tube('gold',[(s*8,-7,150),(s*6.3,-11.7,144),(0,-14.3,132)],.28)
   pad('navy',(s*10,-12.56,130),(13,3,12),.83,(0,0,.26*s))
   pad('trim',(s*10,-13.89,133),(13,1,4),.38,(0,0,.26*s))
  for i in range(7):bar('gold',(0,-14.05,139-i*5),(0,-14.94,139-i*5),.61,10,trunk)
  for j in range(8):pad(['patch','ivory','gold','lens'][j%4],(7+1.55*(j%4),-14,139-1.4*(j//4)),(1.45,1.19,1.3))
  return
 part('Carriage'+str(vest),'Torso')
 col='field' if vest<=2 else 'trim'
 for s,l in sides:
  tube('strap',[(s*10,-13*g,137),(s*11,-10*g,145),(s*11,0,149.1),(s*11,10*g,145),(s*11,13*g,135)],3.57,10)
  pad('web',(s*10,-13.2*g,141.3),(7.4,4.37,8.82),1.16,(-.4,0,0))
  pad('trim',(s*10,-15.62*g,141.3),(7.56,1.62,3.1),.44,(-.4,0,0))
 if vest!=2:
  section(col,[(z,0,0,w*g,d*g)for z,w,d in [(106,17.35,12.65),(108,18.2,14),(112,18.5,14.16),(119,18.6,14.65),(127,20,15.23),(133,20.22,15.61),(137,18.2,14.86),(140,15,14.53)]],24,.61)
  pad('pack' if vest==1 else 'dark',(0,-14.72*g,125),(30,3.61,30),1.7,n=4)
  for j in range(5):
   pad('web' if vest!=4 else 'trim',(0,-16.64*g,113+j*4.2),(30.2,.79,2.2))
   for a in range(-12,13,4):pad('strap',(a,-17.04*g,113+j*4.2),(.46,.42,2.32),.13)
  pad('dark',(0,-16.82*g,135),(16,.94,4.7))
  for t in [-1,1]:bar('ivory' if vest==1 else 'web',(t*3.2,-17.53*g,136.3),(0,-17.54*g,133.77),.49,5)
  if vest>2:
   for s,l in sides:
    pad('trim',(s*17.2*g,-10*g,124),(7,7,22),2,n=3)
    if heavy:
     part('Pauldrons'+l,'UpperArm'+l)
     for j in range(2):
      section('dark' if j else 'trim',[(s*(19+j*8+x),0,143,10.83*r,10.49*r)for x,r in [(0,.79),(1,.98),(6,1),(9,.94)]],14,.7,'x')
   part('Guard','Torso')
   section('strap',[(142,0,0,16*g,13.3),(148,0,0,15,12.42),(151,0,0,12,11)],22,.71)
 else:
  for s,l in sides:
   tube('web',[(s*10,-14,143),(s*12,-13,133),(s*10,-13,122),(s*14,-10,111)],2.38,8)
  section('field',[(z,0,0,18,14.1)for z in [113,122]],18,.71)
 part('Pouches','Torso')
 num=[0,4,3,4,5][vest]
 for j in range(num):
  x=(j-(num-1)*.5)*7.42;y=-(17.47 if vest==2 else 19.44)*g+.009*x*x
  z=118+(j%2)*.8;rot=(0,0,.018*x)
  pad(col,(x,y,z),(7.24,6,14.63),1.05,rot,3)
  pad('web' if vest!=3 else 'strap',(x,y-2.83,z+3.05),(7.12,1.93,7.37),.72,rot)
  pad('strap',(x,y-3.8,z+2.7),(2.43,.63,8.44),.23,rot)
  bar('trim',(x,y-4.24,z+.38),(x,y-4.68,z+.38),.64,7)
 part('Pack'+str(pack),'Torso')
 w=[0,26,20.35,36][pack];d=[0,14,10,21][pack];h=[0,34,26,45][pack];Y=13.58*g+d/2
 section('pack' if vest<3 else 'strap',[(128+h*z,0,Y,w*.5*r,d*.5*t)for z,r,t in [(-.5,.74,.74),(-.43,.96,.97),(-.24,1,1),(.29,1,1),(.45,.93,.91),(.5,.77,.65)]],16,.5)
 pad(col,(0,Y+d*.48,124),(w*.87,7,h*.59),2.11,n=3)
 for z in [119,124,129]:pad('web',(0,Y+d*.48+3.38,z),(w*.81,1,2.03))
 for s,l in sides:
  pad('strap',(s*w*.26,Y+d*.5+3.39,126),(2.48,1.24,h*.63))
  pad('trim',(s*w*.26,Y+d*.5+4,124),(3.37,1.34,3.55))
  pad('field',(s*w*.48,Y,124),(5,10,h*.58),1.35)
 tube('strap',[(-5,Y,127+h*.47),(-4,Y,130+h*.51),(4,Y,130+h*.51),(5,Y,127+h*.47)],.85,6)
 part('Transceiver','Torso')
 pad('trim',(-w*.51,Y-2,139),(6.5,6.3,13.64),.96)
 bar('dark',(-w*.51,Y-2,145),(-w*.51-3,Y+2,167 if not sn else 154),[.64,.23],7)
 for j in range(4):pad('black',(-w*.51-3.2,Y-2,141-j*1.53),(.6,4,.69))
 tube('black',[(-w*.51,Y-2,142),(-15,11,148),(-13,3,151),(-13,-9,148),(-11,-16,138)],.38)
 if sn:
  for j in range(4):bar('straw',(-w*.51-3.35,Y-5,136+j*2),(-w*.51-3.35,Y+1,137+j*2),.42)
def headgear():
 part('Helmet'+str(hat),'Head')
 if hat in (1,2,3,5):
  h=1.12 if heavy else 1.05 if hat==2 else 1
  def helmet(x,y,z,a,j):
   return x,y,z+((2.83+hat*.13)*cos(a)-.73*sin(3*a)**2)*(1-j/8)
  section('trim' if hat!=1 else 'field',[(z,0,-.45,w*h,d*h)for z,w,d in [(169.02,10.13,12.41),(169.48,10.57,12.76),(171.18,10.53,12.57),(173.85,10.38,12.3),(176.81,9.3,11.23),(179.74,7.65,9.7),(181.39,5.4,7.58),(182.16,3.15,3.88),(182.43,.76,1.4)]],32,.86,func=helmet)
  section('strap',[(z,0,-.45,10.68*h,12.84*h)for z in [169.35,170.66]],32,.86,func=lambda x,y,z,a,j:helmet(x,y,z,a,0))
  pad('dark',(0,-12.74*h,175.8),(6.7,2.37,6.6),.93,(-.29,0,0))
  pad('steel',(0,-14*h,175.62),(4.3,1.26,4.21),.56)
  for s,l in sides:
   pad('trim',(s*10.15*h,0,173),(2.38,13.21,3.85),.87)
   for j in range(5):pad('black',(s*11.26*h,j*2.1-4.22,173),(.37,1.1,2.3))
   tube('strap',[(s*8.87,-5,170),(s*8.04,-4.6,162),(s*6,-5,157.96),(s*2,-7,155)],.86)
   part('Comms'+l,'Head')
   oval('black',(s*9,-.15,165.46),(2.65,4.47,5.14),14,8)
   section('web' if hat==1 else 'trim',[(s*x,-.3,165.58,w,r)for x,w,r in [(9.21,3.7,4.12),(11.7,4,4.55),(12.42,3.34,3.67)]],12,.72,'x')
   tube('steel',[(s*11.8,0,174),(s*12.52,1,170),(s*12.74,0,165)],.39)
   part('Helmet'+str(hat),'Head')
  tube('trim',[(11.2,0,164),(11.2,-6,160),(7,-11,159),(2.72,-13,160.6)],.31)
  oval('black',(2.8,-13,160.6),(1.65,.84,.84),8,5)
  if hat==2:
   part('Optics','Head')
   pad('trim',(0,-15.36,178.19),(12.3,3.36,4.3),1)
   for s,l in sides:
    for z,w,d,r,c in [(177,180,0,2.75,'black'),(180,184,1,2.43,'trim'),(184,185,2,2.88,'dark'),(185,185.41,3,2.13,'lens')]:
     bar(c,(s*3.94,-16,z),(s*3.94,-16,w),r,12)
  if hat==5:
   for x in [-4,0,4]:tube('black',[(x,7,177),(x,3,182.2),(x,-6,181.5),(x,-11,177)],.95)
   bar('lens',(0,-15,175),(0,-15.72,175),1.46,10)
 elif hat in (4,6):
  section('patch' if vip else 'cam',[(z,shift,-.6,w,d)for z,shift,w,d in [(171,0,8.77,10.81),(173,0,9.14,11.1),(176,.22,9.49,11.33),(178,1.34,9.43,11.49),(180.3,1.88,7.14,9.29),(181,2.1,3.81,4.91)]],26,.78)
  section('boot',[(z,0,-.75,9.2,11.37)for z in (170.85,172.73)],24,.76)
  oval('black' if vip else 'field',(0,-11.72,171.23),(8.89,5.86,.64),20,6)
  pad('gold' if vip else 'trim',(0,-11.98,175.08),(4,1,3.97))
  if vip:
   for j in range(3):bar('gold',(-7,-10.04,172+j*.52),(7,-10.04,172+j*.52),.23)
 if mask:
  part('Veil'+str(mask),'Head')
  section('field' if sn else 'dark',[(z,0,y,w,r)for z,y,w,r in [(153,0,7.69,8.7),(155,-1.7,8.44,10.1),(158,-2.3,8.5,10.35),(161,-2.36,8.51,11.44),(163.9,-2.71,8.32,11.2)]],22,.8,func=lambda x,y,z,a,j:(x,y,z+.68*cos(a*3+j)*.52))
  for j in range(3):
   tube('strap' if mask!=3 else 'black',[(x,-13.76+j*.32+.064*x*x,162.77-j*2.06+.023*x*x)for x in range(-8,9,2)],.36,5)
  if mask==3:
   pad('trim',(0,-13.5,160.4),(10.6,4.2,7.2),1.89,n=3)
   for x in range(-3,4):pad('black',(x,-15.62,160.57),(.48,.6,4.12))
   for s,l in sides:bar('steel',(s*5,-10,159),(s*7,-13.47,159),2.21,10)
 if gog:
  part('Visor'+str(gog),'Head')
  for s,l in sides:
   x=s*4.14;w=4.74 if gog!=2 else 5.13
   for c,y,a,h in [('black',-10.95,w,3.55),('lens',-12,w-.54,2.74)]:
    oval(c,(x,y,166.93),(a,2.06,h+(gog==2)),16,8)
   pad('strap',(s*8.44,-6,167),(2.27,9.7,3.47),.86)
  pad('trim',(0,-12.2,167.34),(2.74,1.68,3.37))
  if gog==3:bar('amber',(-7.6,-13.01,168.34),(7.6,-13.01,168.34),.24)
def prop():
 # Game-only external silhouette. The rigid root follows the animated Grip marker.
 part('Carbine','Grip')
 for z,y,xlen,dep,h,c in [(127,-37,6.5,32,8,'trim'),(128,-65,5.4,31,6,'field'),(126,-17,5,18,5,'black'),(124,-10,5.7,12,9,'strap'),(124,-5,6,2,12,'dark'),(121,-33,4.8,6,11,'boot'),(118,-46,5,8,12,'dark'),(131,-44,4,28,1.4,'black')]:
  pad(c,(0,y,z),(xlen,dep,h),.68)
 stop=-112 if sn else -93
 bar('steel',(0,-78,128),(0,stop,128),1.53,12)
 bar('black',(0,stop+4,128),(0,stop,128),2.23,12)
 for y in range(-75,-51,3):pad('strap'if sn else 'trim',(0,y,128),(5.77,1.28,6.61),.52)
 if sn:
  bar('black',(0,-34,135),(0,-63,135),2.04,12)
  bar('field',(0,-52,135),(0,-64,135),[2.1,3.82],12)
  bar('lens',(0,-64,135),(0,-64.2,135),3.17,12)
  for y in range(-58,-37,4):bar('web',(0,y,135),(0,y-1,135),2.65,10)
 else:pad('dark',(0,-39,133.7),(5.2,8,5),1.5)
def buildparts():
 global source
 source=[]
 for (name,m),(verts,fs,uvs,weights,softs)in parts.items():
  if not fs:continue
  mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],fs);mesh.update()
  assert not mesh.validate(),name
  mesh.materials.append(mat(m));uv=mesh.uv_layers.new(name='UVMap')
  for u,c in zip(uv.data,uvs):u.uv=c
  for p,v in zip(mesh.polygons,softs):p.use_smooth=v and len(p.vertices)<=4
  bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free()
  o=bpy.data.objects.new(name,mesh);scene.collection.objects.link(o);o.parent=rig
  gr={}
  for i,w in enumerate(weights):
   for k,v in w.items():
    if v<1e-6:continue
    if k not in gr:gr[k]=o.vertex_groups.new(name=k)
    gr[k].add([i],v,'REPLACE')
  o.modifiers.new('Skeleton','ARMATURE').object=rig;source.append(o)
def select(obs):
 bpy.ops.object.select_all(action='DESELECT')
 for o in obs:o.select_set(True)
 bpy.context.view_layer.objects.active=obs[0]
def export(path,obs):
 select([rig]+obs)
 bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,add_leaf_bones=False,bake_anim=False,apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',path_mode='RELATIVE',mesh_smooth_type='OFF')
def count(o):return sum(len(p.vertices)-2 for p in o.data.polygons)
def reduce(o,ratio):
 if ratio>=.998:return
 select([o]);md=o.modifiers.new('Surface','DECIMATE');md.ratio=max(.012,min(ratio,1));md.use_collapse_triangulate=True
 bpy.ops.object.modifier_move_to_index(modifier=md.name,index=0)
 bpy.ops.object.modifier_apply(modifier=md.name)
def normalize(o):
 for v in o.data.vertices:
  w=sorted([(g.group,g.weight)for g in v.groups if g.weight>.0001],key=lambda a:-a[1])
  if not w:raise RuntimeError(o.name)
  total=sum(t for _,t in w[:4])
  if len(w)>4 or abs(total-1)>.00001:
   for n,(g,t) in enumerate(w):
    if n<4:o.vertex_groups[g].add([v.index],t/total,'REPLACE')
    else:o.vertex_groups[g].remove([v.index])
def deliver():
 raw=sum(count(o) for o in source)
 print('Source',raw,[(o.name,count(o))for o in source],flush=True)
 if 'check' in args:return
 if K=='Rifleman':export(A/'BaseBody'/'DressForm.fbx',[o for o in source if o.name.startswith(('Jacket','Trousers','Sleeve'))])
 export(A/'Heads'/(K+'_Head.fbx'),[o for o in source if o.name.startswith(('Portrait','Crop'))])
 # Editable source preserves the modules, game export batches by surface.
 select([rig]);bpy.ops.file.pack_all();bpy.ops.wm.save_as_mainfile(filepath=str(D/(K+'.blend')))
 export(A/'Equipment'/(K+'_Modules.fbx'),source)
 if "modules" in args:
  path=D/(K+".json");meta=json.loads(path.read_text());assert raw==meta["raw"]
  meta["modules"]=[ob.name for ob in source];path.write_text(json.dumps(meta,indent=2));return
 items=[];info={'modules':[o.name for o in source],'raw':raw,'levels':[]}
 for level,goal in enumerate(([53800,23100,9270,2740] if sn else [48400,20700,8070,2440])):
  use=[o for o in source if not (o.name.startswith('Fringe') and level>0 or o.name.startswith('Scrim') and level!=1)]
  if level>=2:use=[o for o in use if not o.name.startswith(('Insignia','Elbow','Crop','Transceiver'))]
  if level>=3:use=[o for o in use if not o.name.startswith(('Cargo','Pouches','Comms','Knees','Belt','Vines'))]
  ratio=min(1,goal/sum(map(count,use)))
  subset=[]
  for tag in ('Cloth','Kit','Scrim','Carbine'):
   group=[]
   for ob in use:
    label='Carbine' if ob.name=='Carbine' else ob.data.materials[0].name
    if tag!=label:continue
    o=ob.copy();o.data=ob.data.copy();scene.collection.objects.link(o);group.append(o)
   if not group:continue
   select(group)
   if len(group)>1:bpy.ops.object.join()
   o=group[0];o.name=K+'_'+tag+'_D'+str(level);o.data.name=o.name
   reduce(o,ratio)
   if level:
    # collapse leaves duplicate faces inside fully decimated closed details
    bm=bmesh.new();bm.from_mesh(o.data)
    bmesh.ops.triangulate(bm,faces=list(bm.faces))
    seen=set();discard=[]
    for f in bm.faces:
     key=frozenset(f.verts)
     if key in seen or f.calc_area()<1.e-11:discard.append(f)
     seen.add(key)
    bmesh.ops.delete(bm,geom=discard,context='FACES_ONLY')
    bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS')
    bm.to_mesh(o.data);bm.free();o.data.update()
   normalize(o)
   subset.append(o)
  cnt=sum(map(count,subset))
  print('LOD',level,cnt,flush=True);info['levels'].append(cnt)
  items.extend(subset)
 export(A/'Enemies'/(K+'.fbx'),items)
 (D/(K+'.json')).write_text(json.dumps(info,indent=2))
if __name__=='__main__' and 'ornaments' not in args:
 uniform_body();portrait();extremities();rigkit();headgear();prop();g=build;num=[0,4,3,4,5][vest];exec((D/'trim.py').read_text())
 if sn:exec((D/'mantle.py').read_text())
 buildparts();deliver()
