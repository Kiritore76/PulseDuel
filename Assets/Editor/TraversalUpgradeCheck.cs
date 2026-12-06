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
    public static class TraversalUpgradeCheck
    {
        const string Pending="PulseDuel.TraversalUpgrade";
        static readonly List<string> results=new List<string>();
        static RoundManager game;
        static RopeClimber rope;
        static PassagePlacement placement;
        static int phase;
        static float until, armor, savedY;
        static double deadline, pauseUntil;
        static TraversalUpgradeCheck()
        {
            EditorApplication.playModeStateChanged+=s=>
            {
                if(s==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending,false))
                { results.Clear(); phase=0; deadline=EditorApplication.timeSinceStartup+70; EditorApplication.update+=Tick; }
                if(s==PlayModeStateChange.ExitingPlayMode)EditorApplication.update-=Tick;
            };
        }
        [MenuItem("Pulse Duel/Run Sentinel Roof Rope and Vision Check")]
        public static void Run()
        {
            if(EditorApplication.isPlaying)return;
            ShaderUtil.allowAsyncCompilation=false;
            PulseDuelSceneTool.CreateOrOpen(); SessionState.SetBool(Pending,true); EditorApplication.isPlaying=true;
        }
        static void Check(bool condition,string label)
        { if(!condition)throw new InvalidOperationException(label); results.Add("PASS: "+label); }
        static void Tick()
        {
            try
            {
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Traversal check phase "+phase);
                if(phase==0)
                {
                    game=UnityEngine.Object.FindAnyObjectByType<RoundManager>(); if(game==null || game.PlayerHealth==null)return;
                    Check(game.SetupError==null,"Round initializes and NavMesh builds"); game.SelectWeapon(WeaponKind.Rifle);
                    game.Player.CanControl=false; game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled=false;
                    foreach(string shader in new[]{"PhaseGhost","VoidVision","VoidDepth","RiftRim","VoidPassage"})
                    {
                        var s=Resources.Load<Shader>(shader); string messages="";
                        if(s!=null)foreach(var m in ShaderUtil.GetShaderMessages(s))messages+=" / "+m.message+" line "+m.line;
                        Check(s!=null && s.isSupported && !ShaderUtil.ShaderHasError(s),"Shader imports: "+shader+messages);
                    }
                    var env=game.GetComponent<ArenaBuilder>().Environment; var tower=env.Find("Central Relay");
                    Check(tower.Find(CentralTower.Revision)!=null,"Current tower revision is active");
                    for(int i=1;i<=3;i++)
                    {
                        var t=tower.Find("Storey "+i); float min=100,max=-100;
                        foreach(var c in t.GetComponentsInChildren<BoxCollider>()) if(c.name=="Tower facade wing")
                        { min=Mathf.Min(min,c.bounds.min.x);max=Mathf.Max(max,c.bounds.max.x); }
                        Check(Mathf.Abs(max-min-18)<.01f,"Storey "+i+" keeps the same 18 metre facade");
                    }
                    var sentinel=game.EnemyHealth.GetComponentInChildren<SentinelModel>();
                    Check(sentinel!=null && sentinel.GetComponentsInChildren<MeshRenderer>().Length>=30 &&
                        sentinel.transform.Find("Helmet shell")!=null && sentinel.transform.Find("Left leg pivot/Knee cap")!=null,
                        "Enemy has layered armor, helmet, joints and articulated legs");
                    Check(game.EnemyHealth.GetComponent<HitboxRig>()!=null,"Detailed enemy retains regional hitboxes");
                    var body=game.Player.GetComponent<CharacterController>();
                    Check(PassagePlacementSolver.Solve(new Ray(new Vector3(-12,1.6f,2.5f),Vector3.right),PassageDirection.Up,body,12,4,out placement,out _) && placement.ExitFeet.y>9.6f,"Exterior wall upward Q leads directly to roof");
                    Check(PassagePlacementSolver.Safe(placement.ExitFeet,body) && PassagePlacementSolver.StableSupport(placement.ExitFeet,new PassageShape(body)),"Roof exit has collision clearance and four support samples");
                    var path=new NavMeshPath();
                    Check(NavMesh.SamplePosition(new Vector3(8,9.64f,4.8f),out var roof,.5f,NavMesh.AllAreas) &&
                        NavMesh.CalculatePath(ArenaBuilder.PlayerSpawn,roof.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete,"AI stair navigation reaches accessible roof");
                    var lift=tower.GetComponentInChildren<RopeLift>(); Check(lift!=null,"Tower includes a dedicated rope shaft");
                    game.Player.Teleport(lift.Bottom,Vector3.left); rope=game.Player.GetComponent<RopeClimber>();
                    Check(rope.TryAttach() && game.Player.IsClimbing && !body.enabled,"Rope attaches near base and takes over movement");
                    Check(!game.Weapon.CanFire && !game.Passage.BeginAim(new Ray(game.Player.View.transform.position,Vector3.right)),"Climbing blocks weapon fire and Q casting");
                    float before=game.PlayerHealth.TotalDurability; game.PlayerHealth.TakeDamage(1);
                    Check(game.PlayerHealth.TotalDurability==before-1,"Rope climbing does not grant invulnerability");
                    until=Time.time+.45f; phase=1;
                }
                else if(phase==1)
                {
                    if(Time.time<until)return;
                    Check(rope.IsClimbing && game.Player.transform.position.y>1,"Rope actually raises the player over time");
                    savedY=game.Player.transform.position.y; game.TogglePause(); pauseUntil=EditorApplication.timeSinceStartup+.25; phase=2;
                }
                else if(phase==2)
                {
                    if(EditorApplication.timeSinceStartup<pauseUntil)return;
                    Check(rope.IsClimbing && Mathf.Abs(game.Player.transform.position.y-savedY)<.005f,"Pause freezes rope ascent");
                    game.TogglePause(); game.Player.CanControl=false; game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled=false;
                    until=Time.time+4; phase=3;
                }
                else if(phase==3)
                {
                    if(rope.IsClimbing && Time.time<until)return;
                    Check(!rope.IsClimbing && !game.Player.IsClimbing && game.Player.GetComponent<CharacterController>().enabled && game.Player.transform.position.y>9.6f,"Rope deposits player on accessible rooftop and restores controller");
                    var lift=game.GetComponent<ArenaBuilder>().Environment.GetComponentInChildren<RopeLift>();
                    game.Player.Teleport(lift.Bottom,Vector3.left); until=Time.time+1.1f; phase=4;
                }
                else if(phase==4)
                {
                    if(Time.time<until)return; Check(rope.TryAttach(),"Rope can be reused after leaving roof"); rope.Detach();
                    Check(!rope.IsClimbing && game.Player.GetComponent<CharacterController>().enabled,"Manual rope release restores collision");
                    var ray=new Ray(new Vector3(-12,1.6f,2.5f),Vector3.right);
                    game.Passage.BeginAim(ray); game.Passage.CycleDirection(); game.Passage.CycleDirection();
                    Check(game.Passage.ReleaseAim(ray),"Roof portal can be cast using hold/release interface");
                    var surface=game.Passage.GetComponentInParent<RoundManager>().GetComponentsInChildren<PassageVisual>();
                    Check(surface.Length==2 && surface[0].GetComponent<MeshFilter>().sharedMesh.vertexCount==49 &&
                        surface[0].transform.Find("Jagged dimensional lip")!=null,"Portal uses irregular fan surface and real extruded jagged lip");
                    game.Player.Teleport(game.Passage.EntryFeet,Vector3.right); until=Time.time+.4f; phase=5;
                }
                else if(phase==5)
                {
                    if(Time.time<until)return;
                    Check(game.Passage.IsTransiting && game.PlayerHealth.IsPhased,"Automatic entry starts timed invulnerable roof transit");
                    Check(game.Player.GetComponent<VoidVision>().Strength>.9f && game.Player.GetComponent<VoidVision>().PurpleModel,"Transit shows opaque purple outline vision and purple first person model");
                    armor=game.PlayerHealth.TotalDurability; game.PlayerHealth.TakeDamage(200);
                    Check(game.PlayerHealth.TotalDurability==armor,"Transit rejects incoming damage");
                    Capture("transit"); until=Time.time+.85f; phase=6;
                }
                else if(phase==6)
                {
                    if(Time.time<until)return;
                    Check(!game.Passage.IsTransiting && game.Passage.IsExitPhased && game.Player.transform.position.y>9.6f,"Direct roof transit retains timed exit invulnerability");
                    Check(game.Player.GetComponent<VoidVision>().Strength>.9f,"Purple outline vision persists through exit protection");
                    Check(game.EnemyHealth.GetComponent<NavMeshAgent>().Warp(new Vector3(-5,9.64f,3.7f)),"Detailed opponent can stand on the same roof");
                    game.EnemyHealth.transform.LookAt(new Vector3(game.Player.transform.position.x,9.64f,game.Player.transform.position.z));
                    Capture("roof-phase"); until=Time.time+1.5f;phase=7;
                }
                else if(phase==7)
                {
                    if(Time.time<until)return;
                    Check(!game.PlayerHealth.IsPhased && game.Player.GetComponent<VoidVision>().Strength<.01f && !game.Player.GetComponent<VoidVision>().PurpleModel,"Phase expiry restores normal view and original weapon materials");
                    Capture("roof-normal");
                    game.Player.Teleport(new Vector3(-12,.04f,2.5f),Vector3.right);
                    Capture("rift-model");
                    game.Player.Teleport(new Vector3(-6.5f,9.64f,4.5f),Vector3.left);
                    var ai=game.EnemyHealth.GetComponent<EnemyAI>();
                    Check(game.EnemyHealth.GetComponent<NavMeshAgent>().Warp(new Vector3(-12,0,2.5f)),"AI can approach the ground-level tower wall");
                    ai.CombatEnabled=true; game.EnemyHealth.TakeDamage(1); Physics.SyncTransforms();
                    Check(game.EnemyAbility.TryFindPlan(out var plan) && plan.ExitFeet.y>9.6f,"AI plans direct roof Q from a ground wall toward detected rooftop player");
                    until=Time.time+8;phase=8;
                }
                else if(phase==8)
                {
                    var visual=game.EnemyHealth.GetComponent<EnemyPhaseVisual>();
                    if((!game.EnemyAbility.IsTransiting || !visual.VisiblePhase) && Time.time<until)return;
                    Check(game.EnemyAbility.IsTransiting && visual.VisiblePhase,"AI autonomously enters a visible phased roof transit");
                    var m=game.EnemyHealth.GetComponentInChildren<SentinelModel>().GetComponentInChildren<MeshRenderer>().sharedMaterial;
                    Check(m.shader==Resources.Load<Shader>("PhaseGhost") && m.GetColor("_PhaseColor").r>.5f && m.GetColor("_PhaseColor").g<.3f,"Invulnerable AI armor is visibly purple");
                    until=Time.time+2.3f;phase=9;
                }
                else if(phase==9)
                {
                    if(Time.time<until)return;
                    Check(game.EnemyHealth.transform.position.y>9.5f && !game.EnemyAbility.IsPhased && game.EnemyHealth.GetComponent<EnemyPhaseVisual>().OriginalsRestored,"AI reaches roof and restores normal armor after exit phase");
                    game.StartRound(); game.Player.CanControl=false;
                    Check(game.Player.GetComponent<VoidVision>().Strength==0 && !game.Player.IsClimbing,"Round restart clears rope and vision state"); Finish(null);
                }
            }
            catch(Exception e){Finish(e);}
        }
        static void Capture(string name)
        {
            Directory.CreateDirectory(".codex-checks/traversal-upgrade");
            var c=game.Player.View; var rt=new RenderTexture(1280,800,24);var texture=new Texture2D(1280,800,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            c.targetTexture=rt; RenderPipeline.SubmitRenderRequest(c,new RenderPipeline.StandardRequest{destination=rt});
            RenderTexture.active=rt; texture.ReadPixels(new Rect(0,0,1280,800),0,0);texture.Apply();
            File.WriteAllBytes(".codex-checks/traversal-upgrade/"+name+".png",texture.EncodeToPNG());
            c.targetTexture=null;RenderTexture.active=previous;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(texture);
        }
        static void Finish(Exception e)
        {
            EditorApplication.update-=Tick; SessionState.SetBool(Pending,false);
            if(e!=null)results.Add("FAIL: "+e);results.Add("RESULT: "+(e==null?"PASS":"FAIL"));
            Directory.CreateDirectory(".codex-checks"); File.WriteAllLines(".codex-checks/traversal-upgrade.txt",results);
            if(e==null)Debug.Log(string.Join("\n",results));else Debug.LogException(e);
            if(Application.isBatchMode)EditorApplication.Exit(e==null?0:1);else EditorApplication.isPlaying=false;
        }
    }
}
