using UnityEngine;

namespace PulseDuel
{
    public enum HitRegion { Body, Head, Legs }

    public sealed class Hitbox : MonoBehaviour
    {
        [SerializeField] Health owner;
        [SerializeField] HitRegion region;
        public Health Owner => owner;
        public HitRegion Region => region;
        public float Multiplier => region == HitRegion.Head ? 1.5f : region == HitRegion.Legs ? .8f : 1;
        public void Initialize(Health health, HitRegion part) { owner = health; region = part; }
        public static HitRegion RegionOf(Collider collider) => collider.TryGetComponent<Hitbox>(out var box) ? box.Region : HitRegion.Body;
        public static float ScaleDamage(Collider collider, float damage) =>
            damage * (collider.TryGetComponent<Hitbox>(out var box) ? box.Multiplier : 1);
    }
}
