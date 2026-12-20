Shader "DeadEarth/Field"
{
    Properties {
        _Grain("Surface color", 2D) = "white" {}
        _Packed("AO Roughness Metal", 2D) = "white" {}
        _SurfaceN("Detail slopes", 2D) = "gray" {}
    }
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
            #pragma multi_compile_local _ WEATHERED_SURFACE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float4 p : POSITION; half3 n : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varying { float4 p : SV_POSITION; half3 lit : COLOR; half fog : TEXCOORD0; float2 uv : TEXCOORD1; half rim : TEXCOORD2; };
            TEXTURE2D(_Grain);
            SAMPLER(sampler_Grain);
            TEXTURE2D(_SurfaceN);
            SAMPLER(sampler_SurfaceN);
            TEXTURE2D(_Packed);
            SAMPLER(sampler_Packed);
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
                o.rim=half(1.0)-saturate(dot(n,GetWorldSpaceNormalizeViewDir(TransformObjectToWorld(v.p.xyz))));
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.p.z);
                return o;
            }
            half4 frag(Varying i) : SV_Target
            {
                half3 detail = SAMPLE_TEXTURE2D(_Grain,sampler_Grain,i.uv).rgb;
                #if defined(WEATHERED_SURFACE)
                    half3 orm = SAMPLE_TEXTURE2D(_Packed,sampler_Packed,i.uv).rgb;
                    half2 slope = SAMPLE_TEXTURE2D(_SurfaceN,sampler_SurfaceN,i.uv).xy*2.0-1.0;
                    half rough = saturate(orm.g);
                    half spec = i.rim*i.rim*(1-rough)*(.045+.11*orm.b);
                    half3 rgb = i.lit * detail * (1.05 + .3*(slope.x-slope.y)) * orm.r + spec * half3(.69,.84,1.0);
                #else
                    half3 rgb = i.lit * (.59 + .65 * detail) + half3(.05,.075,.086)*i.rim*i.rim;
                #endif
                return half4(MixFog(rgb, i.fog), 1);
            }
            ENDHLSL
        }
    }
}