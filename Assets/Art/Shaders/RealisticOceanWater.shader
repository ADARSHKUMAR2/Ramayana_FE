Shader "ProjectAyodhya/RealisticOceanWater"
{
    Properties
    {
        _ShallowColor ("Shallow Turquoise Color", Color) = (0.10, 0.56, 0.62, 0.82)
        _DeepColor ("Deep Ocean Color", Color) = (0.02, 0.16, 0.30, 0.96)
        _HorizonTint ("Horizon Sky Tint", Color) = (0.58, 0.72, 0.84, 1.0)
        _FoamColor ("Foam Color", Color) = (0.94, 0.98, 1.0, 1.0)

        [Normal] _WaveNormal ("Wave Normal Map (Seamless)", 2D) = "bump" {}
        _FoamTex ("Foam / Caustics Web (Seamless)", 2D) = "white" {}

        _WaveScale ("World Wave Scale", Float) = 0.042
        _WaveSpeed ("Wave Scroll Speed", Float) = 0.055
        _NormalStrength ("Wave Normal Strength", Range(0.05, 2.5)) = 1.25
        _DetailScale ("Detail Ripple Scale Mult", Float) = 2.65
        _WaveHeight ("Vertex Swell Height", Range(0.0, 1.5)) = 0.22

        _FresnelPower ("Fresnel Power", Range(1.0, 8.0)) = 4.2
        _ReflectStrength ("Sky Reflection Strength", Range(0.0, 2.0)) = 1.05
        _SpecPower ("Sun Specular Tightness", Range(16.0, 512.0)) = 190.0
        _SpecStrength ("Sun Glint Strength", Range(0.0, 4.0)) = 1.95
        _SubsurfaceStrength ("Subsurface Turquoise Glow", Range(0.0, 2.0)) = 0.55

        _DepthRange ("Shoreline Depth Fade (m)", Range(0.5, 25.0)) = 6.5
        _FoamWidth ("Shoreline Foam Width (m)", Range(0.1, 8.0)) = 2.2
        _WhitecapThreshold ("Open Ocean Whitecap Threshold", Range(0.3, 1.0)) = 0.68
        _CausticStrength ("Shallow Caustic Strength", Range(0.0, 1.5)) = 0.42
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-50" "RenderPipeline"="UniversalPipeline" }
        LOD 300

        Pass
        {
            Name "ForwardWater"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_WaveNormal);
            SAMPLER(sampler_WaveNormal);
            TEXTURE2D(_FoamTex);
            SAMPLER(sampler_FoamTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float4 _HorizonTint;
                float4 _FoamColor;
                float _WaveScale;
                float _WaveSpeed;
                float _NormalStrength;
                float _DetailScale;
                float _WaveHeight;
                float _FresnelPower;
                float _ReflectStrength;
                float _SpecPower;
                float _SpecStrength;
                float _SubsurfaceStrength;
                float _DepthRange;
                float _FoamWidth;
                float _WhitecapThreshold;
                float _CausticStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 screenPos  : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
                float  swellMask  : TEXCOORD3;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);

                // Subtle organic vertex swell for subdivided river/lake meshes (flat quads stay smooth!)
                float t = _Time.y;
                float w1 = sin(posWS.x * 0.09 + posWS.z * 0.06 + t * 1.15);
                float w2 = cos(posWS.x * -0.05 + posWS.z * 0.11 + t * 0.92);
                float swell = (w1 + w2) * 0.5;
                posWS.y += swell * _WaveHeight;

                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.screenPos = ComputeScreenPos(OUT.positionCS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                OUT.swellMask = swell * 0.5 + 0.5;
                return OUT;
            }

            float3 BlendNormalsRNM(float3 n1, float3 n2)
            {
                float3 r = float3(n1.xy + n2.xy, n1.z * n2.z);
                return normalize(r);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 posWS = IN.positionWS;
                float3 V = normalize(_WorldSpaceCameraPos - posWS);
                float distToCam = length(_WorldSpaceCameraPos - posWS);
                float t = fmod(_Time.y, 1000.0);

                // 3-layer counter-scrolling world-space wave normals (zero UV stretching even at scale 2800!)
                float2 uv1 = posWS.xz * _WaveScale + float2(t * _WaveSpeed, t * _WaveSpeed * 0.58);
                float2 uv2 = posWS.xz * (_WaveScale * 1.48) + float2(-t * _WaveSpeed * 0.72, t * _WaveSpeed * 0.85);
                float2 uv3 = posWS.xz * (_WaveScale * _DetailScale) + float2(t * _WaveSpeed * 1.35, -t * _WaveSpeed * 1.10);

                // Fade micro-ripples gently with distance to prevent aliasing/shimmer on the horizon!
                float distFade = saturate(1.0 - (distToCam - 45.0) / 360.0);
                float detailStr = _NormalStrength * lerp(0.32, 1.0, distFade);

                float3 n1 = UnpackNormalScale(SAMPLE_TEXTURE2D(_WaveNormal, sampler_WaveNormal, uv1), _NormalStrength);
                float3 n2 = UnpackNormalScale(SAMPLE_TEXTURE2D(_WaveNormal, sampler_WaveNormal, uv2), _NormalStrength * 0.82);
                float3 n3 = UnpackNormalScale(SAMPLE_TEXTURE2D(_WaveNormal, sampler_WaveNormal, uv3), detailStr * 0.58);

                float3 nTS = BlendNormalsRNM(BlendNormalsRNM(n1, n2), n3);
                // Convert tangent-space wave normal directly onto horizontal XZ ocean surface (Y-up!)
                float3 N = normalize(float3(nTS.x, max(0.05, nTS.z), nTS.y));

                // Depth buffer sampling for realistic turquoise shoreline & Lanka island/bridge foam!
                float2 screenUV = IN.screenPos.xy / max(0.0001, IN.screenPos.w);
                float sceneRawDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = LinearEyeDepth(sceneRawDepth, _ZBufferParams);
                float waterEyeDepth = LinearEyeDepth(IN.positionCS.z, _ZBufferParams);
                float waterDepth = max(0.0, sceneEyeDepth - waterEyeDepth);

                // Handle devices where depth buffer is unavailable/zero gracefully (fall back to deep open ocean)
                float depthValid = step(0.01, sceneRawDepth) * step(sceneEyeDepth, 5000.0);
                float depthFactor = lerp(1.0, saturate(waterDepth / max(0.1, _DepthRange)), depthValid);

                // Beer-Lambert shallow turquoise -> rich deep sapphire-teal ocean gradient
                float3 waterCol = lerp(_ShallowColor.rgb, _DeepColor.rgb, pow(depthFactor, 0.72));

                // Lighting vectors
                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);
                float NdotL = saturate(dot(N, L));

                // Sunlit shallow caustic ribbons dancing underneath surface
                float2 cUv1 = posWS.xz * (_WaveScale * 2.2) + N.xz * 0.08 + float2(t * 0.032, -t * 0.025);
                float2 cUv2 = posWS.xz * (_WaveScale * 3.1) - N.xz * 0.06 + float2(-t * 0.024, t * 0.038);
                float caust = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, cUv1).r
                            * SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, cUv2).r;
                float shallowMask = (1.0 - depthFactor) * depthValid;
                waterCol += mainLight.color * (_ShallowColor.rgb * 1.4) * (caust * _CausticStrength * shallowMask);

                // Subsurface turquoise backlit scatter through wave crests!
                float sss = pow(saturate(dot(V, -L + N * 0.55)), 3.2) * (0.35 + 0.65 * IN.swellMask);
                waterCol += _ShallowColor.rgb * mainLight.color * (sss * _SubsurfaceStrength);

                // Real dynamic skybox cubemap reflection via official URP Lighting.hlsl API!
                float3 R = reflect(-V, N);
                R.y = max(0.02, R.y);
                float3 skyRefl = GlossyEnvironmentReflection(R, 0.05, 1.0);
                // Blend softly with horizon tint in case probe is unbaked
                skyRefl = max(skyRefl, _HorizonTint.rgb * 0.35);

                float fresnel = 0.04 + 0.96 * pow(1.0 - saturate(dot(N, V)), _FresnelPower);
                float3 reflCol = skyRefl * _ReflectStrength;
                float3 litCol = lerp(waterCol * (0.62 + 0.45 * NdotL), reflCol, saturate(fresnel * 0.88));

                // Dual-lobe solar specular: broad warm sky path + sharp glittering ocean sparkles!
                float specTight = pow(saturate(dot(N, H)), _SpecPower);
                float specBroad = pow(saturate(dot(N, H)), 24.0) * 0.14;
                litCol += mainLight.color * (specTight * _SpecStrength + specBroad);

                // Shoreline foam + open-ocean whitecap foam!
                float2 fUv1 = posWS.xz * (_WaveScale * 3.4) + float2(t * 0.042, t * 0.028);
                float2 fUv2 = posWS.xz * (_WaveScale * 5.2) + float2(-t * 0.036, t * 0.044);
                float foamNoise = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, fUv1).r * 0.65
                                + SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, fUv2).r * 0.35;

                // Animated lap waves pulsing near Lanka cliffs, islands, and Ram Setu stones!
                float shoreMask = depthValid * (1.0 - saturate(waterDepth / max(0.1, _FoamWidth)));
                float lapWave = sin(waterDepth * 4.5 - t * 3.2) * 0.5 + 0.5;
                float shoreFoam = saturate(shoreMask * (0.65 + 0.55 * lapWave) * smoothstep(0.18, 0.72, foamNoise + shoreMask * 0.45));

                // Subtle wind-driven open-ocean crest whitecaps
                float chopMask = smoothstep(_WhitecapThreshold, 0.98, (nTS.x * 0.5 + nTS.y * 0.5) * 0.65 + foamNoise * 0.75) * distFade;
                float totalFoam = saturate(shoreFoam + chopMask * 0.40);

                float3 finalCol = lerp(litCol, _FoamColor.rgb * (0.72 + 0.35 * mainLight.color), totalFoam);

                // Smooth distance-based alpha (shallow shore edges feather smoothly, deep sea is opaque)
                float alpha = lerp(_ShallowColor.a, _DeepColor.a, depthFactor);
                alpha = saturate(alpha + totalFoam * 0.35 + fresnel * 0.15);

                // Blend seamlessly into chapter horizon fog computed PER-FRAGMENT (never interpolate across a 2800m quad!)
                float viewDist = length(_WorldSpaceCameraPos - posWS);
                float fragFog = ComputeFogFactor(ComputeClipSpacePosition(posWS, UNITY_MATRIX_VP).z);
                float gentleFog = saturate(1.0 - exp(-pow(viewDist * 0.0022, 2.0)));
                float fogBlend = lerp(0.0, gentleFog, step(0.0001, abs(unity_FogParams.x) + abs(unity_FogParams.y)));
                finalCol = lerp(finalCol, unity_FogColor.rgb, saturate(max(1.0 - saturate(fragFog), fogBlend) * 0.0 + fogBlend));
                return half4(finalCol, alpha);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
