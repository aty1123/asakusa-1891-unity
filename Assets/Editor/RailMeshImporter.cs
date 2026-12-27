using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

[ScriptedImporter(4, "rmesh")]
public sealed class RailMeshImporter : ScriptedImporter
{
    public override void OnImportAsset(AssetImportContext ctx)
    {
        using var source = File.OpenRead(ctx.assetPath);
        using var compressed = new GZipStream(source, CompressionMode.Decompress);
        using var r = new BinaryReader(compressed);
        int n = r.ReadInt32(), count = r.ReadInt32();
        if(n==-170100){
            ImportCorridor(ctx,r,count);
            return;
        }
        var positions = new Vector3[n]; var normals = new Vector3[n];
        var colors = new Color[n]; var uv = new Vector2[n]; var motion = new List<Vector4>(n);
        Vector3 Vector() => new Vector3(-r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        for (int i=0;i<n;i++) positions[i]=Vector();
        if(ctx.assetPath.StartsWith("Assets/Resources/Rail/Track/")){
            var anchor=positions[0];
            for(int i=0;i<n;i++)positions[i]-=anchor;
        }
        for (int i=0;i<n;i++) normals[i]=Vector();
        for (int i=0;i<n;i++) colors[i]=new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        for (int i=0;i<n;i++) uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
        for (int i=0;i<n;i++) motion.Add(new Vector4(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle()));
        if(ctx.assetPath.StartsWith("Assets/Resources/Rail/Track/")){
            const string cache = "Assets/Editor/RailBounce.bytes";
            ctx.DependsOnSourceAsset(cache);
            int page = int.Parse(Path.GetFileNameWithoutExtension(ctx.assetPath))+6;
            using var stream = File.OpenRead(cache);
            using var lighting = new BinaryReader(stream);
            stream.Position=page*8;
            int start=lighting.ReadInt32(),expected=lighting.ReadInt32();
            if(expected==n){
                stream.Position=start;
                var bounce=lighting.ReadBytes(n);
                for(int i=0;i<n;i++){
                    Vector4 data=motion[i];data.z=bounce[i]/850f;motion[i]=data;
                }
            }
        }
        var triangles = new List<int>(count);
        var adjacent = new Vector3[n];
        for (int i=0; i<count; i+=3){
            int a=r.ReadInt32(), b=r.ReadInt32(), c=r.ReadInt32();
            var face=Vector3.Cross(positions[b]-positions[a], positions[c]-positions[a]);
            if (face.sqrMagnitude < 1e-24f) continue;
            if (Vector3.Dot(face,normals[a]+normals[b]+normals[c]) < 0){
                int swap=c; c=b; b=swap; face=-face;
            }
            triangles.Add(a);triangles.Add(b);triangles.Add(c);
            adjacent[a]+=face;adjacent[b]+=face;adjacent[c]+=face;
        }
        for(int i=0;i<n;i++){
            if(normals[i].sqrMagnitude<.25f){
                float length=adjacent[i].magnitude;
                normals[i]=length>1e-12f?adjacent[i]/length:Vector3.up;
            }
        }
        var mesh = new Mesh {name=Path.GetFileNameWithoutExtension(ctx.assetPath),
                             indexFormat=n>65535?IndexFormat.UInt32:IndexFormat.UInt16};
        mesh.vertices=positions;mesh.normals=normals;mesh.colors=colors;mesh.uv=uv;
        mesh.SetUVs(1,motion);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();
        ctx.AddObjectToAsset("mesh",mesh);ctx.SetMainObject(mesh);
    }

    // Route pages are offset from TrackOrigins, in signed millimetres.
    // Their survey frame is already rotated into the Unity coordinate system.
    static void ImportCorridor(AssetImportContext ctx, BinaryReader reader, int faces)
    {
        if (faces < 1 || faces > 16000) throw new InvalidDataException("Invalid corridor count in "+ctx.assetPath);
        int n = faces * 4;
        Vector3[] p = new Vector3[n], normals = new Vector3[n];
        var colors = new Color[n];
        var tex = new Vector2[n];
        var aux = new List<Vector4>(n);
        var indices = new int[faces*6];
        for(int i=0;i<n;i++)
            p[i] = new Vector3(reader.ReadInt16(),reader.ReadInt16(),reader.ReadInt16())*.001f;
        for(int k=0;k<n;k+=4){
            var col=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),255);
            Color linear=((Color)col).linear;
            for(int j=0;j<4;j++)colors[k+j]=linear;
        }
        byte[] mat = reader.ReadBytes(faces), exposure = reader.ReadBytes(faces);
        if(mat.Length!=faces || exposure.Length!=faces)throw new EndOfStreamException(ctx.assetPath);
        for(int k=0;k<n;k+=4){
            float u=reader.ReadUInt16()/1024f,v=reader.ReadUInt16()/1024f;
            tex[k]=Vector2.zero;tex[k+1]=new Vector2(u,0);tex[k+2]=new Vector2(u,v);tex[k+3]=new Vector2(0,v);
        }
        for(int i=0;i<faces;i++){
            int k=i*4,id=i*6;
            var normal=Vector3.Cross(p[k+2]-p[k],p[k+3]-p[k+1]);
            float length=normal.magnitude;
            normal=length>1e-9f?normal/length:Vector3.up;
            var a=new Vector4(mat[i],exposure[i]*.01f,reader.ReadByte()*.0025f,1f);
            for(int j=0;j<4;j++){aux.Add(a);normals[k+j]=normal;}
            indices[id]=k;indices[id+1]=k+1;indices[id+2]=k+2;
            indices[id+3]=k;indices[id+4]=k+2;indices[id+5]=k+3;
        }
        if(reader.BaseStream.ReadByte()!=-1)throw new InvalidDataException("Unexpected corridor data");
        var mesh = new Mesh {name=Path.GetFileNameWithoutExtension(ctx.assetPath),indexFormat=IndexFormat.UInt16};
        mesh.vertices=p;mesh.normals=normals;mesh.colors=colors;mesh.uv=tex;
        mesh.SetUVs(1,aux);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();
        ctx.AddObjectToAsset("mesh",mesh);ctx.SetMainObject(mesh);
    }
}
