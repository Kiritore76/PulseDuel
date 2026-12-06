using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace PulseDuel.Editor
{
    // 在真实 Play Mode 验证输入生命周期、选点、渐进移动和自动触发，不依赖手动按键。
    [InitializeOnLoad]
    public static class VoidPassageChecks
    {
        const string Pending = "PulseDuel.PassageChecks";
        static readonly List<string> results = new List<string>();
        static RoundManager game;
        static GameObject wall, blocker, ceiling;
        static int phase;
        static float wait, pausedProgress, pausedDuration;
        static double deadline, pauseUntil;
        static bool batch, configuredInput, previousBackground;
        static InputSettings.BackgroundBehavior previousInputBackground;
        static InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
        static Vector3 start, pausedPosition;
        static Keyboard testKeyboard, originalKeyboard;
        static Ray Aim => new Ray(start + Vector3.up * 1.5f, Vector3.forward);
        static VoidPassageChecks()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending, false))
                {
                    batch = SessionState.GetBool(Pending + ".Batch", false);
                    results.Clear(); phase = 0; deadline = EditorApplication.timeSinceStartup + 70;
                    EditorApplication.update += Tick;
                }
                if (state == PlayModeStateChange.ExitingPlayMode) EditorApplication.update -= Tick;
            };
        }
        [MenuItem("Pulse Duel/Run Void Passage Check")]
        public static void Run() => Begin(false);
        public static void RunBatch() => Begin(true);
        static void Begin(bool headless)
        {
            if (EditorApplication.isPlaying) return;
            PulseDuelSceneTool.CreateOrOpen();
            SessionState.SetBool(Pending, true); SessionState.SetBool(Pending + ".Batch", headless);
            EditorApplication.isPlaying = true;
        }
        static void Check(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); results.Add("PASS: " + message); }
        static void StopActors()
        {
            game.Player.CanControl = false;
            game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled = false;
        }
        static void FreshRound()
        {
            game.StartRound(); StopActors(); game.Player.Teleport(start, Vector3.forward);
        }
        static void OpenUp()
        {
            Check(game.Passage.BeginAim(Aim), "Hold begins aiming in fresh round");
            game.Passage.CycleDirection(); game.Passage.UpdateAim(Aim);
            Check(game.Passage.Direction == PassageDirection.Up && game.Passage.PreviewValid && game.Passage.PreviewExit.y > 2.9f,
                "Upward mode previews safe rooftop exit");
            Check(game.Passage.ReleaseAim(Aim), "Release creates upward passage");
            game.Player.Teleport(game.Passage.EntryFeet, Vector3.forward);
        }
        static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Passage tests timed out at phase " + phase);
                var passage = game != null ? game.Passage : null;
                if (phase == 0)
                {
                    game = UnityEngine.Object.FindAnyObjectByType<RoundManager>();
                    if (game == null || game.PlayerHealth == null) return;
                    game.SelectWeapon(WeaponKind.Rifle); StopActors(); passage = game.Passage;
                    previousInputBackground=InputSystem.settings.backgroundBehavior;
                    previousEditorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
                    previousBackground=Application.runInBackground; configuredInput=true;
                    InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    Application.runInBackground=true;
                    start = new Vector3(-31, .04f, -27); game.Player.Teleport(start, Vector3.forward);
                    var mat = game.GetComponent<ArenaBuilder>().MetalMaterial;
                    wall = ArenaBuilder.Box("Passage Test Wall", game.transform, new Vector3(-31, 1.5f, -23.5f), new Vector3(3, 3, 1), mat);
                    blocker = ArenaBuilder.Box("Blocked Exit", game.transform, new Vector3(-31, 1.5f, -22.3f), new Vector3(2, 3, 1), mat);
                    ceiling = ArenaBuilder.Box("Passage Test Ceiling", game.transform, new Vector3(-26, 2.5f, -28), new Vector3(3, .5f, 3), mat);
                    Physics.SyncTransforms();
                    var body = game.Player.GetComponent<CharacterController>();
                    Check(Enum.GetValues(typeof(PassageDirection)).Length==2 && passage.Direction==PassageDirection.Through,"Exactly two rift forms, direct through is the round default");
                    Check(!passage.TryOpen(new Ray(start + Vector3.up, Vector3.down)) && passage.CooldownRemaining == 0, "Unsafe floor cast fails without cooldown");
                    Check(!passage.TryOpen(new Ray(new Vector3(33, 1.5f, -28), Vector3.right)), "Outer arena boundary rejected");
                    Check(!passage.TryOpen(Aim), "Obstructed exit rejected"); blocker.SetActive(false);
                    wall.transform.localScale = new Vector3(3, 3, 6);
                    Check(!passage.TryOpen(Aim), "Wall exceeding thickness limit rejected"); wall.transform.localScale = new Vector3(3, 3, 1);
                    var angled = new Ray(start + Vector3.up * 1.3f, new Vector3(.18f, .1f, 1).normalized);
                    Check(PassagePlacementSolver.Solve(angled, PassageDirection.Through, body, 12, 4, out var oblique, out _) &&
                        Mathf.Abs(oblique.ExitSurface.x-oblique.EntrySurface.x)<.01f, "Direct form exits straight through wall normal regardless of aim angle");
                    Check(PassagePlacementSolver.Solve(new Ray(new Vector3(-26, 1, -28), Vector3.up), PassageDirection.Through, body, 12, 4, out var vertical, out _) &&
                        vertical.ExitFeet.y > 2.7f && vertical.ExitNormal.y > .9f, "Ceiling cast resolves upward passage onto top surface");
                    Check(passage.BeginAim(Aim) && passage.IsAiming && passage.PreviewValid && !passage.Active && passage.CooldownRemaining == 0,
                        "Holding Q previews without creating portals or consuming cooldown");
                    Check(!game.Weapon.CanFire && !game.Weapon.TryShoot() && !game.Weapon.TryReload(), "Aiming suppresses weapon fire and reload");
                    passage.CycleDirection(); passage.UpdateAim(Aim);
                    Check(passage.Direction == PassageDirection.Up && passage.PreviewValid && passage.PreviewExit.y > 2.9f, "E switches directly to upward rooftop preview");
                    var forms=UnityEngine.Object.FindObjectsByType<PassageVisual>();bool allUp=forms.Length==2;
                    foreach(var visual in forms)allUp&=visual.Mode==PassageDirection.Up && visual.GetComponentsInChildren<LineRenderer>().Length==2;
                    Check(allUp,"Upward preview has its own form and double upward chevrons");
                    passage.CycleDirection(); Check(passage.Direction == PassageDirection.Through, "Two-form cycle wraps directly back to through");
                    passage.CancelAim(); Check(!passage.IsAiming && !passage.Active && passage.CooldownRemaining == 0 && game.Weapon.CanFire, "Cancel clears preview and restores weapon without cooldown");
                    passage.BeginAim(Aim); game.TogglePause();
                    Check(!passage.IsAiming && !passage.ReleaseAim(Aim), "Pause cancels held ability without delayed cast");
                    game.TogglePause(); StopActors();
                    passage.BeginAim(Aim); Check(passage.ReleaseAim(Aim) && !passage.IsAiming && passage.Active, "Release Q creates valid portal pair");
                    Check(passage.CooldownRemaining > 14 && !passage.BeginAim(Aim), "Q cooldown blocks new hold immediately after casting");
                    var shader = Resources.Load<Shader>("VoidPassage");
                    Check(shader != null && shader.isSupported && !ShaderUtil.ShaderHasError(shader), "Portal and preview shader compiles");
                    Check(UnityEngine.Object.FindObjectsByType<PassageVisual>().Length == 2, "Preview is removed leaving exactly two active surfaces");
                    wait = Time.time + .35f; phase = 1;
                }
                else if (phase == 1)
                {
                    if (Time.time < wait) return;
                    Check(!passage.IsTransiting && !passage.TryTraverse(), "Distant player does not enter passage");
                    game.Player.Teleport(passage.EntryFeet, Vector3.forward);
                    wait = Time.time + .35f; phase = 2;
                }
                else if (phase == 2)
                {
                    if (Time.time < wait) return;
                    Check(passage.IsTransiting && passage.TransitProgress > .1f && passage.TransitProgress < .8f, "Proximity automatically starts a timed traversal without E");
                    Check(Vector3.Distance(game.Player.transform.position, passage.ExitFeet) > .2f && Vector3.Distance(game.Player.transform.position, passage.EntryFeet) > .05f,
                        "Player moves gradually between endpoints rather than teleporting instantly");
                    Check(!game.Player.GetComponent<CharacterController>().enabled && !game.Weapon.TryShoot(), "Transit disables ordinary collision movement and shooting");
                    float durability = game.PlayerHealth.TotalDurability; game.PlayerHealth.TakeDamage(30);
                    Check(game.PlayerHealth.IsPhased && game.PlayerHealth.TotalDurability == durability, "Player is phased only during traversal");
                    Check(game.Player.View.transform.localPosition.y > 1.5f && passage.TransitFlash > .2f, "Transit preserves eye height and provides smooth screen feedback");
                    pausedPosition = game.Player.transform.position; pausedProgress = passage.TransitProgress; pausedDuration = passage.Remaining;
                    game.TogglePause(); pauseUntil = EditorApplication.timeSinceStartup + .2; phase = 3;
                }
                else if (phase == 3)
                {
                    if (EditorApplication.timeSinceStartup < pauseUntil) return;
                    Check(game.Player.transform.position == pausedPosition && Mathf.Approximately(passage.TransitProgress, pausedProgress) && Mathf.Approximately(passage.Remaining, pausedDuration),
                        "Pause freezes transit movement, progress and portal duration");
                    Check(!passage.TryTraverse(), "Pause prevents starting another traversal");
                    game.TogglePause(); StopActors(); wait = Time.time + .9f; phase = 4;
                }
                else if (phase == 4)
                {
                    if (Time.time < wait) return;
                    Check(!passage.IsTransiting && Vector3.Distance(game.Player.transform.position, passage.ExitFeet) < .05f, "Timed transit arrives at safe exit");
                    Check(game.Player.GetComponent<CharacterController>().enabled && passage.IsExitPhased && game.PlayerHealth.IsPhased && !game.Weapon.CanFire,
                        "Arrival restores physical movement but retains a brief exit phase and weapon lock");
                    float before = game.PlayerHealth.TotalDurability; game.PlayerHealth.TakeDamage(50);
                    Check(game.PlayerHealth.TotalDurability == before && !passage.BeginAim(Aim) && !game.Weapon.TryReload(), "Exit phase prevents damage and offensive actions");
                    var beforeMove = game.Player.transform.position;
                    game.Player.GetComponent<CharacterController>().Move(Vector3.right * .2f);
                    Check(Vector3.Distance(beforeMove, game.Player.transform.position) > .1f && passage.IsExitPhased,
                        "Player can physically move while exit phase remains active");
                    pausedProgress = passage.ExitPhaseRemaining; pausedPosition = game.Player.transform.position;
                    game.TogglePause(); pauseUntil = EditorApplication.timeSinceStartup + .2; phase = 41;
                }
                else if (phase == 41)
                {
                    if (EditorApplication.timeSinceStartup < pauseUntil) return;
                    Check(Mathf.Approximately(pausedProgress, passage.ExitPhaseRemaining) && game.Player.transform.position == pausedPosition,
                        "Pause freezes exit phase duration across frames");
                    game.TogglePause(); StopActors();
                    Check(passage.ArrivalCooldownRemaining > .5f && !passage.TryTraverse(), "Arrival has a separate traversal cooldown");
                    wait = Time.time + 1.65f; phase = 5;
                }
                else if (phase == 5)
                {
                    if (Time.time < wait) return;
                    Check(!passage.IsTransiting && !passage.TryTraverse() && passage.ArrivalCooldownRemaining == 0, "Remaining in exit does not cause repeated teleport loops after cooldown");
                    Check(!passage.IsExitPhased && !game.PlayerHealth.IsPhased && game.Weapon.CanFire, "Exit phase expires automatically and restores vulnerability and weapons");
                    game.Player.Teleport(passage.ExitFeet + Vector3.forward * 2, Vector3.forward);
                    wait = Time.time + .08f; phase = 6;
                }
                else if (phase == 6)
                {
                    if (Time.time < wait) return;
                    blocker.transform.position = passage.EntryFeet + Vector3.up; blocker.SetActive(true); Physics.SyncTransforms();
                    game.Player.Teleport(passage.ExitFeet, Vector3.forward);
                    Check(!passage.TryTraverse(), "Returning to rift with blocked destination does not start transit");
                    blocker.SetActive(false); wait = Time.time + .35f; phase = 7;
                }
                else if (phase == 7)
                {
                    if (Time.time < wait) return;
                    Check(passage.IsTransiting, "Leaving and approaching again rearms automatic reverse traversal");
                    wait = Time.time + .9f; phase = 8;
                }
                else if (phase == 8)
                {
                    if (Time.time < wait) return;
                    Check(!passage.IsTransiting && Vector3.Distance(game.Player.transform.position, passage.EntryFeet) < .05f, "Reverse timed traversal returns to original side");
                    wait = Time.time + 1.3f; phase = 80;
                }
                else if (phase == 80)
                {
                    if (Time.time < wait) return;
                    game.PlayerHealth.TakeDamage(1000);
                    Check(!passage.Active && !passage.TryTraverse(), "Death closes passage and prevents new traversal");
                    FreshRound(); passage = game.Passage;
                    Check(!passage.Active && !passage.IsTransiting && passage.CooldownRemaining == 0, "Round restart resets all ability state");
                    OpenUp(); wait = Time.time + .5f; phase = 9;
                }
                else if (phase == 9)
                {
                    if (Time.time < wait) return;
                    Check(passage.IsTransiting && game.Player.transform.position.y > .04f, "Upward traversal visibly climbs during transit");
                    blocker.transform.position = passage.ExitFeet + Vector3.up; blocker.SetActive(true); Physics.SyncTransforms();
                    wait = Time.time + .9f; phase = 10;
                }
                else if (phase == 10)
                {
                    if (Time.time < wait) return;
                    Check(!passage.IsTransiting && game.Player.transform.position.y < .1f && game.Player.GetComponent<CharacterController>().enabled,
                        "Exit blocked during travel safely returns player to entry with collision restored");
                    blocker.SetActive(false); FreshRound(); OpenUp(); wait = Time.time + .5f; phase = 11;
                }
                else if (phase == 11)
                {
                    if (Time.time < wait) return;
                    Check(passage.IsTransiting, "Second upward passage starts normally");
                    game.ShowWeaponSelection();
                    Check(!passage.IsTransiting && !passage.IsExitPhased && !passage.Active && !game.PlayerHealth.IsPhased && game.Player.GetComponent<CharacterController>().enabled,
                        "Round end cancels in-flight traversal and restores a safe actor");
                    FreshRound(); OpenUp(); wait = Time.time + 1.5f; phase = 12;
                }
                else if (phase == 12)
                {
                    if (Time.time < wait) return;
                    Check(!passage.IsTransiting && game.Player.transform.position.y > 2.9f && Vector3.Distance(game.Player.transform.position, passage.ExitFeet) < .05f,
                        "Upward passage completes onto rooftop with upright camera");
                    wait = Time.time + passage.Remaining + .2f; phase = 13;
                }
                else if (phase == 13)
                {
                    if (Time.time < wait) return;
                    Check(!passage.Active && UnityEngine.Object.FindObjectsByType<PassageVisual>().Length == 0, "Expiration removes both portals and all previews");
                    Check(passage.CooldownRemaining > 0 && !passage.TryTraverse(), "Portal expiration preserves ability cooldown");
                    FreshRound();
                    originalKeyboard = Keyboard.current;
                    testKeyboard = InputSystem.AddDevice<Keyboard>("Void Passage Input Check"); testKeyboard.MakeCurrent();
                    InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.Q));
                    wait = Time.time + .15f; phase = 14;
                }
                else if (phase == 14)
                {
                    if (Time.time < wait) return;
                    Check(passage.IsAiming && !passage.Active && passage.CooldownRemaining == 0, "Actual Input System Q-down enters hold preview without casting");
                    InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.Q, Key.E));
                    wait = Time.time + .15f; phase = 15;
                }
                else if (phase == 15)
                {
                    if (Time.time < wait) return;
                    Check(passage.IsAiming && passage.Direction == PassageDirection.Up, "Actual Input System E-down cycles direction while Q remains held");
                    InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.Q));
                    wait = Time.time + .15f; phase = 16;
                }
                else if (phase == 16)
                {
                    if (Time.time < wait) return;
                    Check(passage.IsAiming && passage.Direction == PassageDirection.Up, "Held Q maintains aiming across frames and E-release does not cycle twice");
                    InputSystem.QueueStateEvent(testKeyboard, new KeyboardState());
                    wait = Time.time + .15f; phase = 17;
                }
                else if (phase == 17)
                {
                    if (Time.time < wait) return;
                    Check(!passage.IsAiming && passage.Active && passage.CooldownRemaining > 14, "Actual Input System Q-release casts once and starts cooldown");
                    Finish(true);
                }
            }
            catch (Exception e) { results.Add(e.ToString()); Finish(false); }
        }
        static void Finish(bool success)
        {
EditorApplication.update -= Tick; SessionState.SetBool(Pending, false);
            if(configuredInput)
            {
                InputSystem.settings.backgroundBehavior=previousInputBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode=previousEditorInput;
                Application.runInBackground=previousBackground; configuredInput=false;
            }
            if (testKeyboard != null) { InputSystem.RemoveDevice(testKeyboard); testKeyboard = null; }
            if (originalKeyboard != null && originalKeyboard.added) originalKeyboard.MakeCurrent();
            Directory.CreateDirectory(".codex-checks"); results.Add("RESULT: " + (success ? "PASS" : "FAIL"));
            File.WriteAllLines(".codex-checks/void-passage-checks.txt", results);
            if (wall != null) UnityEngine.Object.Destroy(wall);
            if (blocker != null) UnityEngine.Object.Destroy(blocker);
            if (ceiling != null) UnityEngine.Object.Destroy(ceiling);
            if (success) Debug.Log("Void Passage checks passed: " + (results.Count - 1)); else Debug.LogError(string.Join("\n", results));
            EditorApplication.isPlaying = false;
            if (batch) EditorApplication.delayCall += () => EditorApplication.Exit(success ? 0 : 1);
        }
    }
}
