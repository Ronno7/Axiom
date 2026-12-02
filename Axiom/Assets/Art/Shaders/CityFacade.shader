Shader "GeometricFlight/City Facade"
{
    Properties
    {
        _Stone ("Slab face", Color) = (0.12,0.19,0.22,1)
        [HDR] _Windows ("Facade lights", Color) = (0.43,0.69,0.75,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite On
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
                half4 _Stone, _Windows;
            CBUFFER_END
            half4 Frag(Varyings i) : SV_Target
            {
                half tone = i.uv.x;
                half light = saturate((tone - 0.73h) * 3.7h);
                half3 face = _Stone.rgb * (tone * 1.4h + 0.11h);
                float distanceKm = length(i.positionWS - _WorldSpaceCameraPos) * 0.001;
                half air = saturate((distanceKm - 1.0) * 0.066);
                half uplight = lerp(1.15h,0.52h,saturate(i.positionWS.y / 3500.0));
                half3 color = lerp(face,_Windows.rgb * uplight,light);
                return half4(lerp(color,half3(0.025h,0.046h,0.058h),air),1);
            }
            ENDHLSL
        }
    }
}
