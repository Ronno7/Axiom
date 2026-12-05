Shader "GeometricFlight/Court Light"
{
    Properties
    {
        [HDR] _BaseColor ("Light colour", Color) = (0.6, 1.04, 1.19, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "EmpWave.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            float _ArenaReveal;
            float _ArenaBeat;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 reveal : TEXCOORD0;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half luminance : TEXCOORD0;
                half fog : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                half arrival = smoothstep(input.reveal.x, input.reveal.x + 0.13, _ArenaReveal);
                output.luminance = lerp(0.36h, 1.05h, arrival) + 0.52h * saturate(_ArenaBeat);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half3 light = _BaseColor.rgb * input.luminance + EmpSurface(input.positionWS, 1.0);
                return half4(MixFog(light, input.fog), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
