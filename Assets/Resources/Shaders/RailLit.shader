Shader "Asakusa/Rail Lit"
{
 Properties {
  _BaseMap("Albedo atlas",2D)="white"{} _SignMap("Station signs",2D)="white"{}
  _Relief("Surface relief",2D)="bump"{} _Kind("Surface class",Float)=0
  _LampRole("Lamp circuit", Float)=0
  _Tint("Stock tint",Color)=(1,1,1,1)
  _MaskCut("Cutout",Float)=0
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
   #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
   #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #define _CLEARCOAT 1
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   TEXTURE2D(_SignMap); SAMPLER(sampler_SignMap);
   TEXTURE2D(_Relief); SAMPLER(sampler_Relief);
   #include "RailGeometry.hlsl"
   #include "RailFinish.hlsl"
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
     float3 n=SafeNormalize(i.n);
     float3 toEye=SafeNormalize(GetCameraPositionWS()-i.ws);
     if(dot(n,toEye)<0)n=-n;
     half occlusion=1, coat=0; float3 bounced=0;
     if(_Kind>6.5){
        color=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
        half3 raw=SAMPLE_TEXTURE2D(_Relief,sampler_Relief,i.uv).rgb*2.-1.;
        half3 arm=SAMPLE_TEXTURE2D(_SignMap,sampler_SignMap,i.uv).rgb;
        float3 e1=cross(ddy(i.ws),n),e2=cross(n,ddx(i.ws));
        float3 tang=SafeNormalize(e1*ddx(i.uv.x)+e2*ddy(i.uv.x));
        float3 bit=SafeNormalize(e1*ddx(i.uv.y)+e2*ddy(i.uv.y));
        n=SafeNormalize(n+tang*raw.x+bit*raw.y);
        metal=arm.b;occlusion=arm.r;smooth=1.-arm.g;
        if(i.c.a<.5){
            if(_LampRole==6){ color=half3(.84,.79,.64);emission=color*3.4; }
            else color=half3(.024,.033,.04);
            smooth=.84;metal=.13;
        }
     }else if(_Kind>5.5){
        float2 clothUV=RailPlanar(i.ws,n)*2;
        float2 tex=RailTile(6,clothUV);
        half3 cloth=SAMPLE_TEXTURE2D_GRAD(_ScanDiffuse,sampler_ScanDiffuse,tex,ddx(clothUV)*RailScale,ddy(clothUV)*RailScale).rgb;
        color*=lerp(1,.5+3.4*cloth.g,.55*saturate(1.-abs(n.y)));
        metal=0;smooth=.21;
     }else if(_Kind>4.5){
        half4 base=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv)*_Tint;
        clip(base.a-_MaskCut);color=base.rgb;metal=.14;smooth=.64;coat=.91;
     }else if(_Kind>3.5){
        float id=round(i.aux.x);float level=i.aux.y;
        if(id>=32){
          float t=id-32;float2 cell=float2(fmod(t,4),15-floor(t/4));float2 uv=(cell+clamp(i.uv,.003,.997))/float2(4,16);
          color*=SAMPLE_TEXTURE2D(_SignMap,sampler_SignMap,uv).rgb;
          emission=color*(i.aux.w>.5?.41:.23);
        }else{
          float2 cell=float2(fmod(id,4),3-floor(id/4));float2 uv=(cell+.007+frac(i.uv)*.986)/4;
          float2 dx=ddx(i.uv)*.2465,dy=ddy(i.uv)*.2465;
          color*=SAMPLE_TEXTURE2D_GRAD(_BaseMap,sampler_BaseMap,uv,dx,dy).rgb;
          if(id==1||id==2||id==3||id==4||id==6||id==7||id==8||id==9){
             int page=id==1?1:id==2?2:id==3?3:id==4||id==6?4:id==8?5:id==9?0:7;
             float3 scan=RailScan(page,i.uv,i.ws,n,toEye,occlusion,smooth,metal);
             color*=lerp(1.,scan,id==8?.38:.86);
          }else{metal=0;smooth=.27;}
          if(i.aux.w>.5){
             if(id==15){coat=.45;smooth=.49;metal=.045;}
             if(id==6 || id==4){smooth=lerp(smooth,.36,.58);metal=.01;}
             if(id==8){metal=.67;smooth=clamp(smooth,.29,.68);}
             if(id==5){
                float2 d=frac(i.uv*5.)-.5;
                float dots=1.-smoothstep(.21,.27,length(d));
                color*=.92+.135*dots;
                n=SafeNormalize(n+dots*float3(d.x,0,d.y)*.38);
             }
          }
          bounced=i.aux.z*float3(1.,.963,.913);
          emission=color*(level*level*.15+smoothstep(1.08,1.5,level)*3.);
        }

     }else if(_Kind>.5&&_Kind<1.5){
        // Role 2 combines upper, unlit lenses and lower tail markers in one mesh.
        half drive=1;
        if (_LampRole==1) drive=_RailLightLevels.x;
        if (_LampRole==2) drive=(color.r>color.g*3)?_RailLightLevels.y:0.;
        if (_LampRole==3) drive=_RailLightLevels.z;
        if (_LampRole==4){color=lerp(half3(.222,.216,.181),half3(.94,.95,.82),saturate(_RailLightLevels.x));drive=_RailLightLevels.x*smoothstep(.3,.92,abs(dot(n,TransformObjectToWorldDir(float3(0,0,1)))));}
        if (_LampRole==5){color=lerp(half3(.056,.021,.026),half3(.65,.019,.016),_RailLightLevels.y);drive=_RailLightLevels.y;}
        if (_LampRole>0 && _LampRole<4) color*=lerp(.17,1.,saturate(drive));
        emission=color*drive*(_LampRole==0?2.:3.8);
        smooth=_LampRole==3?.35:.74;
     }
     else if(_Kind>1.5){color*=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;metal=.03;smooth=.42;}
     else{half paint=saturate((color.r-max(color.g,color.b))*4.);smooth=lerp(.4,.72,paint);emission=color*.045;}
     if(_Kind<.5||(_Kind>1.5&&_Kind<3.5)||(_Kind>4.5&&_Kind<5.5)){
        half lacquer=saturate((color.r-max(color.g,color.b))*5.);
        coat=max(coat,lacquer*.94);
        if(coat>.03){
           float3 local=TransformWorldToObject(i.ws);
           float3 noisePoint=local*510.;
           float glint=RailHash(floor(noisePoint));
           float lodWeight=1-smoothstep(.8,3.6,length(fwidth(noisePoint)));
           float fine=smoothstep(.69,.99,glint)*lodWeight;
           color*=1.+coat*(fine*.18-.012);
           smooth=lerp(smooth,.65+.19*fine,coat);
           metal=lerp(metal,.19+.24*fine,coat);
        }
     }
     if(_Kind>3.5&&_Kind<4.5 && i.aux.x==8){
        float3 axis=SafeNormalize(cross(n,abs(n.y)>.95?float3(1,0,0):float3(0,1,0)));
        float3 anis=SafeNormalize(cross(cross(toEye,axis),axis));
        n=SafeNormalize(n-anis*.12);
     }
     InputData d=(InputData)0;d.positionWS=i.ws;d.normalWS=n;d.viewDirectionWS=toEye;
     d.shadowCoord=TransformWorldToShadowCoord(i.ws);d.bakedGI=SampleSH(n)+bounced;d.shadowMask=1;
     d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.p);
     SurfaceData surf=(SurfaceData)0;surf.albedo=color;surf.metallic=metal;surf.smoothness=smooth;surf.clearCoatMask=coat;surf.clearCoatSmoothness=.91h;surf.occlusion=occlusion;surf.alpha=1;surf.emission=emission;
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
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   struct SA { float3 p:POSITION; float3 n:NORMAL; float4 motion:TEXCOORD1; float2 uv:TEXCOORD0; };
   float4 shadowVert(SA v,out float2 tex:TEXCOORD0):SV_POSITION {
     tex=v.uv;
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
   half4 shadowFrag(float2 tex:TEXCOORD0):SV_Target { if(_MaskCut>0)clip(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,tex).a-_MaskCut);return 0; }
   ENDHLSL
  }
  Pass {
   Name "RailDepthOnly"
   Tags {"LightMode"="DepthOnly"}
   ZWrite On ColorMask R
   HLSLPROGRAM
   #pragma vertex depthVert
   #pragma fragment depthFrag
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "RailGeometry.hlsl"
   TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
   float4 depthVert(float3 p:POSITION, float3 n:NORMAL, float2 uv:TEXCOORD0, float4 motion:TEXCOORD1,out float2 tex:TEXCOORD0):SV_POSITION{
       ApplyRailPose(p,n,motion);tex=uv;
       return TransformObjectToHClip(p);
   }
   half4 depthFrag(float2 uv:TEXCOORD0,float4 p:SV_POSITION):SV_Target{
       if(_MaskCut>0)clip(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).a-_MaskCut);
       return p.zzzz;
   }
   ENDHLSL
  }
 }
}
