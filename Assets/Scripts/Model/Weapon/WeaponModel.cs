using UnityEngine;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    internal sealed class WeaponModel
    {
        readonly CombatBalance balance;
        readonly BattleEvents events;
        public float shot, charge, fullAge;
        public float windup = -1;
        public Vector3 lockedTarget;
        public bool Casting => windup >= 0;
        public float Windup => balance.swordWindup;

        public WeaponModel(CombatBalance balance, BattleEvents events)
        {
            this.balance = balance;
            this.events = events;
        }

        public bool IsPerfect(float extraWindow) =>
            charge >= 1 && fullAge <= balance.perfectWindow + extraWindow;

        public void UpdateCharge(float dt, bool holding, ChipLoadout loadout)
        {
            if (charge >= 1)
            {
                fullAge += dt;
                return;
            }

            if (!holding)
                return;
            float duration = loadout?.ChargeTime(balance.chargeTime) ?? balance.chargeTime;
            float elapsedCharge = charge * duration + dt;
            charge = Min(1, elapsedCharge / duration);
            if (charge < 1)
                return;
            fullAge = elapsedCharge - duration;
            events.OnChargeReady();
        }
    }
}
