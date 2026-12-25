using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleColors;
using UnityEngine.UI;

namespace SkyDeck
{
    // 显示当前目标、交互提示、首领、地图、暂停与核心调试。
    internal sealed partial class Journal
    {
        readonly BattleArena arena;
        readonly PlayerModel combat;
        readonly HudCanvas ui;
        readonly ChapterModel chapter;
        readonly ChapterOverlay overlay;
        string CoreCount => System.Linq.Enumerable.Count(arena.Cores.Catalog.cores, c => chapter.State.book.Knows(c.id))
            + " / " + arena.Cores.Catalog.cores.Length;
        public bool ReadDialogue()
        {
            if (!chapter.Guide.Playing) return false;
            overlay.Dialogue();
            return true;
        }
        public Journal(BattleArena arena, PlayerModel combat, HudCanvas ui, ChapterModel chapter)
        {
            this.arena = arena;
            this.combat = combat;
            this.ui = ui;
            this.chapter = chapter;
            overlay = new ChapterOverlay(ui, arena, chapter);
        }

        string Objective()
        {
            if (chapter.Guide.TrialReady) return "F 开始挑战   /   R 返回";
            if (!chapter.State.book.registered) return "靠近绿色终端按 F 登记";
            if (chapter.Guide.Sampling) return "靠近点火器按 F 拆卸";
            if (chapter.Guide.Testing) return "左键试射  /  F 代射";
            if (chapter.Guide.line != Vector3.zero) return "穿过黄色虚线开始下一波";
            if (chapter.Guide.NeedsBridge) return "射亮两个黄色开关";
            if (chapter.Area == Sector.Trial)
                return chapter.trial.Completed ? "挑战成功  ·  西侧返回维修站" :
                    $"限时挑战    {Min(3, chapter.Waves.Batch + 1)} / 3     {CeilToInt(chapter.trial.Remaining)} 秒";
            if (chapter.State.complete)
                return "自由探索   ·   回访与挑战";
            if (chapter.Area == 7)
                return "前往喷泉旁的通讯台";
            if (chapter.State.dash)
            {
                if (chapter.Area == 1)
                    return chapter.State.GridOpen ? "穿过北侧通道前往广场" : "靠近北侧电网，向前冲刺";
                if (chapter.Area == 6 || chapter.Area == 0)
                    return chapter.Area == 6 ? "南侧升降梯直达开发部" : "向东返回教学楼屋顶";
                return "返回屋顶，向北穿过电网";
            }

            if (chapter.Area == 6)
                return chapter.State.won ? "拾取冲刺核心" : "击败大魔王优香与增援";
            if (!chapter.State.Clear(chapter.Area))
                return "清除敌机   " + (chapter.Waves.Batch + 1) + " / " + chapter.Waves.Groups;
            if (chapter.Area == 2 && !chapter.State.HasPower)
                return "前往南侧仓库寻找供电模块";
            if (chapter.Area == 3)
                return chapter.State.HasPower ? "原路返回训练场" : "取走东侧供电模块";
            if (chapter.Area == 4 && !chapter.BridgeOn)
                return "射击黄色电源开关   " + (chapter.State.Has(5, chapter.State.gates) || chapter.State.Has(6, chapter.State.gates) ? "1" : "0") + " / 2";
            return chapter.Area == 5 ? "维修存档后，向东挑战魔王" : "沿蓝色信标向东前进";
        }

        string Caption(DeviceModel s)
        {
            switch (s.type)
            {
                case Device.Exit:
                case Device.Lift:
                    return Sector.Titles[s.id];
                case Device.Clinic:
                    return "维修 / 存档";
                case Device.Cache:
                    return "开发资料";
                case Device.Core:
                    return "冲刺核心";
                case Device.Archive:
                    return "供电模块";
                case Device.Console:
                    return "提交作品";
                case Device.Switch:
                    return "射击";
                case Device.Barrier:
                    return chapter.Area == 1 ? (chapter.State.dash ? "空格  冲刺" : "需要冲刺核心") : chapter.Area == 3 ? "蓄力击破" : "E  脉冲";
                default:
                    return "";
            }
        }

        public void Sight(Enemy e)
        {
            if (e.aim.sqrMagnitude < .1f)
                return;
            var a = ui.Pixel(e.Position);
            var b = ui.Pixel(e.Position + e.aim * 24);
            var line = b - a;
            float angle = Atan2(line.y, line.x) * Rad2Deg;
            var mid = (a + b) / 2;
            ui.Take<Image>(mid.x - line.magnitude * .5f, mid.y - 2, line.magnitude, 4, new Color(1, .12f, .25f, .72f), angle);
        }

