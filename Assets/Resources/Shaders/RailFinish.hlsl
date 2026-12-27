#ifndef ASAKUSA_FINISH_INCLUDED
#define ASAKUSA_FINISH_INCLUDED
TEXTURE2D(_ScanDiffuse);
TEXTURE2D(_Scannor_gl);
TEXTURE2D(_ScanMasks);
SAMPLER(sampler_ScanDiffuse);
static const float2 RailScale=float2(.24609375,.4921875);
float _RailPom, _PlatformFill;
// Restrict footprints to the padding around each cell on grazing surfaces.
float2 RailFoot(float2 grad){return grad*min(1.,.0018/max(.00001,length(grad)));}
float RailHash(float3 p){
    p=frac(p*float3(.1031,.1030,.0973));
    p+=dot(p,p.yzx+33.33);
    return frac((p.x+p.y)*p.z);
}
float2 RailTile(int page,float2 uv){
    float row=floor(float(page)*.25);
    float2 cell=float2(float(page)-row*4.,1.-row);
    return cell*float2(.25,.5)+float2(.001953125,.00390625)+frac(uv)*RailScale;
}
float2 RailPlanar(float3 p,float3 n){
    float3 a=abs(n);
    return a.y>max(a.x,a.z)?p.xz:(a.x>a.z?p.zy:p.xy);
}
float3 RailScan(int page,float2 basis,float3 pos,inout float3 n,float3 eye,
    out half ao,out half gloss,out half metallic){
    float2 u=basis;
    float2 ux=ddx(u),uy=ddy(u);
    float2 dx=RailFoot(ux*RailScale),dy=RailFoot(uy*RailScale);
    float3 dp1=ddx(pos),dp2=ddy(pos);
    float3 c1=cross(dp2,n),c2=cross(n,dp1);
    float handed=dot(dp1,c1)<0?-1.:1.;
    float3 t=handed*SafeNormalize(c1*ux.x+c2*uy.x),b=handed*SafeNormalize(c1*ux.y+c2*uy.y);
    float dist=distance(GetCameraPositionWS(),pos);
    float nv=saturate(dot(n,eye));
    float relief=(page==1?.043:page==2?.016:page==5?.0035:.009)*_RailPom;
    relief*=(1-smoothstep(7.,19.,dist))*smoothstep(.055,.24,nv);
    if(relief>.0001){
        float2 travel=float2(dot(t,eye),dot(b,eye))*relief/max(.26,nv);
        float layers=lerp(22.,9.,nv);
        float dl=rcp(layers);
        u+=travel*.47;
        float before=1.;
        [loop] for(int j=0;j<=22;j++){
            float value=1.-SAMPLE_TEXTURE2D_GRAD(_ScanMasks,sampler_ScanDiffuse,RailTile(page,u),dx,dy).b-j*dl;
            if(value<=0.){ u+=travel*dl*saturate(-value/max(.0001,before-value));break; }
            before=value;u-=travel*dl;
        }
    }
    float2 at=RailTile(page,u);
    float3 masks=SAMPLE_TEXTURE2D_GRAD(_ScanMasks,sampler_ScanDiffuse,at,dx,dy).rgb;
    float3 detail=SAMPLE_TEXTURE2D_GRAD(_Scannor_gl,sampler_ScanDiffuse,at,dx,dy).xyz*2.-1.;
    float3 base=SAMPLE_TEXTURE2D_GRAD(_ScanDiffuse,sampler_ScanDiffuse,at,dx,dy).rgb;
    n=SafeNormalize(n+((page==1?.76:page==2?.36:.24)*(t*detail.x+b*detail.y)));
    ao=lerp(.32,1.,masks.x);
    metallic=page==5?.8:0.;
    gloss=clamp(1.-masks.y+(page==5?.38:page==3?.19:0.),.11,.88);
    // Preserve each station's tint while transferring measured variations from the scan.
    float mean=page==1?.41:page==2?.375:page==3?.126:page==5?.066:.49;
    float luma=dot(base,float3(.2126,.7152,.0722));
    float ratio=clamp(luma/mean,.32,1.66);
    return float3(ratio,ratio,ratio);
}
#endif
