using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;

namespace PulseDuel.Editor
{
    [InitializeOnLoad]
    public static class OneXAccuracyCheck
    {
        const string Pending="PulseDuel.OneXAccuracy";static readonly List<string> results=new List<string>();
        static RoundManager game;static int phase,kind;static float until,hipSpread,hipRecoil;static double deadline;
        static Mouse mouse,oldMouse;static Keyboard keyboard,oldKeyboard;static InputSettings.BackgroundBehavior background;static InputSettings.EditorInputBehaviorInPlayMode editorInput;static bool configured,runInBackground;
        static OneXAccuracyCheck(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending,false)){results.Clear();phase=0;kind=1;deadline=EditorApplication.timeSinceStartup+90;EditorApplication.update+=Tick;}if(s==PlayModeStateChange.ExitingPlayMode)EditorApplication.update-=Tick;};}
        [MenuItem("Pulse Duel/Run One X Optic Accuracy Check")]
        public static void Run(){if(EditorApplication.isPlaying)return;ShaderUtil.allowAsyncCompilation=false;PulseDuelSceneTool.CreateOrOpen();SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;}
        static void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);results.Add("PASS: "+label);}
        static void Select(WeaponKind weapon)
        {
            game.ShowWeaponSelection();game.SelectWeapon(weapon);game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled=false;
            game.Player.Teleport(new Vector3(-30,.04f,-29),Vector3.right);InputSystem.QueueStateEvent(mouse,new MouseState());InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));until=Time.time+.4f;
        }
        static void Tick()
        {
            try
            {
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("One X phase "+phase);
                if(phase==0)
                {
                    game=UnityEngine.Object.FindAnyObjectByType<RoundManager>();if(game==null || game.PlayerHealth==null)return;Check(game.SetupError==null,"Round initializes");
                    oldMouse=Mouse.current;oldKeyboard=Keyboard.current;mouse=InputSystem.AddDevice<Mouse>("One X test mouse");mouse.MakeCurrent();keyboard=InputSystem.AddDevice<Keyboard>("One X test keyboard");keyboard.MakeCurrent();
                    background=InputSystem.settings.backgroundBehavior;editorInput=InputSystem.settings.editorInputBehaviorInPlayMode;runInBackground=Application.runInBackground;configured=true;
                    InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;Application.runInBackground=true;
                    Select((WeaponKind)kind);phase=1;
                }
                else if(phase==1)
                {
                    if(Time.time<until)return;Check(!game.Weapon.IsScoped && game.Player.PlanarSpeed>1,"Hip movement works for "+(WeaponKind)kind);
                    hipSpread=game.Weapon.CurrentSpreadAngle;hipRecoil=game.Weapon.EffectiveRecoil;Check(hipSpread>0 && game.Weapon.TryShoot(),"Hip fire has movement spread for "+(WeaponKind)kind);
                    InputSystem.QueueStateEvent(mouse,new MouseState{buttons=2});until=Time.time+.3f;phase=2;
                }
                else if(phase==2)
                {
                    if(Time.time<until)return;var gun=game.Weapon;var rig=gun.Model.GetComponent<EquipmentModel>();
                    Check(gun.IsOneX && !gun.IsMagnified,"Actual right mouse input enables one X for "+(WeaponKind)kind+" / blocked="+gun.IsObstructed+" / cursor="+Cursor.lockState);
                    Check(Mathf.Abs(game.Player.View.fieldOfView-55)<.02f && gun.Model.gameObject.activeInHierarchy,"Reflex aim focuses view to 55 FOV and keeps gun visible");
                    Check(rig.OneXAnchor!=null && Vector2.Distance(game.Player.View.WorldToViewportPoint(rig.OneXAnchor.position),new Vector2(.5f,.5f))<.003f,"Physical optic window aligns with camera and reticle");
                    float eyeDistance=game.Player.View.transform.InverseTransformPoint(rig.OneXAnchor.position).z;
                    var left=game.Player.View.WorldToViewportPoint(rig.OneXAnchor.TransformPoint(new Vector3(-.025f,0,0)));
                    var right=game.Player.View.WorldToViewportPoint(rig.OneXAnchor.TransformPoint(new Vector3(.025f,0,0)));
                    Check(eyeDistance>.19f && eyeDistance<.24f && right.x-left.x>.13f,"Eye is close to optic and window occupies a useful part of screen");
                    string backupName=kind==1?"Rear sight wing":kind==2?"Folded rear sight bridge":"Rotary rear sight drum";
                    bool obstructing=false;foreach(var renderer in rig.GetComponentsInChildren<Renderer>(true))if(renderer.name==backupName && renderer.enabled)obstructing=true;
                    Check(!obstructing,"Backup iron sights do not block the focused optic window");
                    Transform receiver=null;foreach(var part in rig.GetComponentsInChildren<Transform>())if(part.name=="Continuous receiver backbone"){receiver=part;break;}
                    var hood=rig.OneXAnchor.Find("Reflex upper hood");
                    float bodyWidth=receiver.TransformVector(Vector3.right*receiver.GetComponent<MeshFilter>().sharedMesh.bounds.size.x).magnitude;
                    float opticWidth=hood.TransformVector(Vector3.right*hood.GetComponent<MeshFilter>().sharedMesh.bounds.size.x).magnitude;
                    Check(bodyWidth>opticWidth*1.8f,"Receiver is almost twice the compact optic width");
                    Check(MountTouchesReceiver(rig),"Direct mount plate touches real receiver mesh without air gap");
                    Check(gun.CurrentSpreadAngle<=hipSpread*.27f,"One X cuts actual movement spread by 75 percent");
                    Check(Mathf.Abs(gun.EffectiveRecoil-hipRecoil)<.01f,"Aiming leaves recoil strength unchanged");
                    float before=game.Player.RecoilOffset.y;Check(gun.TryShoot() && Mathf.Abs(game.Player.RecoilOffset.y-before-gun.EffectiveRecoil)<.01f && gun.LastShotSpreadAngle<=hipSpread*.27f,"Aimed shot uses reduced spread and full recoil");
                    var hud=game.GetComponent<GameHud>();Check(hud.transform.Find("HUD/One X Reticle")!=null || FindActive(hud.transform,"One X Reticle"),"Red dot HUD is active");
                    Capture("one-x-"+kind);CaptureSide(rig,"mount-side-"+kind);InputSystem.QueueStateEvent(mouse,new MouseState());InputSystem.QueueStateEvent(keyboard,new KeyboardState());until=Time.time+.25f;phase=3;
                }
                else if(phase==3)
                {
                    if(Time.time<until)return;Check(!game.Weapon.IsScoped,"Release right mouse exits one X");
                    if(++kind<=3){Select((WeaponKind)kind);phase=1;return;}Select(WeaponKind.Sniper);InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.QueueStateEvent(mouse,new MouseState{buttons=2});until=Time.time+.4f;phase=4;
                }
                else if(phase==4)
                {
                    if(Time.time<until)return;Check(game.Weapon.IsMagnified && !game.Weapon.IsOneX && game.Weapon.Model.GetComponent<EquipmentModel>().OneXAnchor==null,"Sniper retains original scope without one X attachment");
                    Check(Mathf.Abs(game.Player.View.fieldOfView-25)<.1f && !game.Weapon.Model.gameObject.activeInHierarchy && FindActive(game.GetComponent<GameHud>().transform,"Sniper Scope"),"Sniper retains magnification circular overlay and hidden gun");Capture("sniper-original");
                    var ai=game.EnemyHealth.GetComponent<EnemyAI>();var settings=new SerializedObject(ai);
                    Check(settings.FindProperty("headshotChance").floatValue<=.1f && settings.FindProperty("reactionTime").floatValue>=.28f,"Robot has lower headshot tendency and more reaction time");
                    Check(settings.FindProperty("aimSpread").floatValue>=.55f && ai.StrafeSpeed==3.2f && ai.GetComponent<CapsuleCollider>().radius==.36f,"Robot aim precision eases while movement and smaller body remain");
                    Select(WeaponKind.Knife);InputSystem.QueueStateEvent(keyboard,new KeyboardState());game.Weapon.SetScoped(true);Check(!game.Weapon.IsScoped && game.Weapon.Model.GetComponent<EquipmentModel>().OneXAnchor==null,"Knife cannot aim and has no optic");Finish(null);
                }
            }
            catch(Exception e){Finish(e);}
        }
        static bool FindActive(Transform parent,string name){foreach(var t in parent.GetComponentsInChildren<Transform>(true))if(t.name==name && t.gameObject.activeInHierarchy)return true;return false;}
        static bool MountTouchesReceiver(EquipmentModel rig)
        {
            Vector3 up=rig.transform.up;float roof=float.NegativeInfinity;
            foreach(var filter in rig.GetComponentsInChildren<MeshFilter>())
            {
                if(filter.name!="Continuous receiver backbone" && filter.name!="Faceted slide" && filter.name!="Tubular upper receiver" && filter.name!="Upper rail machined shoulder")continue;
                var probe=new GameObject("Temporary receiver mesh probe");
                try
                {
                    probe.layer=2;probe.transform.SetPositionAndRotation(filter.transform.position,filter.transform.rotation);probe.transform.localScale=filter.transform.lossyScale;
                    var collider=probe.AddComponent<MeshCollider>();collider.sharedMesh=filter.sharedMesh;Physics.SyncTransforms();
                    if(collider.Raycast(new Ray(rig.OneXAnchor.position+up*.2f,-up),out var hit,1))roof=Mathf.Max(roof,Vector3.Dot(hit.point,up));
                }
                finally{UnityEngine.Object.DestroyImmediate(probe);}
            }
            float bottom=float.PositiveInfinity,top=float.NegativeInfinity;var contact=rig.OneXMountContact;
            foreach(var vertex in contact.GetComponent<MeshFilter>().sharedMesh.vertices)
            {float h=Vector3.Dot(contact.TransformPoint(vertex),up);bottom=Mathf.Min(bottom,h);top=Mathf.Max(top,h);}
            return !float.IsNegativeInfinity(roof) && bottom<=roof+.001f && bottom>roof-.025f && top>=roof;
        }
        static void CaptureSide(EquipmentModel rig,string name)
        {
            var go=new GameObject("Optic mount side preview");var c=go.AddComponent<Camera>();
            c.transform.position=rig.transform.TransformPoint(new Vector3(.65f,.13f,.03f));c.transform.LookAt(rig.transform.TransformPoint(new Vector3(0,.015f,.03f)));
            c.fieldOfView=48;c.nearClipPlane=.01f;c.farClipPlane=3;c.cullingMask=1<<2;c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color(.05f,.065f,.08f);ArenaAtmosphere.Camera(c);
            try{CaptureCamera(c,name);}finally{UnityEngine.Object.DestroyImmediate(go);}
        }
        static void Capture(string name)
            =>CaptureCamera(game.Player.View,name);
        static void CaptureCamera(Camera c,string name)
        {
            Directory.CreateDirectory(".codex-checks/one-x");var rt=new RenderTexture(1280,800,24);var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            RenderPipeline.SubmitRenderRequest(c,new RenderPipeline.StandardRequest{destination=rt});RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,800),0,0);tex.Apply();File.WriteAllBytes(".codex-checks/one-x/"+name+".png",tex.EncodeToPNG());RenderTexture.active=previous;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);
        }
        static void Finish(Exception e)
        {
            EditorApplication.update-=Tick;SessionState.SetBool(Pending,false);if(configured){InputSystem.settings.backgroundBehavior=background;InputSystem.settings.editorInputBehaviorInPlayMode=editorInput;Application.runInBackground=runInBackground;configured=false;}
            if(mouse!=null)InputSystem.RemoveDevice(mouse);if(keyboard!=null)InputSystem.RemoveDevice(keyboard);if(oldMouse!=null && oldMouse.added)oldMouse.MakeCurrent();if(oldKeyboard!=null && oldKeyboard.added)oldKeyboard.MakeCurrent();
            if(e!=null)results.Add("FAIL: "+e);results.Add("RESULT: "+(e==null?"PASS":"FAIL"));Directory.CreateDirectory(".codex-checks");File.WriteAllLines(".codex-checks/one-x.txt",results);if(e!=null)Debug.LogException(e);else Debug.Log(string.Join("\n",results));if(Application.isBatchMode)EditorApplication.Exit(e==null?0:1);else EditorApplication.isPlaying=false;
        }
    }
}
