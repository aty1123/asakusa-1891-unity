using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

[ScriptedImporter(1, "rmesh")]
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
        // Keep positive local X on the driver's left when facing local +Z in Unity.
        Vector3 Vector() => new Vector3(-r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        for (int i=0;i<n;i++) positions[i]=Vector();
        for (int i=0;i<n;i++) normals[i]=Vector();
        for (int i=0;i<n;i++) colors[i]=new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        for (int i=0;i<n;i++) uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
        for (int i=0;i<n;i++) motion.Add(new Vector4(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle()));
        var triangles=new int[count];
        for(int i=0;i<count;i+=3){triangles[i]=r.ReadInt32();triangles[i+2]=r.ReadInt32();triangles[i+1]=r.ReadInt32();}
        var mesh=new Mesh {name=Path.GetFileNameWithoutExtension(ctx.assetPath),indexFormat=IndexFormat.UInt32};
        mesh.vertices=positions; mesh.normals=normals; mesh.colors=colors; mesh.uv=uv;
        mesh.SetUVs(1,motion); mesh.SetTriangles(triangles,0); mesh.RecalculateBounds();
        ctx.AddObjectToAsset("mesh",mesh);ctx.SetMainObject(mesh);
    }
}
