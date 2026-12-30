Shader "Operations/Watershed/Current" {
 Properties { _Tier("Quality",Float)=2 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float _Tier;
 CBUFFER_END
 float4 _LWAir, _LWEye, _LWRing;
 struct V {float4 h:SV_POSITION;float3 p:TEXCOORD0;float fog:TEXCOORD1;float cascade:TEXCOORD2;};
 V vert(float3 pos:POSITION,float4 color:COLOR){
  V o;o.p=TransformObjectToWorld(pos);o.h=TransformWorldToHClip(o.p);o.fog=ComputeFogFactor(o.h.z);o.cascade=color.r;return o;
 }
 half4 frag(V i):SV_Target{
  float depth=LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.h)),_ZBufferParams);
  float d=max(0,depth+TransformWorldToView(i.p).z);
  float t=_Time.y;
  float2 u=i.p.xz+float2(0,t*.63);
  float2 q=i.p.xz*2.7;
  float phase=frac(t*1.3+frac(sin(dot(floor(q),float2(13.28,31.71)))*3572.43));
  float drops=_LWAir.w*(1-phase)*saturate(1-abs(length(frac(q)-.5)-phase*.47)*28);
  float wave=sin(u.x*7+u.y*3+sin(u.y*4))+sin(u.x*2-u.y*9+t);
  float age=t-_LWRing.w;
  float ring=saturate(1-abs(length(i.p.xz-_LWRing.xz)-age*1.26)*19)*saturate(1-age*.62);
  float3 n=normalize(float3(.043*wave+drops*.34,1,.07*sin(4*u.y+wave)+.18*ring));
  float3 v=SafeNormalize(_WorldSpaceCameraPos-i.p);
  float f=pow(1-saturate(dot(n,v)),4);
  Light sun=GetMainLight();
  float3 c=lerp(float3(.16,.38,.31),float3(.012,.095,.123),saturate(d*.52));
  c*=.23+sun.color*.65;
  float3 reflection=unity_FogColor.rgb;
  if(_Tier>=2)reflection=GlossyEnvironmentReflection(reflect(-v,n),.13,1);
  c=lerp(c,reflection,.16+.56*f);
  c+=sun.color*pow(saturate(dot(n,normalize(v+sun.direction))),145);
  float foam=(1-smoothstep(.03,.52,d))*saturate(.44+wave*.34)+i.cascade*(.35+.18*sin(i.p.y*14+6*t+wave));
  return half4(MixFog(c+foam*.48+ring*.18+drops*.15,i.fog),saturate(.42+d*.29+f+foam));
 }
 ENDHLSL
 }
 }
}
