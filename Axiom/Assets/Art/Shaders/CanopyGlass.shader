Shader "GeometricFlight/Canopy Glass"
{
    Properties
    {
        _Tint ("Glass tint", Color) = (0.14,0.23,0.28,1)
        _Gasket ("Glazing bars", Color) = (0.27,0.39,0.43,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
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
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint, _Gasket;
            CBUFFER_END

            half4 Frag(Varyings i) : SV_Target
            {
                float2 pitch = max(fwidth(i.uv), 0.0001);
                float2 distanceToBar = abs(frac(i.uv + 0.5) - 0.5);
                float2 width = float2(0.010, 0.008);
                float2 lines = saturate((width + pitch * 0.5 - distanceToBar) / pitch);
                half bar = max(lines.x,lines.y);
                float3 normal = normalize(cross(ddy(i.positionWS), ddx(i.positionWS)));
                float grazing = 1.0 - abs(dot(normal,normalize(_WorldSpaceCameraPos - i.positionWS)));
                half alpha = 0.065 + 0.13 * grazing * grazing;
                return half4(lerp(_Tint.rgb,_Gasket.rgb,bar),lerp(alpha,0.68h,bar));
            }
            ENDHLSL
        }
    }
}
