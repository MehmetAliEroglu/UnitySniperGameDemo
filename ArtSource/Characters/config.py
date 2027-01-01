from pathlib import Path
D=Path(__file__).resolve().parent
A=D.parents[1]/'Assets/_Game/Characters'
T=A/'Textures'
NAMES='Rifleman Sniper Elite Heavy Scout Commander Operations EliteSniper MasterSniper'.split()
BIOMES='Woodland Desert Arctic Urban Night Autumn Mountain Canyon'.split()
# family, cloth, panels, webbing, foliage, dry fibre
PAL=[
'585c3f 353d2d 908365 736d51 646933 b9a579',
'b29870 8a7154 d9c399 998060 b09263 ddca99',
'ccd1ce 929fa7 f1efe5 989d99 aab9b8 e8e5da',
'626665 363e46 85837b 585e5d 757670 979896',
'343c40 202528 484e50 40444a 343b39 575958',
'846445 453f29 be9b59 716144 a07031 c6a360',
'64635c 494a41 938973 62594e 656452 9b947d',
'9d6349 643f31 c79067 876345 905637 d29b69']
# helmet,vest,pack,gloves,boot,goggles,mask,build,skin
KITS=[(1,1,1,1,1,0,0,1,0),(0,2,2,3,3,0,1,.97,1),(2,3,1,2,2,1,2,1.03,2),(3,4,3,2,2,2,3,1.14,3),(4,2,2,1,3,0,0,.94,4),(6,0,0,1,1,0,0,1.02,5),(5,3,1,2,2,3,3,1,2),(0,2,2,3,3,1,2,.985,3),(0,2,2,3,3,0,1,1.04,6)]
SN=(1,7,8)
# 8 x 4 semantic atlas shared by all outfits
SWATCH='cam field web pack boot trim strap dark steel gold lens ivory skin0 skin1 skin2 skin3 skin4 skin5 skin6 lips brow grey eye iris hair amber leaf straw stitch black navy patch'.split()
SKINS='bd8264 996344 754631 a87452 c89573 b07c60 94654d'.split()
for sub in ['BaseBody','Enemies','Heads','Equipment','Uniforms','Materials','Textures','Animations','Prefabs','LOD','Editor','Scripts']:
 (A/sub).mkdir(exist_ok=True,parents=True)
(D/'Previews').mkdir(exist_ok=True)
