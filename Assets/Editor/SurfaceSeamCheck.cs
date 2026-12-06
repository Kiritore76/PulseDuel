using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PulseDuel.Editor
{
    public static class SurfaceSeamCheck
    {
        [MenuItem("Pulse Duel/Run Stair and Wall Surface Seam Check")]
        public static void Run()
        {
            var results=new List<string>();
            try
            {
                PulseDuelSceneTool.CreateOrOpen();var env=UnityEngine.Object.FindAnyObjectByType<ArenaBuilder>().Environment;
                int stairs=0,walls=0;
                foreach(var f in env.GetComponentsInChildren<MeshFilter>())
                {
                    if(f.name=="Interior Stair 24")
                    {
                        float sign=Mathf.Sign(f.transform.forward.z),max=float.NegativeInfinity;
                        foreach(var v in f.sharedMesh.vertices)max=Mathf.Max(max,sign*f.transform.TransformPoint(v).z);
                        Require(max<=6.0501f,"Stair "+(++stairs)+" rendered tread stops at landing edge",results);
                        var c=f.GetComponent<BoxCollider>();Require(c!=null && sign*c.bounds.center.z+c.bounds.extents.z>6.29f,"Stair collider retains full landing connection",results);
                    }
                    if(f.sharedMesh==null || f.GetComponent<SurfaceSeamFix>()?.BrickFixed!=true)continue;
                    var mesh=f.sharedMesh;var vertices=mesh.vertices;var triangles=mesh.triangles;var normals=mesh.normals;bool hiddenTop=false;
                    for(int i=0;i<triangles.Length;i+=3)if(normals[triangles[i]].y>.9f && normals[triangles[i+1]].y>.9f && normals[triangles[i+2]].y>.9f)hiddenTop=true;
                    Require(!hiddenTop,"Brick "+(++walls)+" has no hidden coplanar roof triangles",results);
                    Transform cap=null;foreach(Transform t in f.transform.parent)
                        if(t.name=="Stone top cap" && Vector2.Distance(new Vector2(t.localPosition.x,t.localPosition.z),new Vector2(f.transform.localPosition.x,f.transform.localPosition.z))<.001f){cap=t;break;}
                    Require(cap!=null && Mathf.Abs(cap.GetComponent<Renderer>().bounds.max.y-f.GetComponent<BoxCollider>().bounds.max.y)<.001f,
                        "Stone cap matches collision height exactly",results);
                    float top=float.NegativeInfinity;foreach(var v in vertices)top=Mathf.Max(top,f.transform.TransformPoint(v).y);
                    Require(Mathf.Abs(top-cap.GetComponent<Renderer>().bounds.min.y)<.001f,"Brick sides meet stone cap without overlap",results);
                }
                Require(stairs==3 && walls==8,"All three stair landings and eight brick tops are fixed",results);
                Require(!SurfaceSeamFix.Ensure(env),"Repeated repair does not clone meshes or accumulate offsets",results);
                Directory.CreateDirectory(".codex-checks/surface-seams");
                var go=new GameObject("Seam preview camera");var camera=go.AddComponent<Camera>();camera.nearClipPlane=.05f;camera.farClipPlane=300;camera.fieldOfView=75;ArenaAtmosphere.Camera(camera);
                try
                {
                    for(int i=0;i<3;i++)
                    {
                        Render(camera,new Vector3(7+i*.12f,6.05f,5.2f+i*.18f),new Vector3(7,4.4f,6.25f),"stair-"+i);
                        Render(camera,new Vector3(-7+i*.16f,4.25f,-21.1f+i*.14f),new Vector3(-7,2.8f,-19),"wall-"+i);
                    }
                    results.Add("PASS: Six actual URP views rendered across stair and wall edges");
                }
                finally{UnityEngine.Object.DestroyImmediate(go);}
                results.Add("RESULT: PASS");File.WriteAllLines(".codex-checks/surface-seams.txt",results);Debug.Log(string.Join("\n",results));
            }
            catch(Exception e){results.Add("FAIL: "+e);results.Add("RESULT: FAIL");Directory.CreateDirectory(".codex-checks");File.WriteAllLines(".codex-checks/surface-seams.txt",results);throw;}
        }
        static void Require(bool ok,string label,List<string> results){if(!ok)throw new InvalidOperationException(label);results.Add("PASS: "+label);}
        static void Render(Camera c,Vector3 at,Vector3 target,string name)
        {
            bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;c.transform.position=at;c.transform.LookAt(target);
            var rt=new RenderTexture(1280,800,24);var texture=new Texture2D(1280,800,TextureFormat.RGB24,false);var old=RenderTexture.active;
            try{RenderPipeline.SubmitRenderRequest(c,new RenderPipeline.StandardRequest{destination=rt});RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,1280,800),0,0);texture.Apply();File.WriteAllBytes(".codex-checks/surface-seams/"+name+".png",texture.EncodeToPNG());}
            finally{RenderTexture.active=old;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(texture);ShaderUtil.allowAsyncCompilation=async;}
        }
    }
}
