using UnityEngine;
using System.Collections;

// A rolling, clocked visual replay. It never advances signals, scoring, or the audio callbacks.
public sealed partial class RailDrive
{
    struct Sample
    {
        public float at,speed,handle,open,clock,age,travel,regeneration,pressure;
        public int stop,next,direction;
        public Doors state;
        public bool signal;
        public float signalAt,signalGap;
    }
    readonly Sample[] frames=new Sample[1801];
    int writer,count,priorView;
    float sinceSample,playAt,reviewSpeed=1;
    bool replaying,photoMode,playing,shoot;
    Sample live;
    Vector2 priorAngles;
    float priorFov,priorEV,priorCarPos,priorPlatform,priorX,priorHeight,priorAcross,priorFree,priorOrbit,priorPivot,priorEdge;
    string shot="";
    Sample Take()=>new Sample{at=m,speed=v,handle=notch,open=leaf,clock=elapsed,age=openAge,
        travel=traction,regeneration=regen,pressure=air,stop=station,next=target,direction=motionSign,
        state=doors,signal=redSignal,signalAt=signalAlong,signalGap=gapToSignal};
    void Apply(Sample a,Sample b,float t)
    {
        m=Mathf.Lerp(a.at,b.at,t);v=Mathf.Lerp(a.speed,b.speed,t);notch=(int)a.handle;
        leaf=Mathf.Lerp(a.open,b.open,t);elapsed=Mathf.Lerp(a.clock,b.clock,t);openAge=a.age;
        traction=a.travel;regen=a.regeneration;air=a.pressure;station=a.stop;target=a.next;
        motionSign=a.direction;doors=a.state;redSignal=a.signal;signalAlong=a.signalAt;gapToSignal=a.signalGap;
    }
    void ClearTape(){writer=count=0;sinceSample=0;}
    void RecordStep()
    {
        if((sinceSample-=Time.deltaTime)>0&&count!=0)return;
        sinceSample=.05f;frames[writer]=Take();writer=(writer+1)%frames.Length;count=Mathf.Min(count+1,frames.Length);
    }
    Sample Frame(int i)=>frames[(writer+frames.Length-count+i)%frames.Length];
    float Span=>count<2?0:Frame(count-1).clock-Frame(0).clock;
    void Review(bool replay)
    {
        if(replay&&Span<.25f){panelNotice="기록이 부족해요. 잠시 운행한 뒤 재생하세요.";return;}
        SnapshotWalkers();
        settings=false;replaying=replay;photoMode=!replay;playing=replay;
        priorView=view;priorAngles=angles;priorFov=lens;priorCarPos=cabinAlong;priorPlatform=stationEye;
        priorX=lateral;priorHeight=height;priorAcross=walkAcross;priorFree=freeAlong;priorOrbit=orbitDistance;priorPivot=orbitPivot;priorEdge=platformAcross;priorEV=userEV;live=Take();
        AudioListener.pause=true;playAt=0;shot="";
        SelectView(replay?2:4);
        if(!replay){freeAlong=m+5;angles=smoothAngles=new Vector2(platformSide>0?210:150,-5);}
    }
    void FinishReview()
    {
        Apply(live,live,0);RestoreWalkers();replaying=photoMode=playing=false;
        userEV=priorEV;SelectView(priorView);angles=smoothAngles=priorAngles;lens=priorFov;
        cabinAlong=priorCarPos;stationEye=priorPlatform;lateral=priorX;height=priorHeight;walkAcross=priorAcross;freeAlong=priorFree;orbitDistance=priorOrbit;orbitPivot=priorPivot;platformAcross=priorEdge;
        AudioListener.pause=false;audioRig.ResetMotion(m);DrawScene();
    }
    void ReviewStep()
    {
        ReadCameraInput();
        if(replaying){
            if(playing)playAt=Mathf.Min(Span,playAt+Time.unscaledDeltaTime*reviewSpeed);
            if(playAt>=Span)playing=false;
            float desired=Frame(0).clock+playAt;
            int lo=0,hi=count-1;
            while(hi-lo>1){int k=(lo+hi)/2;if(Frame(k).clock<=desired)lo=k;else hi=k;}
            Sample a=Frame(lo),b=Frame(hi);
            Apply(a,b,Mathf.InverseLerp(a.clock,b.clock,desired));
        }
        DrawScene();
    }
    IEnumerator Capture()
    {
        shoot=true;
        yield return new WaitForEndOfFrame();
        string file="Asakusa_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+".png";
        ScreenCapture.CaptureScreenshot(file);
        yield return null;
        yield return null;
        shot="저장 요청  /  "+file;shoot=false;
    }
    void ReviewHud(float w,float h)
    {
        if(shoot)return;
        Fill(14,12,385,46,Panel);
        TextAt(30,13,350,44,replaying?"REPLAY     "+playAt.ToString("0.0")+"  /  "+Span.ToString("0.0")+" s":"PHOTO    /    "+eye.fieldOfView.ToString("0")+"°    EV  "+Signed(userEV),19,Ink);
        if(Key(w-135,12,120,49,"운전 복귀",Teal,true)){FinishReview();return;}
        if(Key(w-276,12,131,49,viewNames[view],Ink))ChangeView();
        float y=h-68;
        if(replaying){
            if(Key(14,y,120,53,playing?"일시 정지":"재생",Teal,true)){if(playAt>=Span)playAt=0;playing=!playing;}
            if(Key(142,y,88,53,reviewSpeed.ToString("0.##")+"x",Ink))reviewSpeed=reviewSpeed==1?.25f:reviewSpeed==.25f?.5f:reviewSpeed==.5f?2:1;
            playAt=GUI.HorizontalSlider(new Rect(250,y+18,w-428,38),playAt,0,Span);
        }else{
            if(Key(14,y,100,52,"노출 −",Muted))userEV=Mathf.Max(-2,userEV-.25f);
            if(Key(122,y,100,52,"노출 +",Ink))userEV=Mathf.Min(2,userEV+.25f);
            if(Key(234,y,100,52,"높이 −",Muted)){view=4;height=Mathf.Max(.28f,height-.25f);}
            if(Key(342,y,100,52,"높이 +",Ink)){view=4;height=Mathf.Min(8.16f,height+.25f);}
            TextAt(460,y,w-626,52,"한 손 회전   /   두 손 이동 및 줌",17,Ink);
        }
        if(Key(w-149,y,134,52,"PNG 촬영",Teal,true))StartCoroutine(Capture());
        if(shot!="")TextAt(18,y-45,600,36,shot,16,Ink);
    }
    int inspectView;
    static readonly string[] inspectionTitles={"","전조등 · 측면","전면 · 승강장","레일 · 체결구","기둥 · 바닥","점자 · 스크린도어","운전실 · 계기","분기기 · 배선","교차 레일","침목 · 배수로","콘크리트 판 · 연결선"};
    void MenuCamera()
    {
        float s=Time.unscaledTime;
        var cab=cars[0];
        if(inspectView>0){
            Vector3 from,to;float fov=42;
            float z=stock==null?.04f:-.338f;
            float y=stock==null?3.242f:3.08f;
            if(inspectView>=7){
                // No substitute models or preview materials. These pages are live in the A20 streaming window.
                float along=inspectView==7?8f:inspectView==8?30f:inspectView==9?140f:252f;
                var facing=rail.SouthFacing(along);
                Vector3 focus=rail.SouthPoint(along);
                switch(inspectView){
                    case 7:from=new Vector3(.22f,.87f,-1.58f);to=new Vector3(.98f,-.077f,0);fov=48;break;
                    case 8:from=new Vector3(1.12f,2.38f,-6.3f);to=new Vector3(1.9f,.03f,.1f);fov=39;break;
                    case 9:from=new Vector3(-.36f,.98f,-1.56f);to=new Vector3(-.54f,-.1f,.24f);fov=56;break;
                    default:from=new Vector3(.1f,.95f,-1.31f);to=new Vector3(.05f,-.13f,.05f);fov=60;break;
                }
                eye.transform.SetPositionAndRotation(focus+facing*from,facing*Quaternion.LookRotation(to-from));
                eye.fieldOfView=fov;return;
            }
            switch(inspectView){
                case 1:from=new Vector3(-1.58f,y+.084f,z+.46f);to=new Vector3(-1.06f,y,z);fov=35;break;
                case 2:from=new Vector3(.31f,2.32f,5.1f);to=new Vector3(0,2.09f,-.5f);fov=45;break;
                case 3:from=new Vector3(.086f,.52f,.57f);to=new Vector3(.58f,-.084f,1.67f);fov=52;break;
                case 4:from=new Vector3(-2.86f,2.55f,-.39f);to=new Vector3(-4.9f,2.48f,-3.28f);fov=59;break;
                case 5:from=new Vector3(-2.56f,1.614f,-1.53f);to=new Vector3(-2.06f,1.137f,-2.29f);fov=56;break;
                default:from=new Vector3(-.52f,2.58f,-1.83f);to=new Vector3(-.386f,2.164f,-.89f);fov=46;break;
            }
            eye.transform.SetPositionAndRotation(cab.TransformPoint(from),cab.rotation*Quaternion.LookRotation(to-from));
            eye.fieldOfView=fov;return;
        }
        var eyeAt=cab.TransformPoint(-3.24f,2.57f+.083f*Mathf.Cos(s*.23f),4.75f+Mathf.Sin(s*.21f)*.58f);
        eye.transform.SetPositionAndRotation(eyeAt,Quaternion.LookRotation(cab.TransformPoint(1.58f,2.13f,-1.25f)-eyeAt));
        eye.fieldOfView=44;
    }
}
