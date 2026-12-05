Shader "GeometricFlight/EMP Crest"
{
    Properties
    {
        _Progress ("Expansion", Range(0, 1)) = 0.3
        _Intensity ("Peak luminance", Range(0, 8)) = 2.8
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Progress;
                float _Intensity;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 light : COLOR;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 light : COLOR0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.light = input.light.rgb;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // A short white discharge settles into a readable cyan crest as the radius grows.
                half flash = 1.0h - smoothstep(0.015h, 0.105h, _Progress);
                half tail = 1.0h - smoothstep(0.67h, 1.0h, _Progress);
                half3 light = lerp(input.light, input.light * 0.45h + input.light.bbb * 0.55h, flash);
                return half4(light * _Intensity * (0.52h + flash) * tail, 0.0h);
            }
            ENDHLSL
        }
    }
}
