using System;
using UnityEngine;

namespace PulseDuel
{
    public readonly struct HitFeedback
    {
        public readonly Health Target;
        public readonly float Damage;
        public readonly bool Killed;
        public readonly float ArmorDamage, HealthDamage;
        public readonly bool ArmorBroken;
        public readonly HitRegion Region;
        public HitFeedback(Health target, float armorDamage, float healthDamage, bool broken, bool killed, HitRegion region)
        { Target = target; ArmorDamage = armorDamage; HealthDamage = healthDamage; Damage = armorDamage + healthDamage; ArmorBroken = broken; Killed = killed; Region = region; }
    }
    public sealed class Rifle : MonoBehaviour
    {
        [SerializeField, Min(1)] int magazineSize = 30;
        [SerializeField, Min(0)] int initialReserve = 90;
        [SerializeField, Min(0)] float damage = 25;
        [SerializeField, Min(.1f)] float shotsPerSecond = 8;
        [SerializeField, Min(.1f)] float reloadSeconds = 2;
        [SerializeField, Min(1)] float range = 100;
        [SerializeField] float recoilDegrees = .7f;
        public int Ammo { get; private set; }
        public int Reserve { get; private set; }
        public bool InfiniteReserve => !Definition.IsMelee && WeaponCatalog.InfiniteReserve;
        public bool IsReloading { get; private set; }
        public float ReloadProgress => IsReloading ? Mathf.Clamp01(1 - (reloadEnd - Time.time) / reloadSeconds) : 0;
        bool combatEnabled = true;
        bool AbilityBusy => !IsEquipped || player != null && (player.GetComponent<PlayerLoadout>()?.IsSwitching==true || player.IsClimbing || player.IsInTransit || passage != null && (passage.IsAiming || passage.IsExitPhased));
        public bool IsEquipped { get; private set; } = true;
        public Transform Model => model;
        public float EffectiveRecoil => recoilDegrees * (player!=null && player.PlanarSpeed>.4f ? .88f : 1);
        bool CombatReady=>combatEnabled && !AbilityBusy;
        public bool IsObstructed=>!Definition.IsMelee && player!=null && player.TryGetComponent<WeaponObstruction>(out var obstruction) && (obstruction.IsBlocked || obstruction.Amount>.15f);
        public bool CanFire { get => CombatReady && !IsObstructed; set => combatEnabled = value; }
        public float MuzzleRestReach {get;private set;}
        public Transform Muzzle=>muzzle;
        [SerializeField] WeaponKind weaponKind = WeaponKind.Rifle;
        public WeaponDefinition Definition => WeaponCatalog.Get(weaponKind);
        public bool IsScoped { get; private set; }
        public bool IsMagnified=>IsScoped && Definition.Kind==WeaponKind.Sniper;
        public bool IsOneX=>IsScoped && !Definition.IsMelee && Definition.Kind!=WeaponKind.Sniper;
        public float TargetFieldOfView=>IsMagnified?25:IsOneX?55:75;
        public float CurrentSpreadAngle => player == null ? 0 : WeaponSpread.Angle(Definition, player.PlanarSpeed,
            player.IsCrouching, IsScoped, player.WalkSpeed, player.SprintSpeed);
        public float LastShotSpreadAngle { get; private set; }
        public Vector3 LastShotDirection { get; private set; }
        public event Action<bool> Shot; // 是否击中存活的伤害目标，供 HUD 命中标记使用。
        public event Action<HitFeedback> TargetHit;
        FirstPersonController player;
        VoidPassage passage;
        Transform muzzle, model;
        Vector3 restPosition;
        GameObject flash;
        float nextShot, reloadEnd, flashEnd, acceptInputAfter, nextEmptyClick;
        bool awaitingTriggerRelease = true;
        RoundManager roundGame; bool pendingSlash, resolvingSlash; float slashStarted = -10;
        EnergyShotFx shotFx; EquipmentMotion equipmentMotion;
        int recoilShotIndex; Vector3 kick, kickVelocity; float motionPhase; 

