Shader "ArtExploration/BreathingOrb"
{
    Properties
    {
        _CoreColor ("Core Color", Color) = (0.78, 0.93, 0.96, 0.32)
        _RimColor ("Rim Glow Color", Color) = (0.96, 0.99, 1.0, 0.88)
        _FresnelPower ("Fresnel Power", Range(0.5, 6.0)) = 2.4
        _Pulse ("Breathing Pulse (0..1)", Range(0.0, 1.0)) = 0.5
        _AlphaScale ("Visibility Alpha", Range(0.0, 1.0)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardTranslucent"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                float3 viewDirWS  : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _RimColor;
                half  _FresnelPower;
                half  _Pulse;
                half  _AlphaScale;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.normalWS = normInputs.normalWS;
                output.viewDirWS = GetWorldSpaceNormalizeViewDir(posInputs.positionWS);
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half3 n = normalize(input.normalWS);
                half3 v = normalize(input.viewDirWS);
                half ndotv = saturate(dot(n, v));

                // Soft Fresnel rim + calm pearlescent core modulated gently by breathing wave
                half fresnel = pow(1.0h - ndotv, _FresnelPower);
                half softCore = smoothstep(0.0h, 0.9h, ndotv);

                half pulseGlow = lerp(0.86h, 1.16h, _Pulse);
                half3 col = lerp(_CoreColor.rgb * (0.9h + 0.15h * softCore), _RimColor.rgb, fresnel);
                col *= pulseGlow;

                // Soft edge fade at extreme silhouette for silky integration
                half edgeSoftness = smoothstep(0.0h, 0.18h, ndotv);
                half alpha = lerp(_CoreColor.a, _RimColor.a, fresnel) * edgeSoftness * lerp(0.82h, 1.0h, _Pulse) * _AlphaScale;

                col = MixFog(col, input.fogFactor * 0.35h);
                return half4(col, saturate(alpha));
            }
            ENDHLSL
        }
    }
}
