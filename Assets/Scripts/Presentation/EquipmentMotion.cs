using UnityEngine;

namespace PulseDuel
{
    [DefaultExecutionOrder(60)]
    public sealed class EquipmentMotion : MonoBehaviour
    {
        EquipmentModel rig; Rifle weapon; FirstPersonController player;  Vector3 rest; Renderer[] renderers; float shotAt=-20; bool wasReloading,tossed;float slashStart=-20;int slashIndex;
        public bool IsSlashing => Time.time-slashStart<.5f;
        public int SlashDirection => slashIndex%2==0?-1:1;
        public float SlashProgress => Mathf.Clamp01((Time.time-slashStart)/.5f);
        float aimBlend;
        public void Initialize(EquipmentModel model,Rifle gun,FirstPersonController owner){rig=model;weapon=gun;player=owner;rest=transform.localPosition;renderers=GetComponentsInChildren<Renderer>();weapon.Shot+=OnShot;}
        void OnShot(bool hit){shotAt=Time.time;rig.Discharge();}
        void OnDestroy(){if(weapon!=null)weapon.Shot-=OnShot;}
        public void Slash(){slashStart=Time.time;slashIndex++;}
        public static void HorizontalSlash(float t,int direction,out Vector3 position,out Quaternion rotation)
        {
            // 预备—横扫—收势。只给少量手腕倾斜，刀尖主要沿水平方向移动。
            float x,yaw,envelope;
            if(t<.12f) { float a=Mathf.SmoothStep(0,1,t/.12f);x=.13f*a;yaw=-28*a;envelope=a; }
            else if(t<.62f) { float a=Mathf.SmoothStep(0,1,(t-.12f)/.5f);x=Mathf.Lerp(.13f,-.3f,a);yaw=Mathf.Lerp(-28,62,a);envelope=1; }
            else { float a=Mathf.SmoothStep(0,1,(t-.62f)/.38f);x=Mathf.Lerp(-.3f,0,a);yaw=Mathf.Lerp(62,0,a);envelope=1-a; }
            position=new Vector3(-direction*x,-.012f*envelope,-.035f*envelope);
            rotation=Quaternion.Euler(-2*envelope,direction*yaw,-direction*4*envelope);
        }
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
            bool slash=weapon.Definition.IsMelee && IsSlashing;
            float tilt=weapon.IsReloading?Mathf.Sin(p*Mathf.PI):0;float recoil=weapon.Definition.IsMelee?0:Mathf.Exp(-(Time.time-shotAt)*24);
            HorizontalSlash(SlashProgress,SlashDirection,out var cutPosition,out var cutRotation);
            transform.localRotation=slash?cutRotation:Quaternion.Euler(-tilt*24-recoil*3,0,-tilt*35);
            transform.localPosition=rest+(slash?cutPosition:new Vector3(-tilt*.1f,tilt*.18f,-recoil*.035f+tilt*.1f));
            var loadout=player.GetComponent<PlayerLoadout>();
            if(loadout!=null && loadout.IsSwitching)
            {loadout.Pose(weapon,out var offset,out var drawRotation);transform.localPosition+=offset;transform.localRotation*=drawRotation;}
            if(rig.DrawSheath!=null)
            {
                bool switching=loadout!=null && loadout.IsSwitching;
                float draw=switching?(loadout.Progress<.28f?1-loadout.Progress/.28f:(loadout.Progress-.28f)/.72f):1;
                draw=Mathf.SmoothStep(0,1,draw);
                rig.DrawSheath.gameObject.SetActive(switching && draw<.92f);
                rig.DrawSheath.localPosition=Vector3.forward*(draw*rig.SheathTravel)+Vector3.left*(draw*.04f);
            }
            // FOV 平滑与枪模隐藏独立于镜片 UI；枪械晃动不影响摄像机射线。
            player.View.fieldOfView=Mathf.Lerp(player.View.fieldOfView,weapon.TargetFieldOfView,1-Mathf.Exp(-18*Time.deltaTime));
            aimBlend=Mathf.MoveTowards(aimBlend,weapon.IsOneX?1:0,Time.deltaTime*8);
            foreach(var r in renderers)
            {
                string name=r.name.ToLowerInvariant();
                bool shoulderStock=name.Contains("stock") || name.Contains("recoil pad") || name.Contains("cheek riser");
                bool backupSight=name.Contains("rear sight") || name.Contains("front sight") || name.Contains("drum sight") || name.Contains("folded sight");
                // 贴肩瞄准时枪托位于摄像机后下方，不让放大的枪托切进近裁剪面遮住整个画面。
                r.enabled=!weapon.IsMagnified && !(aimBlend>.5f && (shoulderStock || backupSight));
            }
            if(!weapon.Definition.IsMelee && !weapon.IsReloading)transform.localPosition+=new Vector3(Mathf.Sin(Time.time*9)*.003f,Mathf.Cos(Time.time*18)*.002f,0)*Mathf.Clamp01(player.PlanarSpeed/6);
            if(rig.OneXAnchor!=null && aimBlend>0)
            {
                transform.localRotation=Quaternion.Slerp(transform.localRotation,Quaternion.identity,aimBlend);
                var centre=player.View.transform.InverseTransformPoint(rig.OneXAnchor.position);
                // 贴眼观察镜窗，不再隔着整段枪托远看；仅调整枪模，摄像机不穿过场景碰撞。
                const float distance=.22f;
                transform.localPosition+=(new Vector3(0,0,distance)-centre)*aimBlend;
            }
            player.GetComponent<WeaponObstruction>()?.Apply(transform,weapon.Muzzle);
            rig.UpdateOperatorArms();
        }
    }
}






