using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace SkyDeck.Tests
{
    // 验证基础伤害、装备、技能冷却和预览替换。
    public sealed class BattleTests
    {
        sealed class Target : ISkillHost
        {
            public readonly List<SkillOp> effects = new List<SkillOp>();
            public readonly SkillRuntime skills = new SkillRuntime();
            public int hp = 100;
            public bool LowHealth(int percent) => hp <= percent;
            public int ApplyEffect(SkillStep step, SkillSignal signal)
            {
                effects.Add(step.op);
                // Simulate secondary damage attempting to trigger another hit.
                skills.Signal(signal.kind, signal.center);
                return 1;
            }

            public void Fire(SkillEvent kind, float clock, bool alive = true)
            {
                skills.Signal(kind, Vector3.zero);
                skills.Resolve(this, clock, alive);
            }
        }

        ChipCatalog catalog;
        [SetUp]
        public void SetUp() => catalog = ScriptableObject.CreateInstance<ChipCatalog>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(catalog);

        [Test]
        public void DefaultDamageAndBonuses()
        {
            var b = ScriptableObject.CreateInstance<CombatBalance>();
            try
            {
                Assert.AreEqual(16, b.ShotDamage(0, false, 0));
                Assert.AreEqual(21, b.ShotDamage(0, false, catalog.damageBonus));
                Assert.AreEqual(90, b.ShotDamage(.75f, false, catalog.damageBonus));
                Assert.AreEqual(120, b.ShotDamage(1, false, 0));
                Assert.AreEqual(180, b.ShotDamage(1, true, 0));
                Assert.AreEqual(2550, b.EnemyHealth(4));
                var chips = new ChipLoadout(new Progress {found = 28, equipped = 28}, catalog);
                Assert.AreEqual(.686f, chips.ChargeTime(.98f), .0001f);
                Assert.AreEqual(6.41f, chips.PulseRadius(4.75f), .0001f);
                Assert.AreEqual(1.04f, chips.DashTime(1.6f), .0001f);
            }
            finally { Object.DestroyImmediate(b); }
        }

        [Test]
        public void CollectAndReloadRetainOwnershipWhenFull()
        {
            var state = new Progress();
            var chips = new ChipLoadout(state, catalog);
            Assert.IsFalse(chips.Toggle(ChipCatalog.Armor));
            Assert.IsTrue(chips.Collect(ChipCatalog.Armor));
            Assert.IsTrue(chips.Collect(ChipCatalog.Rounds));
            Assert.IsFalse(chips.Collect(ChipCatalog.Pulse));
            Assert.AreEqual(130, chips.MaxHealth);
            var copy = JsonUtility.FromJson<Progress>(JsonUtility.ToJson(state));
            chips = new ChipLoadout(copy, catalog);
            Assert.AreEqual(3, chips.Used);
            Assert.IsTrue(chips.Toggle(ChipCatalog.Armor));
            Assert.AreEqual(100, chips.MaxHealth);
            Assert.IsTrue(chips.Toggle(ChipCatalog.Pulse));
            Assert.AreEqual(10, copy.equipped);
        }

        [Test]
        public void ReducedCapacityKeepsOwnedChipsInIdOrder()
        {
            var state = new Progress {found = 6, equipped = 7};
            catalog.capacity = 2;
            var chips = new ChipLoadout(state, catalog);
            Assert.AreEqual(2, chips.Used);
            Assert.AreEqual(2, state.equipped);
            Assert.AreEqual(6, state.found);
        }

        [Test]
        public void SharedGraphAndReequipCannotBypassCooldown()
        {
            var graph = AssetDatabase.LoadAssetAtPath<SkillGraph>("Assets/Demos/ALISGame/SkyDeck/Skills/ArcRelay.asset");
            catalog.rounds.skill = graph;
            var chips = new ChipLoadout(new Progress(), catalog);
            var target = new Target();
            var skills = target.skills;
            chips.Collect(ChipCatalog.Rounds);
            skills.Configure(new[] { graph }, chips);
            target.Fire(SkillEvent.NormalHit, 1);
            CollectionAssert.AreEqual(new[] { SkillOp.Arc }, target.effects);
            chips.Toggle(ChipCatalog.Rounds);
            skills.Configure(null, chips);
            Assert.IsFalse(skills.HasSkills);
            chips.Toggle(ChipCatalog.Rounds);
            skills.Configure(null, chips);
            target.Fire(SkillEvent.NormalHit, 1.5f);
            Assert.AreEqual(1, target.effects.Count);
            target.Fire(SkillEvent.NormalHit, 1.71f);
            Assert.AreEqual(2, target.effects.Count);
            skills.Reset();
            target.Fire(SkillEvent.NormalHit, 1.72f);
            Assert.AreEqual(3, target.effects.Count);
        }

        [Test]
        public void ManualGraphUsesHealthAndSkipsFinishedBattle()
        {
            var sample = AssetDatabase.LoadAssetAtPath<ChipCatalog>("Assets/Demos/ALISGame/Adventure/SkillChips.asset");
            var target = new Target { hp = 40 };
            target.skills.Configure(null, new ChipLoadout(new Progress {found = 8, equipped = 8}, sample));
            target.Fire(SkillEvent.Manual, 0, false);
            Assert.IsEmpty(target.effects);
            target.Fire(SkillEvent.Manual, 1);
            CollectionAssert.AreEqual(new[] { SkillOp.ClearBullets, SkillOp.Blast, SkillOp.Heal }, target.effects);
            target.hp = 41;
            target.Fire(SkillEvent.Manual, 4);
            Assert.AreEqual(SkillOp.Energy, target.effects[5]);
        }

        [Test]
        public void PreviewReplacesPermanentSkillWithoutTouchingItsCooldown()
        {
            var sample = AssetDatabase.LoadAssetAtPath<ChipCatalog>("Assets/Demos/ALISGame/Adventure/SkillChips.asset");
            var graph = sample.dash.skill;
            var target = new Target();
            target.skills.Configure(new[] {graph}, null);
            Assert.IsTrue(graph.Compile(out var preview, out _));
            target.skills.Preview = preview;
            target.Fire(SkillEvent.PerfectDodge, 1);
            Assert.AreEqual(1, preview.activations);
            CollectionAssert.AreEqual(new[] {SkillOp.Blast, SkillOp.DashRefund}, target.effects);
            target.skills.Preview = null;
            target.Fire(SkillEvent.PerfectDodge, 1);
            Assert.AreEqual(4, target.effects.Count);
        }
    }
}
