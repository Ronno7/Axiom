// A solid swept glass wall. UV0 holds laid metres, seam depth and face type.
// UV1 holds section age and remaining life. Only the light inside the rigid frame moves.
Shader "GeometricFlight/Light Ribbon"
{
    Properties
    {
        [HDR] _Color ("Light", Color) = (0.158960835, 0.545724461, 0.737910409, 1)
        [HDR] _HotColor ("Hot edge", Color) = (0.79129794, 1, 1, 1)
        _Tint ("Glass tint", Color) = (0.901960784, 1, 1, 1)
        _Height ("Height, metres", Float) = 6
        _Refraction ("Refraction", Range(0, 0.2)) = 0.05
        _Dispersion ("Colour split", Range(0, 0.6)) = 0.25
        _Thickness ("Thickness, metres", Float) = 0.12
        _Cell ("Derez cell, metres", Float) = 0.5
        [HideInInspector] _Flash ("Strike: point, time", Vector) = (0, 0, 0, -10)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float3 uv : TEXCOORD0;
                float2 life : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 uv : TEXCOORD2;
                float2 life : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _HotColor;
                half4 _Tint;
                float _Height;
                float _Thickness;
                float _Refraction;
                float _Dispersion;
                float _Cell;
                float4 _Flash;
            CBUFFER_END

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 s = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), s.x),
                            lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), s.x), s.y);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                output.life = input.life;
                return output;
            }

            // Thin folds in two layers of the liquid. Relative flow and optical depth separate them when banking.
            float Current(float2 uv, float t, float seed)
            {
                float warp = Noise(float2(uv.x * 0.24 + t, uv.y * 1.4 + seed));
                float field = uv.y * 0.60 + warp * 0.40;
                float aa = max(fwidth(field), 0.003);
                float a = 1.0 - smoothstep(0.008, 0.022 + aa, abs(field - 0.34));
                float b = 1.0 - smoothstep(0.004, 0.015 + aa, abs(field - 0.51));
                float c = 1.0 - smoothstep(0.005, 0.014 + aa, abs(field - 0.70));
                return (a * 0.72 + b * 0.48 + c * 0.60) * (0.55 + 0.45 * warp);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv.xy;
                float depth = saturate(uv.y), role = input.uv.z, life = input.life.y;
                float cell = Hash(floor(float2(uv.x, depth * _Height) / _Cell));
                clip(life - cell * 0.98 - 0.01);
                float fade = smoothstep(0.0, 0.2, life);
                float dying = (1.0 - saturate((life - cell) / 0.12)) * step(life, 0.999);

                float3 n = normalize(input.normalWS);
                float3 toCamera = _WorldSpaceCameraPos - input.positionWS;
                float distance = max(length(toCamera), 0.001);
                float3 v = toCamera / distance;
                float facing = saturate(dot(n, v));
                float fresnel = 0.04 + 0.96 * pow(1.0 - facing, 5.0);
                float t = _Time.y;
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);

                // Trace the eye a short distance into the wall. Express that physical offset in the
                // interpolated stroke UVs, so the two currents separate by parallax on both faces.
                float3 dx = ddx(input.positionWS), dy = ddy(input.positionWS);
                float3 area = cross(dx, dy);
                float3 inward = -(v - n * facing) * (_Thickness * 0.55 / max(facing, 0.30));
                float2 offset = (ddx(uv) * dot(inward, cross(dy, area)) +
                                 ddy(uv) * dot(inward, cross(area, dx))) / max(dot(area, area), 1e-12);
                float nearLight = Current(uv, t * 0.31, 0.7);
                float farLight = Current(uv + offset, t * 0.18 + 6.8, 4.9);

                // A shallow physical refraction leaves the court legible through the darker glass.
                float3 viewNormal = TransformWorldToViewDir(n);
                float2 bend = viewNormal.xy * (_Refraction * _Thickness / max(distance, 1.0));
                bend *= 0.7 + 0.8 * nearLight;
                half3 behind;
                behind.r = SampleSceneColor(screenUV + bend * (1.0 + _Dispersion)).r;
                behind.g = SampleSceneColor(screenUV + bend).g;
                behind.b = SampleSceneColor(screenUV + bend * (1.0 - _Dispersion)).b;
                half3 glass = behind * lerp(1.0h, _Tint.rgb, 0.63h) * (0.93h - 0.22h * fresnel)
                              + _Color.rgb * (0.018 + nearLight * 0.32 + farLight * 0.16 + fresnel * 0.12);

                float edgeDistance = min(depth, 1.0 - depth);
                float width = clamp(fwidth(depth), 0.001, 0.028);
                float rail = 1.0 - smoothstep(0.045 - width, 0.045 + width, edgeDistance);
                float lip = 1.0 - smoothstep(0.010, 0.020 + width, edgeDistance);
                half3 solid = _Color.rgb * 0.28 + _HotColor.rgb * lip * (depth < 0.5 ? 0.78 : 0.54);
                half3 color = lerp(glass, solid, rail);
                if (role > 0.5)
                    color = role > 2.5 ? _Color.rgb * 0.46 : lerp(_Color.rgb, _HotColor.rgb, role < 1.5 ? 0.62 : 0.33);
                float3 h = normalize(normalize(float3(0.3, 1.0, 0.25)) + v);
                color += _HotColor.rgb * pow(saturate(dot(n, h)), 100.0) * 0.28;

                float sinceStrike = t - _Flash.w;
                if (sinceStrike >= 0.0 && sinceStrike < 1.2)
                {
                    float d = length(input.positionWS - _Flash.xyz);
                    float core = exp(-d * d * 0.25) * exp(-sinceStrike * 5.0);
                    float phase = (d - sinceStrike * 45.0) / 2.5;
                    float pulse = exp(-phase * phase) * (1.0 - sinceStrike / 1.2);
                    color += _HotColor.rgb * (core * 3.0 + pulse * 2.5);
                }
                color += _HotColor.rgb * dying;
                fade *= saturate((distance - 1.5) / 3.0);
                return half4(color * fade, fade);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
