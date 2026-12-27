using System;
using System.IO;
using UnityEngine;

public sealed partial class RailDrive
{
    struct BedCell { public int kind; public Vector3 a,b,c,d; }
    readonly BedCell[][] corridor=new BedCell[471][];
    struct WireBay {public int id;public Vector3 a,b;}
    readonly WireBay[][] conduit=new WireBay[471][];
    readonly Mesh[] beds=new Mesh[5];
    Material roadSurface,tactileSurface;
    MaterialPropertyBlock civilBlock;
    void ReadCivilLayout(){
        for(int i=0;i<5;i++)beds[i]=RailAssets.Get<Mesh>("Parts/"+(1910+i));
        roadSurface=new Material(rail.materials["world"]);
        tactileSurface=new Material(roadSurface);
        roadSurface.SetFloat("_LampRole",8);
        tactileSurface.SetFloat("_LampRole",9);
        civilBlock=new MaterialPropertyBlock();
        using var cable=new BinaryReader(new MemoryStream(RailAssets.Get<TextAsset>("Cable190").bytes));
        Vector3 WireVector()=>new Vector3(cable.ReadInt16(),cable.ReadInt16(),cable.ReadInt16())*.001f;
        for(int page=0;page<conduit.Length;page++){
            var line=conduit[page]=new WireBay[cable.ReadInt32()];
            for(int i=0;i<line.Length;i++)
                line[i]=new WireBay{id=cable.ReadInt32(),a=WireVector(),b=WireVector()};
        }
        using var stream=new BinaryReader(new MemoryStream(RailAssets.Get<TextAsset>("Civil190").bytes));
        Vector3 V()=>new Vector3(stream.ReadInt16(),stream.ReadInt16(),stream.ReadInt16())*.001f;
        for(int i=0;i<corridor.Length;i++){
            if(stream.ReadInt32()!=i-6)throw new InvalidDataException("Civil layout page "+i);
            var row=corridor[i]=new BedCell[stream.ReadInt32()];
            for(int j=0;j<row.Length;j++){
                int kind=stream.ReadInt32()-1910;
                if((uint)kind>4)throw new InvalidDataException("Civil module "+kind);
                row[j]=new BedCell{kind=kind,a=V(),b=V(),c=V(),d=V()};
            }
        }
    }
    void DressTrack(Transform parent,int page){
        foreach(var w in conduit[page+6]){
            var item=Detail(w.id,parent);
            item.localPosition=(w.a+w.b)*.5f;
            item.localRotation=Quaternion.LookRotation(w.b-w.a,Vector3.up);
            item.localScale=new Vector3(1,1,(w.b-w.a).magnitude*.25f);
        }
        foreach(var s in corridor[page+6]){
            bool dots=s.kind==4;
            var item=new GameObject(dots?"Raised tactile strip":"Rail, PC sleepers and ballast");
            var tr=item.transform;tr.SetParent(parent,false);
            Vector3 mid=(s.a+s.b+s.c+s.d)*.25f;
            Quaternion rot=Quaternion.LookRotation(s.b+s.c-s.a-s.d,Vector3.up);
            tr.localPosition=mid;tr.localRotation=rot;
            item.AddComponent<MeshFilter>().sharedMesh=beds[s.kind];
            var r=item.AddComponent<MeshRenderer>();
            r.sharedMaterial=dots?tactileSurface:roadSurface;
            var inv=Quaternion.Inverse(rot);
            float w=dots?.175f:1.58f;
            civilBlock.SetVector("_BedA",inv*(s.a-mid)-new Vector3(-w,0,-2));
            civilBlock.SetVector("_BedB",inv*(s.b-mid)-new Vector3(-w,0,2));
            civilBlock.SetVector("_BedC",inv*(s.c-mid)-new Vector3( w,0,2));
            civilBlock.SetVector("_BedD",inv*(s.d-mid)-new Vector3( w,0,-2));
            r.SetPropertyBlock(civilBlock);
            r.localBounds=new Bounds(Vector3.up*.12f,new Vector3(2*w+.55f,.85f,dots?6.8f:4.7f));
        }
    }
    void ReleaseCivil(){
        if(roadSurface)Destroy(roadSurface);
        if(tactileSurface)Destroy(tactileSurface);
    }
}
