import bpy,sys,os,math,random
from mathutils import Vector as V
from pathlib import Path
src=Path(__file__).resolve().parent
out=Path(sys.argv[sys.argv.index('--')+1]).resolve()
model=Path(bpy.data.filepath).stem
mini=model in ('Vortex','Falcon')
s=bpy.context.scene;s.render.engine='CYCLES';s.cycles.use_denoising=False;s.cycles.samples=int(os.getenv('SAMPLES','6'));s.cycles.max_bounces=2;s.cycles.transparent_max_bounces=8
s.render.resolution_percentage=100;s.render.resolution_x=int(os.getenv('PX','800'));s.render.resolution_y=round(s.render.resolution_x*.60)
s.render.image_settings.file_format='JPEG';s.render.image_settings.quality=94
s.view_settings.look='AgX - Medium High Contrast';s.render.use_persistent_data=True
s.world=bpy.data.worlds.new('Garage');s.world.use_nodes=True;bg=s.world.node_tree.nodes['Background']
bg.inputs[0].default_value=(.62,.71,.79,1)
def aim(o,p):o.rotation_euler=(V(p)-o.location).to_track_quat('-Z','Y').to_euler()
def light(p,size,rgb):
 a=bpy.data.lights.new('Strip','AREA');a.color=rgb;a.size=size;a.shape='DISK'
 o=bpy.data.objects.new('Strip',a);s.collection.objects.link(o);o.location=p;aim(o,(0,0,.78));return a
lights=[light((-4,3,6),4.6,(1,.86,.72)),light((3,-4,5),3,(.6,.8,1)),light((0,0,7),4,(.85,.94,1)),light((0,-.097,1.482),.7,(1,.84,.64))]
cam=bpy.data.cameras.new('Drive');o=bpy.data.objects.new('Drive',cam);s.collection.objects.link(o);s.camera=o;cam.clip_start=.018
bpy.ops.mesh.primitive_plane_add(size=200);floor=bpy.context.object
mat=bpy.data.materials.new('Slate');mat.use_nodes=True;bs=mat.node_tree.nodes['Principled BSDF'];floor.data.materials.append(mat)
bs.inputs['Roughness'].default_value=.48
p=V((0,0,.8 if mini else 1.018));k=.57 if mini else 1
v=bpy.data.objects['CabView'].location
shots={'front':(p+V((0,8,.79))*k,p,52),'rear':(p+V((0,-8,1.44))*k,p,52),'side':(p+V((-10,0,.68))*k,p,57),'hero':(p+V((-5.75,6.66,2.38))*k,p,48),'inside':((.063,-.765,1.524) if not mini else (.417,-.759,1.68),(-.067,.44,1.12) if not mini else (0,.31,.92),18 if not mini else 28),'driver':(v,(-.453 if not mini else 0,1.062,1.022 if not mini else .835),16 if not mini else 24),'night':(p+V((4.39,6.9,1.2))*k,p,43),'field':(p+V((-6.27,6.19,1.27))*k,p,41)}
def landscape():
 random.seed(43)
 root=src.parent/'LivingWorld'
 for pack in ['Grove','Floor']:
  with bpy.data.libraries.load(str(root/(pack+'.blend'))) as (a,b):
   b.objects=[n for n in a.objects if n.endswith('_L1')]
  for o1 in b.objects:
   for j in range(3 if pack=='Grove' else 6):
    a=random.uniform(-1.5,2.5);rad=random.uniform(5,20) if pack=='Grove' else random.uniform(3.4,12)
    copy=o1.copy();s.collection.objects.link(copy);copy.location=(rad*math.cos(a),-rad*math.sin(a),-.13 if pack=='Grove' else -.01);copy.rotation_euler[2]=a
 for im in bpy.data.images:
  if im.source=='FILE' and 'Folio' in im.name:im.filepath=str(src.parents[1]/'Assets/_Game/LivingWorld/Resources/Living/Folio.png')
 bs.inputs[0].default_value=(.156,.104,.052,1)
 noise=mat.node_tree.nodes.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=1754
 bump=mat.node_tree.nodes.new('ShaderNodeBump');bump.inputs['Distance'].default_value=.045
 mat.node_tree.links.new(noise.outputs[0],bump.inputs['Height']);mat.node_tree.links.new(bump.outputs[0],bs.inputs['Normal'])
def setup(key):
 for g in ['L0_GripL','L0_GripR']:
  obj=bpy.data.objects[g];obj.hide_render=key!='driver';obj.hide_set(key!='driver')
 eye,target,cam.lens=shots[key];o.location=eye;aim(o,target);night=key=='night'
 bg.inputs[1].default_value=.089 if night else .86
 for a,power in zip(lights,[1040,1050,661,32 if key in ('driver','inside') and not mini else 0]):a.energy=power*(.104 if night else 1)
 bs.inputs[0].default_value=(.049,.056,.067,1) if night else (.127,.149,.156,1)
 if key=='field':landscape()
 for nm in ['Speed','RPM']:
  b=bpy.data.objects.get('L0_'+nm)
  if b:b.rotation_euler.y=-1.14 if nm=='Speed' else -.51
 bpy.data.materials['Beam'].node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value=1.4
 if night:
  bpy.data.materials['Beam'].node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value=12
  for x in ([-.78,.78] if not mini else [0]):
   a=light((x,2.69 if not mini else 1.24,.928),.56,(1,.85,.64));a.energy=155
   ob=next(q for q in s.objects if q.data==a);aim(ob,(x,6,0))
def render(suffix):
 s.render.filepath=str(out/(model+'-'+suffix+'.jpg'));bpy.ops.render.render(write_still=True)
for view in sys.argv[sys.argv.index('--')+2:]:
 if view!='motion':setup(view);render(view);continue
 setup('hero')
 for i in range(40):
  phase=math.pi*i/20
  for b in s.objects:
   if not b.name.startswith('L0_'):continue
   if 'Wheel' in b.name or 'Strut' in b.name:
    b.location.z=[.436,.414,.468,.327,.345][['Ranger','Titan','Nomad','Vortex','Falcon'].index(model)]+.068*math.sin(phase*2+(.4 if 'F' in b.name else 1.7))
    if 'Wheel' in b.name:b.rotation_euler.x=-phase*2;b.rotation_euler.z=.47*math.sin(phase) if 'F' in b.name else 0
   if b.name=='L0_Steering':b.rotation_euler.y=.73*math.sin(phase)
   if 'Grip' in b.name:
    from mathutils import Matrix
    pivot=bpy.data.objects['L0_Steering'].location
    if 'base' not in b:b['base']=list(b.location)
    b.location=pivot+Matrix.Rotation(.73*math.sin(phase),3,'Y')@(V(b['base'])-pivot);b.rotation_euler.y=.73*math.sin(phase)
   if b.name in ('L0_DoorL','L0_PaneL'):b.rotation_euler.z=-.61*(1-math.cos(phase))
  if i==22:setup('driver')
  render('%03d'%i)
