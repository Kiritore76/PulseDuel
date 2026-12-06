using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace PulseDuel.Editor
{
    [InitializeOnLoad]
    public static class TacticalTraversalCheck
    {
        const string Pending="PulseDuel.TacticalTraversal";
        static readonly List<string> results=new List<string>();
        static RoundManager game;static LedgeClimber climb;static int phase,flight,inputFrame;
        static float until,savedY;static double deadline,pauseUntil;static GameObject blocker;
        static Keyboard keyboard,originalKeyboard;static InputSettings.BackgroundBehavior background;
        static InputSettings.EditorInputBehaviorInPlayMode inputMode;static bool configured,runInBackground;
        static TacticalTraversalCheck()
        {
            EditorApplication.playModeStateChanged+=s=>
            {
                if(s==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending,false))
                {results.Clear();phase=0;flight=1;deadline=EditorApplication.timeSinceStartup+100;EditorApplication.update+=Tick;}
                if(s==PlayModeStateChange.ExitingPlayMode)EditorApplication.update-=Tick;
            };
        }
        [MenuItem("Pulse Duel/Run Tactical Map and Mantle Check")]
        public static void Run()
        {if(EditorApplication.isPlaying)return;ShaderUtil.allowAsyncCompilation=false;PulseDuelSceneTool.CreateOrOpen();SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;}
        static void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);results.Add("PASS: "+label);}
        static void Path(Vector3 feet,string label)
        {
            var path=new NavMeshPath();
            Check(NavMesh.SamplePosition(feet,out var target,.65f,NavMesh.AllAreas) && Mathf.Abs(target.position.y-feet.y)<.3f &&
                NavMesh.CalculatePath(ArenaBuilder.EnemySpawn,target.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete,label);
        }
        static void DisableCombat(){game.Player.CanControl=false;game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled=false;}
        static void AtLedge(){game.Player.Teleport(new Vector3(-7,.04f,-15.05f),Vector3.forward);Physics.SyncTransforms();}
        static void Tick()
        {
            try
            {
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Tactical phase "+phase+", flight "+flight);
                if(phase==0)
                {
                    game=UnityEngine.Object.FindAnyObjectByType<RoundManager>();if(game==null || game.PlayerHealth==null)return;
                    Check(game.SetupError==null,"Scene initializes with runtime navigation");game.SelectWeapon(WeaponKind.Rifle);DisableCombat();
                    climb=game.Player.GetComponent<LedgeClimber>();var arena=game.GetComponent<ArenaBuilder>();var env=arena.Environment;
                    Check(climb!=null && Mathf.Abs(climb.MaximumHeight-1.45f)<.01f,"Unmarked surfaces keep short vault, platforms allow direct climb");
                    Check(env.Find(TacticalLayout.Revision)!=null && !arena.EnsureLayoutUpgrades(),"Map upgrade applies once without duplicate geometry");
                    Check(!env.Find("West Hangar").gameObject.activeInHierarchy && !env.Find("West Cargo Long").gameObject.activeInHierarchy,"Old scattered blocks and buildings are preserved inactive");
                    var tower=env.Find("Central Relay");
                    for(int i=1;i<=3;i++)
                    {
                        var storey=tower.Find("Storey "+i);float min=100,max=-100;int covers=0;
                        foreach(var c in storey.GetComponentsInChildren<BoxCollider>())
                        {if(c.name=="Tower facade wing"){min=Mathf.Min(min,c.bounds.min.x);max=Mathf.Max(max,c.bounds.max.x);}if(c.name=="Crouch console")covers++;}
                        Check(Mathf.Abs(max-min-CentralTower.Width)<.01f && covers==2,"Floor "+i+" has expanded 24 metre facade and crouch cover");
                        Path(new Vector3(-6,(i-1)*CentralTower.Storey+.05f,0),"AI has complete route to floor "+i);
                    }
                    Path(new Vector3(-6,CentralTower.RoofHeight+.05f,4),"AI has complete stair route to rooftop");
                    Path(ArenaBuilder.WestHighPoint,"AI reaches west raised flank");Path(ArenaBuilder.EastHighPoint,"AI reaches east raised flank");
                    var body=game.Player.GetComponent<CharacterController>();
                    Check(PassagePlacementSolver.Safe(ArenaBuilder.PlayerSpawn,body) && PassagePlacementSolver.Safe(ArenaBuilder.EnemySpawn,new PassageShape(game.EnemyHealth.GetComponent<CapsuleCollider>())),"Both spawns retain clear standing space");
                    game.Player.Teleport(new Vector3(-14,.04f,3),Vector3.right);
                    Check(PassagePlacementSolver.Solve(new Ray(new Vector3(-14,1.6f,3),Vector3.right),PassageDirection.Up,body,12,4,out var roof,out _) &&
                        roof.ExitFeet.y>CentralTower.RoofHeight && PassagePlacementSolver.StableSupport(roof.ExitFeet,new PassageShape(body)),"Upward Q on expanded tower reaches stable roof");
                    game.Player.Teleport(new Vector3(-7,.04f,-21),Vector3.forward);
                    Check(PassagePlacementSolver.Solve(new Ray(new Vector3(-7,1.6f,-21),Vector3.forward),PassageDirection.Through,body,12,4,out var across,out _) && across.ExitFeet.z>-19,"Long wall supports through-cover Q shortcut");
                    game.Player.Teleport(new Vector3(-4,.04f,0),Vector3.right);
                    Check(PassagePlacementSolver.Solve(new Ray(new Vector3(-4,1.6f,0),Vector3.right),PassageDirection.Through,body,12,4,out _,out _),"Interior partition supports Q flanking");
                    game.Player.Teleport(new Vector3(-6,.04f,0),Vector3.forward);
                    Check(PassagePlacementSolver.Solve(new Ray(game.Player.transform.position+Vector3.up*1.6f,Vector3.up),PassageDirection.Through,body,12,4,out var upper,out _) &&
                        Mathf.Abs(upper.ExitFeet.y-CentralTower.Storey-.04f)<.05f,"Q through floor slab reaches next higher room");
                    Check(Physics.Raycast(new Vector3(-6,.85f,-6.7f),Vector3.forward,out var low,4,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && low.collider.name=="Crouch console" &&
                        !Physics.Raycast(new Vector3(-6,1.6f,-6.7f),Vector3.forward,2.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"Console blocks crouched height while standing can fire over it");
                    Capture("overview",new Vector3(-47,42,-47),new Vector3(0,4,0));
                    Capture("interior",new Vector3(-10,2.1f,-7),new Vector3(5,2,3));
                    AtLedge();Check(climb.TryBegin() && game.Player.IsClimbing && !body.enabled,"Mantle takes over controller at reachable ledge");
                    Check(!game.Weapon.CanFire && !game.Passage.BeginAim(new Ray(game.Player.View.transform.position,Vector3.forward)),"Mantle blocks shooting and Q");
                    var health=game.PlayerHealth.TotalDurability;game.PlayerHealth.TakeDamage(1);Check(game.PlayerHealth.TotalDurability<health,"Mantle grants no invulnerability");
                    until=Time.time+.15f;phase=1;
                }
                else if(phase==1)
                {
                    if(Time.time<until)return;Check(climb.IsMantling && game.Player.transform.position.y>.1f,"Mantle actually raises player over time");
                    savedY=game.Player.transform.position.y;game.TogglePause();pauseUntil=EditorApplication.timeSinceStartup+.2;phase=2;
                }
                else if(phase==2)
                {
                    if(EditorApplication.timeSinceStartup<pauseUntil)return;Check(Mathf.Abs(game.Player.transform.position.y-savedY)<.001f,"Pause freezes mantle progress");
                    game.TogglePause();DisableCombat();until=Time.time+1;phase=3;
                }
                else if(phase==3)
                {
                    if(climb.IsMantling && Time.time<until)return;
                    Check(!climb.IsMantling && !game.Player.IsClimbing && game.Player.transform.position.y>1.25f && game.Player.GetComponent<CharacterController>().enabled,"Mantle ends on cover and restores controller");
                    game.Player.Teleport(new Vector3(-7,.04f,-21.1f),Vector3.forward);Check(climb.FindLanding(out var wallTop) && wallTop.y>2.8f,"Marked 2.8 metre wall can be climbed directly from ground");
                    AtLedge();blocker=ArenaBuilder.Box("Temporary low ceiling",game.transform,new Vector3(-7,2.1f,-12.8f),new Vector3(3,.3f,2),game.GetComponent<ArenaBuilder>().MetalMaterial);Physics.SyncTransforms();
                    Check(!climb.TryBegin(),"Blocked standing space above ledge rejects mantle");UnityEngine.Object.DestroyImmediate(blocker);blocker=null;
                    game.Player.Teleport(new Vector3(0,.04f,-27),Vector3.back);Check(!climb.TryBegin(),"Empty air cannot start mantle");
                    game.Player.Teleport(new Vector3(-7,.5f,-15.05f),Vector3.forward);Check(!climb.TryBegin(),"Airborne player cannot chain mantle up walls");
                    AtLedge();game.Player.SetCrouching(true);Check(!climb.TryBegin(),"Crouched player cannot enter standing mantle");game.Player.SetCrouching(false);
                    AtLedge();until=Time.time+.4f;phase=4;
                }
                else if(phase==4)
                {
                    if(Time.time<until)return;Check(climb.TryBegin(),"Mantle can be reused after cooldown");game.PlayerHealth.TakeDamage(1000);until=Time.unscaledTime+.1f;phase=5;
                }
                else if(phase==5)
                {
                    if(Time.unscaledTime<until)return;
                    Check(!climb.IsMantling && !game.Player.IsClimbing && game.Player.GetComponent<CharacterController>().enabled,"Death cancels mantle without leaving disabled controller");
                    game.StartRound();DisableCombat();climb=game.Player.GetComponent<LedgeClimber>();Check(!climb.IsMantling && !game.Player.IsClimbing,"Restart creates fresh traversal state");
                    BeginStair();phase=6;
                }
                else if(phase==6)
                {
                    var body=game.Player.GetComponent<CharacterController>();bool reverse=flight==2;
                    body.Move((Vector3.forward*(reverse?-1:1)*3.5f+Vector3.down*2)*Time.deltaTime);
                    float target=reverse?-6.6f:6.6f;
                    if((reverse?game.Player.transform.position.z<=target:game.Player.transform.position.z>=target))
                    {
                        Check(Mathf.Abs(game.Player.transform.position.y-flight*CentralTower.Storey)<.15f,"CharacterController walks physical stair flight "+flight);
                        if(++flight<=3)BeginStair();else
                        {
                            var lift=game.GetComponent<ArenaBuilder>().Environment.GetComponentInChildren<RopeLift>();game.Player.Teleport(lift.Bottom,Vector3.left);
                            Check(game.Player.GetComponent<RopeClimber>().TryAttach(),"Relocated rope base attaches after tower expansion");until=Time.time+5;phase=7;
                        }
                    }
                }
                else if(phase==7)
                {
                    if(game.Player.IsClimbing && Time.time<until)return;
                    Check(!game.Player.IsClimbing && game.Player.transform.position.y>CentralTower.RoofHeight,"Extended rope deposits player on higher rooftop");
                    game.Player.Teleport(new Vector3(-8.5f,CentralTower.RoofHeight+.04f,3),Vector3.left);
                    var ai=game.EnemyHealth.GetComponent<EnemyAI>();
                    Check(game.EnemyHealth.GetComponent<NavMeshAgent>().Warp(new Vector3(-14,0,3)),"AI can approach new outer tower wall");
                    ai.CombatEnabled=true;game.EnemyHealth.TakeDamage(1);Physics.SyncTransforms();
                    Check(game.EnemyAbility.TryFindPlan(out var plan) && plan.ExitFeet.y>CentralTower.RoofHeight,"AI plans Q shortcut to detected rooftop player");
                    until=Time.time+10;phase=8;
                }
                else if(phase==8)
                {
                    if((!game.EnemyAbility.IsTransiting || !game.EnemyHealth.GetComponent<EnemyPhaseVisual>().VisiblePhase) && Time.time<until)return;
                    Check(game.EnemyAbility.IsTransiting && game.EnemyHealth.GetComponent<EnemyPhaseVisual>().VisiblePhase,"AI autonomously enters visible roof transit");until=Time.time+2.4f;phase=9;
                }
                else if(phase==9)
                {
                    if(Time.time<until)return;
                    Check(game.EnemyHealth.transform.position.y>CentralTower.RoofHeight-.1f && !game.EnemyAbility.IsPhased,"AI reaches higher roof and leaves phase normally");
                    game.StartRound();DisableCombat();climb=game.Player.GetComponent<LedgeClimber>();AtLedge();game.Player.CanControl=true;
                    originalKeyboard=Keyboard.current;keyboard=InputSystem.AddDevice<Keyboard>("Mantle test input");keyboard.MakeCurrent();
                    background=InputSystem.settings.backgroundBehavior;inputMode=InputSystem.settings.editorInputBehaviorInPlayMode;runInBackground=Application.runInBackground;configured=true;
                    InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;Application.runInBackground=true;
                    until=Time.time+.2f;phase=10;
                }
                else if(phase==10)
                {if(Time.time<until)return;InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.Space));until=Time.time+.1f;phase=11;}
                else if(phase==11)
                {
                    if(Time.time<until)return;Check(climb.IsMantling,"Actual W and Space input triggers mantle at ledge");InputSystem.QueueStateEvent(keyboard,new KeyboardState());until=Time.time+.7f;phase=12;
                }
                else if(phase==12)
                {
                    if(Time.time<until)return;Check(!climb.IsMantling && game.Player.transform.position.y>1.2f,"Input-driven mantle completes on top of cover");
                    game.Player.Teleport(new Vector3(0,.04f,-27),Vector3.forward);until=Time.time+.2f;phase=13;
                }
                else if(phase==13)
                {if(Time.time<until)return;InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));inputFrame=Time.frameCount;until=Time.time+2;phase=14;}
                else if(phase==14)
                {
                    if((Time.frameCount<inputFrame+2 || game.Player.transform.position.y<=.2f) && Time.time<until)return;
                    Check(!climb.IsMantling && game.Player.transform.position.y>.2f,"Actual Space input still jumps normally away from ledges");Finish(null);
                }
            }
            catch(Exception e){Finish(e);}
        }
        static void BeginStair()
        {bool reverse=flight==2;game.Player.Teleport(new Vector3(reverse?10:7,(flight-1)*CentralTower.Storey+.04f,reverse?6.7f:-6.7f),reverse?Vector3.back:Vector3.forward);}
        static void Capture(string name,Vector3 pos,Vector3 target)
        {
            Directory.CreateDirectory(".codex-checks/tactical-map");var obj=new GameObject("Check camera");var c=obj.AddComponent<Camera>();c.transform.position=pos;c.transform.LookAt(target);c.fieldOfView=65;c.farClipPlane=250;ArenaAtmosphere.Camera(c);
            c.cullingMask&=~(1<<2);
            var rt=new RenderTexture(1280,800,24);var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            RenderPipeline.SubmitRenderRequest(c,new RenderPipeline.StandardRequest{destination=rt});RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,800),0,0);tex.Apply();File.WriteAllBytes(".codex-checks/tactical-map/"+name+".png",tex.EncodeToPNG());RenderTexture.active=previous;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(obj);
        }
        static void Finish(Exception e)
        {
            EditorApplication.update-=Tick;SessionState.SetBool(Pending,false);if(blocker!=null)UnityEngine.Object.DestroyImmediate(blocker);
            if(configured){InputSystem.settings.backgroundBehavior=background;InputSystem.settings.editorInputBehaviorInPlayMode=inputMode;Application.runInBackground=runInBackground;configured=false;}
            if(keyboard!=null){InputSystem.RemoveDevice(keyboard);keyboard=null;}if(originalKeyboard!=null && originalKeyboard.added)originalKeyboard.MakeCurrent();
            if(e!=null)results.Add("FAIL: "+e);results.Add("RESULT: "+(e==null?"PASS":"FAIL"));Directory.CreateDirectory(".codex-checks");File.WriteAllLines(".codex-checks/tactical-map.txt",results);
            if(e!=null)Debug.LogException(e);else Debug.Log(string.Join("\n",results));if(Application.isBatchMode)EditorApplication.Exit(e==null?0:1);else EditorApplication.isPlaying=false;
        }
    }
}
