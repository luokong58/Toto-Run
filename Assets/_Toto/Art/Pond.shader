Shader "Toto/Pond"
{
    Properties
    {
        _Jade ("Depth Color", Color) = (0.06, 0.48, 0.58, 1.0)
        _Shallow ("Shallow Turquoise", Color) = (0.22, 0.84, 0.78, 1.0)
        _SkyColor ("Sky Reflection Tint", Color) = (0.68, 0.91, 1.0, 1.0)
        _FoamColor ("Shore Foam Color", Color) = (0.94, 0.99, 1.0, 1.0)
        _SunColor ("Sun Glint Color", Color) = (1.0, 0.97, 0.86, 1.0)
        _FresnelPower ("Fresnel Power", Range(1.0, 6.0)) = 2.8
        _SpecularPower ("Sun Specular Power", Range(16.0, 256.0)) = 96.0
        _RippleScale ("Ripple Scale", Range(0.25, 3.0)) = 1.0
        _RippleSpeed ("Ripple Speed", Range(0.1, 3.0)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Jade;
                half4 _Shallow;
                half4 _SkyColor;
                half4 _FoamColor;
                half4 _SunColor;
                half _FresnelPower;
                half _SpecularPower;
                half _RippleScale;
                half _RippleSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv         : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                VertexPositionInputs vp = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = vp.positionCS;
                o.positionWS = vp.positionWS;
                o.uv = input.uv;
                o.fogFactor = ComputeFogFactor(vp.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);

                float2 p = i.positionWS.xz * _RippleScale;
                float t = _Time.y * _RippleSpeed;

                // Dual-scroll stylized turquoise wave layers + analytical derivatives for crisp water normals
                float2 uvA = p * 0.62 + float2(t * 0.42, t * 0.28);
                float2 uvB = p * 0.94 + float2(-t * 0.34, t * 0.46);
                float2 uvC = p * 1.85 + float2(t * 0.68, -t * 0.54);

                float a1 = sin(uvA.x * 2.1 + uvA.y * 1.3);
                float a2 = cos(uvA.x * 1.4 - uvA.y * 2.3 + 0.7);
                float b1 = sin(uvB.x * 2.4 - uvB.y * 1.7 + a1 * 0.45);
                float b2 = cos(uvB.x * 1.6 + uvB.y * 2.5 - a2 * 0.35);
                float c1 = sin(uvC.x * 2.8 + uvC.y * 2.1 + b1 * 0.55);

                float waveSum = (a1 + a2) * 0.36 + (b1 + b2) * 0.34 + c1 * 0.22;

                // Analytical gradient for sparkling Fresnel & specular normal perturbation
                float dHdx = cos(uvA.x * 2.1 + uvA.y * 1.3) * 0.52
                           - sin(uvA.x * 1.4 - uvA.y * 2.3 + 0.7) * 0.34
                           + cos(uvB.x * 2.4 - uvB.y * 1.7 + a1 * 0.45) * 0.62
                           + cos(uvC.x * 2.8 + uvC.y * 2.1 + b1 * 0.55) * 0.48;
                float dHdz = cos(uvA.x * 2.1 + uvA.y * 1.3) * 0.34
                           + sin(uvA.x * 1.4 - uvA.y * 2.3 + 0.7) * 0.55
                           - cos(uvB.x * 2.4 - uvB.y * 1.7 + a1 * 0.45) * 0.44
                           - sin(uvB.x * 1.6 + uvB.y * 2.5 - a2 * 0.35) * 0.58
                           + cos(uvC.x * 2.8 + uvC.y * 2.1 + b1 * 0.55) * 0.36;

                float3 N = SafeNormalize(float3(-dHdx * 0.19, 1.0, -dHdz * 0.19));
                float3 V = SafeNormalize(GetWorldSpaceViewDir(i.positionWS));

                // Distinguish Haizhu basin UV (uv.x in [0,1] radial shore, uv.y == 0 identically)
                // from world-space polygon lakes like Jiahe Twin Lakes (uv = worldPos.xz * 0.25)
                float uvYVar = abs(i.uv.y) + abs(ddx(i.uv.y)) + abs(ddy(i.uv.y));
                half isBasin = (uvYVar < 1e-4 && i.uv.x >= -0.01 && i.uv.x <= 1.02) ? 1.0h : 0.0h;

                // Rich turquoise depth gradient
                float radialShore = saturate(i.uv.x + 0.022 * waveSum);
                float lakeBathymetry = saturate(0.42 + 0.32 * sin(p.x * 0.11 + sin(p.y * 0.09))
                                              + 0.22 * cos(p.y * 0.13 - p.x * 0.07)
                                              + 0.08 * waveSum);
                half shallowFactor = lerp(half(lakeBathymetry), smoothstep(0.20h, 0.96h, half(radialShore)), isBasin);
                half3 waterCol = lerp(_Jade.rgb, _Shallow.rgb, shallowFactor);

                // Luminous animated dual-scroll turquoise caustics beneath the surface
                half causticA = 1.0h - saturate(abs(half(a1 + b2)) * 0.95h);
                half causticB = 1.0h - saturate(abs(half(b1 - a2)) * 1.05h);
                half caustic = pow(saturate(max(causticA, causticB)), 3.0h);
                waterCol += half3(0.10, 0.30, 0.30) * caustic * (0.55h + 0.45h * shallowFactor);

                // Crisp animated ripple highlight bands
                half rippleCrest = smoothstep(0.35h, 1.15h, half(waveSum + c1 * 0.45));
                waterCol += half3(0.06, 0.18, 0.19) * rippleCrest;

                // Sparkling Fresnel sky reflection (bright zenith + airy horizon sheen)
                half NdotV = saturate(dot(N, V));
                half fresnel = pow(max(1.0h - NdotV, 1e-4h), _FresnelPower);
                float3 R = reflect(-V, N);
                half skyGrad = saturate(half(R.y) * 1.4h + 0.22h);
                half3 zenithCol = _SkyColor.rgb * half3(0.55, 0.78, 1.05);
                half3 horizonCol = lerp(_SkyColor.rgb, half3(0.95, 0.99, 1.0), 0.45h);
                half3 skyRefl = lerp(horizonCol, zenithCol, skyGrad);
                // Soft sky reflection shimmer modulated by dual ripples
                skyRefl *= (0.92h + 0.16h * rippleCrest);
                waterCol = lerp(waterCol, skyRefl, saturate(fresnel * 0.72h + 0.08h));

                // Bright sun specular glints + diamond wave sparkles tracking URP main directional light
                Light mainLight = GetMainLight();
                float3 L = SafeNormalize(mainLight.direction);
                float3 H = SafeNormalize(L + V);
                half NdotH = saturate(dot(N, H));

                half broadSun = pow(max(NdotH, 1e-4h), 22.0h) * 0.22h;
                half sharpGlint = smoothstep(0.58h, 0.94h, pow(max(NdotH, 1e-4h), _SpecularPower));

                // Animated sparkling diamond glints on sunlit ripple peaks
                float2 cell = floor(p * 3.4 + float2(t * 0.35, -t * 0.25));
                float rnd = Hash21(cell);
                half twinkle = saturate(half(sin(t * 4.2 + rnd * 28.0) * 0.5 + 0.5));
                half sparklePeak = smoothstep(0.72h, 0.98h, half(waveSum * 0.55 + 0.5))
                                 * smoothstep(0.62h, 0.96h, twinkle)
                                 * smoothstep(0.20h, 0.78h, NdotH);

                half3 glintCol = _SunColor.rgb * max(mainLight.color, half3(0.85, 0.85, 0.85));
                waterCol += glintCol * (broadSun + sharpGlint * 1.25h + sparklePeak * 0.95h);

                // Animated shore foam rim (Haizhu Pond radial shore + delicate whitecap foam on open lakes)
                float lapWave = 0.015 * sin(t * 2.2 + p.x * 1.3 + p.y * 1.1) + 0.010 * cos(t * 1.7 - p.x * 0.9 + p.y * 1.6);
                float shoreDist = i.uv.x + 0.016 * waveSum + lapWave;
                half innerFoam = smoothstep(0.84h, 0.935h, half(shoreDist)) * (1.0h - smoothstep(0.955h, 0.995h, half(shoreDist)));
                half crispShoreRibbon = 1.0h - smoothstep(0.004h, 0.018h, abs(half(shoreDist) - 0.915h));
                half basinFoam = saturate(crispShoreRibbon * 0.72h + innerFoam * 0.42h) * isBasin;

                // Subtle open-water sparkling foam crests on Jiahe Twin Lakes
                half openWaveFoam = smoothstep(0.95h, 1.32h, half(waveSum + c1 * 0.55)) * 0.52h * (1.0h - isBasin);

                half totalFoam = saturate(basinFoam + openWaveFoam + sharpGlint * 0.18h);
                waterCol = lerp(waterCol, _FoamColor.rgb, totalFoam);

                // Soft wet-stone ambient occlusion right against the stone coping edge of Haizhu Pond
                half copingAO = 1.0h - 0.28h * smoothstep(0.945h, 1.0h, half(i.uv.x)) * isBasin;
                waterCol *= copingAO;

                waterCol = MixFog(waterCol, half(i.fogFactor));
                return half4(waterCol, 1.0h);
            }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Unlit"
}
