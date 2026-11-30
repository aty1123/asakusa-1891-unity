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
        var lit=Resources.Load<Shader>("Shaders/RailLit");
        foreach(var key in new[]{"solid","lamp","print","toei","world"}){
            var m=new Material(lit);m.SetFloat("_Kind",materials.Count);
            if(key=="print")m.SetTexture("_BaseMap",Get<Texture2D>("train_south"));
            if(key=="toei")m.SetTexture("_BaseMap",Get<Texture2D>("toei"));
            if(key=="world"){m.SetTexture("_BaseMap",Get<Texture2D>("tiles"));m.SetTexture("_SignMap",Get<Texture2D>("signs"));m.SetTexture("_Relief",Get<Texture2D>("relief"));}
            materials.Add(key,m);
        }
        materials.Add("glass",new Material(Resources.Load<Shader>("Shaders/RailGlass")));
    }
    public RailNode[] Nodes(string name)=>JsonUtility.FromJson<RailNodes>(Get<TextAsset>(name).text).rows;
    public Transform Instantiate(RailNode n,Transform parent,bool index=false)
    {
        var t=new GameObject(n.name==""?"Part":n.name).transform;t.SetParent(parent,false);
        t.localPosition=new Vector3(-n.p[0],n.p[1],n.p[2]);t.localRotation=new Quaternion(n.q[0],-n.q[1],-n.q[2],n.q[3]);
        t.localScale=new Vector3(n.s[0],n.s[1],n.s[2]);
        if(n.id>=0){t.gameObject.AddComponent<MeshFilter>().sharedMesh=Get<Mesh>("Parts/"+n.id);t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=materials[n.mat];}
        if(index && !string.IsNullOrEmpty(n.name))named[n.name]=t;
        if(n.children!=null)foreach(var child in n.children)Instantiate(child,t,index);
        return t;
    }
    public TrackPose Sample(float m){
        float f=Mathf.Clamp((m-origin)/spacing,0,samples.Length-1.001f);int k=(int)f;float ratio=f-k;
        var a=samples[k];var b=samples[k+1];a.pos=Vector3.Lerp(a.pos,b.pos,ratio);
        a.bearing+=Mathf.DeltaAngle(a.bearing*Mathf.Rad2Deg,b.bearing*Mathf.Rad2Deg)*Mathf.Deg2Rad*ratio;
        a.grade=Mathf.Lerp(a.grade,b.grade,ratio);a.offset=Mathf.Lerp(a.offset,b.offset,ratio);return a;
    }
    public static float FileM(float routeM)=>18300f-142f-routeM;
    public Vector3 SouthPoint(float m){
        float x=FileM(m);var a=Sample(x);
        float diff=x-6900f;
        float f=Mathf.Clamp01(1f-Mathf.Max(0f,Mathf.Max(-152f-diff,diff-8f))/105f);
        float outer=-9.65f*f*f*(3f-2f*f);
        return a.pos-new Vector3(Mathf.Cos(a.bearing),0,-Mathf.Sin(a.bearing))*(a.offset+outer);
    }
    public Vector3 NorthPoint(float fileM)=>Sample(fileM).pos;
    public Quaternion SouthFacing(float m,float half=1.05f)=>Quaternion.LookRotation(SouthPoint(m+half)-SouthPoint(m-half),Vector3.up);
}
