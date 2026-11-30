using UnityEditor;
using UnityEngine;

public sealed class RailTextures:AssetPostprocessor
{
    void OnPreprocessTexture(){
        if(!assetPath.StartsWith("Assets/Resources/Rail/"))return;
        var t=(TextureImporter)assetImporter;t.mipmapEnabled=true;t.anisoLevel=8;
        t.maxTextureSize=2048;t.wrapMode=TextureWrapMode.Clamp;
        if(assetPath.EndsWith("relief.png"))t.sRGBTexture=false;
        var a=t.GetPlatformTextureSettings("Android");a.name="Android";a.overridden=true;
        a.format=TextureImporterFormat.ASTC_4x4;a.maxTextureSize=2048;t.SetPlatformTextureSettings(a);
    }
}
