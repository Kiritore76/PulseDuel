using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
namespace PulseDuel.Editor
{
 public static class BulletMarkChecks
 {
  public static void Run()
  {
   EditorSceneManager.OpenScene(PulseDuelSceneTool.ScenePath); ArenaArtTool.Apply();
   var results=new List<string>(); var root=new GameObject("Temporary bullet impact checks");
   try
   {
    var wall=ArenaBuilder.Box("Test impact wall",root.transform,new Vector3(-45,2,-20),new Vector3(6,4,1),new Material(Shader.Find("Universal Render Pipeline/Lit")));
    var collider=wall.GetComponent<Collider>(); Physics.SyncTransforms();
    if(!collider.Raycast(new Ray(new Vector3(-45,2,-24),Vector3.forward),out var hit,6)) throw new Exception("Missing test wall hit");
    var pool=root.AddComponent<BulletImpactMarks>(); pool.Initialize();
    for(int i=0;i<400;i++) if(!pool.Add(hit)) throw new Exception("Valid wall impact rejected");
    if(pool.ActiveCount!=BulletImpactMarks.Capacity || root.GetComponentsInChildren<Renderer>().Length!=BulletImpactMarks.Capacity+1) throw new Exception("Pool exceeds fixed capacity");
    results.Add("PASS: 400 impacts reuse exactly 128 mark renderers");
    var actor=ArenaBuilder.Box("Health target",root.transform,new Vector3(-45,2,-28),Vector3.one,wall.GetComponent<Renderer>().sharedMaterial); actor.AddComponent<Health>(); Physics.SyncTransforms();
    actor.GetComponent<Collider>().Raycast(new Ray(new Vector3(-45,2,-31),Vector3.forward),out var flesh,5);
    if(pool.Add(flesh)) throw new Exception("Actor incorrectly receives wall decal"); results.Add("PASS: Health targets reject wall marks");
    var mark=root.GetComponentsInChildren<MeshRenderer>()[1]; Vector3 before=mark.transform.position;
    wall.transform.position+=Vector3.right*.5f; pool.SendMessage("LateUpdate");
    if(Mathf.Abs(mark.transform.position.x-before.x-.5f)>.01f) throw new Exception("Mark failed to follow surface"); results.Add("PASS: Marks follow their hit surface");
    wall.SetActive(false); pool.SendMessage("LateUpdate"); if(pool.ActiveCount!=0) throw new Exception("Disabled surface retains marks"); results.Add("PASS: Disabled surfaces hide their marks");
    for(int i=0;i<18;i++)
    {
     float x=-6.4f+(i%6)*.3f,y=.8f+(i/6)*.35f;
     if(Physics.Raycast(new Ray(new Vector3(x,y,-9),Vector3.forward),out var real,4,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) pool.Add(real);
    }
    Render(root.transform);
    var shader=Resources.Load<Shader>("BulletCrater"); if(shader==null || !shader.isSupported || ShaderUtil.ShaderHasError(shader)) throw new Exception("Crater shader failed");
    results.Add("PASS: Actual wall marks render with a supported, error-free URP shader"); results.Add("RESULT: PASS");
   }
   catch(Exception e) { results.Add(e.ToString()); results.Add("RESULT: FAIL"); throw; }
   finally { UnityEngine.Object.DestroyImmediate(root); File.WriteAllLines(".codex-checks/bullet-mark-checks.txt",results); }
   EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene()); ArenaArtTool.RenderCurrent();
  }
  static void Render(Transform root)
  {
   bool async=ShaderUtil.allowAsyncCompilation; ShaderUtil.allowAsyncCompilation=false;
   var go=new GameObject("Impact inspection camera"); go.transform.SetParent(root,false); var camera=go.AddComponent<Camera>();
   camera.transform.position=new Vector3(-7.5f,2.4f,-11.7f); camera.transform.LookAt(new Vector3(-5.65f,1.3f,-6.6f)); camera.fieldOfView=35; camera.farClipPlane=200; ArenaAtmosphere.Camera(camera);
   var rt=new RenderTexture(1280,960,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB); var old=RenderTexture.active;
   try { RenderPipeline.SubmitRenderRequest(camera,new RenderPipeline.StandardRequest{destination=rt}); RenderPipeline.SubmitRenderRequest(camera,new RenderPipeline.StandardRequest{destination=rt}); RenderTexture.active=rt;
    var image=new Texture2D(1280,960,TextureFormat.RGB24,false); image.ReadPixels(new Rect(0,0,1280,960),0,0); image.Apply(); File.WriteAllBytes(".codex-checks/bullet-marks.png",image.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(image); }
   finally { RenderTexture.active=old; rt.Release(); UnityEngine.Object.DestroyImmediate(rt); ShaderUtil.allowAsyncCompilation=async; }
  }
 }
}
