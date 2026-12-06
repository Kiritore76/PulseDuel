using UnityEngine;

namespace PulseDuel
{
    [DefaultExecutionOrder(60)]
    public sealed class EquipmentMotion : MonoBehaviour
    {
        EquipmentModel rig; Rifle weapon; FirstPersonController player;  Vector3 rest; Renderer[] renderers; float shotAt=-20; bool wasReloading,tossed;float slashStart=-20;int slashIndex;
        public bool IsSlashing => Time.time-slashStart<.5f;
        public void Initialize(EquipmentModel model,Rifle gun,FirstPersonController owner){rig=model;weapon=gun;player=owner;rest=transform.localPosition;renderers=GetComponentsInChildren<Renderer>();weapon.Shot+=OnShot;}
        void OnShot(bool hit){shotAt=Time.time;rig.Discharge();}
        void OnDestroy(){if(weapon!=null)weapon.Shot-=OnShot;}
        public void Slash(){slashStart=Time.time;slashIndex++;}
        void LateUpdate()
        {
            if(rig==null || weapon==null || Time.deltaTime<=0)return;
                        float p=weapon.ReloadProgress;
            if(weapon.IsReloading && !wasReloading)tossed=false;
            if(weapon.IsReloading && p>.22f && !tossed && rig.Magazine!=null)
            {
                tossed=true;var old=Instantiate(rig.Magazine.gameObject,rig.Magazine.position,rig.Magazine.rotation,player.transform.parent);
                old.name="Discarded energy cell";old.SetActive(true);old.transform.localScale=rig.Magazine.lossyScale;
                old.AddComponent<DroppedEnergyCell>().Initialize(-player.transform.right*1.3f+Vector3.up*.35f+player.transform.forward*.25f);
            }
            if(rig.Magazine!=null)rig.Magazine.gameObject.SetActive(!weapon.IsReloading || p<.22f || p>.55f);
            wasReloading=weapon.IsReloading;
            float withdraw=weapon.IsReloading?Mathf.SmoothStep(0,1,Mathf.Clamp01(p/.22f))*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01((p-.55f)/.28f))):0;
            // 握把内的手枪弹匣沿插槽轴线抽出，避免横向切穿握把侧壁。
            bool pistol=weapon.Definition.Kind==WeaponKind.Pistol;
            Vector3 extraction=pistol?new Vector3(0,-withdraw*.22f,-withdraw*.039f):new Vector3(-withdraw*.16f,-withdraw*.19f,withdraw*.05f);
            if(rig.Magazine!=null){rig.Magazine.localPosition=rig.MagazineRest+extraction;rig.Magazine.localRotation=pistol?Quaternion.identity:Quaternion.Euler(withdraw*15,0,-withdraw*12);}
            if(rig.SupportHand!=null)rig.SupportHand.localPosition=Vector3.Lerp(rig.HandRest,rig.MagazineRest+rig.MagazineGripOffset+extraction+Vector3.left*.035f,weapon.IsReloading?Mathf.Sin(p*Mathf.PI):0);
            if(rig.Bolt!=null)rig.Bolt.localPosition=rig.BoltRest+Vector3.back*((weapon.IsReloading && p>.83f?Mathf.Sin((p-.83f)/.17f*Mathf.PI)*.07f:0)+Mathf.Exp(-(Time.time-shotAt)*35)*.025f);
            float swing=weapon.Definition.IsMelee?Mathf.Sin(Mathf.Clamp01((Time.time-slashStart)/.5f)*Mathf.PI):0;
            float direction=slashIndex%2==0?-1:1;
            float tilt=weapon.IsReloading?Mathf.Sin(p*Mathf.PI):0;float recoil=weapon.Definition.IsMelee?0:Mathf.Exp(-(Time.time-shotAt)*24);
            transform.localRotation=Quaternion.Euler(-tilt*24+swing*65-recoil*3,-direction*swing*45,-tilt*35-direction*swing*65);
            transform.localPosition=rest+new Vector3(-direction*swing*.2f-tilt*.1f,swing*.08f+tilt*.18f,-recoil*.035f+tilt*.1f);
            // FOV 平滑与枪模隐藏独立于镜片 UI；枪械晃动不影响摄像机射线。
            player.View.fieldOfView=Mathf.Lerp(player.View.fieldOfView,weapon.IsScoped?25:75,1-Mathf.Exp(-18*Time.deltaTime));
            foreach(var r in renderers)r.enabled=!weapon.IsScoped;
            if(!weapon.Definition.IsMelee && !weapon.IsReloading)transform.localPosition+=new Vector3(Mathf.Sin(Time.time*9)*.003f,Mathf.Cos(Time.time*18)*.002f,0)*Mathf.Clamp01(player.PlanarSpeed/6);
        }
    }
}






