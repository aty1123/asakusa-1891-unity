using UnityEngine;

public sealed partial class RailDrive
{
    // A01 arrival, A02–A20 published weekday departure minutes. Seconds and dwell are simulated.
    static readonly int[] minutes={37,35,34,32,29,27,25,22,20,18,16,14,12,10,8,7,5,3,1,0};
    // Minutes from 05:00. End a short turn at Sengakuji. Unpublished terminal arrivals are estimates.
    static readonly int[][] services={
        new[]{0,2,4,6,8,10,13,15,17,19,21,23,24,26,28,30,31,33,35,37},
        new[]{8,10,12,14,16,18,21,23,26,28,30,32,33,35,37,39,40,42,44,46},
        new[]{17,20,21,23,26,28,31,33,36,38,40,42,43,45,47,49,50,52,54,56},
        new[]{27,29,31,33,36,37,40},
        new[]{35,37,39,41,44,45,49,51,53,56,58,59,61,63,65,66,68,70,72,74},
        new[]{42,44,46,48,51,52,55,57,60,62,64,66,67,69,71,73,74,76,78,80},
        new[]{48,50,52,54,57,58,62,64,66,68,71,72,74,76,78,79,81,83,85,87},
        new[]{54,56,58,60,62,64,67,69,72,74,76,78,80,81,83,85,87,88,90,92}
    };
    float[][] northClock;
    void PlanTraffic(){
        northClock=new float[services.Length][];
        for(int i=0;i<services.Length;i++){
            var row=services[i];var clock=northClock[i]=new float[row.Length];
            clock[0]=row[0]*60;
            for(int j=1;j<row.Length;j++){
                float span=rail.stations[j].m-rail.stations[j-1].m;
                clock[j]=Mathf.Max(row[j]*60,clock[j-1]+16+20+span/19.3f);
            }
        }
    }
    const int departureMinutes=333;
    bool autoDrive, throughLine=true, physicsOn=true, bendOn=true, breakCouplers=true;
    bool allowOpen, startScreen=true, stopTest;
    int grip=1, crush=1, crowd=1;
    float openAge,decision,autoDemand,nominalLimit=70;
    float Grip => grip==0?.068f:grip==1?.18f:.27f;
    float YieldForce => crush==0?2.9e6f:crush==1?1.7e6f:.89e6f;
    bool FreeDoors=>allowOpen&&!protection&&!autoDrive;
    float Scheduled(int index)=>minutes[index]*60f+16;
    float TimeNow=>elapsed-16+departureMinutes*60;
    static string Clock(float time)
    {
        int s=Mathf.FloorToInt(Mathf.Max(0,time))%86400;
        return $"{s/3600:00}:{s/60%60:00}:{s%60:00}";
    }
    void SetAuto(bool enabled)
    {
        if(enabled && (motionSign!=1||reverser!=1||(!protection && (v>.01f||Mathf.Abs(m-Marker(station))>4) && doors!=Doors.Locked))){
            feedback=panelNotice="자동 운전은 전진과 출입문 상태를 확인하세요.";return;
        }
        autoDrive=enabled;decision=0;
        if(enabled){
            protection=true;allowOpen=false;
            if(doors==Doors.Locked)Replan();
            feedback="자동 운전 · 핸들을 조작하면 수동 전환";
        }else feedback="수동 운전";
    }
    void BeginRun(int program)
    {
        startScreen=false;AudioListener.pause=false;
        throughLine=program!=3; protection=program!=2;
        allowOpen=program==2;
        if(program==1)SetAuto(true);
        ResetView();Replan();UpdateSignals();DrawScene();
    }
    void TrafficStep(float dt)
    {
        if(doors==Doors.Open)openAge+=dt;else openAge=0;
        if(!autoDrive)return;
        if(doors!=Doors.Locked){
            notch=-5;autoDemand=0;
            if(doors==Doors.Open && openAge>=12 && elapsed>=Scheduled(station)-(stock==null?3.32f:6f))
                Door();
            return;
        }
        float dist=DirectedGap(Marker(target));
        if(dist< -4){notch=-6;SetAuto(false);feedback="자동 운전 정차 범위 이탈 · 수동 복귀";return;}
        if(v<.023f&&dist<.80f){
            v=traction=regen=0;notch=-5;air=1.11f;Door();return;
        }
        if(redSignal && gapToSignal>=0)dist=Mathf.Min(dist,Mathf.Max(0,gapToSignal-3.5f));
        float available=Scheduled(target)-elapsed-(target==0?0:16);
        float cruise=Mathf.Min(18.97f,nominalLimit/3.6f-.35f);
        if(available>32)cruise=Mathf.Clamp(dist/Mathf.Max(1,available-21),10,cruise);
        float decel=grip==0?.48f:.77f;
        float curve=Mathf.Sqrt(2*decel*Mathf.Max(0,dist-.24f));
        float desired=Mathf.Min(cruise,Mathf.Max(.34f,curve-.39f));
        if(dist<.56f)desired=0;
        float g=0;
        for(int i=0;i<cars.Length;i++)g-=rail.Sample(RailAssets.FileM(m-9-18*i)).grade/cars.Length;
        float requested=Mathf.Clamp((desired-v)*1.65f+9.80665f*g+.015f,-1.11f,.98f);
        if(desired==0)requested=-1.11f;
        if(v<.08f && dist>.60f)requested=Mathf.Max(requested,.28f);
        autoDemand=requested;
        if((decision-=dt)>0)return;
        decision=.16f;
        notch=requested<-.06f?-Mathf.Clamp(Mathf.RoundToInt(-requested*4.6f),1,5):
              requested>.06f?Mathf.Clamp(Mathf.CeilToInt(requested*5),1,5):0;
    }
    // Continuous trapezoidal velocity with a 16 second dwell between sectors.
    float NorthServicePosition(float at,out float separation)
    {
        float best=0,sec=TimeNow-18000;separation=float.MaxValue;
        foreach(float[] table in northClock){
            int end=table.Length-1;
            if(sec<table[0]-16||sec>table[end]+(end==6?36:65))continue;
            int j=0;
            while(j<end-1 && sec>=table[j+1])j++;
            float duration=table[j+1]-table[j]-16;
            float t=Mathf.Clamp(sec-table[j],0,duration);
            float span=rail.stations[j+1].m-rail.stations[j].m;
            float top=span/(duration-20);
            float arc=t<20?t*t/40:t>duration-20?duration-20-(duration-t)*(duration-t)/40:t-10;
            float f=rail.stations[j].m+2+arc*top;
            float dist=Mathf.Abs(f-72-at);
            if(dist<separation){best=f;separation=dist;}
        }
        return best;
    }
    float CurveLimit()
    {
        float p=m+(motionSign<0?-18*cars.Length:0)+motionSign*53;
        Vector3 f=rail.SouthPoint(p)-rail.SouthPoint(p-18);
        Vector3 b=rail.SouthPoint(p+18)-rail.SouthPoint(p);f.y=b.y=0;
        float curvature=Vector3.Angle(f,b)*Mathf.Deg2Rad/18;
        float cap=3.6f*Mathf.Sqrt(1.55f/Mathf.Max(.0001f,curvature));
        return Mathf.Clamp(5*Mathf.Floor(cap/5),35,70);
    }
}
