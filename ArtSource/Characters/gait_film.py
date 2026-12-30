"""Blender contact sheets in motion. Render imported animation and mesh, never edit the model."""
import sys,os,math
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from photo import *
from gait import PROFILES
work=Path(args[1])
old=args[2]=='before'
for o in list(sc.objects):
 if o.type in ('ARMATURE','MESH') and o!=floor:bpy.data.objects.remove(o,do_unlink=True)
def bring(file,anim):
 bpy.ops.import_scene.fbx(filepath=str(file),use_anim=anim,anim_offset=0)
 return next(o for o in bpy.context.selected_objects if o.type=='ARMATURE')
body=bring(A/'Enemies'/(name+'.fbx'),False)
for ob in list(sc.objects):
 if ob.type!='MESH' or ob==floor:continue
 if not ob.name.endswith('_D0'):
  bpy.data.objects.remove(ob,do_unlink=True);continue
 kind=ob.name.split('_')[1]
 ob.data.materials[0]=bpy.data.materials['Kit' if kind=='Carbine' else kind]
anim=bring(Path(args[3]) if old else A/'Animations/Kuzgun.fbx',True)
for bone in body.data.bones:
 d=bone.matrix_local-anim.data.bones[bone.name].matrix_local
 assert max(abs(x) for row in d for x in row)<1e-4,bone.name
actions={a.name.split('|')[-1]:a for a in bpy.data.actions}
carrier=bpy.data.objects.new('WorldMotion',None);sc.collection.objects.link(carrier)
body.parent=carrier
body.animation_data_create()
sc.render.fps=30;sc.render.use_persistent_data=True
sc.cycles.samples=2;sc.cycles.max_bounces=1
sc.render.image_settings.file_format='PNG';sc.render.image_settings.compression=8
floor.scale=(.035,.14,1)
m=floor.data.materials[0];m.use_nodes=True
tree=m.node_tree;tiles=tree.nodes.new('ShaderNodeTexChecker')
tiles.inputs[1].default_value=(.084,.119,.153,1);tiles.inputs[2].default_value=(.205,.246,.267,1)
tree.links.new(tree.nodes.new('ShaderNodeNewGeometry').outputs['Position'],tiles.inputs[0])
tree.links.new(tiles.outputs[0],tree.nodes.get('Principled BSDF').inputs[0])
bs=tree.nodes.get('Principled BSDF')
tree.links.new(tiles.outputs[0],bs.inputs['Emission Color']);bs.inputs['Emission Strength'].default_value=.57
bs.inputs['Roughness'].default_value=1
# Use a quiet ambient fill and one directional key for crisp ground contacts.
for o in list(sc.objects):
 if o.type=='LIGHT':bpy.data.objects.remove(o,do_unlink=True)
bpy.ops.object.light_add(type='SUN',location=(-2,-3,6))
sun=bpy.context.object;sun.rotation_euler=V((2,3,-6)).to_track_quat('-Z','Y').to_euler()
sun.data.energy=3.2;sun.data.angle=.14
sc.cycles.max_bounces=0
sc.world.cycles.sampling_method='MANUAL'
bg.inputs[1].default_value=.98
bg.inputs[0].default_value=(.42,.49,.54,1)
sc.cycles.samples=3
lights=[(o,o.location.copy())for o in sc.objects if o.type=='LIGHT']
def clip(key,phase):
 a=actions[key]
 if body.animation_data.action!=a:
  for p in body.pose.bones:p.matrix_basis.identity()
  body.animation_data.action=a
 f=a.frame_range[0]+(phase%1)*(a.frame_range[1]-a.frame_range[0])
 sc.frame_set(int(f),subframe=f-int(f))
def mix(a,b,phase,w):
 clip(a,phase)
 if w==0:return
 if w==1:clip(b,0 if b.endswith('Idle') else phase);return
 before=[(p.location.copy(),p.rotation_quaternion.copy())for p in body.pose.bones]
 clip(b,0 if b.endswith("Idle") else phase)
 after=[(p.location.copy(),p.rotation_quaternion.copy())for p in body.pose.bones]
 body.animation_data.action=None
 for p,(l,q),(l1,q1) in zip(body.pose.bones,before,after):
  p.location=l.lerp(l1,w);p.rotation_mode='QUATERNION';p.rotation_quaternion=q.slerp(q1,w)
 bpy.context.view_layer.update()
