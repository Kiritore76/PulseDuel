using UnityEngine;

namespace PulseDuel
{
    [RequireComponent(typeof(Health))]
    [DefaultExecutionOrder(-90)]
    public sealed class HitboxRig : MonoBehaviour
    {
        Health owner;
        CharacterController movement;
        BoxCollider[] boxes;
        float lastHeight = -1;
        [SerializeField,Range(.5f,1)] float horizontalScale=1;
        public float HorizontalScale=>horizontalScale;
        public void SetHorizontalScale(float scale){horizontalScale=Mathf.Clamp(scale,.5f,1);lastHeight=-1;RefreshPose();}
        public float Height => movement != null ? movement.height : 1.9f;
        void Awake() { owner = GetComponent<Health>(); movement = GetComponent<CharacterController>(); }
        void OnEnable() { owner.Died += DisableHitboxes; SetEnabled(!owner.IsDead); }
        void OnDisable() { if (owner != null) owner.Died -= DisableHitboxes; SetEnabled(false); }
        public void Initialize()
        {
            if (boxes != null) return;
            boxes = new[] { Create("Head Hitbox", HitRegion.Head), Create("Torso Hitbox", HitRegion.Body),
                Create("Left Arm Hitbox", HitRegion.Body), Create("Right Arm Hitbox", HitRegion.Body),
                Create("Left Leg Hitbox", HitRegion.Legs), Create("Right Leg Hitbox", HitRegion.Legs) };
            RefreshPose();
        }
        BoxCollider Create(string label, HitRegion region)
        {
            var go = new GameObject(label); go.transform.SetParent(transform, false);
            // Ignore Raycast 层上的触发器：不影响角色移动、站起检测或 AI 视线。
            // 武器通过 CombatRaycast 显式检测它们。
            go.layer = 2;
            var collider = go.AddComponent<BoxCollider>(); collider.isTrigger = true;
            go.AddComponent<Hitbox>().Initialize(owner, region);
            return collider;
        }
        void Update() => RefreshPose();
        public void RefreshPose()
        {
            if (boxes == null || Mathf.Approximately(lastHeight, Height)) return;
            lastHeight = Height;
            Pose(0, new Vector3(0, Height * .875f, 0), new Vector3(.56f, Height * .25f, .48f));
            Pose(1, new Vector3(0, Height * .535f, 0), new Vector3(.76f, Height * .43f, .54f));
            Pose(2, new Vector3(-.49f, Height * .535f, 0), new Vector3(.22f, Height * .34f, .32f));
            Pose(3, new Vector3(.49f, Height * .535f, 0), new Vector3(.22f, Height * .34f, .32f));
            Pose(4, new Vector3(-.22f, Height * .16f, 0), new Vector3(.27f, Height * .32f, .34f));
            Pose(5, new Vector3(.22f, Height * .16f, 0), new Vector3(.27f, Height * .32f, .34f));
        }
        void Pose(int index, Vector3 position, Vector3 size)
        {
            position.x*=horizontalScale;position.z*=horizontalScale;size.x*=horizontalScale;size.z*=horizontalScale;
            boxes[index].transform.localPosition = position; boxes[index].size = size;
        }
        void SetEnabled(bool value) { if (boxes != null) foreach (var box in boxes) if (box != null) box.enabled = value; }
        void DisableHitboxes() => SetEnabled(false);
        void OnDrawGizmosSelected()
        {
            if (boxes == null) return;
            var previous = Gizmos.matrix;
            foreach (var box in boxes)
            {
                if (box == null) continue;
                var region = box.GetComponent<Hitbox>().Region;
                Gizmos.color = region == HitRegion.Head ? Color.yellow : region == HitRegion.Legs ? Color.blue : Color.cyan;
                Gizmos.matrix = box.transform.localToWorldMatrix;
                Gizmos.DrawWireCube(box.center, box.size);
            }
            Gizmos.matrix = previous;
        }
    }
}
