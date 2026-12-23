using System.Collections;
using UnityEngine;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    // 组织卸载前清理、加载等待、复位、出生位置、刷怪、奖励和保存。
    internal sealed class RoomController
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly PlayerModel combat;
        readonly ChapterModel chapter;
        Progress State => chapter.State;
        readonly ChapterDevices devices;
        readonly ChapterWaves waves;
        readonly BattleCamera camera;

        public RoomController(DeckBattle scene, BattleArena arena, PlayerModel combat, ChapterModel chapter,
            ChapterDevices devices, ChapterWaves waves, BattleCamera camera)
        {
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
            this.chapter = chapter;
            this.devices = devices;
            this.waves = waves;
            this.camera = camera;
        }

        public void Travel(int target, int from) => scene.StartCoroutine(Load(target, from));

        IEnumerator Load(int target, int from)
        {
            arena.State.loading = true;
            chapter.trial.Stop();
            arena.EmptyArena();
            // 负的来源编号表示初始化或复活，普通换区则保留能量和部分冷却。
            combat.ResetCombat(from < 0);
            yield return SectorLoader.Load(arena, target);
            if (!State.Has(target, State.visited))
                combat.arrival = 2.6f;
            State.visited |= 1 << target;
            arena.State.finished = arena.State.paused = false;
            chapter.Enter(target);
            combat.ResetTimers(from < 0);
            combat.Health.immune = 1.3f;
            Vector3 p = new Vector3(-4, 0, 0);
            // 常规进入从回程门向内偏移，复活则寻找维修终端附近的位置。
            foreach (var s in arena.room.stations)
            {
                if (from == -1 && s.type == Device.Clinic)
                    p = s.Point + Vector3.right * 1.9f;
                if ((s.type == Device.Exit || s.type == Device.Lift) &&
                    (s.id == from || target == Sector.Trial && from < 0))
                    p = s.Point - Flat(s.Point).normalized * 2.25f;
            }

            arena.SetPosition(p);
            scene.player.transform.rotation = Quaternion.Euler(0, 145, 0);
            combat.look = scene.player.transform.forward;
            scene.player.ResetPose();
            camera.Reset(1.5f);
            devices.RefreshDevices();
            if (target != Sector.Trial) waves.Enter(chapter.Guide.RestoreLesson);
            else { chapter.Waves.Batch = 0; chapter.Waves.Groups = 3; }
            chapter.Guide.Enter(from);
            if (chapter.Guide.Id == 17 || chapter.Guide.Id == 18) camera.FrameBoss();
            if (chapter.Guide.Playing) chapter.transition = 0;
            if (target == 0 && !State.dash)
                chapter.Tell("准备好就从东门前往屋顶。", 4);
            if (target == 1 && State.dash && !State.GridOpen)
                chapter.Tell("向北冲刺，穿越青色电网。", 4);
            if (target == 6 && !State.won)
                chapter.Tell("大魔王优香  ·  红线出现时向侧面移动。", 3);
            if (target == 2 && !State.Clear(2))
                chapter.Tell("清除演习机，去南侧仓库取电。", 4);
            if (target == 3 && !combat.CanPulse)
                chapter.Tell("供电模块就在东边！发光的隔板也许能用蓄力炮击碎。", 4);
            if (target == 4 && !chapter.BridgeOn)
                chapter.Tell("射击两枚金色开关恢复通行。电磁脉冲能打开北侧屏障。", 4);
            if (target == 7 && !State.complete)
                chapter.Tell("绕过喷泉，前往东侧通讯台提交作品。", 4);
            if (target == 5)
                chapter.Tell((State.TrialWon ? "南侧橙色门可重复挑战。" : "南侧橙色门限时挑战，首胜收录「延迟重演」。")
                    + (chapter.notice > 0 ? "  " + chapter.message : "  绿色终端可维修存档。"), 5);
            arena.Chapter.Save();
            arena.State.loading = false;
        }
    }
}
