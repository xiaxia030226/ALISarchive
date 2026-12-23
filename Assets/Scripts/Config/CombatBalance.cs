using UnityEngine;

namespace SkyDeck
{
    // 统一伤害曲线、机型数值与阶段阈值。运行时还要看场景绑定的资源值。
    [CreateAssetMenu(menuName = "Sky Deck/战斗数值")]
    public sealed class CombatBalance : ScriptableObject
    {
        [Header("射击与蓄力")]
        [Min(1)] public int normalDamage = 16;
        [Min(0)] public int partialChargeBonus = 70;
        [Min(1)] public int fullDamage = 120, perfectDamage = 180;
        [Min(.01f)] public float shotInterval = .155f, chargeDelay = .24f, chargeTime = .98f;
        [Range(.01f, 1)] public float piercingThreshold = .75f;
        [Min(0)] public float perfectWindow = .2f;

        [Header("脉冲与必杀")]
        [Min(1)] public int pulseDamage = 60, swordDamage = 420;
        [Min(.01f)] public float pulseRadius = 4.75f, swordWindup = .68f, swordRadius = 1.28f;

        [Header("训练场生命值")]
        [Min(1)] public int trainingScout = 48, trainingGuard = 100;

        [Header("冒险生命值")]
        [Min(1)] public int scout = 72, guard = 160, marksman = 95, mine = 48, sentinel = 2550;

        [Header("敌人攻击")]
        [Min(.01f)] public float scoutInterval = 3.1f, guardInterval = 3.7f, marksmanInterval = 3.3f;
        [Min(0)] public float waveAcceleration = .22f;
        [Min(1)] public int bulletDamage = 12, laserDamage = 18, mineDamage = 18, barrierDamage = 10;
        [Min(1)] public int rushDamage = 20, sweepDamage = 14;
        [Min(1)] public float coreMultiplier = 1.6f;

        [Header("冲刺与极限闪避")]
        [Min(.01f)] public float dashSpeed = 18, dashDuration = .16f, dashImmunity = .33f;
        [Min(0)] public float evadeWindow = .12f;
        [Range(0,1)] public float evadeRefund = .45f;
        [Range(0,100)] public int evadeEnergy = 20, normalEnergy = 2, pierceEnergy = 15, killEnergy = 8, coreEnergy = 10;

        [Header("巡航守卫")]
        [Range(.01f,.99f)] public float secondStage = .7f, thirdStage = .35f;
        [Min(.1f)] public float attackInterval = 2.15f;
        [Min(0)] public float stageAcceleration = .19f;
        [Range(1,64)] public int barrageCount = 16;
        [Min(.01f)] public float sweepDuration = 1.32f, sweepRecovery = 1.6f;
        [Min(.01f)] public float rushSpeed = 13, rushDuration = .55f, rushRecovery = 1;

        public int BossStage(float healthFraction) =>
            healthFraction > secondStage ? 1 : healthFraction > thirdStage ? 2 : 3;

        void OnValidate()
        {
            secondStage = Mathf.Max(.02f, secondStage);
            thirdStage = Mathf.Min(secondStage - .01f, thirdStage);
            evadeWindow = Mathf.Min(evadeWindow, dashImmunity);
        }

        [Header("特殊敌人")]
        [Min(1)] public int bulwark = 170, medic = 88, mortar = 110, phantom = 80;
        [Min(1)] public int turret = 130, carrier = 210, elite = 520, eliteShield = 140;
        [Min(1)] public int mortarDamage = 20, healAmount = 24;

        public int EnemyHealth(int kind)
        {
            switch ((EnemyKind)kind)
            {
                case EnemyKind.Scout: return scout;
                case EnemyKind.Guard: return guard;
                case EnemyKind.Marksman: return marksman;
                case EnemyKind.Mine: return mine;
                case EnemyKind.Sentinel: return sentinel;
                case EnemyKind.Bulwark: return bulwark;
                case EnemyKind.Medic: return medic;
                case EnemyKind.Mortar: return mortar;
                case EnemyKind.Phantom: return phantom;
                case EnemyKind.Turret: return turret;
                case EnemyKind.Carrier: return carrier;
                case EnemyKind.Elite: return elite;
                default: throw new System.ArgumentOutOfRangeException(nameof(kind));
            }
        }

        public int ShotDamage(float charge, bool perfect, int bonus)
        {
            if (charge < piercingThreshold)
                return normalDamage + bonus + Mathf.RoundToInt(partialChargeBonus * charge);
            return perfect ? perfectDamage : Mathf.RoundToInt(charge * fullDamage);
        }
    }
}
