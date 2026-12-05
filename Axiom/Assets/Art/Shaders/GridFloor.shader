// The arena floor: black glass with self-lit grid lines in world space (minor and major spacing). Line width is
// in screen pixels (fwidth), so lines stay crisp near and far without shimmering, and they fade out with
// distance from the camera so the far grid doesn't turn to moiré. Line colour is HDR, so lines feed bloom.
// Nothing offsets the lines: they are the world's grid, and motion across it comes from the camera.
// The glass reflects: FloorReflection renders the world mirrored in the floor plane into _FloorReflection, and the
// floor shows it by Schlick's Fresnel (faint looking straight down, a near mirror at grazing angles), softened a
// little and more up and down than across, like lacquer, under the lines. Without that pass the floor is matte.
Shader "GeometricFlight/Grid Floor"
{
    Properties
    {
        _BaseColor ("Floor", Color) = (0.0470588235, 0.0784313725, 0.121568627, 1)
        [HDR] _LineColor ("Lines", Color) = (0.286129503, 0.98230403, 1.32823874, 1)
        _MinorSpacing ("Minor spacing (m)", Float) = 10
        _MajorSpacing ("Major spacing (m)", Float) = 50
        _MinorWidth ("Minor width (px)", Float) = 1.2
        _MajorWidth ("Major width (px)", Float) = 2.2
        _MinorStrength ("Minor strength", Range(0, 1)) = 0.35
        _Fade ("Fade start, end (m)", Vector) = (60, 320, 0, 0)
        [Toggle] _UseFog ("Scene fog (an infinite ground fades into the haze)", Float) = 0
        _Reflection ("Reflection strength", Range(0, 1)) = 0.85
        _ReflectionF0 ("Reflectance looking straight down", Range(0, 1)) = 0.04
        _Gloss ("Gloss softening in texels: across, up and down", Vector) = (0.75, 2, 0, 0)
        [Toggle] _Below ("Lies below the ground (a floor seen through an opening)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "GridForward"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "EmpWave.hlsl"
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float fog : TEXCOORD1; };
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _LineColor;
                float _MinorSpacing;
                float _MajorSpacing;
                float _MinorWidth;
                float _MajorWidth;
                half _MinorStrength;
                float4 _Fade;
                half _UseFog;
                half _Reflection;
                half _ReflectionF0;
                float4 _Gloss;
                half _Below;
            CBUFFER_END

            // Set by FloorReflection, for the camera it mirrors; unset (0) everywhere else.
            TEXTURE2D(_FloorReflection);
            SAMPLER(sampler_FloorReflection);
            float4 _FloorReflectionTexel;
            half _FloorReflectionOn;
            // Set by GroundOpening: where the ground is cut away (x min, x max, z min, z max), and whether it is.
            float4 _GroundOpening;
            half _GroundOpeningOn;

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            // 1 on a line, falling to 0 over about a pixel at its edges.
            float Grid(float2 p, float spacing, float widthPx)
            {
                float2 c = p / max(spacing, 0.001);
                float2 d = abs(frac(c - 0.5) - 0.5) / max(fwidth(c), 1e-5);
                return 1.0 - saturate(min(d.x, d.y) - widthPx * 0.5 + 0.5);
            }

            half3 Mirror(float2 uv) { return SAMPLE_TEXTURE2D(_FloorReflection, sampler_FloorReflection, uv).rgb; }

            // The mirror image at this pixel (flipped back side to side), softened: seven bilinear taps, wider up and
            // down. The taps overlap (half the softening apart), so a thin line smears instead of splitting into copies.
            half3 Reflection(float4 positionCS)
            {
                float2 uv = GetNormalizedScreenSpaceUV(positionCS);
                uv.x = 1.0 - uv.x;
                float2 across = float2(_FloorReflectionTexel.x * _Gloss.x, 0.0);
                float2 down = float2(0.0, _FloorReflectionTexel.y * _Gloss.y);
                half3 c = Mirror(uv) * 0.26;
                c += (Mirror(uv + down * 0.5) + Mirror(uv - down * 0.5)) * 0.2;
                c += (Mirror(uv + down) + Mirror(uv - down)) * 0.1;
                c += (Mirror(uv + across) + Mirror(uv - across)) * 0.07;
                return c;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.positionWS.xz;
                // The ground is cut away over an opening, where a floor below shows through.
                if (_GroundOpeningOn > 0.5 && _Below < 0.5 && p.x > _GroundOpening.x && p.x < _GroundOpening.y
                    && p.y > _GroundOpening.z && p.y < _GroundOpening.w) discard;
                float major = Grid(p, _MajorSpacing, _MajorWidth);
                float minor = Grid(p, _MinorSpacing, _MinorWidth) * _MinorStrength;
                float distance = length(i.positionWS - _WorldSpaceCameraPos);
                float fade = 1.0 - smoothstep(_Fade.x, _Fade.y, distance);
                // Minor lines go first: they alias soonest.
                float minorFade = 1.0 - smoothstep(_Fade.x * 0.5, _Fade.y * 0.6, distance);
                float lines = max(major * fade, minor * minorFade);
                half3 color = _BaseColor.rgb + _LineColor.rgb * lines;
                if (_FloorReflectionOn > 0.5 && _Below < 0.5)
                {
                    float up = saturate(normalize(_WorldSpaceCameraPos - i.positionWS).y);
                    half fresnel = _ReflectionF0 + (1.0h - _ReflectionF0) * pow(1.0h - up, 5.0h);
                    color += Reflection(i.positionCS) * fresnel * _Reflection;
                }
                if (_EmpWaveStrength > 0.0)
                {
                    half conductors = max(Grid(p, _MajorSpacing, _MajorWidth + 2.2),
                        Grid(p, _MinorSpacing, _MinorWidth + 1.4) * 0.75);
                    color += EmpSurface(i.positionWS, conductors);
                }
                if (_UseFog > 0.5) color = MixFog(color, i.fog);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
