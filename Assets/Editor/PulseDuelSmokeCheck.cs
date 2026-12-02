using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace PulseDuel.Editor
{
    // 在真实 Play Mode 中检查物理、寻路、计时与生命周期，不进入游戏构建。
    [InitializeOnLoad]
    public static class PulseDuelSmokeCheck
    {
        const string Pending = "PulseDuel.SmokeCheck";
        static RoundManager game;
        static readonly List<string> results = new List<string>();
        static int phase;
        static float waitUntil;
        static double deadline;
        static float originalEye;
        static double pauseUntil;
        static Vector3 originalEnemyPosition;
        static Health armorProbe;
        static int armorBreaks;
        static float armorBeforePause;
        static Vector2 recoilBeforePause;
        static PulseDuelSmokeCheck()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending, false))
                {
                    results.Clear(); phase = -4; deadline = EditorApplication.timeSinceStartup + 55;
                    EditorApplication.update += Tick;
                }
                if (state == PlayModeStateChange.ExitingPlayMode) EditorApplication.update -= Tick;
            };
        }
        [MenuItem("Pulse Duel/Run Play Mode Smoke Check")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop Play Mode before running the smoke check."); return; }
            PulseDuelSceneTool.CreateOrOpen();
            SessionState.SetBool(Pending, true);
            EditorApplication.isPlaying = true;
        }
        static void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException(label);
            results.Add("PASS: " + label);
        }
        static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Play Mode smoke check timed out at phase " + phase);
                if (phase == -4)
                {
                    game = UnityEngine.Object.FindAnyObjectByType<RoundManager>();
                    if (game == null || game.PlayerHealth == null) return;
                    game.SelectWeapon(WeaponKind.Rifle);
                    game.Player.CanControl = false;
                    game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled = false;
                    var probe = new GameObject("Armor Recharge Test"); probe.transform.SetParent(game.transform);
                    armorProbe = probe.AddComponent<Health>(); var shield = probe.AddComponent<Armor>();
                    armorBreaks = 0; shield.Broken += () => armorBreaks++;
                    armorProbe.TakeDamage(25);
                    Check(armorProbe.Current == 100 && shield.Current == 75, "Armor absorbs damage before health");
                    armorProbe.TakeDamage(90);
                    Check(shield.Current == 0 && armorProbe.Current == 85 && armorBreaks == 1,
                        "Armor overflow reaches health and break event occurs once");
                    armorProbe.TakeDamage(5);
                    Check(armorProbe.Current == 80 && armorBreaks == 1 && shield.DelayRemaining > 3.9f,
                        "Damage with broken armor restarts recharge delay without repeated break events");
                    for (int i = 0; i < 30; i++) game.Player.AddRecoil(.45f, .08f);
                    Check(game.Player.RecoilOffset.y <= 2.5f && game.Player.RecoilOffset.x <= .45f && game.Player.RecoilOffset.y > 0,
                        "Recoil stays within small vertical and horizontal limits");
                    originalEye = game.Player.View.transform.localPosition.y;
                    Check(game.Player.SetCrouching(true) && Mathf.Approximately(game.Player.View.transform.localPosition.y, originalEye),
                        "Crouch changes collision immediately without snapping the camera");
                    waitUntil = Time.time + .35f; phase = -3;
                }
                else if (phase == -3)
                {
                    if (Time.time < waitUntil) return;
                    Check(game.Player.View.transform.localPosition.y < .95f && game.Player.View.transform.localPosition.y > .8f,
                        "Camera settles smoothly to crouched eye height");
                    originalEye = game.Player.View.transform.localPosition.y;
                    recoilBeforePause = game.Player.RecoilOffset;
                    game.TogglePause();
                    game.Player.SetCrouching(false);
                    pauseUntil = EditorApplication.timeSinceStartup + .12; phase = -2;
                }
                else if (phase == -2)
                {
                    if (EditorApplication.timeSinceStartup < pauseUntil) return;
                    Check(Mathf.Approximately(game.Player.View.transform.localPosition.y, originalEye),
                        "Pause freezes camera height transition");
                    Check(game.Player.RecoilOffset == recoilBeforePause, "Pause freezes recoil recovery");
                    game.TogglePause(); game.Player.CanControl = false;
                    game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled = false;
                    game.EnemyHealth.GetComponent<EnemyAI>().StopMoving();
                    waitUntil = Time.time + .35f; phase = -1;
                }
                else if (phase == -1)
                {
                    if (Time.time < waitUntil) return;
                    Check(game.Player.View.transform.localPosition.y > 1.55f && game.Player.View.transform.localPosition.y <= 1.601f,
                        "Standing transition settles without overshoot");
                    Check(game.Player.RecoilOffset.magnitude < .05f, "Recoil gently returns to aim after firing stops");
                    game.Player.SetCrouching(true);
                    TeleportPlayer(new Vector3(0, .01f, -12));
                    waitUntil = Time.time + .1f; phase = -5;
                }
                else if (phase == -5)
                {
                    if (Time.time < waitUntil) return;
                    Check(game.Player.View.transform.position.y < 1.15f,
                        "Transitioning camera stays below low passage ceiling");
                    Check(armorProbe.Shield.Current == 0, "Armor does not recharge during initial damage cooldown");
                    waitUntil = Time.time + 4.2f; phase = -6;
                }
                else if (phase == -6)
                {
                    if (Time.time < waitUntil) return;
                    Check(armorProbe.Shield.Current > 0 && armorProbe.Shield.Current < 60 && armorProbe.Current == 80,
                        "Armor gradually regenerates after delay while health stays damaged");
                    armorProbe.TakeDamage(1);
                    Check(armorProbe.Shield.DelayRemaining > 3.9f && !armorProbe.Shield.IsRecharging,
                        "A new hit interrupts ongoing armor regeneration");
                    armorBeforePause = armorProbe.Shield.Current;
                    game.TogglePause(); pauseUntil = EditorApplication.timeSinceStartup + .15; phase = -7;
                }
                else if (phase == -7)
                {
                    if (EditorApplication.timeSinceStartup < pauseUntil) return;
                    Check(Mathf.Approximately(armorBeforePause, armorProbe.Shield.Current) && armorProbe.Shield.DelayRemaining > 3.9f,
                        "Pause freezes armor and its recharge timer");
                    game.TogglePause(); game.Player.CanControl = false;
                    game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled = false;
                    game.EnemyHealth.GetComponent<EnemyAI>().StopMoving();
                    armorProbe.TakeDamage(1000);
                    waitUntil = Time.time + 4.2f; phase = -8;
                }
                else if (phase == -8)
                {
                    if (Time.time < waitUntil) return;
                    Check(armorProbe.IsDead && armorProbe.Shield.Current == 0, "Dead actors never regenerate armor");
                    UnityEngine.Object.Destroy(armorProbe.gameObject); armorProbe = null;
                    game.ShowWeaponSelection(); phase = 0;
                }
                else if (phase == 0)
                {
                    game = UnityEngine.Object.FindAnyObjectByType<RoundManager>();
                    if (game == null || game.PlayerHealth == null) return;
                    Check(game.State == GameState.Selecting && !game.Weapon.CanFire && Time.timeScale == 0,
                        "Opening weapon selection prevents combat");
                    game.SelectWeapon(WeaponKind.Rifle);
                    Check(game.SetupError == null && game.State == GameState.Playing, "Round starts with valid navigation");
                    var feedback = CombatEffects.Feedback;
                    var shader = Resources.Load<Shader>("Feedback");
                    Check(shader != null && shader.isSupported && !ShaderUtil.ShaderHasError(shader) && feedback.ShaderReady,
                        "Feedback shader loads and compiles in Unity");
                    Check(feedback.Audio.ClipCount == 13 && feedback.Audio.GetClip(FeedbackSound.Rifle).samples > 0,
                        "Procedural feedback audio clips are generated");
                    int objectCount = feedback.GetComponentsInChildren<Transform>().Length;
                    for (int i = 0; i < 80; i++)
                    {
                        feedback.Tracer(Vector3.up, Vector3.up * 2, Color.cyan);
                        feedback.Impact(Vector3.up, Vector3.up, i % 2 == 0);
                    }
                    Check(feedback.GetComponentsInChildren<Transform>().Length == objectCount &&
                        feedback.GetComponentsInChildren<LineRenderer>().Length == RoundFeedback.TracerCapacity &&
                        feedback.GetComponentsInChildren<ParticleSystem>().Length == RoundFeedback.BurstCapacity,
                        "Burst and tracer pools remain bounded after 80 impacts");
                    Check(game.PlayerHealth.Current == 100 && game.EnemyHealth.Current == 100, "Both actors start at 100 HP");
                    Check(game.PlayerHealth.Shield.Current == 100 && game.EnemyHealth.Shield.Current == 100,
                        "Both actors start with identical 100 armor");
                    HitRegionChecks.Run(game, Check);
                    RiftworksChecks.Run(game, Check);
                    var rifle = WeaponCatalog.Get(WeaponKind.Rifle);
                    var smg = WeaponCatalog.Get(WeaponKind.Smg);
                    Check(Mathf.Approximately((Mathf.Ceil(200 / rifle.Damage) - 1) / rifle.Rate, 1.125f) &&
                        Mathf.Approximately((Mathf.Ceil(200 / smg.Damage) - 1) / smg.Rate, 1.25f),
                        "Full-armor rifle and SMG theoretical TTK are above one second");
                    var path = new NavMeshPath();
                    Check(NavMesh.CalculatePath(ArenaBuilder.EnemySpawn, ArenaBuilder.PlayerSpawn, NavMesh.AllAreas, path) &&
                        path.status == NavMeshPathStatus.PathComplete && path.corners.Length > 2, "Complete NavMesh route around cover");
                    foreach (var highPoint in new[] { ArenaBuilder.WestHighPoint, ArenaBuilder.EastHighPoint })
                    {
                        Check(NavMesh.SamplePosition(highPoint, out var high, .8f, NavMesh.AllAreas) && high.position.y > 1.7f &&
                            NavMesh.CalculatePath(ArenaBuilder.PlayerSpawn, high.position, NavMesh.AllAreas, path) &&
                            path.status == NavMeshPathStatus.PathComplete, "AI can reach elevated platform " + highPoint.x);
                    }
                    var delta = game.EnemyHealth.transform.position + Vector3.up * 1.4f - game.Player.View.transform.position;
                    Check(Physics.Raycast(game.Player.View.transform.position, delta.normalized, out var block, delta.magnitude,
                        Physics.DefaultRaycastLayers) && block.collider.GetComponentInParent<Health>() == null, "Cover blocks direct spawn-to-spawn shot");
                    var probe = new GameObject("Health Test");
                    probe.transform.SetParent(game.Player.transform.parent);
                    var health = probe.AddComponent<Health>(); int deaths = 0;
                    health.Died += () => deaths++;
                    for (int i = 0; i < 5; i++) health.TakeDamage(25);
                    Check(health.Current == 0 && deaths == 1, "Death event occurs once after four 25-damage hits");
                    game.Player.CanControl = false;
                    Check(game.Player.SetCrouching(true) && game.Player.GetComponent<CharacterController>().height < 1.1f,
                        "Crouch immediately lowers collision capsule");
                    TeleportPlayer(new Vector3(0, .01f, -12));
                    Check(!game.Player.SetCrouching(false) && game.Player.IsCrouching, "Low ceiling prevents standing up");
                    TeleportPlayer(ArenaBuilder.PlayerSpawn);
                    Check(game.Player.SetCrouching(false) && !game.Player.IsCrouching, "Player stands after leaving low passage");
                    Check(game.Weapon.TryShoot() && !game.Weapon.TryShoot() && game.Weapon.Ammo == 29, "Rate limit prevents a second immediate shot");
                    Check(!feedback.LastImpactWasEnemy && game.GetComponent<GameHud>().LastDamageShown == 0,
                        "Surface hit does not display enemy damage confirmation");
                    Check(game.Weapon.TryReload() && !game.Weapon.TryShoot() && game.Weapon.Reserve == 90, "Reload blocks shooting and delays ammo transfer");
                    game.TogglePause();
                    Check(game.State == GameState.Paused && Time.timeScale == 0 && !game.Weapon.CanFire, "Pause freezes combat and game time");
                    Check(feedback.Paused && feedback.Audio.Paused, "Pause freezes particle, tracer and audio feedback");
                    game.TogglePause();
                    game.Player.CanControl = false;
                    // 受伤唤醒 AI，即使初始出生点之间被掩体挡住。
                    originalEnemyPosition = game.EnemyHealth.transform.position;
                    game.EnemyHealth.TakeDamage(1);
                    waitUntil = Time.time + 2.3f; phase = 1;
                }
                else if (phase == 1)
                {
                    if (Time.time < waitUntil) return;
                    Check(game.Weapon.Ammo == 30 && game.Weapon.Reserve == 89 && !game.Weapon.IsReloading,
                        "Reload completes with conserved ammunition [ammo=" + game.Weapon.Ammo + ", reserve=" + game.Weapon.Reserve +
                        ", reloading=" + game.Weapon.IsReloading + ", canFire=" + game.Weapon.CanFire + ", state=" + game.State +
                        ", progress=" + game.Weapon.ReloadProgress + "]");
                    Check(Vector3.Distance(originalEnemyPosition, game.EnemyHealth.transform.position) > .2f, "Alerted AI actually moves along NavMesh");
                    Check(CombatEffects.Feedback.ActiveTracers == 0 && !game.EnemyHealth.GetComponent<EnemyHitFeedback>().IsFlashing,
                        "Transient tracers and enemy flash expire without changing health");
                    var ai = game.EnemyHealth.GetComponent<EnemyAI>(); ai.CombatEnabled = false; ai.StopMoving();
                    TeleportPlayer(new Vector3(-31, .04f, -27));
                    game.EnemyHealth.GetComponent<NavMeshAgent>().Warp(new Vector3(-31, 0, -22));
                    game.Player.View.transform.rotation = Quaternion.LookRotation(game.EnemyHealth.transform.position + Vector3.up * 1.3f - game.Player.View.transform.position);
                    Physics.SyncTransforms();
                    float before = game.EnemyHealth.TotalDurability;
                    Check(game.Weapon.TryShoot() && Mathf.Approximately(game.EnemyHealth.TotalDurability, before - 20), "Camera hitscan deals exactly 20 armor damage");
                    Check(game.EnemyHealth.GetComponent<EnemyHitFeedback>().IsFlashing && CombatEffects.Feedback.LastImpactWasEnemy &&
                        game.GetComponent<GameHud>().LastDamageShown == 20 && !game.GetComponent<GameHud>().LastHitWasKill,
                        "Robot hit triggers flash, armor impact and accurate damage HUD");
                    // 使用零散布验证真实敌人射线命中，测试后整个回合销毁。
                    var serialized = new SerializedObject(ai);
                    serialized.FindProperty("aimSpread").floatValue = 0;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    ai.CombatEnabled = true;
                    game.Weapon.CanFire = false;
                    waitUntil = Time.time + 3; phase = 2;
                }
                else if (phase == 2)
                {
                    if (game.PlayerHealth.TotalDurability == 200 && Time.time < waitUntil) return;
                    Check(game.PlayerHealth.TotalDurability < 200, "AI hitscan actually damages player armor in line of sight");
                    game.EnemyHealth.TakeDamage(1000);
                    Check(game.State == GameState.Victory && !game.Weapon.CanFire, "Enemy death triggers victory and stops combat");
                    game.StartRound();
                    Check(game.Weapon.Ammo == 30 && game.Weapon.Reserve == 90 && game.PlayerHealth.Current == 100 &&
                        game.PlayerHealth.Shield.Current == 100 && game.Player.RecoilOffset == Vector2.zero,
                        "Restart restores health, armor, ammunition and recoil");
                    game.PlayerHealth.TakeDamage(1000);
                    Check(game.State == GameState.Defeat && !game.Weapon.CanFire, "Player death triggers defeat and stops combat");
                    game.StartRound(); phase = 3;
                }
                else if (phase == 3)
                {
                    Check(UnityEngine.Object.FindObjectsByType<Health>().Length == 2 &&
                        UnityEngine.Object.FindObjectsByType<NavMeshAgent>().Length == 1 &&
                        UnityEngine.Object.FindObjectsByType<Camera>().Length == 1, "Restart leaves exactly two actors, one agent and one camera");
                    Check(UnityEngine.Object.FindObjectsByType<RoundFeedback>().Length == 1 &&
                        UnityEngine.Object.FindObjectsByType<CombatAudio>().Length == 1 && game.GetComponent<GameHud>().LastDamageShown == 0,
                        "Restart clears old feedback pools, audio owner and hit HUD");
                    foreach (var weapon in WeaponCatalog.All)
                    {
                        game.ShowWeaponSelection();
                        game.SelectWeapon(weapon.Kind);
                        game.Player.CanControl = false;
                        var ai = game.EnemyHealth.GetComponent<EnemyAI>(); ai.CombatEnabled = false; ai.StopMoving();
                        Check(ReferenceEquals(game.Weapon.Definition, ai.Definition) && game.Weapon.Ammo == ai.Ammo &&
                            game.Weapon.Reserve == ai.Reserve && game.Weapon.Definition.Damage == weapon.Damage,
                            "Both sides receive identical " + weapon.Name + " settings and ammunition");
                        if (weapon.Kind == WeaponKind.Sniper)
                        {
                            game.Weapon.SetScoped(true);
                            Check(game.Weapon.IsScoped && game.Player.View.fieldOfView == 25, "Sniper scope changes perspective FOV");
                            game.TogglePause();
                            Check(!game.Weapon.IsScoped && game.Player.View.fieldOfView == 75, "Pause resets sniper zoom");
                            game.TogglePause(); game.Player.CanControl = false;
                        }
                    }
                    // 最后一个选项是刀：先验证远处挥刀不会伤害，再等待攻击冷却。
                    TeleportPlayer(new Vector3(-31, .04f, -27));
                    game.EnemyHealth.GetComponent<NavMeshAgent>().Warp(new Vector3(-31, 0, -22));
                    AimAtEnemy(); Physics.SyncTransforms();
                    Check(game.Weapon.TryShoot() && game.EnemyHealth.TotalDurability == 200 && !game.Weapon.TryReload(),
                        "Knife cannot damage distant enemy or reload");
                    waitUntil = Time.time + .7f; phase = 4;
                }
                else if (phase == 4)
                {
                    if (Time.time < waitUntil) return;
                    game.EnemyHealth.GetComponent<NavMeshAgent>().Warp(new Vector3(-31, 0, -25.5f));
                    AimAtEnemy(); Physics.SyncTransforms();
                    Check(game.Weapon.TryShoot() && game.EnemyHealth.TotalDurability == 150 && game.Weapon.Ammo == 0,
                        "Knife deals 50 to nearby armor without ammunition");
                    waitUntil = Time.time + .65f; phase = 5;
                }
                else if (phase == 5)
                {
                    if (Time.time < waitUntil) return;
                    AimAtEnemy(); Physics.SyncTransforms();
                    Check(game.Weapon.TryShoot() && game.EnemyHealth.Shield.Current == 0 && game.EnemyHealth.Current == 100 &&
                        game.GetComponent<GameHud>().LastHitBrokeArmor && !game.GetComponent<GameHud>().LastHitWasKill,
                        "Breaking armor triggers crack HUD while leaving health intact");
                    game.EnemyHealth.TakeDamage(50);
                    waitUntil = Time.time + .65f; phase = 6;
                }
                else if (phase == 6)
                {
                    if (Time.time < waitUntil) return;
                    AimAtEnemy(); Physics.SyncTransforms();
                    Check(game.Weapon.TryShoot() && game.State == GameState.Victory && game.GetComponent<GameHud>().LastHitWasKill &&
                        game.GetComponent<GameHud>().LastDamageShown == 50,
                        "Lethal melee hit triggers elimination feedback once with correct damage");
                    game.ShowWeaponSelection();
                    Check(game.State == GameState.Selecting && !game.Weapon.CanFire, "Next-round weapon selection stops combat");
                    game.SelectWeapon(WeaponKind.Rifle);
                    game.Player.CanControl = false;
                    var ai = game.EnemyHealth.GetComponent<EnemyAI>(); ai.CombatEnabled = false; ai.StopMoving();
                    TeleportPlayer(new Vector3(-31, .04f, -27));
                    game.EnemyHealth.GetComponent<NavMeshAgent>().Warp(new Vector3(-31, 0, -22));
                    game.Player.View.transform.rotation = Quaternion.LookRotation(game.EnemyHealth.transform.position + Vector3.up * 1.66f - game.Player.View.transform.position);
                    Check(game.Weapon.TryShoot() && Mathf.Approximately(game.EnemyHealth.TotalDurability, 170) &&
                        game.GetComponent<GameHud>().LastHitRegion == HitRegion.Head && game.GetComponent<GameHud>().LastDamageShown == 30,
                        "Real rifle headshot deals 30 and shows HEADSHOT confirmation");
                    waitUntil = Time.time + .2f; phase = 7;
                }
                else
                {
                    if (Time.time < waitUntil) return;
                    var leg = game.EnemyHealth.transform.TransformPoint(new Vector3(-.22f, .3f, 0));
                    game.Player.View.transform.rotation = Quaternion.LookRotation(leg - game.Player.View.transform.position);
                    Check(game.Weapon.TryShoot() && Mathf.Approximately(game.EnemyHealth.TotalDurability, 154) &&
                        game.GetComponent<GameHud>().LastHitRegion == HitRegion.Legs && game.GetComponent<GameHud>().LastDamageShown == 16,
                        "Real rifle leg shot deals 16 and shows regional damage");
                    Finish(null);
                }
            }
            catch (Exception error) { Finish(error); }
        }
        static void AimAtEnemy() => game.Player.View.transform.rotation = Quaternion.LookRotation(
            game.EnemyHealth.transform.position + Vector3.up * 1f - game.Player.View.transform.position);
        static void TeleportPlayer(Vector3 position)
        {
            var controller = game.Player.GetComponent<CharacterController>();
            controller.enabled = false; game.Player.transform.position = position; controller.enabled = true;
            Physics.SyncTransforms();
        }
        static void Finish(Exception error)
        {
            if (armorProbe != null) { UnityEngine.Object.Destroy(armorProbe.gameObject); armorProbe = null; }
            EditorApplication.update -= Tick;
            SessionState.SetBool(Pending, false);
            if (error != null) results.Add("FAIL: " + error.Message);
            results.Add(error == null ? "RESULT: PASS" : "RESULT: FAIL");
            Directory.CreateDirectory(".codex-checks");
            File.WriteAllLines(".codex-checks/playmode-smoke.txt", results);
            if (error == null) Debug.Log(string.Join("\n", results));
            else Debug.LogError(string.Join("\n", results));
            EditorApplication.isPlaying = false;
        }
    }
}


