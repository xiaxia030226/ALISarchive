using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleColors;
using UnityEngine.UI;

namespace SkyDeck
{
    internal sealed class Journal
    {
        readonly BattleArena arena;
        readonly CombatSkills combat;
        readonly HudCanvas ui;
        readonly ChapterFlow chapterFlow;
        public Journal(BattleArena arena, CombatSkills combat, HudCanvas ui, ChapterFlow chapterFlow)
        {
            this.arena = arena;
            this.combat = combat;
            this.ui = ui;
            this.chapterFlow = chapterFlow;
        }

        string Objective()
        {
            if (chapterFlow.State.complete)
                return chapterFlow.State.Count(chapterFlow.State.found) == 5 ? "全芯片收集完成" : "自由探索   ·   找齐五枚芯片";
            if (chapterFlow.Area == 7)
                return "前往喷泉旁的通讯台";
            if (chapterFlow.State.dash)
            {
                if (chapterFlow.Area == 1)
                    return chapterFlow.State.GridOpen ? "穿过北侧通道前往广场" : "靠近北侧电网，向前冲刺";
                if (chapterFlow.Area == 6 || chapterFlow.Area == 0)
                    return chapterFlow.Area == 6 ? "南侧升降梯直达开发部" : "向东返回教学楼屋顶";
                return "返回屋顶，向北穿过电网";
            }

            if (chapterFlow.Area == 6)
                return chapterFlow.State.won ? "拾取冲刺核心" : "消灭安保机及其增援";
            if (!chapterFlow.State.Clear(chapterFlow.Area))
                return "清除敌机   " + (chapterFlow.waves.batch + 1) + " / " + chapterFlow.waves.Groups;
            if (chapterFlow.Area == 2 && !chapterFlow.State.HasPower)
                return "前往南侧仓库寻找供电模块";
            if (chapterFlow.Area == 3)
                return chapterFlow.State.HasPower ? "原路返回训练场" : "取走东侧供电模块";
            if (chapterFlow.Area == 4 && !chapterFlow.BridgeOn)
                return "射击黄色电源开关   " + (chapterFlow.State.Has(5, chapterFlow.State.gates) || chapterFlow.State.Has(6, chapterFlow.State.gates) ? "1" : "0") + " / 2";
            return chapterFlow.Area == 5 ? "维修存档后，向东挑战守卫" : "沿蓝色信标向东前进";
        }

        string Caption(Station s)
        {
            switch (s.type)
            {
                case Device.Exit:
                case Device.Lift:
                    return Sector.Titles[s.id];
                case Device.Clinic:
                    return "维修 / 存档";
                case Device.Cache:
                    return "芯片箱";
                case Device.Core:
                    return "冲刺核心";
                case Device.Archive:
                    return "供电模块";
                case Device.Console:
                    return "发送信号";
                case Device.Switch:
                    return "射击";
                case Device.Barrier:
                    return chapterFlow.Area == 1 ? (chapterFlow.State.dash ? "空格  冲刺" : "需要冲刺核心") : chapterFlow.Area == 3 ? "蓄力击破" : "E  脉冲";
                default:
                    return "";
            }
        }

        public void Sight(Enemy e)
        {
            if (e.aim.sqrMagnitude < .1f)
                return;
            var a = ui.Pixel(e.t.position);
            var b = ui.Pixel(e.t.position + e.aim * 24);
            var line = b - a;
            float angle = Atan2(line.y, line.x) * Rad2Deg;
            var mid = (a + b) / 2;
            ui.Take<Image>(mid.x - line.magnitude * .5f, mid.y - 2, line.magnitude, 4, new Color(1, .12f, .25f, .72f), angle);
        }

        public void BossBar(Enemy e)
        {
            if (e.timer < .82f && e.wind <= 0 && e.rush <= 0 && chapterFlow.Boss.sweep <= 0)
                Sight(e);
            float x = ui.uiWidth * .5f - 233;
            ui.Panel(x, 22, 466, 58, Red);
            ui.Text("巡航守卫    /    0" + chapterFlow.Boss.stage + (e.wind > 0 ? "    核心暴露！" : e.rush > 0 ? "    冲撞！" : chapterFlow.Boss.sweep > 0 ? "    扫射！" : ""), x, 24, 466, 33, 18, e.wind > 0 ? Amber : Snow);
            ui.HealthBar(x + 14, 63, 438, 8, e.hp, e.loss, e.max, Red);
            foreach (float r in new[]
            {
                chapterFlow.Balance.thirdStage,
                chapterFlow.Balance.secondStage
            }

            )
                ui.Fill(x + 14 + 438 * r, 61, 2, 12, Snow);
        }

