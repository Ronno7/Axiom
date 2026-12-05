Shader "GeometricFlight/Court Light"
{
    Properties
    {
        [HDR] _BaseColor ("Light colour", Color) = (0.6, 1.04, 1.19, 1)
        _RimTravel ("Rim light travel", Range(0, 1)) = 0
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
                half _RimTravel;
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
                half2 sweep : TEXCOORD3;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                half arrival = smoothstep(input.reveal.x, input.reveal.x + 0.13, _ArenaReveal);
                output.luminance = lerp(0.36h, 1.05h, arrival) + 0.52h * saturate(_ArenaBeat);
                // The inset UV already records bearing from the entrance on both halves of the court.
                bool halo = output.positionWS.y >= 450;
                half bearing = halo ? (input.reveal.x - 0.32h) / 0.53h : (input.reveal.x - 0.05h) / 0.74h;
                output.sweep.x = frac(_Time.y / 16.0) * 1.65h - bearing;
                output.sweep.y = _RimTravel * smoothstep(190, 300, output.positionWS.y)
                    * smoothstep(0.90h, 1.0h, _ArenaReveal) * (1 - saturate(_ArenaBeat)) * (halo ? 1 : 0.6h);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half head = smoothstep(0, 0.025h, input.sweep.x) * (1 - smoothstep(0.035h, 0.24h, input.sweep.x));
                half3 running = input.sweep.y * (head * half3(1.8h, 1.35h, 1.12h) - 0.15h * _BaseColor.rgb);
                half3 light = _BaseColor.rgb * input.luminance + running + EmpSurface(input.positionWS, 1.0);
                return half4(MixFog(light, input.fog), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
