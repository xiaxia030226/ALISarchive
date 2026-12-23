using UnityEngine;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    // 保存射击间隔、蓄力百分比、满蓄等待、必杀前摇和目标。
    internal sealed class WeaponModel
    {
        readonly CombatBalance balance;
        readonly BattleEvents events;
        public float shot, charge, fullAge;
        // 负数表示空闲，零表示前摇完成、等待控制器在本帧发射。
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
            // 跨过满蓄阈值的余量算进完美窗口，避免低帧率白送一帧。
            fullAge = elapsedCharge - duration;
            events.OnChargeReady();
        }
    }
}
