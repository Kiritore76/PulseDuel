using UnityEngine;

namespace PulseDuel
{
    [DefaultExecutionOrder(-90)]
    public sealed class WeaponObstruction : MonoBehaviour
    {
        RoundManager game;FirstPersonController player;float nearest=100;
        public bool IsBlocked {get;private set;}
        public float Amount {get;private set;}
        public void Initialize(RoundManager manager){game=manager;player=GetComponent<FirstPersonController>();}
        void Update()
        {
            if(game==null || game.State==GameState.Paused)return;
            RefreshProbe();float reach=game.Weapon!=null?game.Weapon.MuzzleRestReach:1;
            float target=IsBlocked?Mathf.InverseLerp(reach+.35f,.35f,nearest):0;
            Amount=target>Amount?target:Mathf.MoveTowards(Amount,target,Time.deltaTime*7);
        }
        public void RefreshProbe()
        {
            nearest=100;IsBlocked=false;
            if(game==null || game.Weapon==null || game.Weapon.Definition.IsMelee || !game.Weapon.IsEquipped)return;
            var camera=player.View.transform;float reach=game.Weapon.MuzzleRestReach+.35f;
            for(int i=0;i<3;i++)
            {
                var origin=camera.position+camera.right*(i==0?0:i==1?.22f:-.1f)-camera.up*(i==0?0:.18f);
                foreach(var overlap in Physics.OverlapSphere(origin,.1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    if(overlap.GetComponentInParent<Health>()==null)nearest=0;
                foreach(var hit in Physics.SphereCastAll(origin,.1f,camera.forward,reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    if(hit.collider.GetComponentInParent<Health>()==null)nearest=Mathf.Min(nearest,hit.distance);
            }
            IsBlocked=nearest<reach;
        }
        public void Apply(Transform model,Transform muzzle)
        {
            if(game.Weapon.Definition.IsMelee || Amount<=0)return;
            model.localPosition+=new Vector3(.13f,0,-.18f)*Amount;
            model.localRotation=Quaternion.Slerp(model.localRotation,Quaternion.Euler(-88,-5,10),Amount);
            // 近墙突然转身或冲刺也必须留出枪口余量，不等平滑动画完成才阻止穿模。
            if(IsBlocked)
            {
                float depth=Vector3.Dot(muzzle.position-player.View.transform.position,player.View.transform.forward);
                float maximum=Mathf.Max(.06f,nearest-.12f);
                if(depth>maximum)model.localPosition+=Vector3.back*(depth-maximum);
            }
        }
    }
}
