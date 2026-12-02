Shader "TheEndlessHallway/URP/ObserverFresnelDissolve"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.08, 0.08, 0.09, 1)
        _BaseMap ("Base Map", 2D) = "white" {}
        _DissolveAmount ("Dissolve Amount", Range(0, 1)) = 0
        _FresnelPower ("Fresnel Power", Range(0.5, 8.0)) = 3.5
        _EdgeColor ("Edge Color", Color) = (0.65, 0.55, 0.42, 1)
        _EdgeWidth ("Edge Width", Range(0.0, 0.25)) = 0.08
        _NoiseScale ("Noise Scale", Float) = 18.0
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 viewDirWS : TEXCOORD2;
                float3 positionWS : TEXCOORD3;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                float _DissolveAmount;
                float _FresnelPower;
                half4 _EdgeColor;
                float _EdgeWidth;
                float _NoiseScale;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionHCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.viewDirWS = GetWorldSpaceViewDir(posInputs.positionWS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(IN.viewDirWS);
                float fresnel = pow(1.0 - saturate(dot(N, V)), _FresnelPower);

                float n = hash21(floor(IN.uv * _NoiseScale));
                float threshold = _DissolveAmount * (1.0 + _EdgeWidth);
                clip(n - threshold);

                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;
                Light mainLight = GetMainLight();
                half NdotL = saturate(dot(N, mainLight.direction));
                half3 lit = tex.rgb * (mainLight.color * NdotL + half3(0.18, 0.18, 0.20));

                float dissolveActive = saturate(_DissolveAmount * 25.0);
                float edgeMask = (1.0 - smoothstep(threshold, threshold + _EdgeWidth, n)) * dissolveActive;
                half3 finalCol = lit + _EdgeColor.rgb * (edgeMask + fresnel * _DissolveAmount);
                return half4(finalCol, 1.0);
            }
            ENDHLSL
        }
    }
}