def floor_guard():
 # Same two-segment solve as KuzgunMixer. Preserve the ankle rotation,
 # lengths and knee bend plane when a crossfade cuts through the floor.
 from gait import SOLE
 from motion import ik
 for suffix in ['.L','.R']:
  foot=body.pose.bones['Foot'+suffix];shin=foot.parent;thigh=shin.parent
  base=foot.matrix@foot.bone.matrix_local.inverted()
  low=min((base@(foot.bone.head_local+V((0,y,z)))).z for y,z in SOLE)
  if low>=0:continue
  h,k,a=thigh.head.copy(),shin.head.copy(),foot.head.copy()
  joint,end=ik(h,a+V((0,0,.0003-low)),k-h,(k-h).length,(a-k).length)
  rot=foot.matrix.to_quaternion()
  for b,vec in [(thigh,joint-h),(shin,end-joint)]:
   q=(b.tail-b.head).rotation_difference(vec)@b.matrix.to_quaternion()
   m=q.to_matrix().to_4x4();m.translation=h if b==thigh else joint;b.matrix=m
   bpy.context.view_layer.update()
  m=rot.to_matrix().to_4x4();m.translation=end;foot.matrix=m
  bpy.context.view_layer.update()
def draw(tag,j,distance,view,cell):
 if 'measure' in args:
  bpy.context.view_layer.update()
  from gait import SOLE
  values=[]
  for suffix in ['.L','.R']:
   leg=body.pose.bones['Foot'+suffix]
   base=body.matrix_world@leg.matrix@leg.bone.matrix_local.inverted()
   surface=[base@(leg.bone.head_local+V((0,y,z))) for y,z in SOLE]
   values.append(round(min(v.z for v in surface)*1000,2))
  print('clearance',tag,j,values,flush=True)
  return
 folder=work/tag;folder.mkdir(exist_ok=True,parents=True)
 file=folder/('%04d.png'%j)
 tiles.inputs['Scale'].default_value=1/cell
 axis=V((0,-distance,0));carrier.location=axis
 for ob,origin in lights:ob.location=origin+axis
 eye={'side':(-6,0,2.16),'front':(0,-6,2.21),'back':(0,6,2.21),'quarter':(-5,-2.9,2.23)}[view]
 floor.scale=(.20,.035,1) if view in ('front','back') else (.035,.14,1)
 floor.location=axis
 camera(V(eye)+axis,V((0,-.08,.921))+axis,400,480,2.255)
 sc.render.resolution_percentage=100
 sc.render.filepath=str(file)
 bpy.ops.render.render(write_still=True)
if args[2] in ('before','cycles'):
 for key,tag,n,speed in [('RifleWalk','walk',30,1.5),('RifleRun','run',20,4.2)]:
  for j in ([0,14,18] if "trial" in args else range(n)):
   count=round(actions[key].frame_range[1]-actions[key].frame_range[0])
   clip(key,j/count)
   for view in (['side'] if old else ['side','front']+(['back'] if tag=='run' else [])):
    draw(('old_' if old else '')+tag+'_'+view,j,j*speed/30,view,.25 if tag=='walk' else .35)
if args[2]=='transition':
 phase=0;distance=0
 for j in range(51):
  a=max(0,min(1,(j-25)/8));w=a*a*(3-2*a)
  if j:
   delta=(1.50+(2.80-1.50)*w)/30*(1+.5*w)
   phase+=delta/(1.50+(2.80-1.50)*w);distance+=delta
  mix('RifleWalk','RifleRun',phase,w)
  if 0<w<1:floor_guard()
  draw('accelerate',j,distance,'quarter',.32)
 phase=0;distance=0
 for j in range(45):
  a=max(0,min(1,(j-19)/9));w=a*a*(3-2*a)
  if j:
   delta=4.2*(1-w)/30
   phase+=delta/2.80;distance+=delta
  mix('RifleRun','RifleIdle',phase,w)
  if 0<w<1:floor_guard()
  draw('stop',j,distance,'side',.32)
