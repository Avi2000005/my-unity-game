Shader "Echoes/SmudgeBatShader"
{
    Properties
    {
        _Color ("Ink Body Color", Color) = (0.08, 0.08, 0.12, 1.0)
        _RimColor ("Rim Highlight", Color) = (0.25, 0.45, 0.85, 1.0)
        _EyeColor ("Eye Glow Color", Color) = (1.0, 0.25, 0.1, 1.0)
        _FlapSpeed ("Flap Speed", Float) = 16.0
        _FlapIntensity ("Flap Intensity", Float) = 0.50
        _FlapOffset ("Flap Phase Offset", Float) = 0.0
        _DiveAmount ("Dive Amount", Range(0, 1)) = 0.0
        _HitFlash ("Hit Flash", Range(0, 1)) = 0.0
    }
    SubShader
    {
        Tags 
        { 
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque" 
            "Queue" = "Geometry" 
        }
        LOD 200
        Cull Off

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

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
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 viewDirWS : TEXCOORD2;
                float3 positionOS : TEXCOORD3;
                float fogFactor : TEXCOORD4;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _RimColor;
                float4 _EyeColor;
                float _FlapSpeed;
                float _FlapIntensity;
                float _FlapOffset;
                float _DiveAmount;
                float _HitFlash;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionOS = input.positionOS.xyz;

                // Procedural Wing Flapping Vertex Motion
                float wingDist = max(0.0, abs(input.positionOS.x) - 0.08);
                float flapTime = _Time.y * _FlapSpeed + _FlapOffset;
                float flapWave = sin(flapTime);
                float flap = flapWave * wingDist * _FlapIntensity;
                float tipFlex = cos(flapTime - abs(input.positionOS.x) * 4.5) * wingDist * 0.22 * _FlapIntensity;

                float diveZ = wingDist * 0.35 * _DiveAmount;
                float diveX = lerp(1.0, 0.72, _DiveAmount);

                float4 displaced = input.positionOS;
                displaced.x *= diveX;
                displaced.y += (flap + tipFlex);
                displaced.z += diveZ;

                VertexPositionInputs vertexInputs = GetVertexPositionInputs(displaced.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = vertexInputs.positionCS;
                output.uv = input.uv;
                output.normalWS = normalInputs.normalWS;
                output.viewDirWS = GetWorldSpaceNormalizeViewDir(vertexInputs.positionWS);
                output.fogFactor = ComputeFogFactor(vertexInputs.positionCS.z);

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 col = _Color;

                // Basic directional lighting
                Light mainLight = GetMainLight();
                half NdotL = saturate(dot(normalize(input.normalWS), mainLight.direction) * 0.7 + 0.3);
                col.rgb *= NdotL;

                // Ink Rim Glow
                half rim = 1.0 - saturate(dot(normalize(input.viewDirWS), normalize(input.normalWS)));
                col.rgb += _RimColor.rgb * pow(rim, 3.2) * 0.65;

                // Sinister Glowing Eyes
                if (input.positionOS.z < -0.22 && abs(input.positionOS.x) < 0.06 && input.positionOS.y > 0.01)
                {
                    col.rgb = lerp(col.rgb, _EyeColor.rgb * 1.8, 0.9);
                }

                // Hit Flash feedback
                if (_HitFlash > 0.01)
                {
                    col.rgb = lerp(col.rgb, half3(0.3, 0.85, 1.0), _HitFlash * 0.9);
                }

                col.rgb = MixFog(col.rgb, input.fogFactor);
                return col;
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
