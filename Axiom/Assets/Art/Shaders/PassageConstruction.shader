Shader "GeometricFlight/Passage Construction"
{
    // Enclosed passage geometry that builds itself as _BuildFront (world Z) advances.
    // Surfaces (_Path 0) appear behind the front with a glowing seam at it.
    // Lines (_Path 1) draw along their own path: uv.x is 0..1 along the line and uv.y is the
    // world Z where the line starts drawing, so a rib's legs rise and meet over _DrawLength metres
    // of front travel. Longitudinal lines use uv.x 0 and race ahead with the front.
    // Surfaces can carry a near layer: fine dashes in rows along the walls and roof, fading out with distance, so they
    // stream past at the edges of the view while the centre (far down the passage) stays clean.
    Properties
    {
        [HDR] _BaseColor("Built", Color) = (0.00367650732, 0.00699541019, 0.013702083, 1)
        [HDR] _EdgeColor("Construction front", Color) = (0.397402088, 1.36431115, 1.84477602, 1)
        _BuildFront("World Z front", Float) = -10000
        _DrawLength("Draw length (m)", Float) = 18
        _Path("Reveal along path (0 surface, 1 line)", Float) = 0
        _RunningEdge("Edge light travel", Range(0,1)) = 0
        [HDR] _NearColor("Near dashes (black: none)", Color) = (0, 0, 0, 1)
        _NearDash("Near dashes: length, gap, row spacing, width (m)", Vector) = (2, 4, 3, 0.06)
        _NearFade("Near dashes: full within, gone beyond (m)", Vector) = (35, 90, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float2 uv : TEXCOORD1; float fog : TEXCOORD2; };
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _EdgeColor, _NearColor;
                float4 _NearDash, _NearFade;
                float _BuildFront, _DrawLength, _Path, _RunningEdge;
            CBUFFER_END
            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = i.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            // Rows run along Z across the face (its own direction across the passage, from its slope), each row a
            // run of dashes, alternate rows offset by half a period. Faces across the passage (headers) carry none.
            half NearDashes(float3 p)
            {
                float3 n = cross(ddy(p), ddx(p));
                float area = length(n);
                if (area <= 0) return 0;
                float3 across = cross(n / area, float3(0, 0, 1));
                float size = length(across);
                if (size < 0.5) return 0;
                float u = dot(p, across / size);
                float rowIndex = floor(u / _NearDash.z + 0.5);
                float offRow = abs(u - rowIndex * _NearDash.z);
                float aaU = max(fwidth(u), 1e-4);
                float row = 1 - smoothstep(_NearDash.w * 0.5, _NearDash.w * 0.5 + aaU, offRow);
                float period = _NearDash.x + _NearDash.y;
                float along = frac(p.z / period + 0.5 * fmod(abs(rowIndex), 2)) * period;
                float aaZ = max(fwidth(p.z), 1e-4);
                float dash = smoothstep(0, aaZ, along) * (1 - smoothstep(_NearDash.x, _NearDash.x + aaZ, along));
                float fade = 1 - smoothstep(_NearFade.x, _NearFade.y, distance(p, _WorldSpaceCameraPos));
                return row * dash * fade;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half edge;
                half near = 0;
                half trim = 1;
                if (_Path > 0.5)
                {
                    float progress = saturate((_BuildFront - i.uv.y) / max(_DrawLength, 0.001));
                    clip(progress - i.uv.x - 0.0001);
                    // The drawing tip glows; a finished line is quiet.
                    edge = (1 - smoothstep(0, 0.08, progress - i.uv.x)) * step(progress, 0.999);
                    if (_RunningEdge > 0)
                    {
                        // Finished seams carry a short head and a longer tail. The floor carries the brighter pass.
                        float trail = frac((_Time.y * 52 - i.positionWS.z) / 144
                            + 0.5 * step(0, i.positionWS.x)) * 144;
                        half packet = smoothstep(0, 1.8, trail) * (1 - smoothstep(2, 24, trail));
                        half strength = _RunningEdge * (i.positionWS.y < 1 ? 1.0h : 0.38h)
                            * smoothstep(4, 16, _BuildFront - i.positionWS.z);
                        trim += strength * (1.25h * packet - 0.28h);
                        edge = max(edge, strength * packet * 0.72h);
                    }
                }
                else
                {
                    float built = _BuildFront - i.positionWS.z;
                    clip(built);
                    edge = 1 - smoothstep(0, 2.5, built);
                    if (any(_NearColor.rgb > 0)) near = NearDashes(i.positionWS);
                }
                return half4(MixFog(_BaseColor.rgb * trim + _EdgeColor.rgb * edge + _NearColor.rgb * near, i.fog), 1);
            }
            ENDHLSL
        }
    }
}
