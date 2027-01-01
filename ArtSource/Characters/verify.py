"""Sequential Blender QA for modular imports, UV stretch, skin coverage and bind poses."""
import bpy,sys,numpy as np,json,gc
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from config import *
result={}
rest=None
for f in sorted(A.rglob('*.fbx')):
 if f.parent.name=='Animations':continue
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.ops.import_scene.fbx(filepath=str(f),use_anim=False)
 r=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
 bind={b.name:np.array(b.matrix_local) for b in r.data.bones}
 if rest is None:rest=bind
 assert len(bind)==53 and rest.keys()==bind.keys()
 assert all(np.allclose(bind[k],rest[k],atol=1.e-5)for k in bind)
 obs=[o for o in bpy.context.scene.objects if o.type=='MESH']
 assert obs
 report=result[f.name]={'meshes':len(obs),'bones':len(bind)}
 for ob in obs:
  me=ob.data
  assert ob.find_armature()==r and me.materials[0] and me.uv_layers.active and ob.vertex_groups
  assert all(v.groups and v.normal.length>.98 for v in me.vertices),ob.name
  if not ob.name.endswith('_D0'):continue
  me.calc_loop_triangles()
  def array(items,key,n,dtype):
   a=np.empty(len(items)*n,dtype=dtype);items.foreach_get(key,a)
   return a.reshape(-1,n)
  xyz=array(me.vertices,'co',3,np.float32)[array(me.loop_triangles,'vertices',3,np.int32)]
  uv=array(me.uv_layers.active.data,'uv',2,np.float32)[array(me.loop_triangles,'loops',3,np.int32)]
  # Ratio of singular values of the local map from a unit UV patch to model space.
  edge=xyz[:,1:]-xyz[:,:1]
  d=uv[:,1:]-uv[:,:1]
  jac=np.linalg.solve(d.astype(float),edge.astype(float))
  sv=np.linalg.svd(jac,compute_uv=False)
  a=sv[:,0]/np.maximum(1.e-12,sv[:,1])
  report[ob.name]=dict(medianStretch=round(float(np.median(a)),2),p95Stretch=round(float(np.quantile(a,.95)),2),trianglesOver10x=int((a>10).sum()))
 print('pass',f.name,flush=True)
 gc.collect()
(D/'inspection.json').write_text(json.dumps(result,indent=2))
