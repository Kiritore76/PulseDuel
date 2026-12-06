using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;

namespace PulseDuel.Editor
{
    [InitializeOnLoad]
    public static class EnergyWeaponCheck
    {
        static double until;static int phase,kind;static Transform exhibit;static Camera camera;static float energyTime;
        static EnergyWeaponCheck(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("EnergyCheck",false)){until=EditorApplication.timeSinceStartup+5;phase=0;kind=0;EditorApplication.update+=Tick;}};}
        public static void Run(){ShaderUtil.allowAsyncCompilation=false;EditorSceneManager.OpenScene("Assets/Scenes/PulseDuel_Riftworks.unity");SessionState.SetBool("EnergyCheck",true);EditorApplication.isPlaying=true;}
        static void Verify(bool b,string message){if(!b)throw new Exception(message);}
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<until)return;
            try
            {
                Directory.CreateDirectory(".codex-checks/energy-weapons");var game=UnityEngine.Object.FindAnyObjectByType<RoundManager>();Verify(game!=null && game.SetupError==null,"Setup");
                if(phase==0)
                {
                    var shader=Resources.Load<Shader>("WeaponEnergyFlow");Verify(shader!=null && !ShaderUtil.ShaderHasError(shader),"Energy shader failed");
                    game.SelectWeapon(WeaponKind.Rifle);game.Player.CanControl=false;game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled=false;
                    var rig=game.Player.View.GetComponentInChildren<EquipmentModel>();Verify(rig.DetailPartCount>100 && rig.transform.Find("Muzzle outer locking collar")!=null && rig.Magazine.Find("Energy cell reactor")!=null,"Insufficient details");
                    var core=rig.Magazine.Find("Energy cell reactor").GetComponent<Renderer>().sharedMaterial;
                    energyTime=core.GetFloat("_EnergyTime");phase=1;until=EditorApplication.timeSinceStartup+.4;return;
                }
                if(phase==1)
                {
                    var rig=game.Player.View.GetComponentInChildren<EquipmentModel>();var core=rig.Magazine.Find("Energy cell reactor").GetComponent<Renderer>().sharedMaterial;
                    Verify(core.GetFloat("_EnergyTime")>energyTime,"Flow did not advance");Verify(game.Weapon.TryShoot(),"Energy fire");Verify(game.Weapon.TryReload(),"Energy reload");
                    game.TogglePause();energyTime=core.GetFloat("_EnergyTime");phase=2;until=EditorApplication.timeSinceStartup+.3;return;
                }
                if(phase==2)
                {
                    var rig=game.Player.View.GetComponentInChildren<EquipmentModel>();Verify(rig.Magazine.Find("Energy cell reactor").GetComponent<Renderer>().sharedMaterial.GetFloat("_EnergyTime")==energyTime,"Flow advanced while paused");
                    game.TogglePause();game.Player.CanControl=false;Shot(game.Player.View,"FirstPerson");camera=new GameObject("Weapon inspection camera").AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.025f,.04f,.065f);camera.fieldOfView=43;camera.farClipPlane=20;
                    var light=camera.gameObject.AddComponent<Light>();light.type=LightType.Point;light.intensity=4;light.range=5;phase=3;
                }
                if(phase==3)
                {
                    if(exhibit!=null)UnityEngine.Object.Destroy(exhibit.parent.gameObject);
                    var root=new GameObject("Inspection exhibit").transform;root.SetParent(game.transform,false);root.position=new Vector3(0,40,0);
                    var arena=game.GetComponent<ArenaBuilder>();exhibit=WeaponModels.Build(root,WeaponCatalog.Get((WeaponKind)kind),arena.MetalMaterial,arena.CyanMaterial,false,out _,out _);
                    camera.transform.position=exhibit.position+new Vector3(.95f,.3f,-.8f);camera.transform.LookAt(exhibit.position+Vector3.forward*.08f);
                    phase=4;until=EditorApplication.timeSinceStartup+.4;return;
                }
                Shot(camera,((WeaponKind)kind).ToString());
                if(++kind<5){phase=3;until=EditorApplication.timeSinceStartup+.1;return;}
                game.StartRound();File.WriteAllText(".codex-checks/energy-weapons/result.txt","PASS: energy shader, muzzle opening and energy core structures, more than 100 rifle detail parts, flowing energy, firing and reload, pause freeze, five weapon model renders, round restart. Manual viewing and performance review still required.");End(0);
            }
            catch(Exception ex){Directory.CreateDirectory(".codex-checks/energy-weapons");File.WriteAllText(".codex-checks/energy-weapons/result.txt",ex.ToString());Debug.LogException(ex);End(1);}
        }
        static void End(int code){EditorApplication.update-=Tick;SessionState.SetBool("EnergyCheck",false);EditorApplication.Exit(code);}
        static void Shot(Camera c,string name){var target=new RenderTexture(1600,1000,24);var texture=new Texture2D(1600,1000,TextureFormat.RGB24,false);var active=RenderTexture.active;c.targetTexture=target;c.Render();RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,1600,1000),0,0);texture.Apply();File.WriteAllBytes(".codex-checks/energy-weapons/"+name+".png",texture.EncodeToPNG());c.targetTexture=null;RenderTexture.active=active;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(texture);}
    }
}



