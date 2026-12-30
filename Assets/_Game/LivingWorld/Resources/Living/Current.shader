Shader "Operations/Watershed/Current" {
 // Rivers, sea and waterfalls. Colour: flow direction in RG, falling water in B, turbulence in A.
 Properties {
  _Ripple("Tileable normal XY, height",2D)="gray"{}
  _Tier("Quality",Float)=2
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
 Pass {
 Tags {"LightMode"="UniversalForwardOnly"}
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off
 Cull Off
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile _ _ADDITIONAL_LIGHTS
 #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
 #include "Living.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float _Tier;
 CBUFFER_END
 TEXTURE2D(_Ripple); SAMPLER(sampler_Ripple);
 float4 _LWRing;
 float4 _LWStone[16];       // boulders near the camera: centre and radius at the water line
 struct A {float4 p:POSITION;float4 c:COLOR;float2 uv:TEXCOORD0;};
 struct V {float4 h:SV_POSITION;float3 p:TEXCOORD0;float4 c:TEXCOORD1;float2 uv:TEXCOORD2;float fog:TEXCOORD3;};
 V vert(A i){
  V o;o.p=TransformObjectToWorld(i.p.xyz);o.c=i.c;o.uv=i.uv;
  if(i.c.b>.5)o.p+=float3(1,.2,1)*(sin(_Time.y*float3(5.3,7.1,4.7)+i.p.y*2.3+i.uv.x*9)*.05*saturate(i.uv.y));
  o.h=TransformWorldToHClip(o.p);o.fog=ComputeFogFactor(o.h.z);return o;
 }
 float3 Wave(float2 uv){return SAMPLE_TEXTURE2D(_Ripple,sampler_Ripple,uv).xyz;}
 // Two half-shifted phases carry the pattern along the current without stretching it.
 float3 Drift(float2 q,float2 f,float scale,float rate){
  float t=_Time.y*rate,a=frac(t),b=frac(t+.5),w=abs(a*2-1);
  float3 x=Wave((q-f*(a-.5)/rate)*scale),y=Wave((q-f*(b-.5)/rate)*scale+.37);
  return lerp(x,y,w);
 }
 half4 frag(V i):SV_Target{
  float2 screen=GetNormalizedScreenSpaceUV(i.h);
  float3 v=SafeNormalize(_WorldSpaceCameraPos-i.p);
  float eye=-TransformWorldToView(i.p).z,dist=distance(_WorldSpaceCameraPos,i.p);
  float bed=LinearEyeDepth(SampleSceneDepth(screen),_ZBufferParams)-eye;
  Light sun=GetMainLight(TransformWorldToShadowCoord(i.p),i.p,half4(1,1,1,1));
  float3 light=sun.color*sun.shadowAttenuation;
  if(i.c.b>.5){
   // Free falling sheet: strands accelerate downwards and break into spray.
   float t=_Time.y,y=i.uv.y;
   float s=Wave(float2(i.uv.x*.9,y*.35+t*.55)).z*.62+Wave(float2(i.uv.x*2.3+.4,y*.8+t*.95)).z*.5;
   float edge=smoothstep(0,.16,i.uv.x)*smoothstep(1,.84,i.uv.x);
   float a=saturate(smoothstep(.38,.72,s)*.9+.18+.35*saturate(y*.25))*smoothstep(0,.2,edge*(.6+s*.6));
   float3 c=lerp(float3(.30,.42,.44),float3(.90,.95,.97),smoothstep(.45,.85,s))*(SampleSH(float3(0,1,0))+light*.55);
   return half4(MixFog(c,i.fog),saturate(a*saturate(bed*3+.15)));
  }
  float2 q=i.p.xz,flow=(i.c.rg*2-1)*1.7,base=flow;
  float wake=0;
  [loop] for(int k=0;k<16;k++){
   // Potential flow around a cylinder bends the current past every boulder.
   float R=_LWStone[k].w;if(R<=0)break;
   float2 d=q-_LWStone[k].xz;float r2=max(dot(d,d),R*R);
   if(r2>R*R*36)continue;
   float2 n=d*rsqrt(r2);
   flow-=R*R/r2*(2*dot(base,n)*n-base);
   float2 along=base/max(.05,length(base));
   float back=dot(d,along),side=abs(dot(d,float2(-along.y,along.x)));
   wake+=saturate(1-side/(R*(.7+.16*back/R)))*smoothstep(0,R,back)*saturate(1-back/(R*6))*saturate(length(base));
   wake+=saturate(1-abs(sqrt(r2)-R*1.05)/(R*.35))*.6*saturate(length(base));
  }
  float3 a=Drift(q,flow,.16,.45),b=Drift(q.yx*float2(1,-1),float2(flow.y,-flow.x)*1.25,.47,.7);
  float2 tilt=(a.xy*2-1)*.55+(b.xy*2-1)*.42;
  if(_Tier>1&&dist<40)tilt+=(Drift(q,flow*1.4,1.35,.9).xy*2-1)*.35*saturate(1-dist/40);
  float calm=lerp(.30,1,saturate(length(flow)*.7+i.c.a))*lerp(1,.35,saturate(dist/420));
  // Rain rings and the walker's own ripple.
  float2 g=q*2.7;float ph=frac(_Time.y*1.3+hash21(floor(g)));float2 r=frac(g)-.5;float dr=length(r);
  tilt+=r/max(dr,.01)*(saturate(1-abs(dr-ph*.47)*16)*(1-ph)*_LWAir.w*1.1);
  float age=_Time.y-_LWRing.w;float2 e=q-_LWRing.xz;float de=length(e);
  float ring=saturate(1-abs(de-age*1.26)*9)*saturate(1-age*.62)*step(0,age);
  tilt+=e/max(de,.01)*ring*.9;
  float3 n=normalize(float3(tilt.x*.24*calm+0,1,tilt.y*.24*calm));
  if(dot(n,v)<.02)n=normalize(n+v*(.04-dot(n,v)));
  float d=max(0,bed);
  float3 under;
  #if !defined(LIVING_NO_REFRACTION)
  float2 bent=screen+n.xz*saturate(d*.6)*.045/max(1,eye*.12);
  float bent_d=LinearEyeDepth(SampleSceneDepth(bent),_ZBufferParams)-eye;
  if(bent_d<.02){bent=screen;bent_d=d;}
  d=lerp(d,bent_d,.7);under=SampleSceneColor(bent);
  #endif
  // Red dies first: shallow water stays clear, pools turn bottle green, then near black.
  float3 pass=exp(-d*float3(.92,.36,.30));
  float3 body=float3(.020,.062,.052)*(SampleSH(float3(0,1,0))*1.6+light*.75)*(1+i.c.a*.7);
  float3 c=_Tier>0?under*pass+body*(1-pass):lerp(float3(.10,.20,.17),float3(.02,.07,.07),saturate(d*.5))*(SampleSH(n)+light*.5);
  float f=.02+.98*pow(1-saturate(dot(n,v)),5);
  float3 mirror=_Tier>=2?GlossyEnvironmentReflection(reflect(-v,n),.06,1):unity_FogColor.rgb;
  c=lerp(c,mirror,f);
  float3 h=SafeNormalize(v+sun.direction);
  c+=light*(pow(saturate(dot(n,h)),420)*5*(1-_LWAir.z*.7));
  #if defined(_ADDITIONAL_LIGHTS)||defined(_CLUSTER_LIGHT_LOOP)
  InputData inputData=(InputData)0;inputData.positionWS=i.p;inputData.normalizedScreenSpaceUV=screen;
  uint count=GetAdditionalLightsCount();
  LIGHT_LOOP_BEGIN(count)
   Light l=GetAdditionalLight(lightIndex,i.p);
   c+=l.color*(l.distanceAttenuation*(pow(saturate(dot(n,SafeNormalize(v+l.direction))),160)*2+.03));
  LIGHT_LOOP_END
  #endif
  float lace=a.z*.6+b.z*.55;
  float shore=1-smoothstep(.02,.42,bed);
  float foam=saturate(smoothstep(.62-.34*shore,.84-.30*shore,lace)*(shore*.85+saturate(wake)*.8+i.c.a*.75)+shore*shore*.12);
  c=lerp(c,(SampleSH(float3(0,1,0))+light*.6)*float3(.80,.86,.87),foam*.82);
  float alpha=_Tier>0?saturate(bed*9):saturate(.45+d*.35+f+foam);
  return half4(MixFog(c,i.fog),alpha);
 }
 ENDHLSL
 }
 }
}
