Shader "ForestCourier/Pixel Spore Mist"
{
    Properties { _MainTex("Original sheet",2D)="white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            // uv0 is local 0..1; uv1 stores each frame's source origin, uv2 its extent.
            struct A { float4 vertex:POSITION; float2 uv:TEXCOORD0; float2 origin:TEXCOORD1; float2 extent:TEXCOORD2; };
            struct V { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float2 origin:TEXCOORD1; float2 extent:TEXCOORD2; };
            V Vert(A i){V o;o.vertex=TransformObjectToHClip(i.vertex.xyz);o.uv=i.uv;o.origin=i.origin;o.extent=i.extent;return o;}
            half4 Frag(V i):SV_Target
            {
                // Fixed 64x64 canvas. The cloud occupies the central 64x36 band;
                // this is fixed sampling of the source, never animated UV noise or scaling.
                float2 pixel=min(63,floor(saturate(i.uv)*64));
                clip(pixel.y-14);clip(49-pixel.y);
                float2 uv=(float2(pixel.x,pixel.y-14)+.5)/float2(64,36);
                half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.origin+uv*i.extent);
                clip(c.a-.94h);return half4(c.rgb,1);
            }
            ENDHLSL
        }
    }
}
