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
        readonly CorePanel panel = new CorePanel();
        int rulePage;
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
            ui.Text("剧情   "+G.Current.id,32,23,121,52,19,Sun);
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
            ui.Section(x+12,y+11,1156,"对话记录",G.Current.title);
            int last=G.Index-G.scroll;
            for(int i=Mathf.Max(0,last-5),n=0;i<=last;i++,n++)
            {
                var line=G.Current.lines[i];
                float yy=y+82+n*82;
                ui.Card(x+18,yy,1144,77,i==G.Index ? new Color32(214,235,250,255) : Pale,Flat,0);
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
            ui.Card(x,y,1274,574,Paper,Plate,0);
            ui.Section(x+12,y+11,1250,"故事列表",$"已读    {read} / {G.SceneCount}");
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
            ui.Left("点击已读章节回看",x+18,y+594,380,51,18,Quiet);
            ui.Command(MenuCommand.Back,"Esc   返回暂停菜单",x+967,y+590,300,60,true,20);
        }

        bool Button(string text,float x,float y,float w,bool selected=false)
        {
            ui.Card(x,y,w,48,selected ? Slate : ui.Hover(x,y,w,48) ? Sky : Paper,Facets);
            ui.Text(text,x,y,w,48,18,selected ? Sun : Ink);
            return ui.Click(x,y,w,48);
        }

        public void Editor()
        {
            float x=mid-634,y=top-15;
            ui.Background();
            ui.Header("核心管理","战斗已暂停    /    A、D 切换分页",MenuCommand.Cores);
            if(Button("事件绑定",x+6,y-42,192,!chapter.bugsPage)) chapter.bugsPage=false;
            if(Button("全局 BUG",x+207,y-42,192,chapter.bugsPage)) chapter.bugsPage=true;
            bool changed=chapter.bugsPage ? Bugs(x,y+10) : panel.Show(ui,C.Catalog,chapter);
            ui.Command(MenuCommand.Cores,"Tab   返回战斗",x+1006,y+606,253,65,true);
            if(changed) arena.Chapter.Save();
        }

        bool Bugs(float x,float y)
        {
            int active = C.Bugs;
            var rules = C.Catalog.rules;
            int pages = Mathf.Max(1,(rules.Length+1)/2);
            rulePage = Mathf.Clamp(rulePage,0,pages-1);
            bool trial = C.Rules.Borrowing;
            if (pages>1 && Button($"下一页    {rulePage+1} / {pages}",x+1071,y-52,188))
                rulePage = (rulePage+1)%pages;

            // Use stable catalogue order. Toggling one rule must not move another under the cursor.
            ui.Card(x,y,1268,584,Paper,Plate,0);
            for (int j=0;j<2;j++)
            {
                int index=rulePage*2+j;
                if (index>=rules.Length) break;
                var rule=rules[index];
                bool unlocked=rule.Available(chapter.State,trial);
                float v=y+79+249*j;
                float bx=x+1025, by=v+87;
                bool hover=unlocked && ui.Hover(bx,by,178,65);
                if (unlocked && ui.Click(bx,by,178,65)) C.Toggle(rule.bit);
                bool on=(C.Bugs & rule.bit)!=0;
                ui.Card(x+16,v,1236,236,on ? new Color32(214,235,250,255) : Pale,Flat,0);
                ui.Card(x+42,v+20,227,196,on ? Paper : new Color32(243,248,253,255),Facets,.09f);
                ui.Take<TriggerBadge>(x+72,v+34,165,165,unlocked ? Color.white : new Color(1,1,1,.55f)).Set(rule.effect);
                ui.Card(x+36,v+15,60,39,Slate,Facets);
                ui.Text((index+1).ToString("00"),x+36,v+14,60,39,18,Sun);

                Left(rule.title,x+309,v+30,355,57,29,Ink);
                float tagX=x+338+Mathf.Min(355,rule.title.Length*29);
                ui.Card(tagX,v+40,110,36,on ? Slate : new Color32(205,222,238,255),Flat);
                ui.Text(!unlocked ? "未解锁" : on ? "已启用" : "已关闭",
                    tagX,v+39,110,36,17,on ? Sun : Quiet);
                Left(rule.description,x+310,v+84,648,70,21,Ink);
                ui.Fill(x+310,v+162,630,2,new Color32(190,215,234,255));
                Left(trial && rule.borrow && !rule.Available(chapter.State,false) ? "演习期间临时解锁" :
                    "解锁条件    "+rule.source,x+310,v+170,650,44,17,Quiet);
                if (!unlocked)
                {
                    ui.Icon(Emblem.Lock,bx+44,by-14,90,.75f);
                    continue;
                }
                ui.Card(bx,by,178,65,hover ? Sky : on ? Paper : Sun,Facets);
                ui.Text(on ? "关闭" : "启用",bx,by-1,178,65,23,on || hover ? Ink : Brown);
            }
            int count=rules.Count(r=>(r.bit&C.Bugs)!=0);
            ui.Section(x+12,y+12,1244,trial ? "演习规则" : "战斗规则",$"已启用    {count} / {rules.Length}");
            ui.Icon(Emblem.Bug,x+5,y+603,51);
            Left(trial ? "本次修改只在演习中生效，离开后恢复原设置。" :
                "从下一次攻击起生效。已发射的副弹和已预警的重演会继续。",x+64,y+602,910,52,18,Ink);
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

        public void Field(float ruleY)
        {
            if (arena.State.finished || arena.State.paused) return;
            if (B.sampled)
            {
                float x=mid-361,y=ui.uiHeight-111;
                ui.Card(x,y,139,39,Slate,Facets);
                ui.Text("选中",x+3,y,51,39,15,Snow);
                ui.Text(C.Catalog.Title(B.hand),x+51,y,82,39,16,Sun);
                for (int i=0;i<3;i++)
                {
                    int id=B.slots[i];
                    float a=x+146+i*166;
                    ui.Card(a,y,160,39,Slate,Facets);
                    ui.Text((i+1).ToString(),a+3,y,28,39,17,Sun);
                    ui.Text(Events[B.triggers[i]],a+28,y,87,39,16,id==0 ? Muted : Snow);
                    if (id!=0) ui.Icon(CoreDropView.Icon(id),a+113,y-1,41);
                    else ui.Text("—",a+115,y,39,39,16,Muted);
                }
            }
            string bugs=C.Rules.ActiveTitles;
            if (bugs.Length>0)
            {
                float width=68+bugs.Length*16;
                ui.Card(29,ruleY,width,37,Slate,Facets);
                ui.Icon(Emblem.Bug,32,ruleY-3,44);
                ui.Left(bugs,79,ruleY,width-52,37,16,Sun);
            }
            if (G.Arcade >= 0) Marker(new Vector3(-6 + 1.45f * G.Arcade, .65f, 4.51f), "F 试运行", Aqua);
            var sample = G.CanPick ? C.Nearest(false) : null;
            var hull = C.Nearest(true);
            foreach (var s in C.scraps)
            {
                if (!s.view.Visible) continue;
                string label = s.taken ? "残余底盘" : (s == sample ? "F 拆卸 " : "") + C.Catalog.Title(s.core);
                if (s == hull) label += "  R 撑盾";
                var at=ui.Pixel(s.point+Vector3.up*(s.view.Elevation+(s.taken ? .43f : 1.06f)));
                float w=label.Length*15+52;
                float x=Mathf.Clamp(at.x-w/2,10,ui.uiWidth-w-10);
                float y=Mathf.Clamp(at.y-38,92,ui.uiHeight-165);
                ui.Card(x,y,w,30,Slate);
                ui.Icon(CoreDropView.Icon(s.core),x+1,y-4,37);
                ui.Text(label,x+33,y,w-36,30,15,s == hull ? Aqua : Amber);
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
