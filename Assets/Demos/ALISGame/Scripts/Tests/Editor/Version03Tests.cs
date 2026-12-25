using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using UnityEngine;
using static SkyDeck.ChipCatalog;

namespace SkyDeck.Tests
{
    // 验证旧档、预设、挑战、机型和技能图绑定。
    public sealed class Version03Tests
    {
        ChipCatalog catalog;

        [SetUp]
        public void LoadCatalog() => catalog = AssetDatabase.LoadAssetAtPath<ChipCatalog>("Assets/Demos/ALISGame/Adventure/DefaultChips.asset");

        [Test]
        public void OldSaveKeepsEquipmentAndGrantsOnlyEarnedRewards()
        {
            var state = JsonUtility.FromJson<Progress>("{\"found\":31,\"equipped\":3,\"cleared\":255,\"visited\":255,\"gates\":128,\"secrets\":26}");
            Assert.AreEqual((1 << Heart) - 32, ChipProgression.Grant(state));
            var loadout = new ChipLoadout(state, catalog);
            Assert.AreEqual(3, state.equipped);
            Assert.AreEqual(5, loadout.Capacity);
            Assert.AreEqual(0, ChipProgression.Grant(state));
            Assert.IsFalse(loadout.TryPreset(ChipProgression.Presets[0]));
            Assert.AreEqual(3, state.equipped);
            Assert.AreEqual(3, loadout.Used);
            state.cleared |= 1 << Sector.Trial;
            Assert.AreEqual(1 << Heart, ChipProgression.Grant(state));
            Assert.AreEqual(6, loadout.Capacity);
            Assert.AreEqual(Count, state.Count(state.found));
            Assert.AreEqual(0, ChipProgression.Grant(state));
        }

        [Test]
        public void PresetsRequireAllChipsAndAreAtomic()
        {
            var state = new Progress { secrets = 10, cleared = 1 << Sector.Trial, found = (1 << Count) - 1 };
            var loadout = new ChipLoadout(state, catalog);
            Assert.AreEqual(Count, ChipProgression.Sources.Length);
            foreach (int[] ids in ChipProgression.Presets)
            {
                Assert.IsTrue(loadout.TryPreset(ids));
                Assert.AreEqual(6, loadout.Used);
                foreach (int id in ids) Assert.IsTrue(loadout.Equipped(id));
            }
            int old = state.equipped;
            state.found &= ~(1 << Drone);
            Assert.IsFalse(loadout.TryPreset(ChipProgression.Presets[2]));
            Assert.IsFalse(loadout.TryPreset(new[]{ Armor, Armor }));
            Assert.AreEqual(old, state.equipped);
        }

        [Test]
        public void GlassAndHeartUseCurrentMaximumHealth()
        {
            var state = new Progress { found = (1 << Count) - 1, secrets = 10 };
            var loadout = new ChipLoadout(state, catalog);
            Assert.IsTrue(loadout.TryPreset(new[]{ Glass, Heart, Reload }));
            Assert.AreEqual(75, loadout.MaxHealth);
            Assert.AreEqual(130, loadout.ScaleDamage(100, 75));
            Assert.AreEqual(182, loadout.ScaleDamage(100, 15));
            Assert.Greater(loadout.ExtraWindow, 0);
        }

        [Test]
        public void TimedChallengeExpiresOnceAndRestartsCleanly()
        {
            var run = new TrialRun();
            run.Start(20);
            Assert.IsFalse(run.Tick(109.9f));
            Assert.IsTrue(run.Tick(110));
            Assert.IsTrue(run.Expired);
            Assert.IsFalse(run.Tick(111));
            run.Start(230);
            Assert.IsFalse(run.Expired);
            Assert.AreEqual(90, run.Remaining);
            run.Win();
            Assert.IsFalse(run.Tick(400));
            Assert.IsTrue(run.Completed);
            Assert.IsNull(new Progress().LockReason(Sector.Trial, Device.Exit, 5));
        }

        [TestCase(Split, SkillEvent.NormalHit, SkillOp.Split)]
        [TestCase(Arc, SkillEvent.NormalHit, SkillOp.Arc)]
        [TestCase(Overload, SkillEvent.FullHit, SkillOp.Blast)]
        [TestCase(Recycle, SkillEvent.Kill, SkillOp.Energy)]
        public void SpecialChipHasWorkingGraph(int id, SkillEvent trigger, SkillOp op)
        {
            var graph = catalog[id].skill;
            Assert.IsNotNull(graph);
            Assert.IsTrue(graph.Compile(out _, out string error), error);
            Assert.AreEqual(trigger, graph.trigger);
            Assert.IsTrue(graph.steps.Exists(step => step.op == op));
        }

        [TestCase(5, Sector.Trial)]
        [TestCase(Sector.Trial, 5)]
        public void TrialDoorsAreReachableAndIncludedInBuild(int area, int destination)
        {
            Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == Sector.Path(area)));
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(Sector.Path(area));
            bool openedHere = !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(Sector.Path(area), OpenSceneMode.Additive);
            try
            {
                var sector = scene.GetRootGameObjects().Select(go => go.GetComponent<Sector>()).Single(s => s);
                Assert.AreEqual(area, sector.index);
                var door = sector.stations.Single(s => s.type == Device.Exit && s.id == destination);
                Assert.IsFalse(sector.Solid(door.Point, .35f));
                var state = new Progress { cleared = 1 << 5 };
                Assert.IsNull(state.LockReason(area, door.type, destination));
            }
            finally { if (openedHere) EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void AllEnemyKindsHaveHealth()
        {
            var balance = AssetDatabase.LoadAssetAtPath<CombatBalance>("Assets/Demos/ALISGame/SkyDeck/DefaultBalance.asset");
            foreach (EnemyKind kind in System.Enum.GetValues(typeof(EnemyKind)))
                Assert.Greater(balance.EnemyHealth((int)kind), 0, kind.ToString());
        }
    }
}
