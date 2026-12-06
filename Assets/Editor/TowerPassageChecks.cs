using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace PulseDuel.Editor
{
    public static class TowerPassageChecks
    {
        static readonly List<string> results=new List<string>();
        static void Check(bool value,string message)
        { if(!value) throw new InvalidOperationException(message); results.Add("PASS: "+message); }
        public static void BuildCheckAndRender()
        {
            EditorSceneManager.OpenScene(PulseDuelSceneTool.ScenePath);
            ArenaArtTool.Apply();
            var arena=UnityEngine.Object.FindAnyObjectByType<ArenaBuilder>(); var env=arena.Environment;
            var temp=new GameObject("Temporary tower verification");
            try
            {
                int count=env.GetComponentsInChildren<Transform>(true).Length;
                Check(!arena.EnsureLayoutUpgrades() && count==env.GetComponentsInChildren<Transform>(true).Length,"Tower upgrades are idempotent");
                var actor=new GameObject("Passage probe"); actor.transform.SetParent(temp.transform); actor.transform.position=new Vector3(-31,.04f,-27);
                var body=actor.AddComponent<CharacterController>(); body.height=1.8f; body.radius=.35f; body.center=Vector3.up*.9f;
                Physics.SyncTransforms();
                for(int level=0;level<3;level++)
                {
                    float y=level*CentralTower.Storey;
                    bool cast=PassagePlacementSolver.Solve(new Ray(new Vector3(3,y+1.6f,.5f),Vector3.up),PassageDirection.Through,body,12,4,out var vertical,out var reason);
                    Check(cast && Mathf.Abs(vertical.ExitFeet.y-(y+3.24f))<.12f,"Ceiling Q reaches next floor from storey "+(level+1)+" / "+reason+" / "+vertical.ExitFeet);
                    float outside=level==0?-11:level==1?-9.3f:-7.9f;
                    cast=PassagePlacementSolver.Solve(new Ray(new Vector3(outside,y+1.5f,2.5f),Vector3.right),PassageDirection.Up,body,12,4,out var terrace,out reason);
                    Check(cast && Mathf.Abs(terrace.ExitFeet.y-(y+3.24f))<.12f && PassagePlacementSolver.StableSupport(terrace.ExitFeet,new PassageShape(body)),"Exterior Q-up reaches stable setback terrace "+(level+1)+" / "+reason+" / "+terrace.ExitFeet);
                    float start=level==0?-3.5f:level==1?-.5f:2f,z=level==0?-1:.7f;
                    cast=PassagePlacementSolver.Solve(new Ray(new Vector3(start,y+1.5f,z),Vector3.right),PassageDirection.Through,body,12,4,out var through,out reason);
                    Check(cast && Mathf.Abs(through.ExitFeet.y-(y+.04f))<.12f,"Thin phase partition offers same-floor shortcut "+(level+1)+" / "+reason+" / "+through.ExitFeet);
                }
                Check(!PassagePlacementSolver.Solve(new Ray(new Vector3(33,1.6f,-28),Vector3.right),PassageDirection.Through,body,12,4,out _,out _),"Arena boundary still rejects Q exits");
                body.stepOffset=.3f; body.skinWidth=.04f;
                var lows=new[]{new Vector3(-7.3f,.04f,2.5f),new Vector3(6.3f,3.24f,-1.4f),new Vector3(-4.7f,6.44f,.9f)};
                for(int flight=0;flight<3;flight++)
                {
                    body.enabled=false; actor.transform.position=lows[flight]; body.enabled=true;
                    var along=flight==1?Vector3.left:Vector3.right;
                    for(int step=0;step<250;step++) body.Move(along*.03f+Vector3.down*.04f);
                    Check(Mathf.Abs(actor.transform.position.y-(flight+1)*3.2f)<.2f,"CharacterController physically climbs flight "+(flight+1)+" / "+actor.transform.position);
                }
                body.enabled=false; actor.transform.position=new Vector3(-31,.04f,-27); body.enabled=true;
                var navigation=temp.AddComponent<ArenaNavigation>(); Check(navigation.Build(env),"Navigation builds for taller central tower");
                bool allReachable=true;
                foreach(var point in new[]{new Vector3(3,.04f,0),new Vector3(4,3.24f,.5f),new Vector3(3,6.44f,.5f),new Vector3(3,9.64f,.5f),new Vector3(-9.05f,3.24f,2.5f),new Vector3(-7.7f,6.44f,2.5f),ArenaBuilder.WestHighPoint,ArenaBuilder.EastHighPoint})
                {
                    var path=new NavMeshPath();
                    bool sample=NavMesh.SamplePosition(point,out var hit,.45f,NavMesh.AllAreas);
                    bool reachable=sample && Mathf.Abs(hit.position.y-point.y)<.2f && NavMesh.CalculatePath(ArenaBuilder.PlayerSpawn,hit.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete;
                    results.Add((reachable?"PASS: ":"FAIL: ")+"AI ground route reaches "+point+" / sampled "+hit.position+" / "+path.status); allReachable &= reachable;
                }
                if(!allReachable) foreach(var p in new[]{new Vector3(6.5f,3.25f,-1.4f),new Vector3(5,3.7f,-1.4f),new Vector3(3,4.7f,-1.4f),new Vector3(1,5.7f,-1.4f),new Vector3(-.8f,6.45f,-1.4f),new Vector3(-5.1f,6.45f,.9f),new Vector3(-14.9f,5.8f,0)})
                {
                    var path=new NavMeshPath(); bool found=NavMesh.SamplePosition(p,out var sample,.5f,NavMesh.AllAreas);
                    bool route=found && NavMesh.CalculatePath(ArenaBuilder.PlayerSpawn,sample.position,NavMesh.AllAreas,path);
                    results.Add("DIAGNOSTIC: "+p+" sampled "+sample.position+" found="+found+" route="+route+" "+path.status+" end="+(path.corners.Length>0?path.corners[path.corners.Length-1]:Vector3.zero));
                }
                if(!allReachable)
                    foreach(var hit in Physics.OverlapCapsule(new Vector3(1,6.2f,-1.4f),new Vector3(1,7.2f,-1.4f),.45f,~0,QueryTriggerInteraction.Ignore))
                        results.Add("OVERHEAD: "+hit.name+" parent="+hit.transform.parent.name+" bounds="+hit.bounds);
                Check(allReachable,"AI reaches every sampled floor, terrace and skywalk");
                var shader=Resources.Load<Shader>("VoidPassage");
                Check(shader!=null && shader.isSupported && !ShaderUtil.ShaderHasError(shader),"Portal shader imports without errors");
                var active=PassageVisual.Create(temp.transform,PassagePlacementSolver.PortalCenter(new Vector3(-5.45f,.04f,-7.2f),new Vector3(-5.45f,1.6f,-6.6f),Vector3.back),Vector3.back);
                var material=active.GetComponent<Renderer>().sharedMaterial;
                Check(material.GetInt("_ZTest")== (int)CompareFunction.LessEqual,"Active portal respects opaque occluders");
                var preview=PassageVisual.Create(temp.transform,new Vector3(-7.6f,1.05f,-6.705f),Vector3.back,true);
                Check(preview.GetComponent<Renderer>().sharedMaterial.GetInt("_ZTest")== (int)CompareFunction.LessEqual,"Entry preview uses wall depth testing");
                preview.SetPreview(true,true);
                Check(preview.GetComponent<Renderer>().sharedMaterial.GetFloat("_Ghost")>.5f,"Exit locator uses dedicated faint-outline mode");
                preview.gameObject.SetActive(false);
                RenderPortal(temp.transform,".codex-checks/portal-wall.png");
                Check(!ShaderUtil.ShaderHasError(shader),"Portal shader compiles during actual URP render");
                // Also verify the procedural creation path used by legacy scenes and fresh projects.
                UnityEngine.Object.DestroyImmediate(navigation);
                env.gameObject.SetActive(false);
                var freshObject=new GameObject("Temporary fresh arena"); freshObject.transform.SetParent(temp.transform);
                try
                {
                    var fresh=freshObject.AddComponent<ArenaBuilder>(); fresh.BuildEnvironment(); Physics.SyncTransforms();
                    Check(fresh.Environment.Find("Central Relay/"+CentralTower.Revision)!=null,"Fresh arena generation creates the three-storey tower");
                    for(int level=0;level<3;level++)
                    {
                        bool solved=PassagePlacementSolver.Solve(new Ray(new Vector3(3,level*3.2f+1.6f,.5f),Vector3.up),PassageDirection.Through,body,12,4,out var upper,out var error);
                        Check(solved && Mathf.Abs(upper.ExitFeet.y-(level+1)*3.2f-.04f)<.12f,"Fresh arena Q ceiling route "+(level+1)+" / "+error);
                    }
                    var freshNav=freshObject.AddComponent<ArenaNavigation>(); Check(freshNav.Build(fresh.Environment),"Fresh arena navigation builds");
                    var freshPath=new NavMeshPath();
                    Check(NavMesh.SamplePosition(new Vector3(3,9.64f,.5f),out var roofPoint,.45f,NavMesh.AllAreas) && NavMesh.CalculatePath(ArenaBuilder.PlayerSpawn,roofPoint.position,NavMesh.AllAreas,freshPath) && freshPath.status==NavMeshPathStatus.PathComplete,"Fresh arena ground-to-roof AI route is complete");
                }
                finally { UnityEngine.Object.DestroyImmediate(freshObject); env.gameObject.SetActive(true); ArenaArt.ConfigureLighting(env); }
                results.Add("RESULT: PASS");
            }
            catch(Exception e) { results.Add(e.ToString()); results.Add("RESULT: FAIL"); throw; }
            finally
            {
                UnityEngine.Object.DestroyImmediate(temp); Directory.CreateDirectory(".codex-checks");
                File.WriteAllLines(".codex-checks/tower-passage-checks.txt",results);
            }
            EditorSceneManager.SaveScene(arena.gameObject.scene);
            ArenaArtTool.RenderCurrent();
        }
        static void RenderPortal(Transform parent,string path)
        {
            bool async=ShaderUtil.allowAsyncCompilation; ShaderUtil.allowAsyncCompilation=false;
            var go=new GameObject("Portal inspection camera"); go.transform.SetParent(parent,false); var camera=go.AddComponent<Camera>();
            camera.transform.position=new Vector3(-10,2.6f,-13); camera.transform.LookAt(new Vector3(-5.45f,1.1f,-6.6f));
            camera.fieldOfView=43; camera.farClipPlane=250; camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(.065f,.12f,.17f); ArenaAtmosphere.Camera(camera);
            var rt=new RenderTexture(1280,960,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB); var previous=RenderTexture.active;
            try
            {
                RenderPipeline.SubmitRenderRequest(camera,new RenderPipeline.StandardRequest{destination=rt});
                RenderPipeline.SubmitRenderRequest(camera,new RenderPipeline.StandardRequest{destination=rt}); RenderTexture.active=rt;
                var image=new Texture2D(1280,960,TextureFormat.RGB24,false); image.ReadPixels(new Rect(0,0,1280,960),0,0); image.Apply();
                File.WriteAllBytes(path,image.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(image);
            }
            finally { RenderTexture.active=previous; rt.Release(); UnityEngine.Object.DestroyImmediate(rt); ShaderUtil.allowAsyncCompilation=async; }
        }
    }
}
