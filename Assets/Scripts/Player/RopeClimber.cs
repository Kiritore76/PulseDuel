using UnityEngine;

namespace PulseDuel
{
    [DefaultExecutionOrder(-70)]
    public sealed class RopeClimber : MonoBehaviour
    {
        [SerializeField, Min(1)] float speed = 5;
        RoundManager game;
        FirstPersonController player;
        RopeLift[] ropes;
        RopeLift active;
        float retryAt;
        bool atCrest;
        public bool IsClimbing => active != null;
        public string Hint => IsClimbing ? "ASCENDING / SPACE TO DROP" : Nearby() != null ? "E / RIDE ROPE TO ROOF" : "";
        public void Initialize(RoundManager manager)
        {
            game = manager; player = GetComponent<FirstPersonController>();
            ropes = game.GetComponent<ArenaBuilder>().Environment.GetComponentsInChildren<RopeLift>();
        }
        RopeLift Nearby()
        {
            if (ropes == null || game == null || player.IsClimbing || GetComponent<PlayerLoadout>()?.IsSwitching==true || game.State != GameState.Playing || game.Passage.IsAiming ||
                game.Passage.IsTransiting || game.Passage.IsExitPhased || Time.time < retryAt) return null;
            foreach (var rope in ropes) if (rope != null && Vector3.Distance(transform.position, rope.Bottom) < 1.7f) return rope;
            return null;
        }
        public bool TryAttach()
        {
            if (IsClimbing) return false;
            var rope=Nearby(); if(rope==null) return false;
            var body=GetComponent<CharacterController>();
            if (!PassagePlacementSolver.Safe(rope.Landing, body) || !player.SetCrouching(false)) return false;
            active=rope; atCrest=false; player.BeginClimb(); game.Weapon.SetScoped(false); return true;
        }
        void Update()
        {
            if(game==null || game.State==GameState.Paused) return;
            if(game.State!=GameState.Playing || game.PlayerHealth.IsDead) { if(IsClimbing) Detach(); return; }
            if(!IsClimbing) { if(FpsInput.Interact) TryAttach(); return; }
            if(FpsInput.Jump) { Detach(); return; }
            var target=atCrest?active.Landing:active.Crest;
            var next=Vector3.MoveTowards(transform.position,target,speed*Time.deltaTime);
            player.MoveOnRope(next);
            if(Vector3.Distance(next,target)>.005f) return;
            if(!atCrest) atCrest=true;
            else Detach();
        }
        public void Detach()
        {
            active=null; retryAt=Time.time+1; if(player!=null) player.EndClimb();
        }
    }
}
