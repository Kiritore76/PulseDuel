using System;
using UnityEngine;

namespace PulseDuel.Editor
{
    public static class HitRegionChecks
    {
        public static void Run(RoundManager game, Action<bool, string> check)
        {
            RunActor(game, false, check);
            RunActor(game, true, check);
        }
        static void RunActor(RoundManager game, bool playerShape, Action<bool, string> check)
        {
            var probe = new GameObject(playerShape ? "Player Hit Region Probe" : "Robot Hit Region Probe");
            probe.transform.SetParent(game.transform);
            probe.transform.position = new Vector3(-32, .1f, -24);
            GameObject cover = null;
            try
            {
                CharacterController movement = null;
                if (playerShape)
                {
                    movement = probe.AddComponent<CharacterController>();
                    movement.height = 1.8f; movement.radius = .35f; movement.center = Vector3.up * .9f;
                }
                else
                {
                    var capsule = probe.AddComponent<CapsuleCollider>();
                    capsule.height = 1.9f; capsule.radius = .45f; capsule.center = Vector3.up * .95f;
                }
                var health = probe.AddComponent<Health>();
                probe.AddComponent<Armor>();
                var rig = probe.AddComponent<HitboxRig>(); rig.Initialize();
                var regions = new[] { HitRegion.Head, HitRegion.Body, HitRegion.Body, HitRegion.Legs };
                float h = rig.Height;
                var points = new[] { new Vector3(0, h * .875f, 0), new Vector3(0, h * .535f, 0),
                    new Vector3(-.49f, h * .535f, 0), new Vector3(-.22f, h * .16f, 0) };
                float[] damages = { 30, 20, 20, 16 };
                for (int i = 0; i < points.Length; i++)
                {
                    var ray = new Ray(probe.transform.TransformPoint(points[i] + Vector3.forward * 3), Vector3.back);
                    bool hitTarget = CombatRaycast.Cast(ray, 4, null, out var hit) &&
                        hit.collider.GetComponent<Hitbox>()?.Owner == health && Hitbox.RegionOf(hit.collider) == regions[i];
                    check(hitTarget, (playerShape ? "Player" : "Robot") + " ray selects " + (i == 2 ? "arm" : regions[i].ToString()));
                    float before = health.TotalDurability;
                    health.TakeDamage(Hitbox.ScaleDamage(hit.collider, 20));
                    check(Mathf.Approximately(before - health.TotalDurability, damages[i]) && health.Current == 100,
                        "Region damage " + damages[i] + " applies to armor before health");
                }
                var selfRay = new Ray(probe.transform.position + Vector3.up * (h * .875f), Vector3.down);
                check(!CombatRaycast.Cast(selfRay, 1.1f, health, out _), "Shooter ignores its own hitboxes and movement capsule");
                if (movement != null)
                {
                    movement.height = 1; movement.center = Vector3.up * .5f; rig.RefreshPose();
                    var oldHeadRay = new Ray(probe.transform.position + new Vector3(0, 1.575f, 3), Vector3.back);
                    var crouchHeadRay = new Ray(probe.transform.position + new Vector3(0, .875f, 3), Vector3.back);
                    check(!CombatRaycast.Cast(oldHeadRay, 4, null, out _) &&
                        CombatRaycast.Cast(crouchHeadRay, 4, null, out var crouchHit) && Hitbox.RegionOf(crouchHit.collider) == HitRegion.Head,
                        "Crouch moves the head hitbox and clears old standing head position");
                    movement.height = 1.8f; movement.center = Vector3.up * .9f; rig.RefreshPose();
                }
                cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cover.name = "Hit Region Occlusion Test"; cover.transform.SetParent(game.transform);
                cover.transform.position = probe.transform.position + new Vector3(0, 1, 1.5f);
                cover.transform.localScale = new Vector3(2, 2, .2f);
                var blockedRay = new Ray(probe.transform.position + new Vector3(0, 1, 3), Vector3.back);
                check(CombatRaycast.Cast(blockedRay, 4, null, out var blocked) && blocked.collider.gameObject == cover &&
                    CombatRaycast.Cast(blockedRay, 4, null, out var meleeBlocked, .16f) && meleeBlocked.collider.gameObject == cover,
                    "Nearest cover blocks both regional bullets and melee sweeps");
                cover.SetActive(false);
                health.TakeDamage(1000);
                var deadRay = new Ray(probe.transform.position + new Vector3(0, h * .875f, 3), Vector3.back);
                check(!CombatRaycast.Cast(deadRay, 4, null, out _), "Dead actor hitboxes stop accepting hits");
            }
            finally
            {
                probe.SetActive(false); UnityEngine.Object.Destroy(probe);
                if (cover != null) { cover.SetActive(false); UnityEngine.Object.Destroy(cover); }
            }
        }
    }
}

