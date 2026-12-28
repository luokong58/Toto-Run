Shader "Toto/PortalFacade"
{
    Properties
    {
        [HideInInspector] _Vestibule("Vestibule", Float) = 0
        [HideInInspector] _PortalOrigin("Entry", Vector) = (0,0,0,0)
        [HideInInspector] _PortalAxis("Rotation", Vector) = (1,0,0,1)
        [MainColor] _BaseColor ("Base Color", Color) = (1,1,1,1)
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        _MetallicGlossMap ("Metallic Smoothness", 2D) = "white" {}
        _Metallic ("Metallic", Range(0,1)) = 0.0
        _Smoothness ("Smoothness", Range(0,1)) = 0.35
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Float) = 1.0
        _OcclusionMap ("Occlusion Map", 2D) = "white" {}
        _OcclusionStrength ("Occlusion Strength", Range(0,1)) = 1.0
        _RimColor ("Rim Color", Color) = (1.0, 0.96, 0.86, 1.0)
        _RimPower ("Rim Power", Range(1, 8)) = 3.2
        _RimStrength ("Rim Strength", Range(0, 1.2)) = 0.36
        _ShadowTint ("Shadow Tint", Color) = (0.50, 0.52, 0.66, 1.0)
        [HDR] _EmissionColor ("Emission Color", Color) = (0,0,0,1)
        _EmissionMap ("Emission Map", 2D) = "white" {}

        // Render state controls (supports opaque & translucent materials like ShieldShell cleanly)
        [HideInInspector] _Surface ("__surface", Float) = 0.0
        [HideInInspector] _SrcBlend ("__src", Float) = 1.0
        [HideInInspector] _DstBlend ("__dst", Float) = 0.0
        [HideInInspector] _ZWrite ("__zw", Float) = 1.0
        [HideInInspector] _Cull ("__cull", Float) = 2.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
            "Queue" = "Geometry"
        }
        LOD 200

        // Shared UnityPerMaterial CBUFFER across all passes for 100% URP 17 SRP Batcher compatibility
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _RimColor;
            half4 _ShadowTint;
            half4 _EmissionColor;
            half _Metallic;
            half _Smoothness;
            half _BumpScale;
            half _OcclusionStrength;
            half _RimPower;
            half _RimStrength;
            float _Vestibule;
            float4 _PortalOrigin;
            float4 _PortalAxis;
        CBUFFER_END
        void EntryCut(float3 pos)
        {
            float2 delta=pos.xz-_PortalOrigin.xy;
            float across=dot(_PortalAxis.xy,delta);
            float into=dot(_PortalAxis.zw,delta);
            // Clip only the public bay and the threshold, all dimensions are in metres.
            float span=into<_Vestibule?1.7:_PortalOrigin.z;
            if (abs(across)<span && into>.049 && into<_PortalOrigin.w && pos.y<8.4)discard;
            if(abs(across)<1.139 && into>-2.43 && into<.24 && pos.y<2.765)discard;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _OCCLUSIONMAP
            #pragma multi_compile_local_fragment _ _EMISSION
            #pragma multi_compile_local_fragment _ _SURFACE_TYPE_TRANSPARENT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_OcclusionMap); SAMPLER(sampler_OcclusionMap);
            TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                #ifdef _NORMALMAP
                float4 tangentOS  : TANGENT;
                #endif
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                #ifdef _NORMALMAP
                float3 tangentWS   : TEXCOORD4;
                float3 bitangentWS : TEXCOORD5;
                #endif
                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                half3  vertexLight : TEXCOORD6;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);

                VertexPositionInputs vp = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs vn = GetVertexNormalInputs(input.normalOS);

                o.positionCS = vp.positionCS;
                o.positionWS = vp.positionWS;
                o.normalWS = NormalizeNormalPerVertex(vn.normalWS);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(vp.positionCS.z);

                #ifdef _NORMALMAP
                    float3 tWS = TransformObjectToWorldDir(input.tangentOS.xyz);
                    if (dot(tWS, tWS) < 1e-4)
                    {
                        float3 refAxis = abs(o.normalWS.y) < 0.99 ? float3(0.0, 1.0, 0.0) : float3(1.0, 0.0, 0.0);
                        tWS = SafeNormalize(cross(refAxis, o.normalWS));
                    }
                    else
                    {
                        tWS = SafeNormalize(tWS);
                    }
                    float tangentSign = (abs(input.tangentOS.w) > 0.1 ? input.tangentOS.w : 1.0) * GetOddNegativeScale();
                    o.tangentWS = tWS;
                    o.bitangentWS = SafeNormalize(cross(o.normalWS, tWS) * tangentSign);
                #endif

                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                    o.vertexLight = VertexLighting(vp.positionWS, half3(o.normalWS));
                #endif

                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                EntryCut(i.positionWS);
                UNITY_SETUP_INSTANCE_ID(i);

                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half3 albedo = texCol.rgb * _BaseColor.rgb;
                half alpha = texCol.a * _BaseColor.a;

                half metallic = _Metallic;
                half smoothness = _Smoothness;
                #ifdef _METALLICSPECGLOSSMAP
                    half4 mg = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, i.uv);
                    metallic = mg.r;
                    smoothness = mg.a;
                #endif

                float3 N = SafeNormalize(i.normalWS);
                #ifdef _NORMALMAP
                    half4 packedN = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv);
                    half3 nTS = UnpackNormalScale(packedN, _BumpScale);
                    N = SafeNormalize(nTS.x * i.tangentWS + nTS.y * i.bitangentWS + nTS.z * N);
                #endif

                half occlusion = 1.0h;
                #ifdef _OCCLUSIONMAP
                    half aoSample = SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, i.uv).g;
                    occlusion = lerp(1.0h, aoSample, _OcclusionStrength);
                #endif

                float3 V = SafeNormalize(GetWorldSpaceViewDir(i.positionWS));

                // Main directional light + URP 17 soft cascaded shadows with smooth distance fade
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light mainLight = GetMainLight(shadowCoord, i.positionWS, half4(1.0h, 1.0h, 1.0h, 1.0h));
                float3 L = SafeNormalize(mainLight.direction);
                half NdotL = half(dot(N, L));
                half atten = mainLight.shadowAttenuation * half(mainLight.distanceAttenuation);

                // Stylized soft-cel wrap lighting: luminous sunlit side + rich warm-cool tinted shadow side
                half litRamp = smoothstep(-0.14h, 0.24h, NdotL) * lerp(0.32h, 1.0h, atten);
                half3 shadowCol = albedo * _ShadowTint.rgb * (0.72h * occlusion);
                half3 litCol = albedo * mainLight.color * (0.96h + 0.14h * saturate(NdotL));
                half3 color = lerp(shadowCol, litCol, litRamp);

                // Stylized hemisphere ambient fill (bright sky top + warm ground bounce)
                half3 ambient = SampleSH(half3(N)) * albedo * (0.44h * occlusion);
                color += ambient;

                // Crisp anime/Pixar stylized specular band
                float3 H = SafeNormalize(L + V);
                half NdotH = half(saturate(dot(N, H)));
                half specPow = lerp(10.0h, 96.0h, smoothness);
                half specRaw = pow(max(NdotH, 1e-4h), specPow);
                half specBand = smoothstep(0.28h, 0.58h, specRaw) * smoothness * lerp(0.45h, 1.25h, metallic);
                half3 specTint = lerp(mainLight.color, albedo * 1.35h, metallic);
                color += specTint * specBand * atten * 0.62h;

                // Fresnel rim highlight (strongest on sunlit silhouette edge for vibrant visual pop)
                half NdotV = half(saturate(dot(N, V)));
                half fresnel = pow(max(1.0h - NdotV, 1e-4h), _RimPower);
                half rimMask = saturate(0.38h + 0.62h * saturate(NdotL + 0.35h)) * lerp(0.45h, 1.0h, atten);
                color += _RimColor.rgb * fresnel * _RimStrength * rimMask * (0.55h + 0.45h * smoothness);

                // Additional point/spot lights (indoor Badminton floodlights & Hong Quan brazier flames)
                #ifdef _ADDITIONAL_LIGHTS
                    int lightCount = GetAdditionalLightsCount();
                    for (int li = 0; li < lightCount; ++li)
                    {
                        Light addLight = GetAdditionalLight((uint)li, i.positionWS);
                        half aNdotL = saturate(half(dot(N, addLight.direction)) * 0.65h + 0.35h);
                        color += albedo * addLight.color * (aNdotL * half(addLight.distanceAttenuation) * 0.85h);
                    }
                #endif

                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                    color += albedo * i.vertexLight * 0.85h;
                #endif

                // Subtle emissive glow support (prizes, arena fixtures, glowing embers)
                #ifdef _EMISSION
                    color += SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, i.uv).rgb * _EmissionColor.rgb;
                #endif

                color = MixFog(color, half(i.fogFactor));

                #ifdef _SURFACE_TYPE_TRANSPARENT
                    half outAlpha = saturate(alpha + fresnel * 0.35h);
                    return half4(color, outAlpha);
                #else
                    return half4(color, 1.0h);
                #endif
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
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attr
            {
                float4 pos  : POSITION;
                float3 norm : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Vary
            {
                float4 pos : SV_POSITION; float3 portalPosition : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Vary ShadowVert(Attr i)
            {
                Vary o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                float3 posWS = TransformObjectToWorld(i.pos.xyz);
                float3 normWS = TransformObjectToWorldNormal(i.norm);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirWS = SafeNormalize(_LightPosition - posWS);
                #else
                    float3 lightDirWS = _LightDirection;
                #endif
                float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, lightDirWS));
                o.portalPosition = posWS; o.pos = ApplyShadowClamping(posCS);
                return o;
            }

            half4 ShadowFrag(Vary i) : SV_Target
            {
                EntryCut(i.portalPosition);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct Attr
            {
                float4 pos : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Vary
            {
                float4 pos : SV_POSITION; float3 portalPosition : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Vary DepthVert(Attr i)
            {
                Vary o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.portalPosition = TransformObjectToWorld(i.pos.xyz);o.pos = TransformObjectToHClip(i.pos.xyz);
                return o;
            }

            half DepthFrag(Vary i) : SV_Target
            {
                EntryCut(i.portalPosition);
                return i.pos.z;
            }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Lit"
}
