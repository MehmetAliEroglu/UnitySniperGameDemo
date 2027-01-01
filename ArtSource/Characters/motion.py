"""Author, bake and export analytic two-segment IK in Blender armature space."""
import bpy,math,sys,json
from pathlib import Path
from mathutils import Matrix,Quaternion,Vector as V
from math import *
sys.path.insert(0,str(Path(__file__).resolve().parent))
from config import *
from gait import PROFILES,cycle as gait_cycle
DURATION=dict(RifleIdle=3.2,RelaxedIdle=4,RifleWalk=.96,RifleRun=.68,Sprint=.58,WalkBackward=1.04,StrafeLeft=1,StrafeRight=1,RifleAim=2.1,RifleFire=.32,Reload=2.4,CrouchIdle=2.7,CrouchWalk=1.16,ProneIdle=3.4,ProneMovement=1.54,StandToCrouch=.62,CrouchToStand=.74,CoverEnter=.63,CoverIdle=2.5,CoverPeek=1.48,CoverExit=.72,Alert=1.2,LookAround=3.9,RadioCall=2.12,HitReaction=.44,DeathToRagdoll=.42,SniperIdle=4,SniperWalk=1.13,SniperCrouch=3.41,SniperProne=3.86,SniperAim=3.8,SniperReload=3.42,SniperObservation=4.33,ProneToCrouch=1.17,EliteObservation=3.13,MasterObservation=5.24)
DURATION.update({k:v[2]/30 for k,v in PROFILES.items()})
def R(x=0,y=0,z=0):return Quaternion((0,0,1),radians(z))@Quaternion((1,0,0),radians(x))@Quaternion((0,1,0),radians(y))
def smooth(t):
 t=min(1,max(0,t));return t*t*(3-2*t)
def ik(p,q,pole,a,b):
 line=q-p;dist=max(abs(a-b)+.0001,min(line.length,a+b-.0001))
 d=line.normalized();n=(pole-d*pole.dot(d)).normalized()
 u=(a*a+dist*dist-b*b)/(2*dist)
 return p+u*d+n*sqrt(max(0,a*a-u*u)),p+d*dist
