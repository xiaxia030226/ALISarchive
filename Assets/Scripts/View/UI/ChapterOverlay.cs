using UnityEngine;
using UnityEngine.UI;
using static SkyDeck.BattleColors;
using static SkyDeck.CoreBook;

namespace SkyDeck
{
    internal sealed class ChapterOverlay
    {
        readonly HudCanvas ui;
        readonly BattleArena arena;
        readonly ChapterModel chapter;
        readonly Texture2D club, council;
        CoreRuntime C => arena.Cores;
        CoreBook B => C.Book;
        ChapterGuide G => chapter.Guide;
        float mid => ui.uiWidth * .5f;
        float top => ui.uiHeight * .5f - 275;
        static readonly Color Blue = new Color32(29, 69, 109, 255), Ink = new Color32(13, 34, 63, 251);
        static readonly Color Muted = new Color32(171, 201, 222, 255);
        static readonly string[] Details = { "选择一种行为，再点右侧装入。", "延迟 0.35 秒爆炸，范围内造成 82 伤害。",
            "留下 4 秒维修区，进入恢复 24 HP。", "清除附近普通弹。无法拦住激光和扫射。" };
        public ChapterOverlay(HudCanvas ui, BattleArena arena, ChapterModel chapter)
        {
            this.ui = ui;
            this.arena = arena;
            this.chapter = chapter;
            club = Resources.Load<Texture2D>("Chapter/Club");
            council = Resources.Load<Texture2D>("Chapter/Council");
        }
        void Left(string text, float x, float y, float w, float h, int size, Color color)
        {
            ui.Text(text, x, y, w, h, size, color);
            ui.LastText.alignment = TextAnchor.MiddleLeft;
            ui.LastText.horizontalOverflow = HorizontalWrapMode.Wrap;
        }
        public void Dialogue()
        {
            var l = G.Current.lines[G.Index];
            float x = mid - 615, y = ui.uiHeight - 246;
            ui.Fill(0, 0, ui.uiWidth, ui.uiHeight, new Color(.04f, .12f, .22f, .21f));
            ui.Panel(40, 32, 395, 50, Aqua);
            ui.Text("CH.01    /    " + G.Current.id + "    " + G.Current.title, 42, 32, 390, 50, 20, Snow);
            if ((G.Id == 17 || G.Id == 18) && chapter.page != ChapterPage.Archive)
            {
                ui.Panel(65, 150, 434, 85, Amber);
                ui.Text("大魔王   早濑优香" + (G.Id == 18 && G.Index < 2 ? "   100 kg" : ""), 66, 150, 430, 85, 26, Amber);
            }
            ui.Fill(0, y + 8, ui.uiWidth, 238, Ink);
            ui.Fill(0, y + 8, ui.uiWidth, 3, Aqua);
            bool boss = l.name == "大魔王优香";
            Color accent = boss ? Amber : Aqua;
            ui.Fill(x - 4, y - 20, 240, 240, accent);
            var face = ui.Take<RawImage>(x, y - 16, 232, 232, Snow);
            face.texture = l.row == 4 ? council : club;
            face.uvRect = l.row == 4 ? new Rect((l.col % 2) * .5f, .5f - l.col / 2 * .5f, .5f, .5f)
                : new Rect(l.col * .25f, .75f - l.row * .25f, .25f, .25f);
            float start = x + 270;
            Left(l.name, start, y + 22, 255, 48, 32, accent);
            bool local = G.Id <= 3 || G.Id == 20 || G.Id == 24 || l.row == 0;
            string label = boss ? "魔王城   /   预设台词" :
                (l.row == 4 ? "研讨会" : "游戏开发部") + (local ? "   /   现场" : "   /   通讯");
            Left(label, start + 228, y + 25, 440, 48, 18, Muted);
            ui.Fill(start, y + 77, 942, 1, Blue);
            Left(l.text, start, y + 80, 930, 103, 28, Snow);
            ui.Text($"H  记录      Esc  跳过本段      点击 / 空格  继续      {G.Index+1} / {G.Current.lines.Length}   ▶", mid + 4, y + 182, 616, 44, 17, accent);
            if (!G.history) return;
            ui.Fill(mid - 610, top, 1220, 550, Ink);
            Left("对话记录     /     " + G.Current.title, mid - 565, top + 18, 950, 56, 24, Aqua);
            int last = G.Index - G.scroll;
            for (int i = Mathf.Max(0, last - 5), n = 0; i <= last; i++, n++)
            {
                var r = G.Current.lines[i];
                float yy = top + 80 + n * 66;
                Left(r.name, mid - 565, yy, 175, 64, 21, r.name == "大魔王优香" ? Amber : Aqua);
                Left(r.text, mid - 380, yy, 940, 64, 20, Snow);
            }
            ui.Text("滚轮  翻阅       Esc / 点击  返回", mid - 300, top + 482, 600, 48, 18, Muted);
        }

