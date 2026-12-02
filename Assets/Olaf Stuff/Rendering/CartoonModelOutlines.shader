Shader "Learn2Talk/Cartoon Model Outlines"
{
    Properties
    {
        _OutlineColor ("Outline Colour", Color) = (0, 0, 0, 1)
        _OutlineWidth ("Outline Width (pixels at 1080p)", Range(0, 8)) = 2.5
        _OutlineDistance ("Full Width Distance", Float) = 5
        _DistanceFalloff ("Distance Falloff", Range(0, 2)) = 1
        _DepthThreshold ("Depth Edge Threshold", Range(0.001, 0.2)) = 0.02
        _NormalThreshold ("Corner Edge Threshold", Range(0.05, 1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Cartoon Model Outlines"
            ZWrite Off ZTest Always Cull Off
            Blend SrcAlpha OneMinusSrcAlpha, Zero One

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment OutlineFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
                float _OutlineDistance;
                float _DistanceFalloff;
                float _DepthThreshold;
                float _NormalThreshold;
            CBUFFER_END

            float EyeDepth(float2 uv)
            {
                return LinearEyeDepth(SampleSceneDepth(saturate(uv)), _ZBufferParams);
            }

            float NormalEdge(float3 centre, float3 neighbour)
            {
                // Sky and materials without normal data must not become solid black.
                if (dot(centre, centre) < 0.25 || dot(neighbour, neighbour) < 0.25) return 0;
                return 1 - saturate(dot(normalize(centre), normalize(neighbour)));
            }

            half4 OutlineFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                if (_OutlineWidth <= 0.001) return half4(0, 0, 0, 0);
                float2 uv = input.texcoord;
                float centreDepth = EyeDepth(uv);
                float distanceScale = pow(saturate(max(_OutlineDistance, 0.001) / max(centreDepth, 0.001)), _DistanceFalloff);
                float pixelWidth = _OutlineWidth * _ScaledScreenParams.y / 1080.0 * distanceScale;
                // Below a pixel, reduce coverage as well as width so tiny details do not become solid ink.
                float2 stepUV = max(pixelWidth, 1.0) / _ScaledScreenParams.xy;
                float2 left = saturate(uv - float2(stepUV.x, 0));
                float2 right = saturate(uv + float2(stepUV.x, 0));
                float2 down = saturate(uv - float2(0, stepUV.y));
                float2 up = saturate(uv + float2(0, stepUV.y));

                // Second differences reject smooth perspective gradients on the floor and walls.
                float depthEdge = max(abs(EyeDepth(left) + EyeDepth(right) - 2 * centreDepth),
                    abs(EyeDepth(down) + EyeDepth(up) - 2 * centreDepth)) / max(centreDepth, 1.0);
                float3 normal = SampleSceneNormals(uv);
                float normalEdge = max(max(NormalEdge(normal, SampleSceneNormals(left)), NormalEdge(normal, SampleSceneNormals(right))),
                    max(NormalEdge(normal, SampleSceneNormals(down)), NormalEdge(normal, SampleSceneNormals(up))));
                float edge = max(depthEdge / max(_DepthThreshold, 0.0001), normalEdge / max(_NormalThreshold, 0.0001));
                half coverage = smoothstep(0.75, 1.0, edge) * saturate(pixelWidth);
                return half4(_OutlineColor.rgb, _OutlineColor.a * coverage);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
