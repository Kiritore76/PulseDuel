using UnityEngine;

namespace PulseDuel
{
    public enum GameState { Playing, Victory, Defeat, Paused, Selecting }

    [RequireComponent(typeof(ArenaBuilder))]
    public sealed class RoundManager : MonoBehaviour
    {
        public FirstPersonController Player { get; private set; }
        public GameState State { get; private set; }
        public bool Paused => State == GameState.Paused;
        public Health PlayerHealth { get; private set; }
        public Health EnemyHealth { get; private set; }
        public Rifle Weapon { get; private set; }
        public VoidPassage Passage { get; private set; }
        public EnemyPassage EnemyAbility { get; private set; }
        public int RoundNumber { get; private set; }
        public string SetupError { get; private set; }
        public WeaponKind SelectedWeapon { get; private set; } = WeaponKind.Rifle;
        EnemyAI enemy;
        ArenaBuilder arena;
        ArenaNavigation navigation;
        Transform roundRoot;
        GameHud hud;

        void Start()
        {
            arena = GetComponent<ArenaBuilder>();
            arena.BuildEnvironment();
            if(GetComponent<WeaponExposureGuard>()==null)gameObject.AddComponent<WeaponExposureGuard>();
            if(GetComponent<ArenaWeather>()==null)gameObject.AddComponent<ArenaWeather>();
            navigation = gameObject.AddComponent<ArenaNavigation>();
            if (!navigation.Build(arena.Environment)) SetupError = "Navigation setup failed. Check Unity Console.";
            hud = gameObject.AddComponent<GameHud>();
            PrepareRound(false);
            gameObject.AddComponent<ApplicationMenu>().Initialize(this);
        }
        public void StartRound() => PrepareRound(true);
        public void SelectWeapon(WeaponKind kind)
        {
            if (State != GameState.Selecting || (int)kind < 0 || (int)kind >= WeaponCatalog.All.Length) return;
            SelectedWeapon = kind;
            StartRound();
        }
        public void ShowWeaponSelection() => SetState(GameState.Selecting);
        void PrepareRound(bool playing)
        {
            Unsubscribe();
            if (roundRoot != null)
            {
                // Destroy 在帧末执行；立即禁用，避免新旧回合共同更新或参与碰撞。
                roundRoot.gameObject.SetActive(false);
                Destroy(roundRoot.gameObject);
            }
            if (playing) RoundNumber++;
            roundRoot = new GameObject(playing ? "Round " + RoundNumber : "Arena Preview").transform;
            roundRoot.SetParent(transform, false);
            CombatEffects.Initialize(roundRoot, arena.CyanMaterial);
            Player = arena.CreatePlayer(roundRoot);
            PlayerHealth = Player.gameObject.AddComponent<Health>();
            Player.gameObject.AddComponent<Armor>();
            Player.gameObject.AddComponent<HitboxRig>().Initialize();
            Passage = Player.gameObject.AddComponent<VoidPassage>();
            Passage.Initialize(this, roundRoot);
            var definition = WeaponCatalog.Get(SelectedWeapon);
            Weapon = arena.CreateRifle(Player, definition);
            var knife=definition.IsMelee?Weapon:arena.CreateRifle(Player,WeaponCatalog.Get(WeaponKind.Knife),true);
            Player.gameObject.AddComponent<PlayerLoadout>().Initialize(this,Weapon,knife);
            Player.gameObject.AddComponent<RopeClimber>().Initialize(this);
            Player.gameObject.AddComponent<LedgeClimber>().Initialize(this);
            Player.gameObject.AddComponent<WeaponObstruction>().Initialize(this);
            EnemyHealth = arena.CreateEnemy(roundRoot, definition);
            enemy = null;
            if (SetupError == null)
            {
                if (UnityEngine.AI.NavMesh.SamplePosition(ArenaBuilder.EnemySpawn, out var spawn, 2, UnityEngine.AI.NavMesh.AllAreas))
                {
                    EnemyHealth.transform.position = spawn.position;
                    var agent = EnemyHealth.gameObject.AddComponent<UnityEngine.AI.NavMeshAgent>();
                    agent.agentTypeID = navigation.AgentType;
                    enemy = EnemyHealth.gameObject.AddComponent<EnemyAI>();
                    enemy.Initialize(Player, PlayerHealth, definition);
                    EnemyAbility = EnemyHealth.gameObject.AddComponent<EnemyPassage>();
                    EnemyAbility.Initialize(this, enemy, roundRoot);
                    EnemyHealth.gameObject.AddComponent<EnemyClimber>().Initialize(this,enemy);
                    EnemyHealth.gameObject.AddComponent<EnemyPhaseVisual>().Initialize(EnemyAbility);
                }
                else SetupError = "Robot spawn is outside the NavMesh. Check Unity Console.";
            }
            Player.gameObject.AddComponent<VoidVision>().Initialize(this);
            PlayerHealth.Died += OnPlayerDeath;
            EnemyHealth.Died += OnEnemyDeath;
            SetState(playing ? GameState.Playing : GameState.Selecting);
            hud.Bind(this);
        }
        void Update()
        {
            if(FpsInput.Fullscreen)ApplicationDisplay.Toggle();
            if(FpsInput.Pause){GetComponent<ApplicationMenu>()?.HandleEscape();return;}
            if(GetComponent<ApplicationMenu>()?.Visible==true)return;
            if (State == GameState.Selecting)
            {
                int choice = FpsInput.WeaponChoice;
                if (choice >= 0) SelectWeapon((WeaponKind)choice);
                else if (FpsInput.Confirm) SelectWeapon(SelectedWeapon);
                return;
            }
            if ((State == GameState.Victory || State == GameState.Defeat) && FpsInput.Reload)
            { ShowWeaponSelection(); return; }
        }
        public void SetActiveWeapon(Rifle weapon)
        {Weapon=weapon;if(hud!=null)hud.Bind(this);}
        public void TogglePause()
        {
            if (State == GameState.Playing) SetState(GameState.Paused);
            else if (State == GameState.Paused) SetState(GameState.Playing);
        }
        void OnPlayerDeath() { if (State == GameState.Playing) SetState(GameState.Defeat); }
        void OnEnemyDeath() { if (State == GameState.Playing) SetState(GameState.Victory); }
        void SetState(GameState state)
        {
            State = state;
            if (CombatEffects.Feedback != null) CombatEffects.Feedback.SetPaused(state == GameState.Paused || state == GameState.Selecting);
            bool playing = state == GameState.Playing;
            if (!playing && Passage != null) Passage.CancelAim();
            if (Passage != null && (state == GameState.Victory || state == GameState.Defeat || state == GameState.Selecting)) Passage.Close();
            Time.timeScale = playing ? 1 : 0;
            Cursor.lockState = playing ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !playing;
            if (Player != null) Player.CanControl = playing;
            if (Weapon != null)
            {
                Weapon.CanFire = playing;
                if (!playing) Weapon.SetScoped(false);
                if (state == GameState.Victory || state == GameState.Defeat) Weapon.StopCombat();
            }
            if (enemy != null) { enemy.CombatEnabled = playing; if (!playing) enemy.StopMoving(); }
        }
        void OnApplicationFocus(bool focused)
        { if (!Application.isBatchMode && !focused && Player != null && State == GameState.Playing) SetState(GameState.Paused); }
        void Unsubscribe()
        {
            if (PlayerHealth != null) PlayerHealth.Died -= OnPlayerDeath;
            if (EnemyHealth != null) EnemyHealth.Died -= OnEnemyDeath;
        }
        void OnDestroy()
        {
            Unsubscribe();
            Time.timeScale = 1; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            CombatEffects.Clear(roundRoot);
        }
    }
}


