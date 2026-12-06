using UnityEngine;

namespace PulseDuel
{
    [DefaultExecutionOrder(-85)]
    public sealed class PlayerLoadout : MonoBehaviour
    {
        RoundManager game;FirstPersonController player;Rifle primary,knife,incoming;
        float began,acceptAfter;bool swapped;
        public bool IsSwitching { get; private set; }
        public float Progress => IsSwitching?Mathf.Clamp01((Time.time-began)/.5f):1;
        public void Initialize(RoundManager manager,Rifle gun,Rifle melee)
        {
            game=manager;player=GetComponent<FirstPersonController>();primary=gun;knife=melee;
            if(knife!=primary)knife.SetEquipped(false);
            acceptAfter=Time.unscaledTime+.25f;
        }
        public bool TryToggle()
        {
            if(game.State!=GameState.Playing || IsSwitching || primary==knife || player.IsClimbing ||
                game.Passage.IsAiming || game.Passage.IsTransiting || game.Passage.IsExitPhased)return false;
            incoming=game.Weapon==knife?primary:knife;game.Weapon.StopCombat();
            began=Time.time;IsSwitching=true;swapped=false;return true;
        }
        void Update()
        {
            if(game==null)return;
            if(IsSwitching)
            {
                if(game.State==GameState.Paused)return;
                if(game.State!=GameState.Playing){CancelTransition();return;}
                if(!swapped && Progress>=.28f)
                {game.Weapon.SetEquipped(false);incoming.SetEquipped(true);game.SetActiveWeapon(incoming);swapped=true;}
                if(Progress>=1){IsSwitching=false;game.Weapon.CanFire=true;}
                return;
            }
            if(player.CanControl && Time.unscaledTime>=acceptAfter && FpsInput.SwitchWeapon)TryToggle();
        }
        public void CancelTransition()
        {IsSwitching=false;if(game!=null && game.Weapon!=null)game.Weapon.SetScoped(false);}
        public void Pose(Rifle held,out Vector3 position,out Quaternion rotation)
        {
            position=Vector3.zero;rotation=Quaternion.identity;if(!IsSwitching)return;
            float p=Progress;
            if(!swapped)
            {float t=Mathf.SmoothStep(0,1,p/.28f);position=new Vector3(.06f,-.32f,-.09f)*t;rotation=Quaternion.Euler(20*t,-10*t,12*t);}
            else
            {
                float u=Mathf.SmoothStep(0,1,(p-.28f)/.72f),t=1-u;
                if(held.Model.GetComponent<EquipmentModel>().CompactMelee)
                {
                    position=t*t*t*new Vector3(-.66f,-.32f,-.18f)+3*t*t*u*new Vector3(-.48f,-.06f,-.11f)+3*t*u*u*new Vector3(-.12f,.03f,-.02f);
                    rotation=Quaternion.Slerp(Quaternion.Euler(20,-55,-38),Quaternion.identity,u);
                }
                else {position=new Vector3(held.Definition.IsMelee?.19f:.07f,-.3f,-.22f)*t;rotation=Quaternion.Euler(8*t,-32*t,18*t);}
            }
        }
    }
}
