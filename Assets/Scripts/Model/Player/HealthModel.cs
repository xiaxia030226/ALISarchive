using static UnityEngine.Mathf;

namespace SkyDeck
{
    // 先检查无敌，再消耗护盾和生命，最后判断是否触发本房间的紧急护盾。
    internal sealed class HealthModel
    {
        readonly BattleEvents events;
        bool shieldUsed;
        public int hp;
        public float immune, hurt, playerLoss;
        public int Shield { get; private set; }
        public float ShieldTime { get; private set; }

        public HealthModel(BattleEvents events) => this.events = events;

        public void EnterRoom()
        {
            Shield = 0;
            ShieldTime = 0;
            shieldUsed = false;
            playerLoss = 0;
        }

        public void Tick(float dt, bool shieldEquipped)
        {
            ShieldTime = Max(0, ShieldTime - dt);
            if (ShieldTime <= 0 || !shieldEquipped) Shield = 0;
            immune -= dt;
            hurt = Max(0, hurt - dt);
        }

        public void Hurt(int damage, int maxHealth, ChipLoadout loadout)
        {
            if (immune > 0)
                return;
            // 先扣盾，完全吸收时只给短暂无敌，穿盾的余量才扣生命。
            if (Shield > 0)
            {
                int absorbed = Min(Shield, damage);
                Shield -= absorbed;
                damage -= absorbed;
                events.OnShieldHit();
                if (damage == 0) { immune = .35f; return; }
            }
            playerLoss += Min(hp, damage);
            hp = Max(0, hp - damage);
            // 护盾在扣血之后生成，不能抵消本次伤害或救回已死亡的角色。
            if (!shieldUsed && hp > 0 && hp * 100 <= maxHealth * 35 && loadout != null && loadout.Equipped(ChipCatalog.Shield))
            {
                shieldUsed = true;
                Shield = loadout.Catalog.shieldPoints;
                ShieldTime = loadout.Catalog.shieldDuration;
                events.OnShieldRaised();
            }
            immune = .68f;
            hurt = .34f;
            events.OnWounded();
        }
    }
}
