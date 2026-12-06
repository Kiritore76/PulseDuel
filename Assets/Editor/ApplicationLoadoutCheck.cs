using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace PulseDuel.Editor
{
    [InitializeOnLoad]
    public static class ApplicationLoadoutCheck
    {
        const string Pending="PulseDuel.AppLoadout";
        static readonly List<string> results=new List<string>();static RoundManager game;static Rifle gun;static PlayerLoadout loadout;
        static int phase,kind,ammo,reserve;static float until,savedProgress;static double deadline,pauseUntil;
        static Keyboard keyboard,originalKeyboard;
        static Mouse mouse,originalMouse;
        static InputSettings.BackgroundBehavior inputBackground;
        static InputSettings.EditorInputBehaviorInPlayMode editorInput;
        static bool configuredInput,previousBackground;
        static ApplicationLoadoutCheck()
        {
            EditorApplication.playModeStateChanged+=s=>
            {if(s==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending,false)){results.Clear();phase=0;kind=0;deadline=EditorApplication.timeSinceStartup+80;EditorApplication.update+=Tick;}if(s==PlayModeStateChange.ExitingPlayMode)EditorApplication.update-=Tick;};
        }
        [MenuItem("Pulse Duel/Run App Menu Loadout and Balance Check")]
        public static void Run(){if(EditorApplication.isPlaying)return;ShaderUtil.allowAsyncCompilation=false;PulseDuelSceneTool.CreateOrOpen();SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;}
        static void Check(bool value,string label){if(!value)throw new InvalidOperationException(label);results.Add("PASS: "+label);}
        static void Select()
        {
            game.ShowWeaponSelection();game.SelectWeapon((WeaponKind)kind);game.Player.CanControl=false;game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled=false;
            gun=game.Weapon;loadout=game.Player.GetComponent<PlayerLoadout>();until=Time.time+.2f;
        }
        static void Tick()
        {
            try
            {
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Application check phase "+phase);
                if(phase==0)
                {
                    game=UnityEngine.Object.FindAnyObjectByType<RoundManager>();if(game==null || game.PlayerHealth==null || game.GetComponent<ApplicationMenu>()==null)return;
                    Check(game.SetupError==null,"Round and navigation initialize");
                    var menu=game.GetComponent<ApplicationMenu>();menu.HandleEscape();Check(menu.Visible,"Escape opens application menu from selection");menu.RequestQuit();Check(menu.QuitConfirmationVisible,"Quit requires an in-game confirmation");menu.HandleEscape();Check(!menu.QuitConfirmationVisible && menu.Visible,"Escape cancels quit without starting combat");menu.Resume();
                    bool display=ApplicationDisplay.IsFullscreen;ApplicationDisplay.Toggle();Check(ApplicationDisplay.IsFullscreen!=display,"Fullscreen toggle changes requested display mode");ApplicationDisplay.Set(display);
                    var tower=game.GetComponent<ArenaBuilder>().Environment.Find("Central Relay");bool clear=true;
                    foreach(var c in tower.GetComponentsInChildren<Collider>())if(c.name=="Interior equipment cover" && c.enabled)clear=false;
                    Check(clear,"Red equipment blockers beside interior stairs no longer collide or render");
                    float rifleTtk=(Mathf.Ceil(200/WeaponCatalog.Get(WeaponKind.Rifle).Damage)-1)/WeaponCatalog.Get(WeaponKind.Rifle).Rate;
                    Check(rifleTtk>1.8f,"Full armor rifle body-shot TTK exceeds 1.8 seconds");
                    Select();phase=1;
                }
                else if(phase==1)
                {
                    if(Time.time<until)return;
                    Check(gun.Ammo==gun.Definition.Magazine && gun.Ammo<new[]{5,12,30,35}[kind],"Reduced initial magazine for "+(WeaponKind)kind);
                    Check(gun.EffectiveRecoil>new[]{1f,.6f,.5f,.3f}[kind],"Increased standing recoil for "+(WeaponKind)kind);
                    var gunRig=gun.Model.GetComponent<EquipmentModel>();
                    var elbowInView=game.Player.View.transform.InverseTransformPoint(gun.Model.Find("Left sleeve elbow").position);
                    Check(elbowInView.x<-.3f && Vector3.Distance(gunRig.LeftForearm.TransformPoint(Vector3.up*.5f),gunRig.SupportHand.TransformPoint(new Vector3(0,-.066f,-.018f)))<.005f,"Gun left arm enters from the side and stays connected to cuff");
                    Capture("gun-grip-"+kind);
                    Check(gun.TryShoot(),"Primary weapon shoots before switching");ammo=gun.Ammo;reserve=gun.Reserve;
                    Check(loadout.TryToggle() && !loadout.TryToggle() && !gun.CanFire,"Switch starts once and blocks firing during holster");
                    game.TogglePause();savedProgress=loadout.Progress;pauseUntil=EditorApplication.timeSinceStartup+.2;phase=2;
                }
                else if(phase==2)
                {
                    if(EditorApplication.timeSinceStartup<pauseUntil)return;
                    Check(Mathf.Approximately(savedProgress,loadout.Progress) && game.GetComponent<ApplicationMenu>().Visible,"Pause freezes draw progress and shows actionable menu");
                    game.TogglePause();game.Player.CanControl=false;game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled=false;until=Time.time+.35f;phase=3;
                }
                else if(phase==3)
                {
                    if(Time.time<until)return;
                    Check(loadout.IsSwitching && game.Weapon.Definition.IsMelee && !game.Weapon.TryShoot(),"Knife appears during unsheathing but cannot attack before draw completes");
                    Check(game.Weapon.Model.GetComponent<EquipmentModel>().DrawSheath.gameObject.activeSelf,"Knife draw includes a moving physical scabbard");
                    var dagger=game.Weapon.Model.GetComponent<EquipmentModel>();loadout.Pose(game.Weapon,out var drawOffset,out _);
                    Check(dagger.CompactMelee && dagger.transform.Find("Dagger grip assembly/Compact dagger blade").GetComponent<MeshFilter>().sharedMesh.bounds.size.z<.22f,"Gun sidearm has a compact dagger blade instead of a katana");
                    Check(drawOffset.x<-.1f && drawOffset.y<0,"Dagger draw approaches the ready pose through the lower-left arc");
                    Capture("draw-"+kind);until=Time.time+.25f;phase=4;
                }
                else if(phase==4)
                {
                    if(Time.time<until)return;
                    Check(!loadout.IsSwitching && game.Weapon.Definition.IsMelee && game.Player.EquipmentSpeed>gun.Definition.MoveMultiplier,"Equipped knife moves faster than the selected gun");
                    Check(!game.Weapon.Model.GetComponent<EquipmentModel>().DrawSheath.gameObject.activeSelf,"Scabbard leaves the view when blade is ready");
                    Check(game.Player.View.transform.InverseTransformPoint(game.Weapon.Model.GetComponent<EquipmentModel>().SupportHand.position).x<-.2f,"Dagger offhand stays in the left guard position");
                    Capture("dagger-ready-"+kind);
                    int active=0;foreach(var w in game.Player.GetComponents<Rifle>())if(w.Model.gameObject.activeInHierarchy)active++;
                    Check(active==1 && game.Player.GetComponents<Rifle>().Length==2,"Exactly one of two cached weapon models is active");
                    Check(loadout.TryToggle(),"Knife can be sheathed to restore primary");until=Time.time+.6f;phase=5;
                }
                else if(phase==5)
                {
                    if(Time.time<until)return;
                    Check(game.Weapon==gun && gun.Ammo==ammo && gun.Reserve==reserve,"Returning to primary preserves magazine and reserve ammunition");
                    Check(gun.TryReload() && loadout.TryToggle(),"Switching away can cancel an active reload");until=Time.time+.6f;phase=6;
                }
                else if(phase==6)
                {
                    if(Time.time<until)return;
                    Check(!gun.IsReloading && gun.Ammo==ammo && gun.Reserve==reserve,"Holstering does not finish a canceled reload or grant ammunition");
                    if(++kind<4){Select();phase=1;return;}
                    var model=game.Weapon.Model.GetComponent<EquipmentModel>();
                    Check(model.RightUpperArm!=null && model.LeftUpperArm!=null && model.RightForearm.GetComponent<MeshFilter>().sharedMesh.vertexCount>=128,"Hand model has smooth contoured sleeves and articulated upper arms");
                    var wrist=model.transform.InverseTransformPoint(model.FiringHand.TransformPoint(new Vector3(0,-.066f,-.018f)));
                    Check(Vector3.Distance(model.transform.TransformPoint(wrist),model.RightForearm.TransformPoint(Vector3.up*.5f))<.005f,"Rounded forearm ends precisely at the hand cuff");
                    Check(Vector3.Distance(model.RightUpperArm.TransformPoint(Vector3.down*.5f),game.Player.View.transform.TransformPoint(new Vector3(.24f,-.25f,.02f)))<.005f,"Upper arm shoulder stays anchored in camera/body space");
                    game.GetComponent<ApplicationMenu>().HandleEscape();Check(game.State==GameState.Paused && !game.Weapon.CanFire,"Application pause menu stops combat");Capture("pause-menu");
                    game.GetComponent<ApplicationMenu>().RequestQuit();Capture("quit-confirm");game.GetComponent<ApplicationMenu>().HandleEscape();game.GetComponent<ApplicationMenu>().Resume();
                    game.StartRound();Check(!game.Player.GetComponent<PlayerLoadout>().IsSwitching && !game.Weapon.Definition.IsMelee,"Round restart clears draw state and restores selected primary");
                    game.ShowWeaponSelection();game.SelectWeapon(WeaponKind.Knife);Check(!game.Player.GetComponent<PlayerLoadout>().TryToggle() && game.Player.GetComponents<Rifle>().Length==1,"Knife-only duel has no duplicate weapon or phantom gun");
                    Check(!game.Weapon.Model.GetComponent<EquipmentModel>().CompactMelee && game.Weapon.Model.Find("Katana grip assembly")!=null,"Dedicated knife duel retains its full-length weapon");
                    game.ShowWeaponSelection();game.SelectWeapon(WeaponKind.Rifle);game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled=false;
                    originalKeyboard=Keyboard.current;keyboard=InputSystem.AddDevice<Keyboard>("Loadout Input Test");keyboard.MakeCurrent();until=Time.time+.35f;phase=7;
                    originalMouse=Mouse.current;mouse=InputSystem.AddDevice<Mouse>("Loadout Scroll Test");mouse.MakeCurrent();
                    inputBackground=InputSystem.settings.backgroundBehavior;editorInput=InputSystem.settings.editorInputBehaviorInPlayMode;previousBackground=Application.runInBackground;configuredInput=true;
                    InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;Application.runInBackground=true;
                }
                else if(phase==7)
                {
                    if(Time.time<until)return;InputSystem.QueueStateEvent(mouse,new MouseState{scroll=new Vector2(0,120)});until=Time.time+.1f;phase=8;
                }
                else if(phase==8)
                {
                    if(Time.time<until)return;
                    Check(game.Player.GetComponent<PlayerLoadout>().IsSwitching,"Actual Input System mouse wheel starts the knife switch during combat");
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));pauseUntil=EditorApplication.timeSinceStartup+.15;phase=9;
                }
                else if(phase==9)
                {
                    if(EditorApplication.timeSinceStartup<pauseUntil)return;
                    Check(game.State==GameState.Paused && game.GetComponent<ApplicationMenu>().Visible,"Actual Input System Escape opens the application pause/exit menu");
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());Finish(null);
                }
            }
            catch(Exception e){Finish(e);}
        }
        static void Capture(string name)
        {
            Directory.CreateDirectory(".codex-checks/app-loadout");var c=game.Player.View;var rt=new RenderTexture(1280,800,24);var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            c.targetTexture=rt;RenderPipeline.SubmitRenderRequest(c,new RenderPipeline.StandardRequest{destination=rt});RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,800),0,0);tex.Apply();File.WriteAllBytes(".codex-checks/app-loadout/"+name+".png",tex.EncodeToPNG());c.targetTexture=null;RenderTexture.active=previous;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);
        }
        static void Finish(Exception e)
        {EditorApplication.update-=Tick;SessionState.SetBool(Pending,false);if(configuredInput){InputSystem.settings.backgroundBehavior=inputBackground;InputSystem.settings.editorInputBehaviorInPlayMode=editorInput;Application.runInBackground=previousBackground;configuredInput=false;}if(keyboard!=null){InputSystem.RemoveDevice(keyboard);keyboard=null;}if(originalKeyboard!=null && originalKeyboard.added)originalKeyboard.MakeCurrent();if(mouse!=null){InputSystem.RemoveDevice(mouse);mouse=null;}if(originalMouse!=null && originalMouse.added)originalMouse.MakeCurrent();if(e!=null)results.Add("FAIL: "+e);results.Add("RESULT: "+(e==null?"PASS":"FAIL"));Directory.CreateDirectory(".codex-checks");File.WriteAllLines(".codex-checks/app-loadout.txt",results);if(e!=null)Debug.LogException(e);else Debug.Log(string.Join("\n",results));if(Application.isBatchMode)EditorApplication.Exit(e==null?0:1);else EditorApplication.isPlaying=false;}
    }
}