def pose(rig,name,t):
 bones=rig.data.bones;poses=rig.pose.bones
 if name=='T':
  for p in poses:p.matrix_basis=Matrix.Identity(4)
  return
 a=t*tau;wave=sin(a);cycle=cos(a);ease=smooth(t);pulse=sin(pi*t)**2
 prone=float('Prone' in name);crouch=float('Crouch' in name or name.startswith('Cover'))
 if name=='ProneToCrouch':prone=1-ease;crouch=ease
 if name in ('CoverEnter','StandToCrouch'):crouch=ease
 if name in ('CoverExit','CrouchToStand'):crouch=1-ease
 sn=name.startswith(('Sniper','Elite','Master'))
 aimed=float('Aim' in name or name=='RifleFire')
 obs=float('Observation' in name)
 peek=pulse if name=='CoverPeek' else 0
 aimed+=peek+obs*(.73+.2*wave)
 recoil=(sin(pi*min(t*3,1)) if name=='RifleFire' else 0)
 hit=sin(pi*t)**.75 if name=='HitReaction' else 0
 dead=ease if name=='DeathToRagdoll' else 0
 reload=sin(pi*t)**2 if 'Reload' in name else 0
 relaxed=float(name=='RelaxedIdle')
 run=name in ['RifleRun','Sprint'];fast=name=='Sprint'
 walk=name in PROFILES
 stride=(.41 if fast else .34 if run else .19 if crouch else .246 if sn else .285) if walk else 0
 shift=wave*.009
 step=0
 tilt=5+14*crouch+78*prone+reload*9-17*hit-23*dead
 look=sin(a)* (31 if name=='LookAround' else 17 if name=='EliteObservation' else 10 if obs else 3)
 look+=14*pulse if name=='Alert' else 0
 roll=shift*83+peek*14+hit*12+dead*25
 twist=5+stride*19*cycle+reload*14+look*.34
 H=V((shift+.11*peek,.09*crouch,.927-.298*crouch-.703*prone+.004*wave))
 H.z-=.23*dead
 if walk:
  H,pelvis,goals,tilt,roll,twist=gait_cycle(name,t,R)
  shift=0
  step=.5-.5*cos(2*a)
 world={}
 def setb(k,q,p=None):
  bone=bones[k]
  if p is None:
   b=bone.parent;u,m=world[b.name]
   p=m+u@(bone.head_local-b.head_local)
  world[k]=(q,p)
 setb('Hips',pelvis if walk else R(tilt*.52+prone*49,-roll*.24,-twist*.43),H)
 setb('Abdomen',R(tilt*.77+prone*14,roll*.42,twist*.46))
 setb('Torso',R(tilt,roll,twist))
 setb('Neck',R(tilt*.6,roll*.64,look*.78))
 setb('Head',R(tilt*.31+reload*15+hit*(-19)+2*cos(a)+6*aimed,roll*.41-aimed*7,look+sin(a*2)*1.21))
 for s,l in ((1,'.L'),(-1,'.R')):
  setb('Shoulder'+l,world['Torso'][0])
  p=H+world['Hips'][0]@(bones['UpperLeg'+l].head_local-bones['Hips'].head_local)
  if walk:
   foot,pitch=goals[l]
   pole=V((s*(.37 if crouch else .085),-1,0))
  else:
   foot=V((s*(.134+.055*crouch+.072*prone),.072*s+.76*prone,.09))
   if name=='ProneMovement':foot.y-=s*.11*wave;foot.x+=s*.09*max(0,wave*s)
   pole=V((s*(.16+.62*crouch+2*prone),-1,-prone*.53))
  joint,end=ik(p,foot,pole,bones['UpperLeg'+l].length,bones['LowerLeg'+l].length)
  for k,vec in [('UpperLeg',joint-p),('LowerLeg',end-joint)]:
   bone=bones[k+l];setb(k+l,(bone.tail_local-bone.head_local).rotation_difference(vec))
  if walk:
   setb('Foot'+l,R(pitch));setb('Toe'+l,R(pitch))
  else:
   setb('Foot'+l,R(-max(0,wave*s)*12-62*prone,0,s*7));setb('Toe'+l,R(-32*prone,0,s*7))
 G=V((-.085+shift+.121*peek,-.341-.045*aimed+.045*recoil,.338+.194*aimed+.058*sn-.122*relaxed))
 G.z-=.074*stride+reload*.04+hit*.073
 G=G.lerp(V((-.065,-.88,.14)),prone)
 G+=V((.009*wave if walk else 0,0,.007*wave+.009*step))
 G+=H
 gun=R(11+12*relaxed-11*aimed+reload*24-recoil*6-9*prone+14*stride,-32*reload+roll,31+26*stride-31*aimed-20*prone+look*.43)
 if walk:gun=R(11+14*stride,roll,31+26*stride+(twist-5)*.54)
 setb('Grip',gun,G)
 for s,l in ((1,'.L'),(-1,'.R')):
  b=bones['UpperArm'+l];u,m=world['Shoulder'+l]
  shoulder=m+u@(b.head_local-b.parent.head_local)
  wrist=G+gun@(V((.013,-.19,-.054)) if s==1 else V((-.042,.109,-.066)))
  if s==1:
   wrist=wrist.lerp(G+V((.09,-.041,-.243)),reload)
   if name=='RadioCall':wrist=wrist.lerp(world['Head'][1]+V((.14,-.05,-.011)),smooth(t*5)*smooth((1-t)*5))
  elbow,end=ik(shoulder,wrist,V((s*.47,.34,-1)),b.length,bones['LowerArm'+l].length)
  upper=V((s,0,0)).rotation_difference(elbow-shoulder)
  lower=V((s,0,0)).rotation_difference(end-elbow)
  setb('UpperArm'+l,upper);setb('LowerArm'+l,lower)
  hand=gun@R(0,0,-s*90)@R((-133 if s==1 else 75),s*9,0)
  if s==1 and name=='RadioCall':hand=hand.slerp(R(0,-75,3),pulse)
  setb('Fist'+l,hand)
  for k in ('Index','Middle','Ring','Little','Thumb'):
   for i in range(3):
    bend=([10,28,52] if k=='Thumb' or (k=='Index' and s==-1) else [25,76,117])[i]
    setb(k+str(i+1)+l,hand@R(0,s*bend,0))
 for p in poses:
  k=p.name
  if k not in world:continue
  q,pt=world[k];b=p.bone;base=b.matrix_local.to_quaternion()
  if b.parent:
   pq,pp=world[b.parent.name]
   extra=pq.inverted()@(pt-pp)-(b.head_local-b.parent.head_local)
  else:pq=Quaternion();extra=pt-b.head_local
  quat=base.inverted()@pq.inverted()@q@base
  if p.rotation_quaternion.dot(quat)<0:quat.negate()
  p.rotation_quaternion=quat
  p.location=base.inverted()@extra if k in ['Grip','Hips'] else (0,0,0)
 bpy.context.view_layer.update()

