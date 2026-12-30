import bpy,json
from pathlib import Path
D=Path(__file__).resolve().parent
res={}
for path in (D.parents[1]/'Assets/Resources/Models/Characters').glob('*_Male.fbx'):
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.ops.import_scene.fbx(filepath=str(path))
 rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
 res[path.stem]=dict(bones={b.name:b.parent.name if b.parent else '' for b in rig.data.bones},actions=[a.name for a in bpy.data.actions],meshes={m.name:len(m.data.polygons) for m in bpy.context.scene.objects if m.type=='MESH'})
(D/'legacy.json').write_text(json.dumps(res,indent=2))
