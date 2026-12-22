using System.Collections;
using UnityEngine;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    internal sealed class RoomController
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly PlayerModel combat;
        readonly ChapterModel chapter;
        Progress State => chapter.State;
        readonly ChapterDevices devices;
        readonly ChipPanelController chips;
        readonly ChapterWaves waves;
        readonly BattleCamera camera;
        readonly ChallengeController challenge;

        public RoomController(DeckBattle scene, BattleArena arena, PlayerModel combat, ChapterModel chapter,
            ChapterDevices devices, ChapterWaves waves, BattleCamera camera, ChipPanelController chips,
            ChallengeController challenge)
        {
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
            this.chapter = chapter;
            this.devices = devices;
            this.chips = chips;
            this.waves = waves;
            this.camera = camera;
            this.challenge = challenge;
        }

        public void Travel(int target, int from) => scene.StartCoroutine(Load(target, from));

        IEnumerator Load(int target, int from)
        {
            arena.State.loading = true;
            chapter.trial.Stop();
            arena.EmptyArena();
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
            waves.Enter();
            challenge.Enter(target, arena.elapsed);
            if (target == 0 && !State.dash)
                chapter.Tell("通讯中断了……勇者出发！先去东侧的屋顶。", 4);
            if (target == 1 && State.dash && !State.GridOpen)
                chapter.Tell("向北冲刺，穿越青色电网。", 4);
            if (target == 6 && !State.won)
                chapter.Tell("安保系统失控！红线出现时向侧面移动。", 3);
            if (target == 2 && !State.Clear(2))
                chapter.Tell("警报来自南侧仓库。要先清除失控的训练机。", 4);
            if (target == 3 && !combat.CanPulse)
                chapter.Tell("供电模块就在东边！发光的隔板也许能用蓄力炮击碎。", 4);
            if (target == 4 && !chapter.BridgeOn)
                chapter.Tell("射击两枚金色开关恢复通行。电磁脉冲能打开北侧屏障。", 4);
            if (target == 7 && !State.complete)
                chapter.Tell("绕过喷泉，前往东侧通讯台发送信号。", 4);
            chips.GrantRewards();
            if (target == 5)
                chapter.Tell((State.TrialWon ? "南侧橙色门可重复挑战。" : "南侧橙色门限时挑战，首胜扩容并获得勇者之心。")
                    + (chapter.notice > 0 ? "  " + chapter.message : "  绿色终端可维修存档。"), 5);
            arena.Chapter.Save();
            arena.State.loading = false;
        }
    }
}
