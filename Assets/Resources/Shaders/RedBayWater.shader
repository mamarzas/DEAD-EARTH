Shader "DeadEarth/RedBay/AnimatedWater"
{
    Properties
    {
        _BaseColor ("Water Tint", Color) = (0.025, 0.14, 0.17, 0.82)
        _WaveAmplitude ("Wave Amplitude", Float) = 0.16
        _WaveFrequency ("Wave Frequency", Float) = 0.035
        _WaveSpeed ("Wave Speed", Float) = 0.8
        _FresnelPower ("Fresnel Power", Float) = 3.2
        _ReflectionFactor ("Local Reflection Factor", Range(0,1)) = 1.0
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

            TEXTURE2D(_DE_RedBayReflectionTexture);
            SAMPLER(sampler_DE_RedBayReflectionTexture);
            float4x4 _DE_RedBayReflectionVP;
            float _DE_RedBayReflectionStrength;
            float _DE_RedBayReflectionYFlip;

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _WaveAmplitude;
                float _WaveFrequency;
                float _WaveSpeed;
                float _FresnelPower;
                float _ReflectionFactor;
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
                float4 reflectionCS : TEXCOORD2;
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
                output.reflectionCS = mul(_DE_RedBayReflectionVP, float4(positionWS, 1.0));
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

                float reflectionW = max(0.0001, input.reflectionCS.w);
                float2 reflectionUv = input.reflectionCS.xy / reflectionW * 0.5 + 0.5;
                if (_DE_RedBayReflectionYFlip > 0.5)
                    reflectionUv.y = 1.0 - reflectionUv.y;
                reflectionUv = saturate(reflectionUv);
                half3 reflectedColor = SAMPLE_TEXTURE2D(
                    _DE_RedBayReflectionTexture,
                    sampler_DE_RedBayReflectionTexture,
                    reflectionUv).rgb;

                float reflectionWeight = saturate(
                    _DE_RedBayReflectionStrength *
                    _ReflectionFactor *
                    (0.24 + fresnel * 0.76));
                waterColor = lerp(waterColor, reflectedColor * _BaseColor.rgb * 5.0,
                                  reflectionWeight);
                return half4(waterColor, saturate(_BaseColor.a + fresnel * 0.1));
            }
            ENDHLSL
        }
    }
    FallBack Off
}