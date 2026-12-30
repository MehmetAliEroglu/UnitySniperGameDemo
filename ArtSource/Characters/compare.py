import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from photo import *
from motion import pose,DURATION
for o in rig.children:o.hide_render=o.name.startswith('Scrim')
sn='Sniper' in name
pose(rig,'SniperIdle' if sn else 'RifleIdle',.16)
camera((.62,-5,1.56),(.03,-.055,.945),490,936,2.08)
sc.render.resolution_percentage=100;sc.cycles.samples=5
if args[1]=='row':
 save('Row_'+name)
elif args[1]=='climate':
 with bpy.data.libraries.load(str(D/'Seasonal.blend')) as (src,out):
  out.objects=BIOMES.copy()
 ornaments=out.objects
 for o in ornaments:
  sc.collection.objects.link(o);o.parent=rig;o.hide_render=True
  o.data.materials[0]=bpy.data.materials['Kit']
  for mod in o.modifiers:
   if mod.type=='ARMATURE':mod.object=rig
 for k in BIOMES:
  for o in ornaments:o.hide_render=o.name!=k
  for m in ['Cloth','Kit']:
   for node in bpy.data.materials[m].node_tree.nodes:
    if node.type=='TEX_IMAGE' and node.location.y>0:
     node.image=bpy.data.images.load(str(T/(m+'_'+k+'.png')))
  save('Climate_'+k)
elif args[1]=='legacy':
 for o in rig.children:o.hide_render=True
 bpy.ops.import_scene.fbx(filepath=str(A.parents[1]/'Resources/Models/Characters/Soldier_Male.fbx'),use_anim=False)
 old=next(o for o in bpy.context.selected_objects if o.type=='ARMATURE')
 old.data.pose_position='REST'
 bpy.context.view_layer.update()
 dg=bpy.context.evaluated_depsgraph_get()
 mesh=next(o for o in old.children_recursive if o.type=='MESH')
 copy=bpy.data.meshes.new_from_object(mesh.evaluated_get(dg))
 copy.transform(mesh.matrix_world)
 mesh.hide_render=True
 model=bpy.data.objects.new('Quaternius',copy);sc.collection.objects.link(model)
 z=[v.co.z for v in copy.vertices]
 model.scale*=1.8/(max(z)-min(z));model.location.z=-min(z)*model.scale.z
 for i in [0,1]:
  c=[v.co[i] for v in copy.vertices]
  model.location[i]=-.5*(min(c)+max(c))*model.scale[i]
 print('Legacy',mesh.name,model.scale,model.location,[(m.name,list(m.diffuse_color)) for m in copy.materials],flush=True)
 for m in copy.materials:
  m.use_nodes=False;m.diffuse_color=(*m.diffuse_color[:3],1)
 sc.cycles.samples=3
 camera((0,-5,1.18),(0,0,.94),1100,1000,2.15)
 save('Legacy')
elif args[1]=='reel':
 sc.cycles.samples=2
 sc.render.use_persistent_data=True
 camera((-3.6,-4,1.58),(0,-.12,.94),320,400,2.23)
 sc.render.resolution_percentage=100
 folder=Path(args[2]);folder.mkdir(exist_ok=True,parents=True)
 seq=['SniperWalk']*2+['SniperAim','SniperReload'] if sn else ['RifleWalk']*2+['RifleRun']*3+['StandToCrouch','CrouchWalk','CrouchToStand']
 index=0
 for key in seq:
  frames=round(DURATION[key]*12)
  for frame in range(frames):
   pose(rig,key,frame/frames);index+=1
   sc.render.filepath=str(folder/('%04d.png'%index))
   bpy.ops.render.render(write_still=True)
