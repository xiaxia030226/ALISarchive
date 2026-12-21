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
            if (chapterFlow.Area == Sector.Trial)
                return chapterFlow.trial.Completed ? "挑战成功  ·  西侧返回维修站" :
                    $"限时挑战    {Min(3, chapterFlow.waves.batch + 1)} / 3     {CeilToInt(chapterFlow.trial.Remaining)} 秒";
            if (chapterFlow.State.complete)
                return chapterFlow.State.Count(chapterFlow.State.found) == ChipCatalog.Count ? "全芯片收集完成" : "自由探索   ·   找齐十五枚芯片";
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
            if (chapterFlow.notice > 0 && !arena.paused && !arena.finished || arena.Chapter.SaveError)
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
                else if (arena.finished && chapterFlow.Area == Sector.Trial)
                {
                    float y = ui.uiHeight * .5f - 100;
                    ui.Panel(mid - 300, y, 600, 200, Amber);
                    ui.Text(chapterFlow.trial.Expired ? "挑战超时" : "挑战中断", mid - 300, y + 26, 600, 55, 30, Snow);
                    ui.Text("R  重新挑战         F  返回维修站", mid - 300, y + 98, 600, 53, 21, Aqua);
                }
                else
                {
                    float y = ui.uiHeight * .5f - 142;
                    ui.Panel(mid - 315, y, 630, 284, combat.hp <= 0 ? Red : Aqua);
                    ui.Text(chapterFlow.ending ? "第一章   /   晴空之下的勇者" : arena.paused ? "冒险暂停" : "信号中断", mid - 300, y + 24, 600, 59, 30, Snow);
                    ui.Text(chapterFlow.ending ? "信号恢复了！下一站，中央数据塔。" : "最近终端    " + Sector.Titles[chapterFlow.State.checkpoint], mid - 300, y + 89, 600, 40, 20, Aqua);
                    ui.Text("芯片   " + chapterFlow.State.Count(chapterFlow.State.found) + " / 15       隐藏区域   " + chapterFlow.State.Count(chapterFlow.State.secrets) + " / 3", mid - 300, y + 135, 600, 39, 19, Snow);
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

        static string SkillCaption(SkillGraph graph) => graph.trigger switch
        {
            SkillEvent.NormalHit => "普通射击命中时触发",
            SkillEvent.FullHit => "蓄满后命中时触发",
            SkillEvent.ChargedHit => "蓄力命中时触发",
            SkillEvent.PerfectHit => "完美蓄力命中时触发",
            SkillEvent.Kill => "直接击破时触发",
            SkillEvent.PerfectDodge => "极限闪避时触发",
            SkillEvent.Pulse => "释放脉冲时触发",
            _ => "G  主动释放"
        };

        void Inventory(float mid)
        {
            var set = combat.loadout;
            var catalog = set.Catalog;
            int page = chapterFlow.chipPage;
            float top = ui.uiHeight * .5f - 316;
            float x = mid - 522;
            ui.Panel(x, top, 1044, 632, Aqua);
            ui.Text("芯 片 管 理", x + 22, top + 16, 192, 53, 26, Snow);
            ui.Text($"已收集   {chapterFlow.State.Count(chapterFlow.State.found)} / 15", x + 216, top + 23, 154, 39, 17, Aqua);
            ui.Text($"装备容量   {set.Used} / {set.Capacity}", x + 576, top + 21, 191, 42, 19, Amber);
            for (int k = 0; k < 6; k++)
                ui.Fill(x + 782 + k * 38, top + 33, 33, 15, k < set.Used ? Amber : k < set.Capacity ? Aqua : new Color(.24f,.34f,.46f));
            ui.Fill(x + 30, top + 81, 984, 1, new Color(.34f,.56f,.7f));
            string tab = page == 0 ? "基础强化" : page == 1 ? "技能改造" : "战斗特性";
            ui.Text($"〈   {tab}    {page + 1} / 3   〉", x + 30, top + 90, 646, 42, 19, Aqua);
            ui.Text("快速搭配", x + 700, top + 90, 314, 42, 19, Snow);
            for (int i = 0; i < 5; i++)
            {
                int id = page * 5 + i;
                float row = top + 141 + i * 71;
                bool owned = chapterFlow.State.Has(id, chapterFlow.State.found);
                bool on = set.Equipped(id);
                var tint = on ? Aqua : owned ? Snow : new Color(.63f,.73f,.83f);
                ui.Fill(x + 30, row, 646, 63, on ? new Color(.09f,.34f,.48f) : new Color(.11f,.23f,.37f));
                ui.Fill(x + 30, row, 4, 63, tint);
                ui.Text((i + 1).ToString(), x + 37, row, 40, 63, 20, tint);
                ui.Text(catalog[id].title, x + 77, row, 133, 63, 19, tint);
                string effect = owned ? catalog.Effect(id) : "获取  ·  " + ChipProgression.Sources[id];
                var graph = owned ? catalog[id].skill : null;
                ui.Text(effect, x + 210, row, 321, graph ? 36 : 63, 15, tint);
                if (graph) ui.Text(SkillCaption(graph),
                    x + 210, row + 33, 321, 24, 13, Aqua);
                ui.Text(catalog[id].cost.ToString(), x + 530, row, 36, 63, 19, Amber);
                ui.Text(on ? "已装备" : !owned ? "未解锁" : set.CanEquip(id) ? "可装备" : "容量不足", x + 570, row, 98, 63, 16, tint);
            }
            for (int n = 0; n < 4; n++)
            {
                float row = top + 141 + n * 89;
                var preset = ChipProgression.Presets[n];
                int cost = 0, mask = 0;
                foreach (int id in preset) { cost += catalog[id].cost; mask |= 1 << id; }
                bool ready = (mask & chapterFlow.State.found) == mask && set.Capacity >= cost;
                bool active = chapterFlow.State.equipped == mask;
                ui.Fill(x + 700, row, 314, 79, new Color(.11f,.23f,.37f));
                ui.Text($"F{n+1}    {ChipProgression.Styles[n]}   /   " + (active ? "使用中" : ready ? "可切换" : cost + " 点"), x + 700, row + 3, 314, 29, 17, active ? Amber : ready ? Aqua : Snow);
                for (int k = 0; k < preset.Length; k++)
                {
                    int id = preset[k];
                    ui.Text(catalog[id].title, x + 700 + k % 2 * 157, row + 31 + k / 2 * 21, 157, 20, 14,
                        chapterFlow.State.Has(id, chapterFlow.State.found) ? Aqua : new Color(.63f,.73f,.83f));
                }
            }
            string hint = chapterFlow.chipHint ?? "前两个隐藏区宝箱各扩容 1 点，维修站限时挑战首胜再扩容 1 点";
            ui.Text(hint, x + 20, top + 501, 1004, 41, 17, Amber);
            ui.Fill(x + 30, top + 555, 984, 1, new Color(.34f,.56f,.7f));
            ui.Text("A / D  或  ← / →  翻页      1–5  装卸本页芯片      F1–F4  切换搭配      Tab  返回", x + 20, top + 565, 1004, 52, 17, Snow);
        }

        void Atlas(float mid)
        {
            float y = ui.uiHeight * .5f;
            ui.Panel(mid - 600, y - 266, 1200, 532, Aqua);
            ui.Text("校园导览   /   第一章", mid - 570, y - 247, 1140, 48, 26, Snow);
            ui.Text((chapterFlow.State.dash ? "电磁冲刺" : "基础冲刺") + "  /  光之剑" + (combat.CanCharge ? "  /  贯穿炮" : "") + (combat.CanPulse ? "  /  电磁脉冲" : ""), mid + 80, y + 158, 455, 50, 17, Aqua);
            float[] x =
            {
                -490,
                -295,
                -100,
                -100,
                95,
                290,
                485,
                -295,
                290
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
                -116,
                116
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

            ui.Fill(mid + 288, y, 4, 116, Amber);
            for (int i = 0; i < Sector.Scenes.Length; i++)
            {
                float a = mid + x[i], b = y + z[i];
                bool seen = chapterFlow.State.Has(i, chapterFlow.State.visited);
                ui.Fill(a - 82, b - 35, 164, 70, i == chapterFlow.Area ? new Color(.04f, .72f, .85f) : seen ? new Color(.14f, .39f, .57f) : new Color(.17f, .23f, .35f));
                ui.Text(Sector.Titles[i], a - 80, b - 29, 160, 32, 19, Snow);
                string line = i == chapterFlow.Area ? "当前位置" : i == Sector.Trial ? chapterFlow.State.TrialWon ? "已通关" : "限时挑战" : i == chapterFlow.State.checkpoint ? "存档点" : !seen ? "未探索" : chapterFlow.State.Clear(i) ? "安全" : "未清除";
                ui.Text(line, a - 80, b + 2, 160, 29, 15, i == chapterFlow.Area ? Navy : Aqua);
            }

            ui.Text("隐藏区域  " + chapterFlow.State.Count(chapterFlow.State.secrets) + " / 3       芯片  " + chapterFlow.State.Count(chapterFlow.State.found) + " / 15       M 返回", mid - 390, y + 192, 780, 48, 18, Amber);
        }
    }
}
