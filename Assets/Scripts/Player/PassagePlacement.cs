using UnityEngine;

namespace PulseDuel
{
    public enum PassageDirection { Through, Up }
    public struct PassagePlacement
    {
        public PassageDirection Mode;
        public Vector3 EntryFeet, ExitFeet, EntrySurface, ExitSurface, EntryNormal, ExitNormal;
    }
    public readonly struct PassageShape
    {
        public readonly Transform Owner;
        public readonly float Radius, Height;
        public PassageShape(CharacterController body) { Owner = body.transform; Radius = body.radius; Height = body.height; }
        public PassageShape(CapsuleCollider body) { Owner = body.transform; Radius = body.radius; Height = body.height; }
    }
    public static class PassagePlacementSolver
    {
        public const float SurfaceOffset = .105f;
        public static bool Solve(Ray aim, PassageDirection mode, CharacterController body, float range, float thickness,
            out PassagePlacement placement, out string error) => Solve(aim, mode, new PassageShape(body), range, thickness, out placement, out error);
        public static bool Solve(Ray aim, PassageDirection mode, PassageShape shape, float range, float thickness,
            out PassagePlacement placement, out string error)
        {
            placement = new PassagePlacement {Mode=mode}; error = "AIM AT SOLID COVER";
            if(mode!=PassageDirection.Through && mode!=PassageDirection.Up){error="UNKNOWN RIFT FORM";return false;}
            Physics.SyncTransforms();
            if (!Physics.Raycast(aim, out var front, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                front.collider.GetComponentInParent<Health>() != null) return false;
            placement.EntrySurface = front.point; placement.EntryNormal = front.normal;
            // 中央楼外立面有专门的屋顶出口；不扩大普通掩体的最大穿透厚度。
            if (mode == PassageDirection.Up && Mathf.Abs(front.normal.y) < .2f &&
                (front.collider.name == "Tower facade wing" || front.collider.name == "Tower side wing"))
            {
                var tower = front.collider.transform.parent.parent;
                if (tower.Find(CentralTower.Revision) != null)
                {
                    var roofProbe = front.point - front.normal * (shape.Radius + .55f);
                    roofProbe.y = tower.position.y + CentralTower.RoofHeight + 2;
                    if (!FindFeet(front.point, front.normal, shape, out placement.EntryFeet) ||
                        !Physics.Raycast(roofProbe, Vector3.down, out var roof, 2.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    { error = "ROOF EXIT NOT FOUND"; return false; }
                    placement.ExitFeet = roof.point + Vector3.up * .04f;
                    placement.ExitSurface = roof.point; placement.ExitNormal = Vector3.up;
                    if (roof.point.y < tower.position.y + CentralTower.RoofHeight - .1f ||
                        !Safe(placement.ExitFeet, shape) || !StableSupport(placement.ExitFeet, shape))
                    { error = "ROOF EXIT BLOCKED"; return false; }
                    error = "ROOFTOP READY"; return true;
                }
            }
            var direction = mode == PassageDirection.Up ? Vector3.up : -front.normal;
            if (Vector3.Dot(direction, front.normal) > .01f) { error = "DIRECTION POINTS OUT OF SURFACE"; return false; }
            var inside = front.point - front.normal * .05f;
            if (!front.collider.Raycast(new Ray(inside + direction * (thickness + .02f), -direction), out var back, thickness + .03f) ||
                Vector3.Dot(back.normal, direction) < .1f || Vector3.Distance(front.point, back.point) > thickness + .05f ||
                Vector3.Distance(front.point, back.point) < .08f)
            { error = "TOO THICK / NO EXIT IN THIS DIRECTION"; return false; }
            placement.ExitSurface = back.point; placement.ExitNormal = back.normal;
            if (!FindFeet(front.point, front.normal, shape, out placement.EntryFeet))
            { error = "NO SAFE ENTRANCE"; return false; }
            var surface = back.point;
            // 向上出口从薄墙边缘移入屋面；四点支撑检查避免落地后再次滑落/碰撞抖动。
            if (back.normal.y > .7f && Mathf.Abs(front.normal.y) < .5f)
                surface += Vector3.ProjectOnPlane(-front.normal, Vector3.up).normalized * (shape.Radius + .1f);
            if (!FindFeet(surface, back.normal, shape, out placement.ExitFeet) ||
                back.normal.y > .7f && !StableSupport(placement.ExitFeet, shape))
            { error = "NO STABLE FLOOR / EXIT BLOCKED / ARENA BOUNDARY"; return false; }
            if (back.normal.y > .7f) placement.ExitSurface = placement.ExitFeet - Vector3.up * .04f;
            error = "READY"; return true;
        }
        static bool FindFeet(Vector3 surface, Vector3 normal, PassageShape shape, out Vector3 feet)
        {
            var probe = normal.y > .7f ? surface + Vector3.up * .35f : surface + normal * (shape.Radius + .3f) + Vector3.up * .3f;
            if (!Physics.Raycast(probe, Vector3.down, out var ground, 6.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || ground.normal.y < .7f)
            { feet = default; return false; }
            feet = ground.point + Vector3.up * .04f;
            return Safe(feet, shape);
        }
        public static bool Safe(Vector3 feet, CharacterController body) => Safe(feet, new PassageShape(body));
        public static bool Safe(Vector3 feet, PassageShape shape)
        {
            if (!ArenaBuilder.ContainsFeet(feet, shape.Radius + .15f)) return false;
            var hits = Physics.OverlapCapsule(feet + Vector3.up * shape.Radius, feet + Vector3.up * (shape.Height - shape.Radius),
                shape.Radius + .03f, ~0, QueryTriggerInteraction.Ignore);
            foreach (var hit in hits) if (!hit.transform.IsChildOf(shape.Owner)) return false;
            return Physics.Raycast(feet + Vector3.up * .12f, Vector3.down, out var support, .3f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && support.normal.y >= .7f;
        }
        public static bool StableSupport(Vector3 feet, PassageShape shape)
        {
            float inset = shape.Radius * .85f;
            for (int i = 0; i < 4; i++)
            {
                var offset = i < 2 ? Vector3.right * (i == 0 ? inset : -inset) : Vector3.forward * (i == 2 ? inset : -inset);
                if (!Physics.Raycast(feet + offset + Vector3.up * .12f, Vector3.down, out var floor, .25f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || floor.normal.y < .7f || Mathf.Abs(floor.point.y - feet.y + .04f) > .08f) return false;
            }
            return true;
        }
        public static Vector3 PortalCenter(Vector3 feet, Vector3 surface, Vector3 normal)
        {
            var center = normal.y > .7f ? feet : feet + Vector3.up;
            return center - normal * Vector3.Dot(center - surface, normal) + normal * (Mathf.Abs(normal.y)>.7f?.06f:SurfaceOffset);
        }
    }
}