        public void Draw(float mid, float bottom)
        {
            foreach (var s in arena.room.stations)
            {
                if (!s.model.gameObject.activeSelf || s.type == Device.Beam)
                    continue;
                Vector2 p = ui.Pixel(s.Point + Vector3.up * 1.94f);
                bool off = p.x < 70 || p.x > ui.uiWidth - 70 || p.y < 85 || p.y > bottom - 26;
                if (off && s != chapterFlow.near && s.type != Device.Exit && s.type != Device.Lift && s.type != Device.Archive && s.type != Device.Switch && s.type != Device.Console && s.type != Device.Core)
                    continue;
                if (s.id == 7 && s.type == Device.Exit && !chapterFlow.State.dash)
                    continue;
                var from = new Vector2(mid, ui.uiHeight * .5f);
                Vector2 offset = p - from;
                if (off)
                    p = from + offset / Max(1, Max(Abs(offset.x) / (mid - 84), Abs(offset.y) / (ui.uiHeight * .5f - 116)));
                bool can = s == chapterFlow.near && s.type != Device.Barrier;
                string name = (can ? "F   " : "") + Caption(s);
                Color c = chapterFlow.Lock(s) != null ? new Color32(255, 164, 142, 255) : s.type == Device.Exit ? Aqua : Amber;
                float w = Max(64, name.Length * 16 + 20);
                ui.Fill(p.x - w / 2, p.y - 13, w, 26, Navy);
                ui.Text(name, p.x - w / 2, p.y - 13, w, 26, 15, c);
                if (off)
                    ui.Text("▶", p.x - 14 + offset.normalized.x * (w / 2 + 11), p.y - 14 + offset.normalized.y * 23, 28, 28, 20, Navy, Atan2(offset.y, offset.x) * Rad2Deg);
            }

            ui.Panel(24, 22, 259, 57, Aqua);
            ui.Text("0" + (chapterFlow.Area + 1), 31, 20, 65, 57, 25, Aqua);
            ui.Fill(97, 36, 2, 29, Snow);
            ui.Text(Sector.Titles[chapterFlow.Area], 102, 21, 175, 57, 21, Snow);
            ui.Panel(ui.uiWidth - 353, 22, 330, 57, Amber);
            ui.Text(Objective(), ui.uiWidth - 349, 21, 323, 57, 17, Snow);
            if (chapterFlow.notice > 0 || arena.Chapter.SaveError)
            {
                ui.Panel(mid - 320, bottom - 64, 640, 42, Amber);
                ui.Text(arena.Chapter.SaveError ? "无法写入进度，请检查存档目录" : chapterFlow.message, mid - 317, bottom - 64, 634, 42, 17, Snow);
            }

            if (arena.paused || arena.finished)
            {
                ui.Fill(0, 0, ui.uiWidth, ui.uiHeight, new Color(.03f, .09f, .17f, .65f));
                if (chapterFlow.page == ChapterPage.Map)
                    Atlas(mid);
                else if (chapterFlow.page == ChapterPage.Chips)
                    Inventory(mid);
                else
                {
                    float y = ui.uiHeight * .5f - 142;
                    ui.Panel(mid - 315, y, 630, 284, combat.hp <= 0 ? Red : Aqua);
                    ui.Text(chapterFlow.ending ? "第一章   /   晴空之下的勇者" : arena.paused ? "冒险暂停" : "信号中断", mid - 300, y + 24, 600, 59, 30, Snow);
                    ui.Text(chapterFlow.ending ? "信号恢复了！下一站，中央数据塔。" : "最近终端    " + Sector.Titles[chapterFlow.State.checkpoint], mid - 300, y + 89, 600, 40, 20, Aqua);
                    ui.Text("芯片   " + chapterFlow.State.Count(chapterFlow.State.found) + " / 5       隐藏区域   " + chapterFlow.State.Count(chapterFlow.State.secrets) + " / 3", mid - 300, y + 135, 600, 39, 19, Snow);
                    ui.Text(chapterFlow.ending ? "Enter  继续探索     R  返回终端" : arena.paused ? "Esc  继续     R  返回终端     H  显隐操作提示" : "R  在终端复活", mid - 305, y + 184, 610, 44, 19, Amber);
                    if (arena.paused)
                    {
                        ui.Text("长按 N 两秒清空本章进度并重新开始", mid - 300, y + 233, 600, 32, 15, Snow);
                        ui.Fill(mid - 300, y + 272, 300 * chapterFlow.holdReset, 4, Red);
                    }
                }
            }

            if (chapterFlow.transition > 0)
                ui.Fill(0, 0, ui.uiWidth, ui.uiHeight, new Color(.77f, .94f, 1, chapterFlow.transition * 2.5f));
        }

