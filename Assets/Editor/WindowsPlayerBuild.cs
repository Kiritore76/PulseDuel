using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace PulseDuel.Editor
{
    public static class WindowsPlayerBuild
    {
        public static string OutputPath => Path.GetFullPath(Path.Combine(Application.dataPath,"../Builds/Windows/PulseDuel.exe"));
        [MenuItem("Pulse Duel/Build Windows App")]
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before building.");
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64))
                throw new InvalidOperationException("Install Windows Build Support for this Editor version in Unity Hub.");
            PulseDuelSceneTool.CreateOrOpen();
            EnsureRuntimeMaterials();
            var target=BuildTarget.StandaloneWindows64;
            var previousBackend=PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone);
            bool previousDefault=PlayerSettings.GetUseDefaultGraphicsAPIs(target);
            var previousApis=PlayerSettings.GetGraphicsAPIs(target);
            var previousFullscreen=PlayerSettings.fullScreenMode;
            try
            {
                // Mono 不要求额外安装 C++ 工具链；DX11 采用项目已经验证的渲染路径。
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
                PlayerSettings.SetUseDefaultGraphicsAPIs(target,false);
                PlayerSettings.SetGraphicsAPIs(target,new[]{GraphicsDeviceType.Direct3D11});
                PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow;
                Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {scenes=new[]{PulseDuelSceneTool.ScenePath},locationPathName=OutputPath,target=target,options=BuildOptions.None});
                if(report.summary.result!=BuildResult.Succeeded)
                    throw new InvalidOperationException("Windows build failed: "+report.summary.result+", errors="+report.summary.totalErrors);
                Debug.Log("Pulse Duel Windows app built: "+OutputPath);
                if(!Application.isBatchMode)EditorUtility.RevealInFinder(OutputPath);
            }
            finally
            {
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,previousBackend);
                PlayerSettings.SetGraphicsAPIs(target,previousApis);
                PlayerSettings.SetUseDefaultGraphicsAPIs(target,previousDefault);
                PlayerSettings.fullScreenMode=previousFullscreen;
            }
        }
        static void EnsureRuntimeMaterials()
        {
            const string folder="Assets/Resources/PulseDuelRuntimeShaders";
            if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/Resources","PulseDuelRuntimeShaders");
            foreach(string name in new[]{"EnergyUnlit","RainUnlit"})
            {
                string path=folder+"/"+name+".mat"; if(AssetDatabase.LoadAssetAtPath<Material>(path)!=null)continue;
                var shader=Shader.Find(name=="EnergyUnlit"?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Particles/Unlit");
                if(shader==null)throw new InvalidOperationException("URP shader missing: "+name);
                var material=new Material(shader){name=name};
                if(name=="RainUnlit")
                {
                    material.SetFloat("_Surface",1);material.SetFloat("_SrcBlend",5);material.SetFloat("_DstBlend",10);material.SetFloat("_ZWrite",0);
                    material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.renderQueue=3000;
                }
                AssetDatabase.CreateAsset(material,path);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
