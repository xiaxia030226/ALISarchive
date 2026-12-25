using UnityEngine;
using static SkyDeck.BattleColors;
using static SkyDeck.DeckPanel.Shape;

namespace SkyDeck
{
    internal sealed partial class Journal
    {
        public void Menu(float mid)
        {
            if (chapter.page == ChapterPage.Archive) overlay.Archive();
            else if (chapter.page == ChapterPage.Cores) overlay.Editor();
            else if (chapter.page == ChapterPage.Map) Atlas(mid);
            else Pause(mid);
        }

        void Pause(float mid)
        {
            bool paused = arena.State.paused;
            bool challenge = arena.State.finished && chapter.Area == Sector.Trial;
            bool ending = chapter.ending;
            string title = ending ? "第一章完成" : paused ? "冒险暂停" :
                challenge ? chapter.trial.Expired ? "挑战超时" : "挑战中断" : "信号中断";
            ui.Background(true);
            var primary = paused ? MenuCommand.Back : ending ? MenuCommand.Confirm : MenuCommand.Retry;
            ui.Header(title,"第一章    /    晴空之下的勇者",paused ? MenuCommand.Back : MenuCommand.None);
            float x=mid+18, y=ui.uiHeight*.5f-260;
            ui.Card(mid-590,y+439,445,96,new Color32(29,52,91,236),Facets);
            ui.Card(mid-569,y+419,160,34,Paper);
            ui.Text("游戏开发部",mid-569,y+418,160,34,18,Ink);
            ui.Left("爱丽丝",mid-552,y+456,218,58,35,Snow);
            ui.Card(mid-310,y+471,125,32,Sun,Flat);
            ui.Text("光之剑",mid-310,y+470,125,32,18,Brown);

            ui.Card(x,y,601,paused ? 403 : 258,Paper,Plate,0);
            ui.Section(x+12,y+12,577,Sector.Titles[chapter.Area],$"区域    {chapter.Area+1:00}");
            ui.Left(ending ? "成果已登记！游戏开发部保留。" : challenge ? "限时挑战" :
                paused ? Objective() : "返回最近的维修终端继续冒险",x+33,y+73,543,64,21,Ink,true);
            ui.Card(x+22,y+143,557,98,Pale,Flat,.04f);
            ui.Left("最近终端",x+35,y+153,175,45,18,Quiet);
            ui.Left(Sector.Titles[chapter.State.checkpoint],x+204,y+153,343,45,20,Ink);
            ui.Left("探索进度",x+35,y+198,175,41,18,Quiet);
            ui.Left("行为核心   "+CoreCount+"         隐藏区域   "+chapter.State.Count(chapter.State.secrets)+" / 3",
                x+204,y+198,355,41,18,Ink);
            if (paused)
            {
                void Shortcut(int i,Emblem icon,string label,string key,MenuCommand action)
                {
                    float a=x+22+187*i,b=y+261;
                    bool hover=ui.Hover(a,b,176,119);
                    ui.Card(a,b,176,119,hover ? Sky : Pale,Facets,.085f);
                    ui.Icon(icon,a+48,b-6,80);
                    ui.Card(a+127,b+6,43,25,Slate,Flat);
                    ui.Text(key,a+127,b+5,43,25,14,Snow);
                    ui.Text(label,a,b+72,176,36,20,Ink);
                    ui.Bind(action,a,b,176,119);
                }
                Shortcut(0,Emblem.Map,"校园导览","M",MenuCommand.Map);
                Shortcut(1,Emblem.Core,"核心管理","Tab",MenuCommand.Cores);
                Shortcut(2,Emblem.Album,"剧情回看","H",MenuCommand.History);
                ui.Card(x+8,y+535,588,42,new Color32(33,53,87,213),Flat);
                ui.Text("长按 N 两秒将清空本章进度并重新开始",x+8,y+535,588,42,16,Snow);
                ui.Fill(x+8,y+574,294*chapter.holdReset,4,Red);
            }
            float by=y+(paused ? 430 : 288);
            if (paused || ending)
            {
                ui.Command(MenuCommand.AskReturn, "返回合集", x+9, by, 151, 76, false, 21);
                ui.Command(MenuCommand.Retry, "R   返回终端", x+175, by, 180, 76, false, 21);
                ui.Command(primary, paused ? "Esc   继续冒险" : "Enter   继续探索", x+370, by, 224, 76, true, 22);
                if (chapter.returnPrompt != ReturnPrompt.Closed) ReturnDialog(mid);
                return;
            }
            if(challenge)
                ui.Command(MenuCommand.Use,"F   返回维修站",x+9,by,260,78);
            ui.Command(primary,challenge ? "R   重新挑战" : "R   终端复活",
                x+(challenge ? 291 : 9),by,challenge ? 304 : 586,78,true,25);
        }

