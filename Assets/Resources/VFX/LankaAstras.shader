Shader "Ayodhya/Lanka Astras"
{
    Properties { _Noise("Turbulence", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+8" "RenderType"="Transparent" }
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
            TEXTURE2D(_Noise);
            SAMPLER(sampler_Noise);
            struct Input { float4 position:POSITION; half4 color:COLOR; float4 uv:TEXCOORD0; };
            struct Output { float4 position:SV_POSITION; half4 color:COLOR; float4 uv:TEXCOORD0; };
            Output Vert(Input v)
            {
                Output o;
                o.position=TransformObjectToHClip(v.position.xyz);
                o.color=v.color;
                o.uv=v.uv;
                return o;
            }
            half Turbulence(float2 p) { return SAMPLE_TEXTURE2D(_Noise,sampler_Noise,p).r; }
            half4 Frag(Output i):SV_Target
            {
                float2 uv=i.uv.xy;
                float kind=i.uv.z;
                float age=i.uv.w;
                half a=i.color.a;
                half3 rgb=i.color.rgb;
                half opacity=.65h;
                if (kind < .5) // luminous filament, from edge to hot centre
                {
                    half d=saturate(1-abs(uv.y*2-1));
                    rgb=rgb*(.65+1.3*d*d)+pow(d,10)*.75;
                    a*=d*d;
                    opacity=.36h;
                }
                else if (kind < 1.5) // folded gold feathers
                {
                    half ridge=abs(uv.y*2-1);
                    half barbs=.5+.5*sin(uv.x*95-ridge*6);
                    rgb*=.7+.3*barbs+ridge*ridge;
                    rgb+=half3(1,.85,.38)*pow(1-ridge,8);
                    a*=smoothstep(0,.14,uv.x);
                }
                else if (kind < 2.5) // surf
                {
                    half n=Turbulence(uv+float2(age*.1,-age*.24));
                    half foam=smoothstep(.69,.94,n+uv.y*.35);
                    rgb=lerp(half3(.005,.06,.17),half3(.01,.48,.72),uv.y)+foam*.78;
                    a*=saturate(uv.y*3+n-.3);
                    opacity=1;
                }
                else if(kind > 4.5) // ground layer below spray or cinders
                {
                    half d=length(uv*2-1);
                    half n=Turbulence(uv*1.4+age*.04);
                    a*=1-smoothstep(.58,.99,d+n*.34-.17);
                    rgb*=.45+n*.86;
                    opacity=1;
                }
                else
                {
                    float2 p=uv*2-1;
                    float2 q=uv*.46+float2(age*.63,-age*.39);
                    half n=Turbulence(q)*.65+Turbulence(q*2.7+age*.13)*.35;
                    half density=saturate(1-length(p)+1.25*(n-.5));
                    if (kind < 3.5) // water mist and wind
                    {
                        a*=smoothstep(.03,.76,density);
                        rgb*=.85+n*.45;
                    }
                    else // cooling fire, ash and smoke
                    {
                        half heat=saturate(density*1.3+.46-age*1.66);
                        rgb=lerp(half3(.058,.035,.045),half3(.34,.18,.12),n);
                        rgb=lerp(rgb,half3(1.5,.17,.012),smoothstep(.18,.56,heat));
                        rgb+=half3(.8,.91,.18)*smoothstep(.57,.98,heat);
                        rgb+=smoothstep(.83,1,heat)*.82;
                        a*=smoothstep(.02,.5,density);
                        opacity=.94h;
                    }
                }
                return half4(rgb*a,opacity*a);
            }
            ENDHLSL
        }
    }
}
