"""Emit URP assets using stable deterministic GUIDs, preserving all existing .meta files."""
import json,hashlib,re
from config import *
def meta(p,settings):
 path=Path(str(p)+'.meta')
 if not path.exists():
  guid=hashlib.sha256(('Kuzgun/'+p.relative_to(A.parent).as_posix()).encode()).hexdigest()[:32]
  path.write_text('fileFormatVersion: 2\nguid: '+guid+'\n'+settings.strip()+'\n')
 return re.search('guid: (.*)',path.read_text())[1]
refs={}
for p in T.glob('*.png'):
 ref=p.stem;isnormal=ref.endswith(('Normal','Weave'))
 refs[ref]=meta(p,f"""TextureImporter:
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: {int(ref.split('_')[-1] in BIOMES)}
  isReadable: 0
  textureType: {int(isnormal)}
  textureShape: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    aniso: 4
    wrapU: {int(ref!='Weave')}
    wrapV: {int(ref!='Weave')}
    wrapW: 1
  alphaUsage: 1
  alphaIsTransparency: {int(ref.startswith('Scrim'))}""")
for atlas in ['Cloth','Kit','Scrim']:
 for b in BIOMES:
  name=atlas+'_'+b;cut=atlas=='Scrim'
  keys=['_ALPHATEST_ON'] if cut else ['_DETAIL_MULX2','_METALLICSPECGLOSSMAP','_NORMALMAP','_OCCLUSIONMAP']
  tex={'_BaseMap':name,'_MainTex':name}
  if not cut:tex.update(_MetallicGlossMap=atlas+'_Mask',_BumpMap=atlas+'_Normal',_OcclusionMap=atlas+'_AO',_DetailNormalMap='Weave')
  mat="""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_Name: NAME
  m_Shader: {fileID: 4800000, guid: 933532a4fcc9baf4fa0491de14d08ed7, type: 3}
  m_Parent: {fileID: 0}
  m_ValidKeywords:
KEYS
  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: 1
  m_DoubleSidedGI: 1
  m_CustomRenderQueue: QUEUE
  stringTagMap:
    RenderType: TAGNAME
  disabledShaderPasses: []
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:
""".replace('TAGNAME','TransparentCutout' if cut else 'Opaque').replace('NAME',name).replace('KEYS','\n'.join('  - '+x for x in keys)).replace('QUEUE','2450' if cut else '-1')
  if not cut:
   mat+='''    - _DetailAlbedoMap:
        m_Texture: {fileID: 0}
        m_Scale: {x: 8, y: 8}
        m_Offset: {x: 0, y: 0}
'''
  for prop,tag in tex.items():
   mat+=f"""    - {prop}:
        m_Texture: {{fileID: 2800000, guid: {refs[tag]}, type: 3}}
        m_Scale: {{x: 1, y: 1}}
        m_Offset: {{x: 0, y: 0}}
"""
  p=A/'Materials'/(name+'.mat')
  p.write_text(mat+"""    m_Ints: []
    m_Floats:
    - _AlphaClip: CUT
    - _Cutoff: 0.44
    - _Cull: 0
    - _Smoothness: GLOSS
    - _Metallic: 0
    - _BumpScale: 0.65
    - _DetailNormalMapScale: 0.42
    - _OcclusionStrength: 0.82
    - _WorkflowMode: 1
    - _Surface: 0
    - _ZWrite: 1
    m_Colors:
    - _BaseColor: {r: 1, g: 1, b: 1, a: 1}
    - _Color: {r: 1, g: 1, b: 1, a: 1}
""".replace('CUT',str(int(cut))).replace('GLOSS','0.18' if cut else '1'))
  meta(p,'NativeFormatImporter:\n  mainObjectFileID: 2100000')
lod={}
for k,kit in zip(NAMES,KITS):
 info=json.loads((D/(k+'.audit.json')).read_text())
 assert not any(info[key] for key in ('tiny','collapsedUV','invalidNormalsOrWeights'))
 assert all(x<=v<=y for x,y,v in zip([35000,15000,5000,1500],[55000,25000,10000,3000],info['levels']))
 lod[k]={'triangles':info['levels'],'modules':dict(zip('headgear vest pack gloves boots eyewear mask build portrait'.split(),kit))}
(A/'LOD/Kuzgun.json').write_text(json.dumps(lod,indent=2))
source=(A.parents[1]/'Resources/Models/Characters/Soldier_Male.fbx.meta').read_text().split('ModelImporter:',1)[1]
settings='ModelImporter:'+source.replace('materialImportMode: 2','materialImportMode: 0').replace('isReadable: 1','isReadable: 0').replace('preserveHierarchy: 0','preserveHierarchy: 1').replace('optimizeBones: 1','optimizeBones: 0').replace('animationCompression: 1','animationCompression: 0')
for p in [A,*A.rglob('*')]:
 if p.is_dir():meta(p,'folderAsset: yes\nDefaultImporter: {}')
 elif p.suffix=='.fbx':meta(p,settings if p.stem=='Kuzgun' else settings.replace('importAnimation: 1','importAnimation: 0'))
 elif p.suffix=='.cs':meta(p,'MonoImporter: {serializedVersion: 2, defaultReferences: [], executionOrder: 0}')
 elif p.suffix=='.json':meta(p,'TextScriptImporter: {}')
print('Textures',len(refs),'Models',len(lod),'Materials',len(list(A.rglob('*.mat'))))
