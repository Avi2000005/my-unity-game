Shader "Echoes/StylizedOceanWater"
{
    Properties
    {
        _ShallowColor("Shallow Color (Tropical Cyan)", Color) = (0.15, 0.78, 0.88, 0.78)
        _DeepColor("Deep Color (Ocean Navy)", Color) = (0.02, 0.14, 0.38, 0.94)
        _FoamColor("Foam & Crest Color", Color) = (0.95, 0.98, 1.0, 0.95)
        _FresnelPower("Fresnel Reflection Power", Range(1.0, 8.0)) = 3.5
        _WaveSpeed("Wave Animation Speed", Float) = 1.2
        _WaveFrequency("Wave Frequency", Float) = 0.25
        _WaveHeight("Wave Amplitude Height", Float) = 0.18
        _Smoothness("Surface Smoothness", Range(0.0, 1.0)) = 0.92
    }

    SubShader
    {
        Tags 
        { 
            "RenderType" = "Transparent" 
            "Queue" = "Transparent" 
            "RenderPipeline" = "UniversalPipeline" 
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float3 normalOS     : NORMAL;
                float2 uv           : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS   : SV_POSITION;
                float3 positionWS   : TEXCOORD0;
                float3 normalWS     : TEXCOORD1;
                float2 uv           : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float4 _FoamColor;
                float  _FresnelPower;
                float  _WaveSpeed;
                float  _WaveFrequency;
                float  _WaveHeight;
                float  _Smoothness;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);

                // Gentle rolling ocean waves
                float wave1 = sin(posWS.x * _WaveFrequency + _Time.y * _WaveSpeed) * _WaveHeight;
                float wave2 = cos(posWS.z * (_WaveFrequency * 1.3) + _Time.y * (_WaveSpeed * 0.85)) * (_WaveHeight * 0.7);
                posWS.y += wave1 + wave2;

                // Dynamic perturbed normal from wave slopes
                float dYdx = cos(posWS.x * _WaveFrequency + _Time.y * _WaveSpeed) * _WaveFrequency * _WaveHeight;
                float dYdz = -sin(posWS.z * (_WaveFrequency * 1.3) + _Time.y * (_WaveSpeed * 0.85)) * (_WaveFrequency * 1.3) * (_WaveHeight * 0.7);
                float3 perturbedNorm = normalize(float3(-dYdx, 1.0, -dYdz));

                output.positionCS = TransformWorldToHClip(posWS);
                output.positionWS = posWS;
                output.normalWS = TransformObjectToWorldNormal(perturbedNorm);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 normWS = normalize(input.normalWS);
                float3 viewDirWS = normalize(GetCameraPositionWS() - input.positionWS);

                // Fresnel effect for ocean reflection
                float NdotV = saturate(dot(normWS, viewDirWS));
                float fresnel = pow(1.0 - NdotV, _FresnelPower);

                // Water base color gradient
                half4 waterCol = lerp(_DeepColor, _ShallowColor, saturate(normWS.y * 0.7 + 0.3));

                // Wave crest highlighting
                float waveCrest = saturate(input.positionWS.y * 1.5);
                waterCol.rgb = lerp(waterCol.rgb, _FoamColor.rgb, waveCrest * 0.25);

                // Main light specular reflection & diffuse lighting
                Light mainLight = GetMainLight();
                float3 lightDir = normalize(mainLight.direction);
                float NdotL = saturate(dot(normWS, lightDir));

                // Blinn-Phong specular glint on waves
                float3 halfDir = normalize(lightDir + viewDirWS);
                float NdotH = saturate(dot(normWS, halfDir));
                float spec = pow(NdotH, _Smoothness * 128.0) * _Smoothness;

                // Final ocean color composite
                half3 finalColor = waterCol.rgb * (mainLight.color * (NdotL * 0.6 + 0.4));
                finalColor += mainLight.color * spec * 1.2;
                finalColor += _FoamColor.rgb * fresnel * 0.55;

                half alpha = lerp(waterCol.a, 0.98, fresnel * 0.7);
                return half4(finalColor, alpha);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
