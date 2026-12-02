using UnityEngine;

namespace PulseDuel
{
    public static class CombatRaycast
    {
        static readonly RaycastHit[] Buffer = new RaycastHit[64];
        public static bool Cast(Ray ray, float range, Health shooter, out RaycastHit closest, float radius = 0)
        {
            // 子碰撞体跟随角色 Transform 运动，开火时同步，以免命中上一物理帧的位置。
            Physics.SyncTransforms();
            int count = radius > 0 ? Physics.SphereCastNonAlloc(ray, radius, Buffer, range, ~0, QueryTriggerInteraction.Collide) :
                Physics.RaycastNonAlloc(ray, Buffer, range, ~0, QueryTriggerInteraction.Collide);
            RaycastHit[] hits = Buffer;
            if (count == Buffer.Length)
            {
                // 饱和时不能依赖无序截断结果，否则可能遗漏最近的墙。
                hits = radius > 0 ? Physics.SphereCastAll(ray, radius, range, ~0, QueryTriggerInteraction.Collide) :
                    Physics.RaycastAll(ray, range, ~0, QueryTriggerInteraction.Collide);
                count = hits.Length;
            }
            closest = default;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                var collider = hit.collider;
                if (collider == null || hit.distance >= nearest) continue;
                if (collider.TryGetComponent<Hitbox>(out var box))
                {
                    if (box.Owner == null || box.Owner == shooter || box.Owner.IsDead || box.Owner.IsPhased) continue;
                }
                else
                {
                    if (collider.isTrigger) continue;
                    var actor = collider.GetComponentInParent<Health>();
                    if (actor != null && (actor == shooter || actor.GetComponent<HitboxRig>() != null)) continue;
                }
                nearest = hit.distance; closest = hit;
            }
            return !float.IsPositiveInfinity(nearest);
        }
    }
}
