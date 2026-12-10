Shader "ForestCourier/Pixelcore Figure"
{
    Properties { _Tint("Hit tint",Color)=(1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            struct A {float4 vertex:POSITION;half4 color:COLOR;};
            struct V {float4 vertex:SV_POSITION;half4 color:COLOR;};
            V Vert(A i){V o;o.vertex=TransformObjectToHClip(i.vertex.xyz);o.color=i.color;return o;}
            half4 Frag(V i):SV_Target{return half4(i.color.rgb*_Tint.rgb,1);}
            ENDHLSL
        }
    }
}
