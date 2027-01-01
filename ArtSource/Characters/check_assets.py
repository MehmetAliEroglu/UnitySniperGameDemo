"""Cross-file checks without a Unity installation. Run from the source folder."""
from config import *
import re,json,collections
from PIL import Image
assets=A.parents[1]
guids={}
for p in assets.rglob('*.meta'):
 m=re.search(r'^guid: ([0-9a-f]{32})',p.read_text(errors='ignore'),re.M)
 if m:guids.setdefault(m[1],[]).append(p)
for p in A.parent.rglob('*.meta'):
 if A in p.parents or p.stem=='Characters':
  assert Path(str(p)[:-5]).exists(),p
  assert len(guids[re.search(r'^guid: ([0-9a-f]{32})',p.read_text(),re.M)[1]])==1,p
for p in [A,*A.rglob('*')]:
 if p.suffix!='.meta': assert Path(str(p)+'.meta').exists(),p
for p in T.glob('*.png'):
 with Image.open(p) as im:
  n=2048 if p.name.startswith('Cloth') else 1024 if p.name.startswith('Kit') else 512
  assert im.size==(n,n)
  if 'Mask' in p.name or 'Scrim' in p.name:assert 'A' in im.getbands()
  im.verify()
for p in (A/'Materials').glob('*.mat'):
 s=p.read_text()
 ids=re.findall(r'fileID: 2800000, guid: ([0-9a-f]{32})',s)
 assert len(ids)==(2 if 'Scrim' in p.name else 6),p
 assert all(len(guids[i])==1 and T in guids[i][0].parents for i in ids)
 assert guids[ids[0]][0].name==p.stem+'.png.meta'
 assert '933532a4fcc9baf4fa0491de14d08ed7' in s
motion=json.loads((D/'motion.json').read_text())
cs=(A/'Scripts/KuzgunMixer.cs').read_text()
required=re.findall(r'"([a-zA-Z ]+)"',cs.split('Required = (')[1].split(').Split')[0])
assert set(''.join(required).split())==motion.keys()
assert len(motion)==36
assert len(list(A.rglob('*.fbx')))==30
data=json.loads((D/'inspection.json').read_text())
assert len(data)==29
for k in NAMES:
 modules=json.loads((D/(k+'.json')).read_text())['modules']
 assert len(modules)==data[k+'_Modules.fbx']['meshes'],k
 assert len([x for x in modules if x.startswith('Cowl')])==int('Sniper' in k)
 assert data[k+'.fbx']['bones']==53
 assert data[k+'.fbx']['meshes']==12+int('Sniper' in k)
 assert (A/'Enemies'/(k+'.fbx')).read_bytes()[:18]==b'Kaydara FBX Binary'
print('OK: metadata, atlas references, texture sizes, module sets, skeletons, LOD meshes, 36 clip keys.')
