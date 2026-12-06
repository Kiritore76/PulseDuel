using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using UnityEngine.Rendering;

namespace PulseDuel.Editor
{
    [InitializeOnLoad]
    public static class CargoClimbObstructionCheck
    {
        const string Pending="PulseDuel.CargoClimbCheck";
        static readonly List<string> results=new List<string>();
        static RoundManager game;static int phase,ammo;static float until,savedY;static double deadline,pauseUntil;
        static Vector3 enemyStart;static GameObject wall;static EnemyClimber enemyClimber;
        static CargoClimbObstructionCheck()
        {
            EditorApplication.playModeStateChanged+=s=>
            {
                if(s==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending,false)){results.Clear();phase=0;deadline=EditorApplication.timeSinceStartup+100;EditorApplication.update+=Tick;}
                if(s==PlayModeStateChange.ExitingPlayMode)EditorApplication.update-=Tick;
            };
        }
        [MenuItem("Pulse Duel/Run Cargo Direct Climb AI and Wall Gun Check")]
        public static void Run(){if(EditorApplication.isPlaying)return;ShaderUtil.allowAsyncCompilation=false;PulseDuelSceneTool.CreateOrOpen();SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;}
        static void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);results.Add("PASS: "+label);}
        static void StopAI(){game.Player.CanControl=false;game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled=false;}
        static float Length(NavMeshPath path){float d=0;for(int i=1;i<path.corners.Length;i++)d+=Vector3.Distance(path.corners[i-1],path.corners[i]);return d;}
        static void Tick()
        {
            try
            {
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Cargo check phase "+phase);
                if(phase==0)
                {
                    game=UnityEngine.Object.FindAnyObjectByType<RoundManager>();if(game==null || game.PlayerHealth==null)return;
                    Check(game.SetupError==null,"Round and navigation initialize");game.SelectWeapon(WeaponKind.Rifle);game.Player.CanControl=false;
                    var ai=game.EnemyHealth.GetComponent<EnemyAI>();Check(ai.HasDetectedTarget,"Robot tracks player immediately at round start");
                    enemyStart=ai.transform.position;until=Time.time+.65f;phase=1;
                }
                else if(phase==1)
                {
                    if(Time.time<until)return;var ai=game.EnemyHealth.GetComponent<EnemyAI>();
                    Check(ai.State==EnemyAI.EnemyState.Chase && Vector3.Distance(ai.transform.position,enemyStart)>.2f,"Robot actually chases without waiting for initial line of sight");StopAI();
                    var env=game.GetComponent<ArenaBuilder>().Environment;var root=env.Find(TacticalLayout.Revision);
                    int cargo=0,steps=0;Material brick=null;
                    foreach(var c in root.GetComponentsInChildren<Collider>())
                    {
                        if(c.name=="Container collision shell")cargo++;
                        if(c.name=="Mantle deck step" || c.name=="Wall end climbing step")steps++;
                        if(c.name=="Raised flank deck")brick=c.GetComponent<Renderer>().sharedMaterial;
                    }
                    Check(cargo==2 && steps==0,"Two detailed containers replace part of platforms without booster steps");
                    Check(brick!=null && brick.name.Contains("brick") && brick.GetTexture("_BaseMap")!=null && brick.GetTexture("_BumpMap")!=null && brick.IsKeywordEnabled("_NORMALMAP"),"Brick platform albedo and normal maps survive scene reload");
                    var normal=brick.GetTexture("_BumpMap") as Texture2D;Check(normal!=null && normal.width==256,"Brick mortar has generated normal detail");
                    var player=game.Player;player.Teleport(new Vector3(24,.04f,16.75f),Vector3.back);Physics.SyncTransforms();
                    var ledge=player.GetComponent<LedgeClimber>();Check(ledge.FindLanding(out var top) && top.y>2.4f && ledge.TryBegin(),"Player directly climbs full height container from ground");
                    Check(MantleGeometry.Seconds(2.4f)>MantleGeometry.Seconds(1.2f) && MantleGeometry.Seconds(1.2f)<.4f,"Tall climbs take slightly longer than quick low vaults");
                    until=Time.time+.8f;phase=2;
                }
                else if(phase==2)
                {
                    if(Time.time<until)return;
                    Check(!game.Player.IsClimbing && game.Player.transform.position.y>2.4f && PassagePlacementSolver.Safe(game.Player.transform.position,game.Player.GetComponent<CharacterController>()),"Player lands and stands safely on container roof");
                    game.Player.Teleport(new Vector3(17.25f,.04f,6),Vector3.right);Physics.SyncTransforms();
                    Check(game.Player.GetComponent<LedgeClimber>().TryBegin(),"Player directly climbs full height brick platform");until=Time.time+.8f;phase=3;
                }
                else if(phase==3)
                {
                    if(Time.time<until)return;Check(!game.Player.IsClimbing && game.Player.transform.position.y>2.4f,"Player stands on wide brick platform");
                    Capture("cargo-and-brick",new Vector3(34,10,24),new Vector3(23,1,9),false);
                    game.Player.Teleport(new Vector3(24,2.445f,13),Vector3.forward);
                    game.EnemyAbility.enabled=false;var ai=game.EnemyHealth.GetComponent<EnemyAI>();var agent=ai.GetComponent<NavMeshAgent>();
                    Check(agent.Warp(new Vector3(24,.04f,16.7f)),"AI approaches container directly from ground");agent.ResetPath();
                    var direct=new NavMeshPath();var detour=new NavMeshPath();var filter=new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=NavMesh.AllAreas};
                    int jump=NavMesh.GetAreaFromName("Jump");if(jump>=0)filter.SetAreaCost(jump,100);
                    bool directOk=NavMesh.CalculatePath(agent.transform.position,game.Player.transform.position,NavMesh.AllAreas,direct);
                    bool detourOk=NavMesh.CalculatePath(agent.transform.position,game.Player.transform.position,filter,detour);
                    Check(directOk && direct.status==NavMeshPathStatus.PathComplete && detourOk && detour.status==NavMeshPathStatus.PathComplete && Length(detour)>Length(direct)+3,
                        "Navigation compares short climb with longer ramp detour; links="+game.GetComponent<ArenaNavigation>().MantleLinkCount+", direct="+directOk+"/"+direct.status+"/"+Length(direct)+", detour="+detourOk+"/"+detour.status+"/"+Length(detour));
                    enemyClimber=ai.GetComponent<EnemyClimber>();ai.CombatEnabled=true;until=Time.time+4;phase=4;
                }
                else if(phase==4)
                {
                    if(!enemyClimber.IsClimbing && Time.time<until)return;
                    Check(enemyClimber.IsClimbing,"AI actually selects direct climb during pursuit");
                    float health=game.EnemyHealth.TotalDurability;game.EnemyHealth.TakeDamage(1);Check(game.EnemyHealth.TotalDurability<health,"Climbing AI can be damaged");
                    savedY=game.EnemyHealth.transform.position.y;ammo=game.EnemyHealth.GetComponent<EnemyAI>().Ammo;
                    Capture("robot-climbing",game.EnemyHealth.transform.position+new Vector3(4,2,3),game.EnemyHealth.transform.position+Vector3.up,false);
                    game.TogglePause();pauseUntil=EditorApplication.timeSinceStartup+.2;phase=5;
                }
                else if(phase==5)
                {
                    if(EditorApplication.timeSinceStartup<pauseUntil)return;
                    Check(enemyClimber.IsClimbing && Mathf.Abs(game.EnemyHealth.transform.position.y-savedY)<.001f,"Pause freezes AI climb");game.TogglePause();game.Player.CanControl=false;until=Time.time+1;phase=6;
                }
                else if(phase==6)
                {
                    if(enemyClimber.IsClimbing && Time.time<until)return;
                    Check(!enemyClimber.IsClimbing && game.EnemyHealth.transform.position.y>2.35f && enemyClimber.ClimbCount>0,"AI finishes climb on container roof and restores navigation");StopAI();
                    var agent=game.EnemyHealth.GetComponent<NavMeshAgent>();agent.Warp(new Vector3(24,.04f,16.7f));agent.ResetPath();
                    wall=ArenaBuilder.Box("Temporary occupied climb exit",game.transform,new Vector3(24,3.35f,15.35f),new Vector3(1,1.8f,1),game.GetComponent<ArenaBuilder>().MetalMaterial);
                    Physics.SyncTransforms();game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled=true;until=Time.time+4;phase=60;
                }
                else if(phase==60)
                {
                    if(!enemyClimber.IsAvoidingClimb && Time.time<until)return;
                    Check(enemyClimber.IsAvoidingClimb && !enemyClimber.IsClimbing,"Occupied climb exit makes AI choose a detour instead of forcing the climb");until=Time.time+.35f;phase=61;
                }
                else if(phase==61)
                {
                    if(Time.time<until)return;
                    var agent=game.EnemyHealth.GetComponent<NavMeshAgent>();
                    Check(agent.isOnNavMesh && agent.pathStatus==NavMeshPathStatus.PathComplete && game.EnemyHealth.transform.position.y<1,"Blocked climb preserves grounded AI and complete ramp route");
                    StopAI();UnityEngine.Object.DestroyImmediate(wall);wall=null;
                    game.StartRound();StopAI();game.Player.Teleport(new Vector3(0,.04f,-29),Vector3.forward);Physics.SyncTransforms();
                    Check(game.Weapon.TryShoot(),"Gun can fire in open space");
                    wall=ArenaBuilder.Box("Temporary obstruction wall",game.transform,new Vector3(0,2,-26.35f),new Vector3(6,4,.2f),game.GetComponent<ArenaBuilder>().MetalMaterial);
                    game.Player.Teleport(new Vector3(0,.04f,-27),Vector3.forward);Physics.SyncTransforms();game.Player.GetComponent<WeaponObstruction>().RefreshProbe();
                    ammo=game.Weapon.Ammo;Check(game.Weapon.IsObstructed && !game.Weapon.CanFire && !game.Weapon.TryShoot() && game.Weapon.Ammo==ammo,"Close wall blocks shot without consuming ammunition");
                    Check(game.Weapon.TryReload(),"Player can reload while gun is blocked");until=Time.time+.3f;phase=7;
                }
                else if(phase==7)
                {
                    if(Time.time<until)return;
                    var obstruction=game.Player.GetComponent<WeaponObstruction>();
                    Check(obstruction.Amount>.8f && Vector3.Angle(game.Weapon.Model.forward,game.Player.View.transform.forward)>55,"Close obstacle raises barrel into high-ready pose");
                    float depth=Vector3.Dot(game.Weapon.Muzzle.position-game.Player.View.transform.position,game.Player.View.transform.forward);
                    Check(depth<.45f,"Raised muzzle remains in front of nearby wall surface");
                    var texts=game.GetComponent<GameHud>().GetComponentsInChildren<Text>();bool hint=false;foreach(var t in texts)if(t.name=="Weapon Blocked" && t.enabled)hint=true;
                    Check(hint,"HUD displays red blocked-shot indicator");Capture("wall-high-ready",Vector3.zero,Vector3.zero,true);until=Time.time+game.Weapon.Definition.ReloadTime;phase=8;
                }
                else if(phase==8)
                {
                    if(Time.time<until)return;Check(!game.Weapon.IsReloading && game.Weapon.Ammo==game.Weapon.Definition.Magazine,"Reload completes normally next to wall");
                    Check(game.Player.GetComponent<PlayerLoadout>().TryToggle(),"Weapon can switch to dagger next to wall");until=Time.time+.7f;phase=9;
                }
                else if(phase==9)
                {
                    if(Time.time<until)return;Check(game.Weapon.Definition.IsMelee && !game.Weapon.IsObstructed && game.Weapon.CanFire,"Knife remains usable close to obstacles");
                    game.Player.GetComponent<PlayerLoadout>().TryToggle();until=Time.time+.7f;phase=10;
                }
                else if(phase==10)
                {
                    if(Time.time<until)return;Check(!game.Weapon.Definition.IsMelee && game.Weapon.IsObstructed,"Returning to gun restores close-wall protection");
                    game.Player.Teleport(new Vector3(0,.04f,-30),Vector3.forward);Physics.SyncTransforms();until=Time.time+.4f;phase=11;
                }
                else if(phase==11)
                {
                    if(Time.time<until)return;Check(!game.Weapon.IsObstructed && game.Player.GetComponent<WeaponObstruction>().Amount<.05f && game.Weapon.TryShoot(),"Backing away lowers gun and restores firing");
                    UnityEngine.Object.DestroyImmediate(wall);wall=null;
                    game.ShowWeaponSelection();game.SelectWeapon(WeaponKind.Sniper);StopAI();
                    wall=ArenaBuilder.Box("Temporary sniper obstruction",game.transform,new Vector3(0,2,-26.35f),new Vector3(6,4,.2f),game.GetComponent<ArenaBuilder>().MetalMaterial);
                    game.Player.Teleport(new Vector3(0,.04f,-27),Vector3.forward);Physics.SyncTransforms();game.Player.GetComponent<WeaponObstruction>().RefreshProbe();game.Weapon.SetScoped(true);
                    Check(!game.Weapon.IsScoped && !game.Weapon.TryShoot(),"Long sniper cannot scope or shoot through close wall");until=Time.time+.25f;phase=12;
                }
                else if(phase==12)
                {
                    if(Time.time<until)return;Check(Vector3.Dot(game.Weapon.Muzzle.position-game.Player.View.transform.position,game.Player.View.transform.forward)<.45f,"Long sniper also retracts muzzle before wall");
                    game.StartRound();StopAI();Check(!game.Player.GetComponent<WeaponObstruction>().IsBlocked && !game.EnemyHealth.GetComponent<EnemyClimber>().IsClimbing,"Restart resets gun obstruction and AI climb state");Finish(null);
                }
            }
            catch(Exception e){Finish(e);}
        }
        static void Capture(string name,Vector3 at,Vector3 target,bool firstPerson)
        {
            Directory.CreateDirectory(".codex-checks/cargo-climb");GameObject go=null;Camera c=game.Player.View;
            if(!firstPerson){go=new GameObject("Check camera");c=go.AddComponent<Camera>();c.transform.position=at;c.transform.LookAt(target);c.fieldOfView=65;c.farClipPlane=250;c.cullingMask&=~(1<<2);if(name=="robot-climbing")c.cullingMask=~0;ArenaAtmosphere.Camera(c);}
            var playerModels=game.Player.GetComponentsInChildren<Renderer>();var visible=new bool[playerModels.Length];
            if(!firstPerson)for(int i=0;i<playerModels.Length;i++){visible[i]=playerModels[i].enabled;playerModels[i].enabled=false;}
            var rt=new RenderTexture(1280,800,24);var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            RenderPipeline.SubmitRenderRequest(c,new RenderPipeline.StandardRequest{destination=rt});RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,800),0,0);tex.Apply();File.WriteAllBytes(".codex-checks/cargo-climb/"+name+".png",tex.EncodeToPNG());RenderTexture.active=previous;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);if(go!=null)UnityEngine.Object.DestroyImmediate(go);
            if(!firstPerson)for(int i=0;i<playerModels.Length;i++)playerModels[i].enabled=visible[i];
        }
        static void Finish(Exception e)
        {
            EditorApplication.update-=Tick;SessionState.SetBool(Pending,false);if(wall!=null)UnityEngine.Object.DestroyImmediate(wall);
            if(e!=null)results.Add("FAIL: "+e);results.Add("RESULT: "+(e==null?"PASS":"FAIL"));Directory.CreateDirectory(".codex-checks");File.WriteAllLines(".codex-checks/cargo-climb.txt",results);
            if(e!=null)Debug.LogException(e);else Debug.Log(string.Join("\n",results));if(Application.isBatchMode)EditorApplication.Exit(e==null?0:1);else EditorApplication.isPlaying=false;
        }
    }
}
