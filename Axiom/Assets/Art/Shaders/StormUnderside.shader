Shader "GeometricFlight/Stadium Storm Underside"
{
    Properties
    {
        [NoScaleOffset] _Banks ("Cloud banks", 2D) = "gray" {}
        _Shadow ("Cloud core", Color) = (0.12,0.16,0.20,1)
        _Underlight ("Light from the streets", Color) = (0.32,0.44,0.49,1)
        [HDR] _FlashColor ("Lightning colour", Color) = (0.68,0.85,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float2 uv : TEXCOORD1; };
            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = input.uv;
                return o;
            }
            TEXTURE2D(_Banks);
            SAMPLER(sampler_Banks);
            // The arena storm sets this global for every surface from the same strike.
            float _StormFlash;
            CBUFFER_START(UnityPerMaterial)
                half4 _Shadow, _Underlight, _FlashColor;
            CBUFFER_END
            half4 Frag(Varyings i) : SV_Target
            {
                // One packed sample for density, relief on the underside and broad pools of city light.
                half3 bank = SAMPLE_TEXTURE2D(_Banks,sampler_Banks,i.uv * 4.7).rgb;
                half opacity = lerp(0.22h,0.99h,smoothstep(0.19h,0.66h,bank.r));
                // Let the distant deck dissolve into the existing sky before the arena or mirror far plane.
                float depth = -TransformWorldToView(i.positionWS).z;
                opacity *= 1.0 - smoothstep(0.66 * _ProjectionParams.z,0.96 * _ProjectionParams.z,depth);
                half relief = saturate(bank.g * (0.42h + bank.b) + 0.20h * (1.0h - bank.r));
                half3 color = lerp(_Shadow.rgb,_Underlight.rgb,relief);
                color += _FlashColor.rgb * saturate(_StormFlash) * (0.18h + 0.82h * bank.g) * (0.3h + bank.b);
                return half4(color,opacity);
            }
            ENDHLSL
        }
    }
}
