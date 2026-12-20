Shader "DeadEarth/Weather"
{
    Properties { _MainTex("Particle",2D)="white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float4 p:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Varying { float4 p:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            Varying vert(Input v)
            {
                Varying o;
                o.p=TransformObjectToHClip(v.p.xyz); o.color=v.color; o.uv=v.uv;
                return o;
            }
            half4 frag(Varying i):SV_Target
            {
                half2 d=i.uv*2-1;
                half a=saturate(1-dot(d,d));
                return i.color * SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv)*half4(1,1,1,a*a);
            }
            ENDHLSL
        }
    }
}