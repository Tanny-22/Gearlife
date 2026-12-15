Shader "GearLife/ToonLit"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)

        [Header(Toon Bands 3 Steps)]
        _ShadowColor ("Shadow Tint", Color) = (0.45,0.45,0.6,1)
        _MidColor ("Mid Tint", Color) = (0.78,0.78,0.85,1)
        _Threshold1 ("Shadow -> Mid", Range(-1,1)) = -0.1
        _Threshold2 ("Mid -> Light", Range(-1,1)) = 0.4
        _Smoothness ("Band Edge Softness", Range(0.001,0.2)) = 0.02

        [Header(Ambient and Extra Lights)]
        _AmbientStrength ("Ambient Strength", Range(0,2)) = 1
        _AdditionalLightStrength ("Street/Head Light Strength", Range(0,3)) = 1

        [Header(Rim Light)]
        _RimColor ("Rim Color", Color) = (1,1,1,1)
        _RimPower ("Rim Power", Range(0,1)) = 0.0

        [Header(Outline drawn by ToonOutlineFeature on the renderer)]
        [Enum(Off,0,On,64)] _OutlineStencil ("Screen Outline", Float) = 64
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _ShadowColor;
            half4 _MidColor;
            half _Threshold1;
            half _Threshold2;
            half _Smoothness;
            half _AmbientStrength;
            half _AdditionalLightStrength;
            half4 _RimColor;
            half _RimPower;
            float _OutlineStencil;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            // ForwardOnly = works in Forward, Forward+ and Deferred
            Tags { "LightMode"="UniversalForwardOnly" }

            // Mark pixels that should get a screen-space outline (bit 64)
            Stencil
            {
                Ref [_OutlineStencil]
                WriteMask 64
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _LIGHT_LAYERS
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS:SV_POSITION;
                float2 uv:TEXCOORD0;
                float3 normalWS:TEXCOORD1;
                float3 positionWS:TEXCOORD2;
                float fogFactor:TEXCOORD3;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half ToonBand(half ndl)
            {
                half toMid   = smoothstep(_Threshold1 - _Smoothness, _Threshold1 + _Smoothness, ndl);
                half toLight = smoothstep(_Threshold2 - _Smoothness, _Threshold2 + _Smoothness, ndl);
                return toMid * 0.5 + toLight * 0.5;
            }

            half4 frag(Varyings i):SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                float3 n = normalize(i.normalWS);

                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = n;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                inputData.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                half4 shadowMask = half4(1,1,1,1);

                // Main light: 3 tinted bands
                Light light = GetMainLight(inputData.shadowCoord);
                half ndl = dot(n, light.direction);
                ndl = lerp(-1, ndl, light.shadowAttenuation);
                half toMid   = smoothstep(_Threshold1 - _Smoothness, _Threshold1 + _Smoothness, ndl);
                half toLight = smoothstep(_Threshold2 - _Smoothness, _Threshold2 + _Smoothness, ndl);
                half3 ramp = lerp(_ShadowColor.rgb, _MidColor.rgb, toMid);
                ramp = lerp(ramp, half3(1,1,1), toLight);
                half3 color = albedo.rgb * ramp * light.color;

                // Ambient / sky light
                color += albedo.rgb * SampleSH(n) * _AmbientStrength;

                // Additional lights: street lights, headlights, flashlights
            #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light al = GetAdditionalLight(lightIndex, i.positionWS, shadowMask);
                #ifdef _LIGHT_LAYERS
                    if (IsMatchingLightLayer(al.layerMask, GetMeshRenderingLayer()))
                #endif
                    {
                        half band = ToonBand(dot(n, al.direction));
                        color += albedo.rgb * al.color * (al.distanceAttenuation * al.shadowAttenuation * band * _AdditionalLightStrength);
                    }
                LIGHT_LOOP_END
            #endif

                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                half rim = step(1 - _RimPower, 1 - saturate(dot(n, v))) * step(0.001, _RimPower);
                color = lerp(color, _RimColor.rgb, rim * toMid);

                color = MixFog(color, i.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; };
            struct Varyings { float4 positionCS:SV_POSITION; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 pWS = TransformObjectToWorld(i.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(i.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDir = normalize(_LightPosition - pWS);
            #else
                float3 lightDir = _LightDirection;
            #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(pWS, nWS, lightDir));
            #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
            #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                o.positionCS = cs;
                return o;
            }
            half4 frag(Varyings i):SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS:POSITION; };
            struct Varyings { float4 positionCS:SV_POSITION; };
            Varyings vert(Attributes i){ Varyings o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); return o; }
            half frag(Varyings i):SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode"="DepthNormalsOnly" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; };
            struct Varyings { float4 positionCS:SV_POSITION; float3 normalWS:TEXCOORD0; };
            Varyings vert(Attributes i){ Varyings o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(i.normalOS); return o; }
            half4 frag(Varyings i):SV_Target { return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
