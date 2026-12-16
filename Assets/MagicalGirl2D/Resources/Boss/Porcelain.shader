Shader "MagicalGirl2D/Porcelain"
{
    Properties
    {
        [MainTexture] _BaseMap("Paint", 2D)="white"{}
        _Mood("Mood", Color)=(1,1,1,1)
        _Rage("Rage", Float)=0
        _Clock("Clock", Float)=0
        _Pose("Pose", Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _Mood;
                float _Rage, _Clock, _Pose;
            CBUFFER_END
            struct Input { float4 pos:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
            struct Output { float4 pos:SV_POSITION; float3 n:TEXCOORD0; float2 uv:TEXCOORD1; float3 view:TEXCOORD2; };
            Output vert(Input i)
            {
                Output o;
                float3 w=TransformObjectToWorld(i.pos.xyz);
                float3 local=w-GetObjectToWorldMatrix()._m03_m13_m23;
                float arm=smoothstep(.36,1.02,length(local.xz))*smoothstep(-.15,.36,local.y);
                w.y+=arm*(_Pose*.29+.056*sin(_Clock*2.3));
                float wave=sin(_Clock*3+local.x*4+local.z*3);
                w.y+=wave*.032*saturate(1-local.y);
                o.pos=TransformWorldToHClip(w);
                float2 grid=0.5*_ScreenParams.xy/max(1.0,round(_ScreenParams.y/360.0));
                o.pos.xy=round(o.pos.xy/o.pos.w*grid)/grid*o.pos.w;
                o.view=GetWorldSpaceViewDir(w);
                o.n=TransformObjectToWorldNormal(i.normal);
                o.uv=i.uv;
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                // Sample the centre of each screen pixel block, retaining the texture mip gradient.
                float stepPx=max(1.0,round(_ScreenParams.y/360.0));
                float2 delta=(.5-frac(i.pos.xy/stepPx))*stepPx;
                float2 dx=ddx(i.uv),dy=ddy(i.uv);
                float2 uv=i.uv+clamp(dx*delta.x+dy*delta.y,-.012,.012);
                half3 a=SAMPLE_TEXTURE2D_GRAD(_BaseMap,sampler_BaseMap,uv,dx,dy).rgb;
                float3 n=normalize(i.n+ddx(i.n)*delta.x+ddy(i.n)*delta.y), v=normalize(i.view);
                float3 light=normalize(float3(-.46,.64,-.7));
                float diffuse=floor(saturate(dot(n,light))*4+.5)*.25;
                float rim=pow(1-saturate(abs(dot(n,v))),3.5);
                float gloss=pow(saturate(dot(n,normalize(v+light))),32);
                half3 edge=lerp(half3(.86,.42,.15),half3(1,.03,.12),_Rage);
                half3 base=a*(.84+.48*diffuse);
                base=lerp(base*half3(.82,.76,.96)+half3(.018,.006,.032),base,smoothstep(.2,.8,diffuse));
                base+=step(.74,gloss)*(.045+a*.22)+step(.35,rim)*edge*.23;
                base=lerp(base,half3(.027,.009,.045),step(.68,rim)*.82);
                base+=_Rage*max(0,a.r-a.g*1.5)*half3(.78,.018,.04);
                half3 palette=floor(sqrt(max(0,base))*14+.5)/14;
                return half4(palette*palette*_Mood.rgb,_Mood.a);
            }
            ENDHLSL
        }
    }
}

