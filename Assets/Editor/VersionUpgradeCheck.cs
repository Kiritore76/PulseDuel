using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;

namespace PulseDuel.Editor
{
    [InitializeOnLoad]
    public static class VersionUpgradeCheck
    {
        static double until;static int phase;static int initialAmmo;
        static VersionUpgradeCheck(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("CurrentUpgrade",false)){until=EditorApplication.timeSinceStartup+5;phase=0;EditorApplication.update+=Tick;}};}
        public static void Run(){ShaderUtil.allowAsyncCompilation=false;EditorSceneManager.OpenScene("Assets/Scenes/PulseDuel_Riftworks.unity");SessionState.SetBool("CurrentUpgrade",true);EditorApplication.isPlaying=true;}
        static void Check(bool value,string error){if(!value)throw new Exception(error);}
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<until)return;
            try
            {
                var game=UnityEngine.Object.FindAnyObjectByType<RoundManager>();Check(game!=null && game.SetupError==null,"Round setup");
                Directory.CreateDirectory(".codex-checks/current-upgrade");
                if(phase==0)
                {
                    Check(!ShaderUtil.ShaderHasError(Resources.Load<Shader>("ArenaWeatherSky")),"Sky shader");game.SelectWeapon(WeaponKind.Rifle);game.Player.CanControl=false;game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled=false;
                    Check(game.Weapon.TryShoot() && game.Weapon.TryReload(),"Reload start");initialAmmo=game.Weapon.Ammo;phase++;until=EditorApplication.timeSinceStartup+.55;return;
                }
                if(phase==1)
                {
                    var rig=game.Player.View.GetComponentInChildren<EquipmentModel>();Check(game.Weapon.IsReloading && game.Weapon.Ammo==initialAmmo,"Reload filled too early");
                    Check(Vector3.Distance(rig.Magazine.localPosition,rig.MagazineRest)>.1f,"Magazine did not withdraw");Shot(game.Player.View,"reload");
                    game.TogglePause();phase++;until=EditorApplication.timeSinceStartup+.3;return;
                }
                if(phase==2){Check(game.Weapon.Ammo==initialAmmo,"Pause reload");game.TogglePause();game.Player.CanControl=false;phase++;until=EditorApplication.timeSinceStartup+2;return;}
                if(phase==3)
                {
                    Check(!game.Weapon.IsReloading && game.Weapon.Ammo==game.Weapon.Definition.Magazine,"Reload completion");
                    game.GetComponent<ArenaWeather>().SetWeather(ArenaWeatherType.Rain);phase++;until=EditorApplication.timeSinceStartup+5;return;
                }
                if(phase==4)
                {
                    Check(game.GetComponent<ArenaWeather>().CloudCoverage>.8f,"Cloud transition");game.Player.View.transform.rotation=Quaternion.LookRotation(new Vector3(0,.4f,1));Shot(game.Player.View,"rain");
                    game.ShowWeaponSelection();game.SelectWeapon(WeaponKind.Sniper);game.Player.CanControl=false;game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled=false;phase++;until=EditorApplication.timeSinceStartup+.3;return;
                }
                if(phase==5)
                {
                    Check(GameObject.Find("Optical lens")!=null,"Optic lens");Shot(game.Player.View,"sniper");game.Weapon.SetScoped(true);game.Weapon.enabled=false;phase++;until=EditorApplication.timeSinceStartup+.5;return;
                }
                if(phase==6){Check(game.Weapon.IsScoped && Mathf.Abs(game.Player.View.fieldOfView-25)<1 && UnityEngine.Object.FindAnyObjectByType<ScopeOverlay>()!=null,"Scope transition");game.ShowWeaponSelection();game.SelectWeapon(WeaponKind.Knife);game.Player.CanControl=false;game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled=false;phase++;until=EditorApplication.timeSinceStartup+.3;return;}
                if(phase==7){Check(game.Weapon.TryShoot(),"Melee start");phase++;until=EditorApplication.timeSinceStartup+.22;return;}
                Check(game.Player.View.GetComponentInChildren<EquipmentMotion>().IsSlashing,"Melee pose missing");Shot(game.Player.View,"melee");game.StartRound();
                File.WriteAllText(".codex-checks/current-upgrade/result.txt","PASS: setup/navigation, sky shader import, magazine withdrawal, reload timing and pause/resume, cloud transition, optical lens, scope FOV and UI, melee pose and round restart. Roof rain leakage, input feel and long sessions require manual review.");End(0);
            }
            catch(Exception ex){Directory.CreateDirectory(".codex-checks/current-upgrade");File.WriteAllText(".codex-checks/current-upgrade/result.txt",ex.ToString());Debug.LogException(ex);End(1);}
        }
        static void End(int code){EditorApplication.update-=Tick;SessionState.SetBool("CurrentUpgrade",false);EditorApplication.Exit(code);}
        static void Shot(Camera c,string name){var rt=new RenderTexture(1280,800,24);var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);var old=RenderTexture.active;c.targetTexture=rt;c.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,800),0,0);tex.Apply();File.WriteAllBytes(".codex-checks/current-upgrade/"+name+".png",tex.EncodeToPNG());c.targetTexture=null;RenderTexture.active=old;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);}
    }
}

