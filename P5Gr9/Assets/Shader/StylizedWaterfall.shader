// Stylized toon waterfall for URP — made for Meta Quest (unlit, no refraction, no depth texture).
// Use it on the mesh from WaterfallMesh.cs (needs UV0 = 0-1 masks and UV1 = flow measured in waterfall widths).
// Version 2: pattern scales with the waterfall, so it looks the same at any size.
Shader "Custom/StylizedWaterfall"
{
    Properties
    {
        [Header(Colors)]
        _DeepColor ("Deep Color", Color) = (0.16, 0.45, 0.70, 1)
        _LightColor ("Light Color", Color) = (0.38, 0.72, 0.92, 1)
        _FoamColor ("Foam Color", Color) = (0.93, 0.97, 1, 1)

        [Header(Flow)]
        [NoScaleOffset] _NoiseTex ("Noise Texture", 2D) = "gray" {}
        _FlowSpeed ("Flow Speed (widths per second)", Float) = 1.25
        _BandScale ("Color Bands Repeats (X across, Y per width along)", Vector) = (1.2, 0.24, 0, 0)
        _BandThreshold ("Light Color Amount (lower = more)", Range(0, 1)) = 0.5
        _StreakScale ("Foam Streaks Repeats (X across, Y per width along)", Vector) = (3, 0.15, 0, 0)
        _StreakSpeed ("Foam Streaks Speed Multiplier", Float) = 1.4
        _StreakThreshold ("Foam Streaks Amount (higher = fewer)", Range(0, 1)) = 0.85

        [Header(Foam Edges)]
        _TopFoam ("Foam at Top Lip (in widths)", Range(0, 2)) = 0.3
        _EdgeFoam ("Foam at Sides (0-0.5 of width)", Range(0, 0.5)) = 0.03

        [Header(Fade)]
        _FadeStart ("Bottom Fade Starts At (0-1 of length)", Range(0, 1)) = 0.7
        _Opacity ("Opacity", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+100"   // drawn after transparent foliage
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off   // visible from both sides

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv0        : TEXCOORD0;   // x = 0-1 across, y = 0-1 top to bottom
                float2 uv1        : TEXCOORD1;   // flow coordinates in meters
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uvMask     : TEXCOORD0;
                float2 uvFlow     : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO        // needed so it renders in both eyes on Quest
            };

            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                half4  _DeepColor;
                half4  _LightColor;
                half4  _FoamColor;
                float  _FlowSpeed;
                float4 _BandScale;
                half   _BandThreshold;
                float4 _StreakScale;
                float  _StreakSpeed;
                half   _StreakThreshold;
                half   _TopFoam;
                half   _EdgeFoam;
                half   _FadeStart;
                half   _Opacity;
            CBUFFER_END

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                VertexPositionInputs pos = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = pos.positionCS;
                OUT.uvMask = IN.uv0;
                OUT.uvFlow = IN.uv1;
                OUT.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float t = _Time.y * _FlowSpeed;

                // Two layers of the same noise, scrolling down the fall at different speeds
                float2 bandUV   = float2(IN.uvFlow.x * _BandScale.x,
                                         (IN.uvFlow.y - t) * _BandScale.y);
                float2 streakUV = float2(IN.uvFlow.x * _StreakScale.x + 0.37,
                                         (IN.uvFlow.y - t * _StreakSpeed) * _StreakScale.y);

                half n1 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, bandUV).r;
                half n2 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, streakUV).r;

                // Hard toon steps between colors
                half3 col = lerp(_DeepColor.rgb, _LightColor.rgb, step(_BandThreshold, n1));

                half wobble = 0.6h + n1 * 0.8h;   // makes foam edges uneven
                half foam = step(_StreakThreshold, n2);
                foam = max(foam, step(IN.uvFlow.y, _TopFoam * wobble));          // top lip
                half sideDist = min(IN.uvMask.x, 1.0h - IN.uvMask.x);
                foam = max(foam, step(sideDist, _EdgeFoam * wobble));             // sides

                col = lerp(col, _FoamColor.rgb, foam);

                // Fade out towards the bottom (hide the end inside mist)
                half alpha = (1.0h - smoothstep(_FadeStart, 1.0h, IN.uvMask.y)) * _Opacity;

                col = MixFog(col, IN.fogFactor);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
