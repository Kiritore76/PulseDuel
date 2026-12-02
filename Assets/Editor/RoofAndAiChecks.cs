using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace PulseDuel.Editor
{
    [InitializeOnLoad]
    public static class RoofAndAiChecks
    {
        const string Pending = "PulseDuel.RoofAndAi";
        static readonly List<string> results = new List<string>();
        static RoundManager game;
        static int phase;
        static float until, minEye, maxEye, previousTint, maxTintStep, savedCharge, savedProgress;
        static Vector3 savedPosition, initialEnemy;
        static double deadline, pauseUntil;
        static int savedAmmo;
        static RoofAndAiChecks()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending, false))
                { phase = 0; results.Clear(); deadline = EditorApplication.timeSinceStartup + 65; EditorApplication.update += Tick; }
                if (state == PlayModeStateChange.ExitingPlayMode) EditorApplication.update -= Tick;
            };
        }
        [MenuItem("Pulse Duel/Run Roof UI and AI Check")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) return;
            PulseDuelSceneTool.CreateOrOpen(); SessionState.SetBool(Pending, true); EditorApplication.isPlaying = true;
        }
        static void Check(bool condition, string label)
        { if (!condition) throw new InvalidOperationException(label); results.Add("PASS: " + label); }
        static void Fresh()
        {
            game.StartRound(); game.Player.CanControl = false;
            game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled = false;
        }
        static void SetupEnemy(Vector3 enemy, Vector3 player)
        {
            Fresh(); game.Player.Teleport(player, Vector3.right);
            game.EnemyHealth.GetComponent<NavMeshAgent>().Warp(enemy);
            game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled = true;
            game.EnemyHealth.TakeDamage(1); Physics.SyncTransforms();
            savedAmmo = game.EnemyHealth.GetComponent<EnemyAI>().Ammo;
            initialEnemy = game.EnemyHealth.transform.position;
        }
        static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Roof / UI / AI check timed out at phase " + phase);
                if (phase == 0)
                {
                    game = UnityEngine.Object.FindAnyObjectByType<RoundManager>();
                    if (game == null || game.PlayerHealth == null) return;
                    game.SelectWeapon(WeaponKind.Rifle); game.Player.CanControl = false;
                    game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled = false;
                    var env = game.GetComponent<ArenaBuilder>().Environment;
                    foreach (var name in new[] { "Central Relay", "West Hangar", "East Hangar" })
                    {
                        var group = env.Find(name);
                        float roof = group.Find("Roof Slab").GetComponent<Collider>().bounds.max.y;
                        float wall = group.Find("West Shell").GetComponent<Collider>().bounds.max.y;
                        Check(roof > wall + .05f, "Roof surface is separated from coplanar wall tops: " + name);
                    }
                    var ray = new Ray(new Vector3(-12, 1.6f, 0), Vector3.right);
                    var body = game.Player.GetComponent<CharacterController>();
                    Check(PassagePlacementSolver.Solve(ray, PassageDirection.Up, body, 12, 4, out var placement, out _) &&
                        placement.ExitFeet.x > -9.3f && PassagePlacementSolver.StableSupport(placement.ExitFeet, new PassageShape(body)),
                        "Upward exit is inset from ledge with four stable support samples");
                    game.Player.Teleport(new Vector3(-12, .04f, 0), Vector3.right);
                    var hud = game.GetComponentInChildren<AbilityHud>(true); hud.Refresh();
                    Check(hud.DisplayedCharge == 1 && hud.GetComponentsInChildren<Text>(true).Length == 1 && hud.GetComponentInChildren<Text>(true).text == "Q",
                        "Q slot uses graphical charge ring with only a static key label");
                    var ringTexture = hud.transform.Find("Q Charge Ring").GetComponent<Image>().sprite.texture;
                    Check(ringTexture.GetPixel(0, 0).a < .01f && ringTexture.GetPixel(86, 48).a > .9f,
                        "Q ring texture has transparent corners and an opaque visible ring");
                    game.Passage.BeginAim(ray); game.Passage.CycleDirection(); game.Passage.CycleDirection(); game.Passage.UpdateAim(ray);
                    Check(game.Passage.ReleaseAim(ray), "Roof passage casts successfully");
                    hud.Refresh(); Check(hud.DisplayedCharge < .01f && !game.Passage.Hint.Contains("Q CD"), "Casting empties graphical charge and removes textual CD countdown");
                    game.Player.Teleport(game.Passage.EntryFeet, Vector3.right);
                    game.Player.CanControl = true; until = Time.time + 1.6f; phase = 1;
                }
                else if (phase == 1)
                {
                    if (Time.time < until) return;
                    Check(!game.Passage.IsTransiting && game.Player.transform.position.y > 5 && game.Player.View.transform.localPosition.y > 1.55f,
                        "Real CharacterController arrives on roof with standing camera");
                    minEye = maxEye = game.Player.View.transform.position.y;
                    previousTint = game.Passage.TransitFlash; maxTintStep = 0;
                    until = Time.time + 1.6f; phase = 2;
                }
                else if (phase == 2)
                {
                    float eye = game.Player.View.transform.position.y;
                    minEye = Mathf.Min(minEye, eye); maxEye = Mathf.Max(maxEye, eye);
                    maxTintStep = Mathf.Max(maxTintStep, Mathf.Abs(game.Passage.TransitFlash - previousTint)); previousTint = game.Passage.TransitFlash;
                    if (Time.time < until) return;
                    Check(maxEye - minEye < .06f && game.Player.transform.position.y > 5 && !game.Passage.IsTransiting,
                        "Roof camera remains stable under live gravity without repeated transit");
                    Check(maxTintStep < .15f, "Exit screen tint fades without repeated brightness jumps");
                    var hud = game.GetComponentInChildren<AbilityHud>(true); hud.Refresh(); savedCharge = hud.DisplayedCharge;
                    Check(savedCharge > .1f && savedCharge < .4f, "Q radial charge advances visually over game time");
                    game.TogglePause(); pauseUntil = EditorApplication.timeSinceStartup + .2; phase = 3;
                }
                else if (phase == 3)
                {
                    if (EditorApplication.timeSinceStartup < pauseUntil) return;
                    var hud = game.GetComponentInChildren<AbilityHud>(true); hud.Refresh();
                    Check(Mathf.Approximately(hud.DisplayedCharge, savedCharge), "Pause freezes graphical Q charge");
                    game.TogglePause();
                    SetupEnemy(new Vector3(-12, 0, -2), new Vector3(-6, .04f, -2));
                    Check(game.EnemyAbility.TryFindPlan(out var plan) && plan.ExitFeet.x > -9 && plan.ExitFeet.y < 1,
                        "AI plans a useful wall shortcut to an already detected target");
                    until = Time.time + 8; phase = 4;
                }
                else if (phase == 4)
                {
                    if (game.EnemyAbility.CastCount == 0 && Time.time < until) return;
                    Check(game.EnemyAbility.CastCount == 1 && game.EnemyAbility.IsTransiting && game.EnemyAbility.CooldownRemaining > 14,
                        "AI autonomously approaches, winds up and casts Q with cooldown");
                    Check(game.EnemyHealth.IsPhased && !game.EnemyHealth.GetComponent<CapsuleCollider>().enabled &&
                        game.EnemyHealth.GetComponent<EnemyAI>().Ammo == savedAmmo, "AI traversal phases body and suppresses attacks");
                    float durability = game.EnemyHealth.TotalDurability; game.EnemyHealth.TakeDamage(50);
                    Check(game.EnemyHealth.TotalDurability == durability, "AI is protected during Q traversal");
                    savedPosition = game.EnemyHealth.transform.position; savedProgress = game.EnemyAbility.TransitProgress;
                    game.TogglePause(); pauseUntil = EditorApplication.timeSinceStartup + .2; phase = 5;
                }
                else if (phase == 5)
                {
                    if (EditorApplication.timeSinceStartup < pauseUntil) return;
                    Check(game.EnemyAbility.IsTransiting && game.EnemyHealth.transform.position == savedPosition &&
                        Mathf.Approximately(game.EnemyAbility.TransitProgress, savedProgress), "Pause preserves in-flight AI Q and freezes its progress");
                    game.TogglePause(); game.Player.CanControl = false; until = Time.time + .3f; phase = 6;
                }
                else if (phase == 6)
                {
                    if (Time.time < until) return;
                    Check(game.EnemyAbility.IsTransiting && Vector3.Distance(savedPosition, game.EnemyHealth.transform.position) > .1f,
                        "AI Q moves gradually across the wall");
                    until = Time.time + 2; phase = 7;
                }
                else if (phase == 7)
                {
                    if (game.EnemyAbility.IsTransiting && Time.time < until) return;
                    Check(!game.EnemyAbility.IsTransiting && game.EnemyAbility.IsExitPhased && game.EnemyHealth.transform.position.x > -9 &&
                        game.EnemyHealth.GetComponent<NavMeshAgent>().isOnNavMesh && game.EnemyHealth.GetComponent<CapsuleCollider>().enabled,
                        "AI exits into room, restores navigation/collision and retains exit phase");
                    Check(!game.EnemyAbility.TryFindPlan(out _) && game.EnemyHealth.GetComponent<EnemyAI>().Ammo == savedAmmo,
                        "AI cannot recast or shoot during exit phase");
                    game.Player.Teleport(ArenaBuilder.PlayerSpawn, Vector3.forward); until = Time.time + 1.4f; phase = 8;
                }
                else if (phase == 8)
                {
                    if (Time.time < until) return;
                    Check(!game.EnemyHealth.IsPhased && game.EnemyAbility.CooldownRemaining > 10, "AI exit phase ends while Q stays on cooldown");
                    game.EnemyHealth.TakeDamage(1000);
                    Check(game.State == GameState.Victory && !game.EnemyAbility.ControlsMovement, "AI death cancels skill ownership cleanly");
                    SetupEnemy(new Vector3(-12, 0, 3), new Vector3(-6, 5.1f, 3));
                    Check(game.EnemyAbility.CooldownRemaining == 0 && game.EnemyAbility.TryFindPlan(out var plan) && plan.ExitFeet.y > 5,
                        "Fresh AI can plan upward Q to chase a rooftop player");
                    until = Time.time + 8; phase = 9;
                }
                else if (phase == 9)
                {
                    if ((game.EnemyAbility.CastCount == 0 || game.EnemyAbility.IsTransiting) && Time.time < until) return;
                    Check(game.EnemyAbility.CastCount == 1 && game.EnemyHealth.transform.position.y > 5 &&
                        game.EnemyHealth.GetComponent<NavMeshAgent>().isOnNavMesh, "AI autonomously uses upward Q and lands on roof NavMesh");
                    minEye = game.EnemyHealth.transform.position.y; until = Time.time + 1.5f; phase = 10;
                }
                else
                {
                    minEye = Mathf.Min(minEye, game.EnemyHealth.transform.position.y);
                    if (Time.time < until) return;
                    Check(minEye > 4.95f && !game.EnemyAbility.IsTransiting, "AI remains stable on roof after ordinary navigation resumes");
                    Finish(null);
                }
            }
            catch (Exception e) { Finish(e); }
        }
        static void Finish(Exception error)
        {
            EditorApplication.update -= Tick; SessionState.SetBool(Pending, false);
            if (error != null) results.Add("FAIL: " + error);
            results.Add("RESULT: " + (error == null ? "PASS" : "FAIL"));
            Directory.CreateDirectory(".codex-checks"); File.WriteAllLines(".codex-checks/roof-ui-ai-checks.txt", results);
            if (error == null) Debug.Log("Roof / UI / AI checks passed: " + (results.Count - 1)); else Debug.LogError(string.Join("\n", results));
            EditorApplication.isPlaying = false;
        }
    }
}

