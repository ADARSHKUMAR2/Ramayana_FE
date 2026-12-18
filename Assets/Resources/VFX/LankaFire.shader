Shader "Ayodhya/Lanka Fire"
{
    Properties { _Layer("Layer",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+12" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite Off ZTest LEqual
            Blend One OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Layer;
            CBUFFER_END
            struct V { float3 pos:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            struct F { float4 pos:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            F Vert(V i)
            {
                F o;
                o.pos=TransformObjectToHClip(i.pos);
                o.color=i.color;
                o.uv=i.uv;
                return o;
            }
            half4 Frag(F i):SV_Target
            {
                float2 p=i.uv*2-1;
                float r=length(p);
                float t=_Time.y*7+i.color.g*21;
                half alpha=i.color.a;
                if(_Layer>1.5)
                {
                    half a=saturate(1-r)*alpha;
                    return half4(half3(2,1.05,.22)*a,a*.65);
                }
                if(_Layer>.5)
                {
                    float billow=sin(p.x*7+t*.19)*sin(p.y*8-t*.25);
                    half a=saturate((.93-r+.09*billow)*1.6)*alpha;
                    return half4(lerp(half3(.085,.044,.035),half3(.31,.145,.052),saturate(-p.y))*a,a);
                }
                float y=i.uv.y;
                float bend=sin(9*y-t)*.17+sin(17*y-t*1.4)*.09;
                float edge=abs(p.x+y*bend)+.77*y+.05*sin(19*p.x+t);
                float shape=(1-smoothstep(.65,.91,edge))*smoothstep(0,.18,y)*(1-smoothstep(.76,1,y));
                half heat=saturate((.83-edge)*1.9);
                half3 flame=lerp(half3(1,.028,.003),half3(1.7,.48,.015),heat);
                flame=lerp(flame,half3(2,1.6,.53),smoothstep(.65,1,heat));
                float glow=saturate(1-r);
                return half4((flame*shape+half3(.57,.092,.01)*glow*glow)*alpha,shape*alpha);
            }
            ENDHLSL
        }
    }
}
