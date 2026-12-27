#ifndef ASAKUSA_RAIL_GEOMETRY
#define ASAKUSA_RAIL_GEOMETRY
CBUFFER_START(UnityPerMaterial)
float4 _BaseMap_ST;
float4 _Tint;
float _MaskCut;
float _Kind;
float _LampRole;
CBUFFER_END
float4 _RailMotion;
float4 _RailLightLevels;
float _Stride;

void ApplyRailPose(inout float3 p, inout float3 n, float4 motion)
{
    if (_Kind >= 3.5 && abs(_Kind-6.)>.25) return;
    if (abs(motion.x) > .1)
        p.z += motion.y * (motion.x > 0 ? _RailMotion.x : _RailMotion.y);
    if (motion.z > 0){
        float sn, cs;
        sincos(_RailMotion.z,sn,cs);
        float2x2 wheel=float2x2(cs,sn,-sn,cs);
        p.yz=motion.zw+mul(wheel,p.yz-motion.zw);
        n.yz=mul(wheel,n.yz);
    }
    if (motion.z < -.5){
        p.z += motion.w*_Stride*.225;
        p.y += max(0.,motion.w*_Stride)*.063;
    }
}
#endif
