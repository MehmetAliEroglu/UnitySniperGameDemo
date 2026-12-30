import bpy,sys,json,math,numpy as np
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from config import *
from motion import pose
name=sys.argv[-1]
bpy.ops.wm.open_mainfile(filepath=str(D/(name+'.blend')))
r=bpy.data.objects['Kestrel'];bones=r.data.bones
meta=json.loads((D/(name+'.json')).read_text())
report={'bones':len(bones),'deform':{}}
for p in ['UpperLeg','LowerLeg','UpperArm','LowerArm','Fist','Foot']:
 for l in ['.L','.R']:assert p+l in bones
for tag in ('Head','Neck','Hips','Abdomen','Torso','Grip','Head_end'):assert tag in bones
def coords(me):
 arr=np.empty(len(me.vertices)*3,np.float32);me.vertices.foreach_get('co',arr)
 return arr.reshape(-1,3)
# Measure strain on posed sleeve, hip, wrist, knee, neck and shoulder ring edges
def measure(ob):
 edges=np.empty(2*len(ob.data.edges),np.int32);ob.data.edges.foreach_get('vertices',edges);edges=edges.reshape(-1,2)
 base=coords(ob.data);posed=coords(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).data)
 assert np.isfinite(posed).all()
 length=lambda v:np.linalg.norm(v[edges[:,0]]-v[edges[:,1]],axis=1)
 x=length(base);factor=length(posed)[x>.005]/x[x>.005]
 return [round(float(np.quantile(factor,p)),3)for p in [.02,.98]]
for action,t in [('RifleIdle',0),('RifleAim',.4),('RifleRun',.21),('CrouchIdle',.2),('ProneIdle',.21),('Reload',.44)]:
 pose(r,action,t)
 report['deform'][action]={o.name:measure(o)for o in r.children if o.name in ['Jacket','Sleeve.L','Sleeve.R','Trousers.R','Glove1.L','Glove3.R','Glove2.L']}
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(A/'Enemies'/(name+'.fbx')),use_anim=False)
levels=[0]*4;bad=0;tiny=0;badUV=0
r=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
assert len(r.data.bones)==report['bones']
for o in bpy.context.scene.objects:
 if o.type!='MESH':continue
 m=o.data;m.calc_loop_triangles();i=int(o.name[-1])
 levels[i]+=len(m.loop_triangles)
 assert m.materials[0] and m.uv_layers.active and len(o.vertex_groups)>0 and o.find_armature()==r
 arr=np.empty(2*len(m.loops),np.float32);m.uv_layers.active.data.foreach_get('uv',arr)
 assert np.isfinite(arr).all() and arr.min()>=0 and arr.max()<=1
 for v in m.vertices:
  if not v.groups or len(v.groups)>4 or abs(sum(g.weight for g in v.groups)-1)>.001 or not .97<v.normal.length<1.03:bad+=1
 tiny+=sum(t.area<1e-12 for t in m.loop_triangles)
 uv=arr.reshape((-1,2));indices=np.empty(3*len(m.loop_triangles),np.int32)
 m.loop_triangles.foreach_get('loops',indices)
 t=uv[indices.reshape(-1,3)]
 e=t[:,1]-t[:,0];f=t[:,2]-t[:,0]
 badUV+=int((np.abs(e[:,0]*f[:,1]-e[:,1]*f[:,0])<1e-13).sum())
report.update(levels=levels,invalidNormalsOrWeights=bad,tiny=tiny,collapsedUV=badUV)
print('validation',name,levels,bad,tiny,badUV,flush=True)
(D/(name+'.audit.json')).write_text(json.dumps(report,indent=2))
assert levels==meta['levels'] and bad==0
