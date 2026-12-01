Shader "GeometricFlight/Player Light Jet Glazing"
{
    Properties
    {
        _BaseColor("Palette Panel",Color)=(.062745098,.160784314,.192156863,1)
        _EdgeColor("Palette construction Cyan",Color)=(.435294118,.764705882,.874509804,1)
        _Opacity("Face opacity",Range(0,1))=.45
        _BuildProgress("Build progress",Range(0,1))=1
        _ArrivalMap("Hull arrival data",2D)="white"{}
        _UseArrivalMap("Use hull arrival",Float)=1
        _RetireAt("Retire at reference seconds",Float)=4
        _FrontDuration("Front duration",Float)=.055
        _FrontStrength("Front emission",Float)=12
    }
    SubShader
    {
        Tags {"RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline"}
        Pass
        {
            Tags {"LightMode"="SRPDefaultUnlit"}
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_ArrivalMap);
            SAMPLER(sampler_ArrivalMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _EdgeColor;
                float _Opacity, _BuildProgress, _UseArrivalMap, _RetireAt, _FrontDuration, _FrontStrength;
            CBUFFER_END
            struct Attributes {float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; float2 reveal:TEXCOORD2;};
            struct Varyings {float4 positionCS:SV_POSITION; float3 normalWS:TEXCOORD0; float3 positionWS:TEXCOORD1; float2 uv:TEXCOORD2; float2 reveal:TEXCOORD3; float fog:TEXCOORD4;};
            Varyings Vert(Attributes a)
            {
                Varyings o;
                VertexPositionInputs p=GetVertexPositionInputs(a.positionOS.xyz);
                o.positionCS=p.positionCS;
                o.positionWS=p.positionWS;
                o.normalWS=TransformObjectToWorldNormal(a.normalOS);
                o.uv=a.uv;
                o.reveal=a.reveal;
                o.fog=ComputeFogFactor(p.positionCS.z);
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float t=saturate(_BuildProgress)*3.0;
                float arrival=_UseArrivalMap>.5 ? SAMPLE_TEXTURE2D(_ArrivalMap,sampler_ArrivalMap,i.uv).r : i.reveal.x;
                float age=t-arrival*3.0;
                clip(min(min(t,age),_RetireAt-t)-.000001);
                if (age<_FrontDuration)
                    return half4(MixFog(_EdgeColor.rgb*_FrontStrength,i.fog),1);
                half3 normal=normalize(i.normalWS);
                half3 viewDir=GetWorldSpaceNormalizeViewDir(i.positionWS);
                half fresnel=pow(1-saturate(dot(viewDir,normal)),4);
                half3 base=lerp(_BaseColor.rgb,_EdgeColor.rgb,.20*fresnel);
                return half4(MixFog(base,i.fog),lerp(_Opacity,.86,fresnel));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
