Shader "ArtExploration/ForestGround"
{
    Properties
    {
        _BaseColor ("Meadow Color", Color) = (0.29, 0.43, 0.21, 1.0)
        _PatchColor ("Secondary Moss / Shade Color", Color) = (0.20, 0.32, 0.16, 1.0)
        _ClearingColor ("Clearing Earth / Soft Grass", Color) = (0.37, 0.46, 0.26, 1.0)
        _ClearingRadius ("Clearing Radius (m)", Range(1.0, 20.0)) = 6.5
        _NoiseScale ("Organic Patch Scale", Range(0.02, 0.5)) = 0.085
        _MicroScale ("Fine Detail Scale", Range(0.2, 4.0)) = 1.1
        _MicroStrength ("Fine Detail Strength", Range(0.0, 0.25)) = 0.07
        _SlopeColor ("Slope / Rock Blend Color", Color) = (0.36, 0.35, 0.31, 1.0)
        _SlopeThreshold ("Slope Blend Threshold", Range(0.5, 0.99)) = 0.88
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
                float4 shadowCoord : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _PatchColor;
                half4 _ClearingColor;
                half  _ClearingRadius;
                half  _NoiseScale;
                half  _MicroScale;
                half  _MicroStrength;
                half4 _SlopeColor;
                half  _SlopeThreshold;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float valueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float fbm2(float2 p)
            {
                float v = 0.0;
                v += 0.62 * valueNoise(p);
                v += 0.38 * valueNoise(p * 2.13 + float2(17.2, 9.4));
                return v;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                output.shadowCoord = GetShadowCoord(posInputs);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 xz = input.positionWS.xz;
                float macroN = fbm2(xz * _NoiseScale);
                float microN = valueNoise(xz * _MicroScale);

                half3 albedo = lerp(_PatchColor.rgb, _BaseColor.rgb, saturate(macroN));

                // Soft central clearing around seated participant
                float dist = length(xz);
                float clearingMask = 1.0 - smoothstep(_ClearingRadius * 0.45, _ClearingRadius * 1.25, dist + (macroN - 0.5) * 2.2);
                albedo = lerp(albedo, _ClearingColor.rgb, saturate(clearingMask * 0.65));

                // Subtle organic micro-variation
                albedo *= (1.0h + ((half)microN - 0.5h) * 2.0h * _MicroStrength);

                // Gentle rock/earth blend on steeper hillside slopes
                half3 normalWS = normalize(input.normalWS);
                half slopeFactor = 1.0h - smoothstep(_SlopeThreshold - 0.12h, _SlopeThreshold, normalWS.y);
                albedo = lerp(albedo, _SlopeColor.rgb, saturate(slopeFactor));

                // URP Main Light + soft shadows + spherical harmonics ambient
                Light mainLight = GetMainLight(input.shadowCoord);
                half ndotl = saturate(dot(normalWS, mainLight.direction));
                half shadowAtten = lerp(0.35h, 1.0h, mainLight.shadowAttenuation);
                half3 direct = mainLight.color * (ndotl * shadowAtten);
                half3 ambient = SampleSH(normalWS);

                half3 finalCol = albedo * (direct + ambient);
                finalCol = MixFog(finalCol, input.fogFactor);
                return half4(finalCol, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
    }
}
