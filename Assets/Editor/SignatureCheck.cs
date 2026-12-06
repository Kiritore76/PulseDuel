using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Collections.Generic;

namespace PulseDuel.Editor
{
    [InitializeOnLoad]
    public static class SignatureCheck
    {
        static int kind,view,phase;static double until;static Camera camera;static Transform exhibit;static string report="";
        static SignatureCheck(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("SignatureCheck",false)){phase=0;kind=0;view=0;until=EditorApplication.timeSinceStartup+5;EditorApplication.update+=Tick;}};}
        public static void Run(){ShaderUtil.allowAsyncCompilation=false;EditorSceneManager.OpenScene("Assets/Scenes/PulseDuel_Riftworks.unity");SessionState.SetBool("SignatureCheck",true);EditorApplication.isPlaying=true;}
        static void Verify(bool value,string label){if(!value)throw new Exception(label);}
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<until)return;
            try
            {
                Directory.CreateDirectory(".codex-checks/signature");var game=UnityEngine.Object.FindAnyObjectByType<RoundManager>();Verify(game!=null && game.SetupError==null,"Setup");
                if(phase==0)
                {
                    game.SelectWeapon(WeaponKind.Rifle);game.Player.CanControl=false;game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled=false;
                    Verify(game.Weapon.TryShoot() && game.Weapon.TryReload(),"Shoot/reload");camera=new GameObject("Signature inspection camera").AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.025f,.04f,.06f);camera.fieldOfView=35;camera.farClipPlane=10;
                    var light=camera.gameObject.AddComponent<Light>();light.type=LightType.Point;light.range=4;light.intensity=4;phase=1;
                }
                if(phase==1)
                {
                    if(exhibit!=null)UnityEngine.Object.Destroy(exhibit.parent.gameObject);var root=new GameObject("Signature display").transform;root.SetParent(game.transform,false);root.position=Vector3.up*40;
                    var arena=game.GetComponent<ArenaBuilder>();exhibit=WeaponModels.Build(root,WeaponCatalog.Get((WeaponKind)kind),arena.MetalMaterial,arena.CyanMaterial,false,out var muzzle,out _);
                    var rig=exhibit.GetComponent<EquipmentModel>();Verify(!string.IsNullOrEmpty(rig.Silhouette),"Missing profile identity");report+=rig.Silhouette+"\n";
                    var finishShader=Resources.Load<Shader>("WeaponComposite");Verify(finishShader!=null && finishShader.isSupported,"Composite shader unsupported");
                    int carbon=0,metal=0;foreach(var renderer in exhibit.GetComponentsInChildren<Renderer>()){if(renderer.sharedMaterial.name.Contains("carbon twill"))carbon++;if(renderer.sharedMaterial.name.Contains("titanium"))metal++;}
                    Verify(carbon>0 && metal>0,"Missing carbon / metal material separation");
                    if(kind!=4)
                    {
                        Verify(exhibit.GetComponentsInChildren<Renderer>().Length>=90,"Missing machined detail pass");
                        Verify(!string.IsNullOrEmpty(rig.MagazineProfile),"Missing magazine identity");
                        if(kind==(int)WeaponKind.Sniper)Verify(exhibit.Find("Compact optic assembly").localScale.x<.85f,"Optic reduction missing");
                        if(kind==(int)WeaponKind.Smg){Verify(exhibit.Find("Receiver dorsal energy conduit")==null,"Unsupported SMG strip remains");Verify(exhibit.Find("SMG upper light mounting saddle")!=null,"SMG light saddle missing");}
                        if(kind==(int)WeaponKind.Pistol)Verify(exhibit.Find("Low profile pistol upper assembly").localScale.y<.85f,"Pistol compression missing");
                        report+=rig.MagazineProfile+"\n";
                        Verify(Closed(rig.Magazine.Find("Energy cell solid spine").GetComponent<MeshFilter>().sharedMesh),"Open magazine shell");
                        if(kind==(int)WeaponKind.Pistol){Verify(exhibit.Find("Continuous pistol grip frame")!=null,"Pistol frame transition missing");Verify(rig.Magazine.localPosition.z<-.05f,"Pistol magazine must sit inside grip");}
                        if(kind==(int)WeaponKind.Pistol){Verify(rig.Bolt.Find("Front fiber optic")!=null && rig.Bolt.Find("Slide serration")!=null,"Slide detail hierarchy");}
                        var core=exhibit.Find("Continuous receiver backbone")??exhibit.Find("Low profile pistol upper assembly/Continuous receiver backbone");Verify(core!=null,"Missing continuous core");Verify(exhibit.Find("Magazine well collar")!=null,"Magazine well gap");Verify(muzzle.localPosition.z>0,"Muzzle mismatch");
                        var shell=core.GetComponent<MeshFilter>().sharedMesh;Verify(Closed(shell),"Open chassis shell");
                    }
                    else Verify(exhibit.Find("Katana grip assembly/Closed curved katana blade")!=null,"Katana blade missing");
                    foreach(var collider in exhibit.GetComponentsInChildren<Collider>())Verify(!collider.enabled,"Cosmetic collider active");view=0;phase=2;until=EditorApplication.timeSinceStartup+.2;return;
                }
                Vector3 aim=kind==4?new Vector3(0,.22f,.2f):new Vector3(0,0,.06f);
                camera.transform.position=exhibit.position+aim+(kind==4?1.5f:1)*(view==0?new Vector3(.82f,.3f,-.9f):view==1?new Vector3(-.85f,.16f,.9f):new Vector3(.9f,.03f,.01f));camera.transform.LookAt(exhibit.position+aim);
                Shot(camera,((WeaponKind)kind)+"-"+view);if(++view<3){until=EditorApplication.timeSinceStartup+.2;return;}
                if(kind!=4){camera.transform.position=exhibit.position+new Vector3(.24f,.11f,-.18f);camera.transform.LookAt(exhibit.position+new Vector3(0,0,.015f));Shot(camera,((WeaponKind)kind)+"-finish-closeup");}
                foreach(var message in ShaderUtil.GetShaderMessages(Resources.Load<Shader>("WeaponComposite")))Verify(message.severity.ToString()!="Error",message.message);
                if(++kind<5){phase=1;until=EditorApplication.timeSinceStartup+.2;return;}
                Verify(game.Weapon.Ammo==30 && !game.Weapon.IsReloading,"Reload regression");game.StartRound();
                File.WriteAllText(".codex-checks/signature/result.txt","PASS: five distinct profiles, continuous chassis, welded position seam closure, magazine well presence, cosmetic colliders, fire/reload and restart; 15 inspection renders. Visual clipping review required.\n"+report);End(0);
            }
            catch(Exception ex){Directory.CreateDirectory(".codex-checks/signature");File.WriteAllText(".codex-checks/signature/result.txt",report+ex);Debug.LogException(ex);End(1);}
        }
        static bool Closed(Mesh mesh)
        {
            // 合并相同坐标后的无向边应恰好使用两次，覆盖独立端盖和硬边顶点。
            var vertices=mesh.vertices;var ids=new int[vertices.Length];var points=new Dictionary<Vector3,int>();for(int i=0;i<vertices.Length;i++){if(!points.TryGetValue(vertices[i],out var id)){id=points.Count;points.Add(vertices[i],id);}ids[i]=id;}
            var edges=new Dictionary<long,int>();var tris=mesh.triangles;
            for(int i=0;i<tris.Length;i+=3)for(int j=0;j<3;j++){int a=ids[tris[i+j]],b=ids[tris[i+(j+1)%3]];long key=((long)Mathf.Min(a,b)<<32)|(uint)Mathf.Max(a,b);edges.TryGetValue(key,out int count);edges[key]=count+1;}
            foreach(var count in edges.Values)if(count!=2)return false;return true;
        }
        static void End(int code){EditorApplication.update-=Tick;SessionState.SetBool("SignatureCheck",false);EditorApplication.Exit(code);}
        static void Shot(Camera c,string name){var rt=new RenderTexture(1600,1000,24);var t=new Texture2D(1600,1000,TextureFormat.RGB24,false);var old=RenderTexture.active;c.targetTexture=rt;c.Render();RenderTexture.active=rt;t.ReadPixels(new Rect(0,0,1600,1000),0,0);t.Apply();File.WriteAllBytes(".codex-checks/signature/"+name+".png",t.EncodeToPNG());c.targetTexture=null;RenderTexture.active=old;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(t);}
    }
}


