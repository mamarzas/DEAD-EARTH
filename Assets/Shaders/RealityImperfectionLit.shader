Shader "DeadEarth/RealityImperfectionLit"
{
    Properties
    {
        _BaseMap("Albedo", 2D) = "white" {}
        _BaseColor("Base Tint", Color) = (1,1,1,1)
        _BumpMap("Normal Map", 2D) = "bump" {}
        _BumpScale("Normal Strength", Range(0,2)) = 1
        _ORMMap("Packed Occlusion / Roughness / Metallic", 2D) = "white" {}
        _UseORM("Use Packed ORM", Range(0,1)) = 0
        _Metallic("Metallic", Range(0,1)) = 0
        _Smoothness("Smoothness", Range(0,1)) = 0.35
        _DirtColor("Grime / Oxide Tint", Color) = (0.25,0.19,0.12,1)
        _MossColor("Moss Tint", Color) = (0.12,0.20,0.075,1)
        _WearColor("Exposed Edge Tint", Color) = (0.72,0.67,0.55,1)
        _DirtStrength("Grime Strength", Range(0,1)) = 0.55
        _MossStrength("Moss Strength", Range(0,1)) = 0.45
        _EdgeWearStrength("Edge Wear Strength", Range(0,1)) = 0.38
        _UseVertexMasks("Use Baked Vertex Masks", Range(0,1)) = 0
        _VegetationWind("Vegetation Wind Mode", Range(0,1)) = 0
        _WindFlexibility("Wind Flexibility", Range(0,1)) = 0.12
        _WindFrequency("Wind Frequency", Range(0.1,8)) = 1.7
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _DirtColor;
                half4 _MossColor;
                half4 _WearColor;
                half _BumpScale;
                half _UseORM;
                half _Metallic;
                half _Smoothness;
                half _DirtStrength;
                half _MossStrength;
                half _EdgeWearStrength;
                half _UseVertexMasks;
                half _VegetationWind;
                half _WindFlexibility;
                half _WindFrequency;
            CBUFFER_END

            float _RealityRain;
            float _RealityWetness;
            float _RealityWind;
            float4 _RealityWindDirection;

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_ORMMap); SAMPLER(sampler_ORMMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 tangentWS : TEXCOORD2;
                half4 color : COLOR;
                float2 uv : TEXCOORD3;
                half fogFactor : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float HashObject(float3 p)
            {
                return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453);
            }

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float2 windDirection = normalize(_RealityWindDirection.xz + float2(0.0001, 0.0001));
                float3 objectOrigin = float3(unity_ObjectToWorld._m03,
                    unity_ObjectToWorld._m13, unity_ObjectToWorld._m23);
                float phase = dot(positionWS.xz, windDirection) * 0.13 +
                    _Time.y * _WindFrequency + HashObject(objectOrigin) * 6.28318;
                float sway = sin(phase) + sin(phase * 0.47 + 1.7) * 0.35 +
                    sin(phase * 0.23 + input.positionOS.y * 1.1 +
                        input.positionOS.x * 0.7) * 0.12;
                float windMask = saturate(input.color.a) * _VegetationWind * _UseVertexMasks;
                float windAmount = sway * _RealityWind * _WindFlexibility * windMask;
                positionWS.xz += windDirection * windAmount;
                positionWS.y += abs(windAmount) * 0.35;

                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                float3 tangentWS = TransformObjectToWorldDir(input.tangentOS.xyz);
                if (dot(tangentWS, tangentWS) < 0.0001)
                    tangentWS = cross(output.normalWS,
                        abs(output.normalWS.y) < 0.99 ? float3(0, 1, 0) : float3(1, 0, 0));
                output.tangentWS = half4(normalize(tangentWS),
                    input.tangentOS.w * GetOddNegativeScale());
                output.color = input.color;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                half3 orm = SAMPLE_TEXTURE2D(_ORMMap, sampler_ORMMap, input.uv).rgb;
                half3 normalTS = UnpackNormalScale(
                    SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);

                half3 normalWS = normalize(input.normalWS);
                half3 tangentWS = normalize(input.tangentWS.xyz);
                half3 bitangentWS = normalize(cross(normalWS, tangentWS) * input.tangentWS.w);
                half3x3 tangentToWorld = half3x3(tangentWS, bitangentWS, normalWS);
                normalWS = normalize(TransformTangentToWorld(normalTS, tangentToWorld));

                float3 objectOrigin = float3(unity_ObjectToWorld._m03,
                    unity_ObjectToWorld._m13, unity_ObjectToWorld._m23);
                half variation = lerp(0.94h, 1.06h, HashObject(objectOrigin));

                half wetness = saturate(max(_RealityWetness,
                    _RealityRain * saturate(normalWS.y) * 0.72h));
                half4 bakedMasks = input.color * _UseVertexMasks;
                half grime = saturate(bakedMasks.r * _DirtStrength);
                half moss = saturate(bakedMasks.g * _MossStrength * wetness);
                half edgeWear = saturate(bakedMasks.b * _EdgeWearStrength);
                half pooledWater = saturate(bakedMasks.a * (1.0h - _VegetationWind) *
                    wetness * saturate(normalWS.y));
                half packedSmoothness = 1.0h - orm.g;

                half3 albedo = baseSample.rgb * variation;
                albedo = lerp(albedo, _DirtColor.rgb, grime * 0.58h);
                albedo = lerp(albedo, _MossColor.rgb, moss * 0.72h);
                albedo = lerp(albedo, _WearColor.rgb, edgeWear * 0.46h);
                albedo *= lerp(1.0h, 0.72h, wetness * 0.42h);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo;
                surfaceData.metallic = lerp(_Metallic, orm.b, _UseORM);
                surfaceData.specular = half3(0.04h, 0.04h, 0.04h);
                surfaceData.smoothness = saturate(
                    lerp(_Smoothness, packedSmoothness, _UseORM) +
                    wetness * 0.32h + pooledWater * 0.22h - grime * 0.08h);
                surfaceData.normalTS = normalTS;
                surfaceData.occlusion = lerp(1.0h, orm.r, _UseORM);
                surfaceData.emission = 0;
                surfaceData.alpha = baseSample.a;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord = input.fogFactor;
                inputData.vertexLighting = VertexLighting(input.positionWS, normalWS);
                inputData.bakedGI = SampleSH(normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb = MixFog(color.rgb, input.fogFactor);
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;

            struct ShadowAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct ShadowVaryings { float4 positionCS : SV_POSITION; };

            ShadowVaryings ShadowVert(ShadowAttributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                ShadowVaryings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif
                output.positionCS = TransformWorldToHClip(
                    ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                #if UNITY_REVERSED_Z
                    output.positionCS.z = min(output.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    output.positionCS.z = max(output.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return output;
            }
            half4 ShadowFrag(ShadowVaryings input) : SV_TARGET { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct DepthAttributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct DepthVaryings { float4 positionCS : SV_POSITION; };

            DepthVaryings DepthVert(DepthAttributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                DepthVaryings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }
            half4 DepthFrag(DepthVaryings input) : SV_TARGET { return 0; }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}