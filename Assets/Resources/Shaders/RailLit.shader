Shader "Asakusa/Rail Lit"
{
 Properties {
  _BaseMap("Albedo atlas",2D)="white"{} _SignMap("Station signs",2D)="white"{}
  _Relief("Surface relief",2D)="bump"{} _Kind("Surface class",Float)=0
  _LampRole("Lamp circuit", Float)=0
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Cull Off
  Pass {
   Tags {"LightMode"="UniversalForward"}
   Name "RailLitForward"
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile _ _ADDITIONAL_LIGHTS
   #pragma multi_compile _ _FORWARD_PLUS
   #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
   #pragma multi_compile_fragment _ _LIGHT_COOKIES
   #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
   #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   TEXTURE2D(_SignMap); SAMPLER(sampler_SignMap);
   TEXTURE2D(_Relief); SAMPLER(sampler_Relief);
   #include "RailGeometry.hlsl"
   struct Attr {float3 p:POSITION;half3 n:NORMAL;half4 c:COLOR;float2 uv:TEXCOORD0;float4 motion:TEXCOORD1;};
   struct Var {float4 p:SV_POSITION;float3 ws:TEXCOORD0;half3 n:TEXCOORD1;half4 c:COLOR;float2 uv:TEXCOORD2;float4 aux:TEXCOORD3;half fog:TEXCOORD4;};
   Var vert(Attr v){
     Var o=(Var)0;
     float3 normalOS=v.n; ApplyRailPose(v.p,normalOS,v.motion);
     o.ws=TransformObjectToWorld(v.p);o.p=TransformWorldToHClip(o.ws);o.n=TransformObjectToWorldNormal(normalOS);
     o.c=v.c;o.uv=v.uv;o.aux=v.motion;o.fog=ComputeFogFactor(o.p.z);return o;
   }
   half4 frag(Var i):SV_Target{
     half3 color=i.c.rgb;half metal=.12h;half smooth=.55h;half3 emission=0;
     float3 n=normalize(i.n);
     if(_Kind>3.5){
        float id=round(i.aux.x);float level=i.aux.y;
        if(id>=32){
          float t=id-32;float2 cell=float2(fmod(t,4),15-floor(t/4));float2 uv=(cell+clamp(i.uv,.003,.997))/float2(4,16);
          color*=SAMPLE_TEXTURE2D(_SignMap,sampler_SignMap,uv).rgb;
          emission=color*.23;
        }else{
          float2 cell=float2(fmod(id,4),3-floor(id/4));float2 uv=(cell+.007+frac(i.uv)*.986)/4;
          float2 dx=ddx(i.uv)*.2465,dy=ddy(i.uv)*.2465;
          color*=SAMPLE_TEXTURE2D_GRAD(_BaseMap,sampler_BaseMap,uv,dx,dy).rgb;
          if(id>=1&&id<=4){
            float3 dp1=ddx(i.ws),dp2=ddy(i.ws);float3 t=cross(dp2,n)*dx.x+cross(n,dp1)*dy.x;
            float3 b=cross(dp2,n)*dx.y+cross(n,dp1)*dy.y;
            float2 h=SAMPLE_TEXTURE2D_GRAD(_Relief,sampler_Relief,uv,dx,dy).xy*2.-1.;
            n=normalize(n+(t*h.x+b*h.y)*rsqrt(max(1e-10,max(dot(t,t),dot(b,b))))*.60);
          }
          emission=color*(level*level*.15+smoothstep(1.08,1.5,level)*3.);
        }
        metal=id==8?.72:0.;smooth=id==8?.76:(id==3?.54:.22);
     }else if(_Kind>.5&&_Kind<1.5){
        // Role 2 combines upper, unlit lenses and lower tail markers in one mesh.
        half drive=1;
        if (_LampRole==1) drive=_RailLightLevels.x;
        if (_LampRole==2) drive=(color.r>color.g*3)?_RailLightLevels.y:0.;
        if (_LampRole==3) drive=_RailLightLevels.z;
        if (_LampRole==4){color=lerp(half3(.222,.216,.181),half3(.94,.95,.82),saturate(_RailLightLevels.x));drive=_RailLightLevels.x;}
        if (_LampRole==5){color=lerp(half3(.056,.021,.026),half3(.65,.019,.016),_RailLightLevels.y);drive=_RailLightLevels.y;}
        if (_LampRole>0 && _LampRole<4) color*=lerp(.17,1.,saturate(drive));
        emission=color*drive*(_LampRole==0?2.:3.8);
        smooth=_LampRole==3?.35:.74;
     }
     else if(_Kind>1.5){color*=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;metal=.03;smooth=.42;}
     else{half paint=saturate((color.r-max(color.g,color.b))*4.);smooth=lerp(.4,.72,paint);emission=color*.045;}
     float3 toEye=SafeNormalize(GetCameraPositionWS()-i.ws);
     if(dot(n,toEye)<0)n=-n;
     InputData d=(InputData)0;d.positionWS=i.ws;d.normalWS=n;d.viewDirectionWS=toEye;
     d.shadowCoord=TransformWorldToShadowCoord(i.ws);d.bakedGI=SampleSH(n);d.shadowMask=1;
     d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.p);
     SurfaceData surf=(SurfaceData)0;surf.albedo=color;surf.metallic=metal;surf.smoothness=smooth;surf.occlusion=1;surf.alpha=1;surf.emission=emission;
     half4 lit=UniversalFragmentPBR(d,surf);lit.rgb=MixFog(lit.rgb,i.fog);return lit;
   }
   ENDHLSL
  }
  Pass {
   Name "RailShadowCaster"
   Tags {"LightMode"="ShadowCaster"}
   ZWrite On ZTest LEqual ColorMask 0
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex shadowVert
   #pragma fragment shadowFrag
   #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
   #include "RailGeometry.hlsl"
   float3 _LightDirection;
   float3 _LightPosition;
   struct SA { float3 p:POSITION; float3 n:NORMAL; float4 motion:TEXCOORD1; };
   float4 shadowVert(SA v):SV_POSITION {
     ApplyRailPose(v.p,v.n,v.motion);
     float3 ws=TransformObjectToWorld(v.p);
     #if _CASTING_PUNCTUAL_LIGHT_SHADOW
      float3 lightDir=normalize(_LightPosition-ws);
     #else
      float3 lightDir=_LightDirection;
     #endif
     float4 clip=TransformWorldToHClip(ApplyShadowBias(ws,TransformObjectToWorldNormal(v.n),lightDir));
     #if UNITY_REVERSED_Z
      clip.z=min(clip.z,clip.w*UNITY_NEAR_CLIP_VALUE);
     #else
      clip.z=max(clip.z,clip.w*UNITY_NEAR_CLIP_VALUE);
     #endif
     return clip;
   }
   half4 shadowFrag():SV_Target { return 0; }
   ENDHLSL
  }
 }
}
