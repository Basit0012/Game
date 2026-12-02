Shader "TheEndlessHallway/URP/HallwayDistortion"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _Distortion ("Fold Distortion", Range(0, 1)) = 0.0
        _WaveFreq ("Wave Frequency", Float) = 6.0
        _WaveAmp ("Wave Amplitude", Float) = 0.15
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _Distortion;
                float _WaveFreq;
                float _WaveAmp;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 pos = IN.positionOS.xyz;
                float wave = sin(pos.z * _WaveFreq + _Time.y * 3.0) * _WaveAmp * _Distortion;
                pos.x += wave;
                pos.y += cos(pos.z * _WaveFreq * 0.5 + _Time.y * 2.0) * _WaveAmp * _Distortion;
                OUT.positionHCS = TransformObjectToHClip(pos);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uvShift = float2(sin(IN.uv.y * 12.0 + _Time.y * 4.0) * 0.015 * _Distortion, 0);
                half4 col = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv + uvShift) * _BaseColor;
                return col;
            }
            ENDHLSL
        }
    }
}
