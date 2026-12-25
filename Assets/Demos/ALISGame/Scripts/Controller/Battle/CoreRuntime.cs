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
            public float readyAt;
            public bool taken, charged;
            public CoreDropView view;
        }

        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly PlayerModel player;
        readonly DamageResolver damage;
        public readonly List<Scrap> scraps = new List<Scrap>();
        public static readonly Vector3 Terminal = Campus.P(-59,-3);
        public bool escort;
        public float shield;
        public bool Arc => arena.room.index==3 && shield<=0 && Mathf.Repeat(arena.clock,4)<2;
        public bool Unsafe => fields.Exists(f => f.hostile);
        readonly GameplayCatalog catalog = GameplayCatalog.Load();
        readonly SkillPlan[] plans = new SkillPlan[31];
        readonly List<(SkillPlan plan, SkillSignal signal)> queue = new List<(SkillPlan, SkillSignal)>();
        readonly SkillExecution effects;
        public GameplayCatalog Catalog => catalog;
        public BattleRules Rules { get; private set; }
        public List<SkillFields.Field> fields => effects.Fields.fields;
        public int Bugs => Rules.Active;
        public void EndTrial() => Rules.Enter(false);
        public void Toggle(int bit) => Rules.Toggle(bit);
        public bool Double => Rules.Capture(RuleEffect.SideShot, Faction.Player) != 0;
        public bool Replay => Rules.Capture(RuleEffect.EchoBlast, Faction.Player) != 0;
        float shot, glow;
        Progress State => arena.Chapter.data;
        public CoreBook Book => State.book;
        readonly StoryRoutes routes = StoryRoutes.Load();
        public bool InShotLesson => routes.ById(Book.lesson)?.gate == LessonGate.TestShot;
        public bool OnBridge => arena.room.index==4 && State.HasPower;
        public bool CanHack => OnBridge && State.BridgeOn && Flat(arena.Pos - Terminal).magnitude < 2.5f;
        public CoreRuntime(DeckBattle scene, BattleArena arena, PlayerModel player, DamageResolver damage, SkillExecution effects)
        {
            this.scene = scene;
            this.arena = arena;
            this.player = player;
            this.damage = damage;
            this.effects = effects;
            if (!catalog.Compile(plans, out string error)) throw new System.InvalidOperationException(error);
            player.Events.Roll += _ => TriggerAt(Trigger.Roll, arena.Pos);
            player.Events.PerfectDodge += () => TriggerAt(Trigger.Evade, player.evadeOrigin);
            player.Events.Reset += Clear;
        }

        void Clear()
        {
            queue.Clear();
            foreach(var s in scraps) s.view.Remove();
            scraps.Clear();
            escort = false;
            Rules?.Enter(false);
            shot = glow = shield = 0;
        }
        public void Enter(bool trial, bool retry)
        {
            if (retry)
            {
                foreach (var plan in plans) plan?.Reset();
            }
            Rules = new BattleRules(catalog, State);
            Rules.Enter(trial);
        }
        public void Salvage(Enemy enemy,float delay)
        {
            if (arena.room.index == Sector.Trial) return;
            var def = catalog.DropFor(enemy.kind);
            if (def != null && def.id != 1) Drop(def.id, enemy.Position,delay);
        }
        public void Drop(int core, Vector3 p, float delay=0)
        {
            // The first drop reserves its core even while the impact animation is pending.
            bool duplicate = Book.Knows(core) || scraps.Exists(s => s.core == core && !s.taken);
            bool hardware = catalog.Find(core).hardware;
            if (duplicate && !hardware) return;

            // A shield chassis can still power the barrier independently of its core.
            scraps.Add(new Scrap
            {
                point = Flat(p), core = core, readyAt = arena.clock + delay,
                taken = duplicate, charged = hardware,
                view = new CoreDropView(scene.fx.transform, core, p, arena.clock, delay, chassisOnly: duplicate)
            });
        }

        void Collect(Scrap item, bool manual)
        {
            if (item.taken) return;
            item.taken = true;
            Book.Learn(item.core, manual);
            if (item.charged) item.view.LeaveChassis();
            else item.view.Remove();
            if (manual) scene.fx.Pickup(item.point);
        }

        public void Take(Scrap item) => Collect(item, true);

        public void Discharge(Scrap item)
        {
            item.charged=false;
            if(item.taken) item.view.Remove();
            shield=8;
        }
        public Scrap Nearest(bool hardware)
        {
            Scrap best = null;
            float limit = 2.5f;
            foreach (var s in scraps)
            {
                if (arena.clock < s.readyAt || (hardware ? !s.charged : s.taken)) continue;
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
                if (s.core != 1 || Book.sampled) Collect(s, false);
        }

        static readonly SkillEvent[] signalKinds = { SkillEvent.NormalHit, SkillEvent.ChargedHit,
            SkillEvent.Roll, SkillEvent.PerfectDodge, SkillEvent.Kill, SkillEvent.Pulse };

        public void TriggerAt(Trigger trigger, Vector3 point, Enemy original = null)
        {
            int slot = System.Array.IndexOf(Book.triggers, (int)trigger);
            if (slot < 0) return;
            int id = Book.slots[slot];
            if (id == 0) return;
            var definition = catalog.Find(id);
            if (definition.requiresPower && !State.HasPower) return;
            queue.Add((plans[id], new SkillSignal(signalKinds[(int)trigger], point, original)));
        }

        // Graph nodes may remove enemies or bullets. Never run one inside their traversal.
        public void Flush()
        {
            foreach (var item in queue)
                SkillRuntime.Execute(effects, arena.clock, item.plan, item.signal);
            queue.Clear();
        }

        public void WarnEnemy(Enemy e, Vector3 point, float radius, float delay)
        {
            e.echoMask = Rules.Capture(RuleEffect.EchoBlast, Faction.Enemy);
            Rules.WarnEcho(scene.fx, e.echoMask, Flat(point), radius, delay);
        }

        public void EchoEnemy(Enemy e, Vector3 p, float radius, int amount)
        {
            Rules.ScheduleEcho(effects.Fields, e.echoMask, Flat(p), radius, amount, 0, true, PulseFX.Coral);
            e.echoMask = 0;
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
            Flush();
            shield -= dt;
            if(!OnBridge)escort=false;
            if (escort && (shot -= dt) <= 0) FireTurret();
            effects.Fields.Tick(dt);
            foreach(var s in scraps) s.view.Tick(arena.clock);
            if (Arc && Mathf.Abs(arena.Pos.x + 49) < .38f && Mathf.Abs(arena.Pos.z+24) < 2.1f)
                player.Hurt(scene.balance.barrierDamage);
            if ((glow -= dt) > 0) return;
            glow = .24f;
            if (Arc || shield > 0 && arena.room.index==3)
                scene.fx.Ray(new Vector3(-49, .55f, -26.1f), new Vector3(-49, .55f, -21.9f),
                    .23f, Arc ? PulseFX.Coral : PulseFX.Cyan, .32f);
            if (OnBridge || escort) scene.fx.Dot(Terminal + Vector3.up, .75f, escort ? PulseFX.Cyan : Color.yellow, .4f);
        }
    }
}
