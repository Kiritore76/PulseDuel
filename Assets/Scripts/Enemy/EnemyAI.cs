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
        [SerializeField,Range(0,1)] float headshotChance=.1f;
        [SerializeField,Min(.05f)] float reactionTime=.28f;
        [SerializeField,Min(0)] float strafeSpeed=4.4f;
        [SerializeField,Min(.5f)] float minimumStrafeDistance=4f;
        [SerializeField,Min(.5f)] float maximumStrafeDistance=6.5f;
        public float StrafeSpeed=>strafeSpeed;
        public EnemyState State { get; private set; }
        bool combatEnabled = true;
        EnemyPassage passage;
        public bool HasDetectedTarget => alerted;
        public bool CombatEnabled
        {
            get => combatEnabled;
            set { combatEnabled = value; if (!value && passage != null) passage.OnCombatDisabled();if(!value && GetComponentInParent<RoundManager>()?.State!=GameState.Paused)GetComponent<EnemyClimber>()?.Cancel(); }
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
        bool hadContact;
        float strafeSign=1,strafeRemaining,nextStrafeRetry;
        Transform targetHead,targetTorso;
        Vector3 trackedTarget;
        public void Initialize(FirstPersonController controller, Health playerHealth, WeaponDefinition definition = null)
        {
            weaponKind = definition?.Kind ?? WeaponKind.Rifle;
            Ammo = Definition.Magazine; Reserve = Definition.Reserve;
            damage = Definition.Damage; shotInterval = 1 / Definition.Rate;
            attackRange = Definition.IsMelee ? Definition.Range : Mathf.Min(Definition.Range, Definition.Kind == WeaponKind.Sniper ? 48 : 30);
            // 偏差按角度随距离换算，取代原先约一米的随机脱靶。
            aimSpread = Definition.Kind == WeaponKind.Sniper ? .55f : Definition.Kind == WeaponKind.Pistol ? 1.1f : Definition.Kind==WeaponKind.Smg?1.6f:1.25f;
            player = controller; target = playerHealth;
            health = GetComponent<Health>(); agent = GetComponent<NavMeshAgent>();
            health.Died += OnDeath;
            health.Damaged += OnDamaged;
            targetHead=player.transform.Find("Head Hitbox");targetTorso=player.transform.Find("Torso Hitbox");
            trackedTarget=player.transform.position;
            agent.speed = Definition.IsMelee ? 6.2f : 4.6f; agent.angularSpeed = 660; agent.acceleration = 22;
            agent.stoppingDistance = 8; agent.radius = .36f; agent.height = 1.9f;
            agent.updateRotation = false;
            nextShot = Time.time + .3f;
            alerted=true; // 单挑模式开局持续追踪玩家；开火仍严格要求距离和视线。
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
            trackedTarget=Vector3.Lerp(trackedTarget,player.transform.position,1-Mathf.Exp(-8*Time.deltaTime));
            if(GetComponent<EnemyClimber>()?.IsClimbing==true)return;
            if (passage != null && passage.ControlsMovement) return;
            if (IsReloading && Time.time >= reloadEnd)
            {
                int rounds = WeaponCatalog.InfiniteReserve ? Definition.Magazine-Ammo : Mathf.Min(Definition.Magazine - Ammo, Reserve);
                Ammo += rounds; if(!WeaponCatalog.InfiniteReserve)Reserve -= rounds; IsReloading = false;
            }
            var distance = Vector3.Distance(transform.position, target.transform.position);
            if (distance <= detectionRange && HasLineOfSight()) alerted = true;
            if (!alerted) { State = EnemyState.Idle; StopMoving(); return; }
            if (distance <= attackRange && HasLineOfSight())
            {
                if(!hadContact)nextShot=Mathf.Max(nextShot,Time.time+reactionTime);hadContact=true;
                State = EnemyState.Attack;
                StopMoving(); FacePlayer();
                if(!Definition.IsMelee)Strafe();
                if (Time.time >= nextShot) Fire();
            }
            else
            {
                State = EnemyState.Chase;
                strafeRemaining=0;
                hadContact=false;
                agent.isStopped = false;
                // 失去视线时靠近目标，避免在掩体另一侧过早停止。
                agent.stoppingDistance = Definition.IsMelee ? .9f : 1.5f;
                if (Time.time >= nextPath)
                {
                    agent.SetDestination(target.transform.position);
                    nextPath = Time.time + .12f;
                }
                var direction = agent.desiredVelocity;
                direction.y = 0;
                if (direction.sqrMagnitude > .01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 660 * Time.deltaTime);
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
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(delta), 660 * Time.deltaTime);
        }
        void Strafe()
        {
            if(agent.isOnOffMeshLink || Time.deltaTime<=0 || strafeSpeed<=0 || Time.time<nextStrafeRetry)return;
            // 用单次横移路程控制幅度，避免短计时器让机器人原地左右抖动。
            if(strafeRemaining<=.01f)ChangeStrafeDirection();
            float step=Mathf.Min(strafeSpeed*Time.deltaTime,strafeRemaining);
            var sideways=Vector3.ProjectOnPlane(transform.right,Vector3.up).normalized*strafeSign;
            if(StrafeBlocked(sideways,step))
            {
                ChangeStrafeDirection();sideways=-sideways;
                // 两侧都堵住时短暂等待，让追击/寻路处理位置，不逐帧反向抖动。
                if(StrafeBlocked(sideways,step)){nextStrafeRetry=Time.time+.2f;return;}
            }
            agent.Move(sideways*step);
            strafeRemaining-=step;
        }
        bool StrafeBlocked(Vector3 direction,float step) => NavMesh.Raycast(transform.position,
            transform.position+direction*Mathf.Max(.65f,step),out _,agent.areaMask);
        void ChangeStrafeDirection()
        {
            strafeSign=-strafeSign;
            strafeRemaining=Random.Range(Mathf.Max(.5f,minimumStrafeDistance),Mathf.Max(minimumStrafeDistance,maximumStrafeDistance));
        }
        void Fire()
        {
            if (!CombatEnabled || IsReloading || target.IsDead || !HasLineOfSight() ||
                Vector3.Distance(transform.position, target.transform.position) > attackRange) return;
            var facing=Vector3.ProjectOnPlane(target.transform.position-transform.position,Vector3.up);
            if(facing.sqrMagnitude>.01f && Vector3.Angle(transform.forward,facing)>12)return;
            if (!Definition.IsMelee && Ammo == 0)
            {
                if (WeaponCatalog.InfiniteReserve || Reserve > 0) { IsReloading = true; reloadEnd = Time.time + Definition.ReloadTime; }
                return;
            }
            nextShot = Time.time + shotInterval;
            if (!Definition.IsMelee) Ammo--;
            float radius=.18f+Mathf.Tan(aimSpread*Mathf.Deg2Rad)*Vector3.Distance(Eye,player.View.transform.position);
            var spread = Random.insideUnitCircle * radius;
            bool head=!Definition.IsMelee && Random.value<headshotChance;
            var point=head && targetHead!=null?targetHead.position:targetTorso!=null?targetTorso.position:target.transform.position+Vector3.up;
            var aim = point + (Definition.IsMelee?Vector3.zero:trackedTarget-player.transform.position) +
                player.View.transform.right * (Definition.IsMelee ? 0 : spread.x) + Vector3.up * (Definition.IsMelee ? 0 : spread.y);
            var direction = (aim - Eye).normalized;
            // 与玩家共享区域判定，同时忽略自身与角色的移动胶囊体。
            Vector3 origin = Eye;
            Vector3 flashOrigin=Eye+direction*.5f;
            CombatEffects.Shot(Definition.Kind, flashOrigin, true);
            Vector3 end = origin + direction * Definition.Range;
            if (CombatRaycast.Cast(new Ray(origin, direction), Definition.Range, health, out var hit, Definition.IsMelee ? .16f : 0))
            {
                end = hit.point;
                if (hit.collider.GetComponentInParent<Health>() == target) target.TakeDamage(Hitbox.ScaleDamage(hit.collider, damage));
                CombatEffects.Impact(hit.point, hit.normal, false);
                if (!Definition.IsMelee) CombatEffects.BulletMark(hit);
            }
            if (!Definition.IsMelee) CombatEffects.Tracer(flashOrigin, end, new Color(1, .35f, .08f));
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
