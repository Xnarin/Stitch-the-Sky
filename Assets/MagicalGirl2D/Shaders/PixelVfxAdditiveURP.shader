Shader "MagicalGirl2D/PixelVfxAdditiveURP"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite Texture", 2D) = "white" {}
        _Color("Tint", Color) = (1,1,1,1)
        _GlowIntensity("Vibrant Glow Boost", Range(0.5, 3.0)) = 1.08
        _UseLumaAlpha("Use Black-BG Luminance Alpha (1=Yes)", Range(0, 1)) = 1.0
        _SaturationBoost("Jewel Color Vibrance", Range(0.8, 2.0)) = 1.28
        _ContrastPower("Crisp Filigree Contrast", Range(0.8, 1.8)) = 1.12
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent+10"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha One

        Pass
        {
            Name "VfxAdditive"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _GlowIntensity;
                half _UseLumaAlpha;
                half _SaturationBoost;
                half _ContrastPower;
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
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posOS = IN.positionOS.xyz;
                posOS.xy *= unity_SpriteProps.xy;
                OUT.positionCS = TransformObjectToHClip(posOS);
                OUT.uv = IN.uv;
                OUT.color = IN.color * _Color * unity_SpriteColor;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);

                // Crisp black-background cutout with zero foggy halo washout
                half maxCh = max(tex.r, max(tex.g, tex.b));
                half lumaAlpha = smoothstep(0.045, 0.26, maxCh);
                half alpha = lerp(tex.a, tex.a * lumaAlpha, _UseLumaAlpha) * IN.color.a;

                // Crisp filigree contrast & rich jewel saturation so gold/sapphire/sakura details stay razor-sharp!
                half3 rgb = pow(max(tex.rgb, half3(0.0001, 0.0001, 0.0001)), _ContrastPower) * IN.color.rgb;
                half luma = dot(rgb, half3(0.299, 0.587, 0.114));
                rgb = lerp(half3(luma, luma, luma), rgb, _SaturationBoost);
                rgb = max(rgb, half3(0, 0, 0)) * _GlowIntensity;

                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
    FallBack "Sprites/Default"
}
