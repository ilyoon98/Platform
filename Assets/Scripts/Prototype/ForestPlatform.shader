Shader "ForestCourier/Side View Platform"
{
    Properties
    {
        _MainTex("KayKit palette",2D)="white" {}
        _Tint("Forest tint",Color)=(0.78,0.84,0.69,1)
        _Saturation("Palette saturation",Range(0,1))=0.45
    }
    SubShader
    {
        // Share the sprite queue and sorting order. Mesh depth must not hide the courier or projectiles.
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Tint;
                half _Saturation;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; float3 normalWS:TEXCOORD0; float2 uv:TEXCOORD1; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS=TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS=TransformObjectToWorldNormal(input.normalOS);
                output.uv=TRANSFORM_TEX(input.uv,_MainTex);
                return output;
            }
            half4 Frag(Varyings input):SV_Target
            {
                half3 source=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,input.uv).rgb;
                half grey=dot(source,half3(.2126,.7152,.0722));
                half3 color=lerp(grey.xxx,source,_Saturation)*_Tint.rgb;
                half light=saturate(dot(normalize(input.normalWS),normalize(float3(-.35,.8,-.65))));
                // Fixed soft moonlight keeps 3D faces legible alongside the unlit 2D forest.
                return half4(color*(.55h+.45h*light),_Tint.a);
            }
            ENDHLSL
        }
    }
}
