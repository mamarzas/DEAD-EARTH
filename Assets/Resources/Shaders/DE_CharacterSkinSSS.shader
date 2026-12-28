Shader "DeadEarth/Character/SkinSSS"
{
    Properties
    {
        _BaseMap ("Skin Albedo", 2D) = "white" {}
        _BaseColor ("Skin Base Tint", Color) = (1,1,1,1)
        _BumpMap ("Macro Normal", 2D) = "bump" {}
        _BumpScale ("Macro Normal Strength", Range(0,2)) = 1
        _MetallicGlossMap ("Metallic / Smoothness", 2D) = "white" {}
        _UseMetallicMap ("Use Metallic Map", Range(0,1)) = 1
        _Metallic ("Metallic", Range(0,1)) = 0
        _Smoothness ("Base Smoothness", Range(0,1)) = 0.34
        _OcclusionMap ("Ambient Occlusion", 2D) = "white" {}
        _OcclusionStrength ("AO Strength", Range(0,1)) = 1
        _SkinMicroNormalMap ("Pore Micro Normal", 2D) = "bump" {}
        _SkinMicroNormalStrength ("Pore Normal Strength", Range(0,1)) = 0.16
        _SkinRoughnessMap ("Skin Micro Roughness", 2D) = "gray" {}
        _SkinDetailMaskMap ("Tone / Redness / Blemish Detail", 2D) = "gray" {}
        _SkinToneVariationStrength ("Natural Tone Variation", Range(0,0.5)) = 0.18
        _SkinBlemishStrength ("Small Blemish Contrast", Range(0,0.5)) = 0.12
        _SkinRoughnessStrength ("Roughness Variation", Range(0,1)) = 0.22
        _ThicknessMap ("Painted Thin-Tissue Transmission", 2D) = "gray" {}
        _ThicknessStrength ("Thickness Mask Strength", Range(0,1)) = 0.55
        _ScatterColor ("Subsurface Scatter Tint", Color) = (0.78,0.32,0.23,1)
        _ScatterStrength ("Subsurface Strength", Range(0,1)) = 0.22
        _ScatterPower ("Backscatter Lobe", Range(0.5,8)) = 2.8
        _ScatterDistortion ("Light Direction Distortion", Range(0,1)) = 0.24
        _ScatterWrap ("Diffuse Wrap", Range(0,1)) = 0.18
        _SkinWarmth ("Skin Warmth", Range(0,1)) = 0.62
        _SkinWetness ("Skin Surface Wetness", Range(0,1)) = 0
        _WetSmoothnessBoost ("Wet Smoothness Boost", Range(0,0.4)) = 0.12
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalPipeline"
            "RenderType"="Opaque"
            "Queue"="Geometry"
            "UniversalMaterialType"="Lit"
        }

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex SkinVert
            #pragma fragment SkinFrag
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
                half4 _ScatterColor;
                half _BumpScale;
                half _UseMetallicMap;
                half _Metallic;
                half _Smoothness;
                half _OcclusionStrength;
                half _SkinMicroNormalStrength;
                half _SkinRoughnessStrength;
                half _SkinToneVariationStrength;
                half _SkinBlemishStrength;
                half _ThicknessStrength;
                half _ScatterStrength;
                half _ScatterPower;
                half _ScatterDistortion;
                half _ScatterWrap;
                half _SkinWarmth;
                half _SkinWetness;
                half _WetSmoothnessBoost;
            CBUFFER_END

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap);
            TEXTURE2D(_OcclusionMap); SAMPLER(sampler_OcclusionMap);
            TEXTURE2D(_SkinMicroNormalMap); SAMPLER(sampler_SkinMicroNormalMap);
            TEXTURE2D(_SkinRoughnessMap); SAMPLER(sampler_SkinRoughnessMap);
            TEXTURE2D(_SkinDetailMaskMap); SAMPLER(sampler_SkinDetailMaskMap);
            TEXTURE2D(_ThicknessMap); SAMPLER(sampler_ThicknessMap);

            float _DE_EnvironmentWetness;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                half fogFactor : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings SkinVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normals = GetVertexNormalInputs(input.normalOS, input.tangentOS);

                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = normals.normalWS;
                output.tangentWS = half4(normals.tangentWS,
                    input.tangentOS.w * GetOddNegativeScale());
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 SkinFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half4 albedoSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                half3 macroNormal = UnpackNormalScale(
                    SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);
                half3 encodedPoreNormal = SAMPLE_TEXTURE2D(
                    _SkinMicroNormalMap, sampler_SkinMicroNormalMap, input.uv).rgb * 2.0h - 1.0h;
                half3 poreNormal = normalize(half3(
                    encodedPoreNormal.xy * _SkinMicroNormalStrength,
                    lerp(1.0h, encodedPoreNormal.z, _SkinMicroNormalStrength)));
                half3 normalTS = normalize(half3(
                    macroNormal.xy + poreNormal.xy,
                    max(0.15h, macroNormal.z * poreNormal.z)));

                half3 normalWS = normalize(input.normalWS);
                half3 tangentWS = normalize(input.tangentWS.xyz);
                half3 bitangentWS = normalize(cross(normalWS, tangentWS) * input.tangentWS.w);
                half3x3 tangentToWorld = half3x3(tangentWS, bitangentWS, normalWS);
                normalWS = normalize(TransformTangentToWorld(normalTS, tangentToWorld));

                half4 metallicGloss = SAMPLE_TEXTURE2D(
                    _MetallicGlossMap, sampler_MetallicGlossMap, input.uv);
                half occlusionSample = SAMPLE_TEXTURE2D(
                    _OcclusionMap, sampler_OcclusionMap, input.uv).g;
                half poreRoughness = SAMPLE_TEXTURE2D(
                    _SkinRoughnessMap, sampler_SkinRoughnessMap, input.uv).r;
                half3 naturalDetail = SAMPLE_TEXTURE2D(
                    _SkinDetailMaskMap, sampler_SkinDetailMaskMap, input.uv).rgb;
                half thickness = SAMPLE_TEXTURE2D(
                    _ThicknessMap, sampler_ThicknessMap, input.uv).r;

                half wetness = saturate(max(_SkinWetness, _DE_EnvironmentWetness * 0.42));
                half warmth = saturate(_SkinWarmth);

                // Keep warmth subtle: the base albedo remains the source of identity,
                // pigmentation and blemishes. This is only a restrained blood/temperature response.
                half3 warmthTint = lerp(half3(0.96h,0.975h,0.99h),
                                        half3(1.015h,0.995h,0.985h), warmth);
                half3 albedo = albedoSample.rgb * warmthTint;
                half redness = saturate(naturalDetail.g) * _SkinToneVariationStrength;
                half blemish = saturate(naturalDetail.b) * _SkinBlemishStrength;
                albedo *= lerp(half3(1,1,1), half3(1.025h,0.986h,0.979h), redness);
                albedo = lerp(albedo, albedo * half3(0.91h,0.925h,0.935h), blemish);
                albedo *= lerp(1.0h, 0.965h, wetness);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo;
                surfaceData.metallic = lerp(_Metallic, metallicGloss.r, _UseMetallicMap);
                surfaceData.specular = half3(0.04h,0.04h,0.04h);

                half smoothness = lerp(_Smoothness, metallicGloss.a, _UseMetallicMap);
                half combinedRoughness = saturate(poreRoughness * 0.72h + naturalDetail.r * 0.28h);
                half roughnessDelta = (0.5h - combinedRoughness) * _SkinRoughnessStrength;
                surfaceData.smoothness = saturate(
                    smoothness + roughnessDelta + wetness * _WetSmoothnessBoost);

                surfaceData.normalTS = normalTS;
                surfaceData.occlusion = lerp(1.0h, occlusionSample, _OcclusionStrength);
                surfaceData.emission = 0;
                surfaceData.alpha = albedoSample.a;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord = input.fogFactor;
                inputData.vertexLighting = VertexLighting(input.positionWS, normalWS);
                inputData.bakedGI = SampleSH(normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1,1,1,1);

                half4 color = UniversalFragmentPBR(inputData, surfaceData);

                Light mainLight = GetMainLight(inputData.shadowCoord);
                half3 lightDirection = normalize(mainLight.direction);
                half3 viewDirection = normalize(inputData.viewDirectionWS);
                half ndotl = dot(normalWS, lightDirection);

                // Cheap single-scattering approximation for mobile URP. Thickness is
                // an authored mask; facial/ear/nose regions should be thinner than skull/torso.
                half wrappedDiffuse = saturate((ndotl + _ScatterWrap) /
                    (1.0h + _ScatterWrap));
                half backFacing = saturate(
                    dot(-viewDirection, lightDirection) +
                    _ScatterDistortion * (1.0h - saturate(ndotl)));
                half backscatter = pow(backFacing, max(0.5h, _ScatterPower));
                // The authored map is interpreted as a thin-tissue transmission mask:
                // 1 = thin/high transmission (ear rim, nostril edge), 0 = dense tissue.
                // A neutral fallback map is supplied when no character-specific mask exists.
                half thicknessWeight = lerp(1.0h, lerp(0.32h, 1.0h, thickness), _ThicknessStrength);

                half shadowAndRange = mainLight.shadowAttenuation * mainLight.distanceAttenuation;
                half3 scatterDirect = _ScatterColor.rgb * mainLight.color *
                    (backscatter + wrappedDiffuse * 0.12h) *
                    (_ScatterStrength * thicknessWeight * shadowAndRange);

                color.rgb += scatterDirect * lerp(0.82h, 1.0h, warmth);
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