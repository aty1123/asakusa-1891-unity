Shader "Asakusa/Rail Glass"{
 SubShader{
  Tags{"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
  ZWrite Off Blend SrcAlpha OneMinusSrcAlpha Cull Off
  Pass{
   Name "RailGlassForward"
   HLSLPROGRAM
   #pragma target 3.5
   #pragma multi_compile _ _FORWARD_PLUS
   #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
   #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   float4 _RailMotion;
   struct A{float3 p:POSITION;float3 n:NORMAL;float4 m:TEXCOORD1;};
   struct V{float4 p:SV_POSITION;float3 ws:TEXCOORD0;float3 n:TEXCOORD1;};
   V vert(A v){V o;v.p.z+=v.m.y*(v.m.x>0?_RailMotion.x:_RailMotion.y);o.ws=TransformObjectToWorld(v.p);o.p=TransformWorldToHClip(o.ws);o.n=TransformObjectToWorldNormal(v.n);return o;}
   half4 frag(V i):SV_Target {
     float3 v=SafeNormalize(GetCameraPositionWS()-i.ws);
     float3 n=normalize(i.n);
     half fresnel=.043h+.957h*pow(1-saturate(abs(dot(v,n))),5);
     half3 reflected=GlossyEnvironmentReflection(reflect(-v,n),i.ws,.14h,1.h,GetNormalizedScreenSpaceUV(i.p));
     half a=.10h+.75h*fresnel;
     return half4((half3(.035,.067,.072)*.10h+reflected*fresnel)/a,a);
   }
   ENDHLSL
  }
 }
}
