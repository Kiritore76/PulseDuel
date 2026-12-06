using UnityEngine;

namespace PulseDuel
{
    // 有限高度翻越：先抬升再越过边沿，整个路径用角色胶囊检测，不提供无敌。
    [DefaultExecutionOrder(-110)]
    public sealed class LedgeClimber : MonoBehaviour
    {
        [SerializeField,Range(.6f,2)] float maxHeight=1.45f;
        [SerializeField,Range(.5f,1.5f)] float reach=.95f;
        float duration;
        FirstPersonController player;
        CharacterController body;
        RoundManager game;
        Vector3 start,landing;
        float progress,retryAt;
        public bool IsMantling {get;private set;}
        public float MaximumHeight=>maxHeight;
        public string Hint=>IsMantling?"MANTLING":CanStart && FindLanding(out _)?"W + SPACE / MANTLE":"";
        public void Initialize(RoundManager manager)
        {game=manager;player=GetComponent<FirstPersonController>();body=GetComponent<CharacterController>();}
        bool CanStart=>game!=null && game.State==GameState.Playing && !game.PlayerHealth.IsDead &&
            !IsMantling && !player.IsClimbing && !player.IsInTransit && !player.IsCrouching && Time.time>=retryAt &&
            !game.Passage.IsAiming && !game.Passage.IsExitPhased && GetComponent<PlayerLoadout>()?.IsSwitching!=true;
        public bool FindLanding(out Vector3 feet)=>MantleGeometry.Find(transform.position,transform.forward,new PassageShape(body),reach,maxHeight,out feet);
        public bool TryBegin()
        {
            if(!CanStart || !Physics.Raycast(transform.position+Vector3.up*.12f,Vector3.down,out var ground,.3f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || ground.normal.y<.7f || !FindLanding(out landing))return false;
            start=transform.position;duration=MantleGeometry.Seconds(landing.y-start.y);progress=0;
            IsMantling=true;player.BeginClimb();game.Weapon.SetScoped(false);return true;
        }
        void Update()
        {
            if(!IsMantling)return;
            if(game.State==GameState.Paused)return;
            if(game.State!=GameState.Playing || game.PlayerHealth.IsDead){Finish(false);return;}
            progress=Mathf.Clamp01(progress+Time.deltaTime/duration);
            Vector3 next=MantleGeometry.Pose(start,landing,progress);
            if(!MantleGeometry.Clear(transform.position,next,new PassageShape(body))){Finish(false);return;}
            player.MoveOnRope(next);
            if(progress>=1)Finish(PassagePlacementSolver.Safe(landing,body));
        }
        void Finish(bool success)
        {
            player.MoveOnRope(success?landing:start);IsMantling=false;retryAt=Time.time+.3f;player.EndClimb();
        }
    }
}
