using UnityEngine;

namespace PulseDuel
{
    [DefaultExecutionOrder(-80)]
    public sealed class VoidPassage : MonoBehaviour
    {
        [SerializeField] float castRange = 12, maxThickness = 4, duration = 8, cooldown = 15;
        [SerializeField, Min(.2f)] float transitSeconds = .5f;
        [SerializeField, Min(.5f)] float arrivalCooldown = 1.5f;
        [SerializeField, Min(.1f)] float exitPhaseSeconds = 1.25f;
        [SerializeField, Range(.3f, 1.5f)] float entryRadius = 1.05f;
        RoundManager game;
        FirstPersonController player;
        CharacterController body;
        Transform owner;
        PassageVisual entrance, exit, previewEntry, previewExit;
        PassagePlacement placement, preview;
        Vector3 travelStart, travelTarget, travelForward;
        Quaternion travelRotation;
        float readyAt, expiresAt, useAt, noticeUntil, transitStart, exitPhaseUntil;
        string notice, previewError;
        int blockedSide = -1;
        bool previewValid;
        public bool IsAiming { get; private set; }
        public bool IsTransiting => player != null && player.IsInTransit;
        public bool IsExitPhased => Time.time < exitPhaseUntil;
        public float ExitPhaseRemaining => Mathf.Max(0, exitPhaseUntil - Time.time);
        public PassageDirection Direction { get; private set; }
        public bool PreviewValid => IsAiming && previewValid;
        public Vector3 PreviewExit => preview.ExitFeet;
        public bool Active => entrance != null && Time.time < expiresAt;
        public float CooldownRemaining => Mathf.Max(0, readyAt - Time.time);
        public float ChargeProgress => 1 - Mathf.Clamp01(CooldownRemaining / cooldown);
        public float ArrivalCooldownRemaining => Mathf.Max(0, useAt - Time.time);
        public float Remaining => Active ? Mathf.Max(0, expiresAt - Time.time) : 0;
        public float LifetimeProgress => Active ? Mathf.Clamp01(Remaining / duration) : 0;
        public float TransitProgress => IsTransiting ? Mathf.Clamp01((Time.time - transitStart) / transitSeconds) : 0;
        public float TransitFlash { get; private set; }
        public Vector3 EntryFeet => placement.EntryFeet;
        public Vector3 ExitFeet => placement.ExitFeet;
        bool Playing => game != null && game.State == GameState.Playing && !game.PlayerHealth.IsDead;
        string ModeName => Direction == PassageDirection.Up ? "UP / ROOFTOP" : "THROUGH / OTHER SIDE";
        public string Hint
        {
            get
            {
                if (IsTransiting) return "IN THE VOID / " + Mathf.RoundToInt(TransitProgress * 100) + "%";
                if (IsExitPhased) return "EXIT PHASE / " + ExitPhaseRemaining.ToString("0.0") + "s / MOVE ONLY - INVULNERABLE";
                if (IsAiming) return ModeName + " / E SWITCH / RELEASE Q TO CAST / RMB CANCEL\n" + (previewValid ? "EXIT READY" : previewError);
                if (Time.time < noticeUntil) return notice;
                if (ArrivalCooldownRemaining > 0 && Active) return "ARRIVAL RECOVERY";
                if (Active) return "WALK INTO RIFT" + (blockedSide >= 0 ? " / LEAVE EXIT TO REARM" : "");
                return "";
            }
        }
        public void Initialize(RoundManager manager, Transform round)
        { game = manager; owner = round; player = GetComponent<FirstPersonController>(); body = GetComponent<CharacterController>(); }
        void Update()
        {
            if (!Playing) return;
            if (player.IsClimbing) { CancelAim(); return; }
            if (IsTransiting) { AdvanceTransit(); return; }
            TransitFlash = IsExitPhased ? .12f + .15f * ExitPhaseRemaining / exitPhaseSeconds :
                Mathf.MoveTowards(TransitFlash, 0, Time.deltaTime * 2.5f);
            if (entrance != null && !Active) ClosePortals();
            // 时间锁 + 离开出口后重新接近，防止角色站着被自动来回传送。
            if (blockedSide >= 0 && Vector3.Distance(transform.position, blockedSide == 0 ? EntryFeet : ExitFeet) > entryRadius + .5f) blockedSide = -1;
            if (!Application.isBatchMode && Cursor.lockState != CursorLockMode.Locked) { CancelAim(); return; }
            var aim = new Ray(player.View.transform.position, player.View.transform.forward);
            if (FpsInput.Ability) BeginAim(aim);
            if (IsAiming)
            {
                if (FpsInput.CancelAbility) { CancelAim(); return; }
                if (FpsInput.Interact) CycleDirection();
                UpdateAim(aim);
                if (FpsInput.AbilityReleased) ReleaseAim(aim);
                else if (!FpsInput.AbilityHeld) CancelAim();
                return;
            }
            TryTraverse();
        }
        bool Fail(string reason) { notice = reason; noticeUntil = Time.time + 1.4f; return false; }
        public bool BeginAim(Ray aim)
        {
            if (!Playing || player.GetComponent<PlayerLoadout>()?.IsSwitching==true || player.IsClimbing || IsTransiting || IsExitPhased) return false;
            if (CooldownRemaining > 0) return false;
            IsAiming = true; game.Weapon.SetScoped(false); noticeUntil = 0;
            UpdateAim(aim); return true;
        }
        public void CycleDirection()
        { if (IsAiming) Direction = Direction==PassageDirection.Through?PassageDirection.Up:PassageDirection.Through; }
        public void UpdateAim(Ray aim)
        {
            if (!IsAiming) return;
            previewValid = PassagePlacementSolver.Solve(aim, Direction, body, castRange, maxThickness, out preview, out previewError);
            if (preview.EntryNormal.sqrMagnitude > .1f)
            {
                if (previewEntry == null) previewEntry = PassageVisual.Create(owner, preview.EntrySurface, preview.EntryNormal, true);
                var center = previewValid ? PassagePlacementSolver.PortalCenter(preview.EntryFeet, preview.EntrySurface, preview.EntryNormal) :
                    preview.EntrySurface + preview.EntryNormal * PassagePlacementSolver.SurfaceOffset;
                previewEntry.SetPose(center, preview.EntryNormal);
                previewEntry.SetMode(Direction);
                previewEntry.SetPreview(previewValid); previewEntry.gameObject.SetActive(true);
            }
            else if (previewEntry != null) previewEntry.gameObject.SetActive(false);
            if (previewValid)
            {
                if (previewExit == null) previewExit = PassageVisual.Create(owner, preview.ExitSurface, preview.ExitNormal, true);
                previewExit.SetPose(PassagePlacementSolver.PortalCenter(preview.ExitFeet, preview.ExitSurface, preview.ExitNormal), preview.ExitNormal);
                previewExit.SetMode(Direction);
                previewExit.SetPreview(true, true); previewExit.gameObject.SetActive(true);
            }
            else if (previewExit != null) previewExit.gameObject.SetActive(false);
        }
        public bool ReleaseAim(Ray aim)
        {
            if (!IsAiming) return false;
            CancelAim(); return TryOpen(aim);
        }
        public void CancelAim()
        {
            IsAiming = false; previewValid = false;
            Remove(ref previewEntry); Remove(ref previewExit);
        }
        public bool TryOpen(Ray aim)
        {
            if (!Playing || player.GetComponent<PlayerLoadout>()?.IsSwitching==true || player.IsClimbing || IsTransiting || IsExitPhased) return false;
            if (CooldownRemaining > 0) return false;
            if (!PassagePlacementSolver.Solve(aim, Direction, body, castRange, maxThickness, out var result, out var error)) return Fail(error);
            ClosePortals(); placement = result; blockedSide = -1;
            entrance = PassageVisual.Create(owner, PassagePlacementSolver.PortalCenter(EntryFeet, result.EntrySurface, result.EntryNormal), result.EntryNormal,false,Direction);
            exit = PassageVisual.Create(owner, PassagePlacementSolver.PortalCenter(ExitFeet, result.ExitSurface, result.ExitNormal), result.ExitNormal,false,Direction);
            CombatEffects.Feedback?.Burst(result.EntrySurface, result.EntryNormal, new Color(.2f, .65f, 1), 24);
            CombatEffects.Feedback?.Burst(result.ExitSurface, result.ExitNormal, new Color(.6f, .2f, 1), 24);
            readyAt = Time.time + cooldown; expiresAt = Time.time + duration; useAt = Time.time + .25f;
            noticeUntil = 0; return true;
        }
        int NearbySide()
        {
            if (!Active) return -1;
            var feet = transform.position;
            if (Vector3.Distance(feet, EntryFeet) < entryRadius && Vector3.Dot(feet - EntryFeet, placement.EntryNormal) > -.4f) return 0;
            if (Vector3.Distance(feet, ExitFeet) < entryRadius && Vector3.Dot(feet - ExitFeet, placement.ExitNormal) > -.4f) return 1;
            return -1;
        }
        public bool TryTraverse()
        {
            if (!Playing || player.IsClimbing || IsAiming || IsTransiting || IsExitPhased || Time.time < useAt || blockedSide >= 0) return false;
            int side = NearbySide();
            if (side < 0) return false;
            var destination = side == 0 ? ExitFeet : EntryFeet;
            Physics.SyncTransforms();
            if (!PassagePlacementSolver.Safe(destination, body)) return Fail("EXIT BLOCKED");
            travelStart = transform.position; travelTarget = destination; travelRotation = transform.rotation;
            var normal = side == 0 ? placement.ExitNormal : placement.EntryNormal;
            travelForward = Vector3.ProjectOnPlane(normal, Vector3.up);
            if (travelForward.sqrMagnitude < .01f) travelForward = transform.forward;
            travelForward.Normalize(); blockedSide = 1 - side; transitStart = Time.time;
            player.BeginTransit(); game.Weapon.SetScoped(false); TransitFlash = .4f; noticeUntil = 0;
            CombatEffects.Sound(FeedbackSound.Ready, travelStart); return true;
        }
        void AdvanceTransit()
        {
            // 使用游戏时间推进：Esc 暂停时姿态、进度与剩余持续时间一起冻结。
            float t = TransitProgress;
            float smooth = Mathf.SmoothStep(0, 1, t);
            player.MoveInTransit(Vector3.Lerp(travelStart, travelTarget, smooth), Quaternion.Slerp(travelRotation, Quaternion.LookRotation(travelForward, Vector3.up), smooth));
            TransitFlash = Mathf.Lerp(.45f, .27f, smooth);
            if (t < 1) return;
            Physics.SyncTransforms();
            bool safe = PassagePlacementSolver.Safe(travelTarget, body);
            var destination = safe ? travelTarget : RecoveryPosition();
            player.EndTransit(destination, safe ? travelForward : travelRotation * Vector3.forward);
            exitPhaseUntil = Time.time + exitPhaseSeconds;
            useAt = Time.time + arrivalCooldown; TransitFlash = .27f;
            if (!safe) Fail("EXIT BLOCKED / RETURNED TO ENTRY");
        }
        Vector3 RecoveryPosition()
        {
            if (PassagePlacementSolver.Safe(travelStart, body)) return travelStart;
            // 入口也被占据时，在附近寻找有支撑的恢复位置。
            for (int ring = 1; ring <= 3; ring++) for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * .25f;
                var candidate = travelStart + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * ring * .65f;
                if (PassagePlacementSolver.Safe(candidate, body)) return candidate;
            }
            return travelStart;
        }
        public void Close()
        {
            CancelAim();
            if (IsTransiting) player.EndTransit(RecoveryPosition(), travelRotation * Vector3.forward);
            ClosePortals(); TransitFlash = 0; blockedSide = -1; exitPhaseUntil = 0;
        }
        void ClosePortals() { Remove(ref entrance); Remove(ref exit); }
        static void Remove(ref PassageVisual visual)
        {
            if (visual != null) { visual.gameObject.SetActive(false); Destroy(visual.gameObject); }
            visual = null;
        }
        void OnDisable() => Close();
    }
}
