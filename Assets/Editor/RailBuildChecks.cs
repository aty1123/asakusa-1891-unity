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
    const string StockPath = "Assets/Resources/RailSim/Keikyu1891.gltf";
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

    static void ConfigureRenderer(UniversalRenderPipelineAsset pipeline)
    {
        const string path = "Assets/RailForwardPlus.asset";
        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
        if (!renderer){
            const string packageRenderer = "Packages/com.unity.render-pipelines.universal/Runtime/Data/UniversalRendererData.asset";
            var template = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(packageRenderer);
            if (!template) throw new BuildFailedException("URP renderer resources are missing.");
            renderer = Object.Instantiate(template);
            renderer.name = "RailForwardPlus";
            renderer.renderingMode = RenderingMode.ForwardPlus;
            renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            AssetDatabase.CreateAsset(renderer, path);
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
        if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path)) return;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.name = "DrivingProfile";
        AssetDatabase.CreateAsset(profile, path);
        var tone = profile.Add<Tonemapping>();
        tone.mode.Override(TonemappingMode.ACES);
        var bloom = profile.Add<Bloom>();
        bloom.threshold.Override(1.18f);bloom.intensity.Override(.21f);
        bloom.highQualityFiltering.Override(true);bloom.scatter.Override(.62f);
        AssetDatabase.AddObjectToAsset(tone, profile);
        AssetDatabase.AddObjectToAsset(bloom, profile);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
    }
    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.Android) return;
        UseDrivingPipeline();
        if (GraphicsSettings.currentRenderPipeline != GraphicsSettings.defaultRenderPipeline)
            throw new BuildFailedException("Android quality overrides the Asakusa URP asset.");

        var serialized = new SerializedObject(GraphicsSettings.defaultRenderPipeline);
        var renderers = serialized.FindProperty("m_RendererDataList");
        if (renderers == null || renderers.arraySize == 0 ||
            !(renderers.GetArrayElementAtIndex(0).objectReferenceValue is UniversalRendererData))
            throw new BuildFailedException("RailURP is missing its Universal Renderer.");

        // A cached import from the previous Built-in build retains the old glTF materials.
        if (!HasDrivingMaterials())
            AssetDatabase.ImportAsset(StockPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        if (!HasDrivingMaterials())
            throw new BuildFailedException("Keikyu1891 has missing or Built-in materials after URP reimport. Run a clean Android build.");
        Debug.Log("[Asakusa] Android uses RailURP. Forward+ renderer and 1891 materials inspected.");
    }

    static bool HasDrivingMaterials()
    {
        var stock = AssetDatabase.LoadAssetAtPath<GameObject>(StockPath);
        if (!stock) return false;
        var materials = new HashSet<Material>();
        foreach (var renderer in stock.GetComponentsInChildren<MeshRenderer>(true))
            foreach (var material in renderer.sharedMaterials) materials.Add(material);
        if (materials.Count == 0) return false;
        bool hasBodyTexture = false;
        bool head = false, tail = false;
        foreach (var material in materials)
        {
            if (!material || !material.shader || material.shader.name.Contains("Error")) return false;
            if (AssetDatabase.GetAssetPath(material.shader).Contains("/Built-In/")) return false;
            if(RailSimStock.TryMaterialIndex(material.name,out int id)){head|=id==33;tail|=id==65;}
            foreach (var property in material.GetTexturePropertyNames())
            {
                var texture = material.GetTexture(property);
                if (texture && AssetDatabase.GetAssetPath(texture).StartsWith("Assets/")) hasBodyTexture = true;
            }
        }
        return hasBodyTexture && head && tail;
    }
}

// Log the final counts after URP's stripper, including the graphics backend. This
// distinguishes a missing pass from a shader merely being present in Resources.
public sealed class RailShaderDiagnostics : IPreprocessShaders
{
    public int callbackOrder => int.MaxValue;
    public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> variants)
    {
        if (!string.Equals(snippet.passName, "RailLitForward", System.StringComparison.OrdinalIgnoreCase) &&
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
