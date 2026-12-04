using UnityEngine;
using UnityEngine.AI;

namespace PulseDuel
{
    [RequireComponent(typeof(Health), typeof(NavMeshAgent))]
    public sealed class EnemyAI : MonoBehaviour
    {
        public enum EnemyState { Idle, Chase, Attack, Dead }
        [SerializeField] float detectionRange = 90;
        [SerializeField] float attackRange = 13;
        [SerializeField] float shotInterval = .65f;
        [SerializeField] float damage = 10;
        [SerializeField] float aimSpread = .8f;
        public EnemyState State { get; private set; }
        bool combatEnabled = true;
        EnemyPassage passage;
        public bool HasDetectedTarget => alerted;
        public bool CombatEnabled
        {
            get => combatEnabled;
            set { combatEnabled = value; if (!value && passage != null) passage.OnCombatDisabled(); }
        }
        public void AttachPassage(EnemyPassage skill) => passage = skill;
        [SerializeField] WeaponKind weaponKind = WeaponKind.Rifle;
        public WeaponDefinition Definition => WeaponCatalog.Get(weaponKind);
        public int Ammo { get; private set; }
        public int Reserve { get; private set; }
        public bool IsReloading { get; private set; }
        Health health, target;
        FirstPersonController player;
        NavMeshAgent agent;
        float nextShot, nextPath, reloadEnd;
        bool alerted;
        public void Initialize(FirstPersonController controller, Health playerHealth, WeaponDefinition definition = null)
        {
            weaponKind = definition?.Kind ?? WeaponKind.Rifle;
            Ammo = Definition.Magazine; Reserve = Definition.Reserve;
            damage = Definition.Damage; shotInterval = 1 / Definition.Rate;
            attackRange = Definition.IsMelee ? Definition.Range : Mathf.Min(Definition.Range, Definition.Kind == WeaponKind.Sniper ? 32 : 20);
            aimSpread = Definition.Kind == WeaponKind.Sniper ? .5f : Definition.Kind == WeaponKind.Pistol ? .65f : 1;
            player = controller; target = playerHealth;
            health = GetComponent<Health>(); agent = GetComponent<NavMeshAgent>();
            health.Died += OnDeath;
            health.Damaged += OnDamaged;
            agent.speed = Definition.IsMelee ? 5.3f : 3.6f; agent.angularSpeed = 360; agent.acceleration = 14;
            agent.stoppingDistance = 8; agent.radius = .45f; agent.height = 1.9f;
            agent.updateRotation = false;
            nextShot = Time.time + 1.5f;
        }
        void LateUpdate()
        {
            // 停止战斗的同一帧也停住代理，防止胜负或暂停后继续滑动。
            if (!CombatEnabled || health == null || health.IsDead || target == null || target.IsDead) StopMoving();
        }
        void Update()
        {
            if (health == null || health.IsDead || target == null || target.IsDead || !CombatEnabled)
            { StopMoving(); return; }
            if (!agent.isOnNavMesh) return;
            if (passage != null && passage.ControlsMovement) return;
            if (IsReloading && Time.time >= reloadEnd)
            {
                int rounds = Mathf.Min(Definition.Magazine - Ammo, Reserve);
                Ammo += rounds; Reserve -= rounds; IsReloading = false;
            }
            var distance = Vector3.Distance(transform.position, target.transform.position);
            if (distance <= detectionRange && HasLineOfSight()) alerted = true;
            if (!alerted) { State = EnemyState.Idle; StopMoving(); return; }
            if (distance <= attackRange && HasLineOfSight())
            {
                State = EnemyState.Attack;
                StopMoving(); FacePlayer();
                if (Time.time >= nextShot) Fire();
            }
            else
            {
                State = EnemyState.Chase;
                agent.isStopped = false;
                // 失去视线时靠近目标，避免在掩体另一侧过早停止。
                agent.stoppingDistance = Definition.IsMelee ? .9f : 1.5f;
                if (Time.time >= nextPath)
                {
                    agent.SetDestination(target.transform.position);
                    nextPath = Time.time + .2f;
                }
                var direction = agent.desiredVelocity;
                direction.y = 0;
                if (direction.sqrMagnitude > .01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 360 * Time.deltaTime);
            }
        }
        Vector3 Eye => transform.position + Vector3.up * 1.55f;
        public bool HasLineOfSight()
        {
            if (player == null || target == null || target.IsPhased) return false;
            var delta = player.View.transform.position - Eye;
            // 玩家在 Ignore Raycast 层：视线射线仅检查环境遮挡。
            return !Physics.Raycast(Eye, delta.normalized, delta.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }
        void FacePlayer()
        {
            var delta = target.transform.position - transform.position; delta.y = 0;
            if (delta.sqrMagnitude > .001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(delta), 360 * Time.deltaTime);
        }
        void Fire()
        {
            if (!CombatEnabled || IsReloading || target.IsDead || !HasLineOfSight() ||
                Vector3.Distance(transform.position, target.transform.position) > attackRange) return;
            if (!Definition.IsMelee && Ammo == 0)
            {
                if (Reserve > 0) { IsReloading = true; reloadEnd = Time.time + Definition.ReloadTime; }
                return;
            }
            nextShot = Time.time + shotInterval;
            if (!Definition.IsMelee) Ammo--;
            var spread = Random.insideUnitCircle * aimSpread;
            var aim = target.transform.position + Vector3.up * (player.IsCrouching ? .6f : 1.15f) +
                player.View.transform.right * (Definition.IsMelee ? 0 : spread.x) + Vector3.up * (Definition.IsMelee ? 0 : spread.y);
            var direction = (aim - Eye).normalized;
            // 与玩家共享区域判定，同时忽略自身与角色的移动胶囊体。
            Vector3 origin = Eye + direction * .65f;
            CombatEffects.Shot(Definition.Kind, origin, true);
            Vector3 end = origin + direction * Definition.Range;
            if (CombatRaycast.Cast(new Ray(origin, direction), Definition.Range, health, out var hit, Definition.IsMelee ? .16f : 0))
            {
                end = hit.point;
                if (hit.collider.GetComponentInParent<Health>() == target) target.TakeDamage(Hitbox.ScaleDamage(hit.collider, damage));
                CombatEffects.Impact(hit.point, hit.normal, false);
                if (!Definition.IsMelee) CombatEffects.BulletMark(hit);
            }
            if (!Definition.IsMelee) CombatEffects.Tracer(origin, end, new Color(1, .35f, .08f));
        }
        public void StopMoving()
        {
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
        }
        void OnDamaged(float amount) => alerted = true;
        void OnDeath()
        {
            State = EnemyState.Dead; CombatEnabled = false; IsReloading = false; StopMoving();
            if (agent != null) agent.enabled = false;
            GetComponent<Collider>().enabled = false;
            transform.rotation *= Quaternion.Euler(0, 0, 75);
        }
        void OnDestroy()
        {
            if (health == null) return;
            health.Died -= OnDeath; health.Damaged -= OnDamaged;
        }
    }
}
