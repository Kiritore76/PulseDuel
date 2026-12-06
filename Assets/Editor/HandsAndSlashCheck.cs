using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace PulseDuel.Editor
{
    [InitializeOnLoad]
    public static class HandsAndSlashCheck
    {
        const string Pending="PulseDuel.HandsSlash";
        static readonly List<string> results=new List<string>();
        static RoundManager game;static EquipmentModel model;static EquipmentMotion motion;
        static int kind,phase,firstDirection;static float until,pausedProgress;static Vector3 pausedPose;static double deadline,pauseUntil;
        static HandsAndSlashCheck()
        {
            EditorApplication.playModeStateChanged+=s=>
            {
                if(s==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending,false))
                {results.Clear();phase=0;kind=0;deadline=EditorApplication.timeSinceStartup+85;EditorApplication.update+=Tick;}
                if(s==PlayModeStateChange.ExitingPlayMode)EditorApplication.update-=Tick;
            };
        }
        [MenuItem("Pulse Duel/Run Hands Heavy Sentinel and Horizontal Slash Check")]
        public static void Run()
        {if(EditorApplication.isPlaying)return;ShaderUtil.allowAsyncCompilation=false;PulseDuelSceneTool.CreateOrOpen();SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;}
        static void Check(bool value,string label){if(!value)throw new InvalidOperationException(label);results.Add("PASS: "+label);}
        static void Select()
        {
            game.ShowWeaponSelection();game.SelectWeapon((WeaponKind)kind);game.Player.CanControl=false;
            game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled=false;
            model=game.Player.GetComponentInChildren<EquipmentModel>();motion=model.GetComponent<EquipmentMotion>();
            game.Player.Teleport(new Vector3(-31,.04f,-27),Vector3.forward);
            game.EnemyHealth.GetComponent<NavMeshAgent>().Warp(new Vector3(-31,0,-23.5f));
            game.EnemyHealth.transform.rotation=Quaternion.Euler(0,180,0);until=Time.time+.2f;
        }
        static void Tick()
        {
            try
            {
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Hands/slash phase "+phase);
                if(phase==0)
                {
                    game=UnityEngine.Object.FindAnyObjectByType<RoundManager>();if(game==null || game.PlayerHealth==null)return;
                    Check(game.SetupError==null,"Playable round initializes with existing map and navigation");Select();phase=1;
                }
                else if(phase==1)
                {
                    if(Time.time<until)return;
                    Check(model.FiringHand!=null && model.SupportHand!=null,"Both modeled hands exist for "+(WeaponKind)kind);
                    Check(model.FiringHand.Find("Opposing thumb")!=null && model.FiringHand.Find("Finger curled tip 3")!=null,"Glove includes thumb and four curled fingers for "+(WeaponKind)kind);
                    Check(model.RightForearm!=null && model.LeftForearm!=null && model.RightForearm.localScale.y>.1f,"Connected tapered forearms exist for "+(WeaponKind)kind);
                    Capture(((WeaponKind)kind).ToString());
                    if(kind<4){kind++;Select();return;}
                    var sentinel=game.EnemyHealth.GetComponentInChildren<SentinelModel>();
                    var armor=sentinel.transform.Find("Upper breastplate").GetComponent<Renderer>().sharedMaterial;
                    Check(armor.color.r>.7f && armor.color.g>.7f && armor.name.Contains("white ceramic"),"Enemy uses white ceramic heavy armor with contrasting dark joints");
                    Check(sentinel.transform.Find("Narrow red optical slit")!=null && sentinel.transform.Find("Respirator jaw")!=null,"Enemy has narrow red optics and armored respirator");
                    float maxX=0,minX=0,maxY=0;
                    for(int i=0;i<=50;i++)
                    { EquipmentMotion.HorizontalSlash(i/50f,1,out var p,out var r);var tip=p+r*new Vector3(0,.5f,.75f);maxX=Mathf.Max(maxX,tip.x);minX=Mathf.Min(minX,tip.x);maxY=Mathf.Max(maxY,Mathf.Abs(tip.y-.5f)); }
                    Check(maxX-minX>.6f && maxY<.12f,"Blade trajectory travels horizontally with small vertical variation");
                    game.EnemyHealth.GetComponent<NavMeshAgent>().Warp(new Vector3(-31,0,-25.4f));
                    game.Player.View.transform.rotation=Quaternion.LookRotation(game.EnemyHealth.transform.position+Vector3.up-game.Player.View.transform.position);
                    Check(game.Weapon.TryShoot(),"First horizontal slash starts");firstDirection=motion.SlashDirection;until=Time.time+.08f;phase=2;
                }
                else if(phase==2)
                {
                    if(Time.time<until)return;
                    Check(game.EnemyHealth.TotalDurability==200,"Windup does not deal damage before the existing contact time");
                    pausedProgress=motion.SlashProgress;pausedPose=motion.transform.localPosition;game.TogglePause();pauseUntil=EditorApplication.timeSinceStartup+.25;phase=3;
                }
                else if(phase==3)
                {
                    if(EditorApplication.timeSinceStartup<pauseUntil)return;
                    Check(Mathf.Approximately(motion.SlashProgress,pausedProgress) && Vector3.Distance(pausedPose,motion.transform.localPosition)<.001f,"Pause freezes slash progress and hand pose");
                    game.TogglePause();game.Player.CanControl=false;game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled=false;until=Time.time+.17f;phase=4;
                }
                else if(phase==4)
                {
                    if(Time.time<until)return;
                    Check(game.EnemyHealth.TotalDurability==200-game.Weapon.Definition.Damage,"First horizontal slash deals one configured damage hit after windup");Capture("slash-first");until=Time.time+.4f;phase=5;
                }
                else if(phase==5)
                {
                    if(Time.time<until)return;
                    Check(!motion.IsSlashing && motion.transform.localRotation==Quaternion.identity,"Slash recovers to idle pose without accumulated rotation");
                    Check(game.Weapon.TryShoot() && motion.SlashDirection==-firstDirection,"Next slash alternates left and right");until=Time.time+.24f;phase=6;
                }
                else if(phase==6)
                {
                    if(Time.time<until)return;
                    Check(game.EnemyHealth.TotalDurability==200-game.Weapon.Definition.Damage*2,"Reverse slash also deals one hit without repeated damage");Capture("slash-reverse");
                    game.ShowWeaponSelection();game.SelectWeapon(WeaponKind.Rifle);game.Player.CanControl=false;game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled=false;
                    model=game.Player.GetComponentInChildren<EquipmentModel>();
                    Check(game.Weapon.TryShoot() && game.Weapon.TryReload(),"Modeled hands preserve rifle shooting and reload start");until=Time.time+.65f;phase=7;
                }
                else if(phase==7)
                {
                    if(Time.time<until)return;
                    Check(game.Weapon.IsReloading && Vector3.Distance(model.SupportHand.localPosition,model.HandRest)>.05f,"Support hand follows the magazine during reload");
                    var wrist=model.transform.InverseTransformPoint(model.SupportHand.TransformPoint(new Vector3(0,-.066f,-.018f)));
                    var armEnd=model.LeftForearm.TransformPoint(Vector3.up*.5f);
                    Check(Vector3.Distance(model.transform.TransformPoint(wrist),armEnd)<.005f,"Reloading forearm remains connected to moving wrist");Capture("reload-hands");until=Time.time+1.6f;phase=8;
                }
                else
                {
                    if(Time.time<until)return;
                    Check(!game.Weapon.IsReloading && game.Weapon.Ammo==game.Weapon.Definition.Magazine,"Reload completes with new hand model");
                    game.StartRound();Check(game.Player.GetComponentInChildren<EquipmentMotion>().SlashDirection==-1,"Round restart clears slash alternation state");Finish(null);
                }
            }
            catch(Exception e){Finish(e);}
        }
        static void Capture(string name)
        {
            Directory.CreateDirectory(".codex-checks/hands-slash");var c=game.Player.View;var rt=new RenderTexture(1280,800,24);var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            c.targetTexture=rt;RenderPipeline.SubmitRenderRequest(c,new RenderPipeline.StandardRequest{destination=rt});RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,800),0,0);tex.Apply();
            File.WriteAllBytes(".codex-checks/hands-slash/"+name+".png",tex.EncodeToPNG());c.targetTexture=null;RenderTexture.active=previous;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);
        }
        static void Finish(Exception e)
        {
            EditorApplication.update-=Tick;SessionState.SetBool(Pending,false);if(e!=null)results.Add("FAIL: "+e);results.Add("RESULT: "+(e==null?"PASS":"FAIL"));
            Directory.CreateDirectory(".codex-checks");File.WriteAllLines(".codex-checks/hands-slash.txt",results);
            if(e!=null)Debug.LogException(e);else Debug.Log(string.Join("\n",results));
            if(Application.isBatchMode)EditorApplication.Exit(e==null?0:1);else EditorApplication.isPlaying=false;
        }
    }
}
