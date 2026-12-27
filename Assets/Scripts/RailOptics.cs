using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed partial class RailDrive
{
    bool probeOn=true, atmosphere=true, occlusion=true, parallax=true, adaptation=true;
    bool adaptiveScale;
    float userEV, adapEV, frameCost=.022f, scaleClock, probeTime;
    ReflectionProbe localProbe;
    int capture=-1;
    Vector3 lastProbe;
    Material airMaterial;
    Mesh airCover;
    ColorAdjustments gradeEffect;
    UniversalRenderPipelineAsset activePipeline;
    float priorScale;
    void MountOptics(Volume volume)
    {
        volume.profile.TryGet<ColorAdjustments>(out gradeEffect);
        activePipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if(activePipeline)priorScale=activePipeline.renderScale;
        QualitySettings.realtimeReflectionProbes=true;
        eye.GetUniversalAdditionalCameraData().requiresDepthTexture=true;
        localProbe=new GameObject("Moving environment · 256 HDR").AddComponent<ReflectionProbe>();
        localProbe.transform.SetParent(transform,false);
        localProbe.mode=ReflectionProbeMode.Realtime;
        localProbe.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
        localProbe.timeSlicingMode=ReflectionProbeTimeSlicingMode.IndividualFaces;
        localProbe.clearFlags=ReflectionProbeClearFlags.SolidColor;
        localProbe.backgroundColor=eye.backgroundColor;localProbe.size=new Vector3(44,18,44);
        localProbe.boxProjection=true;localProbe.importance=30;localProbe.blendDistance=7;
        localProbe.intensity=.72f;localProbe.hdr=true;localProbe.resolution=256;
        localProbe.nearClipPlane=.18f;localProbe.farClipPlane=65;
        localProbe.cullingMask=~((1<<28)|(1<<29));
        foreach(var t in train.GetComponentsInChildren<Transform>(true))t.gameObject.layer=28;
        var shader=Resources.Load<Shader>("Shaders/RailAir");
        if(!shader || !shader.isSupported){atmosphere=occlusion=false;return;}
        airMaterial=new Material(shader);
        var canvas=new GameObject("Lens · depth occlusion and dust");canvas.layer=29;
        canvas.transform.SetParent(eye.transform,false);canvas.transform.localPosition=Vector3.forward;
        airCover=new Mesh();
        airCover.vertices=new[]{new Vector3(-1,-1,0),new Vector3(3,-1,0),new Vector3(-1,3,0)};
        airCover.triangles=new[]{0,1,2};airCover.bounds=new Bounds(Vector3.zero,Vector3.one*4);
        canvas.AddComponent<MeshFilter>().sharedMesh=airCover;
        var r=canvas.AddComponent<MeshRenderer>();r.shadowCastingMode=ShadowCastingMode.Off;
        r.receiveShadows=false;r.sharedMaterial=airMaterial;r.allowOcclusionWhenDynamic=false;
    }
    void LateUpdate()
    {
        if(!eye||!carLights||!localProbe)return;
        float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
        float edge=DistanceFromPlatform(view==3?stationEye:view==4?freeAlong:m-3);
        float tunnel=Mathf.SmoothStep(0,1,Mathf.Clamp01(edge/8f));
        float want=adaptation?Mathf.Lerp(-.43f,1.06f,tunnel)+(view==0?.075f:0):0;
        adapEV=Mathf.Lerp(adapEV,want,1-Mathf.Exp(-dt*(want>adapEV?.97f:2.75f)));
        if(gradeEffect!=null)gradeEffect.postExposure.Override(userEV+adapEV);
        Shader.SetGlobalFloat("_RailPom",parallax?1:0);
        if(airMaterial){
            carLights.SetOptics(airMaterial);
            airMaterial.SetVector("_Atmosphere",new Vector4(occlusion?1:0,atmosphere?1:0,0,0));
            Vector3 plume=incident?crashWorld.Focus:Vector3.zero;
            airMaterial.SetVector("_SmokeOrigin",new Vector4(plume.x,plume.y,plume.z,incident?Mathf.Clamp01(crashWorld.Damage*1.9f):0));
        }
        frameCost=Mathf.Lerp(frameCost,dt,dt*2);
        if(activePipeline && (scaleClock-=dt)<=0){
            scaleClock=.9f;
            float scale=adaptiveScale?Mathf.Clamp(activePipeline.renderScale+(frameCost>.035f?-.05f:frameCost<.025f?.035f:0),.74f,1f):1;
            if(Mathf.Abs(activePipeline.renderScale-scale)>.001f)activePipeline.renderScale=scale;
        }
        localProbe.enabled=probeOn;
        if(!probeOn){capture=-1;return;}
        if(settings||capture>=0&&!localProbe.IsFinishedRendering(capture))return;
        probeTime-=dt;
        var site=eye.transform.position;
        if(capture<0||probeTime<0||(site-lastProbe).sqrMagnitude>14.44f){
            localProbe.transform.position=site;
            capture=localProbe.RenderProbe();lastProbe=site;probeTime=.58f;
        }
    }
    void ReleaseOptics()
    {
        if(activePipeline)activePipeline.renderScale=priorScale;
        if(airMaterial)Destroy(airMaterial);
        if(airCover)Destroy(airCover);
    }
}
