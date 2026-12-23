using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleColors;
using System.Collections.Generic;

namespace SkyDeck
{
    // 根据命中距离安排数字和弹道表现，同时响应满蓄、免伤、护盾与受击。
    internal sealed class CombatFeedbackView
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;

        public CombatFeedbackView(DeckBattle scene, BattleArena arena, PlayerModel player)
        {
            this.scene = scene;
            this.arena = arena;
            var events = player.Events;
            events.Reset += labels.Clear;
            events.EnemyHit += OnEnemyHit;
            events.PerfectDodge += () =>
            {
                scene.fx.Echo(scene.player.model, player.evadeOrigin - arena.Pos);
                scene.fx.Sound(5);
            };
            events.ChargeReady += () =>
            {
                scene.fx.Sound(5);
                scene.fx.Ring(arena.Pos + Vector3.up * .06f, 1.4f, Amber, .22f);
            };
            events.ShieldHit += () => scene.fx.Ring(arena.Pos, 1.4f, Aqua);
            events.ShieldRaised += () =>
            {
                scene.fx.Ring(arena.Pos, 2.3f, Aqua);
                scene.fx.Sound(4);
            };
            events.Wounded += () =>
            {
                scene.fx.Burst(arena.Pos + Vector3.up, false, PulseFX.Coral);
                scene.fx.Sound(2);
            };
        }

        public struct DamageLabel
        {
            public Vector3 point;
            public string text;
            public Color color;
            public float age;
            public int size;
        }

        public readonly List<DamageLabel> labels = new List<DamageLabel>(24);

        public void Advance(FrameTime time)
        {
            float dt = time.Combat, real = time.Active;
            for (int i = labels.Count - 1; i >= 0; i--)
            {
                var label = labels[i];
                // 负值阶段等待弹道按战斗时间抵达，数字出现后按有效时间淡出。
                label.age += label.age < 0 ? dt : real;
                if (label.age > .68f)
                    labels.RemoveAt(i);
                else
                    labels[i] = label;
            }
        }

        void OnEnemyHit(DamageResult hit)
        {
            var e = hit.Target;
            ShowDamage(e, hit.Damage, hit.Distance, hit.Core, hit.Perfect, hit.Sword);
            if (hit.Distance >= 0)
                scene.fx.rail.Impact(e.Position, hit.Distance, hit.Energy, e.hp <= 0 ? arena.View(e).t.gameObject : null);
            else
            {
                scene.fx.Burst(e.Position, e.hp <= 0, e.hp <= 0 ? new Color(1, .65f, .09f) : PulseFX.Cyan);
                if (e.hp <= 0) scene.fx.Sound(2);
            }
        }

        void ShowDamage(Enemy e, int damage, float distance, bool core, bool perfect, bool sword)
        {
            labels.Add(new DamageLabel
            {
                point = e.Position + Vector3.up * (e.kind == EnemyKind.Sentinel ? 1.45f : 1)
                    + scene.view.transform.right * ((labels.Count % 3 - 1) * .32f),
                text = (core ? "核心 " : "") + (perfect ? "完美 " : "") + damage,
                color = core ? new Color32(255, 150, 96, 255) : perfect ? Amber : Snow,
                age = -RailFX.Flight(distance),
                size = perfect || sword ? 32 : core ? 25 : 20
            });
        }
    }
}
