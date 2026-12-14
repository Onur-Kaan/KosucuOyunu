// Stylised lava river:
//  - vertex shader displaces the surface with travelling sine waves (GPU vertex displacement);
//  - two layers of a procedural noise texture scroll at different speeds (animated UVs);
//  - the noise drives an emissive colour ramp, bright enough for the bloom post effect.
Shader "KosucuOyunu/LavaFlow"
{
    Properties
    {
        _NoiseMap ("Noise (procedural)", 2D) = "gray" {}
        [HDR] _HotColor ("Hot Colour", Color) = (3.5, 1.1, 0.15, 1)
        _CoolColor ("Crust Colour", Color) = (0.12, 0.02, 0.01, 1)
        _ScrollA ("Scroll Speed Layer A (uv/s)", Vector) = (0.02, 0.35, 0, 0)
        _ScrollB ("Scroll Speed Layer B (uv/s)", Vector) = (-0.03, 0.22, 0, 0)
        _WaveHeight ("Wave Height", Range(0, 0.5)) = 0.12
        _WaveLength ("Wave Length (m)", Range(1, 20)) = 6
        _WaveSpeed ("Wave Speed", Range(0, 5)) = 1.5
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_NoiseMap); SAMPLER(sampler_NoiseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _NoiseMap_ST;
                half4 _HotColor;
                half4 _CoolColor;
                float4 _ScrollA;
                float4 _ScrollB;
                float _WaveHeight;
                float _WaveLength;
                float _WaveSpeed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half fogFactor : TEXCOORD1; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                // Two crossing sine waves in world space, moved along the surface normal (up).
                float k = 6.2831853 / _WaveLength;
                float t = _Time.y * _WaveSpeed;
                float wave = sin(positionWS.x * k + t) + sin(positionWS.z * k * 0.7 - t * 1.3);
                positionWS += TransformObjectToWorldNormal(input.normalOS) * wave * 0.5 * _WaveHeight;

                o.positionCS = TransformWorldToHClip(positionWS);
                o.uv = TRANSFORM_TEX(input.uv, _NoiseMap);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Animated UVs: offset = speed * time, the texture wraps (Repeat) so it flows forever.
                half a = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, input.uv + _ScrollA.xy * _Time.y).r;
                half b = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, input.uv * 1.7 + _ScrollB.xy * _Time.y).r;
                half heat = saturate(a * b * 2.2);
                heat = smoothstep(0.25, 0.85, heat);
                half3 color = lerp(_CoolColor.rgb, _HotColor.rgb, heat);
                color = MixFog(color, input.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
