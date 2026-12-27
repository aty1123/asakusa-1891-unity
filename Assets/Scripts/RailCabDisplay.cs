using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public sealed partial class RailDrive
{
    static readonly Color Panel = new Color32(14, 24, 34, 239), Surface = new Color32(31, 46, 61, 255),
        Edge = new Color32(63, 81, 96, 255), Ink = new Color32(241, 245, 242, 255),
        Muted = new Color32(169, 189, 198, 255), Teal = new Color32(95, 224, 194, 255),
        Amber = new Color32(255, 186, 100, 255), Red = new Color32(255, 110, 104, 255);
    static readonly string[] tabs = { "카메라", "조명 · 화면", "소리", "운행", "주행 설정", "차량 물리", "그래픽", "촬영 · 환경", "시각표" };
    static readonly string[] doorStates = { "열림", "닫는 중", "잠김", "여는 중" };
    GUIStyle lettering, touchKey;
    int tab, stops, preciseStops;
    float errorTotal, lastError;
    bool recovered, hidden, assist = true;
    string lastStopText = "";
    int NextStop => doors!=Doors.Locked && station==target?Mathf.Clamp(station-motionSign,LastStopIndex,19):target;
    float Remaining => DirectedGap(Marker(NextStop));
    string HandleName => notch == -6 ? "EB" : notch < 0 ? "B" + -notch : notch > 0 ? "P" + notch : "N";
    Color HandleColor => notch == -6 ? Red : notch < 0 ? Amber : notch > 0 ? Teal : Ink;

    void RecordArrival(float error)
    {
        if (recovered) lastStopText = "정위치 복귀 · 정차 기록 제외";
        else
        {
            lastError = error;
            stops++;
            errorTotal += Mathf.Abs(error);
            if (Mathf.Abs(error) <= 1) preciseStops++;
            lastStopText = "정차 오차  " + Signed(error) + " m";
        }
        recovered = false;
    }
    static string Signed(float value) => value.ToString("+0.0;-0.0;0.0");
    static string Distance(float value) => value >= 1000 ? (value / 1000).ToString("0.00") + " km" :
        value.ToString(value < 10 ? "0.0" : "0") + " m";
    static float LayoutScale(Rect safe) => Mathf.Max(.1f, Mathf.Min(safe.width / 1130, safe.height / 525));
    bool HudCaptures(Vector2 pixel)
    {
        Rect a = Screen.safeArea;
        if (!a.Contains(pixel) || settings || completed) return true;
        float scale = LayoutScale(a);
        float y = (a.yMax - pixel.y) / scale;
        float x = (pixel.x - a.x) / scale;
        float w = a.width / scale, h = a.height / scale;
        if(photoMode||replaying)return y<75||y>h-82;
        if (hidden) return y < 66 && x > w - 110;
        if(x>w-147&&(y<140||Mathf.Abs(y-h*.5f)<76))return true;
        if((view==1||view==3)&&x<318&&y>h-278)return true;
        if (view == 4 && x > w - 116 && y >= 84 && y <= 140) return true;
        return (y < 84 && (x < 760 || x > w - 343)) || y > h - 91;
    }
    void OpenPanel(int page)
    {
        panelNotice=""; settings = true; tab = page; AudioListener.pause = true;
    }
    void ClosePanel() { settings = false; AudioListener.pause = false; }
    void OnDisable() { AudioListener.pause = false; }
    void Reload(bool use1891)
    {
        ClosePanel();
        PlayerPrefs.SetInt("RailSim1891", use1891 ? 1 : 0);
        PlayerPrefs.Save();
        SceneManager.LoadScene(0);
    }
    void OnGUI()
    {
        if (!font || rail == null || !eye || !carLights) return;
        if (lettering == null)
        {
            lettering = new GUIStyle {font = font, clipping = TextClipping.Clip, wordWrap = false};
            touchKey = new GUIStyle();
            assist = PlayerPrefs.GetInt("RailAssist", 1) != 0;
        }
        var a = Screen.safeArea;
        if (a.width < 1 || a.height < 1) return;
        float scale = LayoutScale(a), w = a.width / scale, h = a.height / scale;
        var previous = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(new Vector3(a.x, Screen.height - a.yMax, 0), Quaternion.identity, new Vector3(scale, scale, 1));
        try
        {
            if(startScreen){Menu(w,h);return;}
            if(photoMode||replaying){ReviewHud(w,h);return;}
            if (incident) { IncidentHud(w,h); return; }
            if (completed) { Results(w, h); return; }
            if (settings) { ControlsPanel(w, h); return; }
            if (hidden)
            {
                if (Key(w - 100, 12, 88, 48, "HUD 표시", Muted)) hidden = false;
                return;
            }
            TopBar(w);
            if (view == 4)
            {
                if (Key(w - 112, 88, 47, 50, "−", Muted)) height = Mathf.Max(1, height - .5f);
                if (Key(w - 61, 88, 47, 50, "+", Muted)) height = Mathf.Min(9, height + .5f);
            }
            DrivingDesk(w, h);Utility(w,h);
            if (!string.IsNullOrEmpty(graphicsFault)) TextAt(14, 90, w - 28, 36, graphicsFault, 16, Red);
        }
        finally { GUI.matrix = previous; }
    }

    static void Fill(float x, float y, float w, float h, Color c)
    {
        if (Event.current.type != EventType.Repaint) return;
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, 0);
    }
    void TextAt(float x, float y, float w, float h, string text, int size, Color color,
                TextAnchor align = TextAnchor.MiddleLeft, bool bold = false)
    {
        if (Event.current.type != EventType.Repaint) return;
        lettering.normal.textColor = color; lettering.fontSize = size;
        lettering.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal; lettering.alignment = align;
        GUI.Label(new Rect(x, y, w, h), text, lettering);
    }
    bool Key(float x, float y, float w, float h, string title, Color c, bool active = false)
    {
        var bounds = new Rect(x, y, w, h);
        bool pressed = GUI.Button(bounds, GUIContent.none, touchKey);
        if(Event.current.type==EventType.Repaint)GUI.DrawTexture(bounds,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,active?c:Edge,0,8);
        bool held = GUIUtility.hotControl != 0 && bounds.Contains(Event.current.mousePosition);
        bool primary=c==Vermilion;
        if(Event.current.type==EventType.Repaint)GUI.DrawTexture(new Rect(x+1,y+1,w-2,h-2),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,held?Color.Lerp(Surface,c,.38f):primary?Vermilion:active?Color.Lerp(Panel,c,.13f):Surface,0,7);
        if(primary)c=Color.white;
        TextAt(x + 3, y, w - 6, h, title, 17, c, TextAnchor.MiddleCenter, active);
        return pressed;
    }
    void TopBar(float w)
    {
        var current = rail.stations[station]; var next = rail.stations[NextStop];
        Fill(12, 12, 370, 66, Panel); Fill(12, 12, 4, 66, Teal);
        TextAt(28, 16, 222, 19, "ASAKUSA  " + Application.version + "   /   " + (stock == null ? "1001F" : "1891F"), 13, Muted);
        TextAt(28, 34, 230, 34, current.ko + "  ›  " + next.ko, 20, Ink, TextAnchor.MiddleLeft, true);
        TextAt(260, 33, 104, 35, next.code, 23, Teal, TextAnchor.MiddleRight, true);
        float progress = Mathf.InverseLerp(Marker(station), Marker(NextStop), m);
        Fill(16, 75, 366, 3, Edge); Fill(16, 75, 366 * progress, 3, Teal);
        string direction=reverser>0?"전진":reverser<0?"후진":"방향 중립";
        float mid=390;
        if(Key(mid,12,100,50,direction,Teal))OpenPanel(4);
        bool ahead=gapToSignal>=0&&gapToSignal<250;
        if(Key(mid+113,12,252,32,Clock(TimeNow)+"     /     시각표",Ink))OpenPanel(8);
        TextAt(mid+113,44,266,28,(protection?"보호 ON":"보호 OFF")+
            (ahead?(redSignal?"   정지  ":"   진행  ")+Distance(gapToSignal):""),16,ahead&&redSignal?Red:Muted);
        if (Key(w - 336, 12, 140, 50, viewNames[view], Teal)) OpenPanel(0);
        if (Key(w - 188, 12, 92, 50, "설정", Ink)) OpenPanel(1);
        if (Key(w - 88, 12, 76, 50, "숨김", Muted)) hidden = true;
    }
    void DrivingDesk(float w, float h)
    {
        float y = h - 80;
        float right = w - 12;
        Fill(12, y, 210, 68, Panel);
        Fill(12, y, 3, 68, HandleColor);
        TextAt(26, y - 3, 85, 55, (v * 3.6f).ToString("0"), 39, Ink, TextAnchor.MiddleLeft, true);
        TextAt(29, y + 43, 61, 21, "km/h", 13, Muted);
        TextAt(114, y + 1, 96, 42, HandleName, 28, HandleColor, TextAnchor.MiddleRight, true);
        for (int i = -6; i <= 5; i++)
        {
            bool filled = notch < 0 ? i < 0 && i >= notch : i >= 0 && i <= notch;
            Fill(112 + (i + 6) * 8, y + 49, 6, i == 0 ? 12 : 8, filled ? HandleColor : Edge);
        }
        if (Key(230, y, 100, 68, "−  제동", Amber, notch < 0)) Handle(notch - 1);
        if (Key(336, y, 76, 68, "중립", Ink, notch == 0)) Handle(0);
        if (Key(418, y, 100, 68, "역행  +", Teal, notch > 0)) Handle(notch + 1);
        var next = rail.stations[NextStop];
        float remaining = Remaining;
        float usable = right - 316 - 532;
        Fill(526, y, usable, 68, Panel);
        string side = Left(NextStop) ? "왼쪽" : "오른쪽";
        TextAt(538, y + 4, usable - 20, 22, $"{next.code}   {side} 승강장", 14, Muted);
        TextAt(538, y + 25, usable - 20, 38, Distance(remaining), 26, Ink, TextAnchor.MiddleLeft, true);
        if (Key(right - 310, y, 122, 68, doors == Doors.Open ? "문 닫기" : doors == Doors.Locked ? (protection && remaining < -4 && v < .025f ? "정위치 복귀" : "문 열기") : doorStates[(int)doors], Teal))
            {if(autoDrive)SetAuto(false);Door();}
        if (Key(right - 182, y, 86, 68, "방송", Ink)) AnnounceNext(true);
        if (Key(right - 90, y, 90, 68, "발차음", Ink)) StationChime("depart1",view==3?platformStation:Nearest());

        string hint = feedback;
        if (doors == Doors.Closing || doors == Doors.Opening) hint = "출입문 " + doorStates[(int)doors];
        else if (doors == Doors.Open && string.IsNullOrEmpty(hint)) hint = "출입문 열림 · 닫힘을 확인한 후 역행";
        else if (assist && doors == Doors.Locked && v > .35f && remaining >= 0 && remaining < 230)
        {
            // The service guide uses the same B4 deceleration as the simulation, with one second for application.
            float grade = -rail.Sample(RailAssets.FileM(m - 9)).grade;
            float decel = Mathf.Max(.25f, brake[4] * 1.11f + 9.80665f * grade * motionSign);
            float estimate = v + v * v / (2 * decel);
            hint = $"B4 예상 제동거리  {estimate:0} m   ·   " + (estimate >= remaining ? "제동 확인" : $"여유  {remaining - estimate:0} m");
        }
        if (assist && doors == Doors.Locked && remaining < 12 && remaining > -8)
        {
            // A signed stop ruler: marker centre is the stopping point, green is the door-release window.
            float gx = w - 322, gy = y - 52;
            Fill(gx, gy, 310, 46, Panel);
            TextAt(gx + 10, gy + 2, 116, 40, Signed(-remaining) + " m", 19, Ink, TextAnchor.MiddleLeft, true);
            Fill(gx + 126, gy + 24, 172, 2, Edge);
            float window=platformDoors?Berth*10:40;
            Fill(gx + 212-window, gy + 22, 2*window, 5, Teal);
            Fill(gx + 211, gy + 14, 2, 22, Ink);
            Fill(gx + 210 + Mathf.Clamp(-remaining * 10, -83, 83), gy + 9, 5, 29, Amber);
        }
        if((view==1||view==3)&&!string.IsNullOrEmpty(feedback)){
            Fill(322,y-39,406,32,Panel);TextAt(337,y-39,380,32,feedback,15,Muted);
        }
        if (!string.IsNullOrEmpty(hint) && view!=1 && view!=3)
        {
            Fill(12, y - 36, 450, 30, Panel);
            TextAt(25, y - 36, 425, 30, hint, 15, remaining < 0 ? Amber : Ink);
        }
    }
    void ControlsPanel(float w, float h)
    {
        Fill(0, 0, w, h, new Color(0, .025f, .045f, .64f));
        float x = (w - 694) / 2+96, y = (h - 438) / 2;
        Fill(x-194,y,186,438,Panel);Fill(x,y,694,438,Panel);Fill(x+20,y+64,649,1,Edge);
        TextAt(x + 22, y + 12, 495, 42, "ASAKUSA    /    "+tabs[tab], 22, Ink, TextAnchor.MiddleLeft, true);
        if (Key(x + 580, y + 10, 96, 48, "운전 복귀", Teal)) { ClosePanel(); return; }
        for (int i = 0; i < tabs.Length; i++)
            if(Key(x-187,y+6+i*47,172,43,"0"+(i+1)+"     "+tabs[i],i==tab?Teal:Muted,i==tab)){tab=i;panelNotice="";}
        float left=x+20,top=y+101;
        Fill(left,y+368,650,1,Edge);
        TextAt(left,y+373,652,53,"v"+Application.version+"    /    "+(stock!=null?"1891F":"1001F")+"       /       "+Clock(TimeNow)+"       /       "+(autoDrive?"자동 운전":protection?"수동 운전":"자유 운전"),15,Muted);
        if (tab == 0)
        {
            for (int i = 0; i < viewNames.Length; i++)
                if (Key(left + (i % 3) * 222, top + (i / 3) * 58, 210, 50, viewNames[i], i == view ? Teal : Ink, i == view))
                { SelectView(i); ClosePanel(); return; }
            if (Key(left + 444, top + 124, 210, 50, "시점 초기화", Muted)) { ResetView(); ClosePanel(); return; }
            if (view == 4)
            {
                if (Key(left, top + 124, 150, 50, "높이 −", Ink)) height = Mathf.Max(1, height - .5f);
                if (Key(left + 160, top + 124, 150, 50, "높이 +", Ink)) height = Mathf.Min(9, height + .5f);
                TextAt(left + 326, top + 124, 114, 50, $"높이  {height:0.0} m", 18, Muted);
            }
            TextAt(left, top + 181, 654, 44, "한 손가락으로 둘러보기  ·  두 손가락으로 이동  ·  핀치로 확대", 16, Muted);
        }
        else if (tab == 1)
        {
            string beam = carLights.Beam == 0 ? "꺼짐" : carLights.Beam == 1 ? "감광" : "상향";
            if (Key(left, top, 319, 50, "전조등   " + beam, Amber, carLights.Beam > 0)) carLights.NextBeam();
            if (Key(left + 332, top, 319, 50, "후미등   " + State(carLights.Tail), Ink, carLights.Tail)) carLights.ToggleTail();
            if (Key(left, top + 58, 319, 50, "객실등   " + State(carLights.Cabin), Ink, carLights.Cabin)) carLights.ToggleCabin();
            if (Key(left + 332, top + 58, 319, 50, "운전실등   " + State(carLights.Desk), Ink, carLights.Desk)) carLights.ToggleDesk();
            var cameraData = eye.GetUniversalAdditionalCameraData();
            if (Key(left, top + 116, 651, 50, "후처리   " + State(cameraData.renderPostProcessing), Teal, cameraData.renderPostProcessing))
            {
                cameraData.renderPostProcessing = !cameraData.renderPostProcessing;
                PlayerPrefs.SetInt("RailPost160", cameraData.renderPostProcessing ? 1 : 0);
            }
            TextAt(left, top + 178, 655, 36, "후처리에는 전조등 블룸, 색 보정, 화면 가장자리 감광이 적용돼요.", 16, Muted);
        }
        else if (tab == 2)
        {
            SoundSwitch(left, top, 0, audioRig.ModernBank ? "1891 전용 구동음" : "1001 GTO 구동음", ref audioRig.tractionEnabled);
            SoundSwitch(left, top, 1, "차륜 · 이음매", ref audioRig.runningEnabled);
            SoundSwitch(left, top, 2, "차내 방송", ref audioRig.announcements);
            SoundSwitch(left, top, 3, "출입문", ref audioRig.doorEnabled);
            SoundSwitch(left, top, 4, "승강장", ref audioRig.platformEnabled);
            string mix=acoustics.Mode==2?"풍부":acoustics.Mode==1?"표준":"원음";
            if(Key(left+332,top+120,319,51,"공간 음향   "+mix,Teal))acoustics.ChangeMix();
            if(stock!=null && Key(left,top+178,651,50,
                "1891 음원 선택   "+(audioRig.ModernBank?"1891 전용":"기존 1001 GTO"),Ink))audioRig.ToggleBank();
        }
        else if(tab==3)
        {
            if (Key(left, top, 651, 50, "정차 제동 가이드   " + State(assist), Teal, assist))
            { assist = !assist; PlayerPrefs.SetInt("RailAssist", assist ? 1 : 0); }
            if (v < .01f && Key(left, top + 60, 651, 50, stock == null ? "1891F로 새 운행" : "1001F로 새 운행", Ink))
            { Reload(stock == null); return; }
            TextAt(left, top + 120, 650, 40, $"운행 정차   {stops}회     ±1 m 이내   {preciseStops}회", 19, Ink);
            if (stops > 0) TextAt(left, top + 163, 650, 36, $"최근 오차   {Signed(lastError)} m     평균 절대 오차   {errorTotal / stops:0.00} m", 17, Muted);
        }
        else if(tab==4)OperationPanel(left,top);
        else if(tab==5)PhysicalPanel(left,top);
        else if(tab==6)LensPanel(left,top);
        else if(tab==7)ReviewPanel(left,top);
        else SchedulePanel(left,top);
    }
    void OperationPanel(float x,float y)
    {
        if(Key(x,y,208,50,"후진",reverser<0?Teal:Ink,reverser<0))SetDirection(-1);
        if(Key(x+222,y,208,50,"방향 중립",reverser==0?Teal:Ink,reverser==0))SetDirection(0);
        if(Key(x+444,y,208,50,"전진",reverser>0?Teal:Ink,reverser>0))SetDirection(1);
        if(Key(x,y+59,319,51,"신호 · 정차 보호   "+State(protection),protection?Teal:Amber,protection))ToggleProtection();
        if(Key(x+332,y+59,319,51,waiting==null?"대기 열차 배치":"대기 열차 회수",Ink))ToggleWaiting();
        TextAt(x,y+116,650,43,string.IsNullOrEmpty(panelNotice)?"정차 중 방향 선택 · 보호를 끄면 정지 신호와 역을 통과할 수 있어요.":panelNotice,17,Muted);
        if(!protection&&Key(x,y+166,317,52,"개문 주행   "+State(allowOpen),allowOpen?Amber:Muted,allowOpen)){
            if(FreeDoors&&doors!=Doors.Locked&&v>.01f)panelNotice="정차 또는 닫힘 후 연동을 복구하세요.";
            else allowOpen=!allowOpen;
        }
        TextAt(x+333,y+167,316,44,$"무정차 통과   {passed}회",17,Ink);
    }
    static string State(bool enabled) => enabled ? "켜짐" : "꺼짐";
    void SoundSwitch(float x, float y, int index, string title, ref bool enabled)
    {
        if (Key(x + index % 2 * 332, y + index / 2 * 60, 319, 51, title + "   " + State(enabled), enabled ? Teal : Muted, enabled))
        {
            enabled = !enabled;
            PlayerPrefs.SetInt("RailSound" + index, enabled ? 1 : 0);
        }
    }
    void Results(float w, float h)
    {
        Fill(0, 0, w, h, new Color(0, .03f, .05f, .58f));
        float x = (w - 490) / 2, y = (h - 240) / 2;
        Fill(x, y, 490, 240, Panel); Fill(x, y, 490, 3, Teal);
        TextAt(x + 25, y + 12, 435, 45, "아사쿠사선 운행 완료", 26, Ink, TextAnchor.MiddleLeft, true);
        TextAt(x + 25, y + 69, 440, 34, $"운행 정차   {stops}회     ±1 m 이내   {preciseStops}회", 18, Muted);
        if (stops > 0) TextAt(x + 25, y + 108, 440, 34, $"평균 정차 오차   {errorTotal / stops:0.00} m", 19, Teal);
        if (Key(x + 25, y + 165, 440, 51, "다시 운전", Teal, true)) Reload(stock != null);
    }
}
