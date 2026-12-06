using UnityEngine;

namespace PulseDuel
{
    public static class WeaponModels
    {
        public static Transform Build(Transform parent,WeaponDefinition weapon,Material metal,Material energy,bool firstPerson,out Transform muzzle,out GameObject flash,bool compactMelee=false)
        {
            var root=new GameObject(weapon.Name+" Model").transform;root.SetParent(parent,false);
            root.localPosition=firstPerson?(weapon.Kind==WeaponKind.Sniper?new Vector3(.22f,-.24f,.58f):weapon.IsMelee?new Vector3(.29f,-.34f,.63f):new Vector3(.22f,-.2f,weapon.Kind==WeaponKind.Rifle?.49f:.43f)):new Vector3(.5f,1.1f,.25f);
            // 只增加持枪模型的可读性；枪口、弹匣及换弹动作共用同一缩放。
            root.localScale=Vector3.one*(firstPerson?(weapon.IsMelee?1.1f:1.23f):.88f);
            if(firstPerson && compactMelee){root.localPosition=new Vector3(.26f,-.31f,.48f);root.localScale=Vector3.one;}
            root.gameObject.AddComponent<EquipmentModel>().Build(weapon,firstPerson,energy,out muzzle,out flash,compactMelee);return root;
        }
    }
}

