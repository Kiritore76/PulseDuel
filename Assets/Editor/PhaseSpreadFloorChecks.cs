using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace PulseDuel.Editor
{
    [InitializeOnLoad]
    public static class PhaseSpreadFloorChecks
    {
        const string Pending = "PulseDuel.PhaseSpreadFloor";
        static readonly List<string> results = new List<string>();
        static RoundManager game;
        static int phase;
        static float until;
        static double deadline, pauseUntil;
        static Vector3 pausedEnemy;
        static Keyboard keyboard, originalKeyboard;
        static Mouse mouse, originalMouse;
        static PhaseSpreadFloorChecks()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending, false))
                { results.Clear(); phase = 0; deadline = EditorApplication.timeSinceStartup + 70; EditorApplication.update += Tick; }
                if (state == PlayModeStateChange.ExitingPlayMode) EditorApplication.update -= Tick;
            };
        }
        [MenuItem("Pulse Duel/Run Phase Spread Floor Check")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) return;
            PulseDuelSceneTool.CreateOrOpen(); SessionState.SetBool(Pending, true); EditorApplication.isPlaying = true;
        }
        static void Check(bool condition, string label)
        { if (!condition) throw new InvalidOperationException(label); results.Add("PASS: " + label); }
        static void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Feature tests timed out at phase " + phase);
                if (phase == 0)
                {
                    game = UnityEngine.Object.FindAnyObjectByType<RoundManager>();
                    if (game == null || game.PlayerHealth == null) return;
                    game.SelectWeapon(WeaponKind.Rifle); game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled = false;
                    game.Weapon.CanFire = false;
                    originalKeyboard = Keyboard.current; originalMouse = Mouse.current;
                    keyboard = InputSystem.AddDevice<Keyboard>("Feature Test Keyboard"); keyboard.MakeCurrent();
                    mouse = InputSystem.AddDevice<Mouse>("Feature Test Mouse"); mouse.MakeCurrent();
                    Keys(); InputSystem.QueueStateEvent(mouse, new MouseState());
                    game.Player.Teleport(new Vector3(-31, .04f, -27), Vector3.forward);
                    var shader = Resources.Load<Shader>("PhaseGhost");
                    Check(shader != null && shader.isSupported && !ShaderUtil.ShaderHasError(shader), "Ghost Fresnel transparency shader imports and compiles");
                    var env = game.GetComponent<ArenaBuilder>().Environment;
                    Check(env.Find("Central Relay/Second Floor Layout") != null, "Central building contains the new second-floor layout");
                    var path = new NavMeshPath();
                    foreach (var point in new[] { new Vector3(3, 3.24f, .5f), new Vector3(0, 3.24f, -6) })
                        Check(NavMesh.SamplePosition(point, out var sample, .5f, NavMesh.AllAreas) && sample.position.y > 3.1f &&
                            NavMesh.CalculatePath(ArenaBuilder.PlayerSpawn, sample.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete,
                            "NavMesh route reaches upper room or balcony " + point);
                    int count = env.GetComponentsInChildren<Transform>(true).Length;
                    Check(!game.GetComponent<ArenaBuilder>().EnsureLayoutUpgrades() && env.GetComponentsInChildren<Transform>(true).Length == count,
                        "Repeated layout upgrade does not duplicate second floor or stairs");
                    until = Time.time + .2f; phase = 1;
                }
                else if (phase == 1)
                {
                    if (Time.time < until) return;
                    Check(game.Player.PlanarSpeed < .01f && game.Weapon.CurrentSpreadAngle == 0, "Standing rifle has no movement spread");
                    var forward = game.Player.View.transform.forward;
                    game.Weapon.CanFire = true;
                    Check(game.Weapon.TryShoot() && Vector3.Angle(forward, game.Weapon.LastShotDirection) < .02f,
                        "Standing hitscan stays aligned to camera centre");
                    Check(game.Player.RecoilOffset.y > .4f && game.Player.RecoilOffset.y < .7f && Mathf.Abs(game.Player.RecoilOffset.x) < .15f,
                        "Actual rifle shot gives a small bounded recoil kick");
                    game.Weapon.CanFire = false;
                    Keys(Key.W, Key.LeftShift); until = Time.time + .35f; phase = 2;
                }
                else if (phase == 2)
                {
                    if (Time.time < until) return;
                    Check(game.Player.PlanarSpeed > 7.5f && game.Weapon.CurrentSpreadAngle > .4f && game.Weapon.CurrentSpreadAngle <= .61f,
                        "Actual sprint input produces mild speed-based spread capped at 0.6 degrees");
                    var forward = game.Player.View.transform.forward;
                    game.Weapon.CanFire = true;
                    Check(game.Weapon.TryShoot() && game.Weapon.LastShotSpreadAngle > .4f &&
                        Vector3.Angle(forward, game.Weapon.LastShotDirection) <= game.Weapon.LastShotSpreadAngle + .03f,
                        "Moving shot uses a ray within its configured cone");
                    float max = 0;
                    var samplingForward = game.Player.View.transform.forward;
                    for (int i = 0; i < 32; i++)
                    {
                        var disk = new Vector2(Mathf.Cos(i), Mathf.Sin(i));
                        max = Mathf.Max(max, Vector3.Angle(samplingForward, WeaponSpread.Direction(game.Player.View.transform, .6f, disk)));
                    }
                    Check(max > .5f && max <= .63f, "Spread sampling reaches but never exceeds the small cone edge");
                    var rifle = WeaponCatalog.Get(WeaponKind.Rifle);
                    Check(WeaponSpread.Angle(rifle, 5, false, false) < WeaponSpread.Angle(rifle, 8, false, false) &&
                        WeaponSpread.Angle(rifle, 5, true, false) < WeaponSpread.Angle(rifle, 5, false, false), "Walking and crouching remain more accurate than sprinting");
                    Check(WeaponSpread.Angle(WeaponCatalog.Get(WeaponKind.Sniper), 8, false, true) < .25f &&
                        WeaponSpread.Angle(WeaponCatalog.Get(WeaponKind.Knife), 8, false, false) == 0, "Scope reduces movement spread and melee remains unaffected");
                    game.Weapon.CanFire = false;
                    Keys(); until = Time.time + .25f; phase = 3;
                }
                else if (phase == 3)
                {
                    if (Time.time < until) return;
                    Check(game.Player.PlanarSpeed < .01f && game.Weapon.CurrentSpreadAngle == 0, "Stopping movement restores precise shots");
                    game.Player.Teleport(new Vector3(-7.3f, .04f, 2.5f), Vector3.right);
                    Keys(Key.W); until = Time.time + 1.55f; phase = 4;
                }
                else if (phase == 4)
                {
                    if (Time.time < until) return;
                    Check(game.Player.transform.position.y > 3.1f && game.Player.transform.position.y < 3.45f && game.Player.transform.position.x > -2,
                        "Real CharacterController walks up the interior stairs onto second floor");
                    Check(game.Player.View.transform.localPosition.y > 1.5f, "Upper-floor headroom preserves normal first-person view");
                    Keys(); game.StartRound(); game.Player.CanControl = false;
                    var ai = game.EnemyHealth.GetComponent<EnemyAI>(); ai.CombatEnabled = false;
                    game.Player.Teleport(new Vector3(-6, .04f, -2), Vector3.left);
                    game.EnemyHealth.GetComponent<NavMeshAgent>().Warp(new Vector3(-12, 0, -2));
                    var visual = game.EnemyHealth.GetComponent<EnemyPhaseVisual>();
                    Check(!visual.VisiblePhase && visual.OriginalsRestored, "AI starts with original opaque materials");
                    ai.CombatEnabled = true; game.EnemyHealth.TakeDamage(1);
                    until = Time.time + 8; phase = 5;
                }
                else if (phase == 5)
                {
                    var visual = game.EnemyHealth.GetComponent<EnemyPhaseVisual>();
                    if ((!game.EnemyAbility.IsTransiting || !visual.VisiblePhase) && Time.time < until) return;
                    Check(game.EnemyAbility.IsTransiting && visual.VisiblePhase && game.EnemyHealth.IsPhased, "AI transit visibly activates its ghost state");
                    bool ghost = true;
                    foreach (var renderer in game.EnemyHealth.GetComponentsInChildren<MeshRenderer>())
                        ghost &= renderer.sharedMaterial.shader.name == "PulseDuel/PhaseGhost";
                    Check(ghost && game.EnemyHealth.GetComponentInChildren<TrailRenderer>().emitting,
                        "Body and weapon use transparent Fresnel material with an active phase trail");
                    pausedEnemy = game.EnemyHealth.transform.position; game.TogglePause();
                    pauseUntil = EditorApplication.timeSinceStartup + .2; phase = 6;
                }
                else if (phase == 6)
                {
                    if (EditorApplication.timeSinceStartup < pauseUntil) return;
                    Check(game.EnemyHealth.GetComponent<EnemyPhaseVisual>().VisiblePhase && game.EnemyHealth.transform.position == pausedEnemy,
                        "Pause preserves the visible ghost without advancing transit");
                    game.TogglePause(); game.Player.CanControl = false; until = Time.time + 2; phase = 7;
                }
                else if (phase == 7)
                {
                    if (game.EnemyAbility.IsTransiting && Time.time < until) return;
                    Check(game.EnemyAbility.IsExitPhased && game.EnemyHealth.GetComponent<EnemyPhaseVisual>().VisiblePhase,
                        "Exit phase retains the same visible ghost appearance");
                    game.Player.Teleport(ArenaBuilder.PlayerSpawn, Vector3.forward); until = Time.time + 1.4f; phase = 8;
                }
                else
                {
                    if (Time.time < until) return;
                    var visual = game.EnemyHealth.GetComponent<EnemyPhaseVisual>();
                    Check(!game.EnemyHealth.IsPhased && !visual.VisiblePhase && visual.OriginalsRestored &&
                        !game.EnemyHealth.GetComponentInChildren<TrailRenderer>().emitting, "Phase expiry restores every original material and stops trail emission");
                    game.EnemyHealth.TakeDamage(1000); game.StartRound();
                    Check(UnityEngine.Object.FindObjectsByType<EnemyPhaseVisual>().Length == 1 &&
                        game.EnemyHealth.GetComponent<EnemyPhaseVisual>().OriginalsRestored && game.Player.RecoilOffset == Vector2.zero &&
                        game.Weapon.CurrentSpreadAngle == 0, "Round restart clears old ghost, recoil and spread state");
                    Finish(null);
                }
            }
            catch (Exception e) { Finish(e); }
        }
        static void Finish(Exception error)
        {
            EditorApplication.update -= Tick; SessionState.SetBool(Pending, false);
            if (keyboard != null) { InputSystem.RemoveDevice(keyboard); keyboard = null; }
            if (mouse != null) { InputSystem.RemoveDevice(mouse); mouse = null; }
            if (originalKeyboard != null && originalKeyboard.added) originalKeyboard.MakeCurrent();
            if (originalMouse != null && originalMouse.added) originalMouse.MakeCurrent();
            if (error != null) results.Add("FAIL: " + error);
            results.Add("RESULT: " + (error == null ? "PASS" : "FAIL"));
            Directory.CreateDirectory(".codex-checks"); File.WriteAllLines(".codex-checks/phase-spread-floor-checks.txt", results);
            if (error == null) Debug.Log("Phase / spread / second floor checks passed: " + (results.Count - 1)); else Debug.LogError(string.Join("\n", results));
            EditorApplication.isPlaying = false;
        }
    }
}
