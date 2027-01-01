Shader "Operations/Watershed/Horizon" {
 SubShader {
 Tags {"Queue"="Background" "RenderType"="Background" "RenderPipeline"="UniversalPipeline" "PreviewType"="Skybox"}
 Cull Off ZWrite Off
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 float4 _LWSun,_LWAir;
 struct V { float4 h:SV_POSITION;float3 d:TEXCOORD0;};
 V vert(float3 p:POSITION){V o;o.h=TransformObjectToHClip(p);o.d=p;return o;}
 float hash(float2 p){return frac(sin(dot(p,float2(13.753,37.431)))*3812.63);}
 float fb(float2 p){
  float2 b=floor(p),q=frac(p);q=q*q*(3-2*q);
  return lerp(lerp(hash(b),hash(b+float2(1,0)),q.x),lerp(hash(b+float2(0,1)),hash(b+1),q.x),q.y);
 }
 half4 frag(V i):SV_Target {
  float3 d=normalize(i.d);float day=_LWSun.w;
  float2 p=d.xz/max(.08,d.y)*1.32+_Time.y*.008;
  float c=fb(p)*.54+fb(p*2.1)*.26+fb(p*5)*.15+fb(p*12)*.05;
  float cloud=smoothstep(.65-_LWAir.z*.47,.82-_LWAir.z*.43,c);
  float3 col=lerp(unity_FogColor.rgb,lerp(float3(.005,.012,.039),float3(.12,.34,.65),day),saturate(d.y*2.53));
  col+=step(.9986,hash(floor(d.xz*594)))*(1-day)*saturate(d.y*4);
  float a=saturate(dot(d,_LWSun.xyz));
  float rays=.58+.42*sin(21*atan2(d.z-_LWSun.z,d.x-_LWSun.x)+c);
  col+=(pow(a,1600)*6+pow(a,24)*.37*rays)*lerp(float3(.34,.43,.68),float3(1,.69,.37),day);
  return half4(lerp(col,unity_FogColor.rgb*(.77+.51*c),cloud*saturate(d.y*7)),1);
 }
 ENDHLSL
 }
 }
}
