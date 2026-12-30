Shader "Operations/Watershed/Surface"
{
 Properties {
  _BaseMap("Atlas",2D)="white"{}
  _Data("Linear XY normal, height, gloss",2D)="gray"{}
  _Kind("0 prop,1 ground,2 fabric,3 wing,4 glass,5 mammal",Float)=0
  _Biome("Biome",Float)=1
  _Tier("Quality",Float)=2
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest"}
 Cull Off
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float _Kind,_Biome,_Tier;
 CBUFFER_END
 TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
 TEXTURE2D(_Data); SAMPLER(sampler_Data);
 float4 _LWAir, _LWEye, _LWWind;
 struct InputLW {float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;float4 mask:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct PixelLW {float4 clipPos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float4 mask:COLOR;float fog:TEXCOORD3;};
 float tileID(float2 uv){return floor(uv.x*8)+floor((1-uv.y)*4)*8;}
 PixelLW VS(InputLW i){
  UNITY_SETUP_INSTANCE_ID(i);
  PixelLW o;
  float3 p=TransformObjectToWorld(i.p.xyz);
  float3 offset=p-TransformObjectToWorld(float3(0,0,0));
  float id=tileID(i.uv);
  float t=_Time.y;
  if(_Kind==0 && ((id>0&&id<10)||id==14||id==15)){
    float weight=saturate(offset.y*(id==8||id==9?3:.18));
    p.xz+=sin(dot(p.xz,float2(.46,.24))+1.7*t+offset.y)*weight*(_LWWind.xz*.017+float2(.026,.009));
    float2 d=p.xz-_LWEye.xz;
    p.xz+=d*saturate(1-length(d))*weight*.72;
  }
  if(_Kind==2)p.z+=.13*sin(6*p.x+t*3.7)*saturate(length(offset));
  if(_Kind==3)p.y+=abs(offset.x)*.66*sin(16*t);
  if(_Kind==5)p.z+=sin(12*t+sign(offset.x)*1.57+step(0,offset.z)*3.14)*max(0,.6-offset.y)*.35;
  o.p=p;o.clipPos=TransformWorldToHClip(p);o.n=TransformObjectToWorldNormal(i.n);
  o.uv=i.uv;o.mask=i.mask;o.fog=ComputeFogFactor(o.clipPos.z);return o;
 }
 half4 Cut(PixelLW i):SV_Target{
  if(_Kind!=1)clip(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).a-.44);
  return 0;
 }
 ENDHLSL
 Pass {
 Tags {"LightMode"="UniversalForwardOnly"}
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex VS
 #pragma fragment PS
 #pragma multi_compile_instancing
 #pragma multi_compile_fog
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #pragma multi_compile _ _ADDITIONAL_LIGHTS
 float hash21(float2 p){float3 a=frac(p.xyx*float3(.1137,.117,.142));a+=dot(a,a.yzx+13.2);return frac((a.x+a.y)*a.z);}
 float field(float2 p){
  float2 r=floor(p),f=frac(p);f=f*f*(3-2*f);
  return lerp(lerp(hash21(r),hash21(r+float2(1,0)),f.x),lerp(hash21(r+float2(0,1)),hash21(r+1),f.x),f.y);
 }
 struct LayerLW {float3 rgb;float4 data;};
 LayerLW sampleTile(float id,float2 p,float mip){
  float2 uv=(float2(fmod(id,4),3-floor(id*.25))+.024+frac(p)*.952)*.25;
  LayerLW o;o.rgb=SAMPLE_TEXTURE2D_LOD(_BaseMap,sampler_BaseMap,uv,mip).rgb;
  o.data=SAMPLE_TEXTURE2D_LOD(_Data,sampler_Data,uv,mip);return o;
 }
 LayerLW mergeLW(LayerLW a,LayerLW b,float w){
  w=saturate(w+(b.data.z-a.data.z)*w*(1-w)*1.43);
  LayerLW o;o.rgb=lerp(a.rgb,b.rgb,w);o.data=lerp(a.data,b.data,w);return o;
 }
 half4 PS(PixelLW i,FRONT_FACE_TYPE facing:FRONT_FACE_SEMANTIC):SV_Target{
  float3 p=i.p,n=normalize(i.n)*IS_FRONT_VFACE(facing,1,-1);
  float3 view=SafeNormalize(_WorldSpaceCameraPos-p);
  float dist=distance(p,_WorldSpaceCameraPos);
  float3 albedo;float4 data;float metal=0;
  if(_Kind==1){
   float2 q=p.xz*.206;
   float mip=clamp(log2(max(.001,length(fwidth(q))*512)),0,5);
   float macro=field(p.xz*.038);float grain=field(q*.83);
   float wet=i.mask.b;float forest=i.mask.g;
   float baseID=_Biome==2?5:(_Biome==3||_Biome==4?4:2);
   if(i.mask.a>.52)baseID=13;
   float soil=wet>.6?3:wet>.36?0:1;
   if(forest>.5 && _Biome<2)soil=_Biome==1?12:11;
   if(_Biome==2)soil=6;
   LayerLW g=sampleTile(baseID,q,mip);
   if(_Tier>=2)g=mergeLW(g,sampleTile(baseID,float2(-q.y,q.x)*.73+1.34,mip),smoothstep(.18,.84,grain));
   g=mergeLW(g,sampleTile(soil,q*.89,mip),smoothstep(.22,.82,macro*.65+forest*.48+wet*.17));
   float slope=smoothstep(.075,.38,1-n.y+max(p.y-49,0)*.0018);
   if(slope>0){
    float3 a=pow(abs(n),4);a/=max(.001,a.x+a.y+a.z);
    LayerLW r=sampleTile(7,q,mip);
    if(_Tier>0)r=mergeLW(r,mergeLW(sampleTile(7,p.zy*.18,mip),sampleTile(7,p.xy*.18,mip),a.z/max(.001,a.x+a.z)),1-a.y);
    g=mergeLW(g,r,slope);
   }
   if(i.mask.r>.26){
    float track=i.mask.r+grain*.045;
    g=mergeLW(g,sampleTile(8,q,mip),smoothstep(.43,.61,track));
    g=mergeLW(g,sampleTile(_Biome==8?10:9,q,mip),smoothstep(.678,.832,track));
   }
   data=g.data;albedo=g.rgb*(.78+.36*macro);
   if(_Tier>1 && dist<82)data.xy+=.3*(sampleTile(8,q*4,mip+1).data.xy-.5);
   float pool=smoothstep(.51,.64,_LWAir.x*(.36+wet*.3+grain*.46)-abs(n.y-1)*4);
   data.a=lerp(data.a,.97,pool);data.xy=lerp(data.xy,.5,pool);
   albedo*=1-pool*.46;
   if(i.mask.r>.72){
    float crack=1-smoothstep(.004,.018,abs(field(p.xz*.5+grain*.15)-.45));
    float tread=1-smoothstep(.004,.023,abs(i.mask.r-.9));
    albedo*=1-.3*crack-.14*tread*(.81+.19*sin(p.x*28));
   }
  }else{
   float4 c=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);
   clip(c.a-.44);albedo=c.rgb;data=SAMPLE_TEXTURE2D(_Data,sampler_Data,i.uv);
   float id=tileID(i.uv);metal=id==26?.74:0;
   if(id>0 && id<16 && _Biome!=1){
     float3 tint=_Biome==3||_Biome==4?float3(1,.77,.39):float3(.34,.69,.24);
     albedo=lerp(albedo,dot(albedo,float3(.27,.59,.14))*tint,.85);
   }
   if(_Kind==4)albedo=lerp(albedo,GlossyEnvironmentReflection(reflect(-view,n),.12,1),.52);
  }
  n=normalize(n+float3(data.x-.5,0,data.y-.5)*.78);
  float snow=saturate((_LWAir.y+(_Biome==2?.58:0))*smoothstep(.41,.9,n.y));
  albedo=lerp(albedo*(1-.21*_LWAir.x),float3(.74,.81,.86),snow);
  float gloss=saturate(data.a+.27*_LWAir.x);
  Light sun=GetMainLight(TransformWorldToShadowCoord(p));
  float sunlit=saturate(dot(n,sun.direction))*sun.shadowAttenuation;
  float cloud=1-_LWAir.z*field(p.xz*.009-_Time.y*.004)*.55;
  float3 spec=lerp(.035,albedo,metal)*pow(saturate(dot(n,SafeNormalize(sun.direction+view))),exp2(3+gloss*7))*(1+3*gloss);
  float3 color=albedo*(SampleSH(n)+.048)+(albedo*(1-metal)+spec)*sun.color*(sunlit*cloud);
  #if defined(_ADDITIONAL_LIGHTS)
  uint count=GetAdditionalLightsCount();
  for(uint j=0;j<count;j++){Light l=GetAdditionalLight(j,p);color+=albedo*l.color*l.distanceAttenuation*saturate(dot(n,l.direction));}
  #endif
  float low=saturate(1-p.y*.044)*smoothstep(35,460,dist)*(.08+.3*_LWAir.z)*_LWEye.w;
  return half4(MixFog(lerp(color,unity_FogColor.rgb,low),i.fog),1);
 }
 ENDHLSL
 }
 Pass {
 Tags {"LightMode"="ShadowCaster"}
 ColorMask 0
 HLSLPROGRAM
 #pragma vertex VS
 #pragma fragment Cut
 #pragma multi_compile_instancing
 ENDHLSL
 }
 Pass {
 Tags {"LightMode"="DepthOnly"}
 ColorMask R
 HLSLPROGRAM
 #pragma vertex VS
 #pragma fragment Cut
 #pragma multi_compile_instancing
 ENDHLSL
 }
 }
}