def bake():
 # Update only locomotion on an existing library. Keep every other action verbatim.
 library=D/'Actions.blend'
 bpy.ops.wm.open_mainfile(filepath=str(library if library.exists() else D/'Rifleman.blend'))
 bpy.context.preferences.filepaths.save_version=0
 rig=bpy.data.objects['Kestrel']
 for o in list(bpy.context.scene.objects):
  if o!=rig:bpy.data.objects.remove(o,do_unlink=True)
 bpy.ops.outliner.orphans_purge(do_recursive=True)
 sc=bpy.context.scene;sc.render.fps=30;sc.frame_start=1
 rig.animation_data_create()
 report={}
 for name,secs in DURATION.items():
  report[name]=round(secs*30)
  action=bpy.data.actions.get(name)
  if action and name not in PROFILES: continue
  if action:bpy.data.actions.remove(action)
  action=bpy.data.actions.new(name);action.use_fake_user=True
  rig.animation_data.action=action
  steps=round(secs*30)
  samples=4 if name in PROFILES else 1
  steps*=samples
  for k in range(steps+1):
   pose(rig,name,k/steps)
   for p in rig.pose.bones:
    if p.name=='Head_end':continue
    p.keyframe_insert(data_path='rotation_quaternion',frame=k/samples+1,group=p.name)
    if p.name in ['Grip','Hips']:p.keyframe_insert(data_path='location',frame=k/samples+1,group=p.name)
  print('BAKE',name,steps,flush=True)
 rig.animation_data.action=None;pose(rig,'T',0)
 bpy.context.view_layer.objects.active=rig;rig.select_set(True)
 sc.frame_end=max(report.values())+1
 (D/'motion.json').write_text(json.dumps(report,indent=2))
 bpy.ops.wm.save_as_mainfile(filepath=str(D/'Actions.blend'))
 # Blender 4.3 has one bake step per export. Override only the eight
 # locomotion stacks, leaving timings and sampling on the other 28 unchanged.
 from io_scene_fbx import export_fbx_bin
 original=export_fbx_bin.fbx_animations_do
 def sample_stack(data,ref,*args,**kwargs):
  if isinstance(ref,tuple) and ref[1].name in PROFILES:
   data=data._replace(settings=data.settings._replace(bake_anim_step=.25,bake_anim_simplify_factor=.005))
  return original(data,ref,*args,**kwargs)
 export_fbx_bin.fbx_animations_do=sample_stack
 try:
  bpy.ops.export_scene.fbx(filepath=str(A/'Animations'/'Kuzgun.fbx'),use_selection=True,object_types={'ARMATURE'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=.18)
 finally:
  export_fbx_bin.fbx_animations_do=original
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.ops.import_scene.fbx(filepath=str(A/'Animations'/'Kuzgun.fbx'),use_anim=True)
 actions={a.name.split('|')[-1]:int(round(a.frame_range[1]-a.frame_range[0])) for a in bpy.data.actions}
 print(actions,flush=True)
 assert all(k in actions and actions[k]==v for k,v in report.items())
if __name__=='__main__':bake()
