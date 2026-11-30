Shader "Asakusa/Rail Glass"{
 SubShader{
  Tags{"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
  ZWrite Off Blend SrcAlpha OneMinusSrcAlpha Cull Off
  Pass{
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float4 _RailMotion;
   struct A{float3 p:POSITION;float3 n:NORMAL;float4 m:TEXCOORD1;};
   struct V{float4 p:SV_POSITION;float3 ws:TEXCOORD0;float3 n:TEXCOORD1;};
   V vert(A v){V o;v.p.z+=v.m.y*(v.m.x>0?_RailMotion.x:_RailMotion.y);o.ws=TransformObjectToWorld(v.p);o.p=TransformWorldToHClip(o.ws);o.n=TransformObjectToWorldNormal(v.n);return o;}
   half4 frag(V i):SV_Target{half f=pow(1.-abs(dot(normalize(GetCameraPositionWS()-i.ws),normalize(i.n))),3.);return half4(lerp(half3(.055,.10,.10),half3(.41,.49,.49),f),.11+f*.52);}
   ENDHLSL
  }
 }
}
