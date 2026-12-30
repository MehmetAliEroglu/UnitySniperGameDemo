"""blender -b -t 2 --factory-startup --python-exit-code 1 -P build.py -- Grove"""
from math import *
import bpy,sys,random,json
from mathutils import Vector as V
from pathlib import Path
src=Path(__file__).resolve().parent
dest=src.parents[1]/'Assets/_Game/LivingWorld/Resources/Living'
group=sys.argv[-1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
mat=bpy.data.materials.new('Rowan • field atlas')
mat.use_nodes=True
N=mat.node_tree.nodes;L=mat.node_tree.links.new
tex=N.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(dest/'Folio.png'));tex.image.filepath='//../../Assets/_Game/LivingWorld/Resources/Living/Folio.png'
bs=N.get('Principled BSDF')
bs.inputs['Roughness'].default_value=.74
L(tex.outputs[0],bs.inputs[0]);L(tex.outputs['Alpha'],bs.inputs['Alpha'])
R=random.uniform
def radial(a,r,z=0):return V((cos(a)*r,sin(a)*r,z))
def start(seed):
 global verts,faces,uv
 verts=[];faces=[];uv=[]
 random.seed(seed)
def face(points,t):
 k=len(verts)
 verts.extend(points);faces.append(tuple(range(k,k+len(points))))
 if len(points)==4:coords=[(0,0),(1,0),(1,1),(0,1)]
 else:coords=[(.5+.48*cos(i*tau/len(points)),.5+.48*sin(i*tau/len(points))) for i in range(len(points))]
 uv.extend([((t%8+.021+.958*u)/8,1-(t//8+.979-.958*v)/4) for u,v in coords])
def quad(p,u,v,t):
 p=V(p);u=V(u)*.5;v=V(v)*.5
 face([p-u-v,p+u-v,p+u+v,p-u+v],t)
def box(p,d,t,a=0,b=0):
 x,y,z=d;u=radial(a,x);v=radial(a+pi/2,y*cos(b),y*sin(b));w=radial(a-pi/2,z*sin(b),z*cos(b));p=V(p)
 for m,n,q in [(u,v,w),(v,w,u),(w,u,v)]:
  for e in [-1,1]:quad(p+q*e*.5,m*e,n,t)
def connect(rings,t,cap=True):
 for a,b in zip(rings,rings[1:]):
  for j in range(len(a)):face([a[j-1],a[j],b[j],b[j-1]],t)
 if cap:face(rings[0][::-1],t);face(rings[-1],t)
def pipe(p,q,r,t,r2=None,n=7):
 p,q=V(p),V(q);w=(q-p).normalized();u=w.orthogonal().normalized();v=w.cross(u)
 connect([[pt+(u*cos(tau*k/n)+v*sin(tau*k/n))*s for k in range(n)] for pt,s in [(p,r),(q,r if r2==None else r2)]],t)
def peb(p,d,t,res=9,jit=.16,levels=5):
 x,y,z=d
 ribs=[R(1-jit,1+jit) for i in range(res)]
 rings=[]
 for m in range(levels):
  s=pi*(.04+.92*m/(levels-1));ring=[]
  for i in range(res):
   a=tau*i/res;r=sin(s)**.69*ribs[i]*R(1-jit*.48,1+jit*.48)
   ring.append(V(p)+V((x*r*cos(a),y*r*sin(a),z*(-cos(s)+R(-jit,jit)*.22))))
  rings.append(ring)
 connect(rings,t)
def finish(name,lod):
 nm=name+'_L'+str(lod)
 m=bpy.data.meshes.new(nm);m.from_pydata(verts,[],faces);m.update()
 l=m.uv_layers.new();l.data.foreach_set('uv',[q for p in uv for q in p])
 m.materials.append(mat)
 o=bpy.data.objects.new(nm,m);bpy.context.collection.objects.link(o)
 # Source view is an organised contact sheet. Export at a shared origin.
 o.location=((len(bpy.data.objects)-1)//4%8*14,(len(bpy.data.objects)-1)//32*14+lod*140,0)
def crown(p,r,t,k):
 for j in range(k):
  a=pi*j/k+R(-.22,.22)
  quad(p,radial(a,2*r),radial(a+pi/2,R(-1.6,1.6)*r,R(1.1,2)*r),t)
def tree(i,l,shrub=False):
 fir=i>=10 and not shrub
 h=(.66+i*.085) if shrub else (6.8+i%5*1.42+(1.2 if fir else 0))
 w=h*(.21 if fir else (.23+.045*(i%3))) if not shrub else h*.81
 col=6 if fir else (5+i%3 if shrub else 1+i%5)
 if l==3:
  for a in [0,pi/2]:quad((0,0,h*.5),radial(a,w*3),V((0,0,h)),15 if fir else 14)
  return
 lean=radial(R(0,tau),h*.058)
 def trunk(s):return lean*s*s+V((0,0,s*h))
 thick=h*(.014+.002*(i%4))
 for j in range(4):
  pipe(trunk(j*.25-.005),trunk((j+1)*.25),thick*(1.15-.23*j),0,thick*(.89-.23*j),[10,6,4][l])
 if l==0 and not shrub:
  for j in range(6):pipe(trunk(.076),radial(j*1.03,.62,-.11),thick*.55,0,.038)
 count=12 if shrub else 32 if fir else 23
 for j in range(count):
  s=.01+(.84*j/count) if shrub else .2+.76*j/count
  a=j*2.4+i
  rad=w*(1.21-s if fir else (1-abs(s-.52)**1.8*2.8))*R(.67,1.13)
  p=trunk(s);end=p+radial(a,rad,h*(.028 if fir else .116))
  elbow=p+radial(a+.17,.58*rad,h*(-.01 if fir else .045))
  c=w*R(.39,.71)*(1.33-s if fir else .94)
  if l<2:
   pipe(p,elbow,thick*.48,0,thick*.22,5)
   if l==0:
    pipe(elbow,end,thick*.24,0,.012,5)
    pipe(elbow,elbow+radial(a+.88,.45*rad,.08*h),thick*.18,0,.008,4)
  if l==2 and j%2:continue
  crown(end,c*(1.32 if l==2 else 1),col,[4,3,2][l])
  if l==0:crown(elbow,c*.8,col,3)
def flora(kind,i,l):
 if kind in ['Tree','Shrub']:tree(i,l,kind=='Shrub')
 elif kind in ['Grass','Flower','Ivy']:
  h=.26+i*.035
  for j in range([6,4,2,1][l]):
   a=2.4*j
   quad(radial(a,.12,h*.47),radial(a+pi/2,h*1.66),radial(a,h*.36,h),8+i%2)
  if kind=='Flower':
   for j in range(4-l):
    p=radial(j*2.4,.19,h*1.12)
    pipe((0,0,0),p,.009,13,.006,4)
    for k in range(6 if l==0 else 3):quad(p+radial(k*1.05,.037),radial(k*1.05,.062,.032),radial(k*1.05+pi/2,.046),[10,12,28,29][i%4])
 elif kind=='Rock':
  d=(R(1,2),R(.7,1.5),R(.58,1.73))
  for j in range([3,2,1,1][l]):
   peb((j*d[0]*.47,j*.17,.27-j*.18),[v*(1-j*.23) for v in d],22+i%2,[13,9,6,4][l],.31,[6,4,4,3][l])
 elif kind in ('Stump','Log'):
  p=V((0,0,-.12 if kind=='Stump' else .18));q=radial(i,0,.52+i*.05) if kind=='Stump' else radial(i,2.19+i*.12,.06)
  t=.19+.017*i
  pipe(p,p+q,t,0,t*.82,13-3*l);pipe(p+q,p+q*1.018,t*.74,18,t*.7,10-l)
  for a in range(6-l):pipe(p+q*.32,p+radial(a,.49,.11 if kind=='Stump' else .45),t*.39,0,.03,5)
 elif kind=='Cap':
  for j in range(4-l):
   p=radial(j*2,.16);pipe(p,p+V((0,0,.18)),.027,28);peb(p+V((0,0,.18)),(.107,.107,.065),30,7,.05,4)
 else:
  for j in range(10-3*l):
   p=radial(j*2.4,R(.04,.44),.042)
   if kind=='Twig':pipe(p,p+radial(j,.33,.02),.021,17,.006,4)
   else:peb(p,(.15,.086,.052 if kind!='Litter' else .014),dict(Pebble=22,Moss=13,Litter=11)[kind],5,.21,3)
if group in ['Grove','Floor']:
 counts={'Tree':15,'Shrub':12,'Rock':20} if group=='Grove' else {'Grass':15,'Flower':10,'Log':8,'Stump':8,'Cap':1,'Moss':1,'Ivy':1,'Litter':1,'Twig':1,'Pebble':1}
 for kind,count in counts.items():
  for i in range(count):
   for l in range(4):
    start(kind+str(i));flora(kind,i,l);finish(kind+(str(i) if count>1 else ''),l)
else:exec((src/'village.py').read_text())
bpy.ops.wm.save_as_mainfile(filepath=str(src/(group+'.blend')),compress=True)
for o in bpy.data.objects:o.location=(0,0,0)
for nm,p in [('North',(0,1,0)),('Up',(0,0,1))]:
 o=bpy.data.objects.new(nm,None);bpy.context.collection.objects.link(o);o.location=p
file=str(dest/(group+'.fbx'))
bpy.ops.export_scene.fbx(filepath=file,use_mesh_modifiers=False,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=file,use_anim=False)
report={}
for o in bpy.data.objects:
 if o.type!='MESH':continue
 m=o.data
 assert m.uv_layers and m.materials and len(m.vertices)>0 and all(isfinite(x) for v in m.vertices for x in v.co)
 assert all(isfinite(x) and -.001<=x<=1.001 for p in m.uv_layers[0].data for x in p.uv)
 m.calc_loop_triangles();report[o.name]=len(m.loop_triangles)
assert 'North' in bpy.data.objects and 'Up' in bpy.data.objects
(src/(group+'.json')).write_text(json.dumps(report,indent=1,sort_keys=True))
print('VERIFIED',group,len(report),sum(report.values()))
