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
        public float MoveMultiplier => IsMelee ? 1.15f : Kind==WeaponKind.Sniper ? .82f : Kind==WeaponKind.Rifle ? .94f : Kind==WeaponKind.Pistol ? 1.04f : 1;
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
        public static bool InfiniteReserve => true;
        public static readonly WeaponDefinition[] All =
        {
            new WeaponDefinition(WeaponKind.Sniper, "SNIPER", 3, 15, 70, .75f, 2.6f, 150, 3f, false, .65f, 1.2f),
            new WeaponDefinition(WeaponKind.Pistol, "PISTOL", 9, 45, 18, 4, 1.4f, 60, 2f, false, .35f, .9f),
            new WeaponDefinition(WeaponKind.Rifle, "RIFLE", 20, 80, 14, 7.5f, 2, 100, 1.95f, true, .42f, 1),
            new WeaponDefinition(WeaponKind.Smg, "SMG", 24, 96, 9, 11, 1.8f, 45, 1.15f, true, .55f, 1.25f),
            new WeaponDefinition(WeaponKind.Knife, "KNIFE DUEL", 0, 0, 40, 1.8f, 0, 2.4f, 0, false, 0, 0)
        };
        public static WeaponDefinition Get(WeaponKind kind) => All[(int)kind];
    }
}
