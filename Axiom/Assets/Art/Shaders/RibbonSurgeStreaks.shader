Shader "GeometricFlight/Ribbon Surge Streaks"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend One One
            ColorMask RGB

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _Surge;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 stroke : TEXCOORD0;
                float2 motion : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 stroke : TEXCOORD0;
                half brightness : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.stroke = input.stroke;
                output.brightness = 0;
                output.positionCS = float4(2, 2, 0, 1);
                float strength = saturate(_Surge);
                if (strength <= 0.06)
                    return output;

                float variation = input.motion.y;
                float phase = frac(_Time.y * (0.85 + 0.39 * variation) + input.motion.x);
                float travel = 39 - 59 * phase;
                float lengthMetres = (6.8 + 9 * variation) * lerp(0.36, 1, strength);
                input.positionOS.z = travel + (input.stroke.y - 0.4) * lengthMetres;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                float life = smoothstep(0, 0.15, phase) * (1 - smoothstep(0.85, 1, phase));
                output.brightness = life * smoothstep(0.06 + 0.20 * variation, 0.50 + 0.22 * variation, strength);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float along = saturate(input.stroke.y);
                float width = smoothstep(0, 0.11, along) * (1 - smoothstep(0.24, 1, along));
                float across = abs(2 * input.stroke.x - 1);
                float feather = max(0.03, fwidth(input.stroke.x));
                half coverage = saturate((width - across) / feather + 0.5);
                half3 colour = lerp(half3(1.65h, 2.1h, 2.3h), half3(0.08h, 0.46h, 0.76h), smoothstep(0.10, 0.80, along));
                return half4(colour * coverage * (1 - 0.78h * along) * input.brightness, 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
