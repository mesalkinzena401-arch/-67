// Море: волны, прозрачность у берега, пена, отражение неба и луны
Shader "P67/Sea"
{
    Properties
    {
        [Normal] _BumpMap("Рябь", 2D) = "bump" {}
        _Foam("Пена", 2D) = "black" {}
        _Shallow("Цвет у берега", Color) = (0.34,0.52,0.52,1)
        _Deep("Цвет глубины", Color) = (0.13,0.25,0.29,1)
        _Sky("Отражение неба", Color) = (0.62,0.74,0.82,1)
        _Wave("Высота волн", Range(0,2)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-50" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow; half4 _Deep; half4 _Sky; half _Wave;
            CBUFFER_END
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_Foam); SAMPLER(sampler_Foam);
            float _P67Flash;

            struct A { float4 pos : POSITION; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float crest : TEXCOORD1; float fog : TEXCOORD2; float4 sp : TEXCOORD3; float3 n : TEXCOORD4; };

            float Gerstner(float2 p, float2 d, float len, float amp, float sp, inout float3 off, inout float3 n)
            {
                float k = 6.2831853 / len;
                float f = k * dot(d, p) - sp * _Time.y;
                float s = sin(f), c = cos(f);
                off += float3(d.x * c * amp * 0.7, s * amp, d.y * c * amp * 0.7);
                n.xz -= d * k * amp * c;
                return s * amp;
            }

            V vert(A i)
            {
                V o;
                float3 ws = TransformObjectToWorld(i.pos.xyz);
                float3 off = 0, n = float3(0, 1, 0);
                float h = 0;
                float2 p = ws.xz;
                h += Gerstner(p, normalize(float2(0.3, 1.0)), 31.0, 0.26 * _Wave, 1.15, off, n);
                h += Gerstner(p, normalize(float2(-0.7, 0.7)), 17.0, 0.15 * _Wave, 1.6, off, n);
                h += Gerstner(p, normalize(float2(0.9, 0.2)), 9.5, 0.075 * _Wave, 2.2, off, n);
                h += Gerstner(p, normalize(float2(-0.2, -0.9)), 5.6, 0.035 * _Wave, 2.9, off, n);
                float far = saturate(1 - distance(ws, _WorldSpaceCameraPos) / 260);
                ws += off * far;
                o.n = normalize(lerp(float3(0, 1, 0), n, far));
                o.ws = ws; o.crest = h * far;
                o.cs = TransformWorldToHClip(ws);
                o.fog = ComputeFogFactor(o.cs.z);
                o.sp = ComputeScreenPos(o.cs);
                return o;
            }

            half3 Bump(float2 uv) { return UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv)); }

            half4 frag(V i) : SV_Target
            {
                float t = _Time.y;
                float2 p = i.ws.xz;
                float3 toCam = _WorldSpaceCameraPos - i.ws;
                float dist = length(toCam);
                half3 v = toCam / dist;
                half calm = saturate(1 - dist / 170);
                half3 b = Bump(p / 9.0 + t * float2(0.018, 0.030)) + Bump(p / 3.7 + t * float2(-0.040, 0.026)) + Bump(p / 23.0 + t * float2(0.012, -0.010));
                half3 n = normalize(i.n + half3(b.x, 0, b.y) * lerp(0.10, 0.34, calm));

                float2 uv = i.sp.xy / i.sp.w;
                float scene = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float depth = max(0, scene - i.sp.w) * saturate(abs(v.y) * 1.2 + 0.15);

                Light moon = GetMainLight();
                half fres = 0.03 + 0.97 * pow(1 - saturate(dot(n, v)), 5);
                half3 body = lerp(_Shallow.rgb, _Deep.rgb, saturate(depth / 4.5));
                body *= 0.75 + 0.45 * saturate(dot(n, moon.direction));
                body += _Shallow.rgb * saturate(i.crest * 1.3) * 0.55;
                half3 r = reflect(-v, n);
                half3 sky = lerp(unity_FogColor.rgb * 1.10, _Sky.rgb, saturate(r.y * 1.4));
                half3 col = lerp(body, sky, saturate(fres) * 0.85);
                half3 hv = normalize(v + moon.direction);
                col += moon.color * (pow(saturate(dot(n, hv)), 240) * 0.75 + pow(saturate(dot(n, hv)), 34) * 0.045);

                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.ws;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light l = GetAdditionalLight(lightIndex, i.ws, half4(1, 1, 1, 1));
                    half3 hh = normalize(v + l.direction);
                    half s = min(2.0, pow(saturate(dot(n, hh)), 90) * 1.2);
                    col += l.color * l.distanceAttenuation * (s * 0.35 + body * saturate(dot(n, l.direction)) * 0.4);
                LIGHT_LOOP_END
                #endif

                half f1 = SAMPLE_TEXTURE2D(_Foam, sampler_Foam, p / 7.0 + t * float2(0.013, 0.02)).r;
                half f2 = SAMPLE_TEXTURE2D(_Foam, sampler_Foam, p / 3.1 - t * float2(0.02, 0.011)).r;
                half shore = saturate(1 - depth / (0.75 + 0.35 * sin(t * 0.8 + p.x * 0.12 + p.y * 0.09)));
                half caps = saturate((i.crest - 0.20) * 3.2) * calm;
                half foam = saturate(shore * (0.35 + 1.5 * f1) * (0.5 + f2) + caps * f1 * f2 * 2.6);
                half3 foamCol = (unity_FogColor.rgb * 0.9 + moon.color * 0.10);
                col = lerp(col, foamCol, foam * 0.85);
                col *= 1 + _P67Flash * 1.2;
                half a = saturate(depth * 1.6 + 0.25 + foam);
                col = MixFog(col, InitializeInputDataFog(float4(i.ws, 1), i.fog));
                return half4(col, a);
            }
            ENDHLSL
        }
    }
}
