Shader "Toto/InteriorLight"
{
 Properties {
    _BaseMap("Palette",2D)="white"{}
    _Field("Ground irradiance",2D)="white"{}
    _Dimensions("Room",Vector)=(32,24,2,0)
 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Pass
  {
   Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   TEXTURE2D(_Field); SAMPLER(sampler_Field);
   CBUFFER_START(UnityPerMaterial)
   float4 _Dimensions;
   float4 _BaseMap_ST;
   CBUFFER_END
   struct Input {float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;float2 baked:TEXCOORD1;};
   struct Vary {float4 clip:SV_POSITION;float2 uv:TEXCOORD0;float3 normal:TEXCOORD1;float3 ws:TEXCOORD2;float3 lightFog:TEXCOORD3;float3 local:TEXCOORD4;};
   Vary vert(Input v)
   {
    Vary o;o.local=float3(-v.vertex.x,v.vertex.y,-v.vertex.z);o.ws=TransformObjectToWorld(v.vertex.xyz);o.clip=TransformWorldToHClip(o.ws);
    o.uv=v.uv;o.normal=TransformObjectToWorldNormal(v.normal);
    o.lightFog=float3(v.baked,ComputeFogFactor(o.clip.z));return o;
   }
   half4 frag(Vary i):SV_Target
   {
    half3 color=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
    half3 n=normalize(i.normal);
    half3 eye=SafeNormalize(GetWorldSpaceViewDir(i.ws));
    half key=dot(n,normalize(half3(.43,.82,-.36)));
    half3 indirect=lerp(half3(.64,.71,.81),half3(1.19,1.12,1.02),saturate(.58+key*.59));
    half3 lit=color*indirect*max(.36,i.lightFog.x);
    float2 uv=float2(.5+i.local.x/_Dimensions.x,i.local.z/_Dimensions.y);
    half2 bakedFloor=SAMPLE_TEXTURE2D(_Field,sampler_Field,uv).rg;
    half f=step(3.98,i.local.y)*step(1.5,_Dimensions.z);
    half floorLight=lerp(bakedFloor.r,bakedFloor.g,f);
    half contact=saturate(1-abs(i.local.y-4.05*f)*1.94)*step(.001,uv.y)*step(uv.y,.999);
    lit*=lerp(1,.315+.884*floorLight,contact);
    // Retain the baked ambient field. Only direct sunlight entering an opening
    // receives the main shadow map, with one nearby warm fill in occupied bays.
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.ws));
    half direct=saturate(dot(n,sun.direction))*sun.shadowAttenuation;
    lit*=.93h;
    lit+=color*min(sun.color,half3(1.4,1.4,1.4))*direct*.178h;
    #if defined(_ADDITIONAL_LIGHTS)
        int count=GetAdditionalLightsCount();
        for(int k=0;k<count;k++)
        {
            Light fill=GetAdditionalLight((uint)k,i.ws);
            half falloff=min(1.0h,fill.distanceAttenuation);
            lit+=color*fill.color*falloff*saturate(dot(n,fill.direction))*.37h;
        }
    #endif
    half3 refl=reflect(-eye,n);
    half spec=pow(saturate(dot(refl,normalize(half3(-.21,.91,.32)))),22);
    lit+=half3(.065,.057,.045)*spec*(.26+.74*floorLight);
    half rim=pow(1-saturate(dot(eye,n)),3);
    half3 env=GlossyEnvironmentReflection(refl,.47h,.75h);
    lit+=min(env,half3(1,1,1))*(.019h+.041h*rim);
    lit+=.017h*rim;
    lit+=i.lightFog.y*half3(1.13,1.04,.92);
    return half4(MixFog(lit,i.lightFog.z),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
