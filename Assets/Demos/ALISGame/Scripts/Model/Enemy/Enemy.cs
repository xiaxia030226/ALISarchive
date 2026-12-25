using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    // 单个敌人的生命、位置、姿态、目标、机型特征、减伤和基础移动。
    public enum EnemyKind
    {
        Scout,
        Guard,
        Marksman,
        Mine,
        Sentinel,
        Bulwark, Medic, Mortar, Phantom, Turret, Carrier, Elite
    }

    internal sealed class Enemy
    {
        Vector3 position;
        Quaternion rotation;
        public event System.Action<Vector3, Quaternion> PoseChanged;
        public event System.Action<bool> CloakChanged;
        public Vector3 Position
        {
            get => position;
            set { position = value; PoseChanged?.Invoke(position, rotation); }
        }
        public Quaternion Rotation
        {
            get => rotation;
            set { rotation = value; PoseChanged?.Invoke(position, rotation); }
        }

        public int hp, max;
        public int site = -1;
        public Vector3 home;
        public bool alert;
        public readonly EnemyKind kind;
        public Enemy(EnemyKind kind, Vector3 position, Vector3 target, int health, float delay, float phase)
        {
            this.kind = kind;
            this.position = position;
            rotation = Quaternion.LookRotation(BattleMath.Flat(target - position));
            hp = max = health;
            timer = delay;
            this.phase = phase;
            aim = rotation * Vector3.forward;
        }

        public int shield, cycles;
        public float revealed;
        public bool cloaked;
        public int echoMask;
        public Vector3 target;
        public bool Specialist => kind >= EnemyKind.Bulwark;
        public bool Large => Heavy || kind == EnemyKind.Elite || kind == EnemyKind.Carrier || kind == EnemyKind.Bulwark;
        public bool Beam => kind == EnemyKind.Turret || kind == EnemyKind.Marksman || (kind == EnemyKind.Elite && cycles % 3 == 2);
        public string Title => kind switch
        {
            EnemyKind.Bulwark => "盾卫",
            EnemyKind.Medic => "维修",
            EnemyKind.Mortar => "迫击炮",
            EnemyKind.Phantom => "隐形侦察",
            EnemyKind.Turret => "激光塔",
            EnemyKind.Carrier => "运输机",
            EnemyKind.Elite => shield > 0 ? "精英  盾 " + shield : "精英安保机",
            _ => ""
        };

        public void Reveal()
        {
            if (kind != EnemyKind.Phantom) return;
            revealed = 4;
            Cloak(false);
        }

        public void Cloak(bool hidden)
        {
            if (cloaked == hidden) return;
            cloaked = hidden;
            CloakChanged?.Invoke(hidden);
        }

        // 按伤害来源而非玩家当前位置判断正面，残响和电弧可能从侧后方命中。
        public int Mitigate(int damage, Vector3 origin)
        {
            if (kind == EnemyKind.Bulwark && Vector3.Dot(rotation * Vector3.forward, BattleMath.Flat(origin - position).normalized) > .4f)
                damage = Max(1, RoundToInt(damage * .3f));
            int absorbed = Min(shield, damage);
            shield -= absorbed;
            return damage - absorbed;
        }

        public float timer, phase, hit, wind, rush, loss;
        public Vector3 aim;
        public float Flash => hit > .115f ? 0 : hit;
        public bool Heavy => kind == EnemyKind.Guard;

        public const float LockTime = .55f;
        // Scouts and guards stop steering during the telegraphed part of their attack.
        public Vector3 Steer(Vector3 player, List<Enemy> nearby, float elapsed, float dt)
        {
            timer -= dt;
            hit -= dt;
            // 预警末段停止修正瞄准方向，给玩家留下横移躲避的机会。
            if (timer <= LockTime)
                return Vector3.zero;
            Vector3 offset = player - position;
            offset.y = 0;
            aim = offset.normalized;
            float range = Heavy ? 5 : 3.9f;
            var velocity = aim * Clamp((offset.magnitude - range) * .85f, -1.7f, 2.35f) + Vector3.Cross(Vector3.up, aim) * Sin(elapsed * 1.5f + phase) * 1.35f;
            foreach (var other in nearby)
            {
                if (other == this)
                    continue;
                var away = position - other.Position;
                away.y = 0;
                if (away.magnitude < 1.88f)
                    velocity += away.normalized * (1.88f - away.magnitude) * 2;
            }

            return velocity * dt;
        }
    }
}
