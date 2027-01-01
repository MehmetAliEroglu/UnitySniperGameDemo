Shader "Operations/Watershed/Pane"
{
 // Window glass: a thin reflective film over whatever stands behind it.
 Properties {_Tier("Quality",Float)=2}
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10"}
 Pass {
 Tags {"LightMode"="UniversalForwardOnly"}
 Blend One OneMinusSrcAlpha
 ZWrite Off
 Cull Back
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex VS
 #pragma fragment PS
 #pragma multi_compile_instancing
 #pragma multi_compile_fog
 #include "Living.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float _Tier;
 CBUFFER_END
 struct A {float4 p:POSITION;float3 n:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 h:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float fog:TEXCOORD2;};
 V VS(A i){
  UNITY_SETUP_INSTANCE_ID(i);
  V o;o.p=TransformObjectToWorld(i.p.xyz);o.n=TransformObjectToWorldNormal(i.n);
  o.h=TransformWorldToHClip(o.p);o.fog=ComputeFogFactor(o.h.z);return o;
 }
 half4 PS(V i):SV_Target{
  float3 v=SafeNormalize(_WorldSpaceCameraPos-i.p),n=normalize(i.n);
  n=normalize(n+(field(i.p.xy*1.6+i.p.z)-.5)*.018);
  float f=.05+.95*pow(1-saturate(dot(n,v)),5);
  Light sun=GetMainLight();
  float3 r=GlossyEnvironmentReflection(reflect(-v,n),.04,1);
  float3 c=r*f+sun.color*(pow(saturate(dot(n,SafeNormalize(v+sun.direction))),900)*4);
  // Grime and rain streaks catch a little light.
  float dirt=.05+.06*field(i.p.xy*9+i.p.z*7)+.10*_LWAir.w*field(float2(i.p.x*30+i.p.z*30,i.p.y*3+_Time.y*2));
  c+=SampleSH(n)*float3(.62,.70,.68)*dirt;
  float a=saturate(f+dirt+.10);
  return half4(MixFogColor(c,unity_FogColor.rgb*a,i.fog),a);
 }
 ENDHLSL
 }
 }
}
