// Açık dünya zemini: çimen, toprak, kaya ve orman tabanı dokuları yükseklik bilgisiyle keskin karışır.
Shader "Frontier/Ground"
{
    Properties
    {
        _Tint ("Cimen tonu", 2D) = "gray" {}
        _Layers ("Toprak, camur, kaya, orman", 2D) = "black" {}
        _Grass ("Cimen", 2D) = "gray" {}
        _Dirt ("Toprak", 2D) = "gray" {}
        _Rock ("Kaya", 2D) = "gray" {}
        _Litter ("Orman tabani", 2D) = "gray" {}
        _Area ("Harita (minX, minZ, boy)", Vector) = (-480, 0, 960, 0)
        _DirtColor ("Toprak rengi", Color) = (0.53, 0.45, 0.34, 1)
        _MudColor ("Camur rengi", Color) = (0.30, 0.23, 0.16, 1)
        _RockColor ("Kaya rengi", Color) = (0.50, 0.47, 0.42, 1)
        _LitterColor ("Orman tabani rengi", Color) = (0.33, 0.285, 0.20, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "FrontierCommon.hlsl"
        TEXTURE2D(_Tint);   SAMPLER(sampler_Tint);
        TEXTURE2D(_Layers); SAMPLER(sampler_Layers);
        TEXTURE2D(_Grass);  SAMPLER(sampler_Grass);
        TEXTURE2D(_Dirt);
        TEXTURE2D(_Rock);
        TEXTURE2D(_Litter);
        CBUFFER_START(UnityPerMaterial)
            float4 _Area;
            half4 _DirtColor, _MudColor, _RockColor, _LitterColor;
        CBUFFER_END

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            // Yakında küçük, uzakta büyük ölçekli desen: tekrar eden kareler belli olmaz
            #define TILE(tex, uv) lerp(SAMPLE_TEXTURE2D(tex, sampler_Grass, uv), SAMPLE_TEXTURE2D(tex, sampler_Grass, (uv).yx * 0.137 + 0.31), far)

            half4 frag(Varyings i) : SV_Target
            {
                float3 p = i.positionWS;
                float3 n = normalize(i.normalWS);
                float dist = distance(p, _WorldSpaceCameraPos);
                half far = saturate((dist - 14) / 100) * 0.8;
                float2 map = (p.xz - _Area.xy) / _Area.z;
                half3 tint = SAMPLE_TEXTURE2D(_Tint, sampler_Tint, map).rgb;
                half4 w = SAMPLE_TEXTURE2D(_Layers, sampler_Layers, map);

                half4 grass = TILE(_Grass, p.xz * 0.31);
                half4 dirt = TILE(_Dirt, p.xz * 0.27);
                half4 litter = TILE(_Litter, p.xz * 0.33);
                float3 b = pow(abs(n), 4); b /= b.x + b.y + b.z;
                half4 rock = TILE(_Rock, p.zy * 0.16) * b.x + TILE(_Rock, p.xz * 0.16) * b.y + TILE(_Rock, p.xy * 0.16) * b.z;

                // Yükseğe göre karışım: toprak önce otların arasından görünür
                const half soft = 0.16;
                half3 c = tint * grass.rgb * 2;
                half h = grass.a;
                half k = smoothstep(-soft, soft, w.a * 1.9 - 0.95 + (litter.a - h) * 0.7) * step(0.004, w.a);
                c = lerp(c, _LitterColor.rgb * litter.rgb * 2, k); h = lerp(h, litter.a, k);
                k = smoothstep(-soft, soft, w.r * 2.1 - 1.0 + (dirt.a - h) * 0.75) * step(0.004, w.r);
                c = lerp(c, _DirtColor.rgb * dirt.rgb * 2, k); h = lerp(h, dirt.a, k);
                k = smoothstep(-soft, soft, w.g * 2.1 - 1.0 + (1 - h - 0.4) * 0.6) * step(0.004, w.g);
                c = lerp(c, _MudColor.rgb * dirt.rgb * 2, k);
                k = smoothstep(-soft, soft, w.b * 2.2 - 1.0 + (rock.a - h) * 0.8) * step(0.004, w.b);
                c = lerp(c, _RockColor.rgb * rock.rgb * 2, k); h = lerp(h, rock.a, k);

                half ao = lerp(0.72 + 0.28 * h, 0.92, far);
                return FrontierLit(p, i.positionCS, n, c, ao, 0.03, 0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float4 vert(Attributes v) : SV_POSITION { return FrontierShadowClip(TransformObjectToWorld(v.positionOS.xyz), TransformObjectToWorldNormal(v.normalOS)); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(Attributes v) : SV_POSITION { return TransformObjectToHClip(v.positionOS.xyz); }
            half frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings vert(Attributes v) { Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(v.normalOS); return o; }
            half4 frag(Varyings i) : SV_Target { return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