        public void Initialize(FirstPersonController owner, Transform weaponModel, Transform muzzlePoint, GameObject muzzleFlash,
            WeaponDefinition definition = null)
        {
            weaponKind = definition?.Kind ?? WeaponKind.Rifle;
            magazineSize = Definition.Magazine; initialReserve = Definition.Reserve; damage = Definition.Damage;
            shotsPerSecond = Definition.Rate; reloadSeconds = Definition.ReloadTime; range = Definition.Range; recoilDegrees = Definition.Recoil;
            roundGame=owner.GetComponentInParent<RoundManager>(); player = owner; model = weaponModel; muzzle = muzzlePoint; flash = muzzleFlash;
            passage = owner.GetComponent<VoidPassage>();
            MuzzleRestReach=Mathf.Max(.6f,owner.View.transform.InverseTransformPoint(muzzle.position).z+.08f);
            restPosition = model.localPosition; equipmentMotion=model.gameObject.AddComponent<EquipmentMotion>(); equipmentMotion.Initialize(model.GetComponent<EquipmentModel>(),this,owner); shotFx=model.gameObject.AddComponent<EnergyShotFx>();shotFx.Initialize(muzzle,model.GetComponent<EquipmentModel>().EnergyColor);
            
            Ammo = magazineSize; Reserve = initialReserve;
            // 玩家与第一人称武器在 Ignore Raycast 层，避免射线命中自己。
            // 菜单点击不应同时变成第一发子弹。
            acceptInputAfter = Time.unscaledTime + .25f;
        }
        void Update()
        {
            if (model == null) return;
            if (!CanFire || Time.unscaledTime >= flashEnd) flash.SetActive(false);
                                    if(!CanFire && (roundGame==null || !roundGame.Paused)) pendingSlash=false;
            if(pendingSlash && CanFire && Time.time>=slashStarted+.16f) { pendingSlash=false; resolvingSlash=true; TryShoot(); resolvingSlash=false; }

            float swing=0;
            float dt=Time.deltaTime;
            player.View.fieldOfView=Mathf.Lerp(player.View.fieldOfView, TargetFieldOfView, 1-Mathf.Exp(-18*dt));
            model.gameObject.SetActive(!IsMagnified);
            motionPhase += player.PlanarSpeed * dt * 1.9f;
            float movement=Mathf.Clamp01(player.PlanarSpeed/6);
            var look=player.CanControl?Vector2.ClampMagnitude(FpsInput.Look,15):Vector2.zero;
            var bob=new Vector3(Mathf.Sin(motionPhase)*.008f,Mathf.Cos(motionPhase*2)*.006f,0)*movement;
            kick=Vector3.SmoothDamp(kick,Vector3.zero,ref kickVelocity,.085f,Mathf.Infinity,dt);
            float reloadTilt=IsReloading?Mathf.Sin(ReloadProgress*Mathf.PI):0;
            var targetPose=restPosition+bob+kick+new Vector3(-swing*.25f,swing*.11f,-swing*.06f)+new Vector3(-look.x*.0006f,-look.y*.0005f-reloadTilt*.12f,0);
            model.localPosition=Vector3.Lerp(model.localPosition,targetPose,1-Mathf.Exp(-22*dt));
            model.localRotation = Quaternion.Slerp(model.localRotation, Quaternion.Euler(reloadTilt*16-look.y*.08f+swing*65,-look.x*.08f-swing*50,-reloadTilt*22-Mathf.Sin(motionPhase)*movement*.7f-swing*60), 15 * Time.deltaTime);
            SetScoped(CanFire && player.CanControl && (Application.isBatchMode || Cursor.lockState == CursorLockMode.Locked) &&
                !IsReloading && FpsInput.Aim);
            if (!CombatReady || player == null) return;
            if (IsReloading)
            {
                if (Time.time >= reloadEnd) CompleteReload();
                return;
            }
            // 已开始的换弹由游戏时间推进；鼠标释放只阻止新输入。
            if (!player.CanControl || Cursor.lockState != CursorLockMode.Locked) return;
            if (Time.unscaledTime < acceptInputAfter) return;
            if (awaitingTriggerRelease)
            {
                if (FpsInput.Fire) return;
                awaitingTriggerRelease = false;
            }
            if (FpsInput.Reload) { TryReload(); return; }
            if (Definition.Automatic ? FpsInput.Fire : FpsInput.FirePressed) TryShoot();
        }
        public bool TryReload()
        {
            if (Definition.IsMelee || !CombatReady || IsReloading || Ammo == magazineSize || !InfiniteReserve && Reserve <= 0) return false;
            IsReloading = true;
            reloadEnd = Time.time + reloadSeconds;
            SetScoped(false);
            CombatEffects.Sound(FeedbackSound.Reload, transform.position);
            return true;
        }
        void CompleteReload()
        {
            int count = InfiniteReserve ? magazineSize-Ammo : Mathf.Min(magazineSize - Ammo, Reserve);
            Ammo += count; if(!InfiniteReserve)Reserve -= count;
            IsReloading = false;
            CombatEffects.Sound(FeedbackSound.Ready, transform.position);
        }
        public bool TryShoot()
        {
            player?.GetComponent<WeaponObstruction>()?.RefreshProbe();
            if (!CanFire || IsReloading || !resolvingSlash && Time.time < nextShot || player == null) return false;
            if (!Definition.IsMelee && Ammo <= 0)
            {
                if (Time.time >= nextEmptyClick)
                {
                    CombatEffects.Sound(FeedbackSound.Empty, transform.position);
                    nextEmptyClick = Time.time + .25f;
                }
                return false;
            }
                        if(Definition.IsMelee && !resolvingSlash)
            { pendingSlash=true; slashStarted=Time.time; equipmentMotion.Slash(); nextShot=Time.time+1/shotsPerSecond; return true; }
            if (!Definition.IsMelee) Ammo--;
            if(!resolvingSlash) nextShot = Time.time + 1 / shotsPerSecond;
            LastShotSpreadAngle = CurrentSpreadAngle;
            LastShotDirection = WeaponSpread.Direction(player.AimRay.direction, player.View.transform.up, LastShotSpreadAngle,
                LastShotSpreadAngle > 0 ? UnityEngine.Random.insideUnitCircle : Vector2.zero);
            var ray = new Ray(player.View.transform.position, LastShotDirection);
            var end = ray.GetPoint(range);
            bool hitEnemy = false;
            // 只处理最近的碰撞点，因此墙壁和箱体会挡住伤害。
            RaycastHit hit;
            bool collided = CombatRaycast.Cast(ray, range, GetComponent<Health>(), out hit, Definition.IsMelee ? .16f : 0);
            if (collided)
            {
                end = hit.point;
                if (!Definition.IsMelee) CombatEffects.BulletMark(hit);
                var target = hit.collider.GetComponentInParent<Health>();
                hitEnemy = target != null && !target.IsDead;
                float before = hitEnemy ? target.Current : 0;
                float armorBefore = hitEnemy && target.Shield != null ? target.Shield.Current : 0;
                var region = Hitbox.RegionOf(hit.collider);
                hit.collider.GetComponentInParent<IDamageable>()?.TakeDamage(Hitbox.ScaleDamage(hit.collider, damage));
                CombatEffects.Impact(hit.point, hit.normal, hitEnemy, armorBefore > 0);
                if (hitEnemy)
                {
                    float armorDamage = armorBefore - (target.Shield != null ? target.Shield.Current : 0);
                    bool armorBroken = armorBefore > 0 && target.Shield.Current <= 0;
                    TargetHit?.Invoke(new HitFeedback(target, armorDamage, before - target.Current, armorBroken, target.IsDead, region));
                    CombatEffects.Sound(target.IsDead ? FeedbackSound.Kill : armorBroken ? FeedbackSound.ArmorBreak :
                        region == HitRegion.Head ? FeedbackSound.Headshot : FeedbackSound.Hit, transform.position);
                }
            }
            if (!Definition.IsMelee)
            {
                CombatEffects.Tracer(muzzle.position, end, model.GetComponent<EquipmentModel>().EnergyColor); shotFx.Fire(end);
                flash.SetActive(true); flashEnd = Time.unscaledTime + .045f;
                flash.transform.localRotation = Quaternion.Euler(0, 0, (Ammo % 3) * 45);
            }
            else kick += new Vector3(-.015f,.02f,0);
            if (!Definition.IsMelee) model.localRotation = Quaternion.Euler(-Mathf.Min(4, recoilDegrees * 4),
                Mathf.Sin((recoilShotIndex + 1) * 2.1f) * .35f, 0);
            kick += Vector3.back * .035f; kickVelocity += new Vector3(0,.025f,-.15f);
            if(!Definition.IsMelee) player.AddRecoil(EffectiveRecoil, Mathf.Sin(++recoilShotIndex * 2.1f) * EffectiveRecoil * .18f);
            CombatEffects.Shot(Definition.Kind, muzzle.position, false);
            Shot?.Invoke(hitEnemy);
            return true;
        }
        public void SetScoped(bool scoped)
        {
            IsScoped = scoped && Definition != null && !Definition.IsMelee && CanFire && !IsReloading;
            if (player != null && !CanFire) player.View.fieldOfView = 75;
        }
        public void StopCombat()
        {
            CanFire = false; IsReloading = false; pendingSlash=false;
            SetScoped(false);
            if (flash != null) flash.SetActive(false);
        }
        public void SetEquipped(bool equipped)
        {
            StopCombat(); IsEquipped=equipped; enabled=equipped;
            if(model!=null)model.gameObject.SetActive(equipped);
            if(equipped){combatEnabled=true;acceptInputAfter=Time.unscaledTime+.15f;awaitingTriggerRelease=true;}
        }
    }
}






