using UnityEngine;

namespace SkyDeck
{
    // 管理拥有和装备，计算容量、上限、加伤、充能和脉冲修正。
    // The saved mask is the single source of truth. A catalog change can reduce capacity.
    public sealed class ChipLoadout
    {
        readonly Progress state;
        public ChipCatalog Catalog { get; }
        public int Used { get; private set; }
        public int Capacity => Catalog.capacity + state.Expansions;
        public int MaxHealth => 100 + (Equipped(ChipCatalog.Armor) ? Catalog.healthBonus : 0)
            - (Equipped(ChipCatalog.Glass) ? Catalog.healthPenalty : 0);
        public float ExtraWindow => Equipped(ChipCatalog.Reload) ? Catalog.extraWindow : 0;
        public int ScaleDamage(int damage, int hp)
        {
            float bonus = Equipped(ChipCatalog.Glass) ? Catalog.glassBonus : 0;
            if (Equipped(ChipCatalog.Heart))
                bonus += Catalog.heartBonus * (1 - Mathf.Clamp01((float)hp / MaxHealth));
            return Mathf.RoundToInt(damage * (1 + bonus));
        }
        public int DamageBonus => Equipped(ChipCatalog.Rounds) ? Catalog.damageBonus : 0;
        public float ChargeTime(float seconds) => Equipped(ChipCatalog.Charge) ? seconds * (100 - Catalog.chargeReduction) / 100 : seconds;
        public float DashTime(float seconds) => Equipped(ChipCatalog.Dash) ? seconds * (100 - Catalog.dashReduction) / 100 : seconds;
        public float PulseRadius(float radius) => Equipped(ChipCatalog.Pulse) ? Mathf.Round(radius * (100 + Catalog.pulseIncrease)) / 100 : radius;

        public ChipLoadout(Progress state, ChipCatalog catalog)
        {
            this.state = state;
            Catalog = catalog;
            // 加载时按编号重建已装备集合，容量缩小时放不下的仍保留在背包。
            int saved = state.equipped & state.found;
            state.equipped = 0;
            for (int i = 0; i < ChipCatalog.Count; i++)
                if (state.Has(i, saved) && CanEquip(i)) Toggle(i);
        }

        public bool Equipped(int id) => state.Using(id);
        public bool CanEquip(int id) => state.Has(id, state.found) && !Equipped(id)
            && Used + Catalog[id].cost <= Capacity;

        // 先在局部变量里验证整套预设，任一芯片不合规都保留原搭配。
        public bool TryPreset(int[] ids)
        {
            int mask = 0, cost = 0;
            foreach (int id in ids)
            {
                if (!state.Has(id, state.found) || state.Has(id, mask)) return false;
                cost += Catalog[id].cost;
                mask |= 1 << id;
            }
            if (cost > Capacity) return false;
            Used = cost;
            state.equipped = mask;
            return true;
        }

        public bool Toggle(int id)
        {
            bool remove = Equipped(id);
            if (!remove && !CanEquip(id)) return false;
            Used += remove ? -Catalog[id].cost : Catalog[id].cost;
            state.equipped ^= 1 << id;
            return true;
        }

        public bool Collect(int id)
        {
            if (state.Has(id, state.found)) return false;
            state.found |= 1 << id;
            return Toggle(id);
        }
    }
}