        bool Button(string text, float x, float y, float w, bool selected = false, bool enabled = true)
        {
            var mouse = Input.mousePosition / ui.scale;
            bool hover = enabled && new Rect(x, y, w, 48).Contains(new Vector2(mouse.x, ui.uiHeight - mouse.y));
            ui.Fill(x, y, w, 48, selected ? Aqua : hover ? new Color32(48, 104, 158, 255) : Blue);
            ui.Text(text, x, y, w, 48, 18, selected ? Ink : enabled ? Snow : Muted);
            return hover && Input.GetMouseButtonDown(0);
        }

        public void Archive()
        {
            float x = mid - 620;
            ui.Fill(x, top - 50, 1240, 650, Ink);
            ui.Fill(x, top - 50, 1240, 4, Aqua);
            Left("第一章   /   剧情回看", x + 38, top - 34, 800, 48, 24, Aqua);
            ui.Text("Esc  返回暂停菜单", x + 942, top - 34, 280, 48, 18, Muted);
            for (int i = 0; i < 27; i++)
            {
                var entry = G.Scene(i + 1);
                bool seen = B.Seen(i + 1);
                var text = entry.id + "    " + (seen ? entry.title : "未解锁");
                if (Button(text, x + 35 + 395 * (i / 9), top + 35 + 60 * (i % 9), 378, false, seen))
                    G.Review(i + 1);
            }
        }

        public void Editor()
        {
            float x = mid - 550;
            ui.Fill(x, top, 1100, 550, Ink);
            ui.Fill(x, top, 1100, 4, Aqua);
            if (Button("行为核心", x + 30, top + 26, 190, !chapter.bugsPage)) chapter.bugsPage = false;
            if (Button("全局 BUG", x + 232, top + 26, 190, chapter.bugsPage)) chapter.bugsPage = true;
            ui.Text("战斗已暂停    /    Tab  返回", x + 748, top + 26, 330, 48, 19, Muted);
            if (chapter.bugsPage) Bugs(x);
            else
            {
                Left("行为库   /   点击选取", x + 34, top + 98, 265, 40, 18, Aqua);
                Left("快捷位       触发事件  ›        落点              已装行为", x + 348, top + 98, 720, 40, 18, Aqua);
                for (int i = 0; i < 3; i++)
                {
                    float y = top + 154 + i * 82;
                    int k = i + 1;
                    if (Button(B.Knows(k) ? Names[k] + "    " + Cooldown[k] + " s" : new[]{"训练场","训练场 · 维修机","仓库 · 盾卫"}[i],
                        x + 30, y, 263, B.hand == k, B.Knows(k))) B.hand = k;
                    int t = B.triggers[i];
                    ui.Text((i+1).ToString(), x + 328, y, 60, 48, 22, Amber);
                    if (Button(Events[t] + "  ›", x + 399, y, 150)) B.SetTrigger(i, (t+1)%6);
                    ui.Text(Locations[t], x + 550, y, 130, 48, 17, Muted);
                    ui.Text(Names[B.slots[i]], x + 691, y, 110, 48, 20, Snow);
                    if (Button("装入", x + 817, y, 123, false, B.hand != 0)) B.Install(i);
                    if (Button("卸下", x + 952, y, 118, false, B.slots[i] != 0)) B.slots[i] = 0;
                }
                string hint = !B.sampled ? "到训练场，靠近自爆机残骸按 F 拆卸。" : Details[B.hand];
                if (B.hand == 3 && !chapter.State.HasPower) hint += "  尚缺仓库供电模块。";
                Left(hint, x + 34, top + 398, 1030, 54, 20, Amber);
                Left("点事件名轮换六种触发条件，重复事件会交换。装入会替换原行为，同一行为只能放一格，移动保留冷却。", x + 34, top + 454, 1030, 65, 17, Muted);
            }
            if (Input.GetMouseButtonDown(0)) arena.Chapter.Save();
        }

