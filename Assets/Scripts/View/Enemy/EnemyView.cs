using UnityEngine;

namespace SkyDeck
{
    // 实例化机器人，订阅姿态和隐形变化，驱动外观。
    internal sealed class EnemyView
    {
        public readonly Transform t;
        public readonly YuukaProjection projection;
        public readonly ScoutFlight flight;
        public readonly SecurityRig rig;
        public readonly EnemyKind kind;

        public EnemyView(GameObject template, Enemy model)
        {
            kind = model.kind;
            t = Object.Instantiate(template).transform;
            t.gameObject.SetActive(true);
            t.SetPositionAndRotation(model.Position, model.Rotation);
            flight = t.GetComponent<ScoutFlight>();
            rig = t.GetComponent<SecurityRig>();
            if (kind == EnemyKind.Sentinel) projection = new YuukaProjection(t);
            model.PoseChanged += t.SetPositionAndRotation;
            model.CloakChanged += SetCloak;
        }

        Renderer[] surfaces;
        Material[] finishes;
        Material cloak;

        public void PrepareCloak(Material material)
        {
            cloak = material;
            surfaces = t.GetComponentsInChildren<Renderer>();
            finishes = System.Array.ConvertAll(surfaces, surface => surface.sharedMaterial);
        }

        void SetCloak(bool hidden)
        {
            for (int i = 0; i < surfaces.Length; i++)
                surfaces[i].sharedMaterial = hidden ? cloak : finishes[i];
        }

        public void Fire(float clock)
        {
            if (rig) rig.Fire(clock);
            if (flight) flight.Shoot(clock);
        }

        public void Animate(Enemy enemy, float clock, float dt)
        {
            if (rig) rig.Animate(clock, enemy.phase, enemy.timer, enemy.Flash, enemy.wind, dt: dt);
            if (flight) flight.Animate(clock, enemy.phase, enemy.timer, enemy.Flash);
        }
    }
}
