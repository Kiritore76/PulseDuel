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
        public bool IsReloading { get; private set; }
        public float ReloadProgress => IsReloading ? Mathf.Clamp01(1 - (reloadEnd - Time.time) / reloadSeconds) : 0;
        bool combatEnabled = true;
        bool AbilityBusy => player != null && (player.IsInTransit || passage != null && (passage.IsAiming || passage.IsExitPhased));
        public bool CanFire { get => combatEnabled && !AbilityBusy; set => combatEnabled = value; }
        [SerializeField] WeaponKind weaponKind = WeaponKind.Rifle;
        public WeaponDefinition Definition => WeaponCatalog.Get(weaponKind);
        public bool IsScoped { get; private set; }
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
        int recoilShotIndex;

        public void Initialize(FirstPersonController owner, Transform weaponModel, Transform muzzlePoint, GameObject muzzleFlash,
            WeaponDefinition definition = null)
        {
            weaponKind = definition?.Kind ?? WeaponKind.Rifle;
            magazineSize = Definition.Magazine; initialReserve = Definition.Reserve; damage = Definition.Damage;
            shotsPerSecond = Definition.Rate; reloadSeconds = Definition.ReloadTime; range = Definition.Range; recoilDegrees = Definition.Recoil;
            player = owner; model = weaponModel; muzzle = muzzlePoint; flash = muzzleFlash;
            passage = owner.GetComponent<VoidPassage>();
            restPosition = model.localPosition;
            Ammo = magazineSize; Reserve = initialReserve;
            // 玩家与第一人称武器在 Ignore Raycast 层，避免射线命中自己。
            // 菜单点击不应同时变成第一发子弹。
            acceptInputAfter = Time.unscaledTime + .25f;
        }
        void Update()
        {
            if (model == null) return;
            if (!CanFire || Time.unscaledTime >= flashEnd) flash.SetActive(false);
            model.localPosition = Vector3.Lerp(model.localPosition, restPosition, 15 * Time.deltaTime);
            model.localRotation = Quaternion.Slerp(model.localRotation, Quaternion.identity, 15 * Time.deltaTime);
            SetScoped(CanFire && player.CanControl && Cursor.lockState == CursorLockMode.Locked &&
                !IsReloading && FpsInput.Aim);
            if (!CanFire || player == null) return;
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
            if (Definition.IsMelee || !CanFire || IsReloading || Ammo == magazineSize || Reserve <= 0) return false;
            IsReloading = true;
            reloadEnd = Time.time + reloadSeconds;
            SetScoped(false);
            CombatEffects.Sound(FeedbackSound.Reload, transform.position);
            return true;
        }
        void CompleteReload()
        {
            int count = Mathf.Min(magazineSize - Ammo, Reserve);
            Ammo += count; Reserve -= count;
            IsReloading = false;
            CombatEffects.Sound(FeedbackSound.Ready, transform.position);
        }
        public bool TryShoot()
        {
            if (!CanFire || IsReloading || Time.time < nextShot || player == null) return false;
            if (!Definition.IsMelee && Ammo <= 0)
            {
                if (Time.time >= nextEmptyClick)
                {
                    CombatEffects.Sound(FeedbackSound.Empty, transform.position);
                    nextEmptyClick = Time.time + .25f;
                }
                return false;
            }
            if (!Definition.IsMelee) Ammo--;
            nextShot = Time.time + 1 / shotsPerSecond;
            LastShotSpreadAngle = CurrentSpreadAngle;
            LastShotDirection = WeaponSpread.Direction(player.View.transform, LastShotSpreadAngle,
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
                var target = hit.collider.GetComponentInParent<Health>();
                hitEnemy = target != null && !target.IsDead;
                float before = hitEnemy ? target.Current : 0;
                float armorBefore = hitEnemy && target.Shield != null ? target.Shield.Current : 0;
                var region = Hitbox.RegionOf(hit.collider);
                hit.collider.GetComponentInParent<IDamageable>()?.TakeDamage(Hitbox.ScaleDamage(hit.collider, damage));
                CombatEffects.Impact(hit.point, hit.normal, hitEnemy, armorBefore > 0);
                if (!Definition.IsMelee) CombatEffects.BulletMark(hit);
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
                CombatEffects.Tracer(muzzle.position, end, new Color(.1f, .85f, 1));
                flash.SetActive(true); flashEnd = Time.unscaledTime + .045f;
                flash.transform.localRotation = Quaternion.Euler(0, 0, (Ammo % 3) * 45);
            }
            else model.localRotation = Quaternion.Euler(-20, -35, 35);
            if (!Definition.IsMelee) model.localRotation = Quaternion.Euler(-Mathf.Min(4, recoilDegrees * 4),
                Mathf.Sin((recoilShotIndex + 1) * 2.1f) * .35f, 0);
            model.localPosition = restPosition + Vector3.back * .055f;
            player.AddRecoil(recoilDegrees, Mathf.Sin(++recoilShotIndex * 2.1f) * recoilDegrees * .18f);
            CombatEffects.Shot(Definition.Kind, muzzle.position, false);
            Shot?.Invoke(hitEnemy);
            return true;
        }
        public void SetScoped(bool scoped)
        {
            IsScoped = scoped && Definition != null && Definition.Kind == WeaponKind.Sniper && CanFire && !IsReloading;
            if (player != null) player.View.fieldOfView = IsScoped ? 25 : 75;
        }
        public void StopCombat()
        {
            CanFire = false; IsReloading = false;
            SetScoped(false);
            if (flash != null) flash.SetActive(false);
        }
    }
}
