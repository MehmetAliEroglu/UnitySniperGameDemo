import bpy,sys,math,os
from pathlib import Path
from mathutils import Vector as V
sys.path.insert(0,str(Path(__file__).resolve().parent))
from config import *
args=sys.argv[sys.argv.index('--')+1:]
name=args[0]
bpy.ops.wm.open_mainfile(filepath=str(D/(name+'.blend')))
rig=bpy.data.objects.get('Kestrel')
sc=bpy.context.scene
sc.render.engine='CYCLES';sc.cycles.samples=3 if 'test' in args else 5
sc.cycles.max_bounces=2;sc.cycles.use_adaptive_sampling=False;sc.cycles.use_denoising=False;sc.cycles.sample_clamp_indirect=2
sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
sc.world=bpy.data.worlds.new('Stage')
sc.world.use_nodes=True
bg=sc.world.node_tree.nodes.get('Background');bg.inputs[0].default_value=(.45,.56,.7,1);bg.inputs[1].default_value=.38
def lights():
 for p,energy,size,color in [((-2.1,-3,3.83),260,2.1,(1,.847,.677)),((2.52,-2.4,2.5),124,2.5,(.66,.82,1)),((1,1.8,3.6),352,1.57,(.9,.94,1)),((-2,1.8,1.67),143,1.73,(1,.62,.36))]:
  bpy.ops.object.light_add(type='AREA',location=p);o=bpy.context.object;o.data.energy=energy;o.data.size=size;o.data.color=color;o.rotation_euler=(V((0,0,1.22))-o.location).to_track_quat('-Z','Y').to_euler()
lights()
bpy.ops.object.camera_add();cam=sc.camera=bpy.context.object;cam.data.type='ORTHO'
def camera(p,t,w,h,f):
 cam.location=p;cam.rotation_euler=(V(t)-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=f
 sc.render.resolution_x=w;sc.render.resolution_y=h;sc.render.resolution_percentage=62 if 'test' in args else 84
bpy.ops.mesh.primitive_plane_add(size=200)
floor=bpy.context.object
m=bpy.data.materials.new('Slate');m.diffuse_color=(.068,.091,.111,1);floor.data.materials.append(m)
def save(tag):
 sc.render.filepath=str(D/'Previews'/(tag+'.png'))
 bpy.ops.render.render(write_still=True)
def single(view):
 for o in rig.children:
  o.hide_render=o.name.startswith('Scrim') or o.name=='Carbine' and view=='T'
 if (D/"motion.py").exists():
  from motion import pose
  pose(rig,{'Walk':'RifleWalk','Run':'RifleRun','Crouch':'CrouchIdle','Prone':'ProneIdle','T':'T'}.get(view,'SniperIdle' if 'Sniper' in name else 'RifleIdle'),.16)
 if view=='Face':camera((-.85,-3,1.68),(0,-.03,1.665),780,860,.453)
 elif view=="Gear" and name=="Commander":camera((-.84,-3,2.28),(0,-.08,1.38),900,820,.638)
 elif view=='Gear':camera((2.15,2.27,2.16),(0,.067,1.295),900,820,.746)
 elif view=='T':camera((0,-5,1.18),(0,0,.94),1100,1000,2.15)
 elif view=='Prone':camera((-2.9,-3,1.45),(0,-.1,.4),1060,650,2.25)
 else:
  p={'Front':(0,-5,1.51),'Rear':(0,5,1.51),'Side':(5,0,1.51),'Wire':(-2,-4,2.01)}.get(view,(-2.34,-4,1.68))
  camera(p,(0,-.12,.94),840,1120,2.26)
 if view=='Wire':
  w=bpy.data.materials.new('Wires');w.use_nodes=True
  nt=w.node_tree;n=nt.nodes.new('ShaderNodeWireframe');n.use_pixel_size=True;n.inputs[0].default_value=.67
  mix=nt.nodes.new('ShaderNodeMixRGB');mix.inputs[1].default_value=(.44,.57,.64,1);mix.inputs[2].default_value=(.009,.013,.024,1)
  nt.links.new(n.outputs[0],mix.inputs[0]);nt.links.new(mix.outputs[0],nt.nodes.get('Principled BSDF').inputs[0]);sc.view_layers[0].material_override=w
 save(name+'_'+view+('_draft' if 'test' in args else ''))
 sc.view_layers[0].material_override=None
if __name__=='__main__':
 for v in args[1:]:
  if v!='test':single(v)
