using UnityEngine;

namespace SkyDeck
{
    // The saved mask is the single source of truth. A catalog change can reduce capacity.
    public sealed class ChipLoadout
    {
        readonly Progress state;
        public ChipCatalog Catalog { get; }
        public int Used { get; private set; }
        public int MaxHealth => 100 + (Equipped(ChipCatalog.Armor) ? Catalog.healthBonus : 0);
        public int DamageBonus => Equipped(ChipCatalog.Rounds) ? Catalog.damageBonus : 0;
        public float ChargeTime(float seconds) => Equipped(ChipCatalog.Charge) ? seconds * (100 - Catalog.chargeReduction) / 100 : seconds;
        public float DashTime(float seconds) => Equipped(ChipCatalog.Dash) ? seconds * (100 - Catalog.dashReduction) / 100 : seconds;
        public float PulseRadius(float radius) => Equipped(ChipCatalog.Pulse) ? Mathf.Round(radius * (100 + Catalog.pulseIncrease)) / 100 : radius;

        public ChipLoadout(Progress state, ChipCatalog catalog)
        {
            this.state = state;
            Catalog = catalog;
            int saved = state.equipped & state.found;
            state.equipped = 0;
            for (int i = 0; i < ChipCatalog.Count; i++)
                if (state.Has(i, saved) && CanEquip(i)) Toggle(i);
        }

        public bool Equipped(int id) => state.Using(id);
        public bool CanEquip(int id) => state.Has(id, state.found) && !Equipped(id)
            && Used + Catalog[id].cost <= Catalog.capacity;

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
