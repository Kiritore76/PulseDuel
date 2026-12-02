namespace PulseDuel
{
    public enum WeaponKind { Sniper, Pistol, Rifle, Smg, Knife }

    // 玩家和 AI 引用同一个不可变定义，避免两套伤害/弹药参数逐渐偏离。
    public sealed class WeaponDefinition
    {
        public WeaponKind Kind { get; }
        public string Name { get; }
        public int Magazine { get; }
        public int Reserve { get; }
        public float Damage { get; }
        public float Rate { get; }
        public float ReloadTime { get; }
        public float Range { get; }
        public float Recoil { get; }
        public float WalkSpread { get; }
        public float SprintSpread { get; }
        public bool Automatic { get; }
        public bool IsMelee => Kind == WeaponKind.Knife;
        public WeaponDefinition(WeaponKind kind, string name, int magazine, int reserve, float damage,
            float rate, float reload, float range, float recoil, bool automatic, float walkSpread = .22f, float sprintSpread = .6f)
        {
            Kind = kind; Name = name; Magazine = magazine; Reserve = reserve;
            Damage = damage; Rate = rate; ReloadTime = reload; Range = range; Recoil = recoil; Automatic = automatic;
            WalkSpread = walkSpread; SprintSpread = sprintSpread;
        }
    }
    public static class WeaponCatalog
    {
        public static readonly WeaponDefinition[] All =
        {
            new WeaponDefinition(WeaponKind.Sniper, "SNIPER", 5, 20, 100, .8f, 2.6f, 150, 1.1f, false, .45f, .9f),
            new WeaponDefinition(WeaponKind.Pistol, "PISTOL", 12, 48, 25, 4, 1.4f, 60, .65f, false, .2f, .5f),
            new WeaponDefinition(WeaponKind.Rifle, "RIFLE", 30, 90, 20, 8, 2, 100, .55f, true),
            new WeaponDefinition(WeaponKind.Smg, "SMG", 35, 140, 13, 12, 1.8f, 45, .3f, true, .3f, .75f),
            new WeaponDefinition(WeaponKind.Knife, "KNIFE DUEL", 0, 0, 50, 1.8f, 0, 2.4f, 0, false, 0, 0)
        };
        public static WeaponDefinition Get(WeaponKind kind) => All[(int)kind];
    }
}
