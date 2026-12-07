using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace PulseDuel.Editor
{
    [InitializeOnLoad]
    public static class CombatPressureCheck
    {
        const string Pending="PulseDuel.CombatPressure";static readonly List<string> results=new List<string>();
        static RoundManager game;static EnemyAI ai;static int phase,shots,trial,wins,hits;static float until,nextShot,started,zmin,zmax;static double deadline,pauseUntil;
        static Vector2 recoil;static GameObject wall;static UnityEngine.Random.State randomState;
        static Vector3 previousPosition,pausePosition;static float legDistance,longestLeg;static int lastSign,reversals;
        static CombatPressureCheck(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending,false)){results.Clear();phase=0;shots=0;trial=0;wins=0;deadline=EditorApplication.timeSinceStartup+100;randomState=UnityEngine.Random.state;EditorApplication.update+=Tick;}if(s==PlayModeStateChange.ExitingPlayMode)EditorApplication.update-=Tick;};}
        [MenuItem("Pulse Duel/Run Recoil and Aggressive Robot Check")]
        public static void Run(){if(EditorApplication.isPlaying)return;PulseDuelSceneTool.CreateOrOpen();SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;}
        static void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);results.Add("PASS: "+label);}
        static void Setup()
        {
            game.StartRound();game.Player.CanControl=false;ai=game.EnemyHealth.GetComponent<EnemyAI>();ai.CombatEnabled=false;game.EnemyAbility.enabled=false;
            game.Player.Teleport(new Vector3(-30,.04f,-26),Vector3.right);ai.GetComponent<NavMeshAgent>().Warp(new Vector3(-22,.04f,-26));ai.transform.rotation=Quaternion.LookRotation(Vector3.left);Physics.SyncTransforms();
        }
        static void Tick()
        {
            try
            {
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Combat pressure phase "+phase);
                if(phase==0)
                {
                    game=UnityEngine.Object.FindAnyObjectByType<RoundManager>();if(game==null || game.PlayerHealth==null)return;
                    Check(game.SetupError==null,"Round initializes");game.SelectWeapon(WeaponKind.Rifle);Setup();
                    Check(game.EnemyHealth.Current==game.PlayerHealth.Current && game.EnemyHealth.Shield.Maximum==game.PlayerHealth.Shield.Maximum && ai.Definition.Damage==game.Weapon.Definition.Damage && ai.Definition.Rate==game.Weapon.Definition.Rate,"Robot pressure keeps equal health armor gun damage and fire rate");
                    Check(ai.GetComponent<CapsuleCollider>().radius<=.36f && ai.GetComponent<NavMeshAgent>().radius<=.36f,"Robot collision capsule and navigation use the same reduced radius");
                    Check(game.EnemyHealth.GetComponent<HitboxRig>().HorizontalScale==.86f && game.Player.GetComponent<HitboxRig>().HorizontalScale==1 && ai.transform.Find("Sentinel Armor Rig").localScale.x==.86f,"Only robot model and regional hitboxes narrow together");
                    var head=ai.transform.Find("Head Hitbox");var origin=head.position+ai.transform.forward*3+ai.transform.right*.26f;
                    bool edge=CombatRaycast.Cast(new Ray(origin,-ai.transform.forward),4,game.PlayerHealth,out var edgeHit);
                    Check(!edge || edgeHit.collider.GetComponentInParent<Health>()!=game.EnemyHealth,"Old head edge no longer hits reduced robot hitbox");
                    Check(CombatRaycast.Cast(new Ray(head.position+ai.transform.forward*3,-ai.transform.forward),4,game.PlayerHealth,out var centerHit) && Hitbox.RegionOf(centerHit.collider)==HitRegion.Head,"Smaller head still receives headshots at visible centre");
                    foreach(var weapon in WeaponCatalog.All)if(!weapon.IsMelee)Check(weapon.Recoil>=new[]{3f,2f,1.95f,1.15f}[(int)weapon.Kind],"Stronger per-shot recoil for "+weapon.Kind);
                    var before=game.Player.View.transform.forward;game.Player.CanControl=true;Check(game.Weapon.TryShoot(),"Initial recoil test shot fires");
                    Check(Vector3.Angle(before,game.Player.View.transform.forward)>.9f && game.Player.RecoilOffset.y>1.9f,"Rifle recoil visibly kicks both camera and real aim");game.Player.CanControl=false;shots=1;until=Time.time+.14f;phase=1;
                }
                else if(phase==1)
                {
                    if(Time.time<until)return;if(shots<5){if(game.Weapon.TryShoot()){shots++;until=Time.time+.135f;}return;}
                    Check(game.Player.RecoilOffset.y>3.5f && game.Player.RecoilOffset.y<=8.5f,"Sustained burst exceeds old recoil ceiling and stays bounded");
                    game.TogglePause();recoil=game.Player.RecoilOffset;pauseUntil=EditorApplication.timeSinceStartup+.2;phase=2;
                }
                else if(phase==2)
                {
                    if(EditorApplication.timeSinceStartup<pauseUntil)return;Check(Vector2.Distance(recoil,game.Player.RecoilOffset)<.0001f,"Pause freezes stronger recoil");game.TogglePause();game.Player.CanControl=false;ai.CombatEnabled=false;until=Time.time+1.5f;phase=3;
                }
                else if(phase==3)
                {
                    if(Time.time<until)return;Check(game.Player.RecoilOffset.magnitude<.05f,"Recoil recovers after releasing trigger");Setup();until=Time.time+.35f;phase=4;
                }
                else if(phase==4)
                {
                    if(Time.time<until)return;UnityEngine.Random.InitState(8100+trial);ai.CombatEnabled=true;shots=0;hits=0;
                    game.Weapon.TargetHit+=OnHit;started=Time.time;nextShot=Time.time;zmin=zmax=ai.transform.position.z;phase=5;
                }
                else if(phase==5)
                {
                    zmin=Mathf.Min(zmin,ai.transform.position.z);zmax=Mathf.Max(zmax,ai.transform.position.z);
                    if(game.State==GameState.Playing)
                    {
                        if(Time.time-started>6)throw new TimeoutException("Open duel did not finish");
                        if(Time.time>=nextShot)
                        {
                            var direction=(ai.transform.Find("Torso Hitbox").position-game.Player.View.transform.position).normalized;
                            game.Player.View.transform.rotation=Quaternion.FromToRotation(game.Player.AimRay.direction,direction)*game.Player.View.transform.rotation;Physics.SyncTransforms();
                            if(game.Weapon.TryShoot()){shots++;nextShot=Time.time+1/game.Weapon.Definition.Rate;}
                        }
                        return;
                    }
                    game.Weapon.TargetHit-=OnHit;bool robotWon=game.State==GameState.Defeat;if(robotWon)wins++;
                    Check(hits==shots,"Duel "+(trial+1)+" gives player perfect tracked body-shot accuracy ("+hits+"/"+shots+")");
                    Check(zmax-zmin>.75f,"Robot actually strafes rapidly during duel "+(trial+1));
                    results.Add("MEASURE: duel "+(trial+1)+", robotWon="+robotWon+", duration="+(Time.time-started).ToString("0.00")+"s");
                    if(++trial<6){Setup();until=Time.time+.35f;phase=4;return;}
                    results.Add("MEASURE: Current aim tuning robot wins "+wins+"/6 perfect body-shot duels");Setup();
                    wall=ArenaBuilder.Box("Temporary duel cover",game.transform,new Vector3(-26,2,-26),new Vector3(.5f,4,10),game.GetComponent<ArenaBuilder>().MetalMaterial);Physics.SyncTransforms();ai.CombatEnabled=true;until=Time.time+.4f;phase=6;
                }
                else if(phase==6)
                {
                    if(Time.time<until)return;Check(game.PlayerHealth.TotalDurability==200 && ai.Ammo==ai.Definition.Magazine && !ai.HasLineOfSight(),"Stronger robot still cannot fire or damage player through solid cover");
                    UnityEngine.Object.DestroyImmediate(wall);wall=null;Setup();game.TogglePause();var position=ai.transform.position;pauseUntil=EditorApplication.timeSinceStartup+.2;zmin=position.z;phase=7;
                }
                else if(phase==7)
                {
                    if(EditorApplication.timeSinceStartup<pauseUntil)return;Check(Mathf.Abs(ai.transform.position.z-zmin)<.0001f && ai.Ammo==ai.Definition.Magazine,"Pause stops robot movement and shooting");game.TogglePause();game.Player.CanControl=false;
                    game.PlayerHealth.TakeDamage(1000);int ammo=ai.Ammo;shots=ammo;until=Time.unscaledTime+.2f;phase=8;
                }
                else if(phase==8)
                {
                    if(Time.unscaledTime<until)return;Check(ai.Ammo==shots,"Robot stops shooting after player death");Setup();Check(game.Player.RecoilOffset==Vector2.zero && ai.Ammo==ai.Definition.Magazine,"Restart resets recoil and robot ammunition");
                    // 暂停射击以单独测量连续横移，不改变运行时 AI 的准度或伤害。
                    typeof(EnemyAI).GetField("nextShot",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(ai,float.MaxValue);
                    UnityEngine.Random.InitState(713);ai.CombatEnabled=true;previousPosition=ai.transform.position;
                    zmin=zmax=previousPosition.z;legDistance=longestLeg=0;lastSign=reversals=0;until=Time.time+6;phase=9;
                }
                else if(phase==9)
                {
                    var position=ai.transform.position;var delta=position-previousPosition;delta.y=0;
                    if(Mathf.Abs(delta.z)>.001f)
                    {
                        int sign=delta.z>0?1:-1;
                        if(lastSign!=0 && lastSign!=sign){longestLeg=Mathf.Max(longestLeg,legDistance);legDistance=0;reversals++;}
                        lastSign=sign;legDistance+=delta.magnitude;
                    }
                    previousPosition=position;zmin=Mathf.Min(zmin,position.z);zmax=Mathf.Max(zmax,position.z);
                    CheckOnMesh();if(Time.time<until)return;
                    longestLeg=Mathf.Max(longestLeg,legDistance);
                    Check(zmax-zmin>3.5f && longestLeg>3.5f,"Robot travels broad lateral legs instead of short stationary shuffles");
                    Check(reversals>=2 && reversals<12,"Robot changes sides repeatedly without frame-by-frame edge jitter");
                    Check(ai.Ammo==ai.Definition.Magazine && game.PlayerHealth.TotalDurability==200,"Movement measurement isolates strafing from shooting");
                    results.Add("MEASURE: lateral span="+(zmax-zmin).ToString("0.00")+"m, longest leg="+longestLeg.ToString("0.00")+"m, reversals="+reversals);
                    game.TogglePause();pausePosition=ai.transform.position;pauseUntil=EditorApplication.timeSinceStartup+.25;phase=10;
                }
                else if(phase==10)
                {
                    if(EditorApplication.timeSinceStartup<pauseUntil)return;
                    Check(Vector3.Distance(ai.transform.position,pausePosition)<.001f,"Pause freezes an actively strafing robot");
                    game.TogglePause();game.EnemyHealth.TakeDamage(1000);pausePosition=ai.transform.position;until=Time.time+.25f;phase=11;
                }
                else if(phase==11)
                {
                    if(Time.time<until)return;
                    Check(game.EnemyHealth.IsDead && Vector3.Distance(ai.transform.position,pausePosition)<.001f,"Death stops wide strafing immediately");Finish(null);
                }
            }
            catch(Exception e){Finish(e);}
        }
        static void OnHit(HitFeedback hit){if(hit.Target==game.EnemyHealth)hits++;}
        static void CheckOnMesh()
        {
            if(!ai.GetComponent<NavMeshAgent>().isOnNavMesh || Mathf.Abs(ai.transform.position.y)>.2f)
                throw new InvalidOperationException("Wide strafe left the arena ground navigation");
        }
        static void Finish(Exception e)
        {
            EditorApplication.update-=Tick;SessionState.SetBool(Pending,false);UnityEngine.Random.state=randomState;if(game!=null && game.Weapon!=null)game.Weapon.TargetHit-=OnHit;if(wall!=null)UnityEngine.Object.DestroyImmediate(wall);
            if(e!=null)results.Add("FAIL: "+e);results.Add("RESULT: "+(e==null?"PASS":"FAIL"));Directory.CreateDirectory(".codex-checks");File.WriteAllLines(".codex-checks/combat-pressure.txt",results);
            if(e!=null)Debug.LogException(e);else Debug.Log(string.Join("\n",results));if(Application.isBatchMode)EditorApplication.Exit(e==null?0:1);else EditorApplication.isPlaying=false;
        }
    }
}
