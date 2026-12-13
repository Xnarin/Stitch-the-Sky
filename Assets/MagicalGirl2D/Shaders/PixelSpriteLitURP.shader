Shader "MagicalGirl2D/PixelSpriteLitURP"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite Texture", 2D) = "white" {}
        _Color("Tint", Color) = (1,1,1,1)
        _LightBands("Cel Lighting Bands", Range(2, 6)) = 3.5
        _MinAmbient("Minimum Sprite Brightness", Range(0.25, 0.95)) = 0.58
        _MainLightInfluence("Moonlight Influence", Range(0, 1.5)) = 0.55
        _PointLightBoost("Street / Neon / Skill Light Boost", Range(0, 3.0)) = 1.45
        _RimGlowStrength("Dynamic Light Rim Strength", Range(0, 1.5)) = 0.48
        _SelfIllumPreserve("Bright Pixel Self-Glow (Eyes/Gold)", Range(0, 1.0)) = 0.35
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "SpriteForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5

            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _LightBands;
                half _MinAmbient;
                half _MainLightInfluence;
                half _PointLightBoost;
                half _RimGlowStrength;
                half _SelfIllumPreserve;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 forwardWS : TEXCOORD2;
                float3 rightWS : TEXCOORD3;
                float3 upWS : TEXCOORD4;
                float fogFactor : TEXCOORD5;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                // Apply Unity SpriteRenderer.flipX / flipY natively via URP unity_SpriteProps!
                float3 posOS = IN.positionOS.xyz;
                posOS.xy *= unity_SpriteProps.xy;
                VertexPositionInputs posInputs = GetVertexPositionInputs(posOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.uv = IN.uv;
                OUT.color = IN.color * _Color * unity_SpriteColor;
                // Sprite faces camera (-Z in local space); extract basis for soft 2.5D curved-card lighting
                OUT.forwardWS = normalize(TransformObjectToWorldDir(float3(0, 0, -1)));
                OUT.rightWS = normalize(TransformObjectToWorldDir(float3(1, 0, 0)));
                OUT.upWS = normalize(TransformObjectToWorldDir(float3(0, 1, 0)));
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half SteppedCel(half x, half bands)
            {
                half q = floor(saturate(x) * bands + 0.3) / bands;
                return lerp(saturate(x), q, 0.65);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                half4 src = tex * IN.color;
                if (src.a <= 0.01) discard;

                // Subtle 2.5D cylindrical normal so streetlamps/neon lights wrap gracefully across left/right edges!
                half2 centered = frac(IN.uv * 1.0) * 2.0 - 1.0;
                half3 normalWS = normalize(IN.forwardWS + IN.rightWS * (centered.x * 0.28) + IN.upWS * (centered.y * 0.18));

                // 1. Ambient Floor + Moonlight (keeps 192px pixel art crisp and readable in dark night scenes)
                half3 envAmbient = max(SampleSH(normalWS), half3(_MinAmbient * 0.85, _MinAmbient * 0.90, _MinAmbient * 1.05));
                Light mainLight = GetMainLight();
                half mainWrap = saturate(dot(normalWS, mainLight.direction) * 0.55 + 0.55);
                half3 lighting = max(envAmbient, half3(_MinAmbient, _MinAmbient, _MinAmbient))
                               + mainLight.color * SteppedCel(mainWrap, _LightBands) * _MainLightInfluence;

                // 2. ALL URP 3D Point Lights (Streetlamps, Neon Signs, Vending Machines, Flying Orbs, Skill Explosions!)
                InputData inputData = (InputData)0;
                inputData.positionWS = IN.positionWS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = normalize(GetWorldSpaceViewDir(IN.positionWS));
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionCS);

                half3 dynamicLights = half3(0, 0, 0);
                half3 rimTint = half3(0, 0, 0);

                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light addLight = GetAdditionalLight(lightIndex, IN.positionWS, half4(1, 1, 1, 1));
                    half atten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                    // Wrap lighting so side/back streetlamps & vending machines illuminate the 2D sprite naturally!
                    half wrap = saturate(dot(normalWS, addLight.direction) * 0.45 + 0.68);
                    half stepped = SteppedCel(wrap * saturate(atten * 1.6), _LightBands);
                    half3 contrib = addLight.color * stepped * _PointLightBoost;
                    dynamicLights += contrib;
                    rimTint += addLight.color * saturate(atten * 1.8);
                LIGHT_LOOP_END

                // Preserve bright glowing pixel details (golden nightmare eyes, crimson gems, bright highlights!)
                half luma = dot(src.rgb, half3(0.299, 0.587, 0.114));
                half selfGlow = smoothstep(0.68, 0.98, luma) * _SelfIllumPreserve;

                // Subtle colored edge rim from nearby street/neon/skill lights!
                half edgeRim = smoothstep(0.55, 0.95, length(centered)) * _RimGlowStrength;

                half3 litRgb = src.rgb * (lighting + dynamicLights) + src.rgb * selfGlow + rimTint * edgeRim * 0.25;
                // Keep highlights punchy without blowing out pixel details
                litRgb = min(litRgb, src.rgb * 2.2 + half3(0.35, 0.35, 0.35));

                // Very light distance fog so foreground sprites stay ultra-sharp
                litRgb = MixFog(litRgb, IN.fogFactor * 0.35);
                return half4(litRgb, src.a);
            }
            ENDHLSL
        }
    }
    FallBack "Sprites/Default"
}
