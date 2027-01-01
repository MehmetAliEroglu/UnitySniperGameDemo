"""Review file. A fully dressed character with every action, camera and lights."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
from photo import *
for o in rig.children:
 if o.name.startswith('Scrim'):o.hide_render=True;o.hide_set(True)
with bpy.data.libraries.load(str(D/'Actions.blend')) as (src,dst):dst.actions=src.actions
for action in dst.actions:
 action.use_fake_user=True
 action.asset_mark()
rig.animation_data_create()
rig.animation_data.action=bpy.data.actions['SniperAim']
sc.render.fps=30;sc.frame_start=1;sc.frame_end=round(rig.animation_data.action.frame_range[1]);sc.frame_set(19)
camera((-2.37,-5.35,1.69),(0,-.23,.955),1024,1320,2.23)
sc.render.resolution_percentage=100;sc.cycles.samples=20
bpy.ops.object.select_all(action='DESELECT')
rig.select_set(True);bpy.context.view_layer.objects.active=rig
for screen in bpy.data.screens:
 for a in screen.areas:
  if a.type=='VIEW_3D':
   v=a.spaces.active;v.region_3d.view_perspective='CAMERA';v.overlay.show_overlays=False
   v.shading.type='SOLID';v.shading.color_type='TEXTURE';v.shading.show_cavity=True
  if a.type=='DOPESHEET_EDITOR' and screen.name=='Layout':
   a.spaces.active.mode='ACTION'
bpy.context.preferences.filepaths.save_version=0
path=str(D/'Studio.blend')
bpy.ops.wm.save_as_mainfile(filepath=path,compress=True)
bpy.ops.wm.open_mainfile(filepath=path)
assert len(bpy.data.actions)==36
assert bpy.data.objects['Kestrel'].animation_data.action.name=='SniperAim'
assert all(i.packed_file for i in bpy.data.images if i.source=='FILE')
print('Studio OK',flush=True)
