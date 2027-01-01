"""One shared camera on six linked LOD0 meshes. No texture resynthesis."""
import bpy,sys
from pathlib import Path
from mathutils import Vector
src=Path(__file__).resolve().parent
sys.path.insert(0,str(src))
from design import models,tips
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
for j,i in enumerate([3,1,2,4,5,0]):
 k=models[i]
 with bpy.data.libraries.load(str(src/k/(k+'.blend'))) as (a,b):b.collections=['Rig_LOD0']
 c=b.collections[0];s.collection.children.link(c)
 obj=next(o for o in c.objects if not o.parent)
 obj.location=(0,(tips[i]/2-44)*.01,1.055-j*.417)
 for m in c.objects:
  if m.type=='MESH':
   for node in m.data.materials[0].node_tree.nodes:
    if node.type=='TEX_IMAGE' and node.image.size[0]>1536:node.image.scale(1536,1536)
s.world=bpy.data.worlds.new('Showroom');s.world.use_nodes=True
s.world.node_tree.nodes['Background'].inputs[0].default_value=(.29,.34,.42,1)
for p,w,color in [((1.5,.65,1.7),95,(1,.83,.64)),((1.5,-1,-1),88,(.7,.85,1)),((-1,0,1),120,(.86,.92,1))]:
 bpy.ops.object.light_add(type='AREA',location=p);l=bpy.context.object;l.rotation_euler=(-Vector(p)).to_track_quat('-Z','Y').to_euler();l.data.energy=w;l.data.size=2.1;l.data.color=color
bpy.ops.object.camera_add(location=(4,.0,.0));s.camera=bpy.context.object;s.camera.rotation_euler=Vector((-1,0,0)).to_track_quat('-Z','Y').to_euler()
s.camera.data.type='ORTHO';s.camera.data.ortho_scale=2.54
s.render.engine='CYCLES';s.cycles.use_denoising=False;s.cycles.samples=13;s.cycles.max_bounces=3;s.cycles.sample_clamp_direct=5
s.render.resolution_x=1460;s.render.resolution_y=2300;s.render.resolution_percentage=100;s.render.film_transparent=True
s.view_settings.look='AgX - Medium High Contrast';s.render.filepath=str(src/'Collection.png');bpy.ops.render.render(write_still=True)
from PIL import Image,ImageDraw,ImageFont
im=Image.open(src/'Collection.png');bg=Image.new('RGB',im.size,'#212930');bg.paste(im,mask=im.getchannel('A'))
d=ImageDraw.Draw(bg)
font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',30)
for j,k in enumerate(['RAVEN SCOUT','VIPER X7','PHANTOM S','GLACIER .338','BEHEMOTH .50','ECLIPSE X1']):
 y=j*378+45
 d.text((57,y),'0%d    %s'%(j+1,k),font=font,fill='#edbe69' if j==5 else '#b7c9ce')
 d.line((54,y-19,1406,y-19),fill='#43505b',width=2)
bg.save(src/'Collection.png')
