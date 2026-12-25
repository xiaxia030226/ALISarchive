using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SkyDeck.Tests
{
    // 验证时间、闪避、盾、蓄力、射线、墙体、弹体与场景引用。
    public sealed class MvcRegressionTests
    {
        CombatBalance balance;
        PlayerModel player;
        GameTimeSystem clock;

        [SetUp]
        public void SetUp()
        {
            balance = ScriptableObject.CreateInstance<CombatBalance>();
            clock = new GameTimeSystem();
            player = new PlayerModel(balance, 1.6f);
            player.ResetTimers(true);
            player.Events.SlowMotion += clock.SlowFor;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(balance);

        [Test]
        public void PausingFreezesTrialSlowMotionInvulnerabilityAndCooldown()
        {
            var trial = new TrialRun();
            trial.Start(0);
            player.StartEvade(Vector3.zero, Vector3.forward);
            player.Threat(false, true, 12);
            var pause = clock.Advance(30, false, false, true);
            player.Advance(pause);
            player.TickCooldowns(pause.Combat);
            Assert.AreEqual(30, pause.UI);
            Assert.AreEqual(.36f, clock.SlowRemaining);
            Assert.AreEqual(.33f, player.Health.immune);
            Assert.AreEqual(.88f, player.dash, .0001f);
            var frame = clock.Advance(.05f, true, false, true);
            player.TickCooldowns(frame.Combat);
            trial.Tick(clock.Elapsed);
            Assert.AreEqual(89.95f, trial.Remaining, .0001f);
            Assert.AreEqual(.016f, clock.Clock, .0001f);
            Assert.AreEqual(.864f, player.dash, .0001f);
        }

        [Test]
        public void CastWinsOverSlowAndBothExpireOnActiveTime()
        {
            player.Weapon.windup = .68f;
            clock.SlowFor(.42f);
            clock.SlowFor(.36f);
            var step = clock.Advance(.3f, true, player.Casting, true);
            player.Advance(step);
            Assert.AreEqual(.05f, step.Active);
            Assert.AreEqual(.009f, step.Combat, .0001f);
            Assert.AreEqual(.37f, clock.SlowRemaining, .0001f);
            Assert.AreEqual(.63f, player.Weapon.windup, .0001f);
        }

        [Test]
        public void IdleTrainingAdvancesEffectsOnly()
        {
            clock.Advance(.02f, true, false, false);
            Assert.AreEqual(.02f, clock.Clock);
            Assert.Zero(clock.Elapsed);
        }

        [Test]
        public void OriginThreatPaysOnceEvenWhenOtherAttacksLand()
        {
            int count = 0;
            player.Events.PerfectDodge += () => count++;
            player.StartEvade(Vector3.forward * 2, Vector3.right);
            player.BeamThreat(Vector3.right * 3, Vector3.zero, Vector3.forward, 4, .3f, 18);
            player.Threat(true, true, 12);
            Assert.AreEqual(1, count);
            Assert.AreEqual(20, player.power);
            Assert.AreEqual(100, player.Health.hp);
            player.TickCooldowns(.34f);
            player.Hurt(12);
            player.Hurt(12);
            Assert.AreEqual(88, player.Health.hp);
        }

        [Test]
        public void PriorImmunityOrLateContactCannotAwardDodge()
        {
            player.Health.immune = 1.3f;
            player.StartEvade(Vector3.zero, Vector3.right);
            player.Threat(true, true, 10);
            Assert.Zero(player.power);
            player.TickCooldowns(2);
            player.StartEvade(Vector3.zero, Vector3.right);
            for (int i = 0; i < 3; i++) player.Advance(clock.Advance(.05f, true, false, true));
            player.Threat(false, true, 10);
            Assert.Zero(player.power);
        }

        [Test]
        public void ShieldTriggersOncePerRoomAndCannotResurrect()
        {
            var chips = ScriptableObject.CreateInstance<ChipCatalog>();
            try
            {
                int shield = 1 << ChipCatalog.Shield;
                player.BindLoadout(new ChipLoadout(new Progress { found = shield, equipped = shield }, chips));
                player.Hurt(65);
                Assert.AreEqual(45, player.Health.Shield);
                player.TickCooldowns(1);
                player.Hurt(12);
                Assert.AreEqual(33, player.Health.Shield);
                Assert.AreEqual(35, player.Health.hp);
                player.TickCooldowns(4);
                player.Hurt(1);
                Assert.Zero(player.Health.Shield);
                player.ResetCombat(false);
                player.TickCooldowns(1);
                player.Hurt(100);
                Assert.Zero(player.Health.hp);
                Assert.Zero(player.Health.Shield);
            }
            finally { Object.DestroyImmediate(chips); }
        }

        [Test]
        public void ChargeCarriesOvershootIntoPerfectWindow()
        {
            int times = 0;
            player.Events.ChargeReady += () => times++;
            player.Weapon.UpdateCharge(1, true, null);
            Assert.AreEqual(.02f, player.Weapon.fullAge, .0001f);
            Assert.IsTrue(player.Perfect);
            player.Weapon.UpdateCharge(.19f, true, null);
            Assert.IsFalse(player.Perfect);
            Assert.AreEqual(1, times);
        }

        [Test]
        public void DashUnlockPrecedesCollisionAndSurvivesRebind()
        {
            var gate = new DeviceModel(Device.Barrier, 1, Vector3.forward * 6);
            var room = new RoomModel(1, new Vector2(12, 6), new Rect[0], new[] { gate });
            var state = new Progress();
            var p = Vector3.forward * 5;
            var step = Vector3.forward * 2;
            Assert.IsFalse(DeviceTriggers.Dash(room, state, p, step, .16f));
            state.dash = true;
            Assert.IsFalse(DeviceTriggers.Dash(room, state, p, -step, .16f));
            Assert.IsTrue(DeviceTriggers.Dash(room, state, p, step, .16f));
            Assert.Less(room.Slide(p, step).z, 6);
            state.gates |= 1 << 1;
            gate.Refresh(1, state);
            Assert.AreEqual(7, room.Slide(p, step).z, .001f);
            Assert.IsFalse(DeviceTriggers.Dash(room, state, p, step, .16f));
        }

        [Test]
        public void NearestInteractionSkipsInactiveSwitchAndBeam()
        {
            int pulses = 0;
            var clinic = new DeviceModel(Device.Clinic, 1, Vector3.right);
            var room = new RoomModel(4, new Vector2(12, 6), new Rect[0], new[] {
                new DeviceModel(Device.Cache, 0, Vector3.zero, false),
                new DeviceModel(Device.Switch, 5, Vector3.zero),
                new DeviceModel(Device.Beam, 1, Vector3.zero), clinic });
            Assert.AreSame(clinic, DeviceTriggers.Nearest(room, Vector3.zero, _ => pulses++));
            Assert.AreEqual(1, pulses);
            Assert.IsFalse(DeviceTriggers.Pulse(room, new Progress(), Vector3.zero, 4.75f));
            Assert.IsTrue(DeviceTriggers.Pulse(room, new Progress(), Vector3.zero, 6.41f));
        }

        [Test]
        public void SwitchRequiresClearShotAndCorrectWidth()
        {
            bool Hit(float x, float length) => DeviceTriggers.Shoot(
                new DeviceModel(Device.Switch, 5, new Vector3(x, 0, 5)), 4,
                Vector3.zero, Vector3.forward, length, out _);
            Assert.IsTrue(Hit(.65f, 10));
            Assert.IsFalse(Hit(.66f, 10));
            Assert.IsFalse(Hit(0, 4));
        }

        [Test]
        public void EnemyAndProjectileSimulateWithoutSceneObjects()
        {
            var enemy = new Enemy(EnemyKind.Bulwark, Vector3.zero, Vector3.forward, 100, 1, 0);
            Assert.AreEqual(30, enemy.Mitigate(100, Vector3.forward));
            Assert.AreEqual(100, enemy.Mitigate(100, Vector3.back));
            var round = new ProjectileModel(Vector3.zero, Vector3.forward * 5);
            Assert.AreEqual(Vector3.forward * .25f, round.Advance(.05f));
        }

        [Test]
        public void AllEntryAndRoomScenesKeepScriptBindings()
        {
            foreach (string path in new[] { "Assets/Demos/ALISGame/Scenes/Adventure.unity", "Assets/Demos/ALISGame/Scenes/SkyDeck.unity" }
                .Concat(Enumerable.Range(0, Sector.Scenes.Length).Select(Sector.Path)))
            {
                var scene = SceneManager.GetSceneByPath(path);
                bool opened = !scene.isLoaded;
                if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    var roots = scene.GetRootGameObjects();
                    foreach (var component in roots.SelectMany(root => root.GetComponentsInChildren<Component>(true)))
                        Assert.IsTrue(component != null, path);
                    if (path.StartsWith("Assets/Demos/ALISGame/Scenes/"))
                    {
                        var entry = roots.SelectMany(root => root.GetComponentsInChildren<DeckBattle>(true)).Single();
                        Assert.IsTrue(entry.player && entry.view && entry.fx && entry.orb && entry.bolt && entry.scout && entry.guard, path);
                        Assert.AreEqual(path.EndsWith("Adventure.unity"), entry.GetComponent<Expedition>() != null);
                    }
                    else
                    {
                        var sector = roots.SelectMany(root => root.GetComponentsInChildren<Sector>(true)).Single();
                        var model = sector.Bind();
                        Assert.AreEqual(path, Sector.Path(model.index));
                        Assert.AreEqual(sector.stations.Count, model.stations.Count);
                    }
                }
                finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
            }
        }
    }
}
