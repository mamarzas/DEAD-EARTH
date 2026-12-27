Shader "DeadEarth/RedBay/VolumetricShaft"
{
    Properties
    {
        _ShaftColor ("Scattered Light Tint", Color) = (0.78, 0.84, 0.76, 1)
        _Density ("Scattering Density", Range(0,0.35)) = 0.11
        _NoiseScale ("Air Density Frequency", Range(0.1,4)) = 1.15
        _NoiseSpeed ("Air Turbulence Speed", Range(0,2)) = 0.12
        _BaseRadius ("Beam Base Radius", Float) = 0.42
        _TopRadius ("Beam Top Radius", Float) = 4.2
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+20"
        }

        Pass
        {
            Name "ScatteredLight"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            ColorMask RGB

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _DE_EnvironmentFog;
            float _DE_EnvironmentCloud;
            float _DE_EnvironmentDaylight;

            CBUFFER_START(UnityPerMaterial)
                float4 _ShaftColor;
                float _Density;
                float _NoiseScale;
                float _NoiseSpeed;
                float _BaseRadius;
                float _TopRadius;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionWS = positionWS;
                output.positionOS = input.positionOS.xyz;
                output.uv = input.uv;
                output.positionCS = TransformWorldToHClip(positionWS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float height01 = saturate(input.uv.y);
                float expectedRadius = lerp(_BaseRadius, _TopRadius, height01);
                float radial = length(input.positionOS.xz) / max(0.001, expectedRadius);
                float edgeFade = 1.0 - smoothstep(0.68, 1.0, radial);
                float axialFade = smoothstep(0.02, 0.22, height01) *
                                  (1.0 - smoothstep(0.82, 1.0, height01));

                float3 p = input.positionWS * _NoiseScale;
                float turbulence = sin(p.x * 1.73 + _Time.y * _NoiseSpeed) *
                                   cos(p.z * 1.31 - _Time.y * _NoiseSpeed * 0.73);
                turbulence = saturate(0.68 + turbulence * 0.22);
                float atmosphereGate = saturate(0.34 + _DE_EnvironmentFog * 58.0);
                float cloudGate = lerp(1.0, 0.70, saturate(_DE_EnvironmentCloud));

                float alpha = _Density * edgeFade * axialFade *
                              turbulence * atmosphereGate * cloudGate *
                              saturate(_DE_EnvironmentDaylight * 1.15);
                return half4(_ShaftColor.rgb, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}