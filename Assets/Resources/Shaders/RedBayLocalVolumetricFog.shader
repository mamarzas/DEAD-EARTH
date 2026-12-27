Shader "DeadEarth/RedBay/LocalVolumetricFog"
{
    Properties
    {
        _FogTint ("Fog Scattering Tint", Color) = (0.43,0.52,0.55,1)
        _DensityMultiplier ("Density Multiplier", Range(0.1,4)) = 1.65
        _HeightFalloff ("Height Falloff", Range(0,0.5)) = 0.045
        _Anisotropy ("Forward Scattering", Range(-0.2,0.8)) = 0.28
        _SunScatter ("Sun Scattering", Range(0,2)) = 0.65
        _AmbientFill ("Ambient Fill", Range(0,2)) = 0.72
        _NoiseAmount ("Density Noise", Range(0,0.4)) = 0.12
        _NoiseScale ("Noise Scale", Range(0.01,1)) = 0.085
        _NoiseSpeed ("Noise Speed", Range(0,0.5)) = 0.025
        _MaximumOpacity ("Maximum Opacity", Range(0,0.9)) = 0.58
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalPipeline"
            "RenderType"="Transparent"
            "Queue"="Transparent+10"
        }

        Pass
        {
            Name "LocalRaymarchedFog"
            Tags { "LightMode"="UniversalForward" }
            Cull Front
            ZWrite Off
            ZTest Always
            Blend One OneMinusSrcAlpha
            ColorMask RGB

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            #define DE_FOG_STEPS 8

            CBUFFER_START(UnityPerMaterial)
                float4 _FogTint;
                float _DensityMultiplier;
                float _HeightFalloff;
                float _Anisotropy;
                float _SunScatter;
                float _AmbientFill;
                float _NoiseAmount;
                float _NoiseScale;
                float _NoiseSpeed;
                float _MaximumOpacity;
            CBUFFER_END

            float _DE_EnvironmentFog;
            float _DE_EnvironmentDaylight;
            float _DE_EnvironmentWind;
            float4 _DE_EnvironmentFogColor;

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                return output;
            }

            bool IntersectUnitBox(float3 origin, float3 direction, out float nearT, out float farT)
            {
                float3 safeDirection = float3(\n                    abs(direction.x) < 0.0001 ? (direction.x < 0.0 ? -0.0001 : 0.0001) : direction.x,\n                    abs(direction.y) < 0.0001 ? (direction.y < 0.0 ? -0.0001 : 0.0001) : direction.y,\n                    abs(direction.z) < 0.0001 ? (direction.z < 0.0 ? -0.0001 : 0.0001) : direction.z);
                float3 inverseDirection = rcp(safeDirection);
                float3 t0 = (-0.5 - origin) * inverseDirection;
                float3 t1 = ( 0.5 - origin) * inverseDirection;
                float3 tMin = min(t0,t1);
                float3 tMax = max(t0,t1);
                nearT = max(max(tMin.x,tMin.y),tMin.z);
                farT = min(min(tMax.x,tMax.y),tMax.z);
                return farT > max(nearT,0.0);
            }

            float HashNoise(float3 p)
            {
                return frac(sin(dot(p,float3(127.1,311.7,74.7))) * 43758.5453);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float rawDepth = SampleSceneDepth(screenUV);

                #if UNITY_REVERSED_Z
                    bool skyPixel = rawDepth <= 0.00001;
                #else
                    bool skyPixel = rawDepth >= 0.99999;
                #endif

                float3 cameraWS = _WorldSpaceCameraPos;
                float3 rayDirectionWS = normalize(input.positionWS - cameraWS);
                float3 rayOriginOS = TransformWorldToObject(cameraWS);
                // Keep the inverse-transform scale. The world ray is unit length, so
                // box intersection t remains measured in metres even for non-uniform boxes.
                float3 rayDirectionOS = TransformWorldToObjectDir(rayDirectionWS, false);

                float boxNear;
                float boxFar;
                if (!IntersectUnitBox(rayOriginOS,rayDirectionOS,boxNear,boxFar))
                    return half4(0,0,0,0);

                float startT = max(boxNear,0.0);
                float endT = boxFar;

                if (!skyPixel)
                {
                    float3 sceneWS = ComputeWorldSpacePosition(
                        screenUV, rawDepth, UNITY_MATRIX_I_VP);
                    float3 sceneOS = TransformWorldToObject(sceneWS);
                    float directionLengthSquared = max(0.000001, dot(rayDirectionOS,rayDirectionOS));\n                    float sceneT = dot(sceneOS - rayOriginOS,rayDirectionOS) / directionLengthSquared;
                    endT = min(endT,sceneT);
                }

                float rayLength = endT - startT;
                if (rayLength <= 0.001)
                    return half4(0,0,0,0);

                float stepLength = rayLength / DE_FOG_STEPS;
                Light mainLight = GetMainLight();
                float3 lightDirection = normalize(mainLight.direction);
                float cosTheta = dot(-rayDirectionWS,lightDirection);
                float g = clamp(_Anisotropy, -0.2, 0.8);
                float phaseDenominator = max(
                    0.02,
                    pow(1.0 + g*g - 2.0*g*cosTheta,1.5));
                float phase = (1.0-g*g) / phaseDenominator;
                float daylight = saturate(_DE_EnvironmentDaylight);

                float3 fogColor = lerp(_FogTint.rgb,_DE_EnvironmentFogColor.rgb,0.35);
                float3 illumination = fogColor * _AmbientFill +
                    mainLight.color * (_SunScatter * phase * daylight);
                float transmittance = 1.0;
                float3 accumulatedLight = 0.0;

                [unroll]
                for (int stepIndex = 0; stepIndex < DE_FOG_STEPS; stepIndex++)
                {
                    float distanceAlongRay = startT + (stepIndex + 0.5) * stepLength;
                    float3 samplePositionOS = rayOriginOS + rayDirectionOS * distanceAlongRay;
                    float3 samplePositionWS = cameraWS + rayDirectionWS * distanceAlongRay;

                    float height01 = saturate(samplePositionOS.y + 0.5);
                    float heightDensity = exp(-max(0.0,samplePositionWS.y) * _HeightFalloff);
                    float noise = HashNoise(floor(samplePositionWS * _NoiseScale +
                        _Time.y * _NoiseSpeed * (1.0 + _DE_EnvironmentWind)));
                    float noiseMultiplier = lerp(1.0,
                        0.78 + noise * 0.44, _NoiseAmount);
                    float density = max(0.0,_DE_EnvironmentFog) *
                        _DensityMultiplier * heightDensity *
                        lerp(0.72,1.0,height01) * noiseMultiplier;

                    float stepTransmittance = exp(-density * stepLength);
                    float stepOpacity = 1.0 - stepTransmittance;
                    accumulatedLight += transmittance * stepOpacity * illumination;
                    transmittance *= stepTransmittance;
                }

                float alpha = min(_MaximumOpacity,1.0-transmittance);
                accumulatedLight *= alpha / max(0.0001,1.0-transmittance);
                return half4(accumulatedLight,alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}