        void Bugs(float x)
        {
            int count = (C.Double ? 1 : 0) + (C.Replay ? 1 : 0);
            Left($"已启用  {count} / 2     联网规则同时影响敌我双方", x + 34, top + 94, 1000, 42, 19, Aqua);
            int active = C.Bugs;
            for (int j = 0; j < 2; j++)
            {
                int i = active == 2 ? 1 - j : j;
                bool first = i == 0, on = (C.Bugs & 1 << i) != 0;
                bool trial = chapter.Area == Sector.Trial;
                bool unlocked = first ? B.tested : chapter.State.TrialWon || trial;
                float y = top + 148 + 148 * j;
                ui.Fill(x + 30, y, 1040, 132, Navy);
                Left((first ? "重复指令" : "延迟重演") + (trial ? "   /   仅限本次演习" : ""), x + 55, y + 10, 760, 44, 22, on ? Amber : Snow);
                string description = first ? "双方普通射击追加一枚偏转副弹。蓄力、激光、扫射和必杀不复制。" :
                    "爆破、地雷和迫击炮在原处延迟 0.8 秒再炸一次。重演不会继续复制。";
                Left(unlocked ? description : first ? "来源  ·  空中连廊计数靶" : "来源  ·  维修站南侧挑战首胜", x + 55, y + 58, 785, 58, 18, Muted);
                if (Button(!unlocked ? "未收录" : on ? "已开   /   关闭" : "已关   /   启用", x + 870, y + 42, 170, on, unlocked)) C.Toggle(1 << i);
            }
            Left("开关从下一次攻击开始生效。已经出膛的副弹与预警中的重演仍会落下。", x + 34, top + 455, 1020, 62, 18, Amber);
        }

        void Marker(Vector3 p, string label, Color color)
        {
            Vector2 at = ui.Pixel(p + Vector3.up * .6f);
            float w = 22 + 15 * label.Length;
            float x = Mathf.Clamp(at.x - w/2, 10, ui.uiWidth - w - 10);
            float y = Mathf.Clamp(at.y - 15, 92, ui.uiHeight - 165);
            ui.Fill(x,y,w,27,Ink);
            ui.Text(label,x,y,w,27,15,color);
        }

        public void Field()
        {
            if (arena.State.finished || arena.State.paused) return;
            if (B.sampled)
            {
                float x = mid - 369, y = ui.uiHeight - 107;
                ui.Fill(x,y,632,33,Navy);
                ui.Text("手边  " + Names[B.hand],x,y,131,33,16,Amber);
                for (int i = 0; i < 3; i++)
                {
                    int k = B.slots[i];
                    float left = x + 131 + i * 167;
                    ui.Text($"{i+1} {Events[B.triggers[i]]} · {Names[k]}",left,y,167,33,15,k == 0 ? Muted : Aqua);
                    if (C.cooldown[k] > 0) ui.Fill(left,y+30,165*C.cooldown[k]/Cooldown[k],3,Amber);
                }
            }
            string bugs = (C.Double ? "重复指令  " : "") + (C.Replay ? "延迟重演" : "");
            if (bugs.Length > 0 || chapter.Area == 5 && B.tested)
            {
                ui.Panel(24,202,259,34,Amber);
                ui.Text(bugs.Length > 0 ? "BUG   " + bugs : "全局 BUG 已关闭",24,202,259,34,16,Amber);
            }
            if (G.Arcade >= 0) Marker(new Vector3(-6 + 1.45f * G.Arcade, .65f, 4.51f), "F 试运行", Aqua);
            var sample = G.CanPick ? C.Nearest(false) : null;
            var hull = C.Nearest(true);
            foreach (var s in C.scraps)
            {
                if (s.taken && !s.charged) continue;
                string label = s.taken ? "盾卫底盘" : (s == sample ? "F 拆卸 " : "") + Names[s.core];
                if (s == hull) label += "  R 撑盾";
                Marker(s.point,label,s == hull ? Aqua : Amber);
            }
            if (C.OnBridge || C.escort) Marker(CoreRuntime.Terminal,C.escort ? "护送炮塔" : C.CanHack && sample == null ? "F 授权炮塔" : "炮塔终端",Aqua);
            foreach (var f in C.fields)
                Marker(f.point,(f.heal ? "+ 维修 " : f.echo ? "重演 " : "爆破 ") + f.remaining.ToString("0.0"),f.hostile ? Red : f.heal ? Color.green : Aqua);
            if (G.line != Vector3.zero)
            {
                for (int n = -5; n <= 5; n++)
                {
                    var p = ui.Pixel(new Vector3(G.line.x,.08f,n));
                    ui.Fill(p.x-5,p.y-4,10,8,Amber);
                }
                Marker(new Vector3(G.line.x,0,arena.Pos.z),G.line.z > 0 ? "向右越线  ›" : "‹  向左越线",Amber);
            }
            if (G.Testing)
            {
                var p = ui.Pixel(G.target);
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.PI / 8;
                    ui.Fill(p.x + 29 * Mathf.Cos(a) - 3, p.y + 34 * Mathf.Sin(a) - 3, 6, 6, Amber);
                }
                Marker(G.target + Vector3.up * .7f, "左键试射  /  F 代射", Amber);
            }
            if (G.marks != null)
            {
                Marker(G.target,"扳机 1    弹孔 2   /   敌方 2",Amber);
                for (int i=0; i<4; i++)
                {
                    var p = ui.Pixel(G.marks[i]);
                    ui.Fill(p.x-5,p.y-5,10,10,i < 2 ? Aqua : Red);
                }
            }
        }
    }
}
