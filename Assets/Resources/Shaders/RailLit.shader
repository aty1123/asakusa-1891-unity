Shader "Asakusa/Rail Lit"
{
 Properties {
  _BaseMap("Albedo atlas",2D)="white"{} _SignMap("Station signs",2D)="white"{}
  _WayMap("Column & detail atlas",2D)="white"{} _DeckMap("Station deck irradiance",2D)="white"{}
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
   TEXTURE2D(_WayMap); TEXTURE2D(_DeckMap);
   TEXTURE2D(_SignMap); SAMPLER(sampler_SignMap);
   TEXTURE2D(_Relief); SAMPLER(sampler_Relief);
   #include "RailGeometry.hlsl"
   #include "RailFinish.hlsl"
   struct Attr {float3 p:POSITION;half3 n:NORMAL;half4 c:COLOR;float2 uv:TEXCOORD0;float4 motion:TEXCOORD1;float2 deck:TEXCOORD2;};
   struct Var {float4 p:SV_POSITION;float3 ws:TEXCOORD0;half3 n:TEXCOORD1;half4 c:COLOR;float2 uv:TEXCOORD2;float4 aux:TEXCOORD3;half fog:TEXCOORD4;float2 deck:TEXCOORD5;};
   Var vert(Attr v){
     Var o=(Var)0;
     float3 normalOS=v.n; ApplyRailPose(v.p,normalOS,v.motion);
     o.ws=TransformObjectToWorld(v.p);o.p=TransformWorldToHClip(o.ws);o.n=TransformObjectToWorldNormal(normalOS);
     o.c=v.c;o.uv=v.uv;
     o.aux=v.motion.y < -31.5 ? float4(v.motion.x,0.,.06,0.) : v.motion;o.deck=v.deck;o.fog=ComputeFogFactor(o.p.z);return o;
   }
   half4 frag(Var i):SV_Target{
     half3 color=i.c.rgb;half metal=.12h;half smooth=.55h;half3 emission=0;
     float3 n=SafeNormalize(i.n);
     float3 toEye=SafeNormalize(GetCameraPositionWS()-i.ws);
     if(dot(n,toEye)<0)n=-n;
     half occlusion=1, coat=0; float3 bounced=0;
     if(_Kind>7.5){
        half3 lcd=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
        return half4(MixFog(lcd*1.21,i.fog),1.);
     }else if(_Kind>6.5){
        color=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
        half3 raw=SAMPLE_TEXTURE2D(_Relief,sampler_Relief,i.uv).rgb*2.-1.;
        half3 arm=SAMPLE_TEXTURE2D(_SignMap,sampler_SignMap,i.uv).rgb;
        float3 e1=cross(ddy(i.ws),n),e2=cross(n,ddx(i.ws));
        float3 tang=SafeNormalize(e1*ddx(i.uv.x)+e2*ddy(i.uv.x));
        float3 bit=SafeNormalize(e1*ddx(i.uv.y)+e2*ddy(i.uv.y));
        n=SafeNormalize(n+tang*raw.x+bit*raw.y);
        metal=arm.b;occlusion=arm.r;smooth=1.-arm.g;
        if(i.c.a<.5){
            if(_LampRole==6){ color=half3(.87,.876,.884);emission=color*3.4; }
            else color=half3(.024,.033,.04);
            smooth=.84;metal=.13;
        }
     }else if(_Kind>5.5){
        // The portrait is bound only to front-facing garment and skin UVs.
        // Rear surfaces use their own vertex albedo. Cloth weave stays in bind pose.
        float2 clothUV=i.uv;
        half3 albedo=SAMPLE_TEXTURE2D_LOD(_BaseMap,sampler_BaseMap,clothUV,0).rgb;
        half rb=max(albedo.r,albedo.b);
        half key=smoothstep(.002,.018,albedo.g-rb*1.105);
        albedo.g=min(albedo.g,rb*1.06);
        color=lerp(color,albedo,i.c.a*(1.-key));
        metal=0;smooth=.23;occlusion=.96;
     }else if(_Kind>4.5){
        half4 base=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv)*_Tint;
        clip(base.a-_MaskCut);color=base.rgb;metal=.035;smooth=.40;coat=.05;
     }else if(_Kind>3.5){
        float id=round(i.aux.x);float level=i.aux.y;
        if(id>=96){
          float indexWay=id-96;
          float2 cellWay=float2(fmod(indexWay,8),3-floor(indexWay/8));
          float2 uvWay=(cellWay+clamp(i.uv,.006,.994))/float2(8,4);
          color*=SAMPLE_TEXTURE2D(_WayMap,sampler_SignMap,uvWay).rgb;
          emission=color*.156;metal=.015;smooth=.39;
        }else if(id>=32){
          float t=id-32;float2 cell=float2(fmod(t,4),15-floor(t/4));float2 uv=(cell+clamp(i.uv,.003,.997))/float2(4,16);
          color*=SAMPLE_TEXTURE2D(_SignMap,sampler_SignMap,uv).rgb;
          emission=color*(i.aux.w>.5?.255:.19);
        }else{
          float3 w=TransformWorldToObject(i.ws);
          half luma=dot(color,half3(.2126,.7152,.0722));
          half sat=(max(max(color.r,color.g),color.b)-min(min(color.r,color.g),color.b))/max(.015,luma);
          if(id==1||id==2||id==3||id==4||id==6||id==7||id==9||id==20||level>1.05)
             color=lerp(color,luma.xxx,(1.-smoothstep(.24,.52,sat))*.94);
          metal=0;smooth=.28;
          // A single material, at a physical scale, per surface.
          if(id==23||id==24){
             // Cast invert and removable covers. Physical UVs on each chamfer, no ballast map.
             float2 shift=frac(_BedSeed.xy+_BedSeed.zz);
             float2 basis=i.uv*(id==24?.98:.69)+shift;
             float3 scan=RailScan(2,basis,i.ws,n,toEye,occlusion,smooth,metal);
             float2 dirtUV=w.xz*float2(.54,.195)+shift;
             float dust=SAMPLE_TEXTURE2D_GRAD(_ScanDiffuse,sampler_ScanDiffuse,RailTile(2,dirtUV),
                 RailFoot(ddx(dirtUV)*RailScale),RailFoot(ddy(dirtUV)*RailScale)).g;
             float runoff=(1.-smoothstep(.07,.34,abs(abs(w.x)-.725)));
             float trace=smoothstep(.18,.51,dust);
             float film=(.48+.52*trace)*runoff;
             color*=lerp(1.,scan,id==24?.38:.46)*(.91+.14*trace)*(1.-.28*film);
             smooth=clamp(.15+.29*smooth+film*.095,.14,.4);
             occlusion*=.93-.14*runoff;
             metal=0.;
          }else if(id==25||id==26||id==27||id==28||id==29){
             // Aged case paint, warning enamel, ceramic cover, column jacket, timber.
             metal=id==25?.22:id==28?.065:0.;
             smooth=id==25?.37:id==26?.39:id==27?.32:id==28?.46:.19;
             coat=id==28?.14:id==26?.08:0.;
             if(id==28) color=lerp(color,luma.xxx,.87);
             if(id==29){
                float2 fibres=float2(w.x*.27,w.z*9.);
                float grain=SAMPLE_TEXTURE2D_GRAD(_ScanDiffuse,sampler_ScanDiffuse,RailTile(2,fibres),
                    RailFoot(ddx(fibres)*RailScale),RailFoot(ddy(fibres)*RailScale)).g;
                color*=.85+.28*grain;
             }
          }else if(id==1||id==2||id==9||id==20||id==19){
             int page=id==1?1:id==19?5:2;
             float2 basis=id==20?i.uv*2.2:id==19?i.uv*2.:i.uv;
             float3 scan=RailScan(page,basis,i.ws,n,toEye,occlusion,smooth,metal);
             color*=lerp(1.,scan,id==1?.92:id==9?.28:id==19?.67:.55);
             if(id==1){color*=.68;smooth=clamp(smooth,.12,.32);}
             if(id==19){metal=.33;smooth=clamp(smooth,.18,.42);}
             if(id==2||id==9||id==20){
                smooth=clamp(smooth,.13,.32);
                float2 wallUV=float2(dot(w.xz,float2(.76,.89)),w.y);
                float stains=SAMPLE_TEXTURE2D(_Relief,sampler_Relief,frac(wallUV*float2(.39,.044))).g;
                float damp=(1.-smoothstep(.28,1.98,w.y+.57*stains))*smoothstep(.29,.72,stains);
                color*=1.-.21*damp;smooth=lerp(smooth,.46,damp);
             }
          }else if(id==3||id==4||id==6||id==7){
             // Analytic, filtered grout. No second tile scan over a conflicting grid.
             float2 grid=i.uv*(id==3?float2(1.667,1.667):id==6?float2(8.,5.):id==4?float2(1.7,3.3):float2(.6,3.));
             float2 f=max(fwidth(grid),float2(.0001,.0001));
             float2 edge=.5-abs(frac(grid)-.5);
             float2 seam=(1.-smoothstep(.004-f*.5,.012+f*.5,edge))*(1.-smoothstep(.18,.68,f));
             float mortar=max(seam.x,seam.y);
             float grain=RailHash(float3(floor(grid),id))-.5;
             float variation=1.-smoothstep(.23,.83,max(f.x,f.y));
             float2 grainUV=RailTile(2,i.uv);
             float tone=SAMPLE_TEXTURE2D_GRAD(_ScanDiffuse,sampler_ScanDiffuse,grainUV,RailFoot(ddx(i.uv)*RailScale),RailFoot(ddy(i.uv)*RailScale)).g;
             color*=1.+grain*(id==3?.061:.023)*variation+(tone-.37)*(id==3?.17:.033);
             color*=1.-mortar*(id==3?.49:.37);
             smooth=lerp(id==3?.32:.43,.17,mortar);occlusion=1.-mortar*.23;
             coat=id==6?.16:0.;
          }else if(id==8){
             float paint=saturate(sat*2.7);
             metal=lerp(.41,.028,paint);smooth=lerp(.375,.43,paint);coat=.09*paint;
          }
          else if(id==5||id==16){smooth=id==16?.42:.31;occlusion=id==16?1.:.94;}
          else if(id==15){coat=.18;smooth=.44;metal=.035;}
          else if(id==17){
             float2 rockUV=RailPlanar(w,n)*3.8;
             float tone=SAMPLE_TEXTURE2D_GRAD(_ScanDiffuse,sampler_ScanDiffuse,RailTile(2,rockUV),RailFoot(ddx(rockUV)*RailScale),RailFoot(ddy(rockUV)*RailScale)).g;
             color*=clamp(.71+.78*tone,.64,1.23);
             smooth=.19;occlusion=lerp(.63,1.,smoothstep(.001,.035,w.y));
          }
          else if(id==18||id==21){
             metal=id==18?.83:.66;smooth=id==18?.63:.38;
             if(id==18){
                 float band=abs(abs(w.x)-.75);
                 float wear=1.-smoothstep(.011,.028,band);
                 float lineWidth=max(.00004,fwidth(band));
                 float stria=.5+.5*cos(band*6900.)*(1.-smoothstep(.00016,.00086,lineWidth));
                 color*=.73+.24*wear+.04*stria;
                 smooth=.45+.229*wear+.032*stria;
             }
          }
          else if(id==22){smooth=.24;metal=0.;}
          half deckShadow=1;
          if(i.deck.x>.0001 && i.aux.w>.5){
             deckShadow=SAMPLE_TEXTURE2D(_DeckMap,sampler_SignMap,i.deck).r;
             occlusion*=lerp(1.,deckShadow,.54);color*=lerp(1.,deckShadow,.29);
             smooth=lerp(smooth,.43,.38);
          }
          bounced=i.aux.z*lerp(float3(.86,.89,.93),float3(.987,.994,1.),saturate(i.aux.z*4))*deckShadow;
          if(_LampRole==8) bounced+=float3(.97,.985,1.)*.035*saturate(n.y);
          emission=color*(level*level*(i.aux.w>.5?.005:.052)+smoothstep(1.08,1.5,level)*4.55);
        }

     }else if(_Kind>.5&&_Kind<1.5){
        // Role 2 combines upper, unlit lenses and lower tail markers in one mesh.
        half drive=1;
        if (_LampRole==1) drive=_RailLightLevels.x;
        if (_LampRole==2) drive=(color.r>color.g*3)?_RailLightLevels.y:0.;
        if (_LampRole==3) drive=_RailLightLevels.z;
        if (_LampRole==4 || _LampRole==7){
           half lens=smoothstep(.77,.89,i.uv.y);
           half trim=smoothstep(.18,.40,i.uv.y)*(1.-lens);
           half power=_LampRole==4?saturate(_RailLightLevels.x):0.;
           color=lerp(half3(.012,.015,.018),half3(.31,.34,.36),trim);
           color=lerp(color,lerp(half3(.11,.13,.15),half3(.97,.968,.929),power),lens);
           metal=trim*.78;coat=lens*.5;
           drive=power*lens;
        }
        if (_LampRole==5){color=lerp(half3(.056,.021,.026),half3(.65,.019,.016),_RailLightLevels.y);drive=_RailLightLevels.y;}
        if (_LampRole>0 && _LampRole<4) color*=lerp(.17,1.,saturate(drive));
        emission=color*drive*(_LampRole==0?2.:3.8);
        smooth=_LampRole==3?.35:.74;
     }
     else if(_Kind>1.5){color*=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;metal=.03;smooth=.42;}
     else{half paint=saturate((color.r-max(color.g,color.b))*4.);smooth=lerp(.4,.72,paint);emission=color*.045;}
     if(_Kind<.5||(_Kind>1.5&&_Kind<3.5)||(_Kind>4.5&&_Kind<5.5)){
        half lacquer=saturate((color.r-max(color.g,color.b))*5.);
        coat=max(coat,lacquer*.61);
        if(coat>.03){
           float3 local=TransformWorldToObject(i.ws);
           float3 noisePoint=local*510.;
           float glint=RailHash(floor(noisePoint));
           float lodWeight=1-smoothstep(.8,3.6,length(fwidth(noisePoint)));
           float fine=smoothstep(.69,.99,glint)*lodWeight;
           color*=1.+coat*(fine*.18-.012);
           smooth=lerp(smooth,.59+.13*fine,coat);
           metal=lerp(metal,.045+.08*fine,coat);
        }
     }
     if(_Kind>3.5&&_Kind<4.5 && (i.aux.x==18||(i.aux.x==8&&metal>.24))){
        float3 axis=SafeNormalize(cross(n,abs(n.y)>.95?float3(1,0,0):float3(0,1,0)));
        float3 anis=SafeNormalize(cross(cross(toEye,axis),axis));
        n=SafeNormalize(n-anis*.12);
     }
     if(_Kind<3.5||_Kind>4.5)
        bounced+=float3(.97,.987,1.)*_PlatformFill*(.115+.060*saturate(n.y));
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
