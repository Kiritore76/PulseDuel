using UnityEngine;
using UnityEngine.AI;

namespace PulseDuel
{
    // AI 只对已发现的目标规划 Q，使用与玩家相同的几何/落脚检测。
    public sealed class EnemyPassage : MonoBehaviour
    {
        [SerializeField] float cooldown = 15, range = 12, thickness = 4, windup = .5f, travelSeconds = .5f, phaseSeconds = 1.25f;
        RoundManager game;
        EnemyAI ai;
        NavMeshAgent agent;
        Health health;
        CapsuleCollider body;
        FirstPersonController target;
        Transform round;
        PassagePlacement plan;
        PassageVisual entrance, exit;
        Vector3 start, destination;
        float readyAt, nextDecision, stateUntil, transitStart, phaseUntil, portalsUntil;
        enum SkillState { Idle, Approach, Windup, Transit }
        SkillState state;
        public bool ControlsMovement => state != SkillState.Idle || IsExitPhased;
        public bool IsTransiting => state == SkillState.Transit;
        public bool IsExitPhased => Time.time < phaseUntil;
        public bool IsPhased => IsTransiting || IsExitPhased;
        public float CooldownRemaining => Mathf.Max(0, readyAt - Time.time);
        public float TransitProgress => IsTransiting ? Mathf.Clamp01((Time.time - transitStart) / travelSeconds) : 0;
        public int CastCount { get; private set; }
        public Vector3 PlannedExit => plan.ExitFeet;
        public void Initialize(RoundManager manager, EnemyAI brain, Transform owner)
        {
            game = manager; ai = brain; round = owner; target = manager.Player;
            agent = GetComponent<NavMeshAgent>(); health = GetComponent<Health>(); body = GetComponent<CapsuleCollider>();
            ai.AttachPassage(this); nextDecision = Time.time + .6f;
        }
        bool Playing => game != null && game.State == GameState.Playing && health != null && !health.IsDead && !game.PlayerHealth.IsDead;
        void Update()
        {
            if (!Playing || !ai.CombatEnabled) return;
            if(GetComponent<EnemyClimber>()?.IsClimbing==true)return;
            if (entrance != null && Time.time >= portalsUntil) RemovePortals();
            if (IsExitPhased) { ai.StopMoving(); return; }
            if (state == SkillState.Approach)
            {
                if (Time.time > stateUntil || !Safe(plan.ExitFeet)) { Cancel(); return; }
                if (Vector3.Distance(transform.position, plan.EntryFeet) < .95f)
                { ai.StopMoving(); state = SkillState.Windup; stateUntil = Time.time + windup; ShowPortals(); }
                else if (agent.isOnNavMesh) { agent.isStopped = false; agent.stoppingDistance = .55f; agent.SetDestination(plan.EntryFeet); }
                return;
            }
            if (state == SkillState.Windup)
            {
                ai.StopMoving();
                if (Time.time < stateUntil) return;
                if (!Safe(plan.ExitFeet)) { Cancel(); return; }
                start = transform.position; destination = plan.ExitFeet; transitStart = Time.time;
                readyAt = Time.time + cooldown; CastCount++; state = SkillState.Transit;
                agent.updatePosition = false; body.enabled = false;
                CombatEffects.Sound(FeedbackSound.Ready, start); return;
            }
            if (state == SkillState.Transit)
            {
                float t = TransitProgress;
                transform.position = Vector3.Lerp(start, destination, Mathf.SmoothStep(0, 1, t));
                if (t < 1) return;
                FinishTransit(Safe(destination) ? destination : start);
                state = SkillState.Idle; phaseUntil = Time.time + phaseSeconds; nextDecision = readyAt; return;
            }
            if (Time.time < nextDecision || CooldownRemaining > 0 || !ai.HasDetectedTarget || target == null || game.PlayerHealth.IsPhased) return;
            nextDecision = Time.time + .6f;
            if (ai.HasLineOfSight() && Mathf.Abs(target.transform.position.y - transform.position.y) < 1.5f) return;
            if (TryFindPlan(out plan)) { state = SkillState.Approach; stateUntil = Time.time + 5; }
        }
        bool Safe(Vector3 feet)
        {
            Physics.SyncTransforms();
            return PassagePlacementSolver.Safe(feet, new PassageShape(body)) &&
                NavMesh.SamplePosition(feet, out var nav, .7f, NavMesh.AllAreas) && Mathf.Abs(nav.position.y - feet.y) < .2f;
        }
        public bool TryFindPlan(out PassagePlacement selected)
        {
            selected = default;
            if (!Playing || !ai.CombatEnabled || !ai.HasDetectedTarget || CooldownRemaining > 0) return false;
            var origin = transform.position + Vector3.up * 1.55f;
            var toward = target.transform.position + Vector3.up - origin;
            if (toward.sqrMagnitude < .1f) return false;
            var baseline = PathLength(transform.position, target.transform.position);
            float best = float.PositiveInfinity;
            for (int rayIndex = 0; rayIndex < 4; rayIndex++)
            {
                // 高楼目标也检查水平墙面；直接朝高处发射往往把入口选在半空。
                var direction = rayIndex==3 ? Vector3.ProjectOnPlane(toward,Vector3.up).normalized :
                    Quaternion.Euler(0, rayIndex == 0 ? 0 : rayIndex == 1 ? -25 : 25, 0) * toward.normalized;
                if(direction.sqrMagnitude<.1f)continue;
                for (int mode = 0; mode < 2; mode++)
                {
                    if (!PassagePlacementSolver.Solve(new Ray(origin, direction), (PassageDirection)mode, new PassageShape(body),
                        range, thickness, out var candidate, out _) || !Safe(candidate.ExitFeet)) continue;
                    float approach = PathLength(transform.position, candidate.EntryFeet);
                    float after = PathLength(candidate.ExitFeet, target.transform.position);
                    float cost = approach + after + 2;
                    if (approach > 10 || float.IsInfinity(cost) || baseline - cost < 3) continue;
                    bool higher = target.transform.position.y > transform.position.y + 1.5f;
                    if (candidate.ExitFeet.y > transform.position.y + 1 && !higher) continue;
                    if (cost < best) { best = cost; selected = candidate; }
                }
            }
            return !float.IsInfinity(best);
        }
        static float PathLength(Vector3 from, Vector3 to)
        {
            if (!NavMesh.SamplePosition(from, out var a, .8f, NavMesh.AllAreas) || !NavMesh.SamplePosition(to, out var b, .8f, NavMesh.AllAreas) ||
                Mathf.Abs(a.position.y - from.y) > .4f || Mathf.Abs(b.position.y - to.y) > .4f) return float.PositiveInfinity;
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return float.PositiveInfinity;
            float length = 0; for (int i = 1; i < path.corners.Length; i++) length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            return length;
        }
        void ShowPortals()
        {
            RemovePortals();
            entrance = PassageVisual.Create(round, PassagePlacementSolver.PortalCenter(plan.EntryFeet, plan.EntrySurface, plan.EntryNormal), plan.EntryNormal,false,plan.Mode);
            exit = PassageVisual.Create(round, PassagePlacementSolver.PortalCenter(plan.ExitFeet, plan.ExitSurface, plan.ExitNormal), plan.ExitNormal,false,plan.Mode);
            portalsUntil = Time.time + 8;
            CombatEffects.Feedback?.Burst(plan.EntrySurface, plan.EntryNormal, new Color(.6f, .3f, 1), 20);
        }
        void FinishTransit(Vector3 feet)
        {
            if (agent != null && agent.enabled && gameObject.activeInHierarchy && agent.isOnNavMesh)
            {
                if (NavMesh.SamplePosition(feet, out var nav, .7f, NavMesh.AllAreas)) agent.Warp(nav.position);
                else agent.Warp(start);
                agent.updatePosition = true;
            }
            else transform.position = feet;
            if (body != null) body.enabled = health != null && !health.IsDead;
            Physics.SyncTransforms();
        }
        public void OnCombatDisabled()
        { if (game == null || game.State != GameState.Paused) Cancel(); }
        public void Cancel()
        {
            if (IsTransiting) FinishTransit(start);
            state = SkillState.Idle; phaseUntil = 0; RemovePortals();
            nextDecision = Time.time + .6f;
            if (agent != null && agent.enabled && agent.isOnNavMesh) { agent.updatePosition = true; agent.isStopped = true; }
        }
        void RemovePortals()
        {
            if (entrance != null) { entrance.gameObject.SetActive(false); Destroy(entrance.gameObject); }
            if (exit != null) { exit.gameObject.SetActive(false); Destroy(exit.gameObject); }
            entrance = exit = null;
        }
        void OnDisable() => Cancel();
    }
}
