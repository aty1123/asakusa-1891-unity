using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

[Serializable] public class RailNode { public string name,mat; public int id; public float[] p,q,s; public RailNode[] children; }
[Serializable] public class RailNodes {public RailNode[] rows;}
[Serializable] public class RailStop {public string code,ja,ko,side; public float m;}
[Serializable] public class RailStations {public RailStop[] rows;}
public struct TrackPose {public Vector3 pos;public float bearing,grade,offset;}
public sealed class RailAssets
{
    public RailStop[] stations;
    private TrackPose[] samples;
    private Vector3 worldOffset;
    private Vector3[] trackAnchors;
    private int firstTrack;
    readonly List<Texture2D> surfaceSet=new List<Texture2D>();
    private int origin; private float spacing;
    public readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
    public readonly Dictionary<string,Transform> named=new Dictionary<string,Transform>();
    public const string Root="Rail/";
    public static T Get<T>(string path) where T:UnityEngine.Object => Resources.Load<T>(Root+path);
    public RailAssets()
    {
        stations=JsonUtility.FromJson<RailStations>(Get<TextAsset>("Stations").text).rows;
        using var r=new BinaryReader(new MemoryStream(Get<TextAsset>("Alignment").bytes));
        origin=r.ReadInt32();spacing=r.ReadSingle();samples=new TrackPose[r.ReadInt32()];
        for(int i=0;i<samples.Length;i++) samples[i]=new TrackPose{pos=new Vector3(-r.ReadSingle(),r.ReadSingle(),r.ReadSingle()),bearing=-r.ReadSingle(),grade=r.ReadSingle(),offset=r.ReadSingle()};
        using(var anchors=new BinaryReader(new MemoryStream(Get<TextAsset>("TrackOrigins").bytes))){
            firstTrack=anchors.ReadInt32();
            trackAnchors=new Vector3[anchors.ReadInt32()];
            for(int i=0;i<trackAnchors.Length;i++)
                trackAnchors[i]=new Vector3(anchors.ReadSingle(),anchors.ReadSingle(),anchors.ReadSingle());
        }
        var lit=Resources.Load<Shader>("Shaders/RailLit");
        foreach(var id in new[]{"Diffuse","nor_gl","Masks"})
            {
                var sheet=Resources.Load<Texture2D>("Surfaces/"+id);
                if(!sheet)throw new InvalidOperationException("Missing rail PBR surface "+id);
                surfaceSet.Add(sheet);Shader.SetGlobalTexture("_Scan"+id,sheet);
            }
        foreach(var key in new[]{"solid","lamp","print","toei","world"}){
            var m=new Material(lit);m.SetFloat("_Kind",materials.Count);
            if(key=="print")m.SetTexture("_BaseMap",Get<Texture2D>("train_south"));
            if(key=="toei")m.SetTexture("_BaseMap",Get<Texture2D>("toei"));
            if(key=="world"){m.SetTexture("_WayMap",Get<Texture2D>("way"));m.SetTexture("_DeckMap",Get<Texture2D>("deck"));m.SetTexture("_BaseMap",Get<Texture2D>("tiles"));m.SetTexture("_SignMap",Get<Texture2D>("signs"));m.SetTexture("_Relief",Get<Texture2D>("relief"));}
            materials.Add(key,m);
        }
        for(int i=1620;i<=1623;i++){
            var detail=new Material(lit);
            detail.SetFloat("_Kind",7);detail.SetFloat("_LampRole",i==1620?6:0);
            detail.SetTexture("_BaseMap",Get<Texture2D>("Fixtures/"+i+"_diff"));
            detail.SetTexture("_Relief",Get<Texture2D>("Fixtures/"+i+"_nor_gl"));
            detail.SetTexture("_SignMap",Get<Texture2D>("Fixtures/"+i+"_arm"));
            materials.Add("prop"+i,detail);
        }
        var labels=new Material(materials["world"]);
        labels.SetTexture("_SignMap",Get<Texture2D>("placards"));materials.Add("labels",labels);
        var lacquer=new Material(lit); lacquer.SetFloat("_Kind",5);
        materials.Add("lacquer",lacquer);
        var fabric=new Material(lit); fabric.SetFloat("_Kind",6);fabric.SetTexture("_BaseMap",Get<Texture2D>("CommuterAtlas"));
        materials.Add("cloth",fabric);
        // Dedicated circuits leave cab indicators and destination signs independent.
        for(int role=1;role<=7;role++){
            var fixture=new Material(materials["lamp"]);
            fixture.SetFloat("_LampRole",role);
            materials.Add("circuit"+role,fixture);
        }
        materials.Add("glass",new Material(Resources.Load<Shader>("Shaders/RailGlass")));
    }
    public RailNode[] Nodes(string name)=>JsonUtility.FromJson<RailNodes>(Get<TextAsset>(name).text).rows;
    public Transform Instantiate(RailNode n,Transform parent,bool index=false)
    {
        var t=new GameObject(n.name==""?"Part":n.name).transform;t.SetParent(parent,false);
        t.localPosition=new Vector3(-n.p[0],n.p[1],n.p[2]);t.localRotation=new Quaternion(n.q[0],-n.q[1],-n.q[2],n.q[3]);
        t.localScale=new Vector3(n.s[0],n.s[1],n.s[2]);
        if(n.id>=0){t.gameObject.AddComponent<MeshFilter>().sharedMesh=Get<Mesh>("Parts/"+n.id);string key=n.mat;
            if(n.id>=48 && n.id<=55 && key=="solid")key="cloth";
            if(key=="lamp"){
                if(n.id==3) key="circuit1";
                else if(n.id==43) key="circuit2";
                else if(n.id==15||n.id==23) key="circuit3";
            }
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=materials[key];}
        if(index && !string.IsNullOrEmpty(n.name))named[n.name]=t;
        if(n.children!=null)foreach(var child in n.children)Instantiate(child,t,index);
        return t;
    }
    public TrackPose Sample(float m){
        float f=Mathf.Clamp((m-origin)/spacing,0,samples.Length-1.001f);int k=(int)f;float ratio=f-k;
        var a=samples[k];var b=samples[k+1];a.pos=Vector3.Lerp(a.pos,b.pos,ratio)-worldOffset;
        a.bearing+=Mathf.DeltaAngle(a.bearing*Mathf.Rad2Deg,b.bearing*Mathf.Rad2Deg)*Mathf.Deg2Rad*ratio;
        a.grade=Mathf.Lerp(a.grade,b.grade,ratio);a.offset=Mathf.Lerp(a.offset,b.offset,ratio);return a;
    }
    public bool RecenterAtStop(float m){
        var delta=Sample(FileM(m)).pos;
        if(delta.sqrMagnitude<300f*300f)return false;
        worldOffset+=delta;return true;
    }
    public Vector3 TrackPosition(int id)=>trackAnchors[id-firstTrack]-worldOffset;
    public static float FileM(float routeM)=>18300f-142f-routeM;
    public Vector3 SouthPoint(float m){
        float x=FileM(m);var a=Sample(x);
        // Match the filmed crossover onto the right-hand arrival track at A01.
        float factor=Mathf.Clamp01((x-36f)/124f);
        float u=x<160f?-3.82f*factor*factor*(3-2*factor):a.offset;
        return a.pos-new Vector3(Mathf.Cos(a.bearing),0,-Mathf.Sin(a.bearing))*u;
    }
    public Vector3 NorthPoint(float fileM){
        var a=Sample(fileM);
        float factor=Mathf.Clamp01((204f-Mathf.Abs(fileM-18230f))/124f);
        float u=9.65f*factor*factor*(3-2*factor);
        return a.pos-new Vector3(Mathf.Cos(a.bearing),0,-Mathf.Sin(a.bearing))*u;
    }
    public Quaternion SouthFacing(float m,float half=1.05f)=>Quaternion.LookRotation(SouthPoint(m+half)-SouthPoint(m-half),Vector3.up);
}
