using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    internal enum EnemyKind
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
        public Transform t;
        public ScoutFlight flight;
        public SecurityRig rig;
        public int hp, max;
        public readonly EnemyKind kind;
        public Enemy(GameObject template, EnemyKind kind, Vector3 position, Vector3 target, int health, float delay, float phase)
        {
            this.kind = kind;
            t = Object.Instantiate(template).transform;
            t.gameObject.SetActive(true);
            t.SetPositionAndRotation(position, Quaternion.LookRotation(BattleMath.Flat(target - position)));
            flight = t.GetComponent<ScoutFlight>();
            rig = t.GetComponent<SecurityRig>();
            hp = max = health;
            timer = delay;
            this.phase = phase;
            aim = t.forward;
        }

        public int shield, cycles;
        public float revealed;
        public bool cloaked;
        Renderer[] surfaces;
        Material[] finishes;
        Material cloak;

        public void PrepareCloak(Material material)
        {
            cloak = material;
            surfaces = t.GetComponentsInChildren<Renderer>();
            finishes = System.Array.ConvertAll(surfaces, surface => surface.sharedMaterial);
        }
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
            for (int i = 0; i < surfaces.Length; i++)
                surfaces[i].sharedMaterial = hidden ? cloak : finishes[i];
        }

        public int Mitigate(int damage, Vector3 origin)
        {
            if (kind == EnemyKind.Bulwark && Vector3.Dot(t.forward, BattleMath.Flat(origin - t.position).normalized) > .4f)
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
            if (timer <= LockTime)
                return Vector3.zero;
            Vector3 offset = player - t.position;
            offset.y = 0;
            aim = offset.normalized;
            float range = Heavy ? 5 : 3.9f;
            var velocity = aim * Clamp((offset.magnitude - range) * .85f, -1.7f, 2.35f) + Vector3.Cross(Vector3.up, aim) * Sin(elapsed * 1.5f + phase) * 1.35f;
            foreach (var other in nearby)
            {
                if (other == this)
                    continue;
                var away = t.position - other.t.position;
                away.y = 0;
                if (away.magnitude < 1.88f)
                    velocity += away.normalized * (1.88f - away.magnitude) * 2;
            }

            return velocity * dt;
        }
    }
}
