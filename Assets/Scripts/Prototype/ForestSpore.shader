Shader "ForestCourier/Spore Art"
{
    Properties { _MainTex("Original frame sheet",2D)="white" {} _Tint("Tint",Color)=(1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST; half4 _Tint;
            CBUFFER_END
            struct A { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; };
            V Vert(A i) { V o;o.vertex=TransformObjectToHClip(i.vertex.xyz);o.uv=i.uv;return o; }
            half4 Frag(V i):SV_Target
            {
                half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                // Generated sheets contain near-transparent halos. Keep the opaque art only.
                clip(c.a-0.94h);
                return half4(c.rgb*_Tint.rgb,_Tint.a);
            }
            ENDHLSL
        }
    }
}
