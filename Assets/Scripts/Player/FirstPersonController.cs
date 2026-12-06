using UnityEngine;

namespace PulseDuel
{
    [RequireComponent(typeof(CharacterController))]
    [DefaultExecutionOrder(-100)]
    public sealed class FirstPersonController : MonoBehaviour
    {
        [SerializeField] float walkSpeed = 5f;
        [SerializeField] float sprintSpeed = 8f;
        [SerializeField] float jumpHeight = 1.2f;
        [SerializeField] float gravity = -22f;
        [SerializeField] float mouseSensitivity = .11f;
        [SerializeField] float pitchLimit = 85f;
        [SerializeField] float crouchHeight = 1f;
        [SerializeField] float crouchSpeed = 2.5f;
        [SerializeField] float crouchEyeHeight = .85f;
        [SerializeField, Range(.03f, .3f)] float stanceSmoothTime = .09f;
        [SerializeField, Range(.01f, .2f)] float stepSmoothTime = .055f;
        [SerializeField, Range(.05f, .4f)] float recoilReturnTime = .32f;
        [SerializeField] float maximumRecoilPitch = 8.5f;
        [SerializeField] float maximumRecoilYaw = 1.3f;
        [SerializeField, Range(0,1)] float cameraRecoilShare = .55f;
        public bool IsCrouching { get; private set; }
        public float StandingHeight => standingHeight;
        public Camera View { get; private set; }
        CharacterController controller;
        float verticalSpeed, pitch;
        float standingHeight, standingEye;
        float eyeHeight, eyeVelocity, groundHeight, groundVelocity;
        bool lookWasActive, wasGrounded;
        Vector2 recoil, recoilVelocity;
        public Vector2 RecoilOffset => recoil;
        float CameraRecoilShare => GetComponentInParent<RoundManager>()?.Weapon?.IsScoped==true || GetComponent<VoidPassage>()?.IsAiming==true?1:cameraRecoilShare;
        // 镜头和漂移准星共同分摊同一份后坐力；开镜时镜片准线居中，由镜头承担全部偏移。
        public Ray AimRay
        {
            get
            {
                float remaining=1-CameraRecoilShare;
                var direction=View.transform.rotation*Quaternion.Euler(-recoil.y*remaining,recoil.x*remaining,0)*Vector3.forward;
                return new Ray(View.transform.position,direction.normalized);
            }
        }
        public Vector2 AimViewport
        {
            get { var p=View.WorldToViewportPoint(View.transform.position+AimRay.direction*10);return new Vector2(p.x,p.y); }
        }
        public bool CanControl { get; set; } = true;
        public bool IsInTransit { get; private set; }
        public bool IsClimbing { get; private set; }
        public float PlanarSpeed { get; private set; }
        public float EquipmentSpeed => GetComponentInParent<RoundManager>()?.Weapon?.Definition.MoveMultiplier ?? 1;
        public float WalkSpeed => walkSpeed * EquipmentSpeed;
        public float SprintSpeed => sprintSpeed * EquipmentSpeed;

