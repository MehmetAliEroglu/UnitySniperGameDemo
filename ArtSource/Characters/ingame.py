"""Round-trip a character FBX and the separate animation FBX, then render their combined result."""
import sys,math,json
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from photo import *
for o in list(sc.objects):
 if o.type in ('MESH','ARMATURE') and o!=floor:bpy.data.objects.remove(o,do_unlink=True)
def bring(f,anim):
 bpy.ops.import_scene.fbx(filepath=str(f),use_anim=anim)
 return next(o for o in bpy.context.selected_objects if o.type=='ARMATURE')
body=bring(A/'Enemies'/(name+'.fbx'),False)
meshes=[o for o in sc.objects if o.type=='MESH' and o!=floor]
for ob in meshes:
 kind=ob.name.split('_')[1]
 ob.data.materials[0]=bpy.data.materials[kind if kind!='Carbine' else 'Kit']
anim=bring(A/'Animations/Kuzgun.fbx',True)
assert set(body.data.bones.keys())==set(anim.data.bones.keys())
for bone in body.data.bones:
 d=bone.matrix_local-anim.data.bones[bone.name].matrix_local
 assert max(abs(x) for row in d for x in row)<.0001,bone.name
body.animation_data_create()
def play(key,ratio):
 clip=next(a for a in bpy.data.actions if a.name.split('|')[-1]==key)
 body.animation_data.action=clip
 a,b=clip.frame_range;sc.frame_set(round(a+(b-a)*ratio))
stats={}
for key in json.loads((D/'motion.json').read_text()):
 play(key,.48)
 pts=[body.matrix_world@body.pose.bones[k].head for k in ('Hips','Grip','Head','Foot.L','Foot.R','Fist.L','Fist.R')]
 assert all(math.isfinite(x) and abs(x)<2.9 for p in pts for x in p),key
 stats[key]=[[round(x,4)for x in p]for p in pts]
assert stats['CrouchIdle'][2][2]<stats['RifleIdle'][2][2]-.2
assert stats['SniperProne'][2][2]<.9
(D/(name+'.playback.json')).write_text(json.dumps(stats))
print('verified playback',len(stats),flush=True)
if 'test' in args:sys.exit(0)
def level(i):
 for o in meshes:o.hide_render=not o.name.endswith('_D'+str(i))
sc.cycles.samples=4
camera((.72,-5,1.55),(.03,-.04,.94),350,680,2.08)
sc.render.resolution_percentage=100
play('SniperIdle',.18)
for i in range(4):
 level(i);save(name+'_Detail'+str(i))
level(0);play('SniperAim',.29)
camera((.08,-100,1.23),(0,-.15,1.19),900,900,1.65)
cam.data.clip_end=150;cam.data.type='PERSP';cam.data.angle=2*math.atan(.825/100)
# Opaque eyepiece, fine etched reticle at 10 m in camera space.
v=[];f=[]
def quad(a,b,c,d):
 n=len(v);v.extend([(x*.0825,y*.0825,-10)for x,y in (a,b,c,d)]);f.append([n,n+1,n+2,n+3])
def rect(x,y,w,h):quad((x-w,y-h),(x+w,y-h),(x+w,y+h),(x-w,y+h))
for j in range(192):
 def pt(i,r):return (r*math.sin(math.tau*i/192),r*math.cos(math.tau*i/192))
 for r,s in [(.93,1.5),(.907,.91)]:quad(pt(j,r),pt(j+1,r),pt(j+1,s),pt(j,s))
for s in (-1,1):
 rect(s*.47,0,.435,.0026);rect(0,s*.47,.0026,.435)
 rect(s*.78,0,.15,.009);rect(0,-.78,.009,.15)
 for i in range(1,8):
  w=.024 if i%2==0 else .012
  rect(s*.08*i,0,.0022,w);rect(0,s*.08*i,w,.0022)
me=bpy.data.meshes.new('Reticle');me.from_pydata(v,[],f)
o=bpy.data.objects.new('Sight',me);sc.collection.objects.link(o);o.parent=cam;o.visible_shadow=False
ink=bpy.data.materials.new('Ink');ink.diffuse_color=(.001,.001,.001,1);me.materials.append(ink)
save(name+'_Scope')
