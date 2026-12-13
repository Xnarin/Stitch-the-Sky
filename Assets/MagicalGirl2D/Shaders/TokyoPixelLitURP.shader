Shader "MagicalGirl2D/TokyoPixelLitURP"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1,1,1,1)
        _BumpMap("Normal Map", 2D) = "bump" {}
        _BumpScale("Bump Scale", Range(0, 2)) = 0.85
        _Smoothness("Smoothness (Wet Specular)", Range(0, 1)) = 0.25
        _Metallic("Metallic", Range(0, 1)) = 0.05
        [HDR] _EmissionColor("Emission Color", Color) = (0,0,0,1)
        _EmissionMap("Emission Map", 2D) = "white" {}

        [Header(HD2D Pixel Shading)]
        _LightBands("Pixel Lighting Bands", Range(2, 8)) = 4.0
        _TexelGrid("Pixel Texel Resolution (0=Off)", Range(0, 512)) = 128.0
        _RimColor("Moonlight Rim Tint", Color) = (0.45, 0.58, 0.95, 1)
        _RimStrength("Rim Strength", Range(0, 1)) = 0.22
        _ShadowFloor("Ambient Shadow Floor", Range(0.05, 0.6)) = 0.22
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_point_repeat);
            TEXTURE2D(_BumpMap);
            TEXTURE2D(_EmissionMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _BumpScale;
                half _Smoothness;
                half _Metallic;
                half4 _EmissionColor;
                half _LightBands;
                float _TexelGrid;
                half4 _RimColor;
                half _RimStrength;
                half _ShadowFloor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float4 tangentWS : TEXCOORD3;
                float fogFactor : TEXCOORD4;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS, IN.tangentOS);

                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.normalWS = normInputs.normalWS;
                OUT.tangentWS = float4(normInputs.tangentWS, IN.tangentOS.w);
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half SteppedBand(half val, half bands)
            {
                half s = floor(saturate(val) * bands + 0.25) / bands;
                return lerp(val, s, 0.72);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Optional crisp pixel-grid UV snap for authentic HD-2D brick/tile/neon texels
                float2 uv = IN.uv;
                if (_TexelGrid > 1.0)
                {
                    uv = (floor(uv * _TexelGrid) + 0.5) / _TexelGrid;
                }

                // Point-sampled albedo & normal
                half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_point_repeat, uv) * _BaseColor;
                half3 albedo = baseSample.rgb;

                // Perturbed pixel normal
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_point_repeat, uv), _BumpScale);
                half3 nWS = normalize(IN.normalWS);
                half3 tWS = normalize(IN.tangentWS.xyz);
                half3 bWS = cross(nWS, tWS) * IN.tangentWS.w;
                half3 normalWS = normalize(tWS * normalTS.x + bWS * normalTS.y + nWS * normalTS.z);
                half3 viewDirWS = normalize(GetWorldSpaceViewDir(IN.positionWS));

                // Ambient base (cool midnight sky/equator)
                half3 ambient = max(SampleSH(normalWS), half3(_ShadowFloor * 0.45, _ShadowFloor * 0.52, _ShadowFloor * 0.85));
                half3 totalLight = ambient;

                // 1. Main Directional Light (Moonlight) with Stepped Pixel Shading
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half ndl = saturate(dot(normalWS, mainLight.direction));
                half mainDiff = SteppedBand(ndl * mainLight.shadowAttenuation, _LightBands);
                totalLight += mainLight.color * mainDiff;

                // Wet/glossy specular band (for rain-damp asphalt & dark glass!)
                half3 halfVec = normalize(mainLight.direction + viewDirWS);
                half specPower = lerp(8.0, 96.0, _Smoothness);
                half spec = pow(saturate(dot(normalWS, halfVec)), specPower) * _Smoothness;
                half3 totalSpec = mainLight.color * SteppedBand(spec, 3.0) * mainLight.shadowAttenuation;

                // 2. ALL URP Additional Lights (Streetlamps, Neon Signs, Vending Machines, Skill Flashes!)
                InputData inputData = (InputData)0;
                inputData.positionWS = IN.positionWS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = viewDirWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionCS);

                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light addLight = GetAdditionalLight(lightIndex, IN.positionWS, half4(1, 1, 1, 1));
                    half atten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                    half addNdl = saturate(dot(normalWS, addLight.direction));
                    // Stepped pixel falloff for gorgeous hand-painted lamp pools on brick/asphalt!
                    half addDiff = SteppedBand(addNdl * saturate(atten * 1.45), _LightBands);
                    totalLight += addLight.color * addDiff * 1.18;

                    half3 addHalf = normalize(addLight.direction + viewDirWS);
                    half addSpec = pow(saturate(dot(normalWS, addHalf)), specPower) * _Smoothness * atten;
                    totalSpec += addLight.color * SteppedBand(addSpec, 3.0) * 1.35;
                LIGHT_LOOP_END

                // Crisp moonlight rim highlight
                half fresnel = pow(1.0 - saturate(dot(normalWS, viewDirWS)), 3.2);
                half3 rim = _RimColor.rgb * SteppedBand(fresnel, 2.0) * _RimStrength;

                // HDR Emissive (Lit Windows, Neon Signboards, Vending Machine, Anchor Beacons -> URP Bloom!)
                half3 emissive = SAMPLE_TEXTURE2D(_EmissionMap, sampler_point_repeat, uv).rgb * _EmissionColor.rgb;

                half3 color = albedo * totalLight + totalSpec * lerp(half3(1,1,1), albedo, _Metallic) + rim + emissive;
                color = MixFog(color, IN.fogFactor);
                return half4(color, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowPassVertex(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, _LightDirection));
                return OUT;
            }

            half4 ShadowPassFragment(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
