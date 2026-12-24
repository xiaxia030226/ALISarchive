using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SkyDeck.Tests
{
    public sealed class GameplayDataTests
    {
        GameplayCatalog data;
        StoryRoutes routes;
        Progress state;

        [SetUp]
        public void Setup()
        {
            data = UnityEngine.Object.Instantiate(GameplayCatalog.Load());
            routes = UnityEngine.Object.Instantiate(StoryRoutes.Load());
            state = new Progress();
            new CoreBook().Initialize(state);
        }

        [TearDown]
        public void Cleanup()
        {
            UnityEngine.Object.DestroyImmediate(data);
            UnityEngine.Object.DestroyImmediate(routes);
        }

        sealed class Target : ISkillHost
        {
            public SkillStep step;
            public Vector3 point;
            public bool LowHealth(int percent) => false;
            public int ApplyEffect(SkillStep s, SkillSignal signal)
            {
                step = s;
                point = signal.center;
                return 1;
            }
        }

        [TestCase(EnemyKind.Mine, 1, SkillOp.DelayedBlast)]
        [TestCase(EnemyKind.Medic, 2, SkillOp.RepairZone)]
        [TestCase(EnemyKind.Bulwark, 3, SkillOp.Intercept)]
        public void SlotRunsCompiledGraphIndependentOfLibraryOrderAndPreviewTrigger(EnemyKind kind, int id, SkillOp op)
        {
            Array.Reverse(data.cores);
            var plans = new SkillPlan[31];
            Assert.IsTrue(data.Compile(plans, out var error), error);
            Assert.AreEqual(id, data.DropFor(kind).id);
            var target = new Target();
            SkillRuntime.Execute(target, 0, plans[id], new SkillSignal(SkillEvent.Roll, Vector3.left, null));
            Assert.AreEqual(op, target.step.op);
            Assert.AreEqual(Vector3.left, target.point);
        }

        [Test]
        public void InvalidCatalogFailsBeforeBattle()
        {
            data.rules[1].bit = data.rules[0].bit;
            Assert.IsFalse(data.Validate(out _));
            data.rules[1].bit = 2;
            data.cores[0].graph = null;
            Assert.IsFalse(data.Validate(out _));
        }

        [Test]
        public void InvalidFieldDurationIsRejected()
        {
            var copy = UnityEngine.Object.Instantiate(data.Find(1).graph);
            try
            {
                copy.steps.First(s => s.op == SkillOp.DelayedBlast).seconds = 0;
                Assert.IsFalse(copy.Compile(out _, out _));
            }
            finally { UnityEngine.Object.DestroyImmediate(copy); }
        }

        [Test]
        public void TrialChangesAreTemporaryAndWarningsKeepTheirSnapshot()
        {
            var rules = new BattleRules(data, state);
            Assert.IsFalse(rules.Toggle(1));
            state.book.tested = true;
            Assert.IsTrue(rules.Toggle(1));
            rules.Enter(true);
            int snapshot = rules.Capture(RuleEffect.EchoBlast, Faction.Enemy);
            Assert.IsTrue(rules.Toggle(2));
            Assert.AreEqual(2, snapshot);
            Assert.AreEqual(0, rules.Capture(RuleEffect.EchoBlast, Faction.Enemy));
            rules.Toggle(1);
            Assert.AreEqual(0, rules.Active);
            rules.Enter(false);
            Assert.AreEqual(1, rules.Active);
            Assert.IsFalse(rules.Toggle(2));
        }

        [Test]
        public void DialogueCanUnlockARuleWithoutEnablingIt()
        {
            data.rules[0].unlock = RuleUnlock.ReadScene;
            data.rules[0].scene = 12;
            var rules = new BattleRules(data, state);
            Assert.IsFalse(rules.Toggle(1));
            state.book.read |= 1 << 12;
            Assert.AreEqual(0, rules.Active);
            Assert.IsTrue(rules.Toggle(1));
            Assert.AreEqual(1, rules.Active);
        }

        [Test]
        public void TrainingPreviewUsesEntryEventAndRecordsTheFieldNode()
        {
            var runtime = new SkillRuntime();
            Assert.IsTrue(data.Find(1).graph.Compile(out var plan, out var error), error);
            runtime.Preview = plan;
            var target = new Target();
            runtime.Signal(SkillEvent.Roll, Vector3.left);
            runtime.Resolve(target, 0, true);
            Assert.IsNull(target.step);
            runtime.Signal(SkillEvent.Manual, Vector3.right);
            runtime.Resolve(target, 1, true);
            Assert.AreEqual(SkillOp.DelayedBlast, target.step.op);
            Assert.AreEqual(1, plan.activations);
            Assert.AreEqual(2, plan.History(1).Count);
        }

        [Test]
        public void AddedRuleOnlyEmitsForConfiguredFaction()
        {
            data.rules = data.rules.Append(new RuleDefinition { bit = 4, title = "副弹", unlock = RuleUnlock.Always,
                effect = RuleEffect.SideShot, sides = Faction.Enemy, enemyAngle = -23 }).ToArray();
            var rules = new BattleRules(data, state);
            Assert.IsTrue(rules.Toggle(4));
            int hits = 0;
            void Emit(Vector3 p, Vector3 dir, float speed)
            {
                hits++;
                Assert.AreEqual(8f, speed);
                Assert.AreEqual(-23f, Vector3.SignedAngle(Vector3.forward, dir, Vector3.up), .001f);
            }
            rules.Shots(Faction.Player, Vector3.zero, Vector3.forward, 0, Emit);
            rules.Shots(Faction.Enemy, Vector3.zero, Vector3.forward, 8, Emit);
            Assert.AreEqual(1, hits);
        }

        [Test]
        public void RouteKeysSurviveSortingAndReturnTrip()
        {
            Array.Reverse(routes.entries);
            Assert.IsTrue(routes.Validate(out var error), error);
            Assert.AreEqual(1, routes.Match(StoryCue.Enter, 0, state).id);
            state.dash = true;
            Assert.AreEqual(20, routes.Match(StoryCue.Enter, 0, state).id);
            Assert.AreEqual(7, routes.ById(24).area);
            Assert.AreEqual(12, routes.Match(StoryCue.Wave, 4, state, 1).afterLesson);
            Assert.AreEqual(LessonGate.Bridge, routes.Match(StoryCue.Wave, 4, state, 2).gate);
            Assert.IsNull(routes.Match(StoryCue.BeforeExit, 5, state, 8));
            Assert.AreEqual(16, routes.Match(StoryCue.BeforeExit, 5, state, 6).id);
        }

        [Test]
        public void RoutesRejectBrokenLinksCyclesAndMissingWaves()
        {
            routes.ById(1).next = 29;
            Assert.IsFalse(routes.Validate(out _));
            routes.ById(1).next = 2;
            routes.ById(3).next = 2;
            Assert.IsFalse(routes.Validate(out _));
            routes.ById(3).next = 0;
            routes.ById(6).argument = 9;
            Assert.IsFalse(routes.Validate(out _));
        }
    }
}
