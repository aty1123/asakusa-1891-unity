using UnityEngine;

public sealed partial class RailDrive
{
    readonly Transform[] paddles=new Transform[5];
    readonly Transform[] infill=new Transform[23];
    Mesh gateWindowMesh;
    void GateLite(Transform parent){
        if(!gateWindowMesh){
            gateWindowMesh=new Mesh {name="Platform door safety glass"};
            gateWindowMesh.vertices=new[]{new Vector3(0,.42f,-.53f),new Vector3(0,.88f,-.53f),new Vector3(0,.88f,.53f),new Vector3(0,.42f,.53f)};
            gateWindowMesh.triangles=new[]{0,1,2,0,2,3};
            gateWindowMesh.RecalculateNormals();gateWindowMesh.RecalculateBounds();
        }
        var go=new GameObject("Laminated pane");
        go.transform.SetParent(parent,false);
        go.AddComponent<MeshFilter>().sharedMesh=gateWindowMesh;
        var r=go.AddComponent<MeshRenderer>();
        r.sharedMaterial=rail.materials["glass"];
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    readonly Transform[] gates=new Transform[48];
    readonly Transform[] barriers=new Transform[24];
    MaterialPropertyBlock strideBlock;
    readonly Renderer[] commuters=new Renderer[26];
    int gateSite=-1,deskTouch=-1,initialNotch;
    bool platformDoors=true;
    float handleStart,cabinAlong=3.55f,walkAcross,platformAcross=2.78f,footPhase;
    Vector2 walkInput;
    Transform Detail(int id,Transform parent)
    {
        var part=new GameObject("Detail "+id);part.transform.SetParent(parent,false);
        part.AddComponent<MeshFilter>().sharedMesh=RailAssets.Get<Mesh>("Parts/"+id);
        part.AddComponent<MeshRenderer>().sharedMaterial=rail.materials[id>=1620&&id<=1623?"prop"+id:"world"];
        return part.transform;
    }
    readonly Mesh[] decalMeshes=new Mesh[64];
    Transform Decal(Transform root,int slice,Vector3 at,float width,float angle=0)
    {
        var mesh=decalMeshes[slice];
        if(!mesh){
            mesh=decalMeshes[slice]=new Mesh();
            mesh.name="Enamel plate "+slice;
            mesh.vertices=new[]{new Vector3(-.5f,-.125f,0),new Vector3(.5f,-.125f,0),new Vector3(.5f,.125f,0),new Vector3(-.5f,.125f,0)};
            mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
            mesh.colors=new[]{Color.white,Color.white,Color.white,Color.white};
            var u=new Vector4(32+slice,0,0,0);
            mesh.SetUVs(1,new System.Collections.Generic.List<Vector4>{u,u,u,u});
            mesh.triangles=new[]{0,2,1,0,3,2};mesh.RecalculateNormals();mesh.RecalculateBounds();
        }
        var panel=new GameObject(mesh.name);var t=panel.transform;
        t.SetParent(root,false);t.localPosition=at;t.localRotation=Quaternion.Euler(0,angle,0);
        t.localScale=Vector3.one*width;
        panel.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=panel.AddComponent<MeshRenderer>();r.sharedMaterial=rail.materials["labels"];
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return t;
    }
    void InitDetails()
    {
        strideBlock=new MaterialPropertyBlock();
        InitIndicators();
        for(int i=0;i<people.Length;i++)commuters[i]=people[i].GetComponent<Renderer>();
        for(int i=0;i<cars.Length;i++){
            if(stock!=null){
                for(int j=0;j<2;j++)Detail(1608,cars[i]).localPosition=new Vector3(0,0,j==0?-6.04f:-11.96f);
            }
            for(int j=0;j<3;j++){
                for(int side=-1;side<=1;side+=2)
                    Detail(1610,cars[i]).localPosition=new Vector3(side*1.321f,stock==null?1.155f:1.064f,-DoorAt(i,j));
            }
            for(int j=0;j<2;j++){
                var truck=stock==null?rail.named["truck_"+i+"_"+j]:stock.Truck(i,j);
                Detail(1614,truck).localPosition=stock==null?Vector3.zero:Vector3.down*.28f;
            }
        }
        Detail(1623,rail.named["lever"].parent).localPosition=new Vector3(-1.073f,2.016f,-1.014f);
        var panel=Detail(1600,rail.named["lever"].parent);
        panel.localPosition=new Vector3(.467f,2.079f,-.945f);
        panel.localRotation=Quaternion.Euler(39,0,0);
        var badge=Decal(panel,50,new Vector3(0,.052f,-.025f),.366f);
        badge.localScale=new Vector3(.366f,.090f,.366f);
        for(int i=0;i<5;i++){
            paddles[i]=Detail(i==4?1602:1601,panel);
            paddles[i].localPosition=new Vector3((i-2)*.074f,0,-.035f);
        }
        foreach(var item in opposite)Detail(1611,item);
        for(int j=0;j<24;j++){
            if(j<23) infill[j]=Detail(1616,transform);
            var frame=barriers[j]=Detail(1612,transform);
            Decal(frame,20+j,new Vector3(.117f,.505f,2f),.54f,-90);
            Decal(frame,20+j,new Vector3(-.117f,.505f,2f),.54f,90);
            gates[j*2]=Detail(1613,frame);gates[j*2+1]=Detail(1613,frame);
            berthLights[j]=Prop("Stop alignment and gate",frame,new Vector3(0,1.16f,1.86f),new Vector3(.196f,.041f,.24f),signalDark,PrimitiveType.Cube).GetComponent<Renderer>();
            GateLite(gates[j*2]);GateLite(gates[j*2+1]);
        }
    }
    float DoorAt(int car,int j)
    {
        if(stock!=null)return 9+(j-1)*5.30f;
        if(car==0)return j==0?3.84f:j==1?9.60f:15.51f;
        if(car==cars.Length-1)return j==0?2.49f:j==1?8.40f:14.16f;
        return 2.50f+6.50f*j;
    }
    void AddTrackDetails(Transform parent,int chunk)
    {
        for(int j=0;j<8;j++){
            float q=18158-40*chunk-2.5f-j*5;
            int index=ClosestMarker(q,72);float edge=Marker(index)-q;
            bool platform=edge>=-3&&edge<=148;
            float side=Left(index)?-1:1;
            Quaternion dir=rail.SouthFacing(q,2.5f);
            Vector3 p=rail.SouthPoint(q);
            Transform Place(int id,float x,float y,float yaw){
                var item=Detail(id,parent);
                item.SetPositionAndRotation(p+dir*new Vector3(x,y,0),dir*Quaternion.Euler(0,yaw,0));
                return item;
            }
            if(platform){
                int tick=Mathf.FloorToInt((edge+3)/5);
                Place(1919,side*1.97f,4.38f,0);
                if(tick==0||tick==29)Place(1920,side*2.42f,1.102f,0);
                if(tick%4==1)Place(1918,side*1.91f,4.11f,side*90f);
                if(tick==5||tick==15||tick==25){
                    var cameraMount=Place(1621,side*2.41f,4.196f,side*84f);
                    cameraMount.localRotation*=Quaternion.Euler(9,0,0);
                }
                if(tick==2||tick==19){
                    var sos=Place(1606,side*2.98f,2.22f,side*90);
                    Decal(sos,44,new Vector3(0,.143f,-.10f),.201f);
                }
            }else if(DistanceFromPlatform(q)>6){
                float x=RailAssets.FileM(q);
                bool bore=x>=4840f && x<=5940f;
                if(!bore&&j==1)Place(1620,-2.16f,2.82f,90);
                if(!bore&&j==4&&chunk%2==0){
                    var unit=Place(1603,-2.16f,.32f,-90);
                    if(chunk%6==0)Place(1622,-1.94f,.32f,90);
                    Decal(unit,45,new Vector3(0,.474f,-.167f),.22f);
                }
            }
        }
    }
    void UpdateDetails(int near)
    {
        for(int i=0;i<5;i++){
            bool on=i==0?carLights.Beam!=0:i==1?carLights.Cabin:i==2?carLights.Desk:i==3?carLights.Tail:notch==-6;
            paddles[i].localRotation=Quaternion.Euler(on?18:-18,0,0);
        }
        if(gateSite!=near){
            gateSite=near;
            for(int i=0;i<barriers.Length;i++){
                float at=Marker(near)-i/3*18-DoorAt(i/3,i%3);
                var rot=rail.SouthFacing(at,2);
                barriers[i].SetPositionAndRotation(rail.SouthPoint(at)+rot*new Vector3(Left(near)?-1.68f:1.68f,1.107f,0),rot);
            }
            for(int i=0;i<infill.Length;i++){
                var a=barriers[i];var b=barriers[i+1];
                Vector3 start=a.position-a.forward*2.4f;
                Vector3 end=b.position+b.forward*2.4f;
                infill[i].SetPositionAndRotation((start+end)*.5f,Quaternion.LookRotation(start-end,Vector3.up));
                infill[i].localScale=new Vector3(1,1,Vector3.Distance(start,end)+.006f);
            }
        }
        bool aligned=v<.025f&&Mathf.Abs(m-Marker(near))<=Berth;
        UpdateIndicators(aligned,near);
        for(int i=0;i<barriers.Length;i++){
            bool visible=platformDoors&&Mathf.Abs(m-Marker(near)+72)<260;
            if(barriers[i].gameObject.activeSelf!=visible)barriers[i].gameObject.SetActive(visible);
            if(i<infill.Length&&infill[i].gameObject.activeSelf!=visible)infill[i].gameObject.SetActive(visible);
            if(!visible)continue;
            bool served=i<cars.Length*3;
            var lamp=served&&aligned?(doors==Doors.Closing?signalRed:signalGreen):signalDark;
            if(berthLights[i].sharedMaterial!=lamp)berthLights[i].sharedMaterial=lamp;
            float dz=.80f+(aligned&&served&&station==near?leaf*1.60f:0);
            gates[i*2].localPosition=new Vector3(.033f,0,dz);gates[i*2+1].localPosition=new Vector3(-.033f,0,-dz);
        }
    }
    bool ProjectHit(Vector3 world,Vector2 pos,float radius)
    {
        Vector3 pt=eye.WorldToScreenPoint(world);
        return pt.z>.02f&&Vector2.Distance((Vector2)pt,pos)<Screen.height*radius;
    }
    bool ReadDesk()
    {
        if(view!=0||completed||Input.touchCount!=1){deskTouch=-1;return false;}
        var t=Input.GetTouch(0);
        if(t.phase==TouchPhase.Began && !HudCaptures(t.position)){
            for(int i=0;i<5;i++)if(ProjectHit(paddles[i].position,t.position,.033f)){
                if(i==0)carLights.NextBeam();else if(i==1)carLights.ToggleCabin();
                else if(i==2)carLights.ToggleDesk();else if(i==3)carLights.ToggleTail();else Handle(-6);
                cameraTouch=false;return true;
            }
            if(ProjectHit(rail.named["lever"].TransformPoint(0,.25f,0),t.position,.123f)){
                deskTouch=t.fingerId;initialNotch=notch;handleStart=t.position.y;cameraTouch=false;
            }
        }
        if(deskTouch!=t.fingerId)return false;
        Handle(initialNotch+Mathf.RoundToInt((handleStart-t.position.y)*19/Screen.height));
        if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled)deskTouch=-1;
        return true;
    }
    void Walk()
    {
        if(view!=1&&view!=3)return;
        float t=Mathf.Min(Time.unscaledDeltaTime,.07f)*1.68f;
        Vector3 u=Quaternion.Euler(0,angles.x+(view==1?180f:platformSide>0?-90:90),0)*new Vector3(walkInput.x,0,walkInput.y);
        if(view==1){
            cabinAlong=Mathf.Clamp(cabinAlong-u.z*t,2.57f,18*cars.Length-2.55f);
            float limit=Mathf.Repeat(cabinAlong,18)<1||Mathf.Repeat(cabinAlong,18)>17?.18f:stock==null?.61f:.285f;
            walkAcross=Mathf.Clamp(walkAcross+u.x*t,-limit,limit);
        }else{
            stationEye=Mathf.Clamp(stationEye+u.z*t,Marker(platformStation)-144,Marker(platformStation)+1);
            platformAcross=Mathf.Clamp(platformAcross+platformSide*u.x*t,2.04f,2.96f);
        }
        footPhase+=t*5.6f*walkInput.magnitude;
        walkInput=Vector2.MoveTowards(walkInput,Vector2.zero,Time.unscaledDeltaTime*11);
    }
    void Transfer()
    {
        if(doors!=Doors.Open||v>.01f||Mathf.Abs(m-Marker(station))>(platformDoors?Berth:4) || view==3&&platformStation!=station){
            feedback="승강장에 정차하고 출입문을 열어 주세요.";return;}
        float location=view==1?cabinAlong:m-stationEye;
        int car=Mathf.Clamp(Mathf.FloorToInt(location/18),0,cars.Length-1);
        float best=999,addr=0;
        for(int j=0;j<3;j++){
            float s=18*car+DoorAt(car,j);float dist=Mathf.Abs(location-s);
            if(dist<best){best=dist;addr=s;}
        }
        if(best>4.2f){feedback="가까운 출입문 쪽으로 이동하세요.";return;}
        if(view==1){SelectView(3);stationEye=m-addr;platformAcross=2.6f;}
        else{SelectView(1);cabinAlong=addr;walkAcross=0;}
    }
}
