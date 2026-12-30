// Ночное небо: быстрые тучи, луна за ними, отсвет молнии
Shader "P67/Sky"
{
    Properties
    {
        _Top("Зенит", Color) = (0.085,0.110,0.145,1)
        _Cloud("Тучи", Color) = (0.42,0.47,0.53,1)
        _MoonColor("Луна", Color) = (0.80,0.88,1.0,1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Top; half4 _Cloud; half4 _MoonColor;
            CBUFFER_END
            float _P67Flash;
            float4 _P67Moon;
            struct A { float4 pos : POSITION; };
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(A i) { V o; o.cs = TransformObjectToHClip(i.pos.xyz); o.d = i.pos.xyz; return o; }
            float hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }
            float fbm(float2 p) { float s = 0, a = 0.5; for (int k = 0; k < 5; k++) { s += a * noise(p); p = p * 2.03 + 17.1; a *= 0.5; } return s; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d);
                float up = max(d.y, 0.0);
                float2 uv = d.xz / (up + 0.16) * 1.15;
                float t = _Time.y;
                float w = fbm(uv * 0.9 + t * 0.012);
                float c = fbm(uv * 1.7 + float2(t * 0.030, t * 0.014) + w * 1.6);
                float dens = smoothstep(0.30, 0.72, c);
                float3 md = normalize(_P67Moon.xyz + float3(0, 1e-4, 0));
                float m = dot(d, md);
                half3 sky = _Top.rgb;
                sky += _MoonColor.rgb * (smoothstep(0.9990, 0.9994, m) * (0.75 + 0.4 * noise(d.xy * 90)) * (1 - dens * 0.8) + pow(saturate(m), 260) * 0.35);
                half3 cl = _Cloud.rgb * (0.35 + 0.9 * c) + _MoonColor.rgb * pow(saturate(m), 14) * (1 - dens * 0.55) * 0.22;
                half3 col = lerp(sky, cl, dens * 0.92);
                col += half3(0.55, 0.65, 0.85) * _P67Flash * (0.25 + dens * c);
                col = lerp(unity_FogColor.rgb, col, smoothstep(0.015, 0.34, d.y));
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
