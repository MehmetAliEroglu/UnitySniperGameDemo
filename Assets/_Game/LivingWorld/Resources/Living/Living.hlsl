#ifndef LIVING_INCLUDED
#define LIVING_INCLUDED
// Shared by Surface, Terrain and Pane. Textures live in two Texture2DArrays whose slice order is written by ArtSource/LivingWorld/plans.py.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/AmbientOcclusion.hlsl"
TEXTURE2D_ARRAY(_Skin); SAMPLER(sampler_Skin);
TEXTURE2D_ARRAY(_Relief); SAMPLER(sampler_Relief);
float4 _LWTrait[64];               // metres per tile, gloss on raised parts, gloss in cavities, metalness
float4 _LWAir, _LWEye, _LWWind;    // wet, snow, cloud, rain | camera, scope | wind
float3 _LightDirection;

#define L_GRASS 0
#define L_DRY 1
#define L_LEAVES 2
#define L_NEEDLES 3
#define L_SOIL 4
#define L_MUD 5
#define L_GRAVEL 6
#define L_SAND 7
#define L_SNOW 8
#define L_MOSS 9
#define L_ASPHALT 11
#define L_DIRT 12
#define L_FIELD 13
#define L_ROCK 14

struct Skin {float3 rgb;float2 t;float h,gloss,metal;};

