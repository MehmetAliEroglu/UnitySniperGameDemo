Shader "Operations/Ground" {
Properties { _Grass("Field", Color)=(0.28,0.4,0.22,1) _Stone("Stone",Color)=(.34,.31,.29,1) }
SubShader {
Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
Pass {
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Frag
#pragma multi_compile_fog
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
CBUFFER_START(UnityPerMaterial)
float4 _Grass, _Stone;
CBUFFER_END
struct Attributes {float4 pos:POSITION;float3 n:NORMAL;float4 mask:COLOR;};
struct Vary {float4 clip:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float4 mask:COLOR;float fog:TEXCOORD2;};
Vary Vert(Attributes a){
 Vary o; o.p=TransformObjectToWorld(a.pos.xyz); o.clip=TransformWorldToHClip(o.p); o.n=TransformObjectToWorldNormal(a.n);
 o.mask=a.mask; o.fog=ComputeFogFactor(o.clip.z); return o;
}
float grain(float2 v){float3 p=frac(v.xyx*float3(.1031,.11369,.13787)); p+=dot(p,p.yzx+19.19); return frac((p.x+p.y)*p.z);}
half4 Frag(Vary i):SV_Target{
 float3 n=normalize(i.n);
 float detail=grain(floor(i.p.xz*12))*.08+grain(floor(i.p.xz*2))*.06+.91;
 float3 grass=_Grass.rgb*(.65+i.mask.g*.65);
 float3 base=lerp(grass,_Stone.rgb,saturate((1-n.y)*8+i.mask.b*.4));
 float3 track=lerp(float3(.25,.17,.095),float3(.095,.095,.085),smoothstep(.85,.91,i.mask.r));
 base=lerp(base,track,smoothstep(.41,.49,i.mask.r+detail*.04))*detail;
 Light sun=GetMainLight(TransformWorldToShadowCoord(i.p));
 base*=SampleSH(n)+sun.color*(saturate(dot(n,sun.direction))*sun.shadowAttenuation)+.12;
 return half4(MixFog(base,i.fog),1);
}
ENDHLSL
}
UsePass "Universal Render Pipeline/Lit/ShadowCaster"
UsePass "Universal Render Pipeline/Lit/DepthOnly"
}
}
