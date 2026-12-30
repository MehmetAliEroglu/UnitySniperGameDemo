Shader "SilentValley/Current"
{
    Properties { _BumpMap("Ripples", 2D) = "bump" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BumpMap_ST;
            CBUFFER_END
            struct Varying { float4 pos:SV_POSITION; float3 world:TEXCOORD0; half fog:TEXCOORD1; };
            Varying Vert(float4 vertex:POSITION)
            {
                Varying o;
                o.world=TransformObjectToWorld(vertex.xyz);
                o.pos=TransformWorldToHClip(o.world);
                o.fog=ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 Frag(Varying i):SV_Target
            {
                float2 p=i.world.xz;
                float2 a=UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,p*float2(.08,.16)+_Time.y*float2(.006,.033))).xy;
                float2 b=UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,p.yx*.052+_Time.y*float2(.018,-.013))).xy;
                float3 n=normalize(float3((a+b)*.46,1).xzy);
                float3 v=GetWorldSpaceNormalizeViewDir(i.world);
                float3 r=reflect(-v,n);
                half3 reflected=GlossyEnvironmentReflection(r,.21h,1.0h);
                Light sun=GetMainLight();
                half3 water=lerp(half3(.021,.084,.079),reflected,.15+.77*pow(1-saturate(dot(n,v)),4));
                water+=sun.color*pow(saturate(dot(r,sun.direction)),180)*.48;
                return half4(MixFog(water,i.fog),1);
            }
            ENDHLSL
        }
    }
}