float hash21(float2 p){float3 a=frac(p.xyx*float3(.1137,.117,.142));a+=dot(a,a.yzx+13.2);return frac((a.x+a.y)*a.z);}
float field(float2 p){
 float2 r=floor(p),f=frac(p);f=f*f*(3-2*f);
 return lerp(lerp(hash21(r),hash21(r+float2(1,0)),f.x),lerp(hash21(r+float2(0,1)),hash21(r+1),f.x),f.y);
}
Skin Unpack(float layer,float3 c,float4 d){
 float4 k=_LWTrait[(int)layer];
 Skin s;s.rgb=c;s.t=d.xy*2-1;s.h=d.z;s.gloss=lerp(k.z,k.y,d.z);s.metal=k.w;return s;
}
Skin Fetch(float layer,float2 uv){
 return Unpack(layer,SAMPLE_TEXTURE2D_ARRAY(_Skin,sampler_Skin,uv,layer).rgb,SAMPLE_TEXTURE2D_ARRAY(_Relief,sampler_Relief,uv,layer));
}
Skin FetchGrad(float layer,float2 uv,float2 dx,float2 dy){
 return Unpack(layer,SAMPLE_TEXTURE2D_ARRAY_GRAD(_Skin,sampler_Skin,uv,layer,dx,dy).rgb,SAMPLE_TEXTURE2D_ARRAY_GRAD(_Relief,sampler_Relief,uv,layer,dx,dy));
}
// Height blending: the taller texel wins inside the transition band.
Skin Merge(Skin a,Skin b,float w){
 w=saturate(w);w=saturate(w+(b.h-a.h)*w*(1-w)*3.2);w=smoothstep(.12,.88,w);
 Skin o;o.rgb=lerp(a.rgb,b.rgb,w);o.t=lerp(a.t,b.t,w);o.h=lerp(a.h,b.h,w);o.gloss=lerp(a.gloss,b.gloss,w);o.metal=lerp(a.metal,b.metal,w);return o;
}
// Screen space cotangent frame, independent of the render target's vertical direction.
float3 Bump(float3 n,float3 p,float2 uv,float2 t){
 float3 px=ddx(p),py=ddy(p);float2 ux=ddx(uv),uy=ddy(uv);
 float3 a=cross(py,n),b=cross(n,px);float s=dot(px,a)<0?-1:1;
 float3 T=(a*ux.x+b*uy.x)*s,B=(a*ux.y+b*uy.y)*s;
 float k=rsqrt(max(max(dot(T,T),dot(B,B)),1e-20));
 return normalize(n*sqrt(saturate(1-dot(t,t))+.04)+T*(k*t.x)+B*(k*t.y));
}
float3 EnvTerm(float3 f0,float gloss,float nv){
 float r=1-gloss;float4 q=r*float4(-1,-.0275,-.572,.022)+float4(1,.0425,1.04,-.04);
 float a=min(q.x*q.x,exp2(-9.28*nv))*q.x+q.y;float2 ab=float2(-1.04,1.04)*a+q.zw;return f0*ab.x+ab.y;
}
float Ggx(float nh,float nl,float nv,float gloss){
 float r=max(.045,1-gloss);float a=r*r,a2=a*a,d=nh*nh*(a2-1)+1;
 float k=(r+1)*(r+1)*.125;
 return min(24,a2/(PI*d*d)*.25/((nl*(1-k)+k)*(nv*(1-k)+k)));
}
struct Lit {float3 p,n,albedo;float gloss,metal,ao,thin,indoor;float4 clipPos;};
float3 OneLight(Lit s,float3 v,float3 f0,Light l,float atten){
 float nl=dot(s.n,l.direction);
 float3 h=SafeNormalize(l.direction+v);
 float front=saturate(nl);
 float3 diffuse=s.albedo*(1-s.metal)*(s.thin>0?saturate((nl+.35)/1.35):front);
 // Leaves glow when the light sits behind them.
 diffuse+=s.albedo*s.thin*(saturate(-nl)*.55+pow(saturate(dot(v,-l.direction)),4)*.7);
 float3 f=f0+(1-f0)*pow(1-saturate(dot(v,h)),5);
 return (diffuse+f*Ggx(saturate(dot(s.n,h)),front,max(.05,dot(s.n,v)),s.gloss)*front*PI)*l.color*atten;
}
half4 Shade(Lit s,float fog){
 float3 v=SafeNormalize(_WorldSpaceCameraPos-s.p);
 float dist=distance(s.p,_WorldSpaceCameraPos);
 float2 screen=GetNormalizedScreenSpaceUV(s.clipPos);
 #if defined(_SCREEN_SPACE_OCCLUSION)
 s.ao=min(s.ao,SampleAmbientOcclusion(screen));
 #endif
 float3 f0=lerp(.04,s.albedo,s.metal);
 Light sun=GetMainLight(TransformWorldToShadowCoord(s.p),s.p,half4(1,1,1,1));
 float cloud=1-_LWAir.z*field(s.p.xz*.009-_Time.y*.004)*.55;
 // Shadow maps end at the shadow distance; rooms must stay dark beyond it.
 float open=1-s.indoor*smoothstep(30,46,dist);
 float3 color=OneLight(s,v,f0,sun,sun.shadowAttenuation*cloud*open);
 float shade=s.ao*lerp(1,.40,s.indoor);
 color+=s.albedo*(1-s.metal)*(SampleSH(s.n)+.02)*shade*(1+s.thin*.25);
 float nv=max(.03,dot(s.n,v));
 color+=GlossyEnvironmentReflection(reflect(-v,s.n),1-s.gloss,1)*EnvTerm(f0,s.gloss,nv)*shade;
 #if defined(_ADDITIONAL_LIGHTS)||defined(_CLUSTER_LIGHT_LOOP)
 InputData inputData=(InputData)0;
 inputData.positionWS=s.p;inputData.normalizedScreenSpaceUV=screen;
 uint count=GetAdditionalLightsCount();
 LIGHT_LOOP_BEGIN(count)
  Light l=GetAdditionalLight(lightIndex,s.p);
  color+=OneLight(s,v,f0,l,l.distanceAttenuation);
 LIGHT_LOOP_END
 #endif
 float low=saturate(1-s.p.y*.044)*smoothstep(35,460,dist)*(.08+.3*_LWAir.z)*_LWEye.w;
 return half4(MixFog(lerp(color,unity_FogColor.rgb,low),fog),1);
}
float4 ShadowClip(float3 p,float3 n){
 float4 h=TransformWorldToHClip(ApplyShadowBias(p,n,_LightDirection));
 #if UNITY_REVERSED_Z
 h.z=min(h.z,UNITY_NEAR_CLIP_VALUE);
 #else
 h.z=max(h.z,UNITY_NEAR_CLIP_VALUE);
 #endif
 return h;
}
// Rain and thaw darken porous matter and polish it; snow settles on upward faces.
void Weather(inout Lit s,float porous,float hold){
 float wet=_LWAir.x*(1-s.indoor);
 s.albedo*=1-.34*wet*porous;s.gloss=lerp(s.gloss,max(s.gloss,.72),wet*.62);
 float snow=saturate(hold*smoothstep(.41,.86,s.n.y)*(1-s.indoor));
 s.albedo=lerp(s.albedo,float3(.80,.85,.90),snow);s.gloss=lerp(s.gloss,.34,snow);s.metal*=1-snow;s.thin*=1-snow;
}
#endif
