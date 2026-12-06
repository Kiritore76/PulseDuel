using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;

namespace PulseDuel.Editor
{
    [InitializeOnLoad]
    public static class StreamlineCheck
    {
        static int phase;static double until;static Vector3 droppedPosition;static Camera camera;static Transform exhibit;static int kind;
        static StreamlineCheck(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("StreamlineCheck",false)){phase=0;until=EditorApplication.timeSinceStartup+5;EditorApplication.update+=Tick;}};}
        public static void Run(){ShaderUtil.allowAsyncCompilation=false;EditorSceneManager.OpenScene("Assets/Scenes/PulseDuel_Riftworks.unity");SessionState.SetBool("StreamlineCheck",true);EditorApplication.isPlaying=true;}
        static void Verify(bool b,string message){if(!b)throw new Exception(message);}
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<until)return;
            try
            {
                Directory.CreateDirectory(".codex-checks/streamline");var game=UnityEngine.Object.FindAnyObjectByType<RoundManager>();Verify(game!=null && game.SetupError==null,"Setup");
                if(phase==0){game.SelectWeapon(WeaponKind.Rifle);game.Player.CanControl=false;game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled=false;until=EditorApplication.timeSinceStartup+.3;phase++;return;}
                var rig=game.Player.View.GetComponentInChildren<EquipmentModel>();
                if(phase==1)
                {
                    Verify(GameObject.Find("Front sight")==null,"Floating front sight remained");Verify(rig.transform.Find("Upper receiver").GetComponent<MeshFilter>().sharedMesh.vertexCount>250,"Receiver is not swept");
                    Verify(game.Weapon.TryShoot() && game.Weapon.TryReload(),"Fire reload");phase++;until=EditorApplication.timeSinceStartup+.6;return;
                }
                if(phase==2)
                {
                    var dropped=UnityEngine.Object.FindAnyObjectByType<DroppedEnergyCell>();Verify(dropped!=null && !rig.Magazine.gameObject.activeSelf,"Old cell did not detach");
                    droppedPosition=dropped.transform.position;Shot(game.Player.View,"reload-discard");game.TogglePause();phase++;until=EditorApplication.timeSinceStartup+.3;return;
                }
                if(phase==3){Verify(UnityEngine.Object.FindAnyObjectByType<DroppedEnergyCell>().transform.position==droppedPosition,"Dropped cell moved while paused");game.TogglePause();game.Player.CanControl=false;phase++;until=EditorApplication.timeSinceStartup+.65;return;}
                if(phase==4){Verify(rig.Magazine.gameObject.activeSelf && game.Weapon.IsReloading,"New cell insertion");Shot(game.Player.View,"reload-insert");phase++;until=EditorApplication.timeSinceStartup+1.2;return;}
                if(phase==5)
                {
                    Verify(game.Weapon.Ammo==30 && game.Weapon.Reserve==89 && !game.Weapon.IsReloading,"Reload ammo conservation");
                    game.Weapon.TryShoot();Verify(GameObject.Find("Expanding plasma shock ring")!=null,"Muzzle FX missing");Shot(game.Player.View,"first-person");
                    camera=new GameObject("Streamline gallery camera").AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.025f,.04f,.065f);camera.fieldOfView=43;camera.farClipPlane=20;
                    var light=camera.gameObject.AddComponent<Light>();light.type=LightType.Point;light.intensity=4;light.range=5;kind=0;phase=6;
                }
                if(phase==6)
                {
                    if(exhibit!=null)UnityEngine.Object.Destroy(exhibit.parent.gameObject);var root=new GameObject("Weapon gallery").transform;root.SetParent(game.transform,false);root.position=Vector3.up*40;
                    var arena=game.GetComponent<ArenaBuilder>();exhibit=WeaponModels.Build(root,WeaponCatalog.Get((WeaponKind)kind),arena.MetalMaterial,arena.CyanMaterial,false,out _,out _);
                    camera.transform.position=exhibit.position+new Vector3(.95f,.3f,-.8f);camera.transform.LookAt(exhibit.position+Vector3.forward*.08f);
                    if(kind==0)Verify(Mathf.Abs(exhibit.Find("Compact optic assembly").localScale.x-.78f)<.01f,"Scope size");
                    phase=7;until=EditorApplication.timeSinceStartup+.3;return;
                }
                Shot(camera,((WeaponKind)kind).ToString());if(++kind<5){phase=6;until=EditorApplication.timeSinceStartup+.1;return;}
                game.StartRound();File.WriteAllText(".codex-checks/streamline/result.txt","PASS: setup, no floating front sight, swept receiver geometry, old magazine discard, paused drop freeze, new magazine insertion, ammo conservation, muzzle shock ring, compact scope, five model renders and restart. Manual feel and performance remain unverified.");End(0);
            }
            catch(Exception ex){Directory.CreateDirectory(".codex-checks/streamline");File.WriteAllText(".codex-checks/streamline/result.txt",ex.ToString());Debug.LogException(ex);End(1);}
        }
        static void End(int c){SessionState.SetBool("StreamlineCheck",false);EditorApplication.update-=Tick;EditorApplication.Exit(c);}
        static void Shot(Camera c,string name){var rt=new RenderTexture(1600,1000,24);var texture=new Texture2D(1600,1000,TextureFormat.RGB24,false);var previous=RenderTexture.active;c.targetTexture=rt;c.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,1600,1000),0,0);texture.Apply();File.WriteAllBytes(".codex-checks/streamline/"+name+".png",texture.EncodeToPNG());c.targetTexture=null;RenderTexture.active=previous;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(texture);}
    }
}