        void ReturnDialog(float mid)
        {
            // MenuBindings reads the last matching command first. Block every control underneath.
            ui.Bind(MenuCommand.Held, 0, 0, ui.uiWidth, ui.uiHeight);
            ui.Fill(0, 0, ui.uiWidth, ui.uiHeight, new Color32(12, 29, 55, 172));
            float x = mid - 322, y = ui.uiHeight * .5f - 144;
            ui.Card(x, y, 644, 288, Paper, Plate, 0);
            ui.Card(x+12, y+12, 620, 72, Slate, Facets, .05f);
            ui.Text("返回合集？", x, y+11, 644, 72, 30, Snow);
            var prompt = chapter.returnPrompt;
            if (prompt == ReturnPrompt.Leaving)
            {
                ui.Text("正在返回合集…", x, y+98, 644, 124, 24, Ink);
                return;
            }
            ui.Text(prompt == ReturnPrompt.Failed ? "无法打开合集，请重试。" : "再次进入时将从最近的存档继续。",
                x, y+91, 644, 81, 23, Ink);
            bool confirm = prompt == ReturnPrompt.Confirm;
            ui.Command(MenuCommand.Back, "Esc   取消", x+45, y+187, 260, 68, !confirm, 23);
            ui.Command(MenuCommand.AcceptReturn, "确认返回", x+339, y+187, 260, 68, confirm, 23);
        }

        static readonly int[] MapX = {-522,-313,-104,-104,105,314,523,-313,314};
        static readonly int[] MapY = {0,0,0,143,0,0,0,-143,143};
        readonly Texture2D[] locations = new Texture2D[Sector.Scenes.Length];

        void Atlas(float mid)
        {
            float y=ui.uiHeight*.5f;
            ui.Background();
            ui.Header("校园导览","第一章    /    晴空之下的勇者");
            ui.Card(mid-634,y-294,1268,580,Paper,Plate,0);
            ui.Section(mid-622,y-282,1244,"区域连接图","当前位置    "+Sector.Titles[chapter.Area]);
            ui.Fill(mid-523,y-4,1046,8,Sky);
            ui.Fill(mid-108,y,8,143,Sky);
            ui.Fill(mid-317,y-143,8,143,chapter.State.dash ? Sky : Quiet);
            ui.Fill(mid+310,y,8,143,Amber);
            if(chapter.State.dash)
            {
                ui.Fill(mid-522,y-204,1045,5,Amber);
                ui.Fill(mid-522,y-204,5,204,Amber);
                ui.Fill(mid+520,y-204,5,204,Amber);
                ui.Card(mid-86,y-221,172,36,Sun,Flat);
                ui.Text("升降梯捷径",mid-86,y-221,172,36,17,Brown);
            }
            for (int i=0;i<Sector.Scenes.Length;i++)
            {
                float a=mid+MapX[i],b=y+MapY[i];
                bool here=i==chapter.Area, seen=chapter.State.Has(i,chapter.State.visited);
                if(here) ui.Card(a-96,b-59,192,118,Sun,Flat,0);
                ui.Card(a-92,b-55,184,110,here ? Slate : seen ? Paper : new Color32(211,225,239,255),Plate,0);
                if(!locations[i]) locations[i]=Resources.Load<Texture2D>("ALISGame/Interface/Areas/"+Sector.Scenes[i]);
                var image=ui.Take<UnityEngine.UI.RawImage>(a-86,b-49,172,62,new Color(1,1,1,seen || here ? 1 : .48f));
                image.texture=locations[i];
                image.uvRect=new Rect(0,0,1,1);
                ui.Text(Sector.Titles[i],a-89,b+11,178,43,20,here ? Snow : Ink);
                string label=here ? "当前位置" : i==Sector.Trial ? chapter.State.TrialWon ? "已通关" : "限时挑战" :
                    i==chapter.State.checkpoint ? "存档点" : !seen ? "未探索" : chapter.State.Clear(i) ? "安全" : "未清除";
                ui.Card(a-90,b-52,94,26,here ? Sun : Slate,Flat);
                ui.Text(label,a-90,b-53,94,26,15,here ? Brown : Snow);
            }
            ui.Icon(Emblem.Radio,mid-630,y+319,56);
            ui.Left(Objective(),mid-563,y+319,910,56,20,Ink);
            ui.Command(MenuCommand.Map,"M   返回",mid+372,y+316,253,65,true);
        }
    }
}
