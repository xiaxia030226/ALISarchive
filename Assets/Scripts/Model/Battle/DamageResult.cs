namespace SkyDeck
{
    // 携带本次命中的目标、数值、距离、蓄力和表现标签，供即时监听者使用。
    internal readonly struct DamageResult
    {
        public readonly Enemy Target;
        public readonly int Damage;
        public readonly float Distance, Energy;
        public readonly bool Core, Perfect, Sword;

        public DamageResult(Enemy target, int damage, float distance, float energy, bool core, bool perfect, bool sword)
        {
            Target = target;
            Damage = damage;
            Distance = distance;
            Energy = energy;
            Core = core;
            Perfect = perfect;
            Sword = sword;
        }
    }
}
