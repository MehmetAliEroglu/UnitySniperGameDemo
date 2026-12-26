// Ağaç, çalı ve çimen: rüzgârda sallanır, güneş yaprakların içinden geçer.
// Köşe rengi: rgb = ton (dipten uca aydınlanır), a = rüzgâr payı (0 sabit, 1 en uç)
Shader "Frontier/Foliage"
{
    Properties
    {
        _BaseColor ("Renk", Color) = (1, 1, 1, 1)
        _Wind ("Ruzgar (metre)", Float) = 0.18
        _Translucency ("Isik gecirme", Range(0, 1)) = 0.35
        _Flat ("Koseli yuzey", Range(0, 1)) = 1
        _FadeEnd ("Cimenin bittigi uzaklik (0: kapali)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off

        HLSLINCLUDE
        #include "FrontierCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float _Wind;
            half _Translucency;
            half _Flat;
            float _FadeEnd;
        CBUFFER_END

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 height : TEXCOORD0; };

        float3 Sway(float3 p, half weight)
        {
            float t = _Time.y;
            float gust = 0.55 + 0.45 * sin(t * 0.37 + p.x * 0.013 + p.z * 0.017);
            float a = sin(t * 1.15 + p.x * 0.11 + p.z * 0.07) + 0.45 * sin(t * 2.7 + p.x * 0.35 - p.z * 0.29);
            float flutter = sin(t * 5.3 + p.x * 1.9 + p.z * 1.6 + p.y * 1.2) * 0.12;
            float s = (a * 0.6 + 0.35) * gust * _Wind * weight * weight;
            return p + float3(s + flutter * _Wind * weight, -abs(s) * 0.15, s * 0.45 + flutter * _Wind * weight * 0.6);
        }

        float3 Place(Attributes v)
        {
            float3 p = TransformObjectToWorld(v.positionOS.xyz);
            // Oyuncunun çevresindeki çimen, sınırda yere gömülerek biter (birden belirmesin)
            if (_FadeEnd > 0) p.y -= v.height.x * smoothstep(_FadeEnd * 0.7, _FadeEnd, distance(p.xz, _WorldSpaceCameraPos.xz));
            return Sway(p, v.color.a);
        }

        // Yüzey yönü üçgenden hesaplanır: az köşeyle keskin, köşeli görünüm
        float3 FaceNormal(float3 positionWS, float3 vertexNormal)
        {
            float3 n = normalize(cross(ddy(positionWS), ddx(positionWS)));
            n = dot(n, _WorldSpaceCameraPos - positionWS) < 0 ? -n : n;
            return normalize(lerp(normalize(vertexNormal), n, _Flat));
        }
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

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; half4 color : TEXCOORD2; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = Place(v);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                return FrontierLit(i.positionWS, i.positionCS, FaceNormal(i.positionWS, i.normalWS), _BaseColor.rgb * i.color.rgb, 1, 0.02, _Translucency);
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
            float4 vert(Attributes v) : SV_POSITION { return FrontierShadowClip(Place(v), TransformObjectToWorldNormal(v.normalOS)); }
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
            float4 vert(Attributes v) : SV_POSITION { return TransformWorldToHClip(Place(v)); }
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
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; };
            Varyings vert(Attributes v) { Varyings o; o.positionWS = Place(v); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(v.normalOS); return o; }
            half4 frag(Varyings i) : SV_Target { return half4(NormalizeNormalPerPixel(FaceNormal(i.positionWS, i.normalWS)), 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
