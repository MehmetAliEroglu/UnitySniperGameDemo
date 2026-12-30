"""Blender Cycles scenes from the exported C# reference, one view per process."""
import bpy,sys,math,json,random,os
from mathutils import Vector as V
from pathlib import Path
src=Path(__file__).resolve().parent
data,out,shot=sys.argv[-3:];w=json.load(open(data));n=w['n'];s=n+1
random.seed(93)
def height(x,y):
 u=(x+500)*n/1000;v=(y+500)*n/1000
 i=int(u)+s*int(v);a=u%1;b=v%1;h=w['height']
 return .01*(h[i]*(1-a-b)+h[i+1]*a+h[i+s]*b if a+b<1 else h[i+1]*(1-b)+h[i+s]*(1-a)+h[i+s+1]*(a+b-1))
def ground(x,y,h):return (x,y,height(x,y)+h)
town=((-259.5,337,20.98),(-250,354,24.5),25)
views={'01-map':((0,-611,789),(0,0,36),33),'02-woods':(ground(-211,202,1.74),ground(-227,234,2.9),28),'03-town':town,'04-river':((-53,-80,5.41),(-33,-48,4.1),37),'05-valley':((262,-309,142),(-80,90,29),38),'06-room':((-335.97,111.88,11.97),(-331,114.99,11.54),19),'07-rain':((-279,330,21.95),(-291,354,24.65),34),'08-dusk':((-97,-123,29),(-24,2,18),43),'09-night':((-259,337,21.01),(-250,354,23),36),'10-scope':((-204,252,94),(-250,354,24),151)}
pos,target,lens=views[shot]
bpy.ops.wm.read_factory_settings(use_empty=True);scene=bpy.context.scene
scene.render.engine='CYCLES';scene.cycles.samples=int(os.getenv('SAMPLES','4'));scene.cycles.use_denoising=False
scene.cycles.max_bounces=1;scene.cycles.transparent_max_bounces=18
scene.render.resolution_percentage=100;scene.render.resolution_x=int(os.getenv('PX','900'));scene.render.resolution_y=int(scene.render.resolution_x*.59375)
scene.view_settings.look='AgX - Medium High Contrast'
scene.render.filepath=str(Path(out)/(shot+'.jpg'));scene.render.image_settings.file_format='JPEG';scene.render.image_settings.quality=93
camera=bpy.data.cameras.new('Field');cam=bpy.data.objects.new('Field',camera);scene.collection.objects.link(cam);scene.camera=cam
cam.location=pos;cam.rotation_euler=(V(target)-V(pos)).to_track_quat('-Z','Y').to_euler();camera.lens=lens;camera.clip_end=3200
night='night' in shot;dusk='dusk' in shot;rain='rain' in shot;room='room' in shot
sky=bpy.data.worlds.new('Overcast');sky.use_nodes=True;scene.world=sky
bg=sky.node_tree.nodes.get('Background');bg.inputs[0].default_value=(.048,.094,.203,1) if night else (.94,.39,.154,1) if dusk else (.67,.76,.89,1)
bg.inputs[1].default_value=.32 if night else .66 if rain else .52 if dusk else .91
def light(p,t,power,col,r=1):
 a=bpy.data.lights.new(t,t);a.energy=power;a.color=col;o=bpy.data.objects.new(t,a);scene.collection.objects.link(o);o.location=p
 if t=='SUN':a.angle=.115;o.rotation_euler=(1.43 if dusk else .87,0,2.68 if dusk else -.58)
 else:a.shadow_soft_size=r
 return o
light((0,0,0),'SUN',.28 if night else .48 if rain else 5.3,(.42,.59,1) if night else (1,.44,.16) if dusk else (1,.858,.66))
if room:light((-332.5,113.5,12.9),'POINT',275,(1,.71,.44),.48)
def material(n,c):
 m=bpy.data.materials.new(n);m.use_nodes=True
 b=m.node_tree.nodes.get('Principled BSDF');b.inputs[0].default_value=(*c,1)
 return m,b,m.node_tree.nodes,m.node_tree.links.new
def mesh(name,v,f,m):
 me=bpy.data.meshes.new(name);me.from_pydata(v,[],f);me.update();me.materials.append(m)
 o=bpy.data.objects.new(name,me);scene.collection.objects.link(o);return me
def noise(N,L,b,scale,dist):
 coord=N.new('ShaderNodeTexCoord');q=N.new('ShaderNodeTexNoise');q.inputs['Scale'].default_value=scale;L(coord.outputs['Object'],q.inputs['Vector'])
 bump=N.new('ShaderNodeBump');bump.inputs['Distance'].default_value=dist;L(q.outputs[0],bump.inputs['Height']);L(bump.outputs[0],b.inputs['Normal']);return q
