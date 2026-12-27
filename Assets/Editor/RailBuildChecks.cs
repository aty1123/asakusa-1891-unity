using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed class RailBuildChecks : IPreprocessBuildWithReport
{
    const string PipelinePath = "Assets/RailURP.asset";
    const string StockPath = "Assets/Resources/RailSim/Keikyu1891.railstock";
    public int callbackOrder => -10000;

    internal static void UseDrivingPipeline()
    {
        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
        if (!pipeline)
            throw new BuildFailedException("Cannot load the checked-in driving pipeline at " + PipelinePath);
        ConfigureRenderer(pipeline);
        EnsureVolumeProfile();
        if (GraphicsSettings.defaultRenderPipeline != pipeline)
            GraphicsSettings.defaultRenderPipeline = pipeline;
        // A quality level with no override already inherits the project default.
        int original = QualitySettings.GetQualityLevel();
        try
        {
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                var overrideAsset = QualitySettings.GetRenderPipelineAssetAt(i);
                if (!overrideAsset || overrideAsset == pipeline) continue;
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
        }
        finally
        {
            if (original != QualitySettings.GetQualityLevel()) QualitySettings.SetQualityLevel(original, false);
        }
    }

    static bool rendererPrepared;

    static void ConfigureRenderer(UniversalRenderPipelineAsset pipeline)
    {
        const string path = "Assets/RailForwardPlus.asset";
        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
        const string packageData = "Packages/com.unity.render-pipelines.universal/Runtime/Data/";
        var template = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(packageData + "UniversalRendererData.asset");
        if (!template || !renderer) throw new BuildFailedException("Cannot load Universal Renderer at " + path);
        if (!rendererPrepared)
        {
            // Preserve the asset identity that shader stripping reads, and inherit the installed URP revision's resources.
            EditorUtility.CopySerialized(template, renderer);
            renderer.name = "RailForwardPlus";
            renderer.renderingMode = RenderingMode.ForwardPlus;
            renderer.copyDepthMode = CopyDepthMode.AfterOpaques;
            pipeline.shadowCascadeCount = 4;
            pipeline.supportsCameraDepthTexture = true;
            EditorUtility.SetDirty(pipeline);
            renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(packageData + "PostProcessData.asset");
            if (!renderer.postProcessData) throw new BuildFailedException("Missing URP post process data");
            EditorUtility.SetDirty(renderer);
            AssetDatabase.SaveAssets();
            rendererPrepared = true;
        }
        var serialized = new SerializedObject(pipeline);
        var slot = serialized.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0);
        if (slot.objectReferenceValue != renderer){
            slot.objectReferenceValue = renderer;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }
    }

    static void EnsureVolumeProfile()
    {
        const string path = "Assets/Resources/Optics/DrivingProfile.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (!profile || !profile.TryGet<Tonemapping>(out _) || !profile.TryGet<Bloom>(out _) ||
            !profile.TryGet<ColorAdjustments>(out _) || !profile.TryGet<Vignette>(out _))
            throw new BuildFailedException("Missing driving optics component in " + path);
    }
    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.Android) return;
        UseDrivingPipeline();
        if (QualitySettings.renderPipeline && QualitySettings.renderPipeline != GraphicsSettings.defaultRenderPipeline)
            throw new BuildFailedException("Android quality overrides the Asakusa URP asset.");

        var serialized = new SerializedObject(GraphicsSettings.defaultRenderPipeline);
        var renderers = serialized.FindProperty("m_RendererDataList");
        if (renderers == null || renderers.arraySize == 0 ||
            !(renderers.GetArrayElementAtIndex(0).objectReferenceValue is UniversalRendererData))
            throw new BuildFailedException("RailURP is missing its Universal Renderer.");

        foreach(string map in new[]{"Diffuse","Masks","nor_gl"}){
            string path="Assets/Resources/Surfaces/"+map+".jpg";
            var image=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(!image||image.width<4096)throw new BuildFailedException("PBR surface did not import: "+path);
        }
        foreach(string name in new[]{"RailLit","RailGlass","RailAir"}){
            string path="Assets/Resources/Shaders/"+name+".shader";
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(path);
            if(!shader||ShaderUtil.ShaderHasError(shader))throw new BuildFailedException("Rail shader check failed: "+path);
        }
        for(int i=1600;i<=1616;i++){
            if(!AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Resources/Rail/Parts/"+i+".rmesh"))
                throw new BuildFailedException("Missing detail geometry "+i);
        }
        for(int i=1620;i<=1623;i++){
            if(!AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Resources/Rail/Parts/"+i+".rmesh"))
                throw new BuildFailedException("Missing imported fixture "+i);
            foreach(string suffix in new[]{"diff","nor_gl","arm"})
                if(!AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Rail/Fixtures/"+i+"_"+suffix+".jpg"))
                    throw new BuildFailedException("Missing fixture surface "+i+" "+suffix);
        }
        var signs=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Rail/signs.png");
        if(!signs || signs.width<4096)throw new BuildFailedException("Sign atlas import failed");
        for(int i=-6;i<=464;i++){
            var track=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Resources/Rail/Track/"+i+".rmesh");
            if(!track||track.vertexCount<1000||(track.vertexCount>65535 && track.indexFormat!=IndexFormat.UInt32))
                throw new BuildFailedException("Track import failed at "+i);
        }
        foreach(string id in new[]{"Cable190","Civil190","Feet190"}){
            var layout=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/Rail/"+id+".bytes");
            if(!layout||layout.bytes.Length<1024)throw new BuildFailedException("Missing route data "+id);
        }
        if(!AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Rail/CommuterAtlas.png"))
            throw new BuildFailedException("Missing commuter atlas");
        for(int i=1910;i<=1934;i++){
            var part=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Resources/Rail/Parts/"+i+".rmesh");
            if(!part||part.vertexCount<12||!part.HasVertexAttribute(VertexAttribute.TexCoord1))
                throw new BuildFailedException("Missing rail module "+i);
        }
        CheckCivilSurfaces();
        InspectStock();
        InspectSoundBank("Bank", false);
        InspectSoundBank("Bank1891", true);
        foreach (string effect in new[] {"impact","scrape"})
        {
            string path="Assets/Resources/Rail/Audio/"+effect+".ogg";
            var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (!clip || clip.samples==0) throw new BuildFailedException("Missing contact sound: "+path);
        }
    }

    static void CheckCivilSurfaces()
    {
        var data=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/Rail/Civil190.bytes");
        using var reader=new System.IO.BinaryReader(new System.IO.MemoryStream(data.bytes));
        int beds=0,paving=0,slabs=0;
        for(int page=-6;page<=464;page++){
            if(reader.ReadInt32()!=page)throw new BuildFailedException("Wrong track page "+page);
            int cells=reader.ReadInt32();
            if(cells<20||cells>4096)throw new BuildFailedException("Invalid track count "+page);
            for(int j=0;j<cells;j++){
                int type=reader.ReadInt32();
                if(type>=1910&&type<=1913)beds++;
                else if(type==1914)paving++;
                else if(type>=1921&&type<=1923){beds++;slabs++;}
                else if(type<1924||type==1931||type>1934)
                    throw new BuildFailedException("Unknown track surface "+type);
                for(int a=0;a<12;a++)reader.ReadInt16();
            }
        }
        if(beds!=9720||slabs==0||paving!=1884||reader.BaseStream.Position!=reader.BaseStream.Length)
            throw new BuildFailedException("Route package and track surface data do not match.");
    }

    static void InspectSoundBank(string name, bool modern)
    {
        const string root = "Assets/Resources/Rail/";
        var manifest = AssetDatabase.LoadAssetAtPath<TextAsset>(root + name + ".json");
        if (!manifest) throw new BuildFailedException("Missing sound bank: " + name);
        var bank = JsonUtility.FromJson<RailBank>(manifest.text);
        var layers = modern ? new[] {bank.power, bank.brake, bank.roll, bank.switchPower, bank.switchBrake}
                            : new[] {bank.power, bank.brake, bank.roll};
        foreach (var layer in layers)
        {
            if (layer == null || layer.Length == 0) throw new BuildFailedException("Empty audio layer in " + name);
            foreach (var entry in layer)
            {
                string path = root + "Audio/" + entry.path;
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (!clip || clip.samples <= 0) throw new BuildFailedException("Audio import failed: " + path);
            }
        }
    }

    // -1 denotes an intentionally solid-colour slot in the RailSim model.
    static readonly int[] BodyMaps = {
        0, -1, 1, 2, -1, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, -1,
        13, 14, 15, 16, 17, 18, 19, 20, 21, -1, -1, 22, 23, 24, 25, -1,
        26, 27, 28, -1, 29, -1, 30, 31, 32, -1, -1, -1, -1, 33, 34, 35,
        36, 4, -1, 37, -1, 38, 39, 40, 41, 42, 40, 43, 44, 45, 46, 47,
        48, 49, 50,
    };

    static void InspectStock()
    {
        var stock = AssetDatabase.LoadAssetAtPath<GameObject>(StockPath);
        if (!stock) throw new BuildFailedException("Stock prefab import failed: " + StockPath + ". See RailStockImporter errors.");
        var slots = new HashSet<int>();
        var textures = new HashSet<Texture>();
        var failures = new List<string>();
        foreach (var renderer in stock.GetComponentsInChildren<MeshRenderer>(true))
        {
            var filter = renderer.GetComponent<MeshFilter>();
            var materials = renderer.sharedMaterials;
            if(filter&&filter.sharedMesh&&!filter.sharedMesh.HasVertexAttribute(VertexAttribute.TexCoord1))
                failures.Add(renderer.name+" has no isolated stock motion channel");
            if (!filter || !filter.sharedMesh || filter.sharedMesh.subMeshCount != materials.Length)
                failures.Add(renderer.name + ": mesh/submesh slots inconsistent");
            foreach (var mat in materials)
            {
                if (!mat || !mat.shader || mat.shader.name != "Universal Render Pipeline/Lit")
                {
                    failures.Add(renderer.name + ": " + (mat ? mat.name : "<empty material>") +
                        " shader " + (mat && mat.shader ? mat.shader.name : "<missing>"));
                    continue;
                }
                if (!RailSimStock.TryMaterialIndex(mat.name, out int id))
                {
                    failures.Add(renderer.name + ": unexpected " + mat.name);
                    continue;
                }
                if (id >= BodyMaps.Length) { failures.Add(renderer.name + ": invalid slot " + id); continue; }
                if ((id==33||id==66) && filter && filter.sharedMesh){
                    int sub=System.Array.IndexOf(materials,mat);
                    var lens=filter.sharedMesh;
                    if(sub>=0 && sub<lens.subMeshCount){
                        var positions=lens.vertices;
                        var indices=lens.GetIndices(sub);
                        if(indices.Length==0)failures.Add("Empty 1891 lamp "+id);
                        foreach(int ix in indices){
                            var q=positions[ix];
                            float depth=8.67351f-.225f*(Mathf.Abs(q.x)-1.0073f)-q.z;
                            if(depth<.0028f||depth>.0213f){
                                failures.Add("1891 lens outside the recessed housing "+id);break;
                            }
                        }
                    }
                }
                if (!slots.Add(id)) continue;
                var map = mat.GetTexture("_BaseMap");
                if (BodyMaps[id] < 0) continue;
                string expected = $"Assets/RailSimArt/color_{BodyMaps[id]:00}.png";
                if (!map || AssetDatabase.GetAssetPath(map) != expected)
                    failures.Add(renderer.name + "/" + mat.name + ": expected _BaseMap " + expected);
                else textures.Add(map);
                if (mat.IsKeywordEnabled("_EMISSION") && mat.GetTexture("_EmissionMap") != map)
                    failures.Add(renderer.name + "/" + mat.name + ": missing matching emission texture " + expected);
            }
        }
        for (int i = 0; i < RailStockImporter.SlotCount; i++)
            if (!slots.Contains(i)) failures.Add("Unbound stock slot: " + RailStockImporter.MaterialPath(i));
        if (textures.Count != 51) failures.Add($"Stock uses {textures.Count}/51 expected albedo textures");
        if (failures.Count > 0) throw new BuildFailedException(string.Join("\n", failures));
        Debug.Log($"[Asakusa] Verified native 1891 with {slots.Count} URP materials and {textures.Count} albedo maps.");
    }
}

// Log the final counts after URP's stripper, including the graphics backend. This
// distinguishes a missing pass from a shader merely being present in Resources.
public sealed class RailShaderDiagnostics : IPreprocessShaders
{
    public int callbackOrder => int.MaxValue;
    public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> variants)
    {
        if (!string.Equals(snippet.passName, "RailAirForward", System.StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(snippet.passName, "RailLitForward", System.StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(snippet.passName, "RailGlassForward", System.StringComparison.OrdinalIgnoreCase)) return;
        if (variants.Count == 0)
            Debug.LogWarning($"[Asakusa] {snippet.passName} {snippet.shaderType} has no remaining shader variants.");
        var counts = new Dictionary<ShaderCompilerPlatform, int>();
        foreach (var variant in variants)
        {
            var platform = variant.shaderCompilerPlatform;
            counts.TryGetValue(platform, out int count);
            counts[platform] = count + 1;
        }
        foreach (var entry in counts)
            Debug.Log($"[Asakusa] {snippet.passName} {snippet.shaderType} {entry.Key}: {entry.Value} shader variants");
    }
}
