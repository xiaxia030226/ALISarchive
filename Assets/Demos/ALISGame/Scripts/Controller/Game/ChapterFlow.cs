using UnityEngine;

namespace SkyDeck
{
    // 读档后启动冒险，分派菜单、换区、交互、挑战及清场。
    internal sealed class ChapterFlow : IBattleMode
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly PlayerModel combat;
        readonly Encounters encounters;
        readonly ChapterDevices devices;
        readonly BattleCamera camera;
        readonly ChapterWaves waves;
        readonly ChallengeController challenge;
        readonly RoomController rooms;
        readonly DeviceInteractionController interactions;
        readonly System.Action<DeviceModel> updateBeam;
        public readonly ChapterModel Chapter;
        int Area => Chapter.Area;
        Progress State => Chapter.State;

        public ChapterFlow(DeckBattle scene, BattleArena arena, PlayerModel combat, Encounters encounters, BattleCamera camera)
        {
            this.scene = scene;
            this.camera = camera;
            this.arena = arena;
            this.combat = combat;
            this.encounters = encounters;
            Chapter = new ChapterModel(scene.balance, encounters.boss.State);
            updateBeam = encounters.UpdateBeam;
            devices = new ChapterDevices(scene.fx, arena, combat, text => Chapter.Tell(text));
            waves = new ChapterWaves(arena, encounters, Chapter.Waves);
            Chapter.Guide = new ChapterGuide(scene, arena, Chapter, combat);
            challenge = new ChallengeController(Chapter, combat);
            rooms = new RoomController(scene, arena, combat, Chapter, devices, waves, camera);
            interactions = new DeviceInteractionController(scene.fx, arena, combat, Chapter, devices, rooms);
            encounters.boss.StageChanged += stage => Chapter.Tell(stage == 2 ? "第二阶段   /   增援抵达，避开冲撞！" : "第三阶段   /   旋转弹幕结束后瞄准核心！", 2);
        }

        public bool AllowSword => true;

        public void Move(Vector3 step) => devices.MoveInRoom(step);
        public void Pulse() => devices.PowerNearby();
        public float ShotDistance(Vector3 origin, Vector3 direction, bool strong)
        {
            float distance = devices.ShotDistance(origin, direction, strong);
            if (strong) Chapter.Guide.CheckTargets(origin, direction, distance);
            return distance;
        }
        public void Begin()
        {
            arena.Chapter.Load();
            BindLoadout();
            arena.State.started = true;
            rooms.Travel(Chapter.Guide.ResumeRoom, -1);
        }

        bool HandleReturn(in GameInput input)
        {
            if (Chapter.returnPrompt == ReturnPrompt.Closed)
            {
                if (input.Menu != MenuCommand.AskReturn ||
                    (Chapter.page != ChapterPage.Pause && !Chapter.ending)) return false;
                Chapter.holdReset = 0;
                Chapter.returnPrompt = ReturnPrompt.Cancel;
                return true;
            }

            if (Chapter.returnPrompt == ReturnPrompt.Leaving) return true;
            if (input.Pause || (input.Confirm && Chapter.returnPrompt != ReturnPrompt.Confirm))
                Chapter.returnPrompt = ReturnPrompt.Closed;
            else if (input.Menu == MenuCommand.AcceptReturn || input.Confirm)
            {
                // Keep the last checkpoint intact. Only normal game events write progress.
                Chapter.returnPrompt = DemoCollection.DemoList.ReturnFrom(scene.gameObject.scene)
                    ? ReturnPrompt.Leaving : ReturnPrompt.Failed;
            }
            else if (input.Previous || input.Next)
                Chapter.returnPrompt = Chapter.returnPrompt == ReturnPrompt.Confirm
                    ? ReturnPrompt.Cancel : ReturnPrompt.Confirm;
            return true;
        }

