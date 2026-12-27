Shader "Asakusa/Depth and air"
{
 SubShader {
  Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-90" "RenderType"="Transparent"}
  Pass {
   Name "RailAirForward"
   Blend One OneMinusSrcAlpha
   ColorMask RGB
   ZWrite Off ZTest Always Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
   float4 _LampOrigin, _LampVector, _SmokeOrigin, _Atmosphere;
   float3 _LampRight;
   float4 vert(float3 p:POSITION):SV_POSITION {return float4(p.xy,UNITY_NEAR_CLIP_VALUE,1);}
   float noise(float3 x){
      float3 p=floor(x);float3 f=frac(x);f=f*f*(3.-2.*f);
      float seed=dot(p,float3(1.,53.,127.));
      float4 a=frac(sin(seed+float4(0,1,53,54))*15731.7);
      float4 b=frac(sin(seed+float4(127,128,180,181))*15731.7);
      float4 c=lerp(a,b,f.z);
      return lerp(lerp(c.x,c.y,f.x),lerp(c.z,c.w,f.x),f.y);
   }
   half4 frag(float4 clipPos:SV_POSITION):SV_Target{
       float2 uv=GetNormalizedScreenSpaceUV(clipPos);
       float depth=SampleSceneDepth(uv);
       float d=LinearEyeDepth(depth,_ZBufferParams);
       #if !UNITY_REVERSED_Z
       depth=lerp(UNITY_NEAR_CLIP_VALUE,1.,depth);
       #endif
       float3 hit=ComputeWorldSpacePosition(uv,depth,UNITY_MATRIX_I_VP);
       float3 origin=GetCameraPositionWS(),rd=SafeNormalize(hit-origin);
       float len=distance(hit,origin);
       float occl=0;
       if(d<48 && _Atmosphere.x>.001){
          float rot=frac(52.982*frac(dot(floor(clipPos.xy),float2(.06711,.00584))))*6.283;
          float2 u=float2(cos(rot),sin(rot));
          float2 rscale=min(.042,.28/max(.3,d))*float2(_ScaledScreenParams.y/_ScaledScreenParams.x,1.);
          [unroll] for(int j=0;j<6;j++){
              float2 offset=u*rscale*((j+.9)/6.);
              float hi=LinearEyeDepth(SampleSceneDepth(uv+offset),_ZBufferParams);
              float lo=LinearEyeDepth(SampleSceneDepth(uv-offset),_ZBufferParams);
              float lift=d-.5*(hi+lo);
              occl+=saturate((lift-.009)*13.)*saturate(1.-max(abs(hi-d),abs(lo-d))*1.8);
              u=mul(float2x2(.825,-.565,.565,.825),u);
          }
          occl*=.078*_Atmosphere.x*(1.-smoothstep(14.,48.,d));
       }
       float scatter=0,soot=0;
       float jitter=frac(52.982*frac(dot(floor(clipPos.xy),float2(.06711,.00584))));
       if(_Atmosphere.y>.001 && (_LampOrigin.w>.001 || _SmokeOrigin.w>.001)){
          float extent=min(64.,len);
          [loop]for(int k=0;k<32;k++){
              float t=(k+jitter)/32.;
              float3 p=origin+rd*(extent*t*t);
              float3 l=p-_LampOrigin.xyz;
              float z=dot(l,_LampVector.xyz);
              float stepLen=extent*(2.*t+.03125)/32.;
              if(z>0. && z<61.){
                 float radius=.085+z*_LampVector.w;
                 float3 offset=l-_LampVector.xyz*z;
                 float across=dot(offset,_LampRight);
                 float base2=max(0.,dot(offset,offset)-across*across);
                 float2 x=across+float2(-1.055,1.055);
                 float2 rho=(base2+x*x)/(radius*radius);
                 float2 falloff=saturate(1.-rho);
                 scatter+=dot(falloff,falloff)*stepLen/(1.+.023*z*z)*smoothstep(0.,1.4,z)*(1.-smoothstep(38.,61.,z));
              }
              if(_SmokeOrigin.w>0.){
                 float3 a=p-_SmokeOrigin.xyz;
                 float strength=saturate(1.-dot(a,a)*.050);
                 if(strength>0.)soot+=stepLen*strength*noise(a*1.2-float3(.1,.94,.14)*_Time.y)*_SmokeOrigin.w;
              }
          }
       }
       float alpha=saturate(soot*.21*_Atmosphere.y);
       float3 light=float3(1.,.965,.909)*scatter*_LampOrigin.w*_Atmosphere.y*.009;
       return half4(light+alpha*float3(.15,.16,.175),saturate(occl+alpha));
   }
   ENDHLSL
  }
 }
}
