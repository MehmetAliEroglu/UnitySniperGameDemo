// Bina yüzeyleri: tuğla, taş, sıva, beton, ahşap, kiremit. Doku metreyle döşenir; sıva yer yer dökülüp
// altındaki tuğlayı gösterir, kurşun izleri ve yağmur lekeleri burada hesaplanır (ek parça ya da çizim yok).
// Köşe rengi: rgb = yüzey rengi. uv: metre. uv1: x = yerden yükseklik, y = duvarın üst kenarına uzaklık
Shader "Frontier/Wall"
{
    Properties
    {
        _Main ("Yuzey", 2D) = "gray" {}
        _Under ("Sivanin altindaki tugla", 2D) = "gray" {}
        _Plaster ("Leke ve yukseklik deseni", 2D) = "gray" {}
        _Scale ("Dosume (1/metre)", Float) = 0.5
        _Depth ("Kabartma", Float) = 0.012
        _Peel ("Siva dokulmesi", Range(0, 1)) = 0
        _Holes ("Kursun izi", Range(0, 1)) = 0.5
        _Grime ("Kir", Range(0, 1)) = 0.6
        _UnderColor ("Tugla rengi", Color) = (0.50, 0.33, 0.26, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "FrontierCommon.hlsl"
        TEXTURE2D(_Main);    SAMPLER(sampler_Main);
        TEXTURE2D(_Under);
        TEXTURE2D(_Plaster);
        CBUFFER_START(UnityPerMaterial)
            float _Scale, _Depth;
            half _Peel, _Holes, _Grime;
            half4 _UnderColor;
        CBUFFER_END

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; float2 place : TEXCOORD1; };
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

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; half4 color : TEXCOORD2; float4 uv : TEXCOORD3; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.uv = float4(v.uv, v.place);
                return o;
            }

            float3 Hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yxz + 33.33);
                return frac((q.xxy + q.yzz) * q.zyx);
            }

            // Kurşun ve şarapnel izi: x = kopan kenar, y = delik
            float2 Holes(float2 uv, float cell, float chance, float size, float rough)
            {
                float2 id = floor(uv / cell);
                float3 r = Hash(id), q = Hash(id + 71.7);
                float2 c = (id + 0.28 + 0.44 * q.xy) * cell;
                float radius = size * (0.45 + 0.55 * r.z * r.z);
                float d = distance(uv, c) * (0.75 + rough * 0.7) / radius;
                return step(r.x, chance) * float2(1 - smoothstep(0.75, 1.0, d), 1 - smoothstep(0.26, 0.42, d));
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv.xy, t = uv * _Scale;
                float3 n = normalize(i.normalWS);
                half close = 1 - smoothstep(25, 90, distance(i.positionWS, _WorldSpaceCameraPos));

                half4 m = SAMPLE_TEXTURE2D(_Main, sampler_Main, t);
                half4 u = SAMPLE_TEXTURE2D(_Under, sampler_Main, uv * 0.5);
                half blot = SAMPLE_TEXTURE2D(_Plaster, sampler_Main, uv * 0.083 + 0.37).a;
                half fine = SAMPLE_TEXTURE2D(_Plaster, sampler_Main, uv * 0.71).a;
                half streak = SAMPLE_TEXTURE2D(_Plaster, sampler_Main, float2(uv.x * 0.9, uv.y * 0.045)).a;
                const float e = 0.006;
                half2 slope = half2(SAMPLE_TEXTURE2D(_Main, sampler_Main, t + float2(e * _Scale, 0)).a, SAMPLE_TEXTURE2D(_Main, sampler_Main, t + float2(0, e * _Scale)).a) - m.a;

                half3 c = pow(abs(i.color.rgb), 2.2) * m.rgb * m.rgb * 4;
                half ao = 0.62 + 0.38 * smoothstep(0.1, 0.5, m.a);

                // Sıva dökülmesi: yere ve kırık üst kenara yakın yerde daha çok
                half low = saturate(1 - i.uv.z / 1.1), top = saturate(1 - i.uv.w / 0.45);
                half peel = (blot - 0.55) * 2.4 + (fine - 0.55) * 1.1 + low * 0.30 + top * 0.55 - 0.42;
                half bare = smoothstep(0.0, 0.035, peel) * _Peel;
                half rim = (smoothstep(-0.07, 0.0, peel) - smoothstep(0.0, 0.09, peel)) * _Peel;
                half2 uslope = half2(SAMPLE_TEXTURE2D(_Under, sampler_Main, uv * 0.5 + float2(e * 0.5, 0)).a, SAMPLE_TEXTURE2D(_Under, sampler_Main, uv * 0.5 + float2(0, e * 0.5)).a) - u.a;
                c = lerp(c, _UnderColor.rgb * u.rgb * u.rgb * 4, bare);
                ao = lerp(ao, 0.5 + 0.4 * u.a, bare) * (1 - 0.35 * bare * (1 - smoothstep(0.0, 0.10, peel)));
                c *= 1 + 0.22 * rim * (1 - bare);
                slope = lerp(slope, uslope, bare);

                // Kurşun izleri kümeler halinde
                half where_ = smoothstep(0.50, 0.68, SAMPLE_TEXTURE2D(_Plaster, sampler_Main, uv.yx * 0.061 + 0.13).a) * _Holes;
                float2 h = max(Holes(uv, 0.44, where_ * 0.75, 0.075, fine), Holes(uv + 7.3, 0.83, where_ * 0.5 + 0.05 * _Holes, 0.12, fine));
                c = lerp(c, c * 0.55 + half3(0.16, 0.145, 0.125), h.x * 0.8);
                c = lerp(c, half3(0.018, 0.016, 0.014), h.y);
                ao *= 1 - 0.35 * h.x;

                // Yağmur izi, diplerde çamur
                half grime = _Grime * saturate(low * low * (0.5 + fine) + smoothstep(0.56, 0.74, streak) * (0.25 + 0.45 * saturate(1 - i.uv.w / 2.2)));
                c = lerp(c, c * half3(0.42, 0.37, 0.29), grime);

                // Kabartma: dokunun yüksekliğinden yüzey yönü
                float3 px = ddx(i.positionWS), py = ddy(i.positionWS);
                float2 ux = ddx(uv), uy = ddy(uv);
                float det = ux.x * uy.y - uy.x * ux.y;
                float s = det < 0 ? -1 : 1;
                float3 T = (px * uy.y - py * ux.y) * s, B = (py * ux.x - px * uy.x) * s;
                T /= max(length(T), 1e-7); B /= max(length(B), 1e-7);
                n = normalize(n - (T * slope.x + B * slope.y) * (_Depth / e) * close);

                return FrontierLit(i.positionWS, i.positionCS, n, c, lerp(0.88, ao, close), 0.06, 0);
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
