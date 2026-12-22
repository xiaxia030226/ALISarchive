using System;
using UnityEngine;

namespace SkyDeck
{
    // Per-session notifications. None of these subscriptions are static or survive a new game.
    internal sealed class BattleEvents
    {
        public event Action PerfectDodge, ChargeReady, ShieldHit, ShieldRaised, Wounded;
        public event Action<DamageResult> EnemyHit;
        public void Hit(DamageResult result) => EnemyHit?.Invoke(result);

        public event Action<Vector3> Roll;
        public event Action<float> SlowMotion;
        public event Action EquipmentChanged, Reset;

        public void OnPerfectDodge() => PerfectDodge?.Invoke();
        public void OnChargeReady() => ChargeReady?.Invoke();
        public void OnShieldHit() => ShieldHit?.Invoke();
        public void OnShieldRaised() => ShieldRaised?.Invoke();
        public void OnWounded() => Wounded?.Invoke();
        public void OnRoll(Vector3 direction) => Roll?.Invoke(direction);
        public void SlowFor(float seconds) => SlowMotion?.Invoke(seconds);
        public void Refresh() => EquipmentChanged?.Invoke();
        public void ResetCombat() => Reset?.Invoke();
    }
}
