using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed partial class RailDrive : MonoBehaviour
{
    RailAssets rail; RailAudio audioRig; Camera eye; Light[] lamps;
    RailSimStock stock;
    RailLighting carLights;
    Transform train; Transform[] cars=new Transform[8], opposite=new Transform[8], people=new Transform[26];
    Dictionary<int,GameObject> track=new Dictionary<int,GameObject>();
    float m,v,traction,regen,air=1.11f,elapsed,doorTime,leaf=1f,stationEye;
    int notch=-5,station=19,target=18,view,crowdStation=-1,block=int.MinValue;
    bool departureVoice,approachTone,settings,completed;
    enum Doors { Open,Closing,Locked,Opening }
    Doors doors=Doors.Open;
    Font font; string feedback="", graphicsFault;
    Light sun;
    void Start()
    {
        Application.targetFrameRate=60; Screen.sleepTimeout=SleepTimeout.NeverSleep;
        Application.runInBackground=false;QualitySettings.antiAliasing=4;
        QualitySettings.globalTextureMipmapLimit=0;
        QualitySettings.anisotropicFiltering=AnisotropicFiltering.ForceEnable;
        Shader.SetGlobalVector("_RailMotion",Vector4.zero);
        bool is1891=PlayerPrefs.GetInt("RailSim1891",0)==1;
        rail=new RailAssets();audioRig=gameObject.AddComponent<RailAudio>();audioRig.Init(is1891);
        audioRig.tractionEnabled=PlayerPrefs.GetInt("RailSound0",1)!=0;
        audioRig.runningEnabled=PlayerPrefs.GetInt("RailSound1",1)!=0;
        audioRig.announcements=PlayerPrefs.GetInt("RailSound2",1)!=0;
        audioRig.doorEnabled=PlayerPrefs.GetInt("RailSound3",1)!=0;
        audioRig.platformEnabled=PlayerPrefs.GetInt("RailSound4",1)!=0;
        if(is1891){
            var prefab=Resources.Load<GameObject>("RailSim/Keikyu1891");
            if(!prefab)throw new InvalidOperationException("Missing RailSim 1891 prefab");
            train=Instantiate(prefab,transform).transform;
            stock=new RailSimStock(train);
            cars=stock.Cars;
            rail.Instantiate(rail.Nodes("TrainingDesk")[0],cars[0],true);
        }else{
            train=rail.Instantiate(rail.Nodes("Train")[0],transform,true);
            for(int i=0;i<cars.Length;i++)cars[i]=train.GetChild(i);
        }
        var fleet=rail.Nodes("Opposing");for(int i=0;i<8;i++)opposite[i]=rail.Instantiate(fleet[i==0?1:i==7?2:0],transform);
        var humans=rail.Nodes("People");for(int i=0;i<people.Length;i++)people[i]=rail.Instantiate(humans[i%humans.Length],transform);
        ReadCivilLayout();
        ReadWalkingRoutes();
        PlanTraffic();
        for(int side=-1;side<=1;side+=2){
            var lamp=NewLight("Passing train projector",LightType.Spot,185,new Color(.99f,.92f,.79f));
            lamp.transform.SetParent(opposite[0],false);lamp.range=47;lamp.spotAngle=41;lamp.innerSpotAngle=21;
            lamp.transform.localPosition=new Vector3(side*.83f,1.55f,9.16f);
            lamp.transform.localRotation=Quaternion.Euler(4,side*1.6f,0);
        }
        if(!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset) ||
           !rail.materials["world"].shader.isSupported || !rail.materials["glass"].shader.isSupported){
            graphicsFault="차량 셰이더 로드 오류 · "+SystemInfo.graphicsDeviceType+" · "+SystemInfo.graphicsDeviceName;
            Debug.LogError(graphicsFault);
        }
        font=RailAssets.Get<Font>("RailFont");SetUpLighting();InitOperations();StopAtPlatform();InitDetails();dutyOption=Mathf.Clamp(PlayerPrefs.GetInt("DutyChoice",0),0,3);ResetView();UpdateSignals();DrawScene();AudioListener.pause=true;
    }
    void SetUpLighting()
    {
        eye=new GameObject("Driver camera").AddComponent<Camera>();eye.gameObject.AddComponent<AudioListener>();
        eye.nearClipPlane=.065f;eye.farClipPlane=290;eye.allowHDR=true;eye.allowMSAA=true;
        eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=new Color(.024f,.034f,.041f);
        eye.GetUniversalAdditionalCameraData().renderPostProcessing=PlayerPrefs.GetInt("RailPost160",1)!=0;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.095f,.105f,.12f);
        RenderSettings.ambientEquatorColor=new Color(.055f,.061f,.07f);RenderSettings.ambientGroundColor=new Color(.027f,.03f,.035f);
        RenderSettings.fog=true;RenderSettings.fogColor=new Color(.013f,.018f,.024f);RenderSettings.fogMode=FogMode.Exponential;RenderSettings.fogDensity=.0065f;
        var volume=new GameObject("Film response").AddComponent<Volume>();volume.isGlobal=true;
        volume.sharedProfile=Resources.Load<VolumeProfile>("Optics/DrivingProfile");
        sun=NewLight("Diffuse fill",LightType.Directional,.07f,new Color(.99f,1f,1f));sun.transform.rotation=Quaternion.Euler(58,130,0);
        sun.shadows=LightShadows.Soft;RenderSettings.sun=sun;
        lamps=new Light[5];for(int i=0;i<lamps.Length;i++){lamps[i]=NewLight("Platform luminaire",LightType.Point,4.6f,Color.white);lamps[i].range=14;}
        carLights=gameObject.AddComponent<RailLighting>();
        carLights.Install(cars,stock!=null,rail);MountOptics(volume);
    }
    static Light NewLight(string name,LightType type,float intensity,Color tint){
        var l=new GameObject(name).AddComponent<Light>();l.type=type;l.intensity=intensity;l.color=tint;return l;
    }
    float Marker(int idx)=>18300-rail.stations[idx].m;
    void StopAtPlatform(){stationEye=Marker(station)-27;}
    void FixedUpdate()
    {
        if(rail==null||settings||completed||startScreen||photoMode||replaying)return;
        float dt=Time.fixedDeltaTime;
        if(incident){crashWorld.Step(dt);return;}
        elapsed+=dt;UpdateSignals();TrafficStep(dt);
        float oldM=m;
        if(doors==Doors.Closing||doors==Doors.Opening){
            bool opening=doors==Doors.Opening;doorTime+=dt;
            float t=Mathf.Clamp01((doorTime-(opening?.51f:.57f))/(opening?2.03f:2.75f));
            if(stock!=null)t=Mathf.Clamp01((doorTime-1.5f)/3f);
            float u=t*t*(3-2*t);leaf=opening?u:1-u;
            if(t>=1 && (stock==null || doorTime>=6f)){doors=opening?Doors.Open:Doors.Locked;
                if(!opening&&Mathf.Abs(m-Marker(station))<=4){Replan();}
                if(opening&&station==Destination&&protection){completed=true;feedback="도영선 구간 운행 완료";}
            }
        }
        float grade=0;for(int i=0;i<cars.Length;i++)grade-=rail.Sample(RailAssets.FileM(m-9-18*i)).grade/cars.Length;
        float resistance=.012f+.00032f*v+.000030f*v*v;
        bool canPull=(doors==Doors.Locked||FreeDoors)&&reverser!=0;
        float available=Mathf.Min(stock==null?.982f:3.5f/3.6f,10.77f/Mathf.Max(.1f,v));
        float cmd=canPull?(autoDrive?Mathf.Clamp(autoDemand,0,available):notch>0?power[notch]*available:0):0;
        cmd=Mathf.Min(cmd,9.80665f*Grip);
        if(protection && v*3.6f>=nominalLimit-.2f)cmd=0;
        float automatic=ProtectionBrake();
        if(automatic>0)cmd=0;
        traction=Mathf.MoveTowards(traction,cmd,(cmd>traction?.87f:1.52f)*dt);
        float required=notch==-6?1.28f:notch<0?brake[-notch]*1.11f:0;
        if(autoDrive&&doors==Doors.Locked)required=Mathf.Max(0,-autoDemand);
        if(protection&&doors!=Doors.Locked)required=1.28f;
        float demand=Mathf.Clamp(Mathf.Max(required,automatic)-resistance,0,9.80665f*Grip);
        float reg=notch==-6?0:Mathf.Min(demand,Mathf.Min(.86f,10.77f/Mathf.Max(v,.1f)))*Mathf.Clamp01(v/2.5f);
        regen=Mathf.MoveTowards(regen,reg,1.6f*dt);air=Mathf.MoveTowards(air,Mathf.Max(0,demand-regen),(notch==-6?1.75f:.89f)*dt);
        float a=traction-regen-air-9.80665f*grade*motionSign-resistance;float old=v;
        v=Mathf.Max(0,v+a*dt);
        if(old<.0001f&&(notch<=0&&!autoDrive||!canPull||reverser==0))v=0;
        m+=RailMotionRules.Travel(old,v,a,dt,motionSign);
        if(doors!=Doors.Locked&&!FreeDoors&&v==0)return;
        if(protection && redSignal && gapToSignal>=0 && (m-oldM)*motionSign>=gapToSignal && v>0)
        {m=signalAlong-motionSign*.15f;v=traction=regen=0;air=1.11f;}
        AdvanceService(oldM);
        if(!incident)Suspension(dt);
    }
    static readonly float[] power={0,.155f,.32f,.5f,.74f,1};
    static readonly float[] brake={0,.19f,.38f,.58f,.79f,1};
    void Update(){
        if(rail==null)return;
        if(incident){IncidentCamera();audioRig.ContactSound(crashWorld.Focus,crashWorld.Speed);return;}
        if(startScreen){MenuCamera();return;}
        if(photoMode || replaying){ReviewStep();return;}
        if(!settings&&!completed)RecordStep();
        if(Input.GetKeyDown(KeyCode.Escape)){if(settings)ClosePanel();else if(!completed)OpenPanel(0);return;}
        if(Input.GetKeyDown(KeyCode.UpArrow))Handle(notch+1);
        if(Input.GetKeyDown(KeyCode.DownArrow))Handle(notch-1);
        if(!settings && !completed && Input.GetKeyDown(KeyCode.C))ChangeView();if(Input.GetKeyDown(KeyCode.D))Door();
        if(settings)return;
        if(view==3&&Mathf.Abs(m-stationEye)>173)SelectView(0);
        if(!ReadDesk())ReadCameraInput();Walk();
        DrawScene();
        float listenAt=view==1?m-cabinAlong:view==3?stationEye:view==4?freeAlong:view==2?m+orbitPivot:view==5?m-18*cars.Length:m-4;
        acoustics.Position(view,DistanceFromPlatform(listenAt),leaf);
        int speakerStation=broadcastStation;
        float anchor=Marker(speakerStation)-72;
        Vector3 speaker=rail.SouthPoint(anchor)+rail.SouthFacing(anchor)*new Vector3(Left(speakerStation)?-3.3f:3.3f,3.1f,0);
        audioRig.PlaceSources(eye.transform.position,speaker,view,cars,Left(station),DistanceFromPlatform(listenAt),DistanceFromPlatform(m-9*cars.Length),acoustics.Mode!=0);
        audioRig.Mix(v*3.6f,Mathf.Clamp(traction/.982f-regen/.86f,-1,1),view==4?3:view==5?2:view,m,DistanceFromPlatform(m-9),v>.02f,cars,air);
    }
    void Handle(int n){if(completed||settings||incident)return;if(n>0&&reverser==0){feedback="전진 또는 후진을 선택하세요.";return;}if(autoDrive)SetAuto(false);if(n>0&&!FreeDoors&&doors!=Doors.Locked){feedback="문 잠김 후 역행";return;}notch=Mathf.Clamp(n,-6,5);feedback="";}
    int Nearest()=>ClosestMarker(m,72);
    bool Left(int i)=>rail.stations[i].side=="left";
    void Door(){
        if(completed||settings)return;
        if(doors==Doors.Open){
            if(HasCrossing()&&!FreeDoors){feedback="승하차 중 · 통과 후 닫힘";closeAfterCrossing=true;return;}
            closeAfterCrossing=false;doors=Doors.Closing;doorTime=0;audioRig.Door(false);feedback="";return;}
        if(doors!=Doors.Locked)return;
        if(FreeDoors&&(v>.025f||notch>0||Mathf.Abs(m-Marker(target))>4)){
            doors=Doors.Opening;doorTime=0;audioRig.Door(true);feedback="자유 운전 · 출입문 연동 해제";return;
        }
        if(v>.025f||notch>0)return;
        if(protection && target!=station && Remaining < -4){recovered=true;m=Marker(target);v=traction=regen=0;notch=-5;feedback="정차 위치 복귀";return;}
        if(Mathf.Abs(m-Marker(target))>4){feedback=platformDoors?"스크린도어 정렬 범위 ±0.75 m":"정지 표지 ±4 m 이내에서 개문";return;}
        if(platformDoors&&!FreeDoors&&Mathf.Abs(m-Marker(target))>Berth){
            if(protection && (autoDrive || DirectedGap(Marker(target))<0)){
                recovered=true;m=Marker(target);v=traction=regen=0;notch=-5;
                feedback="정위치 복귀 · 다시 개문하세요";
            }else feedback="스크린도어 정렬 범위 ±0.75 m";
            return;
        }
        if(station!=target)RecordArrival(m-Marker(target));lastSafeStation=station=target;doors=Doors.Opening;doorTime=0;audioRig.Door(true);
        feedback=lastStopText;
    }
    void DrawScene()
    {
        // Shift only at a standstill, when moving wheel/traction emitters are silent.
        if(!replaying && v==0 && doors==Doors.Open && rail.RecenterAtStop(m)){
            foreach(var item in track)item.Value.transform.position=rail.TrackPosition(item.Key);
            crowdStation=gateSite=-1;
        }
        int k=Mathf.FloorToInt(RailAssets.FileM(m)/40);
        if(k!=block){
            block=k;var gone=new List<int>();foreach(var e in track)if(e.Key<k-9||e.Key>k+12)gone.Add(e.Key);
            foreach(int n in gone){Destroy(track[n]);track.Remove(n);}
            for(int n=Mathf.Max(-6,k-9);n<=Mathf.Min(464,k+12);n++){
                if(track.ContainsKey(n))continue;var part=RailAssets.Get<Mesh>("Track/"+n);if(!part)continue;
                var g=new GameObject("Track "+n);g.transform.SetParent(transform,false);g.transform.position=rail.TrackPosition(n);
                DressTrack(g.transform,n);
                AddTrackDetails(g.transform,n);
                g.AddComponent<MeshFilter>().sharedMesh=part;g.AddComponent<MeshRenderer>().sharedMaterial=rail.materials["world"];track.Add(n,g);
            }
        }
        if(stock!=null)stock.Pose(rail,m,Left(station),leaf,roll,pitch,slack);
        else {
        for(int i=0;i<cars.Length;i++){
            float f=m-18*i-slack[i]-2.65f,r=f-12.7f;
            var pf=rail.SouthPoint(f);var dir=(pf-rail.SouthPoint(r)).normalized;
            cars[i].SetPositionAndRotation(pf+dir*2.65f,Quaternion.LookRotation(dir)*Quaternion.Euler(pitch[i],0,roll[i]));
            for(int j=0;j<2;j++){float at=j==0?f:r;rail.named["truck_"+i+"_"+j].SetPositionAndRotation(rail.SouthPoint(at),rail.SouthFacing(at));}
        }
        Shader.SetGlobalVector("_RailMotion",new Vector4(Left(station)?leaf:0,Left(station)?0:leaf,Mathf.Repeat(m/.43f,2*Mathf.PI),0));
        }
        rail.named["lever"].localRotation=Quaternion.Euler(notch*.083f*Mathf.Rad2Deg,0,0);
        rail.named["speed_dial"].GetChild(0).localRotation=Quaternion.Euler(0,0,-140-260*Mathf.Clamp01(v*3.6f/140));
        rail.named["brake_pressure"].GetChild(0).localRotation=Quaternion.Euler(0,0,-140-260*air/1.28f*510f/700f);
        rail.named["line_pressure"].GetChild(0).localRotation=Quaternion.Euler(0,0,-140-260*(495+Mathf.Min(35,v*.58f))/700);
        rail.named["lock_lamp"].gameObject.SetActive(leaf<.01f);
        int near=Nearest();
        float stationFill=1f-Mathf.SmoothStep(0f,1f,DistanceFromPlatform(m-9)/26f);
        Shader.SetGlobalFloat("_PlatformFill",stationFill*PlatformGain(near));
        float marker=Marker(near);float side=Left(near)?-1:1;
        for(int i=0;i<lamps.Length;i++){
            float raw=Mathf.Floor((view==1?m-cabinAlong:view==3?stationEye:m)/13)*13+(i-2)*13;bool at=raw>marker-154&&raw<marker+9;
            lamps[i].transform.position=rail.SouthPoint(raw)+rail.SouthFacing(raw)*new Vector3(at?2.02f*side:-1.83f,at?4.30f:3.52f,0);lamps[i].intensity=at?3.65f*PlatformGain(near):.032f;
            lamps[i].color=at?PlatformTint(near):new Color(.79f,.865f,.93f);
        }
        if(crowdStation!=near){crowdStation=near;carLights.SetStation(rail,marker);Resources.UnloadUnusedAssets();
        }
        UpdateDetails(near);
        UpdateCrowd(near);
        PoseWaiting();
        DrawSignals();
        OpposingService();
        PlaceCamera();
    }
    void OpposingService(){
        float best=NorthServicePosition(RailAssets.FileM(m),out float nearest);
        float travel=best-lastOpposingAlong;
        if(Time.deltaTime>.0001f && Mathf.Abs(travel)<3)opposingSpeed=Mathf.Clamp(travel/Time.deltaTime,-45,45);
        lastOpposingAlong=best;
        for(int i=0;i<8;i++){
            float d=best-9-i*18;var t=opposite[i];// The crossover is shared. Hold opposing traffic outside the terminal throat.
            bool terminalConflict=RailAssets.FileM(m)<215f && best<383f;
            bool vis=!terminalConflict&&nearest<330&&d>=-148&&d<=18400;t.gameObject.SetActive(vis);
            if(vis){var first=rail.NorthPoint(d+5.94f);var last=rail.NorthPoint(d-5.94f);t.SetPositionAndRotation((first+last)*.5f,Quaternion.LookRotation(first-last));}
        }
    }
}
