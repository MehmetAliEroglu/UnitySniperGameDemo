"""Refresh only embedded gait actions in the existing review file."""
from pathlib import Path
import sys, bpy, hashlib, numpy as np
sys.path.insert(0,str(Path(__file__).resolve().parent))
from config import D
from gait import PROFILES
def snapshot():
 def checksum(me):
  xyz=np.empty(3*len(me.vertices),dtype='f')
  me.vertices.foreach_get('co',xyz)
  return hashlib.sha256(xyz.tobytes()).hexdigest(),tuple(m.name for m in me.materials)
 return {o.name:checksum(o.data)for o in bpy.data.objects if o.type=='MESH'}
studio=D/'Studio.blend'
bpy.ops.wm.open_mainfile(filepath=str(studio))
bpy.context.preferences.filepaths.save_version=0
original=snapshot()
for name in PROFILES:bpy.data.actions.remove(bpy.data.actions[name])
with bpy.data.libraries.load(str(D/'Actions.blend')) as (src,dst):dst.actions=list(PROFILES)
for a in dst.actions:
 a.use_fake_user=True;a.asset_mark()
assert snapshot()==original
bpy.ops.wm.save_as_mainfile(filepath=str(studio),compress=True)
bpy.ops.wm.open_mainfile(filepath=str(studio))
assert len(bpy.data.actions)==36 and snapshot()==original
assert bpy.data.objects['Kestrel'].animation_data.action.name=='SniperAim'
for name,(_,_,n,_) in PROFILES.items():assert len(bpy.data.actions[name].fcurves[0].keyframe_points)==n*4+1
print('Studio mesh coordinates and material assignments unchanged:',len(original),flush=True)
