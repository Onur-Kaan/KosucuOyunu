// Our own lighting model for URP, written in HLSL:
//   diffuse  = Lambert            : max(0, N.L)
//   specular = Blinn-Phong        : max(0, N.H)^shininess, with H = normalize(L + V)
//   rim      = Fresnel (Schlick-like) : (1 - N.V)^power
//   ambient  = spherical harmonics from light probes
// N comes from a tangent-space normal map. The global _KO_ShadingMode switches between
// per-pixel (0), Gouraud / per-vertex (1) and flat / per-face (2) shading for comparison.
Shader "KosucuOyunu/BlinnPhong"
{
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        [Toggle] _UseVertexColor ("Multiply by vertex colour", Float) = 0
        [Normal] _NormalMap ("Normal Map", 2D) = "bump" {}
        _NormalStrength ("Normal Strength", Range(0, 2)) = 1
        _SpecColor ("Specular Colour", Color) = (1,1,1,1)
        _Shininess ("Shininess (Blinn-Phong exponent)", Range(2, 256)) = 48
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,0)
        [HDR] _RimColor ("Fresnel Rim Colour", Color) = (0,0,0,0)
        _RimPower ("Fresnel Rim Power", Range(0.5, 8)) = 3
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _UseVertexColor;
            float4 _NormalMap_ST;
            half _NormalStrength;
            half4 _SpecColor;
            half _Shininess;
            half4 _EmissionColor;
            half4 _RimColor;
            half _RimPower;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);   SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
            float _KO_ShadingMode; // global: 0 per-pixel, 1 Gouraud, 2 flat

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
                half4 color       : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS   : SV_POSITION;
                float2 uv           : TEXCOORD0;
                float3 positionWS   : TEXCOORD1;
                float3 normalWS     : TEXCOORD2;
                float4 tangentWS    : TEXCOORD3;   // w = bitangent sign
                half3 gouraudMain   : TEXCOORD4;   // main light, evaluated per vertex (shadow applied later)
                half3 gouraudOther  : TEXCOORD5;   // ambient + additional lights, per vertex
                half4 color         : COLOR;
                half fogFactor      : TEXCOORD6;
            };

            // Lambert diffuse + Blinn-Phong specular for one light. Returns colour without albedo on specular.
            void BlinnPhong(float3 N, float3 V, float3 L, half3 lightColor, half attenuation, half3 albedo,
                            inout half3 diffuse, inout half3 specular)
            {
                float3 H = normalize(L + V);                         // half vector
                half NdotL = saturate(dot(N, L));                    // Lambert cosine term
                half NdotH = saturate(dot(N, H));
                half3 radiance = lightColor * attenuation;
                diffuse  += albedo * radiance * NdotL;
                // Multiply by NdotL so the highlight never shows on the unlit side.
                specular += _SpecColor.rgb * radiance * pow(NdotH, _Shininess) * (NdotL > 0 ? 1 : 0);
            }

            half3 ShadeAllLights(float3 positionWS, float3 N, float3 V, half3 albedo, half mainShadow, bool includeAmbient)
            {
                half3 diffuse = 0, specular = 0;
                Light mainLight = GetMainLight();
                BlinnPhong(N, V, mainLight.direction, mainLight.color, mainLight.distanceAttenuation * mainShadow,
                           albedo, diffuse, specular);

                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                uint count = GetAdditionalLightsCount();
                for (uint i = 0u; i < count; ++i)
                {
                    Light light = GetAdditionalLight(i, positionWS, half4(1, 1, 1, 1));
                    BlinnPhong(N, V, light.direction, light.color,
                               light.distanceAttenuation * light.shadowAttenuation, albedo, diffuse, specular);
                }
                #endif

                half3 ambient = includeAmbient ? SampleSH(N) * albedo : 0;
                return ambient + diffuse + specular;
            }

            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);   // M, then V*P
                VertexNormalInputs nrm = GetVertexNormalInputs(input.normalOS, input.tangentOS);

                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = nrm.normalWS;
                o.tangentWS = float4(nrm.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.color = lerp(half4(1, 1, 1, 1), input.color, _UseVertexColor);
                o.fogFactor = ComputeFogFactor(pos.positionCS.z);

                // Gouraud: light the vertex here, the rasteriser interpolates the colour.
                o.gouraudMain = 0;
                o.gouraudOther = 0;
                if (_KO_ShadingMode > 0.5 && _KO_ShadingMode < 1.5)
                {
                    float3 N = normalize(nrm.normalWS);
                    float3 V = GetWorldSpaceNormalizeViewDir(pos.positionWS);
                    Light mainLight = GetMainLight();
                    half3 d = 0, s = 0;
                    BlinnPhong(N, V, mainLight.direction, mainLight.color, 1, half3(1, 1, 1), d, s);
                    o.gouraudMain = d + s;
                    o.gouraudOther = SampleSH(N);
                }
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 texel = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 albedo = texel.rgb * _BaseColor.rgb * input.color.rgb;
                float3 V = GetWorldSpaceNormalizeViewDir(input.positionWS);

                // Main light shadow, looked up in the shadow map with the fragment's world position.
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                half mainShadow = MainLightRealtimeShadow(shadowCoord);

                half3 color;
                float3 N;
                if (_KO_ShadingMode > 1.5)
                {
                    // Flat: one normal per triangle, rebuilt from screen-space derivatives of the position.
                    N = normalize(cross(ddy(input.positionWS), ddx(input.positionWS)));
                    N *= dot(N, V) < 0 ? -1 : 1;   // the ddy sign differs between DirectX and OpenGL/WebGL
                    color = ShadeAllLights(input.positionWS, N, V, albedo, mainShadow, true);
                }
                else if (_KO_ShadingMode > 0.5)
                {
                    // Gouraud: use the interpolated per-vertex lighting (no normal map).
                    N = normalize(input.normalWS);
                    color = albedo * (input.gouraudMain * mainShadow + input.gouraudOther);
                }
                else
                {
                    // Per-pixel: normal map in tangent space -> world space with the TBN matrix.
                    half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.uv), _NormalStrength);
                    float3 bitangent = input.tangentWS.w * cross(input.normalWS, input.tangentWS.xyz);
                    float3x3 tbn = float3x3(input.tangentWS.xyz, bitangent, input.normalWS);
                    N = normalize(TransformTangentToWorld(normalTS, tbn));
                    color = ShadeAllLights(input.positionWS, N, V, albedo, mainShadow, true);
                }

                // Fresnel rim: strongest where the surface is seen edge-on (N.V -> 0).
                half fresnel = pow(1.0 - saturate(dot(N, V)), _RimPower);
                color += _RimColor.rgb * fresnel + _EmissionColor.rgb;
                color = MixFog(color, input.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        // Renders the object into the shadow map, with URP's depth / normal bias against shadow acne.
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };

            float4 ShadowVert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDir = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDir = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDir)));
            }

            half4 ShadowFrag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 DepthVert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformObjectToHClip(input.positionOS.xyz);
            }
            half DepthFrag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
