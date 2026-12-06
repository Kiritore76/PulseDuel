using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace PulseDuel.Editor
{
    // 仅供隔离项目的命令行验收；完成后会退出此测试编辑器。
    [InitializeOnLoad]
    public static class MagazineReloadCheck
    {
        static int kind,phase,sample;static double until;static EquipmentModel rig;static string report="";
        static readonly float[] samples={.15f,.35f,.7f,.9f};
        static MagazineReloadCheck(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("MagazineReloadCheck",false)){phase=0;kind=0;until=EditorApplication.timeSinceStartup+4;EditorApplication.update+=Tick;}};}
        public static void Run(){ShaderUtil.allowAsyncCompilation=false;EditorSceneManager.OpenScene("Assets/Scenes/PulseDuel_Riftworks.unity");SessionState.SetBool("MagazineReloadCheck",true);EditorApplication.isPlaying=true;}
        static void Verify(bool condition,string message){if(!condition)throw new Exception(message);}
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<until)return;
            try
            {
                Directory.CreateDirectory(".codex-checks/magazine-reload");var game=UnityEngine.Object.FindAnyObjectByType<RoundManager>();Verify(game!=null && game.SetupError==null,"Setup");
                if(phase==0)
                {
                    game.ShowWeaponSelection();game.SelectWeapon((WeaponKind)kind);game.Player.CanControl=false;game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled=false;
                    rig=null;foreach(var model in game.Player.GetComponentsInChildren<EquipmentModel>())if(model.FirstPerson)rig=model;
                    Verify(rig!=null,"View model missing");phase=1;until=EditorApplication.timeSinceStartup+.5;return;
                }
                if(phase==1){Verify(game.Weapon.TryShoot() && game.Weapon.TryReload(),"Cannot begin reload");sample=0;phase=2;return;}
                float p=game.Weapon.ReloadProgress;
                if(phase==2)
                {
                    if(!game.Weapon.IsReloading)throw new Exception("Missed reload sample");
                    if(p<samples[sample])return;
                    if(sample==0)
                    {
                        Verify(rig.Magazine.localPosition.y<rig.MagazineRest.y-.03f,"Magazine not extracted");
                        if(kind==(int)WeaponKind.Pistol)Verify(Mathf.Abs(rig.Magazine.localPosition.x-rig.MagazineRest.x)<.001f && Quaternion.Angle(rig.Magazine.localRotation,Quaternion.identity)<.1f,"Pistol extraction must follow grip slot");
                    }
                    if(sample==1)Verify(!rig.Magazine.gameObject.activeSelf,"Discard phase magazine still visible");
                    if(sample==3)Verify(rig.Magazine.gameObject.activeSelf,"Inserted magazine missing");
                    Shot(game.Player.View,((WeaponKind)kind)+"-"+sample);
                    report+=((WeaponKind)kind)+" sample "+sample+" progress="+p+" position="+rig.Magazine.localPosition+"\n";
                    if(++sample>=samples.Length)phase=3;return;
                }
                if(game.Weapon.IsReloading)return;
                Verify(game.Weapon.Ammo==game.Weapon.Definition.Magazine,"Magazine refill");Verify(Vector3.Distance(rig.Magazine.localPosition,rig.MagazineRest)<.002f,"Magazine did not return to socket");
                if(++kind<4){phase=0;until=EditorApplication.timeSinceStartup+.2;return;}
                File.WriteAllText(".codex-checks/magazine-reload/result.txt","PASS: four gun reloads, four phase captures each, extraction direction, discard visibility, insertion, ammo and final pose.\n"+report);End(0);
            }
            catch(Exception e){File.WriteAllText(".codex-checks/magazine-reload/result.txt",report+e);Debug.LogException(e);End(1);}
        }
        static void End(int code){EditorApplication.update-=Tick;SessionState.SetBool("MagazineReloadCheck",false);EditorApplication.Exit(code);}
        static void Shot(Camera camera,string name)
        {
            var target=new RenderTexture(1280,800,24,RenderTextureFormat.ARGBHalf);var texture=new Texture2D(1280,800,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            camera.targetTexture=target;camera.Render();RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,1280,800),0,0);texture.Apply();File.WriteAllBytes(".codex-checks/magazine-reload/"+name+".png",texture.EncodeToPNG());
            camera.targetTexture=null;RenderTexture.active=previous;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(texture);
        }
    }
}
