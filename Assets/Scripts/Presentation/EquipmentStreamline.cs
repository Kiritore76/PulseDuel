using UnityEngine;

namespace PulseDuel
{
    public sealed partial class EquipmentModel
    {
        void Streamline(WeaponDefinition weapon)
        {
            float length=weapon.Kind==WeaponKind.Sniper?.63f:weapon.Kind==WeaponKind.Pistol?.27f:weapon.Kind==WeaponKind.Smg?.35f:.45f;
            foreach(var r in GetComponentsInChildren<Renderer>())
                if(r.name=="Picatinny tooth" || r.name=="Rear sight")r.gameObject.SetActive(false);
            if(!weapon.IsMelee)
            {
                var rail=Part("Swept dorsal spine",transform,new Vector3(0,.074f,-length*.02f),new Vector3(.09f,.035f,length*.78f),body);
                var mesh=StreamlinedGeometry.Loft(new Vector3(.09f,.035f,length*.78f));owned.Add(mesh);rail.GetComponent<MeshFilter>().sharedMesh=mesh;
            }
            if(weapon.Kind!=WeaponKind.Sniper)return;
            var optics=new GameObject("Compact optic assembly").transform;optics.SetParent(transform,false);optics.localPosition=new Vector3(0,.085f,0);
            // 镜筒、镜片和发光调焦圈作为完整组件一起缩小，不留下悬空镜片。
            foreach(var child in GetComponentsInChildren<Transform>())
            {
                if(child==transform || child==optics || child.parent!=transform)continue;
                if(child.name.StartsWith("Scope ") || child.name.StartsWith("Optic ") || child.name.StartsWith("Optical ") || child.name=="Lens highlight" || child.name=="Turret knurl")
                    child.SetParent(optics,true);
            }
            optics.localScale=Vector3.one*.78f;
            Part("Optic saddle",transform,new Vector3(0,.105f,0),new Vector3(.075f,.06f,.14f),steel);
        }
    }
}