        void Inventory(float mid)
        {
            float y = ui.uiHeight * .5f - 245;
            ui.Panel(mid - 355, y, 710, 490, Aqua);
            var catalog = combat.loadout.Catalog;
            ui.Text("芯片管理       能量  " + combat.loadout.Used + " / " + catalog.capacity, mid - 340, y + 19, 680, 56, 27, Snow);
            for (int i = 0; i < ChipCatalog.Count; i++)
            {
                float row = y + 90 + i * 65;
                bool owned = chapterFlow.State.Has(i, chapterFlow.State.found);
                ui.Fill(mid - 320, row, 640, 55, new Color(.14f, .31f, .48f, .93f));
                ui.Text((i + 1) + "    " + (owned ? catalog[i].title : "未发现"), mid - 315, row, 175, 55, 18, owned ? Snow : Color.gray);
                var graph = owned ? catalog[i].skill : null;
                string effect = owned ? catalog.Effect(i) : "探索 " + Sector.Titles[new[] { 2, 3, 4, 5, 1 }[i]];
                ui.Text(effect, mid - 140, row, 245, graph ? 28 : 55, 17, Snow);
                if (graph)
                    ui.Text((graph.trigger == SkillEvent.Manual ? "G  " : "") + graph.name, mid - 140, row + 26, 245, 26, 14, Aqua);
                ui.Text("消耗 " + catalog[i].cost, mid + 100, row, 93, 55, 16, Amber);
                ui.Text(combat.loadout.Equipped(i) ? "已装备" : owned ? (combat.loadout.CanEquip(i) ? "可装备" : "能量不足") : "—", mid + 190, row, 128, 55, 17, Aqua);
            }

            ui.Text("按 1–5 装备或卸下芯片        Tab 返回", mid - 320, y + 425, 640, 42, 17, Amber);
        }

        void Atlas(float mid)
        {
            float y = ui.uiHeight * .5f;
            ui.Panel(mid - 600, y - 266, 1200, 532, Aqua);
            ui.Text("校园导览   /   第一章", mid - 570, y - 247, 1140, 48, 26, Snow);
            ui.Text((chapterFlow.State.dash ? "电磁冲刺" : "基础冲刺") + "  /  光之剑" + (combat.CanCharge ? "  /  贯穿炮" : "") + (combat.CanPulse ? "  /  电磁脉冲" : ""), mid + 126, y + 87, 423, 50, 17, Aqua);
            float[] x =
            {
                -490,
                -295,
                -100,
                -100,
                95,
                290,
                485,
                -295
            };
            float[] z =
            {
                0,
                0,
                0,
                116,
                0,
                0,
                0,
                -116
            };
            ui.Fill(mid - 490, y - 2, 975, 4, Aqua);
            ui.Fill(mid - 102, y, 4, 116, Aqua);
            ui.Fill(mid - 297, y - 116, 4, 116, chapterFlow.State.dash ? Aqua : Color.gray);
            if (chapterFlow.State.dash)
            {
                ui.Fill(mid - 490, y - 166, 975, 3, Amber);
                ui.Fill(mid - 490, y - 166, 3, 166, Amber);
                ui.Fill(mid + 485, y - 166, 3, 166, Amber);
                ui.Text("升降梯捷径", mid - 80, y - 198, 160, 32, 16, Amber);
            }

            for (int i = 0; i < 8; i++)
            {
                float a = mid + x[i], b = y + z[i];
                bool seen = chapterFlow.State.Has(i, chapterFlow.State.visited);
                ui.Fill(a - 82, b - 35, 164, 70, i == chapterFlow.Area ? new Color(.04f, .72f, .85f) : seen ? new Color(.14f, .39f, .57f) : new Color(.17f, .23f, .35f));
                ui.Text(Sector.Titles[i], a - 80, b - 29, 160, 32, 19, Snow);
                string line = i == chapterFlow.Area ? "当前位置" : i == chapterFlow.State.checkpoint ? "存档点" : !seen ? "未探索" : chapterFlow.State.Clear(i) ? "安全" : "未清除";
                ui.Text(line, a - 80, b + 2, 160, 29, 15, i == chapterFlow.Area ? Navy : Aqua);
            }

            ui.Text("隐藏区域  " + chapterFlow.State.Count(chapterFlow.State.secrets) + " / 3       芯片  " + chapterFlow.State.Count(chapterFlow.State.found) + " / 5       M 返回", mid - 390, y + 192, 780, 48, 18, Amber);
        }
    }
}