if not room:
 m,b,N,L=material('Forest loam',(.18,.12,.07))
 v=[(i%s*1000/n-500,i//s*1000/n-500,(i//s*.06-1.1 if w['water'][i] else a*.01)) for i,a in enumerate(w['height'])]
 faces=[t for j in range(n) for i in range(j*s,j*s+n) for t in [(i,i+1,i+s),(i+1,i+s+1,i+s)]]
 me=mesh('Catchment',v,faces,m);col=me.color_attributes.new(name='Land',type='FLOAT_COLOR',domain='POINT')
 for i,p in enumerate(v):
  e=w['cover'][i]/255;z=p[2]
  c=(.063,.057,.05) if w['road'][i] else (.105,.103,.091) if z>37 else (.26-.155*e,.174-.059*e,.059-.023*e)
  col.data[i].color=(*c,1)
 a=N.new('ShaderNodeAttribute');a.attribute_name='Land'
 q=noise(N,L,b,1.75,.089)
 mix=N.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=.7;L(a.outputs['Color'],mix.inputs[1]);L(q.outputs[0],mix.inputs[2]);L(mix.outputs[0],b.inputs[0])
 b.inputs['Roughness'].default_value=.29 if rain else .82
 m,b,N,L=material('Runoff',(.032,.169,.17));b.inputs['Roughness'].default_value=.177;noise(N,L,b,1.34,.098)
 mesh('River',[(-500,-500,0),(500,-500,0),(500,500,5.76),(-500,500,5.76)],[(0,1,2,3)],m)
objects={}
for key in ['Village','Grove','Floor','Rooms','Street']:
 with bpy.data.libraries.load(str(src/(key+'.blend'))) as (a,b):b.objects=a.objects
 for obj in b.objects:
  objects[obj.name]=obj
for im in bpy.data.images:
 if im.source=='FILE':im.filepath=str(src.parents[1]/'Assets/_Game/LivingWorld/Resources/Living/Folio.png')
def spawn(key,p,angle,size,l):
 obj=objects[key+'_L'+str(l)].copy();scene.collection.objects.link(obj);obj.location=p;obj.rotation_euler[2]=-math.radians(angle);obj.scale=(size,)*3
for k,x,y,h,a,t in w['items']:
 p=V((x,y,h));d=(p-cam.location).length
 if room and d>18:continue
 if d>24 and (p-cam.location).normalized().dot((V(target)-cam.location).normalized())<(.67 if lens<66 else .958):continue
 if k.startswith(('Grass','Shrub','Flower','Cap','Moss','Ivy','Litter','Log','Stump','Twig','Pebble')) and d>61:continue
 if k.startswith('Rock') and d>285 and shot!='01-map':continue
 if k in ['Office','Store','Bath','Kitchen','Bedroom','Lounge'] and d>32:continue
 lod=0 if d<56 or lens>100 else 1 if d<127 else 2
 spawn(k,p,a,t,lod)
 if k=='Lamp' and night and d<85:light(p+V((0,-.75,4.31)),'POINT',460,(1,.46,.12),.38)
 if k in ['House','Farm','Flats','Chapel','Archive','Barn','Mill','Hangar','Ruin']:
  if not room:spawn('Door',p+V((-.94,-3.52,0)),0,1,0)
  if night and d<80:light(p+V((0,-1.5,2.16)),'POINT',347,(1,.58,.19))
# Ambient fill reproduces the unshadowed indirect component of the game shader.
if not room:
 path=sky.node_tree.nodes.new("ShaderNodeLightPath")
 mul=sky.node_tree.nodes.new('ShaderNodeMath');mul.operation="MULTIPLY"
 mul.inputs[1].default_value=bg.inputs[1].default_value
 sky.node_tree.links.new(path.outputs['Is Camera Ray'],mul.inputs[0]);sky.node_tree.links.new(mul.outputs[0],bg.inputs[1])
 for m in bpy.data.materials:
  if not m.use_nodes:continue
  b=m.node_tree.nodes.get("Principled BSDF")
  if not b:continue
  if b.inputs[0].is_linked:m.node_tree.links.new(b.inputs[0].links[0].from_socket,b.inputs['Emission Color'])
  else:b.inputs['Emission Color'].default_value=b.inputs[0].default_value
  b.inputs['Emission Strength'].default_value=.06 if night else .23 if dusk else .48 if rain else .25
if rain:
 m,b,N,L=material('Rain',(.66,.73,.79))
 verts=[];tris=[]
 for _ in range(3900):
  p=cam.location+V((random.uniform(-24,8),random.uniform(1,31),random.uniform(-6,13)))
  i=len(verts);verts.extend([p,p+V((.008,0,0)),p+V((.055,0,.264))]);tris.append((i,i+1,i+2))
 mesh('Rain',verts,tris,m)
# Composite depth haze, with an optical field stop for the scope view.
scene.view_layers[0].use_pass_z=True;scene.use_nodes=True;nodes=scene.node_tree.nodes;L=scene.node_tree.links.new;nodes.clear()
rl=nodes.new('CompositorNodeRLayers');final=nodes.new('CompositorNodeComposite')
fade=nodes.new('CompositorNodeMapRange');fade.use_clamp=True
fade.inputs[1].default_value=830 if 'map' in shot else 5;fade.inputs[2].default_value=1980 if 'map' in shot else 161 if rain else 913
fade.inputs[4].default_value=.61 if not night else .38
L(rl.outputs['Depth'],fade.inputs[0])
mix=nodes.new('CompositorNodeMixRGB');L(fade.outputs[0],mix.inputs[0]);L(rl.outputs[0],mix.inputs[1])
mix.inputs[2].default_value=(.011,.026,.064,1) if night else (.84,.341,.13,1) if dusk else (.43,.52,.61,1)
result=mix.outputs[0]
if lens>100:
 for a,b in [(.577,.577),(.0008,.577),(.577,.0008)]:
  mask=nodes.new('CompositorNodeEllipseMask');mask.mask_width=a;mask.mask_height=b
  mx=nodes.new('CompositorNodeMixRGB');L(mask.outputs[0],mx.inputs[0])
  mx.inputs[1].default_value=mx.inputs[2].default_value=(.004,.005,.006,1);L(result,mx.inputs[2 if a==b else 1]);result=mx.outputs[0]
L(result,final.inputs[0])
bpy.ops.render.render(write_still=True)
