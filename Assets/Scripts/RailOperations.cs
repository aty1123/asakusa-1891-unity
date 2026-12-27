using UnityEngine;

public sealed partial class RailDrive
{
    int reverser=1, motionSign=1, passed, broadcastStation=19;
    float[] markers;
    bool protection=true, incident, signalCleared, crossedSignal;
    readonly float[] roll=new float[8], rollRate=new float[8], pitch=new float[8], pitchRate=new float[8], slack=new float[8], slackRate=new float[8];
    float sway, lateralLoadTime, signalAlong, gapToSignal;
    bool redSignal;
    const float NorthBuffer=-156, SouthBuffer=18370;
    Transform signalModel;
    Renderer[] signalLenses;
    Material signalDark, signalRed, signalGreen;
    RailAcoustics acoustics;
    RailIncidentWorld crashWorld;
    Transform[] waiting;
    float waitingRear;
    readonly System.Collections.Generic.List<GameObject> buffers=new System.Collections.Generic.List<GameObject>();
    string incidentText="", panelNotice="";
    int LastStopIndex => throughLine||!protection?0:6;
    int Destination => motionSign>0?LastStopIndex:19;

    float WaitingGap => motionSign>0?waitingRear-m:m-18*cars.Length-(waitingRear+72);
    float DirectedGap(float position) => (position-m)*motionSign;
    bool NorthRecording => motionSign<0;

