Shader "GeometricFlight/EMP Refraction"
{
    Properties { _Progress ("Expansion", Range(0, 1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-100" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Progress;
            CBUFFER_END
            struct Attributes { float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 originAndRadius : TEXCOORD0;
                float2 dischargeCentre : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.originAndRadius.xyz = TransformObjectToWorld(float3(0, 0, 0));
                output.originAndRadius.w = length(mul((float3x3)unity_ObjectToWorld, float3(1, 0, 0)));
                float4 discharge = ComputeScreenPos(TransformWorldToHClip(output.originAndRadius.xyz));
                output.dischargeCentre = saturate(discharge.xy / max(discharge.w, 0.001));
                // The floor camera has a reflected view matrix and requests neither colour nor depth copies.
                float handedness = dot(cross(UNITY_MATRIX_V[0].xyz, UNITY_MATRIX_V[1].xyz), UNITY_MATRIX_V[2].xyz);
                output.positionCS = handedness > 0 ? float4(2, 2, 0.5, 1) : float4(input.uv * 2.0 - 1.0, 0.5, 1);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS.xy);
                float depth = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    depth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, depth);
                #endif
                float3 world = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                float3 fromOrigin = world - input.originAndRadius.xyz;
                float offsetMetres = length(fromOrigin) - input.originAndRadius.w;
                float band = 1.0 - smoothstep(1.5, 9.0, abs(offsetMetres));
                float flash = 1.0 - smoothstep(0.014, 0.093, _Progress);
                float opacity = max(flash, band * (1.0 - smoothstep(0.77, 1.0, _Progress)));
                clip(opacity - 0.002);

                float2 pixel = rcp(_ScaledScreenParams.xy);
                float2 slope = float2(ddx(offsetMetres), ddy(offsetMetres));
                float2 direction = slope * rsqrt(max(dot(slope, slope), 1e-8));
                float displacement = sin(clamp(offsetMetres / 9.0, -1.0, 1.0) * PI) * 12.0 * band;
                half3 colour = SampleSceneColor(saturate(uv + direction * pixel * displacement));
                float radial = length((uv - input.dischargeCentre) * float2(_ScaledScreenParams.x / _ScaledScreenParams.y, 1));
                colour += half3(0.72, 0.94, 1.0) * flash * (0.28 + 3.45 * exp2(-7.0 * radial));
                return half4(colour, opacity);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
