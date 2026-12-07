// A PS1-era look for the ape: flat, almost unlit shading with a fake fixed light, a worn texture, and vertex positions
// snapped to a coarse screen grid so the model shimmers and jitters a little. Lives in Resources so builds always include it.
Shader "Monk/PS1Flat"
{
    Properties
    {
        [MainTexture] _BaseMap("Texture", 2D) = "white" {}
        [MainColor] _BaseColor("Colour", Color) = (0.6, 0.6, 0.58, 1)
        _EmissionColor("Emission", Color) = (0, 0, 0, 1)
        _Snap("Vertex snap (grid cells across the screen)", Float) = 220
        _Shade("Fake shading amount", Range(0, 1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "PS1"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _EmissionColor;
                float _Snap;
                half _Shade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half shade : TEXCOORD1;
                half fog : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float4 clip = TransformObjectToHClip(input.positionOS.xyz);
                // PS1 vertex jitter: snap to a coarse grid in normalised screen space
                float2 ndc = clip.xy / clip.w;
                ndc = floor(ndc * _Snap + 0.5) / _Snap;
                clip.xy = ndc * clip.w;
                o.positionCS = clip;
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                float3 nWS = TransformObjectToWorldNormal(input.normalOS);
                o.shade = saturate(dot(nWS, normalize(float3(0.35, 0.85, 0.4))) * 0.5 + 0.5);
                o.fog = ComputeFogFactor(clip.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half3 col = tex.rgb * _BaseColor.rgb;
                col *= lerp(1.0h, 0.55h + 0.6h * i.shade, _Shade);
                col += _EmissionColor.rgb;
                col = MixFog(col, i.fog);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
