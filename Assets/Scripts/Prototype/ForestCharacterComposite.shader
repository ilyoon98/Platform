Shader "ForestCourier/Character Composite"
{
    Properties { _MainTex("Assembled character",2D)="black" {} _Width("Outline UV width",Float)=0.003 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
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
            float _Width;
            CBUFFER_END
            struct A {float4 vertex:POSITION;float2 uv:TEXCOORD0;};
            struct V {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;};
            V Vert(A i){V o;o.vertex=TransformObjectToHClip(i.vertex.xyz);o.uv=i.uv;return o;}
            half4 Frag(V i):SV_Target
            {
                half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                if(c.a>.5)return c;
                float a=0;
                [unroll]for(int n=0;n<16;n++)
                {float angle=n*6.2831853/16;float2 offset=float2(cos(angle),sin(angle))*_Width;a=max(a,SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv+offset).a);}
                return half4(0.006995,0.009134,0.012286,a);
            }
            ENDHLSL
        }
    }
}
