"""Biome trims. Each asset binds to the same shoulder and hood pose."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
sys.argv=sys.argv[:sys.argv.index('--')+1]+['Sniper','ornaments']
from forge import *
for i,key in enumerate(BIOMES):
 for j in range(58):
  a=2.399*j
  neck=j<36
  h=rand(140,150) if neck else rand(164,180)
  if not neck and cos(a)>.37:continue
  x=(21 if neck else 13.6)*sin(a);y=-(17.3 if neck else 14.5)*cos(a)
  p=V((x,y,h));u=V((sin(a),-cos(a),0));v=V((cos(a),sin(a),0))
  part(key,'Torso' if neck else 'Head')
  k='straw' if j%2==1 else 'leaf'
  length=rand(6,13)
  if i in (0,5,6):
   # Beech, lobed oak and bunches of mountain needles
   pts=[]
   ws=([.18,.73,1,.79,.4,.03] if i==0 else [.1,.78,.56,1,.68,.91,.5,.07] if i==5 else [.22,.49,.35,.05])
   for t,w in enumerate(ws):
    f=t/(len(ws)-1);q=p+u*(2.74*sin(f*2.4)+.4)+V((0,0,-length*f))+v*f*2.8*sin(a*2)
    pts.append([q+v*d*w*(2.23 if i==5 else 1.56)-u*abs(d)*.4 for d in (-1,0,1)])
   loft(k,pts,False,True,openring=True)
  elif i in (3,4):
   # Bound scrim edge and open cable loops
   if j%2:continue
   tube('strap' if i==3 else 'black',[p,p+u*2+V((0,0,-4)),p+u*2+v*2+V((0,0,-6)),p+u*1.5+v*4+V((0,0,-4)),p+v*4],.38 if i==3 else .28,4)
  else:
   # Sand wraps, short snow tabs or split ochre fringe
   width={1:1.24,2:2.17,7:.73}[i]
   length*={1:1.18,2:.66,7:1.37}[i]
   for span in range(2 if i==7 else 1):
    loft(k,[[p+u*(1+1.66*sin(f*2.7))+v*(d*width+span*1.6+f*sin(a))+V((0,0,-length*f+rand(-.24,.24)))for d in (-1,1)]for f in (0,.42,.75,1)],False,True,openring=True)
buildparts()
import forge;source=forge.source
for o in source:print(o.name,count(o))
export(A/'Uniforms'/'Seasonal.fbx',source)
bpy.ops.file.pack_all();bpy.ops.wm.save_as_mainfile(filepath=str(D/'Seasonal.blend'))
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(A/'Uniforms'/'Seasonal.fbx'),use_anim=False)
for key in BIOMES:
 ob=bpy.data.objects[key]
 assert ob.find_armature() and ob.data.uv_layers.active and ob.data.materials[0]
 assert all(v.groups and .99<v.normal.length<1.01 for v in ob.data.vertices)
