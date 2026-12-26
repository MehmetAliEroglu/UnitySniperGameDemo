// Gökyüzü: ufukta sisle birleşen sıcak geçiş, güneş halesi, yumuşak bulutlar ve uzak dağ silüetleri.
Shader "Frontier/Sky"
{
    Properties
    {
        _Top ("Tepe", Color) = (0.30, 0.46, 0.62, 1)
        _Mid ("Orta", Color) = (0.62, 0.70, 0.72, 1)
        _Horizon ("Ufuk (sis rengi)", Color) = (0.80, 0.73, 0.62, 1)
        _Cloud ("Bulut", Color) = (0.98, 0.92, 0.82, 1)
        _CloudShade ("Bulut golgesi", Color) = (0.60, 0.61, 0.64, 1)
        _Hill ("Uzak daglar", Color) = (0.50, 0.55, 0.58, 1)
        _SunColor ("Gunes", Color) = (1, 0.80, 0.52, 1)
        _SunDir ("Gunes yonu", Vector) = (0, 0.5, 0.8, 0)
        _Cover ("Bulutluluk", Range(0, 1)) = 0.5
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Top, _Mid, _Horizon, _Cloud, _CloudShade, _Hill, _SunColor;
                float4 _SunDir;
                half _Cover;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };
            Varyings vert(float4 positionOS : POSITION) { Varyings o; o.positionCS = TransformObjectToHClip(positionOS.xyz); o.dir = positionOS.xyz; return o; }

            float hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = p - i; f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }
            float fbm(float2 p) { return noise(p) * 0.52 + noise(p * 2.1 + 7.3) * 0.27 + noise(p * 4.3 + 1.7) * 0.14 + noise(p * 8.9 + 3.1) * 0.07; }

            // Ufuk çizgisindeki dağ sırası (yönün etrafında dikişsiz döner)
            float ridge(float2 d, float scale, float seed)
            {
                return noise(d * scale + seed) * 0.62 + noise(d * scale * 2.7 + seed * 1.7) * 0.28 + noise(d * scale * 7.1 + seed) * 0.10;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir), s = normalize(_SunDir.xyz);
                float y = max(d.y, 0);
                half sun = saturate(dot(d, s));
                half3 c = lerp(_Horizon.rgb, _Mid.rgb, smoothstep(0.0, 0.20, y));
                c = lerp(c, _Top.rgb, smoothstep(0.12, 0.75, y));

                if (d.y > 0.015)
                {
                    float2 q = d.xz / (d.y + 0.14) * 1.15 + _Time.y * float2(0.0045, 0.0018);
                    float a = fbm(q), b = fbm(q + s.xz * 0.16);
                    half cover = smoothstep(0.66 - _Cover * 0.32, 0.80 - _Cover * 0.26, a) * smoothstep(0.015, 0.16, d.y);
                    half lit = saturate(0.55 + (a - b) * 3.2);              // güneşe bakan yüz aydınlık
                    half3 cl = lerp(_CloudShade.rgb, _Cloud.rgb, lit) + _SunColor.rgb * pow(sun, 7) * 0.45;
                    c = lerp(c, cl, cover * 0.86);
                }

                c += _SunColor.rgb * (pow(sun, 5) * 0.20 + pow(sun, 60) * 0.55 + smoothstep(0.9993, 0.9997, sun) * 7);

                float2 r = normalize(d.xz + 1e-5);
                float h2 = 0.035 + ridge(r, 2.6, 4.2) * 0.115, h1 = 0.012 + ridge(r, 4.4, 9.7) * 0.078;
                c = lerp(c, lerp(_Horizon.rgb, _Hill.rgb, 0.45), smoothstep(h2 + 0.0012, h2 - 0.0012, d.y));
                c = lerp(c, lerp(_Horizon.rgb, _Hill.rgb, 0.85), smoothstep(h1 + 0.0012, h1 - 0.0012, d.y));
                c = lerp(c, _Horizon.rgb, smoothstep(0.045, -0.02, d.y) * 0.9);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
