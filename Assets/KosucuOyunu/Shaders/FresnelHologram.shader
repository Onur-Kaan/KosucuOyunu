// Transparent hologram / energy field: alpha = Fresnel rim + moving scan lines.
// Blended over the scene (Blend SrcAlpha One = additive glow), no depth write.
Shader "KosucuOyunu/FresnelHologram"
{
    Properties
    {
        [HDR] _Color ("Colour", Color) = (0.2, 1.6, 2.4, 1)
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 2.5
        _BaseAlpha ("Base Alpha", Range(0, 1)) = 0.08
        _LineDensity ("Scan Lines per Metre", Range(1, 40)) = 8
        _LineSpeed ("Scan Line Speed", Range(-5, 5)) = 1.2
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _FresnelPower;
                half _BaseAlpha;
                half _LineDensity;
                half _LineSpeed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }

            half4 Frag(Varyings input, bool frontFace : SV_IsFrontFace) : SV_Target
            {
                float3 N = normalize(input.normalWS) * (frontFace ? 1 : -1);
                float3 V = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half fresnel = pow(1.0 - saturate(dot(N, V)), _FresnelPower);
                half scan = step(0.5, frac(input.positionWS.y * _LineDensity - _Time.y * _LineSpeed)) * 0.25;
                half alpha = saturate(_BaseAlpha + fresnel + scan);
                return half4(_Color.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
