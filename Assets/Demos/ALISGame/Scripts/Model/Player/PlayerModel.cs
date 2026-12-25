using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    // 管理冲刺、威胁奖励、能量、连击、换区重置以及关联的生命与武器状态。
    internal sealed class PlayerModel
    {
        readonly CombatBalance balance;
        readonly float dashCooldown;
        public readonly BattleEvents Events = new BattleEvents();
        public Progress Progress { get; private set; }

        public PlayerModel(CombatBalance balance, float dashCooldown)
        {
            this.balance = balance;
            this.dashCooldown = dashCooldown;
            Health = new HealthModel(Events);
            Weapon = new WeaponModel(balance, Events);
            Events.Wounded += () => shake = .09f;
        }

        public void SetProgress(Progress progress) => Progress = progress;

        public readonly HealthModel Health;
        public readonly WeaponModel Weapon;
        public bool Equipped(int id) => loadout != null && loadout.Equipped(id);
        public float dash, dodge, pulse, kick, shake, hitMark;
        public Vector3 look;
        public ChipLoadout loadout { get; private set; }
        public int MaxHealth => loadout?.MaxHealth ?? 100;
        public bool CanCharge => Progress == null || Progress.Clear(1);
        public bool CanPulse => Progress == null || Progress.HasPower;
        public float DashLimit => loadout?.DashTime(dashCooldown) ?? dashCooldown;
        public float PulseRadius => loadout?.PulseRadius(balance.pulseRadius) ?? balance.pulseRadius;

        public void BindLoadout(ChipLoadout equipment)
        {
            loadout = equipment;
            RefreshSkills();
        }

        public void RefreshSkills() => Events.Refresh();
        public void TickCooldowns(float dt)
        {
            Health.Tick(dt, Equipped(ChipCatalog.Shield));
            Weapon.shot -= dt;
            hitMark -= dt;
            dash = Max(0, dash - dt);
            dodge = Max(0, dodge - dt);
            pulse = Max(0, pulse - dt);
            kick = Max(0, kick - dt * 7);
            shake = MoveTowards(shake, 0, dt * .85f);
        }

        // 普通换区保留生命和冲刺、脉冲冷却；复活时才完整重置。
        public void ResetTimers(bool full)
        {
            Weapon.shot = Weapon.charge = kick = shake = Health.hurt = hitMark = dodge = 0;
            if (full)
            {
                Health.hp = MaxHealth;
                dash = pulse = Health.immune = 0;
            }
        }

        public float SwordRadius => balance.swordRadius;

        public int power, combo;
        public float closeUp, evadeWindow, evadeFlash, comboTime, arrival, rewardTime;
        public Vector3 evadeOrigin;
        public string rewardName, rewardEffect, rewardKey;
        public bool Casting => Weapon.Casting;
        public bool Perfect => Weapon.IsPerfect(loadout?.ExtraWindow ?? 0);

        public void ResetCombat(bool resetPower)
        {
            Events.ResetCombat();
            Health.EnterRoom();
            if (resetPower)
                power = 0;
            Weapon.windup = -1;
            combo = 0;
            closeUp = evadeWindow = evadeFlash = comboTime = arrival = rewardTime = Weapon.fullAge = 0;
        }

        // 前摇和提示使用有效时间，闪避窗口和连击使用减速后的战斗时间。
        public void Advance(FrameTime time)
        {
            float real = time.Active, dt = time.Combat;
            if (Casting)
                Weapon.windup = Max(0, Weapon.windup - real);
            closeUp = MoveTowards(closeUp, Casting ? 1 : 0, real * (Casting ? 2.5f : 4));
            evadeFlash = Max(0, evadeFlash - real);
            evadeWindow = Max(0, evadeWindow - dt);
            arrival = Max(0, arrival - real);
            rewardTime = Max(0, rewardTime - real);
            comboTime = Max(0, comboTime - dt);
            if (comboTime <= 0)
                combo = 0;
            if (Health.hurt < .21f)
                Health.playerLoss = Max(0, Health.playerLoss - dt * 65);
        }

        public void Gain(int amount)
        {
            power = Min(100, power + amount);
        }

        public void StartEvade(Vector3 position, Vector3 dashDir)
        {
            evadeOrigin = position;
            // 先检查旧无敌状态，再赋予冲刺保护，避免入场保护也能换取闪避奖励。
            evadeWindow = Health.immune <= 0 ? balance.evadeWindow : 0;
            dodge = balance.dashDuration;
            dash = DashLimit;
            Health.immune = Max(Health.immune, balance.dashImmunity);
            Events.OnRoll(dashDir);
        }

        public void BeamThreat(Vector3 position, Vector3 start, Vector3 dir, float length, float width, int damage)
        {
            Threat(InLane(position, start, dir, length, width), InLane(evadeOrigin, start, dir, length, width), damage);
        }

        public void Threat(bool contact, bool atStart, int damage)
        {
            // 当前位置或冲刺起点有危险都算成功，立刻关窗以免同帧多枚子弹重复发奖。
            if (evadeWindow > 0 && (contact || atStart))
            {
                evadeWindow = 0;
                Gain(balance.evadeEnergy);
                dash = Max(0, dash - DashLimit * balance.evadeRefund);
                Events.SlowFor(.36f);
                evadeFlash = .78f;
                Events.OnPerfectDodge();
            }

            // 起点受威胁只发奖励，当前位置真正命中才交给无敌和护盾判定。
            if (contact)
                Hurt(damage);
        }

        public void Hurt(int damage) => Health.Hurt(damage, MaxHealth, loadout);

        public void Knockout(EnemyKind kind, bool sword)
        {
            if (!sword)
                Gain(balance.killEnergy);
            combo++;
            comboTime = 3.2f;
            if (kind == EnemyKind.Sentinel || kind == EnemyKind.Elite)
                Events.SlowFor(.42f);
        }

        public void Reward(string title, string effect, string key)
        {
            rewardName = title;
            rewardEffect = effect;
            rewardKey = key;
            rewardTime = 3.6f;
        }
    }
}
