"""Check unmodified clips by sampling imported FBX actions; verify source boots and loop joins."""
import bpy,sys,json,math,numpy as np
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from gait import PROFILES
from config import A,D,NAMES,KITS
result={'boots':{},'join':{}}
for i,k in enumerate(NAMES):
 bpy.ops.wm.open_mainfile(filepath=str(D/(k+'.blend')))
 rig=bpy.data.objects['Kestrel'];skeleton={b.name:np.array(b.matrix_local) for b in rig.data.bones}
 if not i: reference=skeleton
 assert reference.keys()==skeleton.keys() and all(np.allclose(skeleton[n],reference[n]) for n in reference)
 for suffix in ('.L','.R'):
  shoe=bpy.data.objects['Boot'+str(KITS[i][4])+suffix]
  assert all(len(v.groups)==1 and shoe.vertex_groups[v.groups[0].group].name=='Foot'+suffix and v.groups[0].weight==1 for v in shoe.data.vertices)
  sole=sorted(set((round(v.co.y,6),round(v.co.z,6)) for v in shoe.data.vertices if v.co.z<.034))
  if not i and suffix=='.L': hull=sole
  assert sole==hull
 result['boots'][k]=KITS[i][4]
def read(path,updated):
 bpy.ops.wm.read_factory_settings(use_empty=True)
 sc=bpy.context.scene;sc.render.fps=30
 bpy.ops.import_scene.fbx(filepath=str(path),use_anim=True,anim_offset=0)
 r=next(o for o in sc.objects if o.type=='ARMATURE')
 curves={}
 for a in bpy.data.actions:
  name=a.name.split('|')[-1]
  if name not in PROFILES:
   curves[name]={}
   for f in a.fcurves:
    data=np.empty(len(f.keyframe_points)*2,dtype='f')
    f.keyframe_points.foreach_get('co',data)
    curves[name][(f.data_path,f.array_index)]=data
  elif updated:
   r.animation_data.action=a
   n=round(a.frame_range[1]-a.frame_range[0]);points=[]
   for j in range(4*n+1):
    sc.frame_set(j//4,subframe=(j%4)/4)
    points.append([list(r.pose.bones[k].head)for k in ('Hips','UpperLeg.L','UpperLeg.R','LowerLeg.L','LowerLeg.R','Foot.L','Foot.R','Toe.L','Toe.R')])
   x=np.array(points)
   assert np.allclose(x[0],x[-1],atol=.00001)
   v=np.diff(x,axis=0)*120
   dv=np.linalg.norm(np.diff(v,axis=0),axis=2)
   join=float(np.max(np.linalg.norm(v[0]-v[-1],axis=1)))
   result['join'][name]=dict(seamDeltaV=round(join,4),maxInsideDeltaV=round(float(dv.max()),4),
     closureMm=round(float(abs(x[0]-x[-1]).max()*1000),6),
     maxLengthChangeMm=round(float(max(np.ptp(np.linalg.norm(x[:,i]-x[:,i+2],axis=1))for i in (1,2,3,4))*1000),6))
 return curves
old=read(sys.argv[-2],False)
new=read(A/'Animations/Kuzgun.fbx',True)
assert len(new)==28 and old.keys()==new.keys()
result['untouched']=[k for k in new if new[k].keys()==old[k].keys() and all(np.array_equal(v,old[k][f])for f,v in new[k].items())]
result['otherDifferences']=sorted(set(new)-set(result['untouched']))
Path(sys.argv[-1]).write_text(json.dumps(result,indent=2))
print('Results',len(result['boots']),len(result['untouched']),result['otherDifferences'],flush=True)
