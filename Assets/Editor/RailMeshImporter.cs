using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

[ScriptedImporter(2, "rmesh")]
public sealed class RailMeshImporter : ScriptedImporter
{
    public override void OnImportAsset(AssetImportContext ctx)
    {
        using var source = File.OpenRead(ctx.assetPath);
        using var compressed = new GZipStream(source, CompressionMode.Decompress);
        using var r = new BinaryReader(compressed);
        int n = r.ReadInt32(), count = r.ReadInt32();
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
}
