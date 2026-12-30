"""Unity 6 URP Lit asset serialization. Never replace existing importer GUIDs."""
from pathlib import Path
import re,hashlib,sys
from design import models
root=Path(__file__).resolve().parents[2]/'Assets'
def metadata(path,settings):
 meta=Path(str(path)+'.meta')
 if not meta.exists():
  key=str(path.relative_to(root)) if path.is_relative_to(root) else 'K17/'+path.name
  guid=hashlib.sha256(('SniperDemo/'+key).encode()).hexdigest()[:32]
  meta.write_text('fileFormatVersion: 2\nguid: '+guid+'\n'+settings+'\n')
 return re.search('guid: (.*)',meta.read_text())[1]
def write(k,d,t):
 ids={}
 for x in t.glob(k+'_*.png'):
  tag=x.stem.split('_')[-1]
  ids[tag]=metadata(x,f"""TextureImporter:
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: {int(tag=='Albedo')}
  isReadable: 0
  textureType: {int(tag=='Normal')}
  textureShape: 1
  maxTextureSize: {4096 if k=='Eclipse' else 2048}
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    aniso: 4
    wrapU: 1
    wrapV: 1
    wrapW: 1
  alphaUsage: 1
  alphaIsTransparency: 0""")
 mat=d/(k+'.mat')
 mapping={'_BaseMap':'Albedo','_MainTex':'Albedo','_BumpMap':'Normal','_MetallicGlossMap':'MetallicSmoothness'}
 if 'AO' in ids:mapping['_OcclusionMap']='AO'
 txt="""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_Name: NAME
  m_Shader: {fileID: 4800000, guid: 933532a4fcc9baf4fa0491de14d08ed7, type: 3}
  m_Parent: {fileID: 0}
  m_ValidKeywords:
  - _METALLICSPECGLOSSMAP
  - _NORMALMAP
  - _OCCLUSIONMAP
  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: 1
  m_CustomRenderQueue: -1
  stringTagMap:
    RenderType: Opaque
  disabledShaderPasses: []
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:
""".replace('NAME',k)
 if 'AO' not in ids:txt=txt.replace('  - _OCCLUSIONMAP\n','')
 for prop,tag in mapping.items():
  txt+=f"""    - {prop}:
        m_Texture: {{fileID: 2800000, guid: {ids[tag]}, type: 3}}
        m_Scale: {{x: 1, y: 1}}
        m_Offset: {{x: 0, y: 0}}
"""
 mat.write_text(txt+"""    m_Ints: []
    m_Floats:
    - _Smoothness: 1
    - _Metallic: 1
    - _BumpScale: 1
    - _OcclusionStrength: 1
    - _WorkflowMode: 1
    - _Surface: 0
    - _ZWrite: 1
    m_Colors:
    - _BaseColor: {r: 1, g: 1, b: 1, a: 1}
    - _Color: {r: 1, g: 1, b: 1, a: 1}
""")
 metadata(mat,'NativeFormatImporter:\n  mainObjectFileID: 2100000')
if __name__=='__main__':
 if len(sys.argv)>1:
  d=Path(sys.argv[1]);write('K17',d/'Unity',d/'Textures')
 else:
  a=root/'_Game/Arsenal'
  for k in models:write(k,a/'Materials',a/'Textures'/k)
  for x in [a.parent,a,*a.rglob('*')]:
   if x.suffix=='.meta':continue
   imp={'.cs':'MonoImporter: {serializedVersion: 2, defaultReferences: [], executionOrder: 0}', '.fbx':'ModelImporter:\n  serializedVersion: 22200\n  materials:\n    materialImportMode: 0\n  importAnimation: 0\n  meshes:\n    globalScale: 1\n    fileIdsGeneration: 2\n    useFileUnits: 1\n    useFileScale: 1', '.wav':'AudioImporter:\n  serializedVersion: 8\n  forceToMono: 1','.json':'TextScriptImporter: {}'}
   if x.is_dir(): metadata(x,'folderAsset: yes\nDefaultImporter: {}')
   elif x.suffix in imp:metadata(x,imp[x.suffix])
if __name__=='__main__' and len(sys.argv)==1:
 metadata(a/'Textures/Plume.png','TextureImporter:\n  serializedVersion: 13\n  textureType: 0\n  alphaUsage: 1\n  alphaIsTransparency: 1')
