using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed class RailDrive : MonoBehaviour
{
    RailAssets rail; RailAudio audioRig; Camera eye; Light[] lamps;
    RailSimStock stock;
    RailLighting carLights; bool lightsPanel;
    Transform train; Transform[] cars=new Transform[8], opposite=new Transform[8], people=new Transform[15];
    Dictionary<int,GameObject> track=new Dictionary<int,GameObject>();
    float m,v,traction,regen,air=1.11f,elapsed,doorTime,leaf=1f,stationEye;
    int notch=-5,station=19,target=18,view,crowdStation=-1,block=int.MinValue;
    bool departureVoice,approachTone,settings,touchLook,completed;
    enum Doors { Open,Closing,Locked,Opening }
    Doors doors=Doors.Open;
    GUIStyle labelStyle,buttonStyle; Font font; string feedback="", graphicsFault;
    Vector2 look; Light sun;
    float[] opposingTimes;
    [Serializable] class TimeList{public float[] rows;}
    void Start()
    {
        Application.targetFrameRate=60; Screen.sleepTimeout=SleepTimeout.NeverSleep;
        Application.runInBackground=false;QualitySettings.antiAliasing=4;
        QualitySettings.globalTextureMipmapLimit=0;
        QualitySettings.anisotropicFiltering=AnisotropicFiltering.ForceEnable;
        bool is1891=PlayerPrefs.GetInt("RailSim1891",1)==1;
        rail=new RailAssets();audioRig=gameObject.AddComponent<RailAudio>();audioRig.Init(is1891);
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
        var raw=RailAssets.Get<TextAsset>("OpposingTimes").text;
        opposingTimes=JsonUtility.FromJson<TimeList>("{\"rows\":"+raw+"}").rows;
        if(!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset) ||
           !rail.materials["world"].shader.isSupported || !rail.materials["glass"].shader.isSupported){
            graphicsFault="차량 셰이더 로드 오류 · "+SystemInfo.graphicsDeviceType+" · "+SystemInfo.graphicsDeviceName;
            Debug.LogError(graphicsFault);
        }
        font=RailAssets.Get<Font>("RailFont");SetUpLighting();StopAtPlatform();DrawScene();
    }
    void SetUpLighting()
    {
        eye=new GameObject("Driver camera").AddComponent<Camera>();eye.gameObject.AddComponent<AudioListener>();
        eye.nearClipPlane=.065f;eye.farClipPlane=290;eye.allowHDR=true;eye.allowMSAA=true;
        eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=new Color(.024f,.034f,.041f);
        eye.GetUniversalAdditionalCameraData().renderPostProcessing=true;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.36f,.39f,.40f);
        RenderSettings.ambientEquatorColor=new Color(.22f,.23f,.22f);RenderSettings.ambientGroundColor=new Color(.12f,.13f,.14f);
        RenderSettings.fog=true;RenderSettings.fogColor=new Color(.095f,.13f,.14f);RenderSettings.fogMode=FogMode.Exponential;RenderSettings.fogDensity=.004f;
        var volume=new GameObject("Film response").AddComponent<Volume>();volume.isGlobal=true;
        volume.sharedProfile=Resources.Load<VolumeProfile>("Optics/DrivingProfile");
        sun=NewLight("Diffuse fill",LightType.Directional,.55f,new Color(1f,.96f,.9f));sun.transform.rotation=Quaternion.Euler(58,130,0);
        sun.shadows=LightShadows.Soft;RenderSettings.sun=sun;
        lamps=new Light[5];for(int i=0;i<lamps.Length;i++){lamps[i]=NewLight("Platform luminaire",LightType.Point,4.6f,new Color(.98f,.97f,.88f));lamps[i].range=14;}
        carLights=gameObject.AddComponent<RailLighting>();
        carLights.Install(cars,stock!=null,rail);
    }
    static Light NewLight(string name,LightType type,float intensity,Color tint){
        var l=new GameObject(name).AddComponent<Light>();l.type=type;l.intensity=intensity;l.color=tint;return l;
    }
    float Marker(int idx)=>18300-rail.stations[idx].m;
    void StopAtPlatform(){stationEye=Marker(station)-27;}
    void FixedUpdate()
    {
        if(rail==null||settings||completed)return;
        float dt=Time.fixedDeltaTime;elapsed+=dt;
        if(doors==Doors.Closing||doors==Doors.Opening){
            bool opening=doors==Doors.Opening;doorTime+=dt;
            float t=Mathf.Clamp01((doorTime-(opening?.51f:.57f))/(opening?2.03f:2.75f));
            if(stock!=null)t=Mathf.Clamp01((doorTime-1.5f)/3f);
            float u=t*t*(3-2*t);leaf=opening?u:1-u;
            if(t>=1 && (stock==null || doorTime>=6f)){doors=opening?Doors.Open:Doors.Locked;
                if(!opening){target=Mathf.Max(6,station-1);approachTone=departureVoice=false;}
                if(opening&&station==6){completed=true;feedback="도영선 구간 운행 완료";}
            }
        }
        float grade=0;for(int i=0;i<cars.Length;i++)grade-=rail.Sample(RailAssets.FileM(m-9-18*i)).grade/cars.Length;
        float resistance=.012f+.00032f*v+.000030f*v*v;
        float cmd=(notch>0&&doors==Doors.Locked)?power[notch]*Mathf.Min(stock==null?.982f:3.5f/3.6f,10.77f/Mathf.Max(.1f,v)):0;
        traction=Mathf.MoveTowards(traction,cmd,(cmd>traction?.87f:1.52f)*dt);
        float required=notch==-6?1.28f:notch<0?brake[-notch]*1.11f:0;
        float demand=Mathf.Max(0,required-resistance);
        float reg=notch==-6?0:Mathf.Min(demand,Mathf.Min(.86f,10.77f/Mathf.Max(v,.1f)))*Mathf.Clamp01(v/2.5f);
        regen=Mathf.MoveTowards(regen,reg,1.6f*dt);air=Mathf.MoveTowards(air,Mathf.Max(0,demand-regen),(notch==-6?1.75f:.89f)*dt);
        float a=traction-regen-air-9.80665f*grade-resistance;float old=v;
        v=(doors!=Doors.Locked)?0f:Mathf.Max(0,v+a*dt);
        if(old<.0001f&&notch<=0)v=0;
        m+=(v+old)*.5f*(a<0&&v==0&&old>0?Mathf.Min(dt,-old/a):dt);
        if(doors!=Doors.Locked)return;
        if(!departureVoice&&m>Marker(station)+8&&v>1){departureVoice=true;audioRig.Announce(rail.stations[target].code);}
        if(!approachTone&&Marker(target)-m<158&&v>1){approachTone=true;audioRig.Platform("approach");}
        if(m>Marker(target)+5){notch=-6;feedback="정차 위치 초과 · 정지 후 정위치 복귀";}
    }
    static readonly float[] power={0,.155f,.32f,.5f,.74f,1};
    static readonly float[] brake={0,.19f,.38f,.58f,.79f,1};
    void Update(){
        if(rail==null)return;
        if(Input.GetKeyDown(KeyCode.UpArrow))Handle(notch+1);
        if(Input.GetKeyDown(KeyCode.DownArrow))Handle(notch-1);
        if(Input.GetKeyDown(KeyCode.C))ChangeView();if(Input.GetKeyDown(KeyCode.D))Door();
        if(Input.touchCount==1){var t=Input.GetTouch(0);
            if(t.phase==TouchPhase.Began)touchLook=!settings&&!lightsPanel&&t.position.y>Screen.height*.23f&&t.position.y<Screen.height*.85f;
            if(touchLook&&t.phase==TouchPhase.Moved){look.x+=t.deltaPosition.x/Screen.width*135;look.y=Mathf.Clamp(look.y+t.deltaPosition.y/Screen.height*79,-50,50);}
        }
        DrawScene();int near=Nearest();audioRig.Mix(v*3.6f,Mathf.Clamp(traction/.982f-regen/.86f,-1,1),view,m,stationEye,Mathf.Max(0,Mathf.Abs(m-Marker(near)+70)-78),v>.02f,cars,air);
    }
    void Handle(int n){if(completed||settings)return;if(n>0&&doors!=Doors.Locked){feedback="문 잠김 후 역행";return;}notch=Mathf.Clamp(n,-6,5);}
    int Nearest()=>Mathf.Abs(m-Marker(station)+72)<Mathf.Abs(m-Marker(target)+72)?station:target;
    bool Left(int i)=>i!=6&&rail.stations[i].side=="left";
    void Door(){
        if(completed||settings)return;
        if(doors==Doors.Open){doors=Doors.Closing;doorTime=0;audioRig.Door(false);feedback="";return;}
        if(doors!=Doors.Locked||v>.025f||notch>0)return;
        if(m-Marker(target)>5){m=Marker(target);v=traction=regen=0;notch=-5;feedback="정차 위치 복귀";return;}
        if(Mathf.Abs(m-Marker(target))>4){feedback="정지 표지 ±4 m 이내에서 개문";return;}
        station=target;doors=Doors.Opening;doorTime=0;audioRig.Door(true);
        feedback=string.Format("정차 오차 {0:+0.0;-0.0;0.0} m",m-Marker(station));
    }
    void ChangeView(){view=(view+1)%4;look=Vector2.zero;if(view==3)stationEye=Marker(Nearest())-27;}
    void DrawScene()
    {
        // Shift only at a standstill, when moving wheel/traction emitters are silent.
        if(v==0 && doors==Doors.Open && rail.RecenterAtStop(m)){
            foreach(var item in track)item.Value.transform.position=rail.TrackPosition(item.Key);
            crowdStation=-1;
        }
        int k=Mathf.FloorToInt(RailAssets.FileM(m)/40);
        if(k!=block){
            block=k;var gone=new List<int>();foreach(var e in track)if(Mathf.Abs(e.Key-k)>5)gone.Add(e.Key);
            foreach(int n in gone){Destroy(track[n]);track.Remove(n);}
            for(int n=Mathf.Max(-6,k-5);n<=Mathf.Min(464,k+5);n++){
                if(track.ContainsKey(n))continue;var part=RailAssets.Get<Mesh>("Track/"+n);if(!part)continue;
                var g=new GameObject("Track "+n);g.transform.SetParent(transform,false);g.transform.position=rail.TrackPosition(n);
                g.AddComponent<MeshFilter>().sharedMesh=part;g.AddComponent<MeshRenderer>().sharedMaterial=rail.materials["world"];track.Add(n,g);
            }
        }
        if(stock!=null)stock.Pose(rail,m,Left(station),leaf);
        else {
        for(int i=0;i<cars.Length;i++){
            float f=m-18*i-2.65f,r=m-18*i-15.35f;
            var pf=rail.SouthPoint(f);var dir=(pf-rail.SouthPoint(r)).normalized;
            cars[i].SetPositionAndRotation(pf+dir*2.65f,Quaternion.LookRotation(dir));
            for(int j=0;j<2;j++){float at=j==0?f:r;rail.named["truck_"+i+"_"+j].SetPositionAndRotation(rail.SouthPoint(at),rail.SouthFacing(at));}
        }
        Shader.SetGlobalVector("_RailMotion",new Vector4(Left(station)?leaf:0,Left(station)?0:leaf,Mathf.Repeat(m/.43f,2*Mathf.PI),0));
        }
        rail.named["lever"].localRotation=Quaternion.Euler(notch*.083f*Mathf.Rad2Deg,0,0);
        rail.named["speed_dial"].GetChild(0).localRotation=Quaternion.Euler(0,0,-140-260*Mathf.Clamp01(v*3.6f/140));
        rail.named["brake_pressure"].GetChild(0).localRotation=Quaternion.Euler(0,0,-140-260*air/1.28f*510f/700f);
        rail.named["line_pressure"].GetChild(0).localRotation=Quaternion.Euler(0,0,-140-260*(495+Mathf.Min(35,v*.58f))/700);
        rail.named["lock_lamp"].gameObject.SetActive(leaf<.01f);
        int near=Nearest();float marker=Marker(near);float side=Left(near)?-1:1;
        for(int i=0;i<lamps.Length;i++){
            float raw=Mathf.Floor(m/13)*13+(i-2)*13;bool at=raw>marker-154&&raw<marker+9;
            lamps[i].transform.position=rail.SouthPoint(raw)+rail.SouthFacing(raw)*new Vector3(at?1.85f*side:2.2f,4.35f,0);lamps[i].intensity=at?4.4f:.8f;
        }
        if(crowdStation!=near){crowdStation=near;carLights.SetStation(rail,marker);Resources.UnloadUnusedAssets();
            for(int i=0;i<people.Length;i++){float q=marker-11-i*8.3f;var rot=rail.SouthFacing(q);
                people[i].SetPositionAndRotation(rail.SouthPoint(q)+rot*new Vector3(side*(2.43f+.66f*Mathf.Abs(Mathf.Sin(i*3.9f))),1.10f,0),rot*Quaternion.Euler(0,-side*90+13*Mathf.Sin(i*8),0));}
        }
        foreach(var p in people)p.gameObject.SetActive(Mathf.Abs(m-marker+72)<240);
        OpposingService();
        var head=cars[0];Vector3 pos,aim;
        if(view==0){pos=head.TransformPoint(-.55f,2.66f,-1.96f);aim=head.TransformPoint(-.53f,2.33f,1.78f);}
        else if(view==1){pos=head.TransformPoint(-.15f,2.47f,-2.98f);aim=head.TransformPoint(.02f,2.19f,-13.34f);}
        else if(view==2){pos=head.TransformPoint(side*3.35f,2.57f,10.6f);aim=head.TransformPoint(0,2.03f,-4.2f);}
        else{pos=rail.SouthPoint(stationEye)+rail.SouthFacing(stationEye)*new Vector3(side*3.3f,2.69f,0);aim=rail.SouthPoint(Mathf.Clamp(m-4,stationEye-18,stationEye+23))+Vector3.up*2.13f;}
        eye.fieldOfView=fovs[view];eye.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(aim-pos)*Quaternion.Euler(-look.y,look.x,0));
    }
    static readonly float[] fovs={54,57,48,52};
    float Timetable(float n){int j=Mathf.FloorToInt(n);return Mathf.Lerp(opposingTimes[j],opposingTimes[j+1],n-j);}
    void OpposingService(){
        // Mirror the sampled stopping run in time and distance for northbound traffic.
        float clock=elapsed*2f;float at=RailAssets.FileM(m);float nearest=float.MaxValue,best=0;
        for(float tick=Mathf.Repeat(clock,374);tick<opposingTimes.Length-1;tick+=374){
            float front=18300-142-Timetable(tick);float dist=Mathf.Abs(front-72-at);
            if(dist<nearest){best=front;nearest=dist;}
        }
        for(int i=0;i<8;i++){
            float d=best-9-i*18;var t=opposite[i];bool vis=nearest<330&&d>=-148&&d<=18400;t.gameObject.SetActive(vis);
            if(vis){var first=rail.NorthPoint(d+5.94f);var last=rail.NorthPoint(d-5.94f);t.SetPositionAndRotation((first+last)*.5f,Quaternion.LookRotation(first-last));}
        }
    }
    void OnGUI(){
        if(!font||rail==null)return;
        float scale=Mathf.Min(Screen.width/1130f,Screen.height/525f);
        GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(scale,scale,1));
        float w=Screen.width/scale,h=Screen.height/scale;
        if(labelStyle==null){labelStyle=new GUIStyle(GUI.skin.label){font=font,fontSize=22};buttonStyle=new GUIStyle(GUI.skin.button){font=font,fontSize=20};}
        if(graphicsFault!=null)GUI.Label(new Rect(18,86,w-36,40),graphicsFault,labelStyle);
        GUI.Box(new Rect(14,12,440,72),"");
        GUI.Label(new Rect(27,16,427,34),rail.stations[doors==Doors.Locked?target:station].ko+"   "+rail.stations[doors==Doors.Locked?target:station].code,labelStyle);
        GUI.Label(new Rect(27,46,420,34),$"{v*3.6f:0} km/h    {Mathf.Max(0,Marker(target)-m):0} m    "+(notch>0?"P"+notch:notch==0?"N":"B"+(-notch)),labelStyle);
        if(GUI.Button(new Rect(w-260,12,124,49),views[view],buttonStyle))ChangeView();
        if(GUI.Button(new Rect(w-130,12,118,49),"소리 설정",buttonStyle)){settings=!settings;lightsPanel=false;}
        if(GUI.Button(new Rect(w-378,12,112,49),"등화",buttonStyle)){lightsPanel=!lightsPanel;settings=false;}
        if(lightsPanel){
            float left=w-378,top=69;
            GUI.Box(new Rect(left,top,364,110),"");
            string beam=carLights.Beam==0?"꺼짐":carLights.Beam==1?"감광":"상향";
            if(GUI.Button(new Rect(left+6,top+5,174,47),"전조등 · "+beam,buttonStyle))carLights.NextBeam();
            if(GUI.Button(new Rect(left+184,top+5,174,47),"후미등 · "+(carLights.Tail?"켜짐":"꺼짐"),buttonStyle))carLights.ToggleTail();
            if(GUI.Button(new Rect(left+6,top+57,174,47),"객실등 · "+(carLights.Cabin?"켜짐":"꺼짐"),buttonStyle))carLights.ToggleCabin();
            if(GUI.Button(new Rect(left+184,top+57,174,47),"운전실등 · "+(carLights.Desk?"켜짐":"꺼짐"),buttonStyle))carLights.ToggleDesk();
        }
        if(settings){
            if(v<.01f && GUI.Button(new Rect(w/2-184,h/2+132,368,46),stock==null?"1891편성으로 새 운전":"1001편성으로 새 운전",buttonStyle)){
                PlayerPrefs.SetInt("RailSim1891",stock==null?1:0);
                PlayerPrefs.Save();
                UnityEngine.SceneManagement.SceneManager.LoadScene(0);
                return;
            }
            float cx=w/2-184,cy=h/2-131;GUI.Box(new Rect(cx,cy,368,262),"");
            string[] titles={stock==null?"1001 구동음 · GTO":"1891 구동음 · 합성","차륜·이음매","차내 방송","출입문","승강장 소리"};
            bool[] old={audioRig.tractionEnabled,audioRig.runningEnabled,audioRig.announcements,audioRig.doorEnabled,audioRig.platformEnabled};
            for(int i=0;i<5;i++)if(GUI.Button(new Rect(cx+12,cy+8+i*49,344,45),titles[i]+(old[i]?"  켜짐":"  꺼짐"),buttonStyle))old[i]=!old[i];
            audioRig.tractionEnabled=old[0];audioRig.runningEnabled=old[1];audioRig.announcements=old[2];audioRig.doorEnabled=old[3];audioRig.platformEnabled=old[4];return;
        }
        if(!string.IsNullOrEmpty(feedback))GUI.Label(new Rect(18,h-115,w-36,40),feedback,labelStyle);
        float x=18;string[] keys={"− 제동","중립","역행 +",doors==Doors.Open?"문 닫기":"문 열기","차내 방송","발차음"};
        for(int i=0;i<keys.Length;i++){if(GUI.Button(new Rect(x,h-66,142,53),keys[i],buttonStyle)){
            switch(i){case 0:Handle(notch-1);break;case 1:Handle(0);break;case 2:Handle(notch+1);break;case 3:Door();break;
            case 4:audioRig.Announce(rail.stations[target].code);break;case 5:audioRig.Platform("depart1");break;}
        }x+=148;}
        if(completed&&GUI.Button(new Rect(w-159,h-127,146,50),"다시 운전",buttonStyle))UnityEngine.SceneManagement.SceneManager.LoadScene(0);
    }
    static readonly string[] views={"운전석","객실","차외","승강장"};
}
