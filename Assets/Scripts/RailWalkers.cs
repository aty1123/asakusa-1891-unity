using UnityEngine;
using System.IO;

public sealed partial class RailDrive
{
    const float Berth=.75f;
    sealed class Walker {
        public bool riding, waiting,done;
        public float progress,phase,waitX,walkSpan,delay,roamSince;
        public Walker Copy()=>(Walker)MemberwiseClone();
    }
    readonly Walker[] flow=new Walker[24],priorFlow=new Walker[24];
    int priorFootStation;
    bool priorClosing;
    void SnapshotWalkers(){
        for(int i=0;i<flow.Length;i++)priorFlow[i]=flow[i].Copy();
        priorFootStation=footStation;priorClosing=closeAfterCrossing;
    }
    void RestoreWalkers(){
        for(int i=0;i<flow.Length;i++)flow[i]=priorFlow[i];
        footStation=priorFootStation;closeAfterCrossing=priorClosing;lastFeetClock=elapsed;
    }
    readonly float[][] edgeClearance=new float[20][];
    readonly Vector3[][][] footways=new Vector3[20][][];
    readonly Vector3[] occupied=new Vector3[26];
    int footStation=-1,footCount;
    bool closeAfterCrossing;
    float lastFeetClock;
    void ReadWalkingRoutes(){
        using var r=new BinaryReader(new MemoryStream(RailAssets.Get<TextAsset>("Feet190").bytes));
        for(int i=0;i<20;i++){
            if(r.ReadInt32()!=i)throw new InvalidDataException("Walking route "+i);
            var paths=footways[i]=new Vector3[r.ReadInt32()][];
            for(int j=0;j<paths.Length;j++){
                var path=paths[j]=new Vector3[r.ReadInt32()];
                for(int n=0;n<path.Length;n++)path[n]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            }
            var limits=edgeClearance[i]=new float[1501];
            for(int j=0;j<limits.Length;j++)limits[j]=r.ReadSingle();
        }
        for(int i=0;i<flow.Length;i++)flow[i]=new Walker{riding=i<cars.Length*3&&i%3==1};
    }
    bool HasCrossing(){
        foreach(var w in flow)if(w.progress>0&&w.progress<1)return true;
        return false;
    }
    float ClearAt(int site,float z)=>edgeClearance[site][Mathf.Clamp(Mathf.RoundToInt(z*10),0,1500)];
    void PrepareFlow(int near){
        footStation=near;closeAfterCrossing=false;
        var rng=new System.Random(1891+near*53+Mathf.FloorToInt(elapsed/30f));
        for(int i=0;i<flow.Length;i++){
            var w=flow[i];w.progress=0;w.phase=(float)rng.NextDouble()*6.28f;w.roamSince=elapsed-4;
            float along=i/3*18+DoorAt(i/3,i%3);
            float room=ClearAt(near,along);
            for(int k=-8;k<=8;k++)room=Mathf.Min(room,ClearAt(near,along+k*.1f));
            bool served=i<cars.Length*3;
            w.waiting=served&&!w.riding&&room>2.17f&&rng.NextDouble()<.68;
            w.done=!served||room<2.17f||(!w.waiting&&!w.riding)||(w.riding&&rng.NextDouble()<.23);
            w.delay=.16f+(float)rng.NextDouble()*1.28f+(w.waiting?1.35f:0);
            w.waitX=Mathf.Min(room,2.48f+(float)rng.NextDouble()*.38f);
            w.walkSpan=.72f+(float)rng.NextDouble()*.87f;
        }
    }
    Vector3 PlatformPos(int near,Vector3 offset){
        float q=Marker(near)-offset.z;
        return rail.SouthPoint(q)+rail.SouthFacing(q)*new Vector3((Left(near)?-1:1)*offset.x,offset.y,0);
    }
    void WalkPose(int i,Vector3 p,Quaternion facing,float walk){
        var tr=people[i];
        if(!tr.gameObject.activeSelf)tr.gameObject.SetActive(true);
        p+=Vector3.up*(.014f*Mathf.Abs(walk));
        tr.SetPositionAndRotation(p,facing);
        strideBlock.SetFloat("_Stride",walk);
        commuters[i].SetPropertyBlock(strideBlock);
        occupied[footCount++]=p;
    }
    void HideWalker(int i){if(people[i].gameObject.activeSelf)people[i].gameObject.SetActive(false);}
    void UpdateCrowd(int near){
        if(near!=footStation)PrepareFlow(near);
        float marker=Marker(near),side=Left(near)?-1:1;
        bool inRange=Mathf.Abs(m-marker+72)<235;
        bool service=near==station&&Mathf.Abs(m-marker)<=Berth&&v<.025f&&doors==Doors.Open&&leaf>.99f;
        float dt=Mathf.Clamp(elapsed-lastFeetClock,0,.12f);lastFeetClock=elapsed;footCount=0;
        for(int i=0;i<flow.Length;i++){
            var w=flow[i];int car=i/3;
            if(!service && w.progress>0){w.progress=0;w.done=true;w.waiting=false;}
            if(crowd==0||(crowd==1&&i>=14)||(!w.riding&&!inRange)){
                HideWalker(i);w.progress=0;continue;
            }
            float door=DoorAt(car,i%3),along=18*car+door;
            if(service&&!w.done&&(w.riding||w.waiting)&&openAge>w.delay&&(!closeAfterCrossing||w.progress>0)){
                w.progress=Mathf.Min(1,w.progress+dt/2.16f);
                if(w.progress>=1){w.done=true;w.riding=!w.riding;w.waiting=false;w.progress=0;w.roamSince=elapsed;}
            }
            bool moving=w.progress>0;
            float t=moving?Mathf.SmoothStep(0,1,w.progress):0;
            float aboard=w.riding?1-t:t;
            bool roaming=w.done&&!w.riding&&w.progress==0;
            float phase=w.phase+elapsed*.62f;
            float z=along+(roaming?Mathf.Sin(phase)*w.walkSpan*Mathf.SmoothStep(0,1,(elapsed-w.roamSince)/2.4f):0);
            float x=Mathf.Min(w.waitX,ClearAt(near,z));
            if(aboard<=0&&x<2.12f){HideWalker(i);continue;}
            Vector3 outside=PlatformPos(near,new Vector3(x,1.109f,z));
            var forward=rail.SouthFacing(marker-z);
            Quaternion facing=forward*Quaternion.Euler(0,roaming?(Mathf.Cos(phase)>0?180:0):side*(w.waiting?-90:90),0);
            float stride=roaming?Mathf.Sin(9*elapsed+w.phase)*Mathf.Abs(Mathf.Cos(phase)):0;
            Vector3 place=outside;
            if(aboard>0 && car<cars.Length){
                var tr=cars[car];float floor=stock==null?1.18f:1.07f;
                // Reach the actual car threshold before changing depth into the aisle.
                var lip=tr.TransformPoint(side*1.32f,floor,-door);
                var centre=tr.TransformPoint(side*.12f,floor,-door);
                place=aboard<.5f?Vector3.Lerp(outside,lip,aboard*2):Vector3.Lerp(lip,centre,aboard*2-1);
                facing=tr.rotation*Quaternion.Euler(0,side*(w.waiting?-90:90),0);
                if(moving)stride=Mathf.Sin(w.progress*19f);
            }
            WalkPose(i,place,facing,stride);
        }
        for(int j=0;j<2;j++){
            if(crowd==0||!inRange||footways[near].Length<=j){HideWalker(24+j);continue;}
            var path=footways[near][j];
            float distance=0;
            for(int k=1;k<path.Length;k++)distance+=Vector3.Distance(path[k-1],path[k]);
            float at=Mathf.Repeat(elapsed*(j==0?.97f:1.08f)+distance*(j==0?.31f:1.3f),distance*2);
            bool back=at>distance;if(back)at=2*distance-at;
            int leg=1;
            while(leg+1<path.Length&&at>Vector3.Distance(path[leg-1],path[leg])){
                at-=Vector3.Distance(path[leg-1],path[leg]);leg++;
            }
            Vector3 a=path[leg-1],b=path[leg];
            var pos=PlatformPos(near,Vector3.MoveTowards(a,b,at));
            Vector3 dir=Vector3.ProjectOnPlane(PlatformPos(near,b)-PlatformPos(near,a),Vector3.up);
            bool clear=true;
            for(int n=0;n<footCount;n++)if((pos-occupied[n]).sqrMagnitude<.44f){clear=false;break;}
            if(!clear||dir.sqrMagnitude<.00001f){HideWalker(24+j);continue;}
            WalkPose(24+j,pos,Quaternion.LookRotation(back?-dir:dir),Mathf.Sin(10*elapsed+j));
        }
        if(closeAfterCrossing&&!HasCrossing()&&!replaying&&!photoMode){closeAfterCrossing=false;if(doors==Doors.Open)Door();}
    }
}
