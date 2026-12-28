Shader "Toto/Day"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (.11,.48,.88,1)
        _Horizon ("Horizon", Color) = (.85,.95,1,1)
        _SunColor ("Sun Color", Color) = (1.0,.94,.76,1)
        _SunDir ("Sun Direction", Vector) = (0.42, 0.64, -0.64, 0)
        _CloudTint ("Cloud Warm Tint", Color) = (1.0,.98,.92,1)
        _CloudShadow ("Cloud Shadow Tint", Color) = (.68,.80,.90,1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Zenith, _Horizon, _SunColor, _SunDir, _CloudTint, _CloudShadow;
            CBUFFER_END
            struct Output { float4 clip : SV_POSITION; float3 ray : TEXCOORD0; };
            Output vert(float4 p:POSITION)
            {
                Output o;o.clip=TransformObjectToHClip(p.xyz);o.ray=p.xyz;return o;
            }
            float hash(float2 p)
            {
                float3 v=frac(p.xyx*float3(.1013,.1137,.1031));
                v+=dot(v,v.yzx+31.97);
                return frac((v.x+v.y)*v.z);
            }
            float field(float2 p)
            {
                float2 k=floor(p), t=frac(p);
                t=t*t*(3-2*t);
                return lerp(lerp(hash(k),hash(k+float2(1,0)),t.x),lerp(hash(k+float2(0,1)),hash(k+1),t.x),t.y);
            }
            half4 frag(Output i):SV_Target
            {
                float3 dir=normalize(i.ray);
                float h=saturate(dir.y);
                float3 sky=lerp(_Horizon.rgb,_Zenith.rgb,smoothstep(0,.88,pow(h,0.58)));

                // Luminous sun disc + atmospheric Mie halo
                float3 sunDir=normalize(_SunDir.xyz);
                float sunDot=saturate(dot(dir,sunDir));
                float sunHalo=pow(sunDot,9.0)*0.42+pow(sunDot,64.0)*0.65;
                float sunDisc=smoothstep(0.9965,0.9992,sunDot);
                sky+=_SunColor.rgb*(sunHalo+sunDisc*1.65);

                // Warm horizon atmospheric glow
                float horizonGlow=pow(1.0-h,5.0)*0.22;
                sky+=_SunColor.rgb*horizonGlow*(0.45+0.55*sunDot);

                // Stylized drifting layered clouds with sunlit edges
                float2 wind=float2(_Time.y*0.012,_Time.y*0.005);
                float2 uv=dir.xz/(.14+h)*float2(1.36,2.1)+wind;
                float wisps=field(uv)*.60+.26*field(uv*2.6-wind*0.7)+.14*field(uv*5.4);
                float mask=smoothstep(.53,.68,wisps)*smoothstep(.025,.16,h);
                float3 cloud=lerp(_CloudShadow.rgb,_CloudTint.rgb,smoothstep(.52,.78,wisps)+sunDot*0.25);
                return half4(lerp(sky,cloud,mask*.86),1);
            }
            ENDHLSL
        }
    }
}
