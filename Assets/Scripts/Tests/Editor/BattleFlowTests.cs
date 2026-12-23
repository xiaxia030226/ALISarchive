using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace SkyDeck.Tests
{
    // 验证门锁、备份、阶段阈值、换区复活和攻击带几何。
    public sealed class BattleFlowTests
    {
        [Test]
        public void ChapterNeedsPowerBothSwitchesAndTheCore()
        {
            var state = new Progress { cleared = 0xff };
            Assert.NotNull(state.LockReason(2, Device.Exit, 4));
            state.gates |= 1 << 7;
            Assert.IsNull(state.LockReason(2, Device.Exit, 4));
            state.gates |= 1 << 5;
            Assert.NotNull(state.LockReason(4, Device.Exit, 5));
            state.gates |= 1 << 6;
            Assert.IsNull(state.LockReason(4, Device.Exit, 5));
            Assert.NotNull(state.LockReason(6, Device.Exit, 5));
            state.won = true;
            Assert.IsNull(state.LockReason(6, Device.Exit, 5));
            Assert.NotNull(state.LockReason(6, Device.Lift, 0));
            state.dash = true;
            Assert.IsNull(state.LockReason(6, Device.Lift, 0));
            Assert.NotNull(state.LockReason(1, Device.Exit, 7));
            state.gates |= 1 << 1;
            Assert.IsNull(state.LockReason(1, Device.Exit, 7));
        }

        [Test]
        public void ReturningFromDepotRequiresClearingTheArea()
        {
            var state = new Progress();
            Assert.NotNull(state.LockReason(3, Device.Exit, 2));
            Assert.IsNull(state.LockReason(2, Device.Exit, 1));
            state.cleared |= 1 << 3;
            Assert.IsNull(state.LockReason(3, Device.Exit, 2));
        }

        [Test]
        public void SavedProgressRecoversFromBackupAfterInvalidCheckpoint()
        {
            var path = Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N") + ".json");
            var store = new ChapterSave(path);
            try
            {
                Assert.IsTrue(store.TryLoad(out var first));
                Assert.AreEqual(0, first.checkpoint);
                first.checkpoint = 5;
                first.found = first.equipped = 9;
                first.gates = 1 << 7;
                Assert.IsTrue(store.TrySave(first));
                Assert.IsTrue(store.TrySave(new Progress()));
                File.WriteAllText(path, "{\"checkpoint\":9}");
                Assert.IsTrue(store.TryLoad(out var recovered));
                Assert.AreEqual(5, recovered.checkpoint);
                Assert.AreEqual(9, recovered.equipped);
                Assert.IsTrue(recovered.HasPower);
            }
            finally
            {
                File.Delete(path);
                File.Delete(path + ".bak");
                File.Delete(path + ".tmp");
            }
        }

        [Test]
        public void BossThresholdsIncludeTheBoundaryAndFollowTheAsset()
        {
            var balance = ScriptableObject.CreateInstance<CombatBalance>();
            try
            {
                Assert.AreEqual(1, balance.BossStage(.71f));
                Assert.AreEqual(2, balance.BossStage(.70f));
                Assert.AreEqual(3, balance.BossStage(.35f));
                balance.thirdStage = .2f;
                Assert.AreEqual(2, balance.BossStage(.35f));
            }
            finally { UnityEngine.Object.DestroyImmediate(balance); }
        }

        [Test]
        public void TravelPreservesVitalsAndCooldownsButRespawnResetsThem()
        {
            var skills = new PlayerModel(null, 1.6f)
            {
                power = 87, dash = .8f, pulse = 1.3f, combo = 2
            };
            skills.Health.hp = 42;
            skills.Weapon.charge = 1;
            skills.Weapon.windup = .4f;
            skills.ResetCombat(false);
            skills.ResetTimers(false);
            Assert.AreEqual(42, skills.Health.hp);
            Assert.AreEqual(87, skills.power);
            Assert.AreEqual(.8f, skills.dash);
            Assert.AreEqual(1.3f, skills.pulse);
            Assert.AreEqual(0, skills.Weapon.charge);
            Assert.AreEqual(0, skills.combo);
            Assert.IsFalse(skills.Casting);
            skills.ResetCombat(true);
            skills.ResetTimers(true);
            Assert.AreEqual(100, skills.Health.hp);
            Assert.AreEqual(0, skills.power);
            Assert.AreEqual(0, skills.dash);
            Assert.AreEqual(0, skills.pulse);
        }

        [Test]
        public void LaneChecksBothWidthAndDistanceInGroundPlane()
        {
            bool Inside(Vector3 point) => BattleMath.InLane(point, Vector3.zero, Vector3.forward, 5, .5f);
            Assert.IsTrue(Inside(new Vector3(.5f, 10, 5)));
            Assert.IsFalse(Inside(new Vector3(.6f, 0, 4)));
            Assert.IsFalse(Inside(new Vector3(0, 0, 5.1f)));
            Assert.IsFalse(Inside(Vector3.back));
        }
    }
}
