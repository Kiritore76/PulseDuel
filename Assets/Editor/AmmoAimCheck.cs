using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PulseDuel.Editor
{
    [InitializeOnLoad]
    public static class AmmoAimCheck
    {
        const string Pending="PulseDuel.AmmoAim";static readonly List<string> results=new List<string>();
        static RoundManager game;static Rifle gun;static int phase,reserve;static float until;static double deadline,pauseUntil;static Vector2 frozen;
        static AmmoAimCheck(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending,false)){results.Clear();phase=0;deadline=EditorApplication.timeSinceStartup+35;EditorApplication.update+=Tick;}if(s==PlayModeStateChange.ExitingPlayMode)EditorApplication.update-=Tick;};}
        [MenuItem("Pulse Duel/Run Infinite Reserve and Recoil Aim Check")]
        public static void Run(){if(EditorApplication.isPlaying)return;PulseDuelSceneTool.CreateOrOpen();SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;}
        static void Check(bool value,string label){if(!value)throw new InvalidOperationException(label);results.Add("PASS: "+label);}
        static void Tick()
        {
            try
            {
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Ammo/Aim phase "+phase);
                if(phase==0)
                {
                    game=UnityEngine.Object.FindAnyObjectByType<RoundManager>();if(game==null || game.PlayerHealth==null)return;
                    Check(game.SetupError==null,"Round initializes");game.SelectWeapon(WeaponKind.Rifle);game.Player.CanControl=false;game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled=false;gun=game.Weapon;
                    Check(gun.InfiniteReserve && WeaponCatalog.InfiniteReserve,"Player and AI use the same infinite reserve setting");
                    reserve=gun.Reserve;var expected=game.Player.AimRay.direction;
                    Check(gun.TryShoot() && gun.Ammo==gun.Definition.Magazine-1,"Infinite reserve still consumes finite magazine ammunition");
                    Check(Vector3.Angle(expected,gun.LastShotDirection)<.02f,"Stationary shot follows the pre-shot aim ray");until=Time.time+.18f;phase=1;
                }
                else if(phase==1)
                {
                    if(Time.time<until)return;
                    var hud=game.GetComponent<GameHud>();var canvas=hud.GetComponentInChildren<Canvas>();
                    Check(hud.ReticleOffset.y>.5f && game.Player.AimViewport.y>.5f,"Recoil visibly raises the HUD reticle above screen centre");
                    var expectedOffset=Vector2.Scale(game.Player.AimViewport-new Vector2(.5f,.5f),canvas.GetComponent<RectTransform>().rect.size);
                    Check(Vector2.Distance(hud.ReticleOffset,expectedOffset)<.1f,"Reticle position is the projection of the actual aim direction");
                    Check(Vector3.Angle(game.Player.AimRay.direction,game.Player.View.transform.forward)>.05f,"Unscoped aim can move away from the camera centre");
                    var expected=game.Player.AimRay.direction;
                    Check(gun.TryShoot() && Vector3.Angle(expected,gun.LastShotDirection)<.02f,"Next shot follows the displaced reticle rather than a fixed centre ray");
                    Check(gun.TryReload() && !gun.TryShoot(),"Reload is still required and blocks firing");until=Time.time+gun.Definition.ReloadTime+.1f;phase=2;
                }
                else if(phase==2)
                {
                    if(Time.time<until)return;
                    Check(!gun.IsReloading && gun.Ammo==gun.Definition.Magazine && gun.Reserve==reserve,"Reload refills magazine without consuming reserve");
                    Check(game.GetComponent<GameHud>().ReticleOffset.magnitude<.1f,"Reticle settles back to centre after recoil recovers");
                    Check(gun.TryShoot() && gun.TryReload(),"Another magazine cycle can begin");until=Time.time+gun.Definition.ReloadTime+.1f;phase=3;
                }
                else if(phase==3)
                {
                    if(Time.time<until)return;
                    Check(gun.Ammo==gun.Definition.Magazine && gun.Reserve==reserve,"Repeated reload does not deplete reserve");
                    game.Player.AddRecoil(1,.1f);game.TogglePause();frozen=game.Player.AimViewport;pauseUntil=EditorApplication.timeSinceStartup+.2;phase=4;
                }
                else
                {
                    if(EditorApplication.timeSinceStartup<pauseUntil)return;
                    Check(Vector2.Distance(frozen,game.Player.AimViewport)<.00001f,"Pause freezes recoil aim drift");game.TogglePause();
                    game.ShowWeaponSelection();game.SelectWeapon(WeaponKind.Sniper);game.Player.CanControl=false;game.Weapon.SetScoped(true);game.Player.AddRecoil(1);
                    Check(Vector2.Distance(game.Player.AimViewport,new Vector2(.5f,.5f))<.0001f && Vector3.Angle(game.Player.AimRay.direction,game.Player.View.transform.forward)<.01f,"Scoped aim remains centred on the optic while camera carries recoil");
                    game.StartRound();Check(game.Player.RecoilOffset==Vector2.zero && game.GetComponent<GameHud>().ReticleOffset==Vector2.zero,"New round clears recoil aim state");Finish(null);
                }
            }
            catch(Exception e){Finish(e);}
        }
        static void Finish(Exception e)
        {EditorApplication.update-=Tick;SessionState.SetBool(Pending,false);if(e!=null)results.Add("FAIL: "+e);results.Add("RESULT: "+(e==null?"PASS":"FAIL"));Directory.CreateDirectory(".codex-checks");File.WriteAllLines(".codex-checks/ammo-aim.txt",results);if(e!=null)Debug.LogException(e);else Debug.Log(string.Join("\n",results));if(Application.isBatchMode)EditorApplication.Exit(e==null?0:1);else EditorApplication.isPlaying=false;}
    }
}
