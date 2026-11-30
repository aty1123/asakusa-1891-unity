using UnityEditor;
using UnityEngine;

public sealed class RailTextures : AssetPostprocessor
{
    public override uint GetVersion() => 2;

    void OnPreprocessTexture()
    {
        bool stock = assetPath.StartsWith("Assets/RailSimArt/");
        bool route = assetPath.StartsWith("Assets/Resources/Rail/");
        bool optics = assetPath.StartsWith("Assets/Resources/Optics/");
        if (!stock && !route && !optics) return;
        var t = (TextureImporter)assetImporter;
        bool panorama = optics && assetPath.EndsWith(".hdr");
        t.sRGBTexture = !optics && !assetPath.EndsWith("/relief.png");
        t.mipmapEnabled = true;
        t.filterMode = FilterMode.Trilinear;
        t.anisoLevel = optics ? 1 : 8;
        t.npotScale = TextureImporterNPOTScale.None;
        t.wrapMode = stock ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        if (stock && HasCutout(assetPath)){
            t.alphaIsTransparency = true;
            t.mipMapsPreserveCoverage = true;
            t.alphaTestReferenceValue = .42f;
        }
        if (panorama){
            t.textureShape = TextureImporterShape.TextureCube;
            t.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
            var settings = new TextureImporterSettings();
            t.ReadTextureSettings(settings);
            settings.cubemapConvolution = TextureImporterCubemapConvolution.Specular;
            t.SetTextureSettings(settings);
        }
        var a = t.GetPlatformTextureSettings("Android");
        a.name="Android"; a.overridden=true; a.maxTextureSize=panorama?256:2048;
        a.format=panorama?TextureImporterFormat.RGBAHalf:TextureImporterFormat.ASTC_4x4;
        a.compressionQuality=100;
        t.SetPlatformTextureSettings(a);
    }

    static bool HasCutout(string path)
    {
        // These are the base-color textures used by MASK slots in the source.
        switch (System.IO.Path.GetFileNameWithoutExtension(path)){
            case "color_00": case "color_03": case "color_06": case "color_07":
            case "color_08": case "color_09": case "color_16": case "color_18":
            case "color_38": case "color_39": case "color_46": return true;
            default: return false;
        }
    }
}
