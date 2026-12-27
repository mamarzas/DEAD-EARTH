Shader "DeadEarth/RedBay/FoliageTransmission"
{
    Properties
    {
        _BaseColor ("Leaf Albedo", Color) = (0.13, 0.23, 0.09, 1)
        _TranslucencyColor ("Back-light Transmission Tint", Color) = (0.39, 0.48, 0.20, 1)
        _TranslucencyStrength ("Transmission Strength", Range(0,2)) = 0.48
        _TransmissionPower ("Transmission Lobe", Range(0.5,8)) = 2.2
        _WindStrength ("Maximum Wind Displacement", Range(0,0.5)) = 0.12
        _WindFrequency ("Wind Spatial Frequency", Range(0,2)) = 0.18
        _WindSpeed ("Wind Temporal Frequency", Range(0,5)) = 1.2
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
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float _DE_EnvironmentWind;
            float4 _DE_EnvironmentWindDirection;
            float _DE_EnvironmentWetness;

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _TranslucencyColor;
                float _TranslucencyStrength;
                float _TransmissionPower;
                float _WindStrength;
                float _WindFrequency;
                float _WindSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 windDirection = normalize(
                    float3(_DE_EnvironmentWindDirection.x, 0.0,
                           _DE_EnvironmentWindDirection.z) + float3(0.0001, 0.0, 0.0001));
                float canopyMask = saturate((input.positionOS.y - 2.2) / 4.2);
                float phase = _Time.y * _WindSpeed +
                    dot(positionWS.xz, windDirection.xz) * _WindFrequency;
                float gust = sin(phase) * 0.70 + sin(phase * 0.43 + 1.7) * 0.30;
                float displacement = gust * _WindStrength *
                    saturate(_DE_EnvironmentWind) * canopyMask;
                positionWS.xz += windDirection.xz * displacement;
                positionWS.y += abs(gust) * displacement * 0.16;

                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 normalWS = normalize(input.normalWS);
                float3 viewDirection = normalize(GetWorldSpaceViewDir(input.positionWS));
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));

                float frontDiffuse = saturate(dot(normalWS, mainLight.direction));
                float backTransmission = pow(
                    saturate(dot(-normalWS, mainLight.direction)),
                    max(0.5, _TransmissionPower));

                float3 ambient = max(SampleSH(normalWS), 0.10);
                float shadowAttenuation = mainLight.shadowAttenuation;
                float3 direct = mainLight.color *
                    (frontDiffuse * shadowAttenuation +
                     backTransmission * _TranslucencyStrength * 0.45);

                float viewWrap = pow(
                    saturate(1.0 - dot(normalWS, viewDirection)), 2.0) * 0.08;
                float wetDarkening = lerp(1.0, 0.92, saturate(_DE_EnvironmentWetness));
                float3 albedo = _BaseColor.rgb * wetDarkening;
                float3 transmission = _TranslucencyColor.rgb *
                    backTransmission * _TranslucencyStrength * mainLight.color;

                float3 color = albedo * (ambient + direct) + transmission + albedo * viewWrap;
                return half4(color, _BaseColor.a);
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
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _DE_EnvironmentWind;
            float4 _DE_EnvironmentWindDirection;

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _TranslucencyColor;
                float _TranslucencyStrength;
                float _TransmissionPower;
                float _WindStrength;
                float _WindFrequency;
                float _WindSpeed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 windDirection = normalize(
                    float3(_DE_EnvironmentWindDirection.x, 0.0,
                           _DE_EnvironmentWindDirection.z) + float3(0.0001, 0.0, 0.0001));
                float canopyMask = saturate((input.positionOS.y - 2.2) / 4.2);
                float phase = _Time.y * _WindSpeed +
                    dot(positionWS.xz, windDirection.xz) * _WindFrequency;
                float gust = sin(phase) * 0.70 + sin(phase * 0.43 + 1.7) * 0.30;
                float displacement = gust * _WindStrength *
                    saturate(_DE_EnvironmentWind) * canopyMask;
                positionWS.xz += windDirection.xz * displacement;
                positionWS.y += abs(gust) * displacement * 0.16;
                output.positionCS = TransformWorldToHClip(positionWS);
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}