    void InitOperations()
    {
        // Protection starts enabled for each new duty. Each sandbox can opt out independently.
        acoustics=eye.gameObject.AddComponent<RailAcoustics>();
        markers=new float[rail.stations.Length];
        for(int i=0;i<markers.Length;i++)markers[i]=Marker(i);
        MakeSignals();
        Replan();
    }
    void SetDirection(int order)
    {
        if(v>.015f || notch>0 || incident) {panelNotice="정차 후 핸들을 중립 또는 제동에 놓아 주세요.";return;}
        if(autoDrive)SetAuto(false);v=traction=0;reverser=order;
        if(order!=0 && order!=motionSign)
        {
            motionSign=order; audioRig.StopAnnouncement(); Replan();
        }
        panelNotice=order<0?"후진 선택":order>0?"전진 선택":"방향 중립";
    }
    void ToggleProtection()
    {
        if(!protection && (doors!=Doors.Locked&&v>.01f)){panelNotice="문을 닫거나 정차 후 보호를 켜세요.";return;}
        if(autoDrive)SetAuto(false);
        protection=!protection;allowOpen=!protection;
        Replan();
        panelNotice=protection?"신호와 정차 보호 켜짐":"자유 운행 · 신호 통과 및 무정차 가능";
    }
    void Replan()
    {
        target=RailMotionRules.Ahead(markers,LastStopIndex,markers.Length-1,station,motionSign,m);
        ResetApproach();
    }
    void ResetApproach()
    {
        signalCleared=crossedSignal=departureVoice=approachTone=false;
        // Entrance signal is defined relative to the leading end in both directions.
        float stationSignal=Marker(target)-motionSign*95;
        if(DirectedGap(stationSignal)<0)crossedSignal=true;
    }
    int ClosestMarker(float at,float offset)
    {
        int best=0;float dist=float.MaxValue;
        for(int i=0;i<rail.stations.Length;i++)
        {
            float d=Mathf.Abs(at-Marker(i)+offset);
            if(d<dist){best=i;dist=d;}
        }
        return best;
    }
    float DistanceFromPlatform(float at)
    {
        float marker=Marker(ClosestMarker(at,72));
        return Mathf.Max(0,Mathf.Max(at-marker-6,marker-150-at));
    }
    void AnnounceNext(bool manual)
    {
        if(!audioRig.Announce(rail.stations[manual?NextStop:target].code,!NorthRecording) && manual)
            feedback=NorthRecording?"이 방향의 방송 녹음이 없어요.":"재생 가능한 방송을 확인해 주세요.";
    }
    void StationChime(string clip,int index)
    {
        broadcastStation=index;audioRig.Platform(clip);
    }
    void UpdateSignals()
    {
        float along=Marker(target)-motionSign*95;
        float gap=DirectedGap(along);
        float npcGap=waiting!=null?WaitingGap:float.PositiveInfinity;
        bool fromWaiting=waiting!=null && npcGap>=-1 && (gap<0 || crossedSignal || npcGap-52<gap);
        if(fromWaiting) {gap=npcGap-52; along=m+motionSign*gap;}
        nominalLimit=CurveLimit();
        // A virtual preceding service clears each block 45 s after its published departure.
        bool occupied=motionSign>0 && elapsed<Scheduled(target)-600+45;
        if(!fromWaiting && gap>=0 && !occupied)signalCleared=true;
        redSignal=fromWaiting || (!crossedSignal && (stopTest||(!signalCleared&&occupied)));
        gapToSignal=gap;signalAlong=along;
        if(!fromWaiting && gap < -1){crossedSignal=true;redSignal=false;}
    }
    float ProtectionBrake()
    {
        if(!protection)return 0;
        if(v*3.6f>nominalLimit+.6f)return 1.11f;
        float bufferGap=motionSign>0?SouthBuffer-m:m-NorthBuffer;
        float limit=bufferGap-3;
        if(redSignal && gapToSignal>=-1)limit=Mathf.Min(limit,gapToSignal-1);
        if(waiting!=null && WaitingGap>=0 && WaitingGap<52)limit=Mathf.Min(limit,WaitingGap-51);
        float brakeLevel=RailMotionRules.AutoBrake(protection,doors==Doors.Locked,v,limit);
        if(brakeLevel==0)return 0;
        if(v>.02f || notch>0)
            feedback=limit==bufferGap-3?"선로 끝 보호 제동":"정지 신호 · 보호 제동";
        return brakeLevel;
    }
    void AdvanceService(float oldM)
    {
        if(!departureVoice && Mathf.Abs(m-Marker(station))>8 && v>1){departureVoice=true;AnnounceNext(false);}
        if(!approachTone && Remaining>=0 && Remaining<158 && v>1){approachTone=true;StationChime("approach",target);}
        if(protection && target!=station && Remaining < -4 && (v>.025f||notch>0))
        {notch=-6;feedback="정차 위치 초과 · 정지 후 복귀 또는 후진";}
        else if(RailMotionRules.PassStation(protection,Remaining,target,Destination))
        {
            station=target;passed++;target-=motionSign;ResetApproach();
            feedback=rail.stations[station].ko+" 무정차 통과";
        }
        // The swept interval catches a contact between physics steps.
        float step=(m-oldM)*motionSign;
        if(physicsOn && waiting!=null && RailMotionRules.SweptContact(WaitingGap,step))
        {
            m+=motionSign*WaitingGap;
            StartIncident("대기 열차 접촉",true,0);
            return;
        }
        if(m<=NorthBuffer || m>=SouthBuffer)
        {
            m=Mathf.Clamp(m,NorthBuffer,SouthBuffer);
            if(physicsOn && v>.6f){StartIncident("차막이 접촉",false,0);return;}
            v=traction=regen=0;notch=-5;feedback="선로 끝 · 반대 방향을 선택하세요.";
        }
    }
    void Suspension(float dt)
    {
        float worst=0;
        float acceleration=(traction-regen-air)*motionSign;
        for(int i=0;i<cars.Length;i++)
        {
            float at=m-9-18*i;
            Vector3 a=rail.SouthPoint(at)-rail.SouthPoint(at-8);
            Vector3 b=rail.SouthPoint(at+8)-rail.SouthPoint(at);
            a.y=b.y=0;
            if(a.sqrMagnitude<1 || b.sqrMagnitude<1)continue;
            float curvature=Mathf.Atan2(Vector3.Cross(a,b).y,Vector3.Dot(a,b))/8;
            float load=v*v*curvature;
            if(Mathf.Abs(load)>Mathf.Abs(worst))worst=load;
            float wantedRoll=Mathf.Clamp(load*.50f,-5,5);
            Spring(ref roll[i],ref rollRate[i],wantedRoll,23,7.2f,dt);
            Spring(ref pitch[i],ref pitchRate[i],Mathf.Clamp(acceleration*.37f,-.65f,.65f),21,6.9f,dt);
            // Limited longitudinal draft gear; the leading reference remains at the stop marker.
            float draft=i==0?0:Mathf.Clamp(slack[i-1]+acceleration*.014f,-.15f,.15f);
            Spring(ref slack[i],ref slackRate[i],draft,41,9.4f,dt);
        }
        sway=roll[0];
        lateralLoadTime=Mathf.Clamp(lateralLoadTime+(bendOn && Mathf.Abs(worst)>(grip==0?2.8f:grip==1?4.7f:5.6f)?1:-2)*dt,0,.55f);
        if(physicsOn && bendOn && lateralLoadTime>=.50f && v>3)StartIncident("곡선 횡하중 · 탈선",false,Mathf.Sign(worst));
    }
    static void Spring(ref float x,ref float velocity,float equilibrium,float stiffness,float damping,float dt)
    {
        velocity+=(stiffness*(equilibrium-x)-damping*velocity)*dt;
        x+=velocity*dt;
    }
    void ResetSuspension()
    {
        foreach(var channel in new[]{roll,rollRate,pitch,pitchRate,slack,slackRate})System.Array.Clear(channel,0,channel.Length);
        sway=lateralLoadTime=0;
    }
    void ToggleWaiting()
    {
        if(v>.015f || incident){panelNotice="대기 열차는 정차 중에 배치할 수 있어요.";return;}
        if(waiting!=null){RemoveWaiting();panelNotice="대기 열차 회수";return;}
        float near=m+motionSign*245;
        waitingRear=motionSign>0?near:near-18*cars.Length-72;
        if(waitingRear-5<NorthBuffer-18*cars.Length || waitingRear+72>SouthBuffer-5)
        {panelNotice="이 방향은 선로가 짧아요. 방향을 바꿔 주세요.";return;}
        var templates=rail.Nodes("Opposing");
        waiting=new Transform[4];
        for(int i=0;i<4;i++)
            {waiting[i]=rail.Instantiate(templates[i==0?1:i==3?2:0],transform); Detail(1611,waiting[i]);}
        PoseWaiting();
        panelNotice="같은 선로 245 m 앞에 대기 열차 배치";
    }
    void PoseWaiting()
    {
        if(waiting==null)return;
        for(int i=0;i<waiting.Length;i++)
        {
            float at=waitingRear+63-18*i;
            waiting[i].SetPositionAndRotation(rail.SouthPoint(at),rail.SouthFacing(at,6));
        }
    }
    void RemoveWaiting()
    {
        if(waiting!=null)foreach(var car in waiting)Destroy(car.gameObject);
        waiting=null;
    }
    Material SignalMaterial(Color color,bool luminous)
    {
        var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetColor("_BaseColor",color);
        if(luminous){mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",color*3);}
        return mat;
    }
    GameObject Prop(string label,Transform parent,Vector3 pos,Vector3 scale,Material material,PrimitiveType shape)
    {
        var go=GameObject.CreatePrimitive(shape);go.name=label;
        var collider=go.GetComponent<Collider>();if(collider){collider.enabled=false;Destroy(collider);}
        go.transform.SetParent(parent,false);go.transform.localPosition=pos;go.transform.localScale=scale;
        go.GetComponent<Renderer>().sharedMaterial=material;return go;
    }
    void OnDestroy()
    {
        ReleaseOptics();
        ReleaseCivil();
        ReleaseIndicators();
        if(gateWindowMesh)Destroy(gateWindowMesh);
        foreach(var mesh in decalMeshes)if(mesh)Destroy(mesh);
        if(signalDark)Destroy(signalDark);
        if(signalRed)Destroy(signalRed);
        if(signalGreen)Destroy(signalGreen);
    }
    void MakeSignals()
    {
        signalModel=new GameObject("Training block signal").transform;signalModel.SetParent(transform,false);
        signalDark=SignalMaterial(new Color(.10f,.12f,.135f),false);
        signalGreen=SignalMaterial(new Color(.03f,.76f,.37f),true);
        signalRed=SignalMaterial(new Color(.97f,.055f,.028f),true);
        Prop("Mast",signalModel,new Vector3(0,1.25f,0),new Vector3(.10f,1.25f,.10f),signalDark,PrimitiveType.Cylinder);
        Prop("Signal head",signalModel,new Vector3(0,2.62f,0),new Vector3(.38f,.74f,.18f),signalDark,PrimitiveType.Cube);
        signalLenses=new Renderer[2];
        for(int i=0;i<2;i++)signalLenses[i]=Prop("Aspect",signalModel,new Vector3(0,2.45f+.34f*i,-.105f),new Vector3(.23f,.23f,.10f),signalDark,PrimitiveType.Sphere).GetComponent<Renderer>();
        for(int i=0;i<2;i++)
        {
            var stop=new GameObject("Training buffer stop");stop.transform.SetParent(transform,false);
            Prop("Crossbar",stop.transform,new Vector3(0,.93f,0),new Vector3(2.2f,.24f,.34f),signalRed,PrimitiveType.Cube);
            foreach(float x in new[]{-.68f,.68f})Prop("Post",stop.transform,new Vector3(x,.44f,0),new Vector3(.22f,.88f,.4f),signalDark,PrimitiveType.Cube);
            buffers.Add(stop);
        }
    }
    void DrawSignals()
    {
        float physical=signalAlong-(motionSign<0?18*cars.Length:0);
        signalModel.gameObject.SetActive(gapToSignal<235 && gapToSignal>-24);
        if(signalModel.gameObject.activeSelf)
        {
            var rot=rail.SouthFacing(physical)*Quaternion.Euler(0,motionSign>0?0:180,0);
            signalModel.SetPositionAndRotation(rail.SouthPoint(physical)+rot*new Vector3(-2.0f,0,0),rot);
            signalLenses[0].sharedMaterial=redSignal?signalRed:signalDark;
            signalLenses[1].sharedMaterial=redSignal?signalDark:signalGreen;
        }
        for(int i=0;i<buffers.Count;i++)
        {
            float at=i==0?NorthBuffer-18*cars.Length:SouthBuffer;
            var go=buffers[i];go.SetActive(Mathf.Abs(at-m+9*cars.Length)<290);
            if(go.activeSelf)go.transform.SetPositionAndRotation(rail.SouthPoint(at),rail.SouthFacing(at));
        }
    }
}
