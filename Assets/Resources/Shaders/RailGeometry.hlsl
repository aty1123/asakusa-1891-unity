#ifndef ASAKUSA_RAIL_GEOMETRY
#define ASAKUSA_RAIL_GEOMETRY
CBUFFER_START(UnityPerMaterial)
float4 _BaseMap_ST;
float4 _Tint;
float _MaskCut;
float _Kind;
float _LampRole;
float4 _BedA, _BedB, _BedC, _BedD, _BedSeed;
CBUFFER_END
float4 _RailMotion;
float4 _RailLightLevels;
float _Stride;
float4 _StrapResponse;

void ApplyRailPose(inout float3 p, inout float3 n, float4 motion)
{
    // All passes share the same guard, including depth and shadows.
    if (motion.y < -31.5 && (_Kind<.5 || abs(_Kind-4.)<.25)){
        float sn,cs;
        float scale=1.+.065*sin(motion.z*4.);
        sincos(_StrapResponse.x*scale,sn,cs);
        float2x2 arc=float2x2(cs,sn,-sn,cs);
        float2 pin=motion.wz;
        p.yz=pin+mul(arc,p.yz-pin);n.yz=mul(arc,n.yz);
        float2 crossPin=float2(sign(p.x)*(_Kind<.5?.73:.642),motion.w);
        sincos(_StrapResponse.y*scale,sn,cs);
        float2x2 lateral=float2x2(cs,sn,-sn,cs);
        p.xy=crossPin+mul(lateral,p.xy-crossPin);n.xy=mul(lateral,n.xy);
        return;
    }
    if (_LampRole>=7.5){
        float2 cell=p.xz*float2(_LampRole>8.5?2.857142857:.316455696,.25)+.5;
        p+=lerp(lerp(_BedA.xyz,_BedB.xyz,cell.y),lerp(_BedD.xyz,_BedC.xyz,cell.y),cell.x);
        return;
    }
    if (_LampRole >= 3.5) return;
    if (abs(_Kind-6.)<.25){
        // Bind-space hip/knee and shoulder/elbow pivots for the fitted passenger shells.
        float side=sign(motion.x), stride=side*_Stride;
        if(abs(motion.x)>.5){
            bool leg=abs(motion.x)<1.5;
            float sn,cs;
            float joint=(leg?.45:.18)*max(0.,stride)*(1.-smoothstep(-.09,.09,p.y-motion.z));
            sincos(joint,sn,cs);
            float2x2 hinge=float2x2(cs,sn,-sn,cs);
            float2 pivot=float2(motion.z,0.);
            p.yz=pivot+mul(hinge,p.yz-pivot);n.yz=mul(hinge,n.yz);
            float angle=(leg?-.31:.24)*stride*(1.-smoothstep(-.035,.054,p.y-motion.y));
            sincos(angle,sn,cs);
            float2x2 swing=float2x2(cs,sn,-sn,cs);
            pivot.x=motion.y;
            p.yz=pivot+mul(swing,p.yz-pivot);n.yz=mul(swing,n.yz);
        }
        return;
    }
    if (_Kind >= 3.5) return;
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
