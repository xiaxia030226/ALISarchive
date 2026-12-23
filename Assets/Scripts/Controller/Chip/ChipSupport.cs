using UnityEngine;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    // 独立驱动延迟残响与无人机，处理查找目标和离场回收。
    // Companion and dash effects use the simulation clock. Neither emits new attack events.
    internal sealed class ChipSupport
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly PlayerModel combat;
        readonly DamageResolver damage;
        ScoutFlight drone;
        float cooldown, delay;
        Vector3 echo;
        public ChipSupport(DeckBattle scene, BattleArena arena, PlayerModel combat, DamageResolver damage)
        {
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
            this.damage = damage;
            combat.Events.Reset += Reset;
        }

        void Reset()
        {
            if (drone) Object.Destroy(drone.gameObject);
            drone = null;
            cooldown = delay = 0;
        }

        public void OnDash()
        {
            if (!combat.Equipped(ChipCatalog.Echo)) return;
            // 爆炸中心固定在冲刺前的位置，不跟随后续移动。
            echo = arena.Pos;
            delay = .32f;
            scene.fx.Echo(scene.player.model, Vector3.zero);
            scene.fx.Ring(echo + .05f * Vector3.up, 2.5f, PulseFX.Cyan, delay);
        }

        public void Tick(float dt)
        {
            if (combat.loadout == null) return;
            var catalog = combat.loadout.Catalog;
            if (delay > 0 && (delay -= dt) <= 0 && combat.Equipped(ChipCatalog.Echo))
            {
                scene.fx.Burst(echo + Vector3.up, false, PulseFX.Cyan);
                for (int i = arena.enemies.Count - 1; i >= 0; i--)
                {
                    var e = arena.enemies[i];
                    if (arena.Visible(echo, e.Position, 2.5f))
                        damage.Hit(e, catalog.echoDamage, secondary: true, origin: echo);
                }
            }

            // 无人机没有可见目标时也继续冷却，发现目标后可以立即射击。
            cooldown -= dt;
            if (!combat.Equipped(ChipCatalog.Drone))
            {
                if (drone) Object.Destroy(drone.gameObject);
                drone = null;
                return;
            }
            var home = arena.Pos + Vector3.up * (1.68f + .1f * Mathf.Sin(arena.clock * 4));
            var shoulder = home - scene.view.transform.right * .93f;
            if (arena.Visible(home, shoulder, 1)) home = shoulder;
            if (!drone)
            {
                drone = Object.Instantiate(scene.scout, home, Quaternion.identity).GetComponent<ScoutFlight>();
                drone.transform.localScale *= .52f;
                drone.gameObject.SetActive(true);
                RobotTrim.Support(drone.transform, scene.fx);
            }
            var t = drone.transform;
            t.position = Vector3.Lerp(t.position, home, 1 - Mathf.Exp(-12 * dt));
            drone.Animate(arena.clock, 0, 2, 0);
            Enemy target = null;
            float best = 81;
            foreach (var e in arena.enemies)
            {
                float d = Flat(e.Position - t.position).sqrMagnitude;
                if (d >= best || e.cloaked || !arena.Visible(t.position, e.Position, 9)) continue;
                best = d;
                target = e;
            }
            if (target == null) return;
            var dir = Flat(target.Position - t.position);
            if (dir.sqrMagnitude > .001f) t.rotation = Quaternion.LookRotation(dir);
            if (cooldown > 0) return;
            cooldown = catalog.droneInterval;
            drone.Shoot(arena.clock);
            scene.fx.Shard(drone.muzzle.position, target.Position, PulseFX.Cyan);
            damage.Hit(target, catalog.droneDamage, secondary: true, origin: t.position);
        }
    }
}
