using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;

public static class PuertoBuild
{
    const string Stage = "Assets/Puerto.unity";
    [MenuItem("Tifón/Generar Puerto")]
    public static void Prepare()
    {
        if (!File.Exists("Import/world.bin") || Directory.GetFiles("Import", "*.vat").Length != 8)
            throw new BuildFailedException("Faltan los recursos de Puerto. Ejecutar Preparar.ps1.");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        const string generated = "Assets/PuertoGen";
        if (!AssetDatabase.IsValidFolder(generated)) AssetDatabase.CreateFolder("Assets","PuertoGen");
        var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(generated+"/Pipeline.asset");
        if (!asset)
        {
            var data = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(data,generated+"/Renderer.asset");
            asset = UniversalRenderPipelineAsset.Create(data);
            asset.msaaSampleCount=4;
            asset.supportsHDR=true;
            asset.renderScale=1;
            asset.shadowDistance=85;
            AssetDatabase.CreateAsset(asset,generated+"/Pipeline.asset");
        }
        GraphicsSettings.defaultRenderPipeline = asset;
        QualitySettings.renderPipeline = asset;
        QualitySettings.vSyncCount = 0;
        PlayerSettings.colorSpace=ColorSpace.Linear;
        PlayerSettings.companyName="Tifon";
        PlayerSettings.productName="Tifón · Puerto URP";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.tifon.puerto.urp");
        PlayerSettings.bundleVersion="0.1.0";
        PlayerSettings.Android.bundleVersionCode=1;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.Android.splitApplicationBinary=false;
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3});
        EditorUserBuildSettings.buildAppBundle=false;
        AssetDatabase.SaveAssets();
        // Reimport glTF assets with the URP shader generator selected.
        foreach(var path in Directory.GetFiles("Assets/Resources/Models","*.glb"))
        {
            string f=path.Replace('\\','/');
            AssetDatabase.ImportAsset(f,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(f)) throw new BuildFailedException("glTFast no importó "+f);
        }
        var game=new GameObject("Operación Tifón").AddComponent<Tifon>();
        game.smokeMat=new Material(Shader.Find("Tifon/Bruma"));
        AssetDatabase.CreateAsset(game.smokeMat,generated+"/Bruma.mat");
        game.gateMat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        game.gateMat.color=new Color(.40f,.26f,.13f);
        AssetDatabase.CreateAsset(game.gateMat,generated+"/Vallas.mat");
        game.sky=new Material(Shader.Find("Skybox/Procedural"));
        AssetDatabase.CreateAsset(game.sky,generated+"/Cielo.mat");
        Patio.Create(game);
        HordaImport.Create();
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.fog=true;
        RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.fogDensity=.003f;
        EditorSceneManager.SaveScene(scene,Stage);
        EditorBuildSettings.scenes=new [] {new EditorBuildSettingsScene(Stage,true)};
        AssetDatabase.SaveAssets();
    }
    [MenuItem("Tifón/Compilar APK")]
    public static void Android()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android))
            throw new BuildFailedException("Falta Android Build Support");
        Prepare();
        Directory.CreateDirectory("Build");
        var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=new[]{Stage},locationPathName="Build/Tifon_Puerto_URP.apk",
            target=BuildTarget.Android, options=BuildOptions.CompressWithLz4HC
        });
        if(r.summary.result!=BuildResult.Succeeded) throw new BuildFailedException(r.summary.result.ToString());
    }
}

class TexturasPuerto : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Skins/")&&!assetPath.StartsWith("Assets/Yard/")) return;
        var t=(TextureImporter)assetImporter;
        t.maxTextureSize=8192;
        t.mipmapEnabled=true;
        t.anisoLevel=8;
        t.sRGBTexture=assetPath.Contains("albedo")||assetPath.EndsWith("/tex4.png")||assetPath.EndsWith("/tex0.png");
        t.wrapMode=assetPath.Contains("tex11.")||assetPath.Contains("tex4.") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        var a=t.GetPlatformTextureSettings("Android");
        a.overridden=true; a.maxTextureSize=8192; a.format=TextureImporterFormat.ASTC_4x4;
        t.SetPlatformTextureSettings(a);
    }
}
