Shader "TheEndlessHallway/URP/WetPortraitMelt"
{
    Properties
    {
        _BaseMap ("Portrait Texture", 2D) = "white" {}
        _MeltAmount ("Melt Progress", Range(0, 1)) = 0.0
        _DripSpeed ("Drip Speed", Float) = 0.35
        _DripStretch ("Drip Stretch", Range(0.0, 0.5)) = 0.18
        _WetDarken ("Wet Darken", Range(0.0, 0.8)) = 0.45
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
                float _MeltAmount;
                float _DripSpeed;
                float _DripStretch;
                float _WetDarken;
            CBUFFER_END

            float hash11(float p)
            {
                p = frac(p * 0.1031);
                p *= p + 33.33;
                p *= p + p;
                return frac(p);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float colBucket = floor(IN.uv.x * 48.0);
                float colRand = hash11(colBucket);
                float dripOffset = _MeltAmount * _DripStretch * (0.4 + colRand) + frac(_Time.y * _DripSpeed * colRand) * 0.03 * _MeltAmount;
                float2 uvMelted = float2(IN.uv.x, saturate(IN.uv.y + dripOffset));
                half4 col = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvMelted);
                col.rgb *= lerp(1.0, 1.0 - _WetDarken, _MeltAmount * (0.5 + 0.5 * colRand));
                return col;
            }
            ENDHLSL
        }
    }
}
