"""Cross-check exported model reports, URP packing, action tracks and original sound files."""
import json,wave,csv,hashlib
from pathlib import Path
from PIL import Image,ImageChops
from design import models

root=Path(__file__).resolve().parent
assets=root.parents[1]/'Assets/_Game/Arsenal'
actions=set("Idle Equip Unequip Fire Reload EmptyReload Inspect Sprint AimDownSight AimExit".split())
sounds=set()
results={}
for k in models:
    local=root/k
    validation=json.loads((local/'validation.json').read_text())
    assert validation['blend']==validation['fbx']
    assert (assets/'Models'/(k+'.fbx')).read_bytes().startswith(b'Kaydara FBX')
    assert (local/(k+'.blend')).is_file()
    take=json.loads((assets/'Animations'/k/'Actions.json').read_text())['tracks']
    assert len(take)==10 and {t['name'] for t in take}==actions
    for t in take:
        keys=[v['t'] for v in t['keys']]
        assert t['length']>0 and keys==sorted(set(keys)) and keys[0]==0 and keys[-1]==1
    samples=[]
    for name in ['Fire','Quiet','Seat','Bolt','Reload','Equip']:
        f=assets/'Audio/Resources/Arsenal'/k/(name+'.wav')
        with wave.open(str(f)) as source:
            assert source.getframerate()==32000 and source.getsampwidth()==2
            raw=source.readframes(source.getnframes())
            assert any(raw)
            sounds.add(hashlib.sha256(raw).digest())
            samples.append(name)
    size=4096 if k=='Eclipse' else 2048
    textures={}
    for tag in ['Albedo','Normal','Metallic','Smoothness','MetallicSmoothness','AO']:
        p=assets/'Textures'/k/(k+'_'+tag+'.png')
        im=Image.open(p)
        assert im.size==(size,size)
        textures[tag]=im
    for channel,tag in [('R','Metallic'),('A','Smoothness')]:
        assert not ImageChops.difference(textures['MetallicSmoothness'].getchannel(channel),textures[tag].convert('L')).getbbox()
    for shot in ['Right','Side','FPS','Perspective','Wireframe','Detail']:
        Image.open(local/'Previews'/(shot+'.png')).verify()
    results[k]=dict(LOD=validation['fbx']['triangles'],px=size,tracks=len(take),audio=samples,renders=6)
assert len(sounds)==36
assert len(list(csv.DictReader((root/'Balance.csv').open(encoding='utf-8-sig'))))==22
Image.open(root/'Collection.png').verify()
(root/'audit.json').write_text(json.dumps(results,indent=2))
print('6 models / 60 tracks / 36 unique samples / 37 images / 22 balance rows')
