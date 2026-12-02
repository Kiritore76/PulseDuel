using System;
using UnityEngine;

namespace PulseDuel
{
    public interface IDamageable { void TakeDamage(float amount); }
    public readonly struct DamageReport
    {
        public readonly float ArmorDamage, HealthDamage;
        public readonly bool ArmorBroken;
        public float Total => ArmorDamage + HealthDamage;
        public DamageReport(float armor, float health, bool broken)
        { ArmorDamage = armor; HealthDamage = health; ArmorBroken = broken; }
    }

    public sealed class Health : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1)] float maximum = 100;
        public float Maximum => maximum;
        public float Current { get; private set; }
        public bool IsDead => Current <= 0;
        public bool IsPhased => GetComponent<FirstPersonController>()?.IsInTransit == true ||
            GetComponent<VoidPassage>()?.IsExitPhased == true || GetComponent<EnemyPassage>()?.IsPhased == true;
        public Armor Shield => GetComponent<Armor>();
        public float TotalDurability => Current + (Shield != null ? Shield.Current : 0);
        public event Action<float> Damaged;
        public event Action<DamageReport> DamageTaken;
        public event Action Died;
        void Awake() => Current = maximum;
        public void TakeDamage(float amount)
        {
            if (IsDead || IsPhased || amount <= 0 || float.IsNaN(amount) || float.IsInfinity(amount)) return;
            var armor = Shield;
            float armorBefore = armor != null ? armor.Current : 0;
            float remaining = armor != null ? armor.Absorb(amount) : amount;
            float before = Current;
            Current = Mathf.Max(0, Current - remaining);
            var report = new DamageReport(amount - remaining, before - Current,
                armorBefore > 0 && armor.Current <= 0);
            Damaged?.Invoke(report.Total);
            DamageTaken?.Invoke(report);
            if (IsDead) Died?.Invoke();
        }
    }
}
