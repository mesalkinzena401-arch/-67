// Листва и трава: ветер, просвет, туман, лампы и фонарик
Shader "P67/Foliage"
{
    Properties
    {
        [MainTexture] _BaseMap("Текстура", 2D) = "white" {}
        [MainColor] _BaseColor("Цвет", Color) = (1,1,1,1)
        _Cutoff("Обрезка", Range(0,1)) = 0.4
        _WindAxis("0 ветка, 1 трава", Range(0,1)) = 0
        _WindPower("Сила ветра", Range(0,1)) = 0.16
        _Translucency("Просвет", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
        LOD 200
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Cutoff;
            half _WindAxis;
            half _WindPower;
            half _Translucency;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

        float3 P67Wind(float3 ws, float2 uv)
        {
            float w = lerp(uv.x * uv.x, uv.y * uv.y, _WindAxis) * _WindPower;
            float t = _Time.y;
            float gust = 0.55 + 0.45 * sin(t * 0.7 + ws.x * 0.035 + ws.z * 0.028);
            float a = sin(t * 2.1 + ws.x * 0.45 + ws.z * 0.31) + 0.5 * sin(t * 4.7 + ws.x * 1.7 + ws.y * 1.1);
            float b = sin(t * 1.7 + ws.z * 0.52 + ws.y * 0.4);
            return ws + float3(a * 0.6 + gust, b * 0.35, b * 0.5 + gust * 0.4) * w * gust;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; half3 n : TEXCOORD2; half fog : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };

            V vert(A i)
            {
                V o = (V)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.ws = P67Wind(TransformObjectToWorld(i.pos.xyz), i.uv);
                o.cs = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n);
                o.fog = ComputeFogFactor(o.cs.z);
                return o;
            }

            half3 Leaf(Light l, half3 n, half3 v)
            {
                half nl = dot(n, l.direction);
                half front = saturate(nl * 0.7 + 0.3);
                half back = saturate(-nl) * _Translucency + pow(saturate(dot(-v, l.direction)), 4) * _Translucency;
                return l.color * (l.distanceAttenuation * l.shadowAttenuation) * (front + back);
            }

            half4 frag(V i, bool face : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                clip(c.a - _Cutoff);
                half3 n = normalize(i.n) * (face ? 1 : -1);
                n = normalize(lerp(n, half3(0, 1, 0), 0.35 + 0.4 * _WindAxis));
                half3 v = GetWorldSpaceNormalizeViewDir(i.ws);
                InputData inputData = (InputData)0;
                inputData.positionWS = i.ws;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
                half3 light = SampleSH(n);
                light += Leaf(GetMainLight(TransformWorldToShadowCoord(i.ws)), n, v);
                #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    light += Leaf(GetAdditionalLight(lightIndex, i.ws, half4(1, 1, 1, 1)), n, v);
                LIGHT_LOOP_END
                #endif
                half ao = lerp(0.55, 1.0, lerp(saturate(i.uv.x * 1.4), i.uv.y, _WindAxis));
                half3 col = c.rgb * light * ao;
                col = MixFog(col, InitializeInputDataFog(float4(i.ws, 1), i.fog));
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection; float3 _LightPosition;
            struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                float3 ws = P67Wind(TransformObjectToWorld(i.pos.xyz), i.uv);
                float3 n = TransformObjectToWorldNormal(i.n);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 d = normalize(_LightPosition - ws);
                #else
                float3 d = _LightDirection;
                #endif
                o.cs = TransformWorldToHClip(ApplyShadowBias(ws, n, d));
                #if UNITY_REVERSED_Z
                o.cs.z = min(o.cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                o.cs.z = max(o.cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return o;
            }
            half4 frag(V i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.uv = TRANSFORM_TEX(i.uv, _BaseMap); o.cs = TransformWorldToHClip(P67Wind(TransformObjectToWorld(i.pos.xyz), i.uv)); return o; }
            half4 frag(V i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff); return i.cs.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half3 n : TEXCOORD1; };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.uv = TRANSFORM_TEX(i.uv, _BaseMap); o.cs = TransformWorldToHClip(P67Wind(TransformObjectToWorld(i.pos.xyz), i.uv)); o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 frag(V i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff); return half4(NormalizeNormalPerPixel(i.n), 0); }
            ENDHLSL
        }
    }
}
