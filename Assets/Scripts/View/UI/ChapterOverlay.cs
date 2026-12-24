using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static SkyDeck.BattleColors;
using static SkyDeck.CoreBook;
using static SkyDeck.DeckPanel.Shape;

namespace SkyDeck
{
    internal sealed class ChapterOverlay
    {
        readonly HudCanvas ui;
        readonly BattleArena arena;
        readonly ChapterModel chapter;
        readonly DialoguePortraits portraits = new DialoguePortraits();
        CoreRuntime C => arena.Cores;
        CoreBook B => C.Book;
        ChapterGuide G => chapter.Guide;
        float mid => ui.uiWidth * .5f;
        float top => ui.uiHeight * .5f - 275;
        static readonly Color Muted = new Color32(171, 201, 222, 255);
        int corePage, rulePage;
        public ChapterOverlay(HudCanvas ui, BattleArena arena, ChapterModel chapter)
        {
            this.ui = ui;
            this.arena = arena;
            this.chapter = chapter;
        }
        void Left(string text, float x, float y, float w, float h, int size, Color color)
        {
            ui.Text(text, x, y, w, h, size, color);
            ui.LastText.alignment = TextAnchor.MiddleLeft;
            ui.LastText.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        static Color Accent(int row) => row switch
        {
            1 => new Color32(255,164,208,255),
            2 => new Color32(177,241,147,255),
            3 => new Color32(255,181,148,255),
            4 => new Color32(193,175,255,255),
            _ => Sky
        };

        void Portrait(DialogueLine line,float x,float y,float size)
        {
            var face=ui.Take<RawImage>(x,y,size,size,Color.white);
            face.texture=portraits.Get(line.row,line.col,out var crop);
            face.uvRect=crop;
        }

        public void Dialogue()
        {
            // Consume the click even if the last line returns to a selectable archive row.
            ui.Bind(MenuCommand.Confirm,0,0,ui.uiWidth,ui.uiHeight);
            if (G.history) { History(); return; }
            var line=G.Current.lines[G.Index];
            float x=mid-622, y=ui.uiHeight-244;
            ui.Fill(0,0,ui.uiWidth,ui.uiHeight,new Color(.09f,.23f,.41f,.1f));
            ui.Card(32,24,463,52,Paper,Facets);
            ui.Card(32,24,121,52,Slate,Facets);
            ui.Text("CH.01   "+G.Current.id,32,23,121,52,19,Sun);
            Left(G.Current.title,171,24,313,52,20,Ink);
            ui.Command(MenuCommand.History,"H   记录",ui.uiWidth-331,24,132,48,false,18);
            ui.Command(MenuCommand.Back,chapter.page==ChapterPage.Archive ? "Esc   返回" : "Esc   跳过",
                ui.uiWidth-181,24,147,48,false,18);
            if (G.BossCamera && chapter.page != ChapterPage.Archive)
            {
                ui.Card(39,106,392,62,Slate,Facets);
                ui.Text("大魔王   早濑优香" + (G.Id==18 && G.Index<2 ? "   100 kg" : ""),39,105,392,62,23,Sun);
            }
            bool boss=line.name=="大魔王优香";
            bool local=G.Id<=3 || G.Id==20 || G.Id==24 || line.row==0;
            string label=boss ? "魔王城   /   预设台词" :
                (line.row==4 ? "研讨会" : "游戏开发部")+(local ? "   /   现场" : "   /   通讯");
            Color accent=boss ? Sun : Accent(line.row);
            ui.Card(x+212,y,1040,216,new Color32(253,254,255,246),Plate,.075f);
            ui.Card(x+252,y-19,565,66,Slate,Facets);
            ui.Card(x+512,y-4,277,36,accent,Flat);
            Left(line.name,x+310,y-20,202,66,30,Snow);
            ui.Text(label,x+512,y-5,277,36,17,Ink);
            Left(line.text,x+313,y+56,896,101,26,Ink);
            ui.Fill(x+309,y+160,894,2,Pale);
            ui.Text($"{G.Index+1:00}   /   {G.Current.lines.Length:00}",x+305,y+162,102,48,16,Quiet);
            ui.Fill(x+420,y+184,156,4,Pale);
            ui.Fill(x+420,y+184,156f*(G.Index+1)/G.Current.lines.Length,4,Ocean);
            ui.Text("点击  /  空格   继续",x+962,y+161,222,49,17,Quiet);
            ui.Arrow(x+1192,y+186,false,Ocean);
            ui.Card(x-26,y-86,307,307,Paper,Plate,0);
            Portrait(line,x-17,y-77,288);
            ui.Fill(x-17,y+211,288,6,accent);
            ui.Card(x-31,y-90,65,13,accent,Flat,.22f);
        }

        void History()
        {
            ui.Fill(0,0,ui.uiWidth,ui.uiHeight,new Color(.06f,.14f,.28f,.52f));
            float x=mid-590,y=top-54;
            ui.Card(x,y,1180,650,Paper,Plate,0);
            ui.Card(x+12,y+11,1156,60,Slate,Facets,.04f);
            Left("对话记录",x+41,y+11,185,60,25,Snow);
            Left(G.Current.title,x+223,y+11,783,60,19,Aqua);
            int last=G.Index-G.scroll;
            for(int i=Mathf.Max(0,last-5),n=0;i<=last;i++,n++)
            {
                var line=G.Current.lines[i];
                float yy=y+82+n*82;
                if(n%2==0) ui.Card(x+18,yy,1144,80,Pale,Flat,0);
                Portrait(line,x+32,yy+9,62);
                ui.Fill(x+98,yy+11,4,58,Accent(line.row));
                Left(line.name,x+120,yy,154,80,20,Ink);
                Left(line.text,x+283,yy,855,80,19,Ink);
            }
            ui.Text("滚轮  翻阅       Esc / 点击  返回",mid-300,y+583,600,52,18,Quiet);
        }

        public void Archive()
        {
            float x=mid-637,y=top-14;
            ui.Background();
            ui.Header("剧情回看","第一章    /    晴空之下的勇者");
            int read=Enumerable.Range(1,G.SceneCount).Count(B.Seen);
            ui.Counter(Emblem.Album,$"已读   {read} / {G.SceneCount}",mid+378,230);
            ui.Card(x,y,1274,574,Paper,Plate,0);
            ui.Card(x+12,y+11,1250,54,Slate,Facets,.03f);
            Left("故事列表",x+37,y+9,210,54,23,Snow);
            ui.Text("点击已读章节回看",x+1016,y+10,221,54,17,Aqua);
            int rows=Mathf.Max(9,(G.SceneCount+2)/3);
            float step=486f/rows;
            for(int i=0;i<G.SceneCount;i++)
            {
                var entry=G.Scene(i+1);
                bool seen=B.Seen(i+1);
                float a=x+24+412*(i/rows), b=y+78+step*(i%rows),h=step-6;
                bool hover=seen && ui.Hover(a,b,400,h);
                ui.Card(a,b,400,h,hover ? Sky : seen ? Pale : new Color32(225,231,238,255),Flat,.09f);
                ui.Card(a,b,63,h,seen ? Slate : new Color32(181,197,213,255),Flat);
                ui.Text(entry.id,a,b,63,h,18,seen ? Sun : Snow);
                Left(seen ? entry.title : "未解锁",a+79,b,294,h,18,seen ? Ink : Quiet);
                if(seen) ui.Arrow(a+374,b+h*.5f,false,Ocean);
                else ui.Icon(Emblem.Lock,a+355,b+(h-36)/2,36,.69f);
                if(seen && ui.Click(a,b,400,h)) G.Review(i+1);
            }
            ui.Command(MenuCommand.Back,"Esc   返回暂停菜单",x+967,y+590,300,60,true,20);
        }

        bool Button(string text,float x,float y,float w,bool selected=false,bool enabled=true,bool main=false)
        {
            bool hover=enabled && ui.Hover(x,y,w,48);
            Color bg=!enabled ? new Color32(216,226,235,255) : selected ? Slate :
                hover ? Sky : main ? Sun : Paper;
            ui.Card(x,y,w,48,bg,Facets);
            ui.Text(text,x,y,w,48,18,!enabled ? Quiet : selected ? Sun : main && !hover ? Brown : Ink);
            return enabled && ui.Click(x,y,w,48);
        }

        static Emblem CoreIcon(int id) => id switch
        {
            1 => Emblem.Blast, 2 => Emblem.Repair, 3 => Emblem.Guard, _ => Emblem.Core
        };

        public void Editor()
        {
            float x=mid-634,y=top-15;
            ui.Background();
            ui.Header("核心调试","战斗已暂停    /    A、D 切换分页");
            ui.Counter(Emblem.Core,"已收录   "+C.Catalog.cores.Count(c=>B.Knows(c.id))+" / "+C.Catalog.cores.Length,mid+174,226);
            ui.Counter(Emblem.Bug,"已启用   "+C.Catalog.rules.Count(r=>(r.bit&C.Bugs)!=0),mid+418,181);
            if(Button("行为核心",x+542,y,192,!chapter.bugsPage)) chapter.bugsPage=false;
            if(Button("全局 BUG",x+743,y,192,chapter.bugsPage)) chapter.bugsPage=true;
            bool changed=chapter.bugsPage ? Bugs(x,y) : Loadout(x,y);
            ui.Command(MenuCommand.Cores,"Tab   返回战斗",x+1006,y+579,253,68,true);
            if(changed) arena.Chapter.Save();
        }

        void Detail(float x,float y,Emblem icon,string tag,string title,string detail,string count)
        {
            ui.Card(x+111,y+23,260,260,new Color32(240,251,255,148),Circle,0);
            ui.Card(x+119,y+31,244,244,new Color32(197,231,250,215),Circle,0);
            ui.Icon(icon,x+104,y+16,274);
            ui.Card(x+3,y+328,486,90,Slate,Facets);
            ui.Card(x+14,y+307,148,36,Paper);
            ui.Text(tag,x+14,y+306,148,36,17,Ink);
            Left(title,x+30,y+343,308,66,32,Snow);
            ui.Card(x+347,y+344,117,58,Navy,Flat);
            ui.Text(count,x+347,y+343,117,58,19,Aqua);
            Left(detail,x+17,y+427,465,94,19,Ink);
            ui.Fill(x+16,y+529,454,2,new Color32(157,187,213,255));
        }

        bool Loadout(float x,float y)
        {
            bool changed=false;
            var cores=C.Catalog.cores;
            var selected=C.Catalog.Find(B.hand);
            string hint=selected?.Summary() ?? (B.sampled ? "选择一项已收录行为，装入右侧快捷位。" : "到训练场靠近自爆机残骸，按 F 拆卸。");
            if(selected?.requiresPower==true && !chapter.State.HasPower) hint+="  尚缺仓库供电模块。";
            Detail(x,y,selected==null ? Emblem.Core : CoreIcon(B.hand),"行为核心",selected?.title ?? "待选择",hint,
                selected==null ? "未选择" : $"{selected.cooldown:0.##} s");
            float a=x+538,b=y+61;
            ui.Card(a,b,730,498,Paper,Plate,0);
            ui.Card(a+12,b+11,706,46,Slate,Flat,.05f);
            Left("行为库",a+35,b+10,184,46,20,Snow);
            ui.Text("选择已收录行为",a+384,b+11,292,46,16,Aqua);
            if(cores.Length>3 && Button("下一页",a+568,y,147)) corePage=(corePage+1)%((cores.Length+2)/3);
            for(int i=0;i<3;i++)
            {
                int index=corePage*3+i;
                if(index>=cores.Length) break;
                var core=cores[index];
                float u=a+19+i*233,v=b+73;
                bool known=B.Knows(core.id),picked=B.hand==core.id;
                if(picked) ui.Card(u-4,v-4,229,119,Sun,Flat,.08f);
                ui.Card(u,v,221,111,known && ui.Hover(u,v,221,111) ? Sky : picked ? Paper : Pale,Facets,.08f);
                ui.Icon(known ? CoreIcon(core.id) : Emblem.Lock,u+1,v+5,known ? 96 : 75,known ? 1 : .62f);
                Left(known ? core.title : "未收录",u+95,v+12,123,47,21,Ink);
                if (known) Left($"{core.cooldown:0.##} s",u+98,v+56,108,34,18,Ocean);
                else ui.Text(core.source,u+4,v+70,211,32,15,Quiet);
                if(known && !picked && ui.Click(u,v,221,111)) { B.hand=core.id; changed=true; }
            }
            ui.Card(a+13,b+202,704,40,Slate,Flat,.05f);
            ui.Text("快捷位",a+5,b+201,120,40,17,Snow);
            ui.Text("触发事件",a+142,b+201,120,40,17,Snow);
            ui.Text("落点",a+288,b+201,120,40,17,Snow);
            ui.Text("已装行为",a+400,b+201,120,40,17,Snow);
            ui.Text("操作",a+548,b+201,120,40,17,Snow);
            for(int i=0;i<3;i++)
            {
                int t=B.triggers[i];
                float v=b+259+i*78;
                ui.Card(a+14,v-8,702,65,Pale,Flat,.02f);
                ui.Card(a+44,v+3,42,42,Slate,Flat);
                ui.Text((i+1).ToString(),a+44,v+2,42,42,21,Sun);
                if(Button(Events[t]+"   ›",a+126,v,152)) { B.SetTrigger(i,(t+1)%Events.Length); changed=true; }
                ui.Text(Locations[t],a+287,v,116,48,17,Quiet);
                ui.Text(C.Catalog.Title(B.slots[i]),a+407,v,106,48,20,Ink);
                if(Button("装入",a+516,v,87,false,B.hand!=0,true)) { B.Install(i); changed=true; }
                if(Button("卸下",a+615,v,84,false,B.slots[i]!=0)) { B.slots[i]=0; changed=true; }
            }
            Left("点击事件名切换触发条件，重复事件将互换。装入同一行为会移动它并保留冷却。",x+11,y+578,960,66,18,Quiet);
            return changed;
        }

        bool Bugs(float x,float y)
        {
            int active=C.Bugs;
            var rules=C.Catalog.rules.OrderByDescending(r=>(active&r.bit)!=0).ToArray();
            int count=rules.Count(r=>(active&r.bit)!=0);
            Detail(x,y,Emblem.Bug,"全局 BUG","联网规则","开关从下一次攻击开始生效。已经出膛的副弹与预警中的重演仍会落下。",$"{count} / {rules.Length}");
            float a=x+538,b=y+61;
            ui.Card(a,b,730,498,Paper,Plate,0);
            ui.Card(a+12,b+11,706,46,Slate,Flat);
            Left("规则列表",a+35,b+10,302,46,20,Snow);
            ui.Text($"已启用   {count} / {rules.Length}",a+509,b+10,190,46,18,Aqua);
            if(rules.Length>2 && Button("下一页",a+568,y,147)) rulePage=(rulePage+1)%((rules.Length+1)/2);
            for(int j=0;j<2 && rulePage*2+j<rules.Length;j++)
            {
                var rule=rules[rulePage*2+j];
                bool on=(active&rule.bit)!=0, trial=C.Rules.Borrowing;
                bool unlocked=rule.Available(chapter.State,trial);
                float v=b+76+208*j;
                ui.Card(a+19,v,693,192,Pale,Flat,0);
                ui.Icon(unlocked ? Emblem.Bug : Emblem.Lock,a+29,v+22,82);
                Left(rule.title+(trial ? "   /   仅限本次演习" : ""),a+122,v+23,402,56,23,Ink);
                Left(unlocked ? rule.description : "来源  ·  "+rule.source,a+51,v+98,625,78,19,Quiet);
                if(Button(!unlocked ? "未收录" : on ? "关闭" : "启用",a+531,v+31,153,on,unlocked,!on))
                    C.Toggle(rule.bit);
            }
            return active!=C.Bugs;
        }

        void Marker(Vector3 p, string label, Color color)
        {
            Vector2 at = ui.Pixel(p + Vector3.up * .6f);
            float w = 22 + 15 * label.Length;
            float x = Mathf.Clamp(at.x - w/2, 10, ui.uiWidth - w - 10);
            float y = Mathf.Clamp(at.y - 15, 92, ui.uiHeight - 165);
            ui.Card(x,y,w,28,Slate);
            ui.Text(label,x,y,w,27,15,color);
        }

        public void Field()
        {
            if (arena.State.finished || arena.State.paused) return;
            if (B.sampled)
            {
                float x = mid - 359, y = ui.uiHeight - 108;
                ui.Card(x,y,634,35,Slate,Facets);
                ui.Text("手边  " + C.Catalog.Title(B.hand),x,y,131,33,16,Amber);
                for (int i = 0; i < 3; i++)
                {
                    int k = B.slots[i];
                    float left = x + 131 + i * 167;
                    ui.Text($"{i+1} {Events[B.triggers[i]]} · {C.Catalog.Title(k)}",left,y,167,33,15,k == 0 ? Muted : Aqua);
                    if (C.cooldown[k] > 0) ui.Fill(left,y+30,165*C.cooldown[k]/C.Catalog.Find(k).cooldown,3,Amber);
                }
            }
            string bugs = C.Rules.ActiveTitles;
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
                string label = s.taken ? "残余底盘" : (s == sample ? "F 拆卸 " : "") + C.Catalog.Title(s.core);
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
