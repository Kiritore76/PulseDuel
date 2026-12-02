using System;
using UnityEngine;

namespace PulseDuel
{
    [RequireComponent(typeof(Health))]
    public sealed class Armor : MonoBehaviour
    {
        [SerializeField, Min(0)] float maximum = 100;
        [SerializeField, Min(0)] float rechargeDelay = 4;
        [SerializeField, Min(0)] float rechargePerSecond = 20;
        Health health;
        float lastDamageTime;
        public float Maximum => maximum;
        public float RechargeRate => rechargePerSecond;
        public float Current { get; private set; }
        public float DelayRemaining => Mathf.Max(0, lastDamageTime + rechargeDelay - Time.time);
        public bool IsRecharging => health != null && !health.IsDead && Current < maximum && DelayRemaining <= 0;
        public event Action Broken;
        void Awake() { health = GetComponent<Health>(); Current = maximum; lastDamageTime = Time.time; }
        void Update()
        {
            // 使用游戏时间，暂停、选枪和胜负结束都不会继续回甲。
            if (!IsRecharging || Time.deltaTime <= 0) return;
            Current = Mathf.Min(maximum, Current + rechargePerSecond * Time.deltaTime);
        }
        internal float Absorb(float incoming)
        {
            // 无甲时再次受伤也重置脱战计时，避免交火中边掉血边回甲。
            lastDamageTime = Time.time;
            float absorbed = Mathf.Min(Current, incoming);
            bool wasArmored = Current > 0;
            Current = Mathf.Max(0, Current - absorbed);
            if (wasArmored && Current <= 0) Broken?.Invoke();
            return incoming - absorbed;
        }
    }
}
