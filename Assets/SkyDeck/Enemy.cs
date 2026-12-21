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
        Sentinel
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
