Shader "GeometricFlight/Contact Facet"
{
    Properties
    {
        _Intensity ("Luminance", Range(0, 8)) = 2.2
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
                float _Intensity;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv * 2.0f - 1.0f;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Clip the corners to make a small luminous shard, with a brighter flat centre.
                half2 p = abs(input.uv);
                half edge = max(max(p.x, p.y), (p.x + p.y) * 0.67h);
                half cover = saturate((1.0h - edge) / max(fwidth(edge), 0.015h));
                half facet = 0.6h + 0.4h * (1.0h - smoothstep(0.3h, 0.95h, edge));
                return half4(input.color.rgb * input.color.a * cover * facet * _Intensity, 0.0h);
            }
            ENDHLSL
        }
    }
}
