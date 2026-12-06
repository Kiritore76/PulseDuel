using UnityEngine;

namespace PulseDuel
{
    public sealed partial class EquipmentModel
    {
        public Transform OneXAnchor {get;private set;}
        public Transform OneXMountContact {get;private set;}
        void WidenGunBody(WeaponDefinition weapon)
        {
            if(weapon.IsMelee || weapon.Kind==WeaponKind.Sniper)return;
            float width=weapon.Kind==WeaponKind.Pistol?1.85f:2f;
            foreach(Transform part in transform)
            {
                string name=part.name.ToLowerInvariant();
                if(name.Contains("barrel") || name.Contains("muzzle") || name.Contains("bore") || name.Contains("induction") || name.Contains("crown") || name.Contains("throat"))continue;
                var p=part.localPosition;p.x*=width;part.localPosition=p;
                var s=part.localScale;s.x*=width;part.localScale=s;
            }
        }
        void BuildOneXOptic(WeaponDefinition weapon)
        {
            if(weapon.IsMelee || weapon.Kind==WeaponKind.Sniper)return;
            var optic=new GameObject("One X reflex optic").transform;optic.SetParent(transform,false);
            const float z=-.025f;
            // 从真实枪身网格求出安装面的高度，避免用固定 y 产生悬空镜座。
            float seat=ReceiverSurface(z);
            optic.localPosition=new Vector3(0,seat+.04f,z);
            float width=weapon.Kind==WeaponKind.Pistol?.046f:.058f;
            Part("Reflex rail mount",optic,new Vector3(0,-.035f,0),new Vector3(width,.014f,.045f),steel);
            OneXMountContact=Part("Direct rail contact plate",optic,new Vector3(0,-.04f,0),new Vector3(width*.98f,.012f,.05f),steel).transform;
            for(int side=-1;side<=1;side+=2)
                Part("Reflex side post",optic,new Vector3(side*(width*.5f-.0035f),0,0),new Vector3(.007f,.056f,.028f),body);
            Part("Reflex upper hood",optic,new Vector3(0,.03f,0),new Vector3(width,.009f,.028f),body);
            Part("Reflex emitter housing",optic,new Vector3(0,-.024f,-.014f),new Vector3(.014f,.009f,.02f),rubber);
            // 镜窗留空，真实场景保持可见；HUD 红点与摄像机伤害射线重合。
            OneXAnchor=optic;
        }
        float ReceiverSurface(float z)
        {
            float top=float.NegativeInfinity;
            foreach(var filter in GetComponentsInChildren<MeshFilter>())
            {
                if(filter.name!="Continuous receiver backbone" && filter.name!="Faceted slide" && filter.name!="Tubular upper receiver" && filter.name!="Upper rail machined shoulder")continue;
                var mesh=filter.sharedMesh;var v=mesh.vertices;var triangles=mesh.triangles;
                for(int i=0;i<triangles.Length;i+=3)
                {
                    var a=transform.InverseTransformPoint(filter.transform.TransformPoint(v[triangles[i]]));
                    var b=transform.InverseTransformPoint(filter.transform.TransformPoint(v[triangles[i+1]]));
                    var c=transform.InverseTransformPoint(filter.transform.TransformPoint(v[triangles[i+2]]));
                    float d=(b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z);if(Mathf.Abs(d)<.0000001f)continue;
                    float u=((b.z-c.z)*(-c.x)+(c.x-b.x)*(z-c.z))/d;
                    float w=((c.z-a.z)*(-c.x)+(a.x-c.x)*(z-c.z))/d;float t=1-u-w;
                    if(u>=-.0001f && w>=-.0001f && t>=-.0001f)top=Mathf.Max(top,a.y*u+b.y*w+c.y*t);
                }
            }
            return float.IsNegativeInfinity(top)?.04f:top;
        }
    }
}
