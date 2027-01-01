# blender -b Library.blend -t 2 -P Scene.py -- /path/to/Operations
import bpy as b,sys,json,math,random
from pathlib import Path
from mathutils import Vector
folder=Path(sys.argv[-1]);w=json.loads((folder/'data/op0.json').read_text())
n=w['n'];s=n+1;step=w['size']/n
lib={o.name:o for o in b.data.objects}
for o in lib.values():o.hide_render=True
sc=b.context.scene
def mat(name,color):
 m=b.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True
 p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=m.diffuse_color;p.inputs['Roughness'].default_value=.8
 return m
def point(i):return ((i%s-n/2)*step,(i//s-n/2)*step,w['h'][i]*.01)
def geo(name,vs,fs,materials):
 mesh=b.data.meshes.new(name);mesh.from_pydata(vs,[],fs);mesh.update()
 ob=b.data.objects.new(name,mesh);sc.collection.objects.link(ob)
 for m in materials:mesh.materials.append(m)
 return ob
def add(key,i,scale):
 obj=lib[key+'_D1'];new=b.data.objects.new(key,obj.data);sc.collection.objects.link(new)
 new.location=point(i);new.scale=(scale,)*3
 return new
r=random.Random(int(w['seed']))
earth=[mat('Field'+str(i),(.20+i*.019,.175+i*.018,.056+i*.009)) for i in range(9)]
road=mat('Road',(.37,.27,.16));water=mat('River',(.036,.19,.26))
v=[point(i) for i in range(s*s)]
fs=[(i,i+1,i+s+1,i+s) for i in range(len(v)-s) if i%s<n]
field=geo('Valley',v,fs,earth)
for f in field.data.polygons:
 f.material_index=max(0,min(8,(w['cover'][f.vertices[0]]-53)//18));f.use_smooth=True
geo('River',[(x,y,(i//s)*.06-.09) for i,(x,y,z) in enumerate(v)],[face for face in fs if any(w['water'][i] for i in face)],[water])
v=[];fs=[]
for i,t in enumerate(w['road']):
 if not t:continue
 for j in [i+1,i+s]:
  if j>=s*s or not w['road'][j]:continue
  width=[0,.95,2,3.6][min(t,w['road'][j])];x=width if j-i==s else 0;y=0 if x else width
  a,c=Vector(point(i)),Vector(point(j));u=Vector((x,y,0));up=Vector((0,0,.32))
  idx=len(v);v.extend([a-u+up,a+u+up,c+u+up,c-u+up]);fs.append((idx,idx+1,idx+2,idx+3))
geo('Routes',v,fs,[road])
blocked=set()
for i,k,t in w['buildings']:
 key=['Cottage','PostOffice','Granary','Foundry','Store','Station','Barracks','Cave','Cave','Chapel','Mill','Lodge'][k];size=lib[key+'_D1'].dimensions
 add(key,i,6.8/max(size[0],size[1]));blocked.add(i)
for i,cover in enumerate(w['cover']):
 if i in blocked or w['road'][i] or w['water'][i] or r.random()>cover*6/2600:continue
 ob=add(r.choice(['Aspen','Larch','Maple','Oak','Fir','Birch']),i,r.uniform(.62,.92));ob.rotation_euler.z=r.random()*6.28
b.ops.object.light_add(type='SUN');sun=b.context.object;sun.data.energy=3.5;sun.data.angle=.085;sun.rotation_euler=(.55,-.83,-.4)
sc.world=b.data.worlds.new('Atmosphere');sc.world.color=(.6,.69,.81)
sc.world.use_nodes=True
nt=sc.world.node_tree;bg=nt.nodes.get('Background')
path=nt.nodes.new('ShaderNodeLightPath'); mix=nt.nodes.new('ShaderNodeMixRGB')
mix.inputs[1].default_value=(.64,.7,.82,1);mix.inputs[2].default_value=(.018,.029,.038,1)
nt.links.new(path.outputs[0],mix.inputs[0]);nt.links.new(mix.outputs[0],bg.inputs[0])
rim=[]
for i in [*range(s),*[s*k+n for k in range(1,n)],*range(s*s-1,n*s-1,-1),*[s*k for k in range(n-1,0,-1)],0]:
 x,y,z=point(i);rim.extend([(x,y,z),(x,y,-18)])
geo('Edges',rim,[(i,i+1,i+3,i+2) for i in range(0,len(rim)-2,2)],[mat('Basalt',(.065,.046,.032))])
b.ops.object.camera_add();cam=b.context.object;sc.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=1420;cam.data.clip_end=4000
cam.location=(450,-1120,1240);cam.rotation_euler=(Vector((0,0,5))-cam.location).to_track_quat('-Z','Y').to_euler()
sc.render.engine='CYCLES';sc.cycles.samples=6;sc.cycles.max_bounces=2;sc.cycles.use_denoising=False
sc.render.resolution_x=1350;sc.render.resolution_y=1120;sc.render.resolution_percentage=100
sc.render.image_settings.file_format='JPEG';sc.render.image_settings.quality=91;sc.render.filepath=str(folder/'Blender-482951.jpg')
b.ops.render.render(write_still=True)
