Shader "Operations/Watershed/Surface"
{
 // Buildings, rooms, props, vegetation and wildlife. UV0 tiles, UV1.x picks the slice,
 // UV1.y is leaf flutter / limb phase / indoor flag, colour is tint plus occlusion (or limb weight).
 Properties {
  _Leaf("Leaf atlas",2D)="white"{}
  _LeafN("Leaf normals",2D)="bump"{}
  _Card("Distant trees",2D)="white"{}
  _CardN("Distant tree normals",2D)="bump"{}
  _Kind("0 prop,2 fabric,3 wing,5 mammal,6 flora",Float)=0
  _Biome("Biome",Float)=1
  _Tier("Quality",Float)=2
  _Cull("Cull",Float)=2
  _North("Object space forward",Vector)=(0,0,1,0)
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest"}
 Cull [_Cull]
 HLSLINCLUDE
 #include "Living.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _North;
 float _Kind,_Biome,_Tier,_Cull;
 CBUFFER_END
 TEXTURE2D(_Leaf); SAMPLER(sampler_Leaf);
 TEXTURE2D(_LeafN); SAMPLER(sampler_LeafN);
 TEXTURE2D(_Card); SAMPLER(sampler_Card);
 TEXTURE2D(_CardN); SAMPLER(sampler_CardN);
 #define LEAF 40
 #define NEEDLE 41
 #define BLADE 42
 #define PETAL 43
 #define CARD 44
 struct InputLW {float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;float2 code:TEXCOORD1;float4 tint:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct PixelLW {float4 clipPos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float2 code:TEXCOORD3;float4 tint:TEXCOORD4;float fog:TEXCOORD5;};
 PixelLW Move(InputLW i){
  UNITY_SETUP_INSTANCE_ID(i);
  PixelLW o;
  float3 p=TransformObjectToWorld(i.p.xyz),n=TransformObjectToWorldNormal(i.n);
  float3 root=TransformObjectToWorld(float3(0,0,0)),offset=p-root;
  float layer=floor(i.code.x*64);
  o.uv=i.uv;o.tint=i.tint;o.code=float2(layer+.5,i.code.y);
  float t=_Time.y,power=length(_LWWind.xz);
  if(_Kind==6){
   if(layer==CARD){
    // One quad per distant tree: turn it to the viewer and pick the nearest of eight painted sides.
    float side=frac(i.uv.x*16)<.5?-1:1;
    float2 ax=normalize(offset.xz+1e-5)*side,az=float2(-ax.y,ax.x);
    float2 eye=normalize(_WorldSpaceCameraPos.xz-root.xz+1e-4);
    float c=dot(eye,ax),s=dot(eye,az);
    p.xz=root.xz+(c*az-s*ax)*side*length(offset.xz);
    o.uv.y+=fmod(floor(atan2(s,c)/(PI*.25)+.5)+8,8)*.125;
    // The tree's own axes travel in the tint slot so that the painted normals can be unrolled.
    o.tint=float4(ax,0,1);n=float3(eye.x,0,eye.y);
   }else{
    float2 dir=_LWWind.xz/max(.01,power)+float2(.02,.01);
    float gust=.55+.75*field(root.xz*.021-dir*t*(.35+.06*power));
    bool low=layer==BLADE||layer==PETAL;
    float bend=low?saturate(i.code.y)*.055:offset.y*offset.y*.0011;
    p.xz+=dir*(bend*(.35+power*.42)*gust*(1+.4*sin(t*(low?2.6:1.15)+root.x*.7+root.z*.4)));
    if(layer>=LEAF)p+=sin(t*float3(5.1,6.3,4.4)+dot(p,float3(3.1,2.3,4.7)))*(i.code.y*(low?.006:.016)*(.4+power*.32));
    // Undergrowth parts around whoever walks through it.
    float2 d=p.xz-_LWEye.xz;
    float push=saturate(1.05-length(d))*saturate(offset.y*2.4)*step(offset.y,1.7)*step(LEAF,layer);
    p.xz+=d*(push*.8);p.y-=push*.22*offset.y;
   }
  }
  if(_Kind==2)p+=n*(.05*sin(6*p.x+5*p.z+t*3.7)*saturate(length(offset)*.8)*(.4+.12*power));
  if(_Kind==3)p.y+=i.tint.a*length(offset.xz)*.62*sin(t*16+root.x*3);
  if(_Kind==5){
   // The instance is drawn two per mille larger while it walks; that is the gait signal.
   float3 f=TransformObjectToWorldDir(_North.xyz,false);
   p+=f*(sin(t*9+i.code.y*TWO_PI)*i.tint.a*.17*saturate((length(f)-1)*500));
  }
  o.p=p;o.n=n;o.clipPos=TransformWorldToHClip(p);o.fog=ComputeFogFactor(o.clipPos.z);return o;
 }
 float4 LeafTexel(PixelLW i,float layer){
  float mip=max(0,log2(max(1e-4,length(fwidth(i.uv))*2048)));
  float4 c=layer==CARD?SAMPLE_TEXTURE2D(_Card,sampler_Card,i.uv):SAMPLE_TEXTURE2D(_Leaf,sampler_Leaf,i.uv);
  c.a*=1+.22*mip;       // keep the coverage of thin leaves in distant mips
  return c;
 }
 void Trim(PixelLW i){
  float layer=floor(i.code.x);
  if(layer>=LEAF&&layer!=PETAL)clip(LeafTexel(i,layer).a-.42);
 }
 float3 Season(float3 c,float w){
  // Assets are authored in autumn colours. Other biomes recolour the same leaves.
  float3 q=_Biome==3||_Biome==4?float3(1.24,.98,.54):float3(.74,1.10,.40);
  return _Biome==1?c:lerp(c,q*dot(c,.3333),w);
 }
 ENDHLSL
 Pass {
 Tags {"LightMode"="UniversalForwardOnly"}
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex Move
 #pragma fragment PS
 #pragma multi_compile_instancing
 #pragma multi_compile_fog
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
 #pragma multi_compile _ _ADDITIONAL_LIGHTS
 // The project renders with Forward+: lamps and headlights are only reachable through the cluster loop.
 #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
 half4 PS(PixelLW i,FRONT_FACE_TYPE facing:FRONT_FACE_SEMANTIC):SV_Target{
  float layer=floor(i.code.x);
  Lit s=(Lit)0;s.p=i.p;s.clipPos=i.clipPos;s.n=normalize(i.n);s.ao=1;s.gloss=.2;
  float hold=saturate(_LWAir.y+(_Biome==2?.62:0));
  if(_Kind==2||_Kind==3)s.n*=IS_FRONT_VFACE(facing,1,-1);
  if(layer>=LEAF){
   float4 c=float4(.86,.86,.84,1);
   if(layer!=PETAL){c=LeafTexel(i,layer);clip(c.a-.42);}
   if(layer==CARD){
    float3 q=SAMPLE_TEXTURE2D(_CardN,sampler_CardN,i.uv).xyz*2-1;
    s.n=normalize(float3(i.tint.x*q.x-i.tint.y*q.y,q.z,i.tint.y*q.x+i.tint.x*q.y));
    float leafy=i.uv.x<.625?saturate((max(c.r,c.g)-c.b)*5-.15):0;
    s.albedo=Season(c.rgb,leafy)*1.5;s.thin=.35;
   }else{
    float3 tint=layer==NEEDLE||layer==PETAL&&i.tint.g<max(i.tint.r,i.tint.b)?i.tint.rgb:Season(i.tint.rgb,.9);
    s.albedo=c.rgb*pow(abs(tint),1.5)*(layer==PETAL?1.1:1.5);
    if(layer!=PETAL){
     float3 q=SAMPLE_TEXTURE2D(_LeafN,sampler_LeafN,i.uv).xyz;
     s.n=Bump(s.n,i.p,i.uv,(q.xy*2-1)*.55);s.thin=layer==NEEDLE?.25:.55*q.z+.1;
    }else s.thin=.4;
    s.ao=i.tint.a;s.gloss=.26;
   }
  }else{
   Skin k=Fetch(layer,i.uv);
   s.n=Bump(s.n,i.p,i.uv,k.t);
   s.albedo=k.rgb*pow(abs(i.tint.rgb),2.2);s.gloss=k.gloss;s.metal=k.metal;
   s.ao=(_Kind==3||_Kind==5?1:i.tint.a)*lerp(.72,1,k.h);
   s.indoor=_Kind==0?smoothstep(.75,.95,i.code.y):0;
   if(_Kind==6&&layer==L_ROCK&&_Biome!=3&&_Biome!=4&&_Tier>0){
    Skin m=Fetch(L_MOSS,i.p.xz*.62);
    float w=smoothstep(.46,.92,s.n.y+field(i.p.xz*1.7)*.5-.24)*(_Biome==2?.2:.8);
    s.albedo=lerp(s.albedo,m.rgb,saturate(w+(m.h-k.h)*w*(1-w)*3));
   }
  }
  Weather(s,1-s.metal,layer==CARD?hold*.7:hold);
  return Shade(s,i.fog);
 }
 ENDHLSL
 }
 Pass {
 Tags {"LightMode"="ShadowCaster"}
 ColorMask 0
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex VS
 #pragma fragment PS
 #pragma multi_compile_instancing
 PixelLW VS(InputLW i){PixelLW o=Move(i);o.clipPos=ShadowClip(o.p,o.n);return o;}
 half4 PS(PixelLW i):SV_Target{Trim(i);return 0;}
 ENDHLSL
 }
 Pass {
 Tags {"LightMode"="DepthOnly"}
 ColorMask R
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex Move
 #pragma fragment PS
 #pragma multi_compile_instancing
 half4 PS(PixelLW i):SV_Target{Trim(i);return i.clipPos.z;}
 ENDHLSL
 }
 Pass {
 Tags {"LightMode"="DepthNormalsOnly"}
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex Move
 #pragma fragment PS
 #pragma multi_compile_instancing
 half4 PS(PixelLW i,FRONT_FACE_TYPE facing:FRONT_FACE_SEMANTIC):SV_Target{
  Trim(i);return half4(normalize(i.n)*(_Kind==2||_Kind==3?IS_FRONT_VFACE(facing,1,-1):1),0);
 }
 ENDHLSL
 }
 }
}