        public void Initialize(Camera camera)
        {
            View = camera;
            controller = GetComponent<CharacterController>();
            // 极高帧率下位移仍应参与接地检测，避免小于默认阈值的 Move 被跳过。
            controller.minMoveDistance = 0;
            standingHeight = controller.height;
            standingEye = View.transform.localPosition.y;
            eyeHeight = standingEye;
            groundHeight = transform.position.y;
        }
        void Update()
        {
            if (IsInTransit) return;
            if (Time.deltaTime > 0)
                recoil = Vector2.SmoothDamp(recoil, Vector2.zero, ref recoilVelocity, recoilReturnTime,
                    Mathf.Infinity, Time.deltaTime);
            bool lookActive = CanControl && View != null && (Application.isBatchMode || Cursor.lockState == CursorLockMode.Locked);
            if (!lookActive) { if (Time.deltaTime > 0) PlanarSpeed = 0; lookWasActive = false; UpdateViewMotion(); return; }
            SetCrouching(FpsInput.Crouch);
            // 刚锁定鼠标时系统可能把指针移动到窗口中心，丢弃这一帧 delta。
            var look = lookWasActive ? FpsInput.Look * mouseSensitivity * (View.fieldOfView < 40 ? .35f : 1) : Vector2.zero;
            lookWasActive = true;
            // 鼠标 delta 已是每帧位移，不再乘 deltaTime。
            transform.Rotate(Vector3.up, look.x);
            pitch = Mathf.Clamp(pitch - look.y, -pitchLimit, pitchLimit);
            ApplyLookRotation();
            if (IsClimbing) return;
            if(FpsInput.Jump && FpsInput.Move.y>.1f && GetComponent<LedgeClimber>()?.TryBegin()==true)return;
            bool grounded=controller.isGrounded || verticalSpeed<=0 && Physics.Raycast(transform.position+Vector3.up*.1f,
                Vector3.down,out var ground,.22f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && ground.normal.y>.7f;
            if (grounded && verticalSpeed < 0) verticalSpeed = -2;
            if (FpsInput.Jump && grounded)
                verticalSpeed = Mathf.Sqrt(-2 * gravity * jumpHeight);
            verticalSpeed += gravity * Time.deltaTime;
            var input = FpsInput.Move;
            var move = (transform.right * input.x + transform.forward * input.y) *
                (IsCrouching ? crouchSpeed * EquipmentSpeed : FpsInput.Sprint ? SprintSpeed : WalkSpeed);
            var beforeMove = transform.position;
            var collisions = controller.Move((move + Vector3.up * verticalSpeed) * Time.deltaTime);
            PlanarSpeed = Vector3.ProjectOnPlane(transform.position - beforeMove, Vector3.up).magnitude / Mathf.Max(.0001f, Time.deltaTime);
            if ((collisions & CollisionFlags.Above) != 0 && verticalSpeed > 0) verticalSpeed = 0;
            UpdateViewMotion();
        }
        void UpdateViewMotion()
        {
            if (View == null || controller == null || Time.deltaTime <= 0) return;
            // 在武器 Update 前完成相机高度更新，保证准星与当帧射线一致。
            eyeHeight = Mathf.SmoothDamp(eyeHeight, IsCrouching ? crouchEyeHeight : standingEye,
                ref eyeVelocity, stanceSmoothTime, Mathf.Infinity, Time.deltaTime);
            if (controller.isGrounded && wasGrounded)
                groundHeight = Mathf.SmoothDamp(groundHeight, transform.position.y, ref groundVelocity,
                    stepSmoothTime, Mathf.Infinity, Time.deltaTime);
            else { groundHeight = transform.position.y; groundVelocity = 0; }
            wasGrounded = controller.isGrounded;
            float height = eyeHeight + groundHeight - transform.position.y;
            // 蹲着进入横梁时，即使升降过渡尚未结束，相机也不能穿进天花板。
            var origin = transform.position + Vector3.up * .18f;
            if (Physics.SphereCast(origin, .08f, Vector3.up, out var ceiling,
                Mathf.Max(0, height - .18f), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                height = Mathf.Min(height, .18f + ceiling.distance - .02f);
                eyeHeight = Mathf.Min(eyeHeight, height);
                eyeVelocity = 0;
            }
            var position = View.transform.localPosition;
            position.y = Mathf.Max(.2f, height);
            View.transform.localPosition = position;
        }
        public bool SetCrouching(bool crouch)
        {
            if (IsInTransit || IsClimbing) return false;
            if (controller == null || crouch == IsCrouching) return IsCrouching == crouch;
            if (!crouch)
            {
                // 仅检查从蹲姿向上扩出的空间；人物始终保持脚底位置。
                var bottom = transform.position + Vector3.up * (controller.height - controller.radius + .02f);
                var top = transform.position + Vector3.up * (standingHeight - controller.radius);
                if (Physics.CheckCapsule(bottom, top, controller.radius - .02f, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore)) return false;
            }
            IsCrouching = crouch;
            controller.height = crouch ? crouchHeight : standingHeight;
            controller.center = Vector3.up * controller.height * .5f;
            GetComponent<HitboxRig>()?.RefreshPose();
            return true;
        }
        // 传送后清除旧位置的台阶平滑和下落速度，避免相机从原地拖过来。
        public void BeginTransit()
        {
            IsInTransit = true; controller.enabled = false;
            PlanarSpeed = 0;
            verticalSpeed = 0; groundVelocity = 0; eyeVelocity = 0;
        }
        public void BeginClimb()
        { IsClimbing = true; controller.enabled = false; PlanarSpeed = 0; verticalSpeed = 0; }
        public void MoveOnRope(Vector3 feet)
        {
            transform.position = feet; groundHeight = feet.y; groundVelocity = 0;
            View.transform.localPosition = Vector3.up * eyeHeight;
        }
        public void EndClimb()
        { IsClimbing = false; Teleport(transform.position, transform.forward); }
        public void MoveInTransit(Vector3 feet, Quaternion rotation)
        {
            if (!IsInTransit) return;
            transform.SetPositionAndRotation(feet, rotation);
            View.transform.localPosition = Vector3.up * eyeHeight;
        }
        public void EndTransit(Vector3 feet, Vector3 forward)
        {
            IsInTransit = false;
            Teleport(feet, forward);
        }
        public void Teleport(Vector3 feet, Vector3 forward)
        {
            controller.enabled = false;
            PlanarSpeed = 0;
            transform.SetPositionAndRotation(feet, Quaternion.LookRotation(forward, Vector3.up));
            controller.enabled = true;
            verticalSpeed = -2; groundHeight = feet.y; groundVelocity = 0; wasGrounded = false;
            eyeVelocity = 0; lookWasActive = false;
            View.transform.localPosition = Vector3.up * eyeHeight;
            GetComponent<HitboxRig>()?.RefreshPose();
            Physics.SyncTransforms();
        }
        void ApplyLookRotation()
        {
            View.transform.localRotation = Quaternion.Euler(Mathf.Clamp(pitch - recoil.y*CameraRecoilShare, -pitchLimit, pitchLimit), recoil.x*CameraRecoilShare, 0);
        }
        public void AddRecoil(float degrees, float sideways = 0)
        {
            if (degrees <= 0) return;
            // 与鼠标基准角分离，停火后回正；上抬与横摆都有硬上限。
            recoil.y = Mathf.Clamp(recoil.y + degrees, 0, maximumRecoilPitch);
            recoil.x = Mathf.Clamp(recoil.x + sideways, -maximumRecoilYaw, maximumRecoilYaw);
            recoilVelocity = Vector2.zero;
            if (View != null && CanControl) ApplyLookRotation();
        }
    }
}
