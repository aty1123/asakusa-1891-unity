using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

// The stock file stores the converted local transforms, UVs and front-face order in Unity space.
[ScriptedImporter(2, "railstock")]
public sealed class RailStockImporter : ScriptedImporter
{
    internal const int SlotCount = 67;
    internal static string MaterialPath(int i) => $"Assets/RailSimArt/Materials/K1891_{i:00}.mat";

    static string Text(BinaryReader stream) =>
        Encoding.UTF8.GetString(stream.ReadBytes(stream.ReadInt32()));
    static Vector3 Vector(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
    static Quaternion Rotation(BinaryReader r) =>
        new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

    // Declare the native material dependencies before the parallel import workers are scheduled.
    static string[] GatherDependenciesFromSourceFile(string path)
    {
        var paths = new string[SlotCount];
        for (int i = 0; i < paths.Length; i++) paths[i] = MaterialPath(i);
        return paths;
    }

    public override void OnImportAsset(AssetImportContext ctx)
    {
        using var input = File.OpenRead(ctx.assetPath);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using var r = new BinaryReader(gzip);
        if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "KQ14") throw new InvalidDataException(ctx.assetPath);
        var palette = new Material[SlotCount];
        for (int i = 0; i < palette.Length; i++)
        {
            string path = MaterialPath(i);
            ctx.DependsOnArtifact(path);
            palette[i] = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!palette[i]) throw new InvalidDataException("Missing stock material " + path);
        }
        var meshes = new Mesh[r.ReadInt32()];
        var slots = new Material[meshes.Length][];
        for (int i = 0; i < meshes.Length; i++)
        {
            meshes[i] = ReadMesh(r, palette, out slots[i]);
            ctx.AddObjectToAsset("mesh" + i, meshes[i]);
        }
        var nodes = new Transform[r.ReadInt32()];
        var parents = new int[nodes.Length];
        for (int i = 0; i < nodes.Length; i++)
        {
            var go = new GameObject(Text(r));
            nodes[i] = go.transform;
            parents[i] = r.ReadInt32();
            int geometry = r.ReadInt32();
            nodes[i].localPosition = Vector(r);
            nodes[i].localRotation = Rotation(r);
            nodes[i].localScale = Vector(r);
            if (geometry >= 0)
            {
                go.AddComponent<MeshFilter>().sharedMesh = meshes[geometry];
                go.AddComponent<MeshRenderer>().sharedMaterials = slots[geometry];
            }
        }
        for (int i = 1; i < nodes.Length; i++) nodes[i].SetParent(nodes[parents[i]], false);
        GameObject root = nodes[0].gameObject;
        var animation = root.AddComponent<Animation>();
        animation.playAutomatically = false;
        int clipCount = r.ReadInt32();
        for (int i = 0; i < clipCount; i++)
        {
            var clip = new AnimationClip { name = Text(r), legacy = true, frameRate = 30 };
            int channels = r.ReadInt32();
            for (int j = 0; j < channels; j++) ReadChannel(r, nodes, clip);
            clip.EnsureQuaternionContinuity();
            ctx.AddObjectToAsset("clip" + i, clip);
            animation.AddClip(clip, clip.name);
        }
        ctx.AddObjectToAsset("stock", root);
        ctx.SetMainObject(root);
    }

    static Mesh ReadMesh(BinaryReader r, Material[] palette, out Material[] materials)
    {
        var mesh = new Mesh { name = Text(r) };
        materials = new Material[r.ReadInt32()];
        var positions = new List<Vector3>();
        var normals = new List<Vector3>();
        var uv = new List<Vector2>();
        var triangles = new int[materials.Length][];
        for (int i = 0; i < materials.Length; i++)
        {
            materials[i] = palette[r.ReadInt32()];
            int count = r.ReadInt32(), indices = r.ReadInt32(), offset = positions.Count;
            for (int n = 0; n < count; n++) positions.Add(Vector(r));
            for (int n = 0; n < count; n++) normals.Add(Vector(r));
            for (int n = 0; n < count; n++) uv.Add(new Vector2(r.ReadSingle(), r.ReadSingle()));
            var part = new int[indices];
            for (int n = 0; n < indices; n++) part[n] = offset + r.ReadUInt16();
            triangles[i] = part;
        }
        mesh.indexFormat = positions.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16;
        mesh.SetVertices(positions);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uv);
        // This stock moves by transforms. Never alias texture UVs as door motion.
        mesh.SetUVs(1, new List<Vector4>(new Vector4[positions.Count]));
        mesh.subMeshCount = triangles.Length;
        for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i, false);
        mesh.RecalculateBounds();
        return mesh;
    }

    static void ReadChannel(BinaryReader r, Transform[] nodes, AnimationClip clip)
    {
        string path = AnimationUtility.CalculateTransformPath(nodes[r.ReadInt32()], nodes[0]);
        bool rotation = r.ReadInt32() == 1;
        int count = r.ReadInt32(), axes = rotation ? 4 : 3;
        var keys = new Keyframe[axes][];
        for (int axis = 0; axis < axes; axis++) keys[axis] = new Keyframe[count];
        for (int i = 0; i < count; i++)
        {
            float time = r.ReadSingle();
            for (int axis = 0; axis < axes; axis++) keys[axis][i] = new Keyframe(time, r.ReadSingle());
        }
        for (int axis = 0; axis < axes; axis++)
        {
            var curve = new AnimationCurve(keys[axis]);
            for (int i = 0; i < count; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
            }
            clip.SetCurve(path, typeof(Transform), (rotation ? "localRotation." : "localPosition.") + "xyzw"[axis], curve);
        }
    }
}
