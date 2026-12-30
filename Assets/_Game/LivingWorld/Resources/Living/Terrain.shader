Shader "Operations/Watershed/Terrain"
{
 // Height field and distant ridges. Vertex colour: road, cover, moisture, field.
 Properties {
  _Cast("Sward, litter, soil, bank",Vector)=(1,2,4,5)
  _Road("Track, highway",Vector)=(12,11,0,0)
  _Biome("Biome",Float)=1
  _Tier("Quality",Float)=2
  _Frozen("Field mask is ice",Float)=0
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+20"}
 HLSLINCLUDE
 #include "Living.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _Cast,_Road;
 float _Biome,_Tier,_Frozen;
 CBUFFER_END
 struct InputLW {float4 p:POSITION;float3 n:NORMAL;float4 mask:COLOR;};
 struct PixelLW {float4 clipPos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float4 mask:TEXCOORD2;float fog:TEXCOORD3;};
 PixelLW VS(InputLW i){
  PixelLW o;o.p=TransformObjectToWorld(i.p.xyz);o.n=TransformObjectToWorldNormal(i.n);o.mask=i.mask;
  o.clipPos=TransformWorldToHClip(o.p);o.fog=ComputeFogFactor(o.clipPos.z);return o;
 }
 ENDHLSL
 Pass {
 Tags {"LightMode"="UniversalForwardOnly"}
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex VS
 #pragma fragment PS
 #pragma multi_compile_fog
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
 #pragma multi_compile _ _ADDITIONAL_LIGHTS
 #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
 // Two shifted copies chosen by slow noise hide the repeat of every layer (High and Ultra).
 Skin Loose(float layer,float2 p,float cell){
  float2 uv=p/_LWTrait[(int)layer].x,dx=ddx(uv),dy=ddy(uv);
  if(_Tier<2)return FetchGrad(layer,uv,dx,dy);
  float a=floor(cell),f=cell-a;
  float2 u0=uv+sin(float2(3,7)*(a+layer)),u1=uv+sin(float2(3,7)*(a+1+layer));
  Skin x=FetchGrad(layer,u0,dx,dy);
  if(f<.2)return x;
  Skin y=FetchGrad(layer,u1,dx,dy);
  if(f>.8)return y;
  return Merge(x,y,smoothstep(.2,.8,f));
 }
 half4 PS(PixelLW i):SV_Target{
  float3 p=i.p,n=normalize(i.n);float2 q=p.xz;
  float macro=field(q*.038),grain=field(q*.31),speck=field(q*1.9);
  float cell=field(q*.17)*7,wet=i.mask.b,forest=i.mask.g;
  Skin g=Loose(_Cast.x,q,cell);
  float litter=smoothstep(.30,.62,forest+.34*(macro-.5)+.3*(grain-.5));
  if(litter>.01)g=Merge(g,Loose(_Cast.y,q,cell+.5),litter);
  float bare=smoothstep(.60,.86,macro*.42+grain*.42+speck*.22+(1-forest)*.10);
  if(bare>.01)g=Merge(g,Loose(_Cast.z,q,cell),bare*.9);
  float bank=smoothstep(.72,.93,wet+.22*(grain-.5));
  if(bank>.01)g=Merge(g,Loose(_Cast.w,q,cell),bank);
  if(_Frozen<.5&&i.mask.a>.02)g=Merge(g,Loose(L_FIELD,q,cell),smoothstep(.35,.7,i.mask.a));
  float slope=smoothstep(.085,.30,1-n.y+max(p.y-49,0)*.0018+.05*(grain-.5));
  if(slope>.01){
   // Cliffs are projected along their dominant axis, so rock strata never stretch.
   float3 a=pow(abs(n),4);a/=a.x+a.y+a.z;
   Skin r=Loose(L_ROCK,q,cell);
   if(_Tier>0&&a.y<.93){
    Skin w=a.x>a.z?Loose(L_ROCK,float2(p.z,p.y),cell):Loose(L_ROCK,float2(p.x,p.y),cell);
    r=Merge(r,w,smoothstep(.92,.45,a.y));
   }
   // From afar a second, eight times larger reading and slanted strata break up the tile pattern of whole mountains.
   float away=smoothstep(45,190,distance(p,_WorldSpaceCameraPos));
   if(away>.01){
    float2 u=a.y>.6?q:a.x>a.z?p.zy:p.xy;
    r.rgb=lerp(r.rgb,Fetch(L_ROCK,u*.125/_LWTrait[L_ROCK].x).rgb,away*.72);
    r.t*=1-away*.6;
   }
   // Folded and patchy: the beds wander by a few metres and fade out in places instead of ruling straight lines.
   float bed=p.y+field(q*.045)*9+field(q*.13+p.y*.05)*2.5;
   float strata=field(float2(bed*.21+dot(q,float2(.012,.017)),q.x*.004))*.6+field(float2(bed*.83,dot(q,float2(.02,.03))))*.4;
   r.rgb*=lerp(1,lerp(.66,1.17,strata),lerp(.2,1,smoothstep(.34,.68,field(q*.016+p.y*.022))))*lerp(1,.80+.4*field(q*.021+p.y*.013),away);
   g=Merge(g,r,slope);
  }
  float road=i.mask.r;
  if(road>.26){
   float edge=road+(grain-.5)*.07+(speck-.5)*.05;
   g=Merge(g,Loose(L_GRAVEL,q,cell),smoothstep(.36,.47,edge));
   g=Merge(g,Loose(_Road.x,q,cell),smoothstep(.45,.55,edge));
   float tar=smoothstep(.70,.80,edge);
   if(tar>.01){
    Skin t=Loose(_Road.y,q,cell);
    t.rgb*=.86+.3*macro;
    float crack=1-smoothstep(.004,.018,abs(field(q*.5+grain*.15)-.45));
    t.rgb*=1-.35*crack;t.h-=.3*crack;
    g=Merge(g,t,tar);
   }
  }
  if(_Tier>1&&distance(p,_WorldSpaceCameraPos)<34)g.t+=.35*Fetch(L_GRAVEL,q*2.3).t*(1-smoothstep(16,34,distance(p,_WorldSpaceCameraPos)));
  Lit s=(Lit)0;s.p=p;s.clipPos=i.clipPos;s.ao=lerp(.62,1,g.h);s.gloss=g.gloss;s.metal=0;
  s.albedo=g.rgb*(.80+.34*macro);
  // Water gathers in the hollows of the height map first, then joins into puddles on level ground.
  float level=saturate(1-abs(n.y-1)*26);
  float pool=smoothstep(.50,.62,_LWAir.x*(.40+wet*.26+grain*.34+(road>.4?.12:0))+(.5-g.h)*.22)*level*step(.05,_LWAir.x);
  float2 t=g.t*(1-pool);
  if(pool>.01&&_LWAir.w>.02){
   float2 c=q*2.7;float ph=frac(_Time.y*1.3+hash21(floor(c)));float2 r=frac(c)-.5;float d=length(r);
   t+=r/max(d,.01)*(saturate(1-abs(d-ph*.47)*18)*(1-ph)*_LWAir.w*.35*pool);
  }
  s.n=normalize(n+float3(t.x,0,t.y)*.9);
  s.albedo*=1-.30*_LWAir.x*(1-pool);s.albedo=lerp(s.albedo,s.albedo*.42,pool);
  s.gloss=lerp(lerp(s.gloss,max(s.gloss,.6),_LWAir.x*.55),.97,pool);s.ao=lerp(s.ao,1,pool);
  float snow=saturate((_LWAir.y*1.3+(_Biome==2?.75:0)-(road>.4?(_Frozen>.5?road*.5:.35):0)+(g.h-.5)*.25)*smoothstep(.55,.9,n.y));
  float ice=_Frozen*smoothstep(.45,.62,i.mask.a+(grain-.5)*.12);
  // Wind sweeps the ice bare in places; elsewhere the snow lies on it as thinly as on a track.
  snow*=1-ice*(1-smoothstep(.50,.66,macro*.6+grain*.4)*.9);
  if(ice>.01){
   float web=abs(field(q*.23+field(q*.7)*.5)-.5),vein=abs(field(q*.9+7)-.5);
   float crack=max(1-smoothstep(.004,.022,web),(1-smoothstep(.003,.020,vein))*.5);
   float3 deep=lerp(float3(.16,.27,.32),float3(.38,.52,.58),saturate(macro*.7+grain*.4));
   s.albedo=lerp(s.albedo,lerp(deep,float3(.80,.88,.92),crack*.8),ice);
   s.gloss=lerp(s.gloss,lerp(.93,.55,crack),ice);s.ao=lerp(s.ao,1,ice);s.n=normalize(lerp(s.n,normalize(n+float3(grain-.5,0,speck-.5)*.05),ice));
  }
  if(snow>.02){
   Skin w=Loose(L_SNOW,q,cell);float k=smoothstep(.25,.6,snow);
   s.albedo=lerp(s.albedo,w.rgb,k);s.gloss=lerp(s.gloss,w.gloss,k);s.n=normalize(lerp(s.n,normalize(n+float3(w.t.x,0,w.t.y)*.7),k));
  }
  return Shade(s,i.fog);
 }
 ENDHLSL
 }
 Pass {
 Tags {"LightMode"="ShadowCaster"}
 ColorMask 0
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex Drop
 #pragma fragment PS
 PixelLW Drop(InputLW i){PixelLW o=VS(i);o.clipPos=ShadowClip(o.p,o.n);return o;}
 half4 PS(PixelLW i):SV_Target{return 0;}
 ENDHLSL
 }
 Pass {
 Tags {"LightMode"="DepthOnly"}
 ColorMask R
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex VS
 #pragma fragment PS
 half4 PS(PixelLW i):SV_Target{return i.clipPos.z;}
 ENDHLSL
 }
 Pass {
 Tags {"LightMode"="DepthNormalsOnly"}
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex VS
 #pragma fragment PS
 half4 PS(PixelLW i):SV_Target{return half4(normalize(i.n),0);}
 ENDHLSL
 }
 }
}
