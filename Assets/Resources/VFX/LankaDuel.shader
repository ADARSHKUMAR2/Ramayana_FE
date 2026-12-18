Shader "Ayodhya/Lanka Duel"
{
    Properties { _Shape("Shape", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+15" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite Off ZTest LEqual
            // Keep a saturated rim against pale sandstone and add light at the core.
            Blend One OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _Shape;
            CBUFFER_END

            struct Particle
            {
                float4 position : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Particle v)
            {
                Varyings o;
                o.position = TransformObjectToHClip(v.position.xyz);
                o.color = v.color;
                o.uv = v.uv * 2 - 1;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = abs(i.uv);
                float r = length(p);
                half fade = saturate(1 - r);
                half intensity, heat;
                if (_Shape < .5)
                {
                    // A white-hot heart, two tapering rays and a soft coloured corona.
                    half rays = saturate(1 - 32 * min(p.x, p.y)) * fade;
                    intensity = saturate(2.4 * fade * fade + rays);
                    heat = saturate(1 - r * 4) + rays * .6;
                }
                else if (_Shape < 1.5)
                {
                    // Twin expanding wave fronts.
                    float width = max(fwidth(r), .015);
                    float d = min(abs(r - .83), abs(r - .72) * 2.4);
                    intensity = .7 * (1 - smoothstep(0, width + .028, d))
                              + .35 * saturate(1 - abs(r - .8) * 6);
                    heat = .4 * intensity;
                }
                else
                {
                    intensity = saturate(1.8 * fade);
                    heat = fade * fade * .9;
                }
                half alpha = intensity * i.color.a;
                return half4((i.color.rgb * 1.28 + heat) * alpha, alpha * .85);
            }
            ENDHLSL
        }
    }
}
