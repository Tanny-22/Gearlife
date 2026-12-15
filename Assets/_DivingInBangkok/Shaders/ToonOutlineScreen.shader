Shader "Hidden/GearLife/ToonOutlineScreen"
{
    // Full-screen edge detection outline.
    // Only draws on pixels whose stencil bit 64 was set by GearLife/ToonLit (Screen Outline = On).
    // Uses depth only: normals are rebuilt from depth, so no extra DepthNormals prepass is needed.
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ToonOutline"
            ZTest Always ZWrite Off Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            Stencil
            {
                Ref 64
                ReadMask 64
                Comp Equal
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            half4 _OutlineColor;
            float4 _OutlineParams; // x: thickness px, y: depth threshold, z: normal threshold
            float4 _OutlineFade;   // x: fade start, y: fade end (meters)

            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; };

            Varyings Vert(uint id : SV_VertexID)
            {
                Varyings o;
                o.positionCS = GetFullScreenTriangleVertexPosition(id);
                o.uv = GetFullScreenTriangleTexCoord(id);
                return o;
            }

            float RawDepth(float2 uv)
            {
                float d = SampleSceneDepth(uv);
            #if !UNITY_REVERSED_Z
                d = lerp(UNITY_NEAR_CLIP_VALUE, 1, d);
            #endif
                return d;
            }

            float3 PosWS(float2 uv)
            {
                return ComputeWorldSpacePosition(uv, RawDepth(uv), UNITY_MATRIX_I_VP);
            }

            float3 NormalFromDepth(float2 uv, float2 px)
            {
                float3 p  = PosWS(uv);
                float3 px1 = PosWS(uv + float2(px.x, 0));
                float3 py1 = PosWS(uv + float2(0, px.y));
                return normalize(cross(py1 - p, px1 - p));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 px = 1.0 / _ScreenParams.xy;
                float2 t = px * _OutlineParams.x;

                float dC = LinearEyeDepth(SampleSceneDepth(i.uv), _ZBufferParams);
                float fade = 1.0 - saturate((dC - _OutlineFade.x) / max(0.001, _OutlineFade.y - _OutlineFade.x));
                clip(fade - 0.001);

                float3 pC = PosWS(i.uv);
                float3 nC = NormalFromDepth(i.uv, px);
                float3 v = normalize(GetCameraPositionWS() - pC);
                float ndv = saturate(abs(dot(nC, v)));
                // raise depth threshold at grazing angles to avoid false lines on slanted walls
                float dThresh = _OutlineParams.y * dC * (1.0 + (1.0 - ndv) * 4.0);

                float2 offs[4] = { float2(t.x, 0), float2(-t.x, 0), float2(0, t.y), float2(0, -t.y) };
                float edge = 0;
                [unroll]
                for (int k = 0; k < 4; k++)
                {
                    float2 uv2 = i.uv + offs[k];
                    float d = LinearEyeDepth(SampleSceneDepth(uv2), _ZBufferParams);
                    edge = max(edge, step(dThresh, abs(d - dC)));
                    float3 n = NormalFromDepth(uv2, px);
                    edge = max(edge, step(_OutlineParams.z, 1.0 - dot(nC, n)));
                }

                half a = edge * fade * _OutlineColor.a;
                clip(a - 0.001);
                return half4(_OutlineColor.rgb, a);
            }
            ENDHLSL
        }
    }
}
