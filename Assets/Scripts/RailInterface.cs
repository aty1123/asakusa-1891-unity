using UnityEngine;

public sealed partial class RailDrive
{
    static readonly Color Vermilion=new Color32(244,70,68,255),FogInk=new Color32(16,22,31,255);
    int dutyOption;
    static readonly string[] dutyTitles={"직접 운전","자동 운전","자유 운전","센가쿠지행"};
    static readonly string[] dutyInfo={"평일 첫차 시간대  /  신호 및 정차 보호","정차와 출발, 출입문을 자동으로 제어","보호 해제  /  문을 연 채 주행 가능","게이큐선 분기역까지 14개 역 운행"};
    static readonly string[] switchLabels={"전조등","객실등","운전실","후미등","비상"};
    void Menu(float w,float h)
    {
        if(!startScreen)return;
        if(inspectView>0){
            if(shoot)return;
            Fill(12,12,415,48,Panel);
            TextAt(26,12,395,48,"A20   /   "+Application.version+"   /   "+inspectionTitles[inspectView],18,Ink);
            if(Key(w-144,12,132,49,"메뉴 복귀",Teal,true)){inspectView=0;shot="";return;}
            if(Key(14,h-67,114,52,"이전",Muted))inspectView=inspectView==1?inspectionTitles.Length-1:inspectView-1;
            if(Key(137,h-67,114,52,"다음",Teal,true))inspectView=inspectView%(inspectionTitles.Length-1)+1;
            if(Key(w-325,h-67,165,52,"전조등  "+(carLights.Beam==0?"꺼짐":carLights.Beam==1?"감광":"상향"),Amber))carLights.NextBeam();
            if(Key(w-151,h-67,138,52,"PNG 촬영",Teal,true))StartCoroutine(Capture());
            if(shot!="")TextAt(14,h-111,610,40,shot,16,Ink);
            return;
        }
        if(Key(w-228,18,199,50,"실제 모델 확인",Teal,true)){inspectView=1;shot="";return;}
        Fill(0,0,w,h,new Color(.03f,.04f,.07f,.105f));
        Fill(0,0,438,h,new Color(.036f,.053f,.078f,.965f));
        for(int i=0;i<60;i++)Fill(438+i*3,0,3,h,new Color(.036f,.053f,.078f,.84f*Mathf.Pow(1-i/60f,2)));
        float x=38,y=(h-514)/2;
        Fill(x,y+20,38,7,Vermilion);Fill(x+42,y+20,14,7,Vermilion);
        TextAt(x+73,y+8,310,33,"TOKYO    /    ASAKUSA LINE",15,Muted,TextAnchor.MiddleLeft,true);
        TextAt(x-2,y+45,399,64,"아사쿠사선",45,Ink,TextAnchor.MiddleLeft,true);
        TextAt(x,y+107,392,28,"A20   오시아게     ›     "+(dutyOption==3?"A07   센가쿠지":"A01   니시마고메"),19,Ink);
        Fill(x,y+152,367,1,Edge);
        TextAt(x,y+159,190,30,"01     운전 차량",14,Muted);
        if(Key(x,y+193,177,51,"1001F   /   8량",stock==null?Teal:Ink,stock==null)&&stock!=null)Reload(false);
        if(Key(x+187,y+193,180,51,"1891F   /   4량",stock!=null?Teal:Ink,stock!=null)&&stock==null)Reload(true);
        TextAt(x,y+255,302,30,"02     운전 방식",14,Muted);
        for(int i=0;i<4;i++){
            if(Key(x+(i%2)*187,y+287+55*(i/2),180,48,dutyTitles[i],dutyOption==i?Ink:Muted,dutyOption==i)){dutyOption=i;PlayerPrefs.SetInt("DutyChoice",i);}
        }
        TextAt(x,y+393,385,36,dutyInfo[dutyOption],16,dutyOption==2?Amber:Muted);
        if(Key(x,y+442,367,58,"운행 시작                            ›",Vermilion,true))BeginRun(dutyOption);
        Fill(w-298,h-83,269,58,Panel);
        TextAt(w-282,h-82,240,27,stock==null?"KEIKYU   1001F   /   GTO":"KEIKYU   1891F   /   RailSim",17,Ink,TextAnchor.MiddleLeft,true);
        TextAt(w-282,h-58,240,28,"URP    ULTRA     ·     "+Application.version,13,Muted);
    }
    void Utility(float w,float h)
    {

        if(view==1||view==3){
            float px=19,py=h-257;
            if(Repeat(px+56,py,"▲"))walkInput.y=1;
            if(Repeat(px,py+54,"◀"))walkInput.x=-1;
            if(Repeat(px+112,py+54,"▶"))walkInput.x=1;
            if(Repeat(px+56,py+108,"▼"))walkInput.y=-1;
            if(Key(px+182,py+54,106,54,view==1?"하차":"승차",Teal))Transfer();
        }else if(view==0){
            if(Key(w-138,85,126,45,"운전대 보기",Ink)){
                angles=new Vector2(18f,-21f);lens=6;interiorShift=new Vector2(.15f,.04f);
            }
            if(angles.y< -13){
                for(int i=0;i<5;i++){
                    Vector3 pt=eye.WorldToScreenPoint(paddles[i].position);if(pt.z<=0)continue;
                    Rect a=Screen.safeArea;float k=LayoutScale(a);
                    float x=(pt.x-a.x)/k,b=(a.yMax-pt.y)/k;
                    if(b>h-88||b<128)continue;
                    float ty=b-(i%2==0?74:45);
                    Fill(x-22,ty,44,21,Panel);Fill(x,ty+21,1,b-ty-30,Muted);
                    TextAt(x-22,ty,44,21,switchLabels[i],12,i==4?Red:Ink,TextAnchor.MiddleCenter);
                }
            }
        }
        if(Key(w-138,h*.50f-25,126,51,autoDrive?"자동 운전":"수동 운전",autoDrive?Teal:Ink,autoDrive))SetAuto(!autoDrive);
        Fill(w-138,h*.50f+29,126,39,Panel);
        TextAt(w-137,h*.50f+29,124,39,FreeDoors?"문 연동 해제":"제한  "+nominalLimit.ToString("0"),16,FreeDoors||v*3.6f>nominalLimit?Amber:Muted,TextAnchor.MiddleCenter,true);
        if(view==0 && angles.y< -13 && !autoDrive)TextAt(14,96,435,33,"핸들을 아래로 당겨 역행  /  위로 밀어 제동",16,Ink);
    }
    bool Repeat(float x,float y,string title)
    {
        bool down=GUI.RepeatButton(new Rect(x,y,54,53),GUIContent.none,touchKey);
        Fill(x,y,54,53,down?Teal:Panel);
        TextAt(x,y,54,53,title,20,down?Panel:Ink,TextAnchor.MiddleCenter,true);
        return down;
    }
    void PhysicalPanel(float x,float y)
    {
        if(Key(x,y,317,49,"열차 충돌    "+State(physicsOn),physicsOn?Teal:Muted,physicsOn))physicsOn=!physicsOn;
        if(Key(x+331,y,321,49,"곡선 탈선    "+State(bendOn),Ink,bendOn))bendOn=!bendOn;
        if(Key(x,y+56,317,49,"점착    "+(grip==0?"낮음":grip==1?"보통":"높음"),Ink))grip=(grip+1)%3;
        if(Key(x+331,y+56,321,49,"차체 강도    "+(crush==0?"높음":crush==1?"보통":"낮음"),Ink))crush=(crush+1)%3;
        if(Key(x,y+112,317,49,"연결기 파손    "+State(breakCouplers),Ink,breakCouplers))breakCouplers=!breakCouplers;
        if(Key(x+331,y+112,321,49,"정지 신호 고정    "+State(stopTest),stopTest?Amber:Muted,stopTest))stopTest=!stopTest;
        TextAt(x,y+171,650,42,"인게임 실험용 추정치  /  대기 열차는 주행 설정에서 배치",16,Muted);
    }
    void LensPanel(float x,float y)
    {
        Option(x,y,"실시간 반사",ref probeOn);
        Option(x+331,y,"표면 깊이  POM",ref parallax);
        Option(x,y+56,"화면 공간 음영",ref occlusion);
        Option(x+331,y+56,"빛 산란 · 먼지",ref atmosphere);
        Option(x,y+112,"구간별 노출 보정",ref adaptation);
        Option(x+331,y+112,"가변 해상도",ref adaptiveScale);
        TextAt(x,y+169,651,40,$"현재   {1/Mathf.Max(.001f,frameCost):0} FPS       렌더 배율   {(activePipeline?activePipeline.renderScale:1)*100:0}%       MSAA 4X",17,Muted);
    }
    void Option(float x,float y,string s,ref bool active)
    {
        if(Key(x,y,321,49,s+"   "+State(active),active?Teal:Muted,active))active=!active;
    }
    void ReviewPanel(float x,float y)
    {
        if(Key(x,y,318,52,"포토 모드",Ink))Review(false);
        if(Key(x+330,y,322,52,$"주행 재생   {Span:0.0}초",Teal,true))Review(true);
        if(Key(x,y+62,318,52,"승객    "+(crowd==0?"없음":crowd==1?"보통":"혼잡"),Ink))crowd=(crowd+1)%3;
        if(Key(x+330,y+62,322,52,"승강장 문    "+State(platformDoors),Ink,platformDoors))platformDoors=!platformDoors;
        TextAt(x,y+123,650,32,panelNotice==""?"리플레이는 최근 주행 장면을 무음으로 재생해요.":panelNotice,16,Muted);
        if(Key(x,y+165,652,49,"운행 종료 후 첫 화면",Amber))Reload(stock!=null);
    }
    void SchedulePanel(float x,float y)
    {
        TextAt(x,y,649,29,"평일    05:33    오시아게 출발     /     현재    "+Clock(TimeNow),18,Teal);
        for(int j=0;j<5;j++){
            int index=Mathf.Clamp(NextStop+1,4,19)-j;
            var stop=rail.stations[index];float top=y+36+j*35;
            Fill(x,top,650,33,index==NextStop?Edge:Surface);
            Color tint=index==NextStop?Ink:Muted;
            TextAt(x+15,top,220,32,stop.code+"     "+stop.ko,16,tint);
            TextAt(x+255,top,150,32,Clock(departureMinutes*60+minutes[index]*60).Substring(0,5)+(index==0?" 도착":" 출발"),16,tint);
            TextAt(x+433,top,190,32,Distance(Marker(index)-m),16,tint,TextAnchor.MiddleRight);
        }
    }
}
