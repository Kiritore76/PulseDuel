using UnityEngine;
using UnityEngine.AI;

namespace PulseDuel
{
    [DefaultExecutionOrder(-40)]
    public sealed class EnemyClimber : MonoBehaviour
    {
        RoundManager game;EnemyAI brain;NavMeshAgent agent;CapsuleCollider body;MantleRoute[] routes;
        Vector3 start,landing;float progress,duration,avoidUntil;bool climbing;
        public bool IsClimbing=>climbing;
        public bool IsAvoidingClimb=>Time.time<avoidUntil;
        public int ClimbCount {get;private set;}
        public void Initialize(RoundManager manager,EnemyAI ai)
        {
            game=manager;brain=ai;agent=GetComponent<NavMeshAgent>();body=GetComponent<CapsuleCollider>();
            routes=game.GetComponent<ArenaBuilder>().Environment.GetComponentsInChildren<MantleRoute>();agent.autoTraverseOffMeshLink=false;
            int area=NavMesh.GetAreaFromName("Jump");if(area>=0)agent.SetAreaCost(area,1.4f);
        }
        void Update()
        {
            if(game==null || game.State==GameState.Paused)return;
            if(game.State!=GameState.Playing || !brain.CombatEnabled || GetComponent<Health>().IsDead || game.PlayerHealth.IsDead)
            {if(climbing)Cancel();return;}
            if(game.EnemyAbility!=null && game.EnemyAbility.ControlsMovement)return;
            if(!agent.enabled || !agent.isOnNavMesh)return;
            int jump=NavMesh.GetAreaFromName("Jump");if(jump>=0 && !IsAvoidingClimb)agent.SetAreaCost(jump,1.4f);
            if(!climbing)
            {
                if(!agent.isOnOffMeshLink){agent.autoTraverseOffMeshLink=false;return;}
                var data=agent.currentOffMeshLinkData;MantleRoute selected=null;
                foreach(var route in routes)if(route.Matches(data.startPos,data.endPos)){selected=route;break;}
                // 普通楼梯连接继续采用代理自带的越段处理，仅专门边沿播放攀爬。
                if(selected==null){agent.autoTraverseOffMeshLink=true;return;}
                var shape=new PassageShape(body);start=transform.position;
                landing=Vector3.Distance(start,selected.Bottom)<Vector3.Distance(start,selected.Top)?selected.Top:selected.Bottom;
                if(!PassagePlacementSolver.Safe(landing,shape)){AvoidBlockedClimb();return;}
                var middle=new Vector3(landing.y>start.y?start.x:landing.x,Mathf.Max(start.y,landing.y)+.08f,landing.y>start.y?start.z:landing.z);
                if(!MantleGeometry.Clear(start,middle,shape) || !MantleGeometry.Clear(middle,landing,shape)){AvoidBlockedClimb();return;}
                climbing=true;ClimbCount++;duration=MantleGeometry.Seconds(Mathf.Abs(landing.y-start.y));progress=0;
                agent.isStopped=true;agent.updatePosition=false;
                var forward=Vector3.ProjectOnPlane(landing-start,Vector3.up);if(forward.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(forward);
            }
            progress=Mathf.Clamp01(progress+Time.deltaTime/duration);var next=MantleGeometry.Pose(start,landing,progress);
            if(!MantleGeometry.Clear(transform.position,next,new PassageShape(body))){AvoidBlockedClimb();return;}
            transform.position=next;
            if(progress>=1)Finish(landing);
        }
        void Finish(Vector3 feet)
        {
            climbing=false;
            if(agent!=null && agent.enabled && agent.isOnNavMesh)
            {
                if(agent.isOnOffMeshLink)agent.CompleteOffMeshLink();agent.Warp(feet);agent.updatePosition=true;agent.autoTraverseOffMeshLink=false;
                agent.isStopped=!brain.CombatEnabled || game.State!=GameState.Playing;
            }
        }
        public void Cancel(){if(climbing)Finish(start);}
        void AvoidBlockedClimb()
        {
            climbing=false;avoidUntil=Time.time+3;
            // 不在越段状态直接 ResetPath（会立即完成链接）；先回到安全起点再改走缓坡。
            agent.Warp(start);agent.updatePosition=true;agent.ResetPath();agent.isStopped=false;
            int area=NavMesh.GetAreaFromName("Jump");if(area>=0)agent.SetAreaCost(area,100);
        }
    }
}
