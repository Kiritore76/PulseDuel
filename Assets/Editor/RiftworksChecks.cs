using System;
using UnityEngine;
using UnityEngine.AI;

namespace PulseDuel.Editor
{
    public static class RiftworksChecks
    {
        public static void Run(RoundManager game, Action<bool, string> check)
        {
            var arena = game.GetComponent<ArenaBuilder>();
            var floor = arena.Environment.Find("Floor").GetComponent<BoxCollider>();
            check(Mathf.Approximately(floor.bounds.size.x, 72) && Mathf.Approximately(floor.bounds.size.z, 64), "Arena floor expands to 72 by 64 metres");
            check(arena.Environment.GetComponentsInChildren<BoxCollider>().Length > 65, "Arena includes large buildings and complex cover groups");
            var body = game.Player.GetComponent<CharacterController>();
            bool enemyClear = true;
            foreach (var collider in Physics.OverlapCapsule(ArenaBuilder.EnemySpawn + Vector3.up * .45f,
                ArenaBuilder.EnemySpawn + Vector3.up * 1.45f, .44f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (collider.GetComponentInParent<Health>() == null) enemyClear = false;
            check(PassagePlacementSolver.Safe(ArenaBuilder.PlayerSpawn, body) && enemyClear, "Both enlarged-map spawn points have clear actor space");
            check(ArenaBuilder.ContainsFeet(new Vector3(-32, .04f, -27), .5f) && !ArenaBuilder.ContainsFeet(new Vector3(-36, .04f, 0), .5f),
                "Shared arena limits allow new outer lanes and reject boundary walls");
            var path = new NavMeshPath();
            foreach (var point in new[] { new Vector3(4, .1f, -2), new Vector3(-23, .1f, 9), new Vector3(23, .1f, -9),
                new Vector3(-23, 3.5f, 6), new Vector3(23, 3.5f, -6) })
            {
                check(NavMesh.SamplePosition(point, out var sample, .6f, NavMesh.AllAreas) &&
                    NavMesh.CalculatePath(ArenaBuilder.PlayerSpawn, sample.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete,
                    "AI route reaches room or rooftop " + point);
            }
            var ray = new Ray(new Vector3(-12, 1.6f, 2.5f), Vector3.right);
            check(PassagePlacementSolver.Solve(ray, PassageDirection.Through, body, 12, 4, out var through, out _),
                "Central building wall supports a safe outside-to-room shortcut");
            check(PassagePlacementSolver.Solve(ray, PassageDirection.Up, body, 12, 4, out var up, out _) && up.ExitFeet.y > 9.6f && up.ExitFeet.y < 9.8f,
                "Central exterior wall supports upward shortcut directly to roof");
            check(PassagePlacementSolver.Solve(new Ray(new Vector3(3, 1.6f, .5f), Vector3.up), PassageDirection.Through, body, 12, 4, out var ceiling, out _) &&
                ceiling.ExitFeet.y > 3.1f && ceiling.ExitFeet.y < 3.4f, "Ground-floor ceiling passage reaches the new second floor");
            check(PassagePlacementSolver.Solve(new Ray(new Vector3(3, 4.8f, .5f), Vector3.up), PassageDirection.Through, body, 12, 4, out var roof, out _) && roof.ExitFeet.y > 6.3f && roof.ExitFeet.y < 6.6f,
                "Second-floor ceiling passage reaches third floor");
            foreach (var point in new[] { new Vector3(3, 3.24f, .5f), new Vector3(0, 3.24f, -6) })
                check(NavMesh.SamplePosition(point, out var upper, .5f, NavMesh.AllAreas) && upper.position.y > 3.1f &&
                    NavMesh.CalculatePath(ArenaBuilder.PlayerSpawn, upper.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete,
                    "AI can use interior stairs to reach second floor or balcony " + point);
            check(PassagePlacementSolver.Solve(new Ray(new Vector3(-3.5f,1.6f,-1),Vector3.right),PassageDirection.Through,body,12,4,out through,out _), "Ground phase partition supports the detour shortcut");
            bool route = NavMesh.SamplePosition(through.EntryFeet, out var entry, .6f, NavMesh.AllAreas) &&
                NavMesh.SamplePosition(through.ExitFeet, out var exit, .6f, NavMesh.AllAreas) &&
                NavMesh.CalculatePath(entry.position, exit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
            float distance = 0;
            if (route) for (int i = 1; i < path.corners.Length; i++) distance += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            check(route && distance > Vector3.Distance(through.EntryFeet, through.ExitFeet) * 3,
                "Wall passage bypasses a ground detour over three times its length");
        }
    }
}
