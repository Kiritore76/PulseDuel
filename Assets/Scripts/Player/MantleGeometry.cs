using UnityEngine;

namespace PulseDuel
{
    public static class MantleGeometry
    {
        public static float Seconds(float rise)=>Mathf.Lerp(.28f,.52f,Mathf.InverseLerp(.8f,2.8f,rise));
        public static bool Find(Vector3 feet,Vector3 forward,PassageShape body,float reach,float normalHeight,out Vector3 landing)
        {
            landing=default;
            if(!Physics.Raycast(feet+Vector3.up*.45f,forward,out var wall,reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ||
                Mathf.Abs(wall.normal.y)>.25f || wall.collider.GetComponentInParent<Health>()!=null)return false;
            var surface=wall.collider.GetComponent<ClimbableSurface>();float height=surface!=null?Mathf.Max(normalHeight,surface.Height):normalHeight;
            var probe=wall.point+forward*(body.Radius+.18f);probe.y=feet.y+height+.12f;
            if(!Physics.Raycast(probe,Vector3.down,out var top,height,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || top.normal.y<.85f)return false;
            landing=top.point+Vector3.up*.045f;float rise=landing.y-feet.y;
            if(rise<.4f || rise>height || !PassagePlacementSolver.Safe(landing,body) || !PassagePlacementSolver.StableSupport(landing,body))return false;
            var lifted=new Vector3(feet.x,landing.y+.08f,feet.z);
            return Clear(feet,lifted,body) && Clear(lifted,landing+Vector3.up*.08f,body);
        }
        public static bool Clear(Vector3 from,Vector3 to,PassageShape body)
        {
            var delta=to-from;if(delta.sqrMagnitude<.000001f)return true;
            foreach(var hit in Physics.CapsuleCastAll(from+Vector3.up*(body.Radius+.06f),from+Vector3.up*(body.Height-body.Radius),
                body.Radius-.025f,delta.normalized,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(!hit.transform.IsChildOf(body.Owner))return false;
            return true;
        }
        public static Vector3 Pose(Vector3 start,Vector3 landing,float progress)
        {
            if(landing.y<start.y)return Pose(landing,start,1-progress);
            var crest=new Vector3(start.x,landing.y+.08f,start.z);
            return progress<.55f?Vector3.Lerp(start,crest,Mathf.SmoothStep(0,1,progress/.55f)):
                Vector3.Lerp(crest,landing,Mathf.SmoothStep(0,1,(progress-.55f)/.45f));
        }
    }
}
