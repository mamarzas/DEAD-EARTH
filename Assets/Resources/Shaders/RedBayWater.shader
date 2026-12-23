Shader "DeadEarth/RedBay/AnimatedWater"
{
    Properties
    {
        _BaseColor ("Water Tint", Color) = (0.025, 0.14, 0.17, 0.82)
        _WaveAmplitude ("Wave Amplitude", Float) = 0.16
        _WaveFrequency ("Wave Frequency", Float) = 0.035
        _WaveSpeed ("Wave Speed", Float) = 0.8
        _FresnelPower ("Fresnel Power", Float) = 3.2
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _WaveAmplitude;
                float _WaveFrequency;
                float _WaveSpeed;
                float _FresnelPower;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float phaseX = positionWS.x * _WaveFrequency + _Time.y * _WaveSpeed;
                float phaseZ = positionWS.z * _WaveFrequency * 0.73 + _Time.y * _WaveSpeed * 0.82;
                float wave = sin(phaseX) * _WaveAmplitude
                           + cos(phaseZ) * _WaveAmplitude * 0.55;
                positionWS.y += wave;

                float slopeX = cos(phaseX) * _WaveFrequency * _WaveAmplitude;
                float slopeZ = -sin(phaseZ) * _WaveFrequency * 0.73
                             * _WaveAmplitude * 0.55;
                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = normalize(float3(-slopeX, 1.0, -slopeZ));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 normalWS = normalize(input.normalWS);
                float3 viewDirection = normalize(GetWorldSpaceViewDir(input.positionWS));
                float fresnel = pow(1.0 - saturate(dot(normalWS, viewDirection)),
                                    max(0.5, _FresnelPower));
                float3 waterColor = lerp(_BaseColor.rgb, _BaseColor.rgb * 1.55,
                                         fresnel * 0.55);
                return half4(waterColor, saturate(_BaseColor.a + fresnel * 0.1));
            }
            ENDHLSL
        }
    }
    FallBack Off
}