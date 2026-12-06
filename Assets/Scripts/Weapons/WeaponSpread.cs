using UnityEngine;

namespace PulseDuel
{
    public static class WeaponSpread
    {
        // 移动速度取碰撞后的实际位移；站立完全精准，慢走到奔跑之间平滑增加。
        public static float Angle(WeaponDefinition definition, float speed, bool crouched, bool scoped, float walkSpeed = 5, float sprintSpeed = 8)
        {
            if (definition.IsMelee || speed <= .15f) return 0;
            float walk = Mathf.Max(.2f, walkSpeed);
            float angle = speed <= walk ? definition.WalkSpread * Mathf.InverseLerp(.15f, walk, speed) :
                Mathf.Lerp(definition.WalkSpread, definition.SprintSpread, Mathf.InverseLerp(walk, Mathf.Max(walk + .1f, sprintSpeed), speed));
            return angle * (crouched ? .55f : 1) * (scoped ? .25f : 1);
        }
        public static Vector3 Direction(Transform view, float degrees, Vector2 disk)
            => Direction(view.forward,view.up,degrees,disk);
        public static Vector3 Direction(Vector3 aim,Vector3 viewUp,float degrees,Vector2 disk)
        {
            var offset = Vector2.ClampMagnitude(disk, 1) * Mathf.Tan(Mathf.Clamp(degrees, 0, 5) * Mathf.Deg2Rad);
            var right=Vector3.Cross(viewUp,aim).normalized;var up=Vector3.Cross(aim,right).normalized;
            return (aim.normalized + right * offset.x + up * offset.y).normalized;
        }
    }
}
