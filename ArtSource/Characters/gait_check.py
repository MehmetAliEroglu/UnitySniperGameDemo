"""Measure actual baked skeletons, including FBX round trips. Forward is -Y."""
import bpy,sys,math,json,csv
from mathutils import Vector as V
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from config import *
from math import degrees
out=Path(sys.argv[-1]);old='before' in out.name
bpy.ops.wm.open_mainfile(filepath=str(D/'Rifleman.blend'))
r=bpy.data.objects['Kestrel']
sides=['.L','.R']
shoe={}
for suffix in sides:
 ob=bpy.data.objects['Boot1'+suffix]
 assert all(len(v.groups)==1 and ob.vertex_groups[v.groups[0].group].name=='Foot'+suffix and v.groups[0].weight==1 for v in ob.data.vertices)
 shoe[suffix]=[v.co-r.data.bones['Foot'+suffix].head_local for v in ob.data.vertices if v.co.z<.034]
print('shoe',min(v.y for v in shoe['.L']),max(v.y for v in shoe['.L']),min(v.z for v in shoe['.L']),flush=True)
for name in ['Hips','UpperLeg.L','LowerLeg.L','Foot.L','Toe.L']:
 b=r.data.bones[name];print(name,b.parent.name if b.parent else '-',b.length,tuple(round(x,4)for x in b.y_axis),round(b.matrix_local.to_3x3().determinant(),5))
# Remove all geometry; evaluate the imported FBX with the original footwear contact hull.
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.render.fps=30
bpy.ops.import_scene.fbx(filepath=str(A/'Animations/Kuzgun.fbx'),use_anim=True,anim_offset=0)
r=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
sc=bpy.context.scene; result={}
with out.with_suffix('.csv').open('w')as stream:
 writer=csv.writer(stream)
 writer.writerow('clip frame foot phase pelvisX pelvisZ kneeDeg ankleDeg pitchDeg kneeX kneeY kneeZ ankleX ankleY ankleZ clearanceMm'.split())
 for key in ['RifleWalk','RifleRun','Sprint','SniperWalk','WalkBackward','StrafeLeft','StrafeRight','CrouchWalk']:
  run=key in ('RifleRun','Sprint')
  action=next(a for a in bpy.data.actions if a.name.split('|')[-1]==key)
  r.animation_data.action=action
  start,last=action.frame_range;n=round(last-start)
  speed=4.2 if run else 1.5
  direction=V((1,0,0)if key=='StrafeLeft' else (-1,0,0)if key=='StrafeRight' else (0,1,0)if key=='WalkBackward' else (0,-1,0))
  if not old:
   from gait import PROFILES
   length,stance=PROFILES[key][:2]
   speed=length/(n/30)
  else:stance=.5
  knees=[];heights=[];positions=[];poses=[];samples=[];flat=[];pitch=[];ankles=[];drifts=[]
  for j in range(n*4+1):
   frame=start+j/4;sc.frame_set(int(frame),subframe=frame%1)
   def bone(k):return r.pose.bones[k]
   def point(k):return r.matrix_world@bone(k).head
   hip=point('Hips')
   poses.append([b.matrix.to_quaternion()for b in r.pose.bones])
   positions.append([point(b.name)for b in r.pose.bones])
   feet=[]
   for i,s in enumerate(sides):
    h=point('UpperLeg'+s);k=point('LowerLeg'+s);ank=point('Foot'+s)
    q=(r.matrix_world@bone('Foot'+s).matrix@bone('Foot'+s).bone.matrix_local.inverted()).to_quaternion()
    knee=degrees((k-h).angle(ank-k))
    angle=degrees(math.asin((q@V((0,1,0))).z))
    dorsiflex=degrees((k-ank).angle(q@V((0,-1,0))))-90
    clearance=min((q@v).z for v in shoe[s])+ank.z
    phase=(j/4/n+.5*i)%1
    feet.append((ank,q,phase,clearance))
    knees.append(knee);heights.append(clearance);pitch.append(angle);ankles.append(dorsiflex)
    if j%4==0:writer.writerow([key,int(j/4),s]+[round(x,6)for x in (phase,hip.x,hip.z,knee,dorsiflex,angle,*k,*ank,clearance*1000)])
   samples.append(feet)
  # Integrate displacement of the same material point between samples,
  # switching to the current sole contact as the shoe rolls.
  for i,s in enumerate(sides):
   seq=samples[:-1]
   offset=(2*n*i+(2*n if old else 0))%(4*n)
   foot=[seq[(offset+j)%(4*n)][i] for j in range(int(stance*n*4)+1)]
   errors=[V()];straight=[]
   for j,((a,q,ph,z),(b,w,ph2,z2)) in enumerate(zip(foot,foot[1:])):
    v=min(shoe[s],key=lambda x:(q.slerp(w,.5)@x).z)
    err=b+w@v-a-q@v+direction*speed/120
    err.z=0;errors.append(errors[-1]+err)
    if abs((q@V((0,1,0))).z)<.001 and z<.003:straight.append(a+direction*(speed*j/120))
   drifts.append(max(v.length for v in errors)*1000)
   if straight:flat.append(max((x-straight[0]).length for x in straight)*1000)
  def diff(i,j):return max((x-y).length for x,y in zip(positions[i],positions[j]))
  row=dict(frames=n,stanceTravelErrorMm=max(drifts),flatMm=max(flat,default=None),minGroundMm=1000*min(heights),swingMm=max(heights)*1000,kneeMin=min(knees),kneeMax=max(knees),ankleMin=min(ankles),ankleMax=max(ankles),loopMm=1000*diff(0,-1),loopDeg=max(degrees(a.rotation_difference(b).angle) for a,b in zip(poses[0],poses[-1])),seamVelocity=max((a-b-c+d).length*120 for a,b,c,d in zip(positions[1],positions[0],positions[-1],positions[-2])),kneeStep=max(abs(x-y)for x,y in zip(knees,knees[8:])))
  result[key]={k:round(v,4)if v is not None else None for k,v in row.items()}
  print(key,result[key],flush=True)
out.write_text(json.dumps(result,indent=2))
