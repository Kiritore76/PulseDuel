using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace PulseDuel.Editor
{
    public static class ArenaArtTool
    {
        [MenuItem("Pulse Duel/Art/Apply Sci Fi Rendering")]
        public static void Apply()
        {
            var arena = Object.FindAnyObjectByType<ArenaBuilder>();
            if (arena == null || arena.Environment == null) { Debug.LogError("Open the Riftworks arena first."); return; }
            Undo.RegisterFullObjectHierarchyUndo(arena.gameObject,"Apply sci fi rendering");
            var previousPaint=arena.Environment.Find(ArenaGraffiti.RootName);
            if(previousPaint!=null && previousPaint.Find(ArenaGraffiti.Revision)==null) Undo.DestroyObjectImmediate(previousPaint.gameObject);
            arena.EnsureLayoutUpgrades();
            ArenaArt.Apply(arena.Environment);
            ArenaDetailPass.Apply(arena.Environment);
            ArenaGraffiti.Apply(arena.Environment);
            ArenaArt.ConfigureLighting(arena.Environment);
            ArenaRenderPolish.Ensure(arena.Environment);
            const string folder="Assets/Materials/PulseDuel/Art";
            Directory.CreateDirectory(folder); AssetDatabase.Refresh();
            // Persist generated materials so the saved scene also works outside Play Mode.
            foreach(var r in arena.Environment.GetComponentsInChildren<Renderer>())
            {
                var m=r.sharedMaterial;
                if(m==null || AssetDatabase.Contains(m)) continue;
                foreach(string property in new[]{"_BaseMap","_MetallicGlossMap","_BumpMap"})
                {
                    var texture=m.GetTexture(property);
                    if(texture!=null && !AssetDatabase.Contains(texture))
                        AssetDatabase.CreateAsset(texture,AssetDatabase.GenerateUniqueAssetPath(folder+"/"+texture.name+".asset"));
                }
                AssetDatabase.CreateAsset(m,AssetDatabase.GenerateUniqueAssetPath(folder+"/"+m.name+".mat"));
            }
            foreach(var probe in arena.Environment.GetComponentsInChildren<ReflectionProbe>())
                if(probe.customBakedTexture!=null && !AssetDatabase.Contains(probe.customBakedTexture))
                    AssetDatabase.CreateAsset(probe.customBakedTexture,AssetDatabase.GenerateUniqueAssetPath(folder+"/Sky reflection.asset"));
            foreach(var volume in arena.Environment.GetComponentsInChildren<Volume>())
            {
                var profile=volume.sharedProfile;
                if(profile==null) continue;
                if(AssetDatabase.Contains(profile)) { EditorUtility.SetDirty(profile); foreach(var setting in profile.components) EditorUtility.SetDirty(setting); continue; }
                AssetDatabase.CreateAsset(profile,AssetDatabase.GenerateUniqueAssetPath(folder+"/Atmosphere.asset"));
                foreach(var component in profile.components) AssetDatabase.AddObjectToAsset(component,profile);
                EditorUtility.SetDirty(profile);
            }
            foreach(var f in arena.Environment.GetComponentsInChildren<MeshFilter>())
                if(f.sharedMesh!=null && (f.sharedMesh.name=="Cube" || (f.sharedMesh.name=="Chamfered armor" && f.sharedMesh.uv.Length==0)) && (f.name.Contains("Cargo") || f.name.Contains("Blast Wall") || f.name.Contains("Shell")))
                    f.sharedMesh=ArmorBevel.Create(f.transform.lossyScale);
            var art=arena.Environment.Find(ArenaArt.RootName);
            foreach(var collider in art.GetComponentsInChildren<Collider>())
                if(collider.enabled) throw new System.InvalidOperationException("Art collider must be disabled: "+collider.name);
            int count=art.GetComponentsInChildren<Transform>().Length;
            if(ArenaArt.Apply(arena.Environment) || count!=art.GetComponentsInChildren<Transform>().Length)
                throw new System.InvalidOperationException("Art application must be idempotent.");
            var details=arena.Environment.Find(ArenaDetailPass.RootName);
            foreach(var collider in details.GetComponentsInChildren<Collider>())
                if(collider.enabled) throw new System.InvalidOperationException("Detail collision enabled: "+collider.name);
            if(ArenaDetailPass.Apply(arena.Environment)) throw new System.InvalidOperationException("Detail pass must be idempotent.");
            var stories=arena.Environment.Find(ArenaGraffiti.RootName);
            bool paintedCollision=false;
            foreach(var collider in stories.GetComponentsInChildren<Collider>()) paintedCollision |= collider.enabled;
            if(paintedCollision || ArenaGraffiti.Apply(arena.Environment))
                throw new System.InvalidOperationException("Graffiti must be collision free and idempotent.");
            Debug.Log("PASS: All art passes are collision free and idempotent.");
            foreach(var f in arena.Environment.GetComponentsInChildren<MeshFilter>())
                if(f.sharedMesh!=null && !AssetDatabase.Contains(f.sharedMesh))
                    AssetDatabase.CreateAsset(f.sharedMesh,AssetDatabase.GenerateUniqueAssetPath(folder+"/Beveled armor.asset"));
            foreach(var r in arena.Environment.GetComponentsInChildren<Renderer>())
            {
                var m=r.sharedMaterial;
                if(m!=null && m.HasProperty("_EmissionColor") && m.GetColor("_EmissionColor").maxColorComponent>0)
                { m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive; m.EnableKeyword("_EMISSION"); EditorUtility.SetDirty(m); }
            }
            EditorSceneManager.MarkSceneDirty(arena.gameObject.scene);
            AssetDatabase.SaveAssets();
            Preview();
        }
        [MenuItem("Pulse Duel/Art/45 Degree Overview")]
        public static void Preview()
        {
            if(SceneView.lastActiveSceneView != null)
                SceneView.lastActiveSceneView.LookAt(new Vector3(0,3,0),Quaternion.Euler(45,45,0),55,true);
        }
        // Batch entry point: open the scene, apply art, save, and render an actual Unity preview.
        public static void BuildAndRender()
        {
            EditorSceneManager.OpenScene(PulseDuelSceneTool.ScenePath);
            RenderCurrent();
        }
        static void ExportView(Camera camera,RenderTexture rt,Vector3 position,Vector3 target,float fov,string path)
        {
            camera.transform.position=position; camera.transform.LookAt(target); camera.fieldOfView=fov;
            RenderPipeline.SubmitRenderRequest(camera,new RenderPipeline.StandardRequest { destination=rt });
            RenderPipeline.SubmitRenderRequest(camera,new RenderPipeline.StandardRequest { destination=rt }); RenderTexture.active=rt;
            var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            try { image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0); image.Apply(); File.WriteAllBytes(path,image.EncodeToPNG()); }
            finally { Object.DestroyImmediate(image); }
        }
        public static void RenderCurrent()
        {
            Apply();
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            bool previousAsync=ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation=false;
            var go=new GameObject("Temporary overview camera");
            var camera=go.AddComponent<Camera>(); camera.orthographic=true; camera.orthographicSize=51;
            camera.transform.rotation=Quaternion.Euler(45,45,0);
            camera.transform.position=new Vector3(0,3,0)-camera.transform.forward*130;
            camera.farClipPlane=350; camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.065f,.12f,.17f); ArenaAtmosphere.Camera(camera);
            var rt=new RenderTexture(1920,1440,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB); camera.targetTexture=rt;
            var previous=RenderTexture.active;
            try
            {
                RenderPipeline.SubmitRenderRequest(camera,new RenderPipeline.StandardRequest { destination=rt });
                RenderPipeline.SubmitRenderRequest(camera,new RenderPipeline.StandardRequest { destination=rt }); RenderTexture.active=rt;
                var image=new Texture2D(1920,1440,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,1920,1440),0,0);
                // Export the sRGB render target as PNG.
                var pixels=image.GetPixels();
                image.SetPixels(pixels); image.Apply();
                Directory.CreateDirectory(".codex-checks");
                File.WriteAllBytes(".codex-checks/arena-overview.png",image.EncodeToPNG());
                Object.DestroyImmediate(image);
                camera.orthographic=false; camera.fieldOfView=53;
                camera.transform.position=new Vector3(-28,17,-27); camera.transform.LookAt(new Vector3(0,4.6f,0));
                RenderPipeline.SubmitRenderRequest(camera,new RenderPipeline.StandardRequest { destination=rt });
                RenderPipeline.SubmitRenderRequest(camera,new RenderPipeline.StandardRequest { destination=rt }); RenderTexture.active=rt;
                var detail=new Texture2D(1920,1440,TextureFormat.RGB24,false);
                detail.ReadPixels(new Rect(0,0,1920,1440),0,0); detail.Apply();
                File.WriteAllBytes(".codex-checks/arena-detail.png",detail.EncodeToPNG());
                Object.DestroyImmediate(detail);
                ExportView(camera,rt,new Vector3(-13.5f,4.4f,-17),new Vector3(-5.45f,1.65f,-6.69f),42,".codex-checks/arena-sdu-relay.png");
                ExportView(camera,rt,new Vector3(-35.5f,3.2f,3.2f),new Vector3(-28.69f,1.7f,9.5f),46,".codex-checks/arena-sdu-hangar.png");
                ExportView(camera,rt,new Vector3(7,8,-16),new Vector3(6,.05f,-11.2f),43,".codex-checks/arena-floor-paint.png");
            }
            finally { ShaderUtil.allowAsyncCompilation=previousAsync; RenderTexture.active=previous; camera.targetTexture=null; rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(go); }
            Debug.Log("PASS: Sci fi art saved and overview rendered.");
        }
    }
}
