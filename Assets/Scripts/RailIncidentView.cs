using UnityEngine;
public sealed partial class RailDrive
{
    float impactSpeed,incidentYaw=32,incidentDistance=20,lastOpposingAlong,opposingSpeed;
    int lastSafeStation=19;
    void StartIncident(string reason,bool trainContact,float curveSide)
    {
        if(incident)return;
        autoDrive=false;impactSpeed=v;incident=true;hidden=false;
        float signedSpeed=v*motionSign;
        // Align visuals to the swept contact point before handing ownership to rigidbodies.
        DrawScene();
        bool buffer=reason=="차막이 접촉";
        float bumper=motionSign>0?SouthBuffer:NorthBuffer-18*cars.Length;
        crashWorld=new RailIncidentWorld(rail,m,cars,waiting,opposite,opposingSpeed,signedSpeed,
            curveSide,buffer,bumper,YieldForce,breakCouplers);
        incidentText=(trainContact&&v<3?"저속 차량 접촉":reason);
        audioRig.ResetMotion(m);
        acoustics.Position(2,DistanceFromPlatform(m),0);
        audioRig.Incident(Mathf.Clamp01(.20f+impactSpeed/28),crashWorld.Focus);
        notch=-6;traction=regen=v=0;air=1.11f;
        incidentYaw=cars[motionSign>0?0:cars.Length-1].eulerAngles.y+33;
    }
    void IncidentCamera()
    {
        if(Input.touchCount==1)
        {
            var t=Input.GetTouch(0);
            if(t.phase==TouchPhase.Moved && !HudCaptures(t.position))
                incidentYaw+=t.deltaPosition.x/Screen.height*145;
        }
        if(Input.touchCount==2)
        {
            var a=Input.GetTouch(0);var b=Input.GetTouch(1);
            float prev=((a.position-a.deltaPosition)-(b.position-b.deltaPosition)).magnitude;
            float now=(a.position-b.position).magnitude;
            if(prev>8&&now>8)incidentDistance=Mathf.Clamp(incidentDistance*prev/now,5,40);
        }
        var focus=crashWorld.Focus;
        var direction=Quaternion.Euler(9,incidentYaw,0);
        Vector3 outward=-(direction*Vector3.forward);
        float distance=incidentDistance;
        if(Physics.SphereCast(focus,.15f,outward,out var hit,distance,1<<2,QueryTriggerInteraction.Ignore))
            distance=Mathf.Max(.5f,hit.distance-.2f);
        eye.transform.SetPositionAndRotation(focus+outward*distance,direction);
    }
    void RestoreRun()
    {
        crashWorld.Restore();crashWorld=null;incident=false;
        ClearTape();RemoveWaiting();station=lastSafeStation;m=Marker(station);v=traction=regen=0;ResetSuspension();
        reverser=motionSign=1;notch=-5;air=1.11f;leaf=1;doorTime=0;doors=Doors.Open;
        recovered=false;completed=false;incidentDistance=20;audioRig.ResetMotion(m);Replan();
        feedback="최근 정차역에 복귀";crowdStation=footStation=-1;closeAfterCrossing=false;openAge=0;ResetView();UpdateSignals();DrawScene();
    }
    void IncidentHud(float w,float h)
    {
        Fill(12,12,390,77,Panel);Fill(12,12,4,77,Amber);
        TextAt(26,14,354,36,incidentText+"   /   손상 "+(crashWorld.Damage*100).ToString("0")+"%",20,Ink,TextAnchor.MiddleLeft,true);
        TextAt(26,50,354,30,$"발생 속도  {impactSpeed*3.6f:0} km/h   ·   현재  {crashWorld.Speed*3.6f:0} km/h",16,Muted);
        if(Key(w-224,h-73,208,58,"최근 정차역으로 복귀",Teal,true))RestoreRun();
    }
}
