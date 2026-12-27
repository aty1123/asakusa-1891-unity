using System;
using System.IO;
using UnityEngine;

public sealed partial class RailDrive
{
    struct BedCell { public int kind; public Vector3 a,b,c,d; }
    readonly BedCell[][] corridor=new BedCell[471][];
    struct WireBay {public int id;public Vector3 a,b;}
    readonly WireBay[][] conduit=new WireBay[471][];
    readonly Mesh[] beds=new Mesh[25];
    Material roadSurface,tactileSurface;
    MaterialPropertyBlock civilBlock;
    void ReadCivilLayout(){
        for(int i=0;i<beds.Length;i++){
            if((i>=5 && i<=10)||i==21)continue;
            beds[i]=RailAssets.Get<Mesh>("Parts/"+(1910+i));
        }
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
                if((uint)kind>=(uint)beds.Length||!beds[kind])throw new InvalidDataException("Civil module "+kind);
                row[j]=new BedCell{kind=kind,a=V(),b=V(),c=V(),d=V()};
            }
        }
        if(stream.BaseStream.Position!=stream.BaseStream.Length || cable.BaseStream.Position!=cable.BaseStream.Length)
            throw new InvalidDataException("Trailing route data");
    }
    static string BedName(int i){
        switch(i+1910){
            case 1914:return "Raised tactile strip";
            case 1921:return "Segmented centre covers";
            case 1922:return "Concrete deck and side troughs";
            case 1923:return "Exposed concrete sleepers";
            case 1924:return "Rail web bonds";
            case 1925:case 1929:return "Turnout drive and conduits";
            case 1926:return "Track detector";
            case 1927:return "Access grate and junction boxes";
            case 1928:case 1932:case 1933:return "Low track notice";
            case 1930:return "Crossing rails";
            case 1934:return "Crossing infill";
            default:return "Rail, concrete sleepers and ballast";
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
            var item=new GameObject(BedName(s.kind));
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
            // Stable, local scan coordinates even after an origin rebase.
            civilBlock.SetVector("_BedSeed",new Vector4((page+6)*.671f,mid.x*.47f,mid.z*.371f,0));
            r.SetPropertyBlock(civilBlock);
            r.localBounds=new Bounds(Vector3.up*.12f,new Vector3(2*w+.55f,.85f,dots?6.8f:4.7f));
        }
    }
    void ReleaseCivil(){
        if(roadSurface)Destroy(roadSurface);
        if(tactileSurface)Destroy(tactileSurface);
    }
}
