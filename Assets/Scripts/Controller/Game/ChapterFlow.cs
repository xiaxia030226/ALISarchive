using UnityEngine;

namespace SkyDeck
{
    internal sealed class ChapterFlow : IBattleMode
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly PlayerModel combat;
        readonly Encounters encounters;
        readonly ChapterDevices devices;
        readonly ChapterWaves waves;
        readonly ChallengeController challenge;
        readonly RoomController rooms;
        readonly DeviceInteractionController interactions;
        readonly ChipPanelController chips;
        readonly System.Action<DeviceModel> updateBeam;
        public readonly ChapterModel Chapter;
        int Area => Chapter.Area;
        Progress State => Chapter.State;

        public ChapterFlow(DeckBattle scene, BattleArena arena, PlayerModel combat, Encounters encounters, BattleCamera camera)
        {
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
            this.encounters = encounters;
            Chapter = new ChapterModel(scene.balance, encounters.boss.State);
            updateBeam = encounters.UpdateBeam;
            devices = new ChapterDevices(scene.fx, arena, combat, text => Chapter.Tell(text));
            waves = new ChapterWaves(arena, encounters, Chapter.Waves);
            chips = new ChipPanelController(scene.fx, arena, combat, Chapter);
            challenge = new ChallengeController(Chapter, combat);
            rooms = new RoomController(scene, arena, combat, Chapter, devices, waves, camera, chips, challenge);
            interactions = new DeviceInteractionController(scene.fx, arena, combat, Chapter, devices, rooms, chips);
            encounters.boss.StageChanged += stage => Chapter.Tell(stage == 2 ? "第二阶段   /   增援抵达，避开冲撞！" : "第三阶段   /   旋转弹幕结束后瞄准核心！", 2);
        }

        public bool AllowSword => true;

        public void Move(Vector3 step) => devices.MoveInRoom(step);
        public void Pulse() => devices.PowerNearby();
        public float ShotDistance(Vector3 origin, Vector3 direction, bool strong) => devices.ShotDistance(origin, direction, strong);
        public void Begin()
        {
            arena.Chapter.Load();
            if (!arena.Chapter.chips)
                arena.Chapter.chips = ScriptableObject.CreateInstance<ChipCatalog>();
            ChipProgression.Grant(arena.Chapter.data);
            BindLoadout();
            arena.State.started = true;
            rooms.Travel(State.checkpoint, -1);
        }

        public bool HandleInput(in GameInput input)
        {
            if (arena.State.loading)
                return true;
            if (arena.State.finished)
            {
                Cursor.visible = true;
                if (Area == Sector.Trial)
                {
                    if (input.Retry) rooms.Travel(Sector.Trial, -1);
                    else if (input.Use) rooms.Travel(5, -1);
                    return true;
                }
                if (Chapter.ending && (input.Confirm || input.Use))
                {
                    arena.State.finished = Chapter.ending = false;
                    scene.player.ResetPose();
                }
                else if (input.Retry)
                    rooms.Travel(State.checkpoint, -1);
                return true;
            }

            if (input.Chips) Chapter.chipHint = null;
            if (input.Pause)
                Chapter.page = Chapter.page == ChapterPage.None ? ChapterPage.Pause : ChapterPage.None;
            else if (input.Map)
                Chapter.page = Chapter.page == ChapterPage.Map ? ChapterPage.None : ChapterPage.Map;
            else if (input.Chips)
                Chapter.page = Chapter.page == ChapterPage.Chips ? ChapterPage.None : ChapterPage.Chips;
            arena.State.paused = Chapter.page != ChapterPage.None;
            if (arena.State.paused)
            {
                Cursor.visible = true;
                if (Chapter.page == ChapterPage.Chips) chips.HandleInput(input);
                if (Chapter.page == ChapterPage.Pause && input.Retry)
                    rooms.Travel(State.checkpoint, -1);
                if (Chapter.page == ChapterPage.Pause && input.ResetHeld)
                {
                    Chapter.holdReset += input.RealDelta;
                    if (Chapter.holdReset >= 2)
                    {
                        arena.Chapter.data = new Progress();
                        BindLoadout();
                        arena.State.kills = 0;
                        arena.Time.ResetElapsed();
                        Chapter.holdReset = 0;
                        rooms.Travel(0, -1);
                    }
                }
                else
                    Chapter.holdReset = 0;
                return true;
            }

            Chapter.holdReset = 0;
            if (!combat.CanCharge && input.Battle.charge)
                Chapter.Tell("在教学楼屋顶完成战斗，解锁蓄力贯穿炮。", 1.5f);
            if (!combat.CanPulse && input.Battle.pulse)
                Chapter.Tell("在物资仓库找回供电模块，解锁电磁脉冲。");
            if (combat.Casting)
                return false;
            if (input.Use && Chapter.near != null && Chapter.near.Active)
            {
                interactions.Use(Chapter.near);
                return true;
            }

            return false;
        }

        void BindLoadout()
        {
            Chapter.Bind(arena.Chapter.data);
            combat.SetProgress(State);
            combat.BindLoadout(new ChipLoadout(State, arena.Chapter.chips));
        }

        public void Tick(float dt)
        {
            Chapter.notice -= dt;
            Chapter.transition -= dt;
            Chapter.near = DeviceTriggers.Nearest(arena.room, arena.Pos, updateBeam);

            if (challenge.Expired(arena.elapsed))
            {
                arena.State.finished = true;
                return;
            }
            encounters.Tick(dt);
            if (arena.State.finished || Chapter.trial.Completed || !waves.JustCleared(dt))
                return;
            if (Area == Sector.Trial)
            {
                challenge.Complete();
            }
            else if (Area == 6)
            {
                State.won = true;
                Chapter.Tell("安保机停止运转。到场地中央领取冲刺核心。", 5);
            }
            else if (Area == 1)
                combat.Reward("蓄力贯穿炮", "黄标贯穿，满蓄闪光时松开可增伤", "按住右键");
            else if (waves.Groups > 0)
                Chapter.Tell("本区安全  ·  通行限制解除");
            chips.GrantRewards();
            devices.RefreshDevices();
            arena.Chapter.Save();
            if (waves.Groups > 0)
                scene.fx.Sound(4);
        }
    }
}