        public bool HandleInput(in GameInput input)
        {
            if (arena.State.loading || HandleReturn(input))
                return true;
            // 先分流挑战重试、结局后继续探索和普通复活，避免 F 同时操作场景机关。
            if (Chapter.Guide.HandleDialogue(input))
            {
                if (!Chapter.Guide.Playing) camera.EndIntro();
                return true;
            }
            if (Chapter.page == ChapterPage.None && Chapter.Guide.TrialReady && input.Retry)
            {
                rooms.Travel(5, Sector.Trial);
                return true;
            }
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

            // 覆盖页面共用暂停状态；切页期间仍允许管理装备。
            var previous = Chapter.page;
            if (input.Pause)
                Chapter.page = Chapter.page == ChapterPage.None ? ChapterPage.Pause :
                    Chapter.page == ChapterPage.Archive ? ChapterPage.Pause : ChapterPage.None;
            else if (input.Help && Chapter.page == ChapterPage.Pause)
                Chapter.page = ChapterPage.Archive;
            else if (input.Map)
                Chapter.page = Chapter.page == ChapterPage.Map ? ChapterPage.None : ChapterPage.Map;
            else if (input.DebugMenu)
                Chapter.page = Chapter.page == ChapterPage.Cores ? ChapterPage.None : ChapterPage.Cores;
            arena.State.paused = Chapter.page != ChapterPage.None;
            if (arena.State.paused)
            {
                Cursor.visible = true;
                if (Chapter.page == ChapterPage.Cores && (input.Previous || input.Next))
                    Chapter.bugsPage = !Chapter.bugsPage;
                if (Chapter.page == ChapterPage.Pause && input.Retry)
                {
                    rooms.Travel(State.checkpoint, -1);
                    return true;
                }
                if (Chapter.page == ChapterPage.Pause && input.ResetHeld)
                {
                    // 这段逻辑在暂停分支内运行，松开或离开暂停页后必须重新计时。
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

            if (previous != ChapterPage.None)
            {
                Chapter.Guide.CloseInputs();
                return true;
            }
            Chapter.holdReset = 0;
            if (!combat.CanCharge && input.Battle.charge)
                Chapter.Tell("在教学楼屋顶完成战斗，解锁蓄力贯穿炮。", 1.5f);
            if (!combat.CanPulse && input.Battle.pulse)
                Chapter.Tell("在物资仓库找回供电模块，解锁电磁脉冲。");
            if (combat.Casting)
                return false;
            // 输入早于本帧移动，使用上次扫描的最近目标，并再次确认仍可用。
            bool picking = Chapter.Guide.UsingScrap(input);
            if (Chapter.Guide.Actions(input))
            {
                if (Chapter.Guide.ready && Area == Sector.Trial && !Chapter.trial.Running && !Chapter.trial.Completed)
                {
                    waves.Enter();
                    challenge.Enter(Area, arena.elapsed);
                }
                return true;
            }
            if (picking) return false;
            if (input.Use && Chapter.near != null && Chapter.near.Active)
            {
                var item = Chapter.near;
                if (item.type == Device.Exit && Chapter.Guide.BeforeExit(item.id)) return true;
                interactions.Use(item);
                return true;
            }

            return false;
        }

        void BindLoadout()
        {
            Chapter.Bind(arena.Chapter.data);
            Chapter.bugsPage = false;
            combat.SetProgress(State);
            State.book ??= new CoreBook();
            State.book.Initialize(State);
            combat.BindLoadout(null);
        }

        public void Tick(float dt)
        {
            Chapter.notice -= dt;
            Chapter.transition -= dt;
            Chapter.near = DeviceTriggers.Nearest(arena.room, arena.Pos, updateBeam);

            // 同帧超时先于清场，防止超过截止时刻后再发首胜奖励。
            if (challenge.Expired(arena.elapsed))
            {
                arena.State.finished = true;
                return;
            }
            Chapter.Guide.Demonstrate(dt);
            if (Chapter.Guide.TrialReady) return;
            arena.Cores.Tick(dt);
            encounters.Tick(dt);
            if (arena.State.finished || Chapter.Guide.BetweenWaves(dt)) return;
            int before = Chapter.Waves.Batch;
            if (Chapter.trial.Completed || !waves.JustCleared(dt))
            {
                if (before != Chapter.Waves.Batch) Chapter.Guide.practice = false;
                return;
            }
            if (Area == Sector.Trial)
            {
                challenge.Complete(arena.Cores);
            }
            else if (Area == 6)
            {
                State.won = true;
                Chapter.Tell("魔王已被击败。到场地中央领取冲刺核心。", 5);
            }
            else if (Area == 1)
                combat.Reward("蓄力贯穿炮", "黄标贯穿，满蓄闪光时松开可增伤", "按住右键");
            else if (waves.Groups > 0)
                Chapter.Tell("本区安全  ·  通行限制解除");
            Chapter.Guide.Cleared();
            devices.RefreshDevices();
            arena.Chapter.Save();
            if (waves.Groups > 0)
                scene.fx.Sound(4);
        }
    }
}
