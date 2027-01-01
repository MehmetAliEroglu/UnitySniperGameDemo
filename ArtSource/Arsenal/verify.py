"""Re-open packed scene, then read the exported FBX in an empty file."""
import bpy,sys,json,math
from pathlib import Path
src=Path(__file__).resolve().parent
key=sys.argv[-1]
dmr=key=='K17'
d=src.parent if dmr else src/key
fbx=(d if dmr else src.parents[1]/'Assets/_Game/Arsenal/Models')/(key+'.fbx')
limits=([(40000,65000),(15000,25000),(4000,8000)] if key=='Eclipse' else [(20000,35000 if dmr else 40000),(8000,15000),(2000,5000)])
report={}
for mode in ['blend','fbx']:
 bpy.ops.wm.read_factory_settings(use_empty=True)
 if mode=='blend':
  bpy.ops.wm.open_mainfile(filepath=str(d/(key+'.blend')))
  for c in bpy.data.collections:c.hide_viewport=False
 else:bpy.ops.import_scene.fbx(filepath=str(fbx),use_anim=False)
 bpy.context.view_layer.update()
 dg=bpy.context.evaluated_depsgraph_get()
 if not dmr:
  for lod in range(3):
   for part in ['Magazine','Bolt','Trigger']:
    assert bpy.data.objects[part+'_LOD'+str(lod)].type=='MESH'
   marks=[bpy.data.objects[t+'_'+str(lod)].matrix_world.translation for t in ['Exit','Datum','Eye','Display']]
   assert (marks[0]-marks[1]).length>.65 and abs((marks[1]-marks[2]).length-.0905)<1e-5
 counts=[0]*3;parts=[0]*3;zero=0;badnorm=0;badUV=0
 for ob in bpy.context.scene.objects:
  if ob.type!='MESH':continue
  i=int(ob.name.split('_LOD')[1][0]);p=ob.evaluated_get(dg);m=p.to_mesh()
  assert len(m.polygons) and m.uv_layers.active and len(m.materials) and m.materials[0],ob.name
  uvs=m.uv_layers.active.data
  badUV+=sum(not all(math.isfinite(a) and -.0001<=a<=1.0001 for a in uv.uv) for uv in uvs)
  badnorm+=sum(not .95<n.vector.length<1.05 for n in m.corner_normals)
  m.calc_loop_triangles();counts[i]+=len(m.loop_triangles);parts[i]+=1
  zero+=sum(t.area<=1e-13 for t in m.loop_triangles)
  p.to_mesh_clear()
 print(mode,counts,parts,'UV',badUV,'normals',badnorm,'tiny',zero,flush=True)
 report[mode]=dict(triangles=counts,parts=parts,invalidUV=badUV,invalidNormals=badnorm,tiny=zero)
 assert parts==[14]*3 and all(a<=n<=b for n,(a,b) in zip(counts,limits))
 assert not badUV and not badnorm
assert report['blend']['triangles']==report['fbx']['triangles']
(d/'validation.json').write_text(json.dumps(report,indent=2))
