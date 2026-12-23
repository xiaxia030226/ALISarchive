using System.Collections.Generic;
using UnityEngine;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    internal sealed class CoreRuntime
    {
        public sealed class Scrap
        {
            public Vector3 point;
            public int core;
            public bool taken, charged;
        }

        public sealed class Field
        {
            public Vector3 point;
            public float remaining, radius;
            public int damage;
            public bool hostile, echo, heal;
        }

        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly PlayerModel player;
        readonly DamageResolver damage;
        public readonly List<Scrap> scraps = new List<Scrap>();
        public readonly List<Field> fields = new List<Field>();
        public readonly float[] cooldown = new float[4];
        public static readonly Vector3 Terminal = new Vector3(0, 0, -2.3f);
        public bool escort;
        public float shield;
        public bool Arc => arena.room.index == 3 && State.Clear(3) && !State.HasPower && shield <= 0 &&
                           Mathf.Repeat(arena.clock, 3.6f) < 1.65f;
        public bool Unsafe => fields.Exists(f => f.hostile);
        public void EndTrial() => trialBugs = -1;
        float shot, glow;
        int trialBugs = -1;
        Progress State => arena.Chapter.data;
        public CoreBook Book => State.book;
        public int Bugs => trialBugs < 0 ? Book.bugs : trialBugs;
        public bool Double => (Bugs & 1) != 0;
        public bool Replay => (Bugs & 2) != 0;
        public bool OnBridge => arena.room.index == 4 && State.BridgeOn && !escort;
        public bool CanHack => OnBridge && Flat(arena.Pos - Terminal).magnitude < 2.5f;
        public CoreRuntime(DeckBattle scene, BattleArena arena, PlayerModel player, DamageResolver damage)
        {
            this.scene = scene;
            this.arena = arena;
            this.player = player;
            this.damage = damage;
            player.Events.Roll += _ => TriggerAt(Trigger.Roll, arena.Pos);
            player.Events.PerfectDodge += () => TriggerAt(Trigger.Evade, player.evadeOrigin);
            player.Events.Reset += Clear;
        }

        void Clear()
        {
            fields.Clear();
            scraps.Clear();
            intercepts.Clear();
            escort = false;
            trialBugs = -1;
            shot = glow = shield = 0;
        }
        public void Enter(bool trial, bool retry)
        {
            if (retry) System.Array.Clear(cooldown, 0, cooldown.Length);
            trialBugs = trial ? Book.bugs | 2 : -1;
        }
        public void Toggle(int bit)
        {
            if (bit == 1 && !Book.tested || bit == 2 && trialBugs < 0 && !State.TrialWon) return;
            if (trialBugs >= 0) trialBugs ^= bit;
            else Book.bugs ^= bit;
        }
        public void Salvage(Enemy enemy)
        {
            if (arena.room.index == Sector.Trial) return;
            int k = enemy.kind switch { EnemyKind.Mine => 1, EnemyKind.Medic => 2, EnemyKind.Bulwark => 3, _ => 0 };
            if (k != 0) Drop(k, enemy.Position);
        }
        public void Drop(int core, Vector3 p)
        {
            scraps.Add(new Scrap { point = Flat(p), core = core, charged = core == 3 });
        }
        public Scrap Nearest(bool hardware)
        {
            Scrap best = null;
            float limit = 2.5f;
            foreach (var s in scraps)
            {
                if (hardware ? !s.charged : s.taken) continue;
                float d = Flat(arena.Pos - s.point).magnitude;
                if (d > limit) continue;
                best = s;
                limit = d;
            }
            return best;
        }
        public void CollectMissed()
        {
            foreach (var s in scraps)
                if (!s.taken && (s.core != 1 || Book.sampled)) Book.Learn(s.core, false);
        }

        public void TriggerAt(Trigger trigger, Vector3 point)
        {
            int slot = System.Array.IndexOf(Book.triggers, (int)trigger);
            if (slot < 0) return;
            int k = Book.slots[slot];
            if (k == 0 || cooldown[k] > 0 || k == 3 && !State.HasPower) return;
            cooldown[k] = CoreBook.Cooldown[k];
            var p = Flat(point);
            if (k == 1)
            {
                Schedule(p, 2.55f, 82, .35f, false, false);
                if (Replay) Schedule(p, 2.55f, 82, 1.15f, false, true);
            }
            else if (k == 2)
                fields.Add(new Field { point = p, radius = 1.8f, remaining = 4, heal = true });
            else
            {
                // Defer interception. Perfect dodges may originate inside the projectile loop.
                intercepts.Add(p);
                scene.fx.Ring(p + Vector3.up * .08f, 3.25f, PulseFX.Cyan);
            }
        }

        readonly List<Vector3> intercepts = new List<Vector3>();
        public void Intercept()
        {
            foreach (var p in intercepts)
                for (int i = arena.rounds.Count - 1; i >= 0; i--)
                    if (Flat(arena.rounds[i].Position - p).sqrMagnitude <= 3.25f * 3.25f)
                        arena.RemoveRound(i);
            intercepts.Clear();
        }

        public void WarnEnemy(Enemy e, Vector3 point, float radius, float delay)
        {
            e.repeatBlast = Replay;
            if (e.repeatBlast)
                scene.fx.Ring(Flat(point) + Vector3.up * .11f, radius, Color.yellow, delay + .8f);
        }

        public void EchoEnemy(Enemy e, Vector3 p, float radius, int amount)
        {
            if (e.repeatBlast) Schedule(Flat(p), radius, amount, .8f, true, true);
            e.repeatBlast = false;
        }

        void Schedule(Vector3 p, float radius, int amount, float delay, bool hostile, bool echo)
        {
            fields.Add(new Field { point = p, radius = radius, damage = amount, remaining = delay, hostile = hostile, echo = echo });
            scene.fx.Ring(p + Vector3.up * .07f, radius, hostile ? PulseFX.Coral : PulseFX.Cyan, delay);
        }

        void Resolve(Field f)
        {
            scene.fx.Burst(f.point + Vector3.up * .4f, true, f.hostile ? PulseFX.Coral : PulseFX.Cyan);
            if (f.hostile)
            {
                player.Threat(Flat(arena.Pos - f.point).magnitude < f.radius,
                    Flat(player.evadeOrigin - f.point).magnitude < f.radius, f.damage);
                return;
            }
            for (int i = arena.enemies.Count - 1; i >= 0; i--)
            {
                var e = arena.enemies[i];
                if (Flat(e.Position - f.point).magnitude < f.radius)
                    damage.Hit(e, f.damage, secondary: true, origin: f.point);
            }
        }

        void FireTurret()
        {
            Vector3 source = Terminal + Vector3.up;
            Enemy best = null;
            float distance = 14;
            foreach (var e in arena.enemies)
            {
                var d = Flat(e.Position - source).magnitude;
                if (d < distance && !e.cloaked && arena.Visible(source, e.Position, distance))
                {
                    best = e;
                    distance = d;
                }
            }
            if (best == null) return;
            scene.fx.Ray(source, best.Position, .13f, PulseFX.Cyan, .23f);
            damage.Hit(best, 45, secondary: true, origin: source);
            shot = 1.45f;
        }

        public void Tick(float dt)
        {
            Intercept();
            for (int i = 1; i <= 3; i++) cooldown[i] = Mathf.Max(0, cooldown[i] - dt);
            shield -= dt;
            if (escort && (shot -= dt) <= 0) FireTurret();
            for (int i = fields.Count - 1; i >= 0; i--)
            {
                var f = fields[i];
                f.remaining -= dt;
                if (f.heal && player.Health.hp > 0 && player.Health.hp < player.MaxHealth &&
                    Flat(arena.Pos - f.point).magnitude <= f.radius)
                {
                    player.Health.hp = Mathf.Min(player.MaxHealth, player.Health.hp + 24);
                    f.remaining = 0;
                    scene.fx.Burst(f.point, false, Color.green);
                }
                if (f.remaining > 0) continue;
                fields.RemoveAt(i);
                if (!f.heal) Resolve(f);
            }
            if (Arc && Mathf.Abs(arena.Pos.x - 7) < .38f && Mathf.Abs(arena.Pos.z) < 3.2f)
                player.Hurt(scene.balance.barrierDamage);
            if ((glow -= dt) > 0) return;
            glow = .24f;
            if (Arc || shield > 0)
                scene.fx.Ray(new Vector3(7, .55f, -3.2f), new Vector3(7, .55f, 3.2f),
                    .23f, Arc ? PulseFX.Coral : PulseFX.Cyan, .32f);
            foreach (var s in scraps)
                if (!s.taken || s.charged) scene.fx.Dot(s.point + Vector3.up * .35f, .36f, s.charged ? PulseFX.Cyan : Color.yellow, .34f);
            foreach (var f in fields)
                if (f.heal) scene.fx.Ring(f.point + Vector3.up * .08f, f.radius, Color.green, .5f);
            if (OnBridge || escort) scene.fx.Dot(Terminal + Vector3.up, .75f, escort ? PulseFX.Cyan : Color.yellow, .4f);
        }
    }
}
