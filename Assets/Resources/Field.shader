Shader "DeadEarth/Field"
{
    Properties { _Grain("Detail", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float4 p : POSITION; half3 n : NORMAL; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varying { float4 p : SV_POSITION; half3 lit : COLOR; half fog : TEXCOORD0; float2 uv : TEXCOORD1; };
            TEXTURE2D(_Grain);
            SAMPLER(sampler_Grain);
            Varying vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varying o;
                o.p = TransformObjectToHClip(v.p.xyz);
                half3 n = TransformObjectToWorldNormal(v.n);
                half rim = saturate(dot(n, half3(-0.62,0.68,0.39)));
                o.lit = v.color.rgb * (half3(.38,.48,.55) + rim * half3(1.8,1.55,1.2) + .18*n.y);
                #ifdef UNITY_COLORSPACE_GAMMA
                o.lit = sqrt(max(o.lit, 0.0));
                #endif
                o.uv = v.p.xz + float2(.41,.38)*v.p.y;
                o.fog = ComputeFogFactor(o.p.z);
                return o;
            }
            half4 frag(Varying i) : SV_Target
            {
                half3 rgb = i.lit * (.65 + .55 * SAMPLE_TEXTURE2D(_Grain, sampler_Grain, i.uv).rgb);
                return half4(MixFog(rgb, i.fog), 1);
            }
            ENDHLSL
        }

        // Reuse URP Lit's depth/shadow passes so the custom vertex-colour surface
        // participates in shadow maps, depth prepasses and depth-normal effects.
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }

    Fallback "Universal Render Pipeline/Lit"
}