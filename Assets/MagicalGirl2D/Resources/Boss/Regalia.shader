Shader "MagicalGirl2D/Regalia"
{
    Properties { _Flash ("Flash",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            ZWrite On
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Flash;
            CBUFFER_END
            struct Attributes { float3 p:POSITION; float3 n:NORMAL; float4 c:COLOR; };
            struct Varyings { float4 p:SV_POSITION; float3 n:TEXCOORD0; float4 c:COLOR; float3 v:TEXCOORD1; float x:TEXCOORD2; };
            Varyings vert(Attributes a)
            {
                Varyings o;
                o.p=TransformObjectToHClip(a.p);
                float2 grid=.5*_ScreenParams.xy/max(1.,round(_ScreenParams.y/360.));
                o.p.xy=round(o.p.xy/o.p.w*grid)/grid*o.p.w;
                o.n=TransformObjectToWorldNormal(a.n);
                o.c=a.c;
                o.v=GetWorldSpaceViewDir(TransformObjectToWorld(a.p));
                o.x=a.p.x + .25*a.p.y;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float3 n=normalize(i.n),v=normalize(i.v);
                n=faceforward(n,-v,n);
                float3 r=reflect(-v,n);
                float edge=pow(1-saturate(dot(n,v)),2.6);
                float strip=pow(saturate(1-abs(r.y-.26*r.x-.46)),8);
                float glint=pow(saturate(1-abs(i.x-lerp(-2,4,_Flash))*.92),6);
                float3 pigment=i.c.rgb;
                float3 metal=pigment*(.46+.44*saturate(n.y+.6)+1.42*strip+.25*sin(i.x*5))+
                    (.11*edge+.26*strip+1.35*glint)*(.2+pigment);
                return half4(floor(lerp(metal,pigment*1.8,i.c.a)*18+.5)/18,1);
            }
            ENDHLSL
        }
    }
}
