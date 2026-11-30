Shader "Asakusa/Rail Lit"
{
 Properties {
  _BaseMap("Albedo atlas",2D)="white"{} _SignMap("Station signs",2D)="white"{}
  _Relief("Surface relief",2D)="bump"{} _Kind("Surface class",Float)=0
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Cull Off
  Pass {
   Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile _ _ADDITIONAL_LIGHTS
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   TEXTURE2D(_SignMap); SAMPLER(sampler_SignMap);
   TEXTURE2D(_Relief); SAMPLER(sampler_Relief);
   CBUFFER_START(UnityPerMaterial)
   float4 _BaseMap_ST; float _Kind;
   CBUFFER_END
   float4 _RailMotion;
   float _Stride;
   struct Attr {float3 p:POSITION;half3 n:NORMAL;half4 c:COLOR;float2 uv:TEXCOORD0;float4 motion:TEXCOORD1;};
   struct Var {float4 p:SV_POSITION;float3 ws:TEXCOORD0;half3 n:TEXCOORD1;half4 c:COLOR;float2 uv:TEXCOORD2;float4 aux:TEXCOORD3;half fog:TEXCOORD4;};
   Var vert(Attr v){
     Var o=(Var)0;
     if(_Kind<3.5){
       if(abs(v.motion.x)>.1)v.p.z+=v.motion.y*(v.motion.x>0?_RailMotion.x:_RailMotion.y);
       if(v.motion.z>0){float sn,cs;sincos(_RailMotion.z,sn,cs); float2 a=v.p.yz-v.motion.zw;v.p.yz=v.motion.zw+float2(cs*a.x+sn*a.y,-sn*a.x+cs*a.y);}
       if(v.motion.z<-.5){v.p.z+=v.motion.w*_Stride*.225;v.p.y+=max(0.,v.motion.w*_Stride)*.063;}
     }
     o.ws=TransformObjectToWorld(v.p);o.p=TransformWorldToHClip(o.ws);o.n=TransformObjectToWorldNormal(v.n);
     o.c=v.c;o.uv=v.uv;o.aux=v.motion;o.fog=ComputeFogFactor(o.p.z);return o;
   }
   half4 frag(Var i,bool front:SV_IsFrontFace):SV_Target{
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
     }else if(_Kind>.5&&_Kind<1.5){ emission=color*2.; }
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
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}