        public void BossBar(Enemy e)
        {
            if (e.timer < .82f && e.wind <= 0 && e.rush <= 0 && chapter.Boss.sweep <= 0)
                Sight(e);
            var core = ui.Pixel(e.Position);
            ui.Take<Image>(core.x - 13, core.y - 13, 26, 26, Navy, 45);
            ui.Take<Image>(core.x - 9, core.y - 9, 18, 18, e.wind > 0 ? Amber : Aqua, 45);
            float x = ui.uiWidth * .5f - 233;
            ui.Panel(x, 22, 466, 58, Red);
            ui.Text("大魔王优香    /    0" + chapter.Boss.stage + (e.wind > 0 ? "    核心暴露！" : e.rush > 0 ? "    冲撞！" : chapter.Boss.sweep > 0 ? "    扫射！" : ""), x, 24, 466, 33, 18, e.wind > 0 ? Amber : Snow);
            ui.HealthBar(x + 14, 63, 438, 8, e.hp, e.loss, e.max, Red);
            foreach (float r in new[]
            {
                chapter.Balance.thirdStage,
                chapter.Balance.secondStage
            }

            )
                ui.Fill(x + 14 + 438 * r, 61, 2, 12, Snow);
        }

        public void Draw(float mid, float bottom)
        {
            foreach (var s in arena.room.stations)
            {
                if (!s.Active || s.type == Device.Beam)
                    continue;
                Vector2 p = ui.Pixel(s.Point + Vector3.up * 1.94f);
                bool off = p.x < 70 || p.x > ui.uiWidth - 70 || p.y < 85 || p.y > bottom - 26;
                if (off && s != chapter.near && s.type != Device.Exit && s.type != Device.Lift && s.type != Device.Archive && s.type != Device.Switch && s.type != Device.Console && s.type != Device.Core)
                    continue;
                if (s.id == 7 && s.type == Device.Exit && !chapter.State.dash)
                    continue;
                var from = new Vector2(mid, ui.uiHeight * .5f);
                Vector2 offset = p - from;
                if (off)
                    p = from + offset / Max(1, Max(Abs(offset.x) / (mid - 84), Abs(offset.y) / (ui.uiHeight * .5f - 116)));
                bool can = !chapter.Guide.Priority && s == chapter.near && s.type != Device.Barrier;
                string name = (can ? "F   " : "") + Caption(s);
                Color c = chapter.Lock(s) != null ? new Color32(255, 164, 142, 255) : s.type == Device.Exit ? Aqua : Amber;
                float w = Max(64, name.Length * 16 + 20);
                ui.Card(p.x - w / 2, p.y - 14, w, 28, can ? Sun : Slate);
                ui.Text(name, p.x - w / 2, p.y - 13, w, 26, 15, can ? Brown : c);
                if (off)
                    ui.Text("▶", p.x - 14 + offset.normalized.x * (w / 2 + 11), p.y - 14 + offset.normalized.y * 23, 28, 28, 20, Navy, Atan2(offset.y, offset.x) * Rad2Deg);
            }

            ui.AreaTag((chapter.Area + 1).ToString("00"), Sector.Titles[chapter.Area]);
            float target = ui.uiWidth - 476;
            ui.Card(target, 19, 372, 56, Paper, DeckPanel.Shape.Facets);
            ui.Icon(Emblem.Radio,target+5,19,56);
            ui.Text(Objective(),target+58,18,304,56,17,Ink);
            ui.PauseKey();
            if (chapter.notice > 0 && !arena.State.paused && !arena.State.finished || arena.Chapter.SaveError)
            {
                ui.Panel(mid - 320, bottom - 84, 640, 42, Amber);
                ui.Text(arena.Chapter.SaveError ? "无法写入进度，请检查存档目录" : chapter.message, mid - 317, bottom - 84, 634, 42, 17, Snow);
            }

            overlay.Field(combat.rewardTime>0 ? 201 : combat.arrival>0 ? 139 : 93);
            if (chapter.transition > 0 && !arena.State.paused && !arena.State.finished)
                ui.Fill(0, 0, ui.uiWidth, ui.uiHeight, new Color(.77f, .94f, 1, chapter.transition * .82f));
        }
    }
